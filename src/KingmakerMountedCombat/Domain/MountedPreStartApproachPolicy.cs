using System;

namespace KingmakerMountedCombat.Domain
{
    public enum MountedEarlyStriker
    {
        None,
        Rider,
        Mount
    }

    public enum MountedPreStartApproachAction
    {
        // Nothing to do (no pre-start approach applies, or nothing is live).
        None,
        // Submit the pair command's exact delegated mount move toward the target.
        Issue,
        // The live delegated move continues.
        Keep,
        // Release the live delegated move exactly (range reached, approach no longer lawful, or the order is leaving).
        Stop,
        // Release the live move and submit a new one toward the target's new position.
        Reissue,
        // Not now: foreign work holds the mount, or a failed route is waiting for its retry time.
        Wait
    }

    // MMR-05 (review R3-F1). Native UnitActionController.TickCommand (2.1.7b) ticks an unstarted command's approach while
    // ShouldStartCommand still refuses it (preparation, initiative wait via CanActInCombat, Standard cooldown, busy hands):
    // an unmounted attacker walks toward its target during its cooldown and swings once it is both close and ready. The pair
    // command is that unstarted command in the rider's Standard slot; its approach is the mount's movement, so while native
    // has not started it, the same native TickApproaching drives this decision for the pair command's own delegated move.
    // Native alone still decides the start, the attack and its expenditure; nothing here starts, readies or spends anything.
    public static class MountedPreStartApproachPolicy
    {
        // alpha.8 playtest (section 3): a real-time strike queued before readiness stops its carrier at the first legal position and
        // used to wait there in whatever heading the route ended, turning only at native start (StartChildAttack). While it waits
        // stationary and admitted, the mount is turned toward the live target through native LookAt (DesiredOrientation, the unit's
        // normal turn rate; never ForceLookAt). Nothing turns during travel (a live carrier or native approach, or a moving mount), and
        // a new move or Stop ends the command, so the facing stops with it.
        public static bool FacesTargetWhileWaiting(bool admissible, bool started, bool finished, bool carrierLive, bool nativeApproaching,
            bool mountMoving, bool targetValid) =>
            admissible && !started && !finished && !carrierLive && !nativeApproaching && !mountMoving && targetValid;

        // Kingmaker orientation is the yaw of Quaternion.Euler(0, orientation, 0): forward is (sin, 0, cos). The signed smallest
        // difference, in degrees, between a heading and the direction toward a target offset (dx, dz).
        public static float HeadingError(float orientationDegrees, float dx, float dz)
        {
            if (dx == 0f && dz == 0f) return 0f;
            var desired = (float)(Math.Atan2(dx, dz) * 180.0 / Math.PI);
            var delta = (desired - orientationDegrees) % 360f;
            if (delta > 180f) delta -= 360f;
            if (delta < -180f) delta += 360f;
            return delta;
        }

        // Bounded retries of a route that finished without reaching legal range before native starts the command; after
        // that the started command's own bounded approach decides (its ApproachFailure terminal).
        public const int MaximumFailedRoutes = 3;
        public const double RetrySeconds = 1d;

        public static MountedPreStartApproachAction Decide(
            bool commandInSlot,
            bool realTime,
            bool approachPermitted,
            bool commandStarted,
            bool commandFinished,
            bool targetPerceived,
            bool movementForbidden,
            bool strikeAdmissibleNow,
            bool moveLive,
            bool moveOwnsMountSlot,
            bool targetDisplaced,
            bool mountSlotsFree,
            int failedRoutes,
            bool retryDue)
        {
            // A queued command is never ticked by native (UnitActionController walks Commands.Raw only), exactly as an
            // unmounted attacker's queued UnitAttack does not move until queue promotion places it in a slot.
            var applies = commandInSlot && realTime && approachPermitted && !commandStarted && !commandFinished && targetPerceived && !movementForbidden;
            if (!applies) return moveLive ? MountedPreStartApproachAction.Stop : MountedPreStartApproachAction.None;
            // In legal range: hold position, as an unmounted attacker stops at its approach radius and waits to start.
            if (strikeAdmissibleNow) return moveLive ? MountedPreStartApproachAction.Stop : MountedPreStartApproachAction.None;
            if (moveLive)
            {
                // A live move that no longer owns the mount's Move slot is not ours to drive further.
                if (!moveOwnsMountSlot) return MountedPreStartApproachAction.Stop;
                return targetDisplaced ? MountedPreStartApproachAction.Reissue : MountedPreStartApproachAction.Keep;
            }
            if (!mountSlotsFree) return MountedPreStartApproachAction.Wait;
            if (failedRoutes >= MaximumFailedRoutes) return MountedPreStartApproachAction.None;
            return failedRoutes == 0 || retryDue ? MountedPreStartApproachAction.Issue : MountedPreStartApproachAction.Wait;
        }

        // Review R3-F1: which actor's strike an out-of-reach melee order is dispatched for while no actor is strike-ready.
        // An explicit horse order is the horse's; an ordinary order is the rider's when the rider may make it (melee, no
        // restriction, able to act and attack), otherwise the horse's when the horse may; else none.
        public static MountedEarlyStriker SelectStriker(bool explicitMountOrder, bool riderMayStrike, bool mountMayStrike) =>
            explicitMountOrder ? (mountMayStrike ? MountedEarlyStriker.Mount : MountedEarlyStriker.None) :
            riderMayStrike ? MountedEarlyStriker.Rider : MountedEarlyStriker.None;

        // The first rider order can occupy its native slot while the rider cools down, even in reach.
        // After an attack dispatched, leave an in-range slot free for the next ready member of the pair.
        // Outside strike range, a waiting attack can drive its legal pre-start approach.
        public static bool DispatchBeforeStrikeReadiness(
            bool realTime,
            bool strikerSelected,
            bool movementForbidden,
            bool plannedStrikeAdmissibleNow,
            bool riderStandardReady,
            bool mountReadyToDispatch,
            bool firstRiderOrder = false) =>
            realTime && strikerSelected && !movementForbidden && !riderStandardReady && !mountReadyToDispatch &&
            (!plannedStrikeAdmissibleNow || firstRiderOrder);
    }
}
