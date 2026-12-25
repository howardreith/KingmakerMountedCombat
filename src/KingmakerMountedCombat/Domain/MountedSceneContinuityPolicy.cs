using System;

namespace KingmakerMountedCombat.Domain
{
    // Cutscene continuity repair (owner order 2026-11-12). Installed Kingmaker 2.1.7b contracts this policy relies on:
    // - Game.SetCutsceneLock(true) starts GameModeType.Cutscene; DialogController owns GameModeType.Dialog. Neither mode
    //   itself moves, hides or replaces a unit: both only take the camera and player input.
    // - A scene stages a unit only through its own operations: cutscene commands run UnitCommands.Run on the unit
    //   (CommandMoveUnit, CommandMoveParty, CommandMoveByPath, animation, attack and cast commands), and every
    //   UnitCommand constructed inside a cutscene's CutsceneParametersContext carries the native Cutscene flag; dialog
    //   and script actions (RunCommand, AttackCommand) run UnitCommands.Run inside Dialog/Cutscene mode; HideUnit-style
    //   actions clear IsInGame. While a command plays, CutscenePlayerData marks its controlled unit
    //   (CutsceneControlledUnit.MarkUnit/ReleaseUnit) and the unit's GetControllingPlayer is the playing cutscene.
    // Ordinary scenes therefore keep the attachment; only a scripted operation on the rider hands the one pair to native
    // staging, and restoration waits until no native scene owns either actor any longer.
    public enum MountedSceneCommandDisposition
    {
        // Not a scripted scene operation on a mounted pair actor: every existing gate decides.
        NotScripted,
        // A scripted command on the mount: the mount carries its seated rider (the native movement supports it).
        KeepAttached,
        // A scripted command on the rider out of combat: the pair is handed to native staging before native Run.
        HandOffRider,
        // A scripted command on the rider during an encounter: staging is unsupported there (restoring would need a
        // native participation decision), so the attachment and every turn resource stay as they are.
        KeepAttachedInCombat
    }

    public enum MountedSceneInGameDisposition
    {
        // The existing invariant validation decides (a removal outside a scene stays an invalidation).
        Validate,
        // A scene took a living, still reciprocal pair member out of the game: temporary staging, intent retained.
        HandOff
    }

    public enum MountedRegroupState
    {
        // Regrouping is not offered (combat, camp or world-map custody, or no navigable separation).
        Unavailable,
        Available,
        InProgress,
        Exhausted
    }

    public enum MountedRegroupStep
    {
        Wait,
        Arrived,
        Abandon
    }

    public enum MountedSceneHandOffOutcome
    {
        Refused,
        HandedOff,
        HandedOffPlacementPreserved,
        // Suspended, but the scene's own placement of the rider could not be reapplied or did not hold.
        HandedOffPlacementLost
    }

    // PR #37 review P1: one handoff, in order. The exact rider is captured BEFORE the suspension, because a completed
    // suspension releases the relationship's prepared references (the runtime clears its rider and mount) and its ordinary
    // cleanup places the rider beside the mount. The scene's placement is then reapplied through the captured rider and
    // verified; a failure is part of the outcome, never reported as a preserved placement.
    public static class MountedSceneHandOffSequence
    {
        public static MountedSceneHandOffOutcome Run<TActor>(TActor capturedRider, Func<bool> suspend, bool placementRequested,
            Action<TActor> reapplyPlacement, Func<TActor, bool> placementHolds, out Exception placementError) where TActor : class
        {
            placementError = null;
            if (capturedRider == null || suspend == null || !suspend()) return MountedSceneHandOffOutcome.Refused;
            if (!placementRequested) return MountedSceneHandOffOutcome.HandedOff;
            try
            {
                reapplyPlacement(capturedRider);
                return placementHolds(capturedRider) ? MountedSceneHandOffOutcome.HandedOffPlacementPreserved : MountedSceneHandOffOutcome.HandedOffPlacementLost;
            }
            catch (Exception error)
            {
                placementError = error;
                return MountedSceneHandOffOutcome.HandedOffPlacementLost;
            }
        }

        public static bool IsHandedOff(MountedSceneHandOffOutcome outcome) => outcome != MountedSceneHandOffOutcome.Refused;
    }

