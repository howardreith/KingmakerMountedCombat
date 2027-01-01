using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.AreaLogic.Cutscenes;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Exploration repair (issues 3, 4 and 7). Retained mounted intent: the physical attachment of a mounted pair is
    // suspended (an ordinary GuardBoundary dismount) while a native scripted event, the camp workflow or world-map
    // travel owns the actors, and the same eligible pair is re-attached afterwards through the established
    // saved-ownership import and RestoreSavedPair: no public Mount action, no preparation, no refund, no turn and no
    // movement grant. The custody is bounded to one world (Player instance and campaign), is saved in its own archive
    // member, and is cancelled by combat, mod teardown or invalidation.
    internal sealed partial class MountedPersistenceService
    {
        private AreaTransfer retainedIntent;
        private MountedRetainedIntentKind retainedIntentKind;
        private MountedRetainedIntentRecord pendingLoadedRetainedIntent;
        // The selecting load's sequence: a record is adopted only by the load that read it (never by a replacement).
        private long pendingLoadedRetainedSequence = -1;
        private int retainedSettledFrames;
        private float retainedSettledSince = -1f;
        // The native settle bound (MountedRetainedIntentPolicy.Settled): restoration needs ordinary play to hold for
        // several frames, never a single intermediate Default notification between two queued native mode switches.

        internal bool RetainedIntentPending => retainedIntent != null;
        internal int RetainedIntentPairCount => retainedIntent?.Pairs?.Length ?? 0;
        internal MountedRetainedIntentKind? RetainedIntentKind => retainedIntent == null ? (MountedRetainedIntentKind?)null : retainedIntentKind;
        internal int RetainedSuspensionCount { get; private set; }
        internal int RetainedRestoreCount { get; private set; }
        internal int RetainedDropCount { get; private set; }
        internal int RetainedSavedCount { get; private set; }
        internal int RetainedAdoptedCount { get; private set; }

        // Called at a native event boundary (Dialog, locked Cutscene, Rest, or the camp interaction before its approach
        // orders are issued). Returns true when every mounted pair is now suspended with its intent retained (or when
        // nothing is mounted and an earlier suspension of this world already holds the intent). False leaves the
        // caller's existing clean-dismount path in charge.
        internal bool TrySuspendForEvent(MountedRetainedIntentKind kind, string source)
        {
            var world = Game.Instance?.Player;
            if (!Enabled || world == null) return false;
            // Review finding 3: a pair already suspended in this world adopts the stronger rules of the new event first,
            // before any early return (a camp that follows a dialog keeps the camp separation).
            PromoteRetainedIntent(kind);
            var mounted = WorldRelationships.Where(r => r.State == RelationshipState.Mounted && r.Rider != null && r.Mount != null).ToArray();
            if (mounted.Length == 0) return retainedIntent != null && ReferenceEquals(retainedIntent.World.Target, world);
            if (world.IsInCombat || mounted.Any(r => r.Rider.IsInCombat || r.Mount.IsInCombat)) return false;
            if (SuspensionRefusal("event suspension") != null) return false;
            var captured = SuspendPairs(world, kind, mounted, out var failed);
            if (captured.Count != 0)
                Report(captured.Count + " mounted relationship" + (captured.Count == 1 ? "" : "s") + " suspended for " + Describe(retainedIntentKind) +
                    " (" + source + "); the pair remounts automatically when ordinary play resumes.", true);
            return !failed;
        }

        private readonly MountedMechanicsReloadScope mechanicsReload = new MountedMechanicsReloadScope();
        internal int MechanicsReloadKeptCount { get; private set; }
        internal bool MechanicsReloadReannouncesMode => mechanicsReload.ReannouncesMode(UnityEngine.Time.frameCount);

        // Prefix and postfix of the exact native Game.ReloadAreaMechanic (06000CD4).
        internal void BeginMechanicsReload() => mechanicsReload.Enter(UnityEngine.Time.frameCount);
        internal void EndMechanicsReload() => mechanicsReload.Exit();
        internal void ObserveAreaDidLoad() => mechanicsReload.ObserveAreaDidLoad(UnityEngine.Time.frameCount);

        private void ObserveMechanicsReloadLoader()
        {
            if (LoadingProcess.Instance != null && !LoadingProcess.Instance.IsLoadingInProcess) mechanicsReload.ObserveLoaderIdle();
        }

        // First World fog repair: ISceneHandler.OnAreaBeginUnloading, raised synchronously by native ReloadAreaMechanic. The
        // party stays where it is with its own views, so a mounted pair stays attached. One line per reload.
        internal MountedMechanicsReloadDisposition ObserveMechanicsReload()
        {
            if (!mechanicsReload.IsLive(UnityEngine.Time.frameCount)) return MountedMechanicsReloadDisposition.NotReload;
            var world = Game.Instance?.Player;
            var mounted = WorldRelationships.Where(r => r.State == RelationshipState.Mounted && r.Rider != null && r.Mount != null).ToArray();
            var disposition = MountedMechanicsReloadPolicy.Decide(true, areaTransfer != null && !areaTransfer.Lifecycle.ResumeAttempted,
                mounted.Length, Enabled && world != null,
                world != null && world.IsInCombat || mounted.Any(r => r.Rider.IsInCombat || r.Mount.IsInCombat));
            if (disposition == MountedMechanicsReloadDisposition.KeepAttached)
            {
                mechanicsReload.ObserveKeptAttached();
                MechanicsReloadKeptCount++;
                // Native unloads and reloads the UI scene that holds the pair's portrait presentation; the new portraits draw it again.
                relationship?.World?.Presentation?.ReleaseAtWorldBoundary("area-mechanics-reload");
            }
            TraceBoundary("Mounted area mechanics reload " + mechanicsReload.Sequence + ": outcome=" + disposition + "; pairs=" +
                (mounted.Length == 0 ? "none" : string.Join(", ", mounted.Select(r => r.Rider.UniqueId + "/" + r.Mount.UniqueId).ToArray())) +
                "; area=" + (Game.Instance?.CurrentlyLoadedArea?.AssetGuidThreadSafe ?? "none") +
                "; retained=" + RetainedIntentPairCount + "; " + BoundaryStateDetail() + ".");
            return disposition;
        }

        // The world-wide owned boundaries no suspension may cross. An area arrival that already restored (an arrival
        // cutscene follows OnAreaLoaded) no longer owns the pairs.
        private string SuspensionRefusal(string purpose)
        {
            if (areaTransfer != null && !areaTransfer.Lifecycle.ResumeAttempted) return "an area transfer owns the pairs";
            if (SaveDraining || SaveSuspended || HasSaveAdmissionFence || HasActiveSaveScope) return "a save owns mounted state";
            if (presentationPending || CombatSemanticRestorationPending) return "a load restoration is pending";
            if (HasAreaParticipationObligations()) return "paired participation is unsettled";
            if (!DrainWorldCharge(purpose)) return "mounted charge cleanup is incomplete";
            return null;
        }

        // Suspends exactly the given mounted relationships into this world's retained custody. The exact owner identity
        // and the settled participation are captured as the area transfer captures them; a pair already in custody is
        // replaced only by its own newer capture (a pair is captured only while physically mounted, so a nested callback
        // for an already suspended pair captures nothing and never replaces its provenance).
        private List<AreaPair> SuspendPairs(Player world, MountedRetainedIntentKind kind, IEnumerable<GameMountedRelationshipService> owners,
            out bool failed, string stagingBoundary = null)
        {
            if (retainedIntent != null && (!ReferenceEquals(retainedIntent.World.Target, world) || retainedIntent.CampaignId != world.GameId))
                DropRetainedIntent("a different world");
            var slots = controls.CapturePersistentSlots();
            var captured = new List<AreaPair>();
            failed = false;
            foreach (var owner in owners)
            {
                var pair = new AreaPair { RiderId = owner.Rider.UniqueId, MountId = owner.Mount.UniqueId, ProfileId = owner.Runtime.MountProfileId,
                    OwnerId = owner.PairOwner?.Id.ToString("N"), Generation = owner.PairOwner?.Generation ?? 0, Carried = true,
                    Participation = unifiedTurn.SnapshotParticipants.SingleOrDefault(p => ReferenceEquals(p.Relationship, owner))?.CaptureParticipation(),
                    StagingBoundary = stagingBoundary };
                try
                {
                    if (owner.GuardWorldBoundary(CleanupTrigger.EventSuspension)) captured.Add(pair);
                    else failed = true;
                }
                catch (Exception error) { failed = true; logger.Exception("Mounted event suspension retained a pair", error); }
            }
            if (captured.Count == 0) return captured;
            if (retainedIntent == null)
            {
                retainedIntent = new AreaTransfer { World = new WeakReference(world), CampaignId = world.GameId,
                    AreaId = Game.Instance.CurrentlyLoadedArea?.AssetGuidThreadSafe, Pairs = new AreaPair[0], Slots = new SavedMountedSlot[0] };
                retainedIntentKind = kind;
            }
            var ids = new HashSet<string>(captured.SelectMany(p => new[] { p.RiderId, p.MountId }), StringComparer.Ordinal);
            retainedIntent.Pairs = retainedIntent.Pairs.Where(p => !ids.Contains(p.RiderId) && !ids.Contains(p.MountId)).Concat(captured).ToArray();
            retainedIntent.Slots = retainedIntent.Slots.Where(s => !ids.Contains(s.ActorId))
                .Concat(slots.Where(s => ids.Contains(s.ActorId))).ToArray();
            ResetRetainedSettle();
            RetainedSuspensionCount++;
            return captured;
        }

        internal int SceneStagingHandOffCount { get; private set; }
        internal int SceneStagingRefusedCount { get; private set; }
        internal int ScenePreservedObservationCount { get; private set; }
        internal int SceneRegroupCount { get; private set; }

        // Cutscene continuity repair. Native Dialog or Cutscene mode began or ended with pairs attached: they stay
        // attached (one bounded line per mode transition, never per frame).
        internal void ObserveScenePreserved(string mode, bool started)
        {
            var mounted = WorldRelationships.Where(r => r.State == RelationshipState.Mounted && r.Rider != null && r.Mount != null).ToArray();
            if (mounted.Length == 0) return;
            ScenePreservedObservationCount++;
            logger.Info("Mounted attachment preserved through native " + mode + (started ? " start" : " end") + ": " +
                string.Join(", ", mounted.Select(r => "rider=" + r.Rider.UniqueId + ";mount=" + r.Mount.UniqueId).ToArray()) +
                "; gameplay input stays refused until Default.");
        }

        // The native UnitCommands.Run(UnitCommand) prefix, before every routing gate: a scripted scene operation on a
        // mounted rider hands that one pair to native staging before native Run executes it on the rider; one on the
        // mount runs natively with the rider seated. Returns true when the command is a scripted scene operation on a pair
        // actor: the caller then lets native Run execute it as the scene authored it, never through the pair's
        // player-order routing (which would refuse or reroute, e.g., a scripted stock attack of the mount).
        internal bool ObserveSceneCommand(UnitCommands container, UnitCommand command, bool simulatingClick)
        {
            if (!Enabled || container == null || command == null || simulatingClick) return false;
            // Every unit's Run passes here: a player, AI or mod-owned order is never scripted (IsScriptedCommand), so it
            // leaves before the relationship scan.
            if (command.CreatedByPlayer || command.AiAction != null) return false;
            var game = Game.Instance;
            var owner = WorldRelationships.FirstOrDefault(r => r.State == RelationshipState.Mounted &&
                (ReferenceEquals(r.Rider?.Commands, container) || ReferenceEquals(r.Mount?.Commands, container)));
            if (owner == null || game?.Player == null) return false;
            var rider = owner.Rider; var mount = owner.Mount;
            var sceneActive = SceneActive(game);
            var scripted = MountedSceneContinuityPolicy.IsScriptedCommand(command.Cutscene, sceneActive,
                NativeSceneControl.IsUnderLiveSceneControl(rider),
                command.CreatedByPlayer, command.AiAction != null, command.GetType().Assembly == typeof(MountedSceneContinuityPolicy).Assembly);
            var encounter = game.Player.IsInCombat || (rider?.IsInCombat ?? false) || (mount?.IsInCombat ?? false);
            var disposition = MountedSceneContinuityPolicy.DecideCommand(true, ReferenceEquals(rider?.Commands, container),
                ReferenceEquals(mount?.Commands, container), scripted, encounter, false);
            var detail = command.GetType().Name + (command.Cutscene ? " (cutscene)" : "") + " in " + game.CurrentMode;
            switch (disposition)
            {
                case MountedSceneCommandDisposition.KeepAttached:
                    logger.Info("Scripted scene command on the mount runs natively with its rider seated: rider=" + rider?.UniqueId +
                        ";mount=" + mount?.UniqueId + ";command=" + detail + ".");
                    return true;
                case MountedSceneCommandDisposition.KeepAttachedInCombat:
                    SceneStagingRefusedCount++;
                    logger.Warning("Scripted scene command on a mounted rider during an encounter keeps the attachment (staging is not " +
                        "supported in combat; the scene's command runs natively): rider=" + rider?.UniqueId + ";mount=" + mount?.UniqueId +
                        ";command=" + detail + ".");
                    return true;
                case MountedSceneCommandDisposition.HandOffRider:
                    // Handed off: the rider is free and native Run executes the command. Refused: the pair stays attached and
                    // the scene's command still runs natively rather than through the pair's player-order gates.
                    TryHandOffForStaging(owner, "UnitCommands.Run(" + detail + ")");
                    return true;
            }
            return false;
        }

        // Polled from Update: a mounted rider's synchronizer saw a scene place the rider away from its saddle (a direct
        // Position write, e.g. TranslocateUnit or CommandTeleportParty) and held. The pair is handed off at that placement;
        // a refused handoff releases the synchronizer, which returns the rider to the saddle (the in-combat fallback).
        internal void ObserveScenePlacements()
        {
            if (!Enabled) return;
            foreach (var owner in WorldRelationships)
            {
                var agent = owner.State == RelationshipState.Mounted ? owner.Runtime?.MovementAgent : null;
                // Whole-party placement repair: the scene placed the rider and its mount, and the pair stayed together.
                if (agent != null && agent.TakeScenePairKept())
                    logger.Info("Scene placed the whole pair; the rider stays seated: rider=" + owner.Rider?.UniqueId + ";mount=" + owner.Mount?.UniqueId +
                        ";mountPosition=" + owner.Mount?.Position + ".");
                var placement = agent?.CurrentScenePlacement();
                if (placement == null) continue;
                var orientation = agent.PendingSceneOrientation;
                var handedOff = false;
                try { handedOff = TryHandOffForStaging(owner, "scene placement of the rider", placement.Value, orientation); }
                catch (Exception error) { logger.Exception("Scene placement handoff was not evaluated", error); }
                if (!handedOff) agent.ReleaseScenePlacement();
            }
        }

        // IInGameHandler.HandleObjectInGameChaged for a mounted pair actor, before invariant validation. True when the
        // scene's removal was taken as temporary staging (the caller then skips the invalidation path).
        internal bool ObserveSceneInGameChange(GameMountedRelationshipService owner, UnitEntityData unit)
        {
            var game = Game.Instance;
            if (!Enabled || owner == null || unit == null || game?.Player == null || owner.State != RelationshipState.Mounted) return false;
            var rider = owner.Rider; var mount = owner.Mount;
            if (rider == null || mount == null) return false;
            var candidate = KingmakerMountedPairRuntime.CreateCandidate(rider, mount);
            var disposition = MountedSceneContinuityPolicy.DecideInGameChange(true, !unit.IsInGame, SceneActive(game),
                candidate.RiderIsAliveAndConscious && candidate.MountIsAliveAndConscious, candidate.ExactReciprocalCompanionRelationship,
                game.Player.IsInCombat || rider.IsInCombat || mount.IsInCombat);
            return disposition == MountedSceneInGameDisposition.HandOff &&
                TryHandOffForStaging(owner, "IInGameHandler.HandleObjectInGameChaged(" + unit.UniqueId + " left the game during a scene)");
        }

        // Pair-local handoff to native scene staging: only this pair is suspended (its exact owner identity, generation and
        // world retained); every other pair keeps its attachment. A refusal leaves the pair attached and says why.
        // A scene placement (the rider's position written by the scene) is applied after the suspension, so the scene's
        // final placement stands instead of the ordinary placement beside the mount.
        internal bool TryHandOffForStaging(GameMountedRelationshipService owner, string boundary,
            UnityEngine.Vector3? scenePlacement = null, float sceneOrientation = 0f)
        {
            var world = Game.Instance?.Player;
            if (!Enabled || world == null || owner?.Rider == null || owner.Mount == null || owner.State != RelationshipState.Mounted) return false;
            // Review P1: a completed suspension clears the relationship's rider and mount, so every later use reads these.
            var rider = owner.Rider;
            var mount = owner.Mount;
            var pendingKind = retainedIntent != null && ReferenceEquals(retainedIntent.World.Target, world) && retainedIntent.CampaignId == world.GameId
                ? retainedIntentKind : (MountedRetainedIntentKind?)null;
            var refusal = world.IsInCombat || rider.IsInCombat || mount.IsInCombat ? "an encounter is active"
                : MountedSceneContinuityPolicy.HandOffCustodyRefusal(pendingKind) ?? SuspensionRefusal("scene staging");
            if (refusal == null)
            {
                List<AreaPair> captured = null;
                var failed = false;
                var target = scenePlacement ?? UnityEngine.Vector3.zero;
                var outcome = MountedSceneHandOffSequence.Run(rider,
                    () =>
                    {
                        captured = SuspendPairs(world, MountedRetainedIntentKind.ScriptedEvent, new[] { owner }, out var suspendFailed, boundary);
                        failed = suspendFailed;
                        return captured.Count == 1 && !failed;
                    },
                    scenePlacement.HasValue,
                    r => r.Translocate(target, sceneOrientation),
                    r => new UnityEngine.Vector2(r.Position.x - target.x, r.Position.z - target.z).magnitude <= ScenePlacementToleranceMetres,
                    out var placementError);
                if (MountedSceneHandOffSequence.IsHandedOff(outcome))
                {
                    SceneStagingHandOffCount++;
                    var pair = captured[0];
                    var identity = " (rider=" + pair.RiderId + ";mount=" + pair.MountId + ";owner=" + pair.OwnerId + "/" + pair.Generation + ")";
                    if (outcome == MountedSceneHandOffOutcome.HandedOffPlacementLost)
                    {
                        ScenePlacementLostCount++;
                        if (placementError != null) logger.Exception("The scene's placement of a handed-off rider was not reapplied", placementError);
                        logger.Warning("Scene placement not preserved for rider=" + pair.RiderId + ";mount=" + pair.MountId + ": target=" + target +
                            ";actual=" + rider.Position + ".");
                        Report(DescribePair(rider, mount, pair) + " handed to native scene staging at " + boundary + identity +
                            ", but the scene's placement of the rider could not be kept; the pair remounts automatically when the scene releases them.");
                        return true;
                    }
                    Report(DescribePair(rider, mount, pair) + " handed to native scene staging at " + boundary + identity +
                        (outcome == MountedSceneHandOffOutcome.HandedOffPlacementPreserved ? " at the scene's placement" : "") +
                        "; the pair remounts automatically when the scene releases them.", true);
                    return true;
                }
                refusal = "the attachment could not be suspended cleanly";
            }
            SceneStagingRefusedCount++;
            logger.Warning("Scene staging handoff refused for rider=" + rider.UniqueId + ";mount=" + mount.UniqueId +
                " at " + boundary + ": " + refusal + ".");
            return false;
        }

        // A reapplied scene placement holds when the rider stands where the scene put it (native Translocate is exact).
        private const float ScenePlacementToleranceMetres = 0.1f;
        internal int ScenePlacementLostCount { get; private set; }

        private static bool SceneActive(Game game) =>
            game != null && MountedSceneContinuityPolicy.SceneActive(game.CutsceneLock, game.IsModeActive(GameModeType.Dialog),
                game.IsModeActive(GameModeType.Cutscene));

        // Read from native state on every evaluation: a cutscene still playing a command that controls the unit, or a
        // cutscene-made order still in one of its slots, or a scene that took it out of the game.
        private static bool ActorStagingOwned(UnitEntityData unit, bool sceneActive)
        {
            if (unit == null) return false;
            var controlled = NativeSceneControl.IsUnderLiveSceneControl(unit);
            var cutsceneCommand = unit.Commands != null && unit.Commands.Contains(c => c.Cutscene && !c.IsFinished);
            return MountedSceneContinuityPolicy.ActorStagingOwned(controlled, cutsceneCommand, unit.IsInGame, sceneActive);
        }

        // Review finding 3: an event mode that begins while the pairs are already physically dismounted (a Rest after a
        // dialog) updates only the retained pairs of this world; no unmounted actor is captured.
        internal void PromoteRetainedIntent(MountedRetainedIntentKind kind)
        {
            var world = Game.Instance?.Player;
            if (retainedIntent == null || world == null || !ReferenceEquals(retainedIntent.World.Target, world)) return;
            retainedIntentKind = MountedRetainedIntentPolicy.Promote(retainedIntentKind, kind);
        }

        // Ordinary-play restoration inside the current area. Polled from Update; the decision itself is pure policy.
        internal void TryRestoreRetainedIntent()
        {
            if (retainedIntent == null) return;
            try { RestoreRetainedIntentCore(false); }
            catch (Exception error)
            {
                // Review finding 5: a fault while deciding restoration never becomes a per-frame mod update failure.
                // The restore helper itself classifies any attempt that touched native state; this catch only sees
                // failures before an attempt, so the retained pairs are still cleanly dismounted.
                logger.Exception("Retained mounted intent restoration failed", error);
                DropRetainedIntent("restoration could not be evaluated");
            }
        }

        internal int FreshTravelEvaluationCount { get; private set; }
        internal int FreshTravelRestoreCount { get; private set; }
        internal int FreshTravelExpiredCount { get; private set; }
        internal int FreshTravelWaitCount { get; private set; }
        internal int FreshTravelSceneSpendCount { get; private set; }
        internal string LastFreshTravelObservation { get; private set; } = "none";
        // Evaluations the current marks have waited for their own transfer or save (MountedTravelEncounterPolicy.Wait).
        private int freshTravelWaits;
        // Set by the before-join gate when the marks are kept for the next native combat-join prefix.
        private bool freshTravelKeep;
        // Bounded correlation of the pairs one transfer restored before the combat join with the first native encounter
        // start that follows (one line, within FreshTravelTraceTicks native Default ticks, same player instance and area).
        private const int FreshTravelTraceTicks = 600;
        private readonly List<string> freshTravelTraceOwners = new List<string>();
        private WeakReference freshTravelTracePlayer;
        private string freshTravelTraceArea;
        private long freshTravelTraceTransfer = -1;
        private int freshTravelTraceTicksLeft;

        // Travel-encounter repair. Native UnitCombatJoinController.Tick (06009360) prefix: in the installed Default mode
        // this controller runs after SleepingUnitsController (060090B1) in the same GameMode.Tick, and its TickUnit
        // (06009361) is the only caller of UnitEntityData.JoinCombat (06008355). So here, and only here, the party has been
        // woken and nobody has been enrolled in the encounter yet. Rows marked by their own encounter arrival are restored
        // through the ordinary checks without the settle wait. The evidence is spent at the first evaluation that does not
        // wait for the arrival's own transfer or save. A fault leaves every unrestored row to the ordinary restore.
        internal void RestoreFreshTravelBeforeCombatJoin()
        {
            TraceFreshTravelEncounterStart();
            var custody = retainedIntent;
            if (!AnyFreshTravel(custody)) return;
            FreshTravelEvaluationCount++;
            freshTravelKeep = false;
            try
            {
                // The completed arrival transfer retires through its established idle path first (the mod update of a
                // frame in which the loader was already idle may not have run yet). An unfinished transfer keeps it.
                CompleteAreaTransitionIfReady();
                // KI08A: likewise the end of a finished load that has no attached pair of its own to restore.
                if (presentationPending && RestorableArchive?.Pairs?.Length == 0) RestoreLoadedPresentation();
                RestoreRetainedIntentCore(true);
            }
            catch (Exception error)
            {
                // Review F4: nothing is dropped here. Each pair's own evaluation is isolated inside the core (a restored
                // pair is finalized, an unevaluated one stays in custody), so what reaches this catch attached nothing.
                try { logger.Exception("Retained mounted intent restoration before the native combat join failed; the ordinary restore keeps the pairs", error); }
                catch { }
                freshTravelKeep = false;
            }
            finally
            {
                if (!freshTravelKeep)
                {
                    SpendFreshTravel(custody);
                    if (retainedIntent != null && !ReferenceEquals(retainedIntent, custody)) SpendFreshTravel(retainedIntent);
                }
            }
        }

        // Indexed scan: the prefix runs every native Default tick, so the idle case allocates nothing.
        private static bool AnyFreshTravel(AreaTransfer custody)
        {
            var pairs = custody?.Pairs;
            if (pairs == null) return false;
            for (var i = 0; i < pairs.Length; i++) if (pairs[i] != null && pairs[i].HasFreshTravel) return true;
            return false;
        }

        private static void SpendFreshTravel(AreaTransfer custody)
        {
            foreach (var pair in custody?.Pairs ?? new AreaPair[0]) SpendFreshTravelRow(pair);
        }

        private static void SpendFreshTravelRow(AreaPair pair) { pair.FreshTravelTransfer = -1; pair.FreshTravelAreaId = null; }

        // Review F3: a placement or scene that is not the encounter's arrival spends the evidence of the current custody.
        private void SpendFreshTravelAt(string boundary)
        {
            ClearFreshTravelTrace();
            // Review R3 F4: a scene before the arrival's placement withdraws the in-flight transfer's evidence too, so the
            // placement cannot mark a pair the scene may already have staged.
            WithdrawInFlightTravelEvidence(boundary);
            var custody = retainedIntent;
            if (!AnyFreshTravel(custody)) return;
            SpendFreshTravel(custody);
            FreshTravelSceneSpendCount++;
            try { logger.Info("Mounted travel arrival evidence spent at " + boundary + "; the ordinary restore keeps the pairs."); }
            catch { }
        }

        // Review R2 F5: the native mode start of a scene or Rest spends the evidence.
        internal void SpendFreshTravelAtScenePlacement(string boundary) => SpendFreshTravelAt(boundary);

        private void WithdrawInFlightTravelEvidence(string boundary)
        {
            var transfer = areaTransfer;
            if (transfer == null || !transfer.FreshWorldMapTravel || transfer.Lifecycle.ResumeAttempted) return;
            transfer.FreshWorldMapTravel = false;
            try { TraceAreaTransfer(transfer, "travel evidence withdrawn at " + boundary); } catch { }
        }

        // Review R3 F3: a scripted placement (TranslocateUnit, CommandMoveUnit, CommandTeleportParty) spends only the rows
        // whose own rider or mount it actually moved (an NPC's command, or a poll that writes nothing, spends nothing). The
        // positions of the marked rows and of an in-flight encounter transfer's pairs are taken before the operation and
        // compared after it. Allocates only while evidence exists.
        private sealed class FreshTravelPlacementRow
        {
            internal AreaPair Pair; internal bool InFlight; internal UnityEngine.Vector3 Rider, Mount; internal float RiderFacing, MountFacing;
            // Review R5 F3: each actor is captured and judged on its own.
            internal bool RiderSeen, MountSeen;
        }
        // Review R4 F8: one snapshot per native operation in flight (prefix pushes, postfix pops), so a nested operation
        // never loses the outer one's capture. Bounded: a postfix that never ran cannot grow it past the cap.
        private readonly Stack<List<FreshTravelPlacementRow>> freshTravelPlacements = new Stack<List<FreshTravelPlacementRow>>();
        private const int FreshTravelPlacementDepth = 8;

        internal void CaptureFreshTravelPlacement()
        {
            if (freshTravelPlacements.Count >= FreshTravelPlacementDepth) freshTravelPlacements.Clear();
            var custody = retainedIntent;
            var transfer = areaTransfer != null && areaTransfer.FreshWorldMapTravel && !areaTransfer.Lifecycle.ResumeAttempted ? areaTransfer : null;
            if (!AnyFreshTravel(custody) && transfer == null) { freshTravelPlacements.Push(null); return; }
            var game = Game.Instance;
            var rows = new List<FreshTravelPlacementRow>();
            foreach (var pair in custody?.Pairs ?? new AreaPair[0])
                if (pair != null && pair.HasFreshTravel) AddPlacementSnapshot(rows, game, pair, false);
            foreach (var pair in transfer?.Pairs ?? new AreaPair[0])
                if (pair != null) AddPlacementSnapshot(rows, game, pair, true);
            freshTravelPlacements.Push(rows);
        }

        // Review R4 F9: one row's unreadable actor drops that row's snapshot only (it cannot be judged moved).
        private static void AddPlacementSnapshot(List<FreshTravelPlacementRow> rows, Game game, AreaPair pair, bool inFlight)
        {
            try
            {
                var rider = ResolveUnique(game, pair.RiderId); var mount = ResolveUnique(game, pair.MountId);
                if (rider == null && mount == null) return;
                var row = new FreshTravelPlacementRow { Pair = pair, InFlight = inFlight, RiderSeen = rider != null, MountSeen = mount != null };
                if (rider != null) { row.Rider = rider.Position; row.RiderFacing = rider.Orientation; }
                if (mount != null) { row.Mount = mount.Position; row.MountFacing = mount.Orientation; }
                rows.Add(row);
            }
            catch (Exception) { }
        }

        private static bool ActorPlaced(UnitEntityData unit, UnityEngine.Vector3 before, float facingBefore)
        {
            var now = unit.Position;
            return MountedSceneContinuityPolicy.PositionWritten(now.x - before.x, now.y - before.y, now.z - before.z) ||
                MountedSceneContinuityPolicy.OrientationWritten(facingBefore, unit.Orientation);
        }

        internal void CompleteFreshTravelPlacement()
        {
            if (freshTravelPlacements.Count == 0) return;
            var rows = freshTravelPlacements.Pop();
            if (rows == null) return;
            var game = Game.Instance;
            foreach (var row in rows)
            {
                bool moved;
                try
                {
                    var rider = ResolveUnique(game, row.Pair.RiderId); var mount = ResolveUnique(game, row.Pair.MountId);
                    // Review R4 F2/F5 and R5 F2/F3: each actor seen before and after is judged on its own, with the scene
                    // placement attribution's own written-position and written-facing rules; an unresolved actor is not judged.
                    moved = row.RiderSeen && rider != null && ActorPlaced(rider, row.Rider, row.RiderFacing) ||
                        row.MountSeen && mount != null && ActorPlaced(mount, row.Mount, row.MountFacing);
                }
                catch (Exception) { moved = true; }
                if (!moved) continue;
                if (row.InFlight)
                {
                    // Review R4 F2: only the moved row of the in-flight transfer loses its eligibility (logged once, R5 F5).
                    if (row.Pair.ScenePlacedInFlight) continue;
                    row.Pair.ScenePlacedInFlight = true;
                    try { TraceAreaTransfer(areaTransfer, "a scripted placement moved " + row.Pair.RiderId + "/" + row.Pair.MountId + "; that row is not marked"); }
                    catch { }
                    continue;
                }
                if (!row.Pair.HasFreshTravel) continue;
                SpendFreshTravelRow(row.Pair);
                FreshTravelSceneSpendCount++;
                TraceFreshTravelPair(row.Pair, "evidence spent: a scripted scene placement moved it");
            }
        }

        internal void ClearFreshTravelTrace()
        {
            freshTravelTraceOwners.Clear();
            freshTravelTraceTransfer = -1;
        }

        private static bool FreshTravelObservedIn(AreaPair pair, Kingmaker.Blueprints.Area.BlueprintArea area) =>
            pair.HasFreshTravel && area != null && string.Equals(pair.FreshTravelAreaId, area.AssetGuidThreadSafe, StringComparison.Ordinal);

        // The evaluation gate before the combat join, with one bounded line per evaluation (only rows that carry the
        // evidence reach it; a waiting evaluation logs and formats only its first occurrence, review R2 F10).
        private MountedTravelArrivalDecision DecideFreshTravelArrival(AreaTransfer custody, Game game, Kingmaker.Blueprints.Area.BlueprintArea area,
            MountedRetainedIntentDecision ordinary, bool campAssemblyPending)
        {
            var player = game?.Player;
            // Review R2 F1: a marked row whose own rider or mount is already enrolled loses its evidence at once, whatever
            // the others do (the native party flag follows every controllable character's group, so this is an
            // uncontrollable actor or a tick between enrolment and that flag).
            var marked = 0; var observedHere = true; var actorSpent = 0;
            foreach (var pair in custody.Pairs)
            {
                if (pair == null || !pair.HasFreshTravel) continue;
                // Review R3 F7: one row's unreadable actor spends that row only.
                bool fighting;
                try { fighting = (ResolveUnique(game, pair.RiderId)?.IsInCombat ?? false) || (ResolveUnique(game, pair.MountId)?.IsInCombat ?? false); }
                catch (Exception) { fighting = true; }
                if (fighting)
                {
                    SpendFreshTravelRow(pair); actorSpent++;
                    TraceFreshTravelPair(pair, "evidence spent: its rider or mount is already in combat or unreadable");
                    continue;
                }
                marked++;
                if (!FreshTravelObservedIn(pair, area)) observedHere = false;
            }
            var campEncounter = game?.State?.LoadedAreaState?.Encounter?.RestStatus != null;
            var mode = game == null ? "None" : game.CurrentMode.ToString();
            var sceneOrRest = game != null && MountedTravelEncounterPolicy.SpentByNativeScene(SceneActive(game), game.IsModeActive(GameModeType.Rest));
            var otherBoundary = presentationPending || CombatSemanticRestorationPending || campAssemblyPending;
            var saveOwned = HasActiveSaveScope || SaveDraining || SaveSuspended || HasSaveAdmissionFence;
            var arrival = MountedTravelEncounterPolicy.DecideBeforeCombatJoin(marked != 0, observedHere,
                mode, sceneOrRest, campEncounter, player?.IsInCombat ?? false, otherBoundary, areaTransfer == null, saveOwned, freshTravelWaits, ordinary);
            if (arrival == MountedTravelArrivalDecision.Wait) { freshTravelKeep = true; FreshTravelWaitCount++; }
            var waited = freshTravelWaits;
            freshTravelWaits = arrival == MountedTravelArrivalDecision.Wait ? waited + 1 : 0;
            if (arrival == MountedTravelArrivalDecision.Wait && waited != 0) return arrival;
            LastFreshTravelObservation = "decision=" + arrival + ";ordinary=" + ordinary + ";marked=" + marked + ";actorSpent=" + actorSpent +
                ";mode=" + mode + ";sceneOrRest=" + sceneOrRest + ";transferRetired=" + (areaTransfer == null) + ";saveOwned=" + saveOwned +
                ";otherBoundary=" + otherBoundary + ";waited=" + waited + ";campEncounter=" + campEncounter + ";partyInCombat=" + (player?.IsInCombat ?? false) +
                ";loading=" + (LoadingProcess.Instance != null && LoadingProcess.Instance.IsLoadingInProcess) +
                ";frame=" + UnityEngine.Time.frameCount + ";" + BoundaryStateDetail();
            try
            {
                logger.Info("Mounted travel arrival before the native combat join: " + LastFreshTravelObservation + "; pairs=" +
                    string.Join(", ", custody.Pairs.Where(p => p.HasFreshTravel).Select(p => p.RiderId + "/" + p.MountId + "@" + p.FreshTravelTransfer +
                        (FreshTravelObservedIn(p, area) ? "" : "(other area)")).ToArray()) + ".");
            }
            catch { }
            return arrival;
        }

        private void TraceFreshTravelPair(AreaPair pair, string outcome)
        {
            try { logger.Info("Mounted travel arrival pair: rider=" + pair.RiderId + "; mount=" + pair.MountId + "; " + outcome + "."); }
            catch { }
        }

        // A pair restored before the combat join: its pairing for initiative is recorded now, and the first native
        // encounter start in this area is recorded once (TraceFreshTravelEncounterStart). Review F12: the trace belongs to
        // one transfer and one player instance; a later transfer replaces it.
        private void ObserveFreshTravelRestore(AreaPair pair, UnitEntityData rider, UnitEntityData mount)
        {
            FreshTravelRestoreCount++;
            var participant = unifiedTurn.SnapshotParticipants.FirstOrDefault(p => ReferenceEquals(p.Relationship?.Rider, rider) &&
                ReferenceEquals(p.Relationship?.Mount, mount));
            TraceFreshTravelPair(pair, "restored; owner=" + (pair.OwnerId ?? "none") + "/" + pair.Generation + "; participation=" +
                (pair.Participation != null) + "; initiative=" + (participant?.LastInitiativeObservation ?? "no participant") +
                "; riderInCombat=" + rider.IsInCombat + "; mountInCombat=" + mount.IsInCombat);
            if (freshTravelTraceTransfer != pair.FreshTravelTransfer)
            {
                freshTravelTraceOwners.Clear();
                freshTravelTraceTransfer = pair.FreshTravelTransfer;
                freshTravelTracePlayer = new WeakReference(Game.Instance?.Player);
                freshTravelTraceArea = Game.Instance?.CurrentlyLoadedArea?.AssetGuidThreadSafe;
                freshTravelTraceTicksLeft = FreshTravelTraceTicks;
            }
            freshTravelTraceOwners.Add(rider.UniqueId + "/" + mount.UniqueId + "@" + (pair.OwnerId ?? "none") + "/" + pair.Generation);
        }

        private void TraceFreshTravelEncounterStart()
        {
            if (freshTravelTraceOwners.Count == 0) return;
            var game = Game.Instance;
            if (--freshTravelTraceTicksLeft < 0 || game?.Player == null || !ReferenceEquals(freshTravelTracePlayer?.Target, game.Player) ||
                game.CurrentlyLoadedArea?.AssetGuidThreadSafe != freshTravelTraceArea)
            {
                freshTravelTraceOwners.Clear();
                freshTravelTraceTransfer = -1;
                return;
            }
            if (!game.Player.IsInCombat) return;
            try
            {
                var turnBased = TurnBased.Controllers.CombatController.IsInTurnBasedCombat();
                var controller = game.TurnBasedCombatController;
                logger.Info("Mounted travel arrival encounter began: transfer=" + freshTravelTraceTransfer + "; turnBased=" + turnBased +
                    "; round=" + (controller?.RoundNumber.ToString() ?? "none") +
                    "; currentTurn=" + (controller?.CurrentTurn?.Unit?.UniqueId ?? "none") + "; frame=" + UnityEngine.Time.frameCount + "; " +
                    string.Join(", ", freshTravelTraceOwners.Select(entry =>
                    {
                        var ids = entry.Substring(0, entry.IndexOf('@'));
                        var participant = unifiedTurn.SnapshotParticipants.FirstOrDefault(p =>
                            (p.Relationship?.Rider?.UniqueId + "/" + p.Relationship?.Mount?.UniqueId) == ids);
                        var owner = participant?.Relationship?.PairOwner;
                        return entry + " state=" + (participant?.Relationship?.State.ToString() ?? "none") + " owner=" +
                            (owner == null ? "none" : owner.Id.ToString("N") + "/" + owner.Generation) + " initiative=" +
                            (participant?.LastInitiativeObservation ?? "no participant");
                    }).ToArray()) + ".");
            }
            catch { }
            freshTravelTraceOwners.Clear();
            freshTravelTraceTransfer = -1;
        }

        // beforeCombatJoin (travel-encounter repair): the one evaluation at the native combat-join prefix for rows that carry
        // their own fresh world-map arrival evidence. It uses every check below except the settle wait, acts only on a
        // per-pair Restore, and leaves every hold, cancellation, drop and retry to the ordinary evaluation.
        private void RestoreRetainedIntentCore(bool beforeCombatJoin)
        {
            var custody = retainedIntent;
            if (custody == null) return;
            var game = Game.Instance;
            var player = game?.Player;
            var sameWorld = Enabled && player != null && ReferenceEquals(custody.World.Target, player) && player.GameId == custody.CampaignId;
            var area = game?.CurrentlyLoadedArea;
            var nonPhysical = NonPhysicalDestination(area).HasValue;
            var campAssembly = !nonPhysical && CampAssemblyPending(custody, game);
            var decision = MountedRetainedIntentPolicy.Decide(
                retainedIntentKind,
                sameWorld,
                player?.IsInCombat ?? false,
                nonPhysical,
                game == null ? "None" : game.CurrentMode.ToString(),
                game != null && (game.IsModeActive(GameModeType.Dialog) || game.IsModeActive(GameModeType.Cutscene) || game.IsModeActive(GameModeType.Rest)),
                LoadingProcess.Instance != null && LoadingProcess.Instance.IsLoadingInProcess,
                (areaTransfer != null) || HasActiveSaveScope || SaveDraining || SaveSuspended || HasSaveAdmissionFence || presentationPending ||
                    CombatSemanticRestorationPending,
                campAssembly);
            // Travel-encounter repair (review F3): a native scene or Rest after the arrival spends its evidence; the mod
            // update runs in those modes while the native combat-join controller does not.
            if (!beforeCombatJoin && AnyFreshTravel(custody) && game != null &&
                MountedTravelEncounterPolicy.SpentByNativeScene(SceneActive(game), game.IsModeActive(GameModeType.Rest)))
                SpendFreshTravelAt("a native scene or rest before the combat join");
            if (beforeCombatJoin)
            {
                var arrival = DecideFreshTravelArrival(custody, game, area, decision, campAssembly);
                if (arrival != MountedTravelArrivalDecision.Restore)
                {
                    if (arrival == MountedTravelArrivalDecision.Expire) FreshTravelExpiredCount++;
                    return;
                }
            }
            else if (decision == MountedRetainedIntentDecision.Cancel)
            {
                DropRetainedIntent(!sameWorld ? "the world changed" : "combat began");
                return;
            }
            if (decision == MountedRetainedIntentDecision.Hold)
            {
                // A fight that began while a pair was still staged: the intent is kept through it (never adopted into
                // the encounter), and a regroup walk in progress stops so it spends nothing of the mount's turn.
                var encounter = player?.IsInCombat == true;
                if (encounter) InterruptRegroups(custody, game, "an encounter began");
                // C03: one battle-log entry per custody and encounter. Wait for loading to finish and for a log
                // receiver even if the warning banner is already subscribed.
                combatHoldNotifier.Evaluate(custody, encounter, LoadingProcess.Instance != null && LoadingProcess.Instance.IsLoadingInProcess,
                    () => custody.Pairs.Select(p => DescribePair(ResolveUnique(game, p.RiderId), ResolveUnique(game, p.MountId), p)).ToArray(),
                    () => "pairs=" + string.Join(", ", custody.Pairs.Select(p => p.RiderId + "/" + p.MountId).ToArray()) +
                        "; held through the encounter without Mount, preparation or refund; restoration after combat keeps its eligibility checks");
                ResetRetainedSettle();
                return;
            }
            combatHoldNotifier.Evaluate(custody, false, false, null, null);
            var now = UnityEngine.Time.unscaledTime;
            // Travel-encounter repair: the verified fresh arrival skips only this wait. Native has just woken the party
            // and enrols it in the encounter later in the same GameMode.Tick, before any later frame could settle.
            if (!beforeCombatJoin)
            {
                if (retainedSettledSince < 0f) retainedSettledSince = now;
                if (!MountedRetainedIntentPolicy.Settled(++retainedSettledFrames, now - retainedSettledSince)) return;
            }
            var sceneActive = SceneActive(game);
            var maximumSeparation = MountedRetainedIntentPolicy.MaximumSeparationMetres(retainedIntentKind);

            var remaining = new List<AreaPair>();
            var restored = new List<AreaPair>();
            var dropped = new List<string>();
            // Review R2 F2: once a residue latch is taken, nothing after it is evaluated, even if its report fails.
            var latched = false;
            foreach (var pair in custody.Pairs)
            {
                try
                {
                    // Only a row marked by its own fresh arrival into the area now loaded is judged before the combat join.
                    if (beforeCombatJoin && !FreshTravelObservedIn(pair, area)) { remaining.Add(pair); continue; }
                    var rider = ResolveUnique(game, pair.RiderId);
                    var mount = ResolveUnique(game, pair.MountId);
                    var candidate = rider != null && mount != null ? KingmakerMountedPairRuntime.CreateCandidate(rider, mount) : null;
                    var refusal = candidate?.ValidateSavedRelationship();
                    // Known issues S02: the exact current views are read at every evaluation and never remembered, so a
                    // replaced view is judged as itself. Nothing is attached to views that are not active.
                    string views = null;
                    var viewRefusal = candidate != null && refusal == null
                        ? KingmakerMountedPairRuntime.RestoreViewReadinessRefusal(rider, mount, out views) : null;
                    var separation = rider != null && mount != null
                        ? new UnityEngine.Vector2(rider.Position.x - mount.Position.x, rider.Position.z - mount.Position.z).magnitude
                        : float.PositiveInfinity;
                    var sameArea = rider != null && mount != null && SameNavmeshArea(rider, mount);
                    // Cutscene continuity repair: staging ownership and the regroup walk are per pair, read from native state.
                    var stagingOwned = ActorStagingOwned(rider, sceneActive) || ActorStagingOwned(mount, sceneActive);
                    var regroupLive = pair.RegroupMove != null && !pair.RegroupMove.IsFinished && mount != null && mount.Commands.Contains(pair.RegroupMove);
                    var regroup = MountedSceneContinuityPolicy.RegroupAvailability(retainedIntentKind, player.IsInCombat, pair.RegroupAttempts, regroupLive);
                    if (regroupLive)
                    {
                        // The deadline is measured in native game time, so a pause or a scene that holds the walk spends none of it.
                        var step = MountedSceneContinuityPolicy.StepRegroup(true,
                            (float)(game.TimeController.GameTime.TotalSeconds - pair.RegroupStartedAt), separation, maximumSeparation);
                        if (step != MountedRegroupStep.Wait)
                        {
                            // Arrived: the walk ends here, so restoration never re-attaches a pair whose mount is still walking.
                            // Abandoned (deadline, replaced, unmeasurable): the attempt is spent; a remaining attempt may walk again.
                            pair.RegroupMove.Interrupt();
                            regroupLive = false;
                            regroup = MountedSceneContinuityPolicy.RegroupAvailability(retainedIntentKind, player.IsInCombat, pair.RegroupAttempts, false);
                        }
                    }
                    if (!regroupLive) pair.RegroupMove = null;
                    // Patience counts only this pair's own settled, unowned, non-regrouping play. The evaluation before the
                    // combat join is not settled play: it neither starts nor spends patience.
                    if (!beforeCombatJoin)
                    {
                        if (stagingOwned || regroup == MountedRegroupState.InProgress) pair.EligibleSince = -1f;
                        else if (pair.EligibleSince < 0f) pair.EligibleSince = now;
                    }
                    var patienceExpired = MountedRetainedIntentPolicy.PatienceExpired(pair.EligibleSince, now) && !beforeCombatJoin;
                    // A scene that keeps control in settled ordinary play is bounded too (native game time).
                    var gameSeconds = game.TimeController.GameTime.TotalSeconds;
                    // Review F9: the staging clock runs only in settled ordinary evaluations.
                    if (!beforeCombatJoin)
                    {
                        if (!stagingOwned) pair.StagingOwnedSince = -1d;
                        else if (pair.StagingOwnedSince < 0d) pair.StagingOwnedSince = gameSeconds;
                    }
                    var stagingExpired = stagingOwned && pair.StagingOwnedSince >= 0d &&
                        gameSeconds - pair.StagingOwnedSince > MountedSceneContinuityPolicy.StagingPatienceSeconds;
                    var unknown = new UnityEngine.Vector3(float.NaN, float.NaN, float.NaN);
                    var riderAt = rider != null ? rider.Position : unknown;
                    var mountAt = mount != null ? mount.Position : unknown;
                    var pairDecision = MountedRetainedIntentPolicy.DecidePair(
                        candidate != null,
                        candidate != null && SupportedMountedProfiles.Resolve(rider, mount)?.Id == pair.ProfileId,
                        candidate != null && InAnyRelationship(rider, mount),
                        PermanentlyIneligible(candidate),
                        refusal,
                        separation,
                        maximumSeparation,
                        sameArea,
                        patienceExpired,
                        stagingOwned,
                        regroup,
                        stagingExpired,
                        viewRefusal,
                        // A pair deferred at arrival that has not moved since keeps the arrival placement's own geometry
                        // (review R1: from the recorded placement, in the session of the arrival and after loading a save
                        // written before the remount alike).
                        MountedRetainedIntentPolicy.StandsAtArrivalPlacement(pair.Arrival, area?.AssetGuidThreadSafe, rider != null && mount != null,
                            riderAt.x, riderAt.y, riderAt.z, mountAt.x, mountAt.y, mountAt.z));
                    // Before the combat join only a per-pair Restore is acted on; the ordinary evaluation decides the rest.
                    // Review F5 and F8: this pair's own rider and mount outside combat, and both actual views awake.
                    var pairInCombat = beforeCombatJoin && ((rider?.IsInCombat ?? false) || (mount?.IsInCombat ?? false));
                    var viewsAwake = beforeCombatJoin && KingmakerMountedPairRuntime.BothViewsActive(rider, mount);
                    if (beforeCombatJoin && !MountedTravelEncounterPolicy.RestoresPairBeforeCombatJoin(pairDecision,
                            rider?.IsInCombat ?? false, mount?.IsInCombat ?? false, viewsAwake))
                    {
                        TraceFreshTravelPair(pair, "left to the ordinary restore: " + pairDecision + (refusal != null ? " (" + refusal + ")" :
                            viewRefusal != null ? " (" + viewRefusal + "; " + views + ")" : "") + "; actorInCombat=" + pairInCombat +
                            "; viewsAwake=" + viewsAwake);
                        remaining.Add(pair);
                        continue;
                    }
                    if (pairDecision == MountedRetainedPairDecision.Retry) { remaining.Add(pair); continue; }
                    if (pairDecision == MountedRetainedPairDecision.Regroup)
                    {
                        StartRegroup(pair, rider, mount, separation, game.TimeController.GameTime.TotalSeconds);
                        remaining.Add(pair);
                        continue;
                    }
                    if (pairDecision == MountedRetainedPairDecision.Drop)
                    {
                        var separated = candidate != null && (separation > maximumSeparation || !sameArea);
                        var reason = stagingExpired ? "a scene kept control of the pair" :
                            (candidate == null ? null : SupportedMountedProfiles.OrdinarySizeExpiry(rider, mount, pair.ProfileId)) ?? refusal ?? (separated
                            ? (pair.RegroupAttempts != 0 ? "the mount could not regroup with its rider" : "rider and mount were separated by the event")
                            : viewRefusal != null ? viewRefusal + " (" + views + ")" : "the pair is no longer eligible");
                        if (pair.RegroupMove != null && !pair.RegroupMove.IsFinished) pair.RegroupMove.Interrupt();
                        logger.Info("Retained mounted restoration refused: rider=" + pair.RiderId + ";mount=" + pair.MountId +
                            ";boundary=" + (pair.StagingBoundary ?? Describe(retainedIntentKind)) + ";separation=" + separation.ToString("0.0") +
                            ";reason=" + reason + ".");
                        dropped.Add(DescribePair(rider, mount, pair) + " (" + reason + ")");
                        continue;
                    }
                    var resolved = new Dictionary<string, UnitEntityData>(StringComparer.Ordinal) { { pair.RiderId, rider }, { pair.MountId, mount } };
                    string detail;
                    var outcome = RestoreRetainedPair(pair, rider, mount, resolved, false, out detail);
                    if (outcome == MountedRetainedRestoreOutcome.Restored)
                    {
                        restored.Add(pair);
                        logger.Info("Retained mounted pair restored: rider=" + pair.RiderId + ";mount=" + pair.MountId + ";owner=" + pair.OwnerId +
                            "/" + pair.Generation + ";boundary=" + (pair.StagingBoundary ?? Describe(retainedIntentKind)) +
                            ";regroups=" + pair.RegroupAttempts + (beforeCombatJoin ? ";beforeNativeCombatJoin=True" : "") + ".");
                        if (beforeCombatJoin) ObserveFreshTravelRestore(pair, rider, mount);
                        continue;
                    }
                    if (outcome == MountedRetainedRestoreOutcome.RetainedResidue)
                    {
                        // Review finding 1: never reported as a clean dismount. The faulted relationship keeps its exact
                        // cleanup ownership (and its own retry); the latch blocks saving and new native participation.
                        retainedIntent = null;
                        ResetRetainedSettle();
                        latched = true;
                        // Review R3 F6: the protective latch is taken first, from the stored identities if a display name
                        // cannot be read; then (before the combat join) the pairs already restored get their control slots.
                        string described;
                        try { described = DescribePair(rider, mount, pair); }
                        catch (Exception) { described = pair.RiderId + " and " + pair.MountId; }
                        // Review R4 F6: the slots of already restored pairs are replayed even if the latch's report throws.
                        try { LatchRetainedResidue(custody, described, detail); }
                        finally { if (beforeCombatJoin) RestoreRetainedSlots(custody, restored); }
                        return;
                    }
                    // A clean refusal (for example the previous owner identity has not yet retired) is retried while the
                    // bounded patience lasts; afterwards the cleanly dismounted pair is released.
                    if (patienceExpired) dropped.Add(DescribePair(rider, mount, pair) + " (" + detail + ")");
                    else remaining.Add(pair);
                }
                catch (Exception error) when (beforeCombatJoin && !latched)
                {
                    // Review F4: one pair's fault before the combat join leaves that pair to the ordinary restore and never
                    // the others; a pair already restored stays restored and is finalized below with its control slots.
                    try { logger.Exception("Mounted travel arrival pair was not evaluated before the native combat join: " + pair.RiderId + "/" + pair.MountId, error); }
                    catch { }
                    if (!restored.Contains(pair) && !remaining.Contains(pair)) remaining.Add(pair);
                }
            }
            RestoreRetainedSlots(custody, restored);
            RetainedRestoreCount += restored.Count;
            RetainedDropCount += dropped.Count;
            custody.Pairs = remaining.ToArray();
            if (remaining.Count == 0) { retainedIntent = null; ResetRetainedSettle(); }
            if (restored.Count != 0 || dropped.Count != 0)
                Report((restored.Count != 0 ? restored.Count + " mounted relationship" + (restored.Count == 1 ? "" : "s") +
                        (beforeCombatJoin ? " restored on arrival from the world map, before the encounter began," : " restored after " +
                            Describe(retainedIntentKind)) + " without Mount or preparation." : "") +
                    (dropped.Count != 0 ? (restored.Count != 0 ? " " : "") + "Stayed dismounted: " + string.Join(", ", dropped.ToArray()) +
                        ". Mount again when ready." : ""), dropped.Count == 0);
        }

        private void RestoreRetainedSlots(AreaTransfer custody, List<AreaPair> restored)
        {
            if (restored.Count == 0) return;
            var ids = new HashSet<string>(restored.SelectMany(p => new[] { p.RiderId, p.MountId }), StringComparer.Ordinal);
            try { controls.RestorePersistentSlots(custody.Slots.Where(s => ids.Contains(s.ActorId)).ToArray(), false); }
            catch (Exception error) { try { logger.Exception("Mounted control slots were not restored after retained remount", error); } catch { } }
        }

        // Review findings 1 and 4: one restoration attempt for a retained pair through the established lifecycle. The
        // captured owner identity is imported (archive-native worlds), RestoreSavedPair re-attaches without Mount or
        // preparation, captured settled participation is restored, and the import is completed. A failed attempt is
        // classified from the relationship it left: only a fully clean dismount is a CleanRefusal.
        private MountedRetainedRestoreOutcome RestoreRetainedPair(AreaPair pair, UnitEntityData rider, UnitEntityData mount,
            Dictionary<string, UnitEntityData> resolved, bool turnBased, out string detail)
        {
            detail = null;
            GameMountedRelationshipService owner;
            var imported = false;
            try
            {
                // Known issues sprint 3 (review of fe22563a): a pair still held by its earlier owner's stick-movement
                // cleanup is refused cleanly before any boundary is acquired for it.
                if (relationship.PairHeldByDetachedCleanup(rider, mount, pair.OwnerId))
                {
                    detail = MountedCleanupCompletionPolicy.HeldByDetachedCleanupRefusal;
                    return MountedRetainedRestoreOutcome.CleanRefusal;
                }
                if (ArchiveNativeEnabled)
                {
                    // Settled detached owners (this pair's own previous owner included) retire first, so the exact
                    // identity can be imported; an owner that still holds obligations refuses the import cleanly.
                    mountedWorld.ReleaseSettledAdmissions();
                    owner = mountedWorld.CreateRestoredBoundary().Relationship;
                    if (pair.OwnerId != null && pair.Generation > 0)
                    {
                        owner.ImportSavedOwnership(rider, mount, pair.OwnerId, pair.Generation, true);
                        imported = true;
                    }
                }
                else owner = relationship;
            }
            catch (Exception error)
            {
                // Nothing was attached: an import refusal leaves no owner, and the acquired empty boundary is released
                // by the ordinary settled-admission sweep.
                detail = error.Message;
                return MountedRetainedRestoreOutcome.CleanRefusal;
            }
            TransitionResult result = null;
            try
            {
                result = owner.RestoreSavedPair(rider, mount, pair.ProfileId);
                if (result.Succeeded)
                {
                    try
                    {
                        if (pair.Participation != null)
                            unifiedTurn.SnapshotParticipants.Single(p => ReferenceEquals(p.Relationship, owner))
                                .RestoreParticipation(pair.Participation, resolved, turnBased);
                        owner.CompleteSavedParticipationImport();
                        // Travel-encounter repair: RestoreSavedPair raises no MountedPairActivated, and a row adopted from
                        // a world-map save carries no participation, so the pair is armed for paired initiative here, at
                        // once, by the established out-of-combat arming (outside combat only; it grants nothing). Waiting
                        // for the next update could let a native combat start in the same tick find two independent turns.
                        unifiedTurn.SnapshotParticipants.SingleOrDefault(p => ReferenceEquals(p.Relationship, owner))?.ArmRestoredPairOutsideCombat();
                        return MountedRetainedRestoreOutcome.Restored;
                    }
                    catch (Exception participation)
                    {
                        // The pair is attached but its participation import did not complete: never a clean state.
                        detail = "participation import failed after attachment: " + participation.Message;
                        return MountedRetainedRestoreOutcome.RetainedResidue;
                    }
                }
                detail = string.Join("; ", result.Errors);
            }
            catch (Exception error) { detail = error.Message; }
            if (imported) owner.CancelSavedOwnershipImport();
            var runtime = owner.Runtime;
            return MountedRetainedIntentPolicy.ClassifyRestore(false,
                result?.MovementAuthorityResidual ?? false, result?.PresentationResidual ?? false,
                owner.State == RelationshipState.Unmounted,
                runtime != null && runtime.NoPreparedPairResidue,
                runtime != null && !runtime.HasPresentationAttachmentResidue);
        }

        private MountedCombatHoldNotifier combatHoldNotifierInstance;
        private MountedCombatHoldNotifier combatHoldNotifier => combatHoldNotifierInstance ?? (combatHoldNotifierInstance = new MountedCombatHoldNotifier(logger));

        // Cutscene continuity repair: the scene left the mount behind within reach. The mount walks to its rider with an
        // ordinary native move (native pathfinding; never a teleport, never a player order). Out of combat only, at most
        // RegroupMaximumAttempts times, each bounded by RegroupDeadlineSeconds.
        private void StartRegroup(AreaPair pair, UnitEntityData rider, UnitEntityData mount, float separation, double gameSeconds)
        {
            pair.RegroupAttempts++;
            pair.RegroupStartedAt = gameSeconds;
            var move = NewRegroupMove(rider.Position);
            try { mount.Commands.Run(move); }
            catch (Exception error) { logger.Exception("Mounted regroup move was not issued", error); }
            pair.RegroupMove = mount.Commands.Contains(move) ? move : null;
            SceneRegroupCount++;
            logger.Info("Retained mounted pair regroups natively: rider=" + pair.RiderId + ";mount=" + pair.MountId +
                ";separation=" + separation.ToString("0.0") + ";attempt=" + pair.RegroupAttempts + ";issued=" + (pair.RegroupMove != null) + ".");
        }

        // Known issues sprint 3 (M04): no player gave this order, so it carries no destination marker. Native shows a
        // marker for any directly controllable unit's UnitMoveTo that asks for one, and UnitMoveTo asks by default.
        internal static UnitMoveTo NewRegroupMove(UnityEngine.Vector3 destination) =>
            new UnitMoveTo(destination, MountedSceneContinuityPolicy.RegroupApproachRadiusMetres)
            {
                ShowTargetMarker = MountedDestinationMarkerPolicy.UnorderedMountMoveShowsMarker
            };

        private void InterruptRegroups(AreaTransfer custody, Game game, string reason)
        {
            foreach (var pair in custody.Pairs)
            {
                var move = pair.RegroupMove;
                pair.RegroupMove = null;
                if (move == null || move.IsFinished) continue;
                var mount = ResolveUnique(game, pair.MountId);
                if (mount != null && mount.Commands.Contains(move)) move.Interrupt();
                logger.Info("Retained mounted regroup stopped because " + reason + ": rider=" + pair.RiderId + ";mount=" + pair.MountId + ".");
            }
        }

        private void LatchRetainedResidue(AreaTransfer custody, string pair, string detail)
        {
            failedAreaTransfer = custody;
            areaRestoreFailure = "Retained mounted restoration left owned state for " + pair + " (" + detail + ").";
            Report(areaRestoreFailure + " Its cleanup ownership is retained; saving and new native participation remain blocked; load a valid save to resume.");
        }

        private static bool PermanentlyIneligible(MountedPairCandidate candidate) =>
            candidate != null && (!candidate.ExactReciprocalCompanionRelationship ||
                !candidate.RiderIsAliveAndConscious || !candidate.MountIsAliveAndConscious);

        // Cancels the retained intent; the affected pairs simply stay dismounted. Touches no native state except stopping
        // this custody's own regroup walk, if one is still running.
        internal void DropRetainedIntent(string reason)
        {
            var custody = retainedIntent;
            if (custody == null) return;
            try { InterruptRegroups(custody, Game.Instance, "the retained intent was cancelled"); }
            catch (Exception error) { logger.Exception("Mounted regroup was not stopped", error); }
            retainedIntent = null;
            ResetRetainedSettle();
            RetainedDropCount += custody.Pairs.Length;
            if (custody.Pairs.Length != 0)
                Report("Automatic remount cancelled because " + reason + "; " + custody.Pairs.Length + " pair" +
                    (custody.Pairs.Length == 1 ? " stays" : "s stay") + " dismounted. Mount again when ready.");
        }

        internal int RetainedExplicitReleaseCount { get; private set; }

        // Known issues S02: the pair-dismount notification of this world (raised before the dismount runs). An explicit
        // player dismount ends the retained intent of exactly that pair, so a restoration still pending for it (not yet
        // settled, or held through an encounter, after the player mounted it again) can never re-attach it. Every other trigger is the
        // mod's own suspension or cleanup and changes nothing here. A notification handler never throws.
        private void ObservePairDismounting(GameMountedRelationshipService owner, CleanupTrigger trigger)
        {
            try
            {
                if (retainedIntent == null || !MountedRetainedIntentPolicy.ReleasedByDismount(trigger)) return;
                ReleaseRetainedPair(owner?.Rider?.UniqueId, owner?.Mount?.UniqueId, "the player dismounted the pair");
            }
            catch (Exception error)
            {
                try { logger.Exception("Retained mounted intent was not released at an explicit dismount", error); } catch { }
            }
        }

        // Releases only the rows that share an actor with the given pair; every other retained pair keeps its custody,
        // its settle state and its patience.
        private void ReleaseRetainedPair(string riderId, string mountId, string reason)
        {
            var custody = retainedIntent;
            if (custody == null) return;
            var released = custody.Pairs.Where(p => MountedRetainedIntentPolicy.SharesActor(p.RiderId, p.MountId, riderId, mountId)).ToArray();
            if (released.Length == 0) return;
            var actors = new HashSet<string>(released.SelectMany(p => new[] { p.RiderId, p.MountId }), StringComparer.Ordinal);
            foreach (var pair in released)
            {
                var move = pair.RegroupMove;
                pair.RegroupMove = null;
                try { if (move != null && !move.IsFinished) move.Interrupt(); }
                catch (Exception error) { logger.Exception("Mounted regroup was not stopped", error); }
            }
            custody.Pairs = custody.Pairs.Where(p => !released.Contains(p)).ToArray();
            custody.Slots = custody.Slots.Where(s => !actors.Contains(s.ActorId)).ToArray();
            RetainedDropCount += released.Length;
            RetainedExplicitReleaseCount += released.Length;
            if (custody.Pairs.Length == 0) { retainedIntent = null; ResetRetainedSettle(); }
            logger.Info("Retained mounted intent released because " + reason + ": " +
                string.Join(", ", released.Select(p => "rider=" + p.RiderId + ";mount=" + p.MountId).ToArray()) +
                "; nothing is re-attached automatically.");
        }

        // Review finding 2: the retained (physically suspended) pairs of this world for the save header barrier, as
        // their own record. Pairs physically mounted at the barrier belong to the kmc-mounted-state member alone.
        // A record that cannot be encoded is left out (the pair then reloads dismounted) rather than failing the save.
        private string CaptureRetainedIntentRecord()
        {
            try
            {
                var game = Game.Instance;
                var player = game?.Player;
                var area = game?.CurrentlyLoadedArea;
                if (!Enabled || player == null || area == null) return null;
                // Second owner review finding 1: an in-flight transfer contributes its suspended rows only before its
                // arrival is attempted. Afterwards retainedIntent is the authoritative unresolved set: restored pairs are
                // physically mounted (kmc-mounted-state), dropped and retired pairs are not pending.
                var retained = retainedIntent != null && ReferenceEquals(retainedIntent.World.Target, player) &&
                    retainedIntent.CampaignId == player.GameId ? retainedIntent : null;
                var transfer = areaTransfer != null && ReferenceEquals(areaTransfer.World.Target, player) ? areaTransfer : null;
                var transferPending = transfer != null && !transfer.Lifecycle.ResumeAttempted;
                // Review R1: an arrival placement travels only with a row of the retained custody, never with a row of a
                // transfer still in flight; the capture conversion keeps it only for the area it was observed in.
                var rows = MountedRetainedIntentCapture.PendingRows(ToRecords(retained?.Pairs, true), ToRecords(transfer?.Pairs, false),
                    !transferPending).ToArray();
                // KI08A: in an encounter's area only a pair that rode in is saved with its arrival placement.
                var encounterArea = game.State?.LoadedAreaState?.Encounter != null;
                foreach (var pair in retained?.Pairs ?? new AreaPair[0])
                    if (!MountedTravelEncounterPolicy.SavesArrivalPlacement(pair.RodeMounted && !pair.ScenePlacedInFlight, encounterArea))
                        foreach (var row in rows) if (row.RiderId == pair.RiderId) row.Arrival = null;
                var kind = MountedRetainedIntentCapture.Kind(retainedIntentKind, transferPending && transfer.Pairs.Length != 0,
                    transfer?.NonPhysicalDestination, transfer?.CarriedKind ?? MountedRetainedIntentKind.WorldMapTravel,
                    savingDepartureMap: transferPending && transfer.NonPhysicalDestination == MountedRetainedIntentKind.KingdomManagement &&
                        transfer.DepartureAreaId == area.AssetGuidThreadSafe && IsWorldMapArea(area));
                var mounted = new HashSet<string>(WorldRelationships.Where(r => r.State == RelationshipState.Mounted)
                    .SelectMany(r => new[] { r.Rider?.UniqueId, r.Mount?.UniqueId }).Where(id => id != null), StringComparer.Ordinal);
                // Second owner review finding 3: the retained pairs' own control rows travel with their intent.
                var slotRows = (retained?.Slots ?? new SavedMountedSlot[0]).Concat(transferPending ? transfer.Slots : new SavedMountedSlot[0])
                    .Select(s => new MountedRetainedIntentSlotRecord { ActorId = s.ActorId, Index = s.Index, Kind = s.Kind });
                var text = MountedRetainedIntentCapture.SaveText(player.GameId, area.AssetGuidThreadSafe,
                    game.TimeController.GameTime.Ticks, kind, rows, mounted, slotRows);
                if (text == null) return null;
                RetainedSavedCount++;
                return text;
            }
            catch (Exception error)
            {
                logger.Exception("Retained mounted intent was not written into this save", error);
                return null;
            }
        }

        // The two projections between a custody row and a save row. Every decision about what a row may carry is in
        // the Domain (MountedRetainedIntentCapture.Row, MountedRetainedIntentAdoption.Pairs); these only copy fields.
        private static IEnumerable<MountedRetainedIntentPairRecord> ToRecords(IEnumerable<AreaPair> pairs, bool retainedCustody) =>
            (pairs ?? Enumerable.Empty<AreaPair>()).Select(p => MountedRetainedIntentCapture.Row(
                p.RiderId, p.MountId, p.ProfileId, p.OwnerId, p.Generation, p.Arrival, retainedCustody));

        // KI08A: a save of the encounter's own arrival proves the same as the arrival itself. The mark is only written here
        // and spent by the same evaluation before the native combat join; the load that reads the save again marks again.
        private void MarkLoadedTravelArrival(Game game, MountedRetainedIntentKind kind, AreaPair pair)
        {
            if (pair.Arrival == null) return;
            var encounter = game.State?.LoadedAreaState?.Encounter;
            var area = game.CurrentlyLoadedArea?.AssetGuidThreadSafe;
            var rider = ResolveUnique(game, pair.RiderId); var mount = ResolveUnique(game, pair.MountId);
            var present = rider != null && mount != null;
            var stands = present && MountedRetainedIntentPolicy.StandsAtArrivalPlacement(pair.Arrival, area, true,
                rider.Position.x, rider.Position.y, rider.Position.z, mount.Position.x, mount.Position.y, mount.Position.z);
            var marked = MountedTravelEncounterPolicy.MarksLoadedArrival(kind, stands, encounter != null, encounter?.RestStatus != null,
                game.Player.IsInCombat, present && rider.IsInCombat, present && mount.IsInCombat);
            if (marked) { pair.FreshTravelTransfer = loadSequence; pair.FreshTravelAreaId = area; FreshTravelArrivalMarkCount++; freshTravelWaits = 0; }
            TraceFreshTravelPair(pair, "loaded with its arrival placement; stands there=" + stands + "; encounter=" + (encounter != null) +
                "; camp=" + (encounter?.RestStatus != null) + "; " + (marked ? "restores before the encounter begins" : "keeps the ordinary remount"));
        }

        private static AreaPair[] ToAdoptedPairs(IEnumerable<MountedRetainedIntentPairRecord> adopted) =>
            (adopted ?? Enumerable.Empty<MountedRetainedIntentPairRecord>()).Select(p => new AreaPair { RiderId = p.RiderId,
                MountId = p.MountId, ProfileId = p.ProfileId, OwnerId = p.OwnerId, Generation = p.Generation, Carried = true,
                Arrival = p.Arrival }).ToArray();

        private void ClearPendingLoadedRetainedIntent() { pendingLoadedRetainedIntent = null; pendingLoadedRetainedSequence = -1; }

        // Read at load selection: accepted only for the selected campaign and area; adopted at native arrival.
        private void SelectRetainedIntentRecord(SaveInfo save)
        {
            ClearPendingLoadedRetainedIntent();
            try
            {
                var text = NativeMountedSaveStorage.ReadRetainedIntent(save.Saver);
                if (text == null) return;
                var record = MountedRetainedIntentRecord.Decode(text);
                if (record.CampaignId != save.GameId || record.AreaId != save.Area?.AssetGuidThreadSafe)
                {
                    logger.Warning("Saved retained mounted intent belongs to a different campaign or area; it is ignored.");
                    return;
                }
                pendingLoadedRetainedIntent = record;
                pendingLoadedRetainedSequence = loadSequence;
            }
            catch (Exception error) { logger.Exception("Saved retained mounted intent could not be read; the pairs load dismounted", error); }
        }

        // Native OnAreaLoaded of the selected load: the exact saved world (campaign, area and native game time) adopts
        // the record as retained intent. A world-map save keeps it until the next local arrival; a local save restores
        // it in ordinary play. A pair also present in the mounted-state member is never adopted twice.
        internal void AdoptLoadedRetainedIntent()
        {
            var record = pendingLoadedRetainedIntent;
            var sequence = pendingLoadedRetainedSequence;
            if (record == null) return;
            ClearPendingLoadedRetainedIntent();
            // Only the exact load that selected the record, still current, may adopt it.
            if (!MountedRetainedIntentAdoption.SelectingLoadIsCurrent(sequence, restoreLoad != null, restoreLoad?.Sequence ?? -1, loadSequence))
            {
                logger.Warning("Saved retained mounted intent belongs to a replaced or cancelled load; it is ignored.");
                return;
            }
            try
            {
                var game = Game.Instance;
                var player = game?.Player;
                if (!Enabled || player == null ||
                    !record.MatchesLoadedWorld(player.GameId, game.CurrentlyLoadedArea?.AssetGuidThreadSafe, game.TimeController.GameTime.Ticks))
                {
                    logger.Warning("Saved retained mounted intent does not match the loaded world; it is ignored.");
                    return;
                }
                var archived = new HashSet<string>((LoadedArchiveData?.Pairs ?? new SavedMountedPair[0])
                    .SelectMany(p => new[] { p?.Rider?.Id, p?.Mount?.Id }).Where(id => id != null), StringComparer.Ordinal);
                // Review R1: the adopted rows keep exactly what the record holds for them, an arrival placement included
                // when (and only when) the save carried one.
                var adopted = MountedRetainedIntentAdoption.Pairs(record, player.GameId, game.CurrentlyLoadedArea?.AssetGuidThreadSafe,
                    game.TimeController.GameTime.Ticks, archived);
                var pairs = ToAdoptedPairs(adopted);
                if (pairs.Length == 0) return;
                // A kingdom save keeps the rider's provenance on return to the map. A fresh encounter still
                // requires a separate departure from the actual world map with WorldMapTravel custody.
                foreach (var pair in pairs)
                {
                    pair.RodeMounted = MountedRetainedIntentCapture.RodeMounted(record.Kind);
                    MarkLoadedTravelArrival(game, record.Kind, pair);
                }
                retainedIntent = new AreaTransfer { World = new WeakReference(player), CampaignId = player.GameId, AreaId = record.AreaId,
                    Pairs = pairs, Slots = MountedRetainedIntentAdoption.Slots(record, adopted)
                        .Select(s => new SavedMountedSlot { ActorId = s.ActorId, Index = s.Index, Kind = s.Kind }).ToArray() };
                retainedIntentKind = record.Kind;
                ResetRetainedSettle();
                RetainedAdoptedCount++;
                Report(pairs.Length + " mounted relationship" + (pairs.Length == 1 ? "" : "s") + " saved during " + Describe(record.Kind) +
                    " will remount " + (NonPhysicalDestination(game.CurrentlyLoadedArea).HasValue
                        ? "on arrival in the next local area." : "when ordinary play resumes."), true);
            }
            catch (Exception error) { logger.Exception("Saved retained mounted intent was not adopted; the pairs stay dismounted", error); }
        }

        // A camp assembly (the native RestGroupCommand of the camp interaction) is still gathering the party.
        private static bool CampAssemblyPending(AreaTransfer custody, Game game)
        {
            if (custody == null || game?.State?.Units == null) return false;
            foreach (var pair in custody.Pairs)
                foreach (var id in new[] { pair.RiderId, pair.MountId })
                {
                    var unit = ResolveUnique(game, id);
                    var group = unit?.Commands?.GroupCommand;
                    if (group is RestGroupCommand && !group.IsFinished) return true;
                }
            return false;
        }

        private bool InAnyRelationship(UnitEntityData rider, UnitEntityData mount)
        {
            foreach (var r in WorldRelationships)
                if (r.State != RelationshipState.Unmounted &&
                    (ReferenceEquals(r.Rider, rider) || ReferenceEquals(r.Mount, mount) || ReferenceEquals(r.Rider, mount) || ReferenceEquals(r.Mount, rider)))
                    return true;
            return false;
        }

        private static UnitEntityData ResolveUnique(Game game, string id)
        {
            if (game?.State?.Units == null || game.Player == null || string.IsNullOrEmpty(id)) return null;
            var matches = game.State.Units.Concat(game.Player.AllCharacters).Where(u => u != null && u.UniqueId == id).Distinct().Take(2).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }

        internal static bool IsWorldMapArea(Kingmaker.Blueprints.Area.BlueprintArea area)
        {
            return area != null && MountedRetainedIntentPolicy.IsWorldMapArea(area.HasCustomUI,
                area.CustomUIScene != null ? area.CustomUIScene.SceneName : null, SceneName.CustomUIGlobalMap);
        }

        private static MountedRetainedIntentKind? NonPhysicalDestination(Kingmaker.Blueprints.Area.BlueprintArea area)
        {
            if (area == null || !area.HasCustomUI || area.CustomUIScene == null) return null;
            if (IsWorldMapArea(area)) return MountedRetainedIntentKind.WorldMapTravel;
            var scene = SceneName.GetCustomUIName(area.CustomUIScene.SceneName);
            if (MountedRetainedIntentPolicy.IsKingdomArea(scene, SceneName.KingdomUi, SceneName.CityBuilderUi))
                return MountedRetainedIntentKind.KingdomManagement;
            return null;
        }

        private static bool SameNavmeshArea(UnitEntityData rider, UnitEntityData mount)
        {
            try { return Kingmaker.View.ObstacleAnalyzer.GetArea(rider.Position) == Kingmaker.View.ObstacleAnalyzer.GetArea(mount.Position); }
            catch (Exception) { return false; }
        }

        // Review finding 4 (first review): patience counts only continuous settled ordinary play of the current custody.
        private void ResetRetainedSettle()
        {
            retainedSettledFrames = 0; retainedSettledSince = -1f;
            if (retainedIntent == null) return;
            foreach (var pair in retainedIntent.Pairs) { pair.EligibleSince = -1f; pair.StagingOwnedSince = -1d; }
        }

        private static string DescribePair(UnitEntityData rider, UnitEntityData mount, AreaPair pair) =>
            (rider?.CharacterName ?? pair.RiderId) + " and " + (mount?.CharacterName ?? pair.MountId);

        private static string Describe(MountedRetainedIntentKind kind)
        {
            switch (kind)
            {
                case MountedRetainedIntentKind.Camp: return "camping";
                case MountedRetainedIntentKind.WorldMapTravel: return "world-map travel";
                case MountedRetainedIntentKind.KingdomManagement: return "kingdom management";
                default: return "scene staging";
            }
        }
    }
}