    public static class MountedSceneContinuityPolicy
    {
        // A mount left behind by a scene may walk to its rider along the native navigation graph for this far, once,
        // for this long. A larger or cross-area separation stays dismounted (never a teleport across the scene).
        public const float RegroupMaximumMetres = 30f;
        public const float RegroupDeadlineSeconds = 20f;
        // The mount's native move aims within this radius of the staged rider.
        public const float RegroupApproachRadiusMetres = 1f;
        // PR #37 review P2: the most a scene-staged rider may be moved by its own restoration (the rider is seated where
        // the mount stands). It is the regroup arrival condition too, so a mount that merely came within the general
        // restore separation never pulls the rider back across the scene. Roughly a horse's own footprint.
        public const float SceneRestoreSeparationMetres = 2f;
        public const int RegroupMaximumAttempts = 2;

        // A pair a background scene keeps controlling in ordinary play waits at most this long (native game time) before
        // its intent is released; a looping or never-ending scene never remounts the pair much later by surprise.
        public const float StagingPatienceSeconds = 60f;
        // A rider's position written this far from its saddle while a scene is active is the scene's own placement
        // (TranslocateUnit, CommandTeleportParty, a move timeout), not synchronization lag (sub-metre per frame).
        public const float ScenePlacementMinimumMetres = 3f;

        public static bool IsScenePlacement(bool sceneActive, float horizontalDeviationMetres)
        {
            return sceneActive && !float.IsNaN(horizontalDeviationMetres) && !float.IsInfinity(horizontalDeviationMetres) &&
                horizontalDeviationMetres > ScenePlacementMinimumMetres;
        }

        // Known issues C02. An unattributed rider position write (no native placement operation is known to have made it)
        // is taken for the scene's placement only when it is far from both the saddle and the synchronizer's own last write,
        // during a scene (the rule above). Nearer writes cannot be told from synchronization lag, so the rider returns to
        // the saddle. This is the synchronizer's whole decision for such a write.
        public static bool HoldsUnattributedPlacement(bool sceneActive, bool hasLastWrite, float deviationFromSaddleMetres,
            float moveFromLastWriteMetres) =>
            hasLastWrite && deviationFromSaddleMetres > ScenePlacementMinimumMetres && moveFromLastWriteMetres > ScenePlacementMinimumMetres &&
            IsScenePlacement(sceneActive, deviationFromSaddleMetres);

        // Whole-party placement repair (2026-12-25). Native UnitEntityData.Position (its setter moves no view) is followed by the
        // view only in the next UnitMoveController.Tick (06009183), after the rider's synchronizer has sampled. So a scene that
        // placed the whole party (CommandTeleportParty, AreaEnterPoint.PositionCharacters) shows the rider far from a saddle
        // that has not moved yet. A standing mount whose own position is this far from its view was placed too: the pair was
        // placed together and the rider follows the saddle. A moving mount's position is written from its view instead.
        // 1 m is where that same native tick treats a standing unit's gap as a teleport.
        public const float MountPlacementMinimumMetres = 1f;

        public static bool MountPlacementPending(bool mountMoving, float positionFromViewMetres) =>
            !mountMoving && !float.IsNaN(positionFromViewMetres) && !float.IsInfinity(positionFromViewMetres) &&
            positionFromViewMetres >= MountPlacementMinimumMetres;

        // Unity's Vector3 equality, as native compares positions: closer than this squared distance is the same position.
        public const float SamePositionSquaredDistance = 9.99999944E-11f;

        public static bool PositionWritten(float dx, float dy, float dz) => dx * dx + dy * dy + dz * dz >= SamePositionSquaredDistance;

        // Known issues C02. A native scene placement operation (TranslocateUnit, a timed-out CommandMoveUnit,
        // CommandTeleportParty) that wrote this pair's rider and not its mount is the scene's own placement of the rider,
        // whatever its distance from the saddle: the synchronizer holds it for the pair's owner exactly as it holds a far
        // placement. A mount the operation moved too keeps the pair together (the rider follows the saddle, as before), and
        // outside a scene nothing changes.
        public static bool AttributesRiderPlacement(bool pairMounted, bool sceneActive, bool riderWritten, bool mountWritten) =>
            ClassifyOperationWrite(pairMounted, sceneActive, riderWritten, mountWritten) == MountedScenePlacementOperation.RiderPlacement;

        // Review R2 of b30c24f8: an operation that wrote the rider and its mount is a whole-pair placement, in a scene or
        // not; it makes any pending rider-only target of that pair obsolete (MountedScenePlacementHold.ClearForWholePair).
        public static MountedScenePlacementOperation ClassifyOperationWrite(bool pairMounted, bool sceneActive, bool riderWritten,
            bool mountWritten) =>
            ClassifyOperationWrite(pairMounted, sceneActive, riderWritten, false, mountWritten, false);

        // Review R5 of 263ac3ea: the installed TranslocateUnit (with copy-rotation) and CommandTeleportParty write
        // UnitEntityData.Orientation as well as Position, whether or not the position changes. An operation that moved or
        // turned the rider and moved or turned the mount placed the whole pair; one that moved the rider placed it; one
        // that only turned the rider is RiderTurn (it reorients a pending placement and starts nothing on its own).
        public static MountedScenePlacementOperation ClassifyOperationWrite(bool pairMounted, bool sceneActive, bool riderMoved,
            bool riderTurned, bool mountMoved, bool mountTurned) =>
            ClassifyOperationWrite(pairMounted, sceneActive, riderMoved, riderTurned, mountMoved, mountTurned, false, false);

        // Review R8 of e1c0c7ad: an operation proven to have written an actor (CommandTeleportParty gives every unit of its
        // target set Position and Orientation, unconditionally) wrote it even when the value it wrote was already there.
        // Both actors written, by change or by proven target: a whole-pair placement (nothing is moved by it here; a
        // pending rider-only target is obsolete). Otherwise only an actual change of the rider is a rider placement or turn.
        public static MountedScenePlacementOperation ClassifyOperationWrite(bool pairMounted, bool sceneActive, bool riderMoved,
            bool riderTurned, bool mountMoved, bool mountTurned, bool riderTargeted, bool mountTargeted)
        {
            if (!pairMounted) return MountedScenePlacementOperation.None;
            var riderChanged = riderMoved || riderTurned;
            if ((riderChanged || riderTargeted) && (mountMoved || mountTurned || mountTargeted)) return MountedScenePlacementOperation.WholePair;
            if (!riderChanged || !sceneActive) return MountedScenePlacementOperation.None;
            return riderMoved ? MountedScenePlacementOperation.RiderPlacement : MountedScenePlacementOperation.RiderTurn;
        }

        // UnitEntityData.Orientation is a yaw in degrees (Euler y; native also writes other values and stores them as
        // given). Two orientations are the same when their shortest wrapped difference is within this tolerance, so 0 and
        // 360, or -90 and 270, are the same facing.
        public const float SameOrientationDegrees = 0.001f;

        public static float OrientationDeltaDegrees(float from, float to)
        {
            var delta = (to - from) % 360f;
            if (delta > 180f) delta -= 360f;
            else if (delta < -180f) delta += 360f;
            return delta;
        }

        public static bool OrientationWritten(float from, float to)
        {
            var delta = OrientationDeltaDegrees(from, to);
            return !float.IsNaN(delta) && !float.IsInfinity(delta) && Math.Abs(delta) > SameOrientationDegrees;
        }

        // Retained custody has one kind and one rule set. Scene staging never joins camp or world-map custody (it would
        // inherit their separation, no regroup and cancellation in combat); the pair then stays attached.
        public static string HandOffCustodyRefusal(MountedRetainedIntentKind? pendingCustodyKind)
        {
            return pendingCustodyKind.HasValue && pendingCustodyKind.Value != MountedRetainedIntentKind.ScriptedEvent
                ? "camp or world-map restoration is still pending"
                : null;
        }

        // Bald Hilltop Mount lockout repair. UnitEntityData.CutceneControlledUnit is created lazily by native
        // CutsceneControlledUnit.MarkUnit the first time any cutscene command controls the unit, and nothing in the game
        // ever sets it back to null (Release only removes entries; the field is not serialized). Its presence therefore
        // means "some scene controlled this unit earlier in this session", not "a scene controls it now". The native
        // meaning of current control is the active entry (GetCurrentlyActive / GetControllingPlayer, as the native movement
        // agent and animation state use it) whose cutscene player is still alive and not finished.
        public static bool ActorUnderLiveSceneControl(bool holderPresent, bool activeEntryPresent, bool controllingPlayerAlive,
            bool controllingPlayerFinished)
        {
            return holderPresent && activeEntryPresent && controllingPlayerAlive && !controllingPlayerFinished;
        }

        // The fresh Mount/Dismount admission refusal for loading and scene control: native loading or world replacement,
        // the cutscene input lock, a cutscene mode, or live scene control of this exact rider or mount.
        public static bool BlocksPlayerTransition(bool loadingInProcess, bool cutsceneLock, string currentModeName,
            bool riderUnderLiveSceneControl, bool mountUnderLiveSceneControl)
        {
            return loadingInProcess || cutsceneLock ||
                string.Equals(currentModeName, "Cutscene", StringComparison.Ordinal) ||
                string.Equals(currentModeName, "CutsceneGlobalMap", StringComparison.Ordinal) ||
                riderUnderLiveSceneControl || mountUnderLiveSceneControl;
        }

        public static bool IsSceneMode(string exactModeName)
        {
            return string.Equals(exactModeName, "Dialog", StringComparison.Ordinal) ||
                string.Equals(exactModeName, "Cutscene", StringComparison.Ordinal);
        }

        // A native scene is in charge of the party: the cutscene lock, or Dialog/Cutscene anywhere on the mode stack.
        public static bool SceneActive(bool cutsceneLock, bool dialogModeActive, bool cutsceneModeActive)
        {
            return cutsceneLock || dialogModeActive || cutsceneModeActive;
        }

        // A scripted operation: the native cutscene flag, or a command nobody but the scene can have issued while a
        // scene is in charge (not the player, not the unit's own AI, not this mod).
        public static bool IsScriptedCommand(bool nativeCutsceneCommand, bool sceneActive, bool riderControlledByCutscene,
            bool createdByPlayer, bool aiAction, bool modOwned)
        {
            if (modOwned || createdByPlayer || aiAction) return false;
            return nativeCutsceneCommand || sceneActive || riderControlledByCutscene;
        }

        public static MountedSceneCommandDisposition DecideCommand(bool relationshipMounted, bool executorIsExactRider,
            bool executorIsExactMount, bool scripted, bool encounterActive, bool simulatingClick)
        {
            if (!relationshipMounted || simulatingClick || !scripted || executorIsExactRider == executorIsExactMount)
                return MountedSceneCommandDisposition.NotScripted;
            if (executorIsExactMount) return MountedSceneCommandDisposition.KeepAttached;
            return encounterActive ? MountedSceneCommandDisposition.KeepAttachedInCombat : MountedSceneCommandDisposition.HandOffRider;
        }

        public static MountedSceneInGameDisposition DecideInGameChange(bool relationshipMounted, bool pairMemberLeftGame,
            bool sceneActive, bool bothAliveAndConscious, bool exactReciprocalRelationship, bool encounterActive)
        {
            return relationshipMounted && pairMemberLeftGame && sceneActive && bothAliveAndConscious &&
                exactReciprocalRelationship && !encounterActive
                ? MountedSceneInGameDisposition.HandOff
                : MountedSceneInGameDisposition.Validate;
        }

        // Whether a native scene still owns one actor's staging. Read from native state every time, so a skipped or
        // aborted scene needs no paired end callback: control is released, cutscene commands finish, the lock clears.
        public static bool ActorStagingOwned(bool controlledByLiveCutscene, bool hasUnfinishedCutsceneCommand,
            bool inGame, bool sceneActive)
        {
            return controlledByLiveCutscene || hasUnfinishedCutsceneCommand || (sceneActive && !inGame);
        }

        public static MountedRegroupState RegroupAvailability(MountedRetainedIntentKind kind, bool encounterActive,
            int attempts, bool commandLive)
        {
            if (commandLive) return MountedRegroupState.InProgress;
            if (kind != MountedRetainedIntentKind.ScriptedEvent || encounterActive) return MountedRegroupState.Unavailable;
            return attempts >= RegroupMaximumAttempts ? MountedRegroupState.Exhausted : MountedRegroupState.Available;
        }

        // One step of a running regroup move: the native move ended (arrived, failed or replaced) or ran out of time.
        public static MountedRegroupStep StepRegroup(bool commandLive, float elapsedSeconds, float separationMetres,
            float maximumSeparationMetres)
        {
            // A non-finite separation means an actor can no longer be measured (gone, or not resolved): nothing to wait on.
            if (float.IsNaN(separationMetres) || float.IsInfinity(separationMetres)) return MountedRegroupStep.Abandon;
            if (separationMetres <= maximumSeparationMetres) return MountedRegroupStep.Arrived;
            if (!commandLive || elapsedSeconds > RegroupDeadlineSeconds) return MountedRegroupStep.Abandon;
            return MountedRegroupStep.Wait;
        }
    }
}
