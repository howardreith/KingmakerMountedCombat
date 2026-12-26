using System;

namespace KingmakerMountedCombat.Domain
{
    // What a charge's forced travel costs the mount. The native shell pays for the rider and stock forced travel costs its
    // mover nothing beyond that shell; the pair records the travel on the mount so that no ordinary movement follows it
    // (MountedMovementState.ForcedTravelRecorded). The record must not take the Standard the mount strikes with:
    // - native reads MoveAction above three seconds as a spent Standard, so the debit stops there;
    // - on a restricted turn of the surprise round any Move at all spends the one action, so nothing is debited.
    // A staggered mount keeps the debit: it is restricted by its own condition and the charge was its one action.
    public static class MountedChargeTravelPolicy
    {
        public const float OneMoveSeconds = 3f;

        public static float MoveDebit(float travelled, float moveUsed, bool surpriseRestricted, bool staggered)
        {
            if (surpriseRestricted && !staggered) return 0f;
            return Math.Min(travelled, Math.Max(0f, OneMoveSeconds - moveUsed));
        }
    }

    // Why native restricts an actor's turn to one action, or null.
    public static class MountedTurnRestriction
    {
        public static string Describe(bool restricted, bool surpriseRound, bool staggered)
        {
            if (!restricted) return null;
            return surpriseRound ? staggered ? "surprise round and staggered" : "surprise round" : staggered ? "staggered" : "unknown";
        }

        // The log text runs inside native turn preparation: a read that throws costs the text and nothing else.
        public static string Guarded(Func<string> describe)
        {
            try { return ";" + describe(); }
            catch (Exception) { return string.Empty; }
        }
    }

    // Where one accepted pair command came from, for the log only.
    public enum MountedOrderOrigin
    {
        PlayerClick,
        // The same order's next command: the partner's attack, or the real-time repetition.
        PairFollowThrough,
        // The mount's one attack after a delivered Mounted Charge.
        ChargeFollowThrough,
        CarriedPastFallenTarget,
        PartyBrain
    }

    public static class MountedOrderOriginPolicy
    {
        public static MountedOrderOrigin Resolve(bool automatic, bool carriedPastFallenTarget, bool chargeFollowThrough, bool alreadyDispatched)
        {
            if (automatic) return MountedOrderOrigin.PartyBrain;
            if (carriedPastFallenTarget) return MountedOrderOrigin.CarriedPastFallenTarget;
            if (chargeFollowThrough) return MountedOrderOrigin.ChargeFollowThrough;
            return alreadyDispatched ? MountedOrderOrigin.PairFollowThrough : MountedOrderOrigin.PlayerClick;
        }

        public static string Text(MountedOrderOrigin origin)
        {
            switch (origin)
            {
                case MountedOrderOrigin.PlayerClick: return "player-click";
                case MountedOrderOrigin.PairFollowThrough: return "pair-follow-through";
                case MountedOrderOrigin.ChargeFollowThrough: return "charge-follow-through";
                case MountedOrderOrigin.CarriedPastFallenTarget: return "carried-past-fallen-target";
                default: return "party-brain";
            }
        }
    }

    public struct MountedChargeFollowThroughFacts
    {
        // The rider's own charge strike was released, and nothing cancelled, replaced or faulted the command.
        public bool RiderStrikeDelivered, ChargeCancelled;
        public bool SamePair, SameCombatMode, RiderTurnLive, MountSharesTurn;
        // A newer player order already owns the pair.
        public bool NewerOrder;
        // The mount's own attack of opportunity waits in its queue. Its strike after the charge would clear it.
        public bool MountReactionWaits;
        // What ended the charge's ownership when it was not its own ordinary completion (Stop, a save, an area change).
        public string EndedBy;
    }

    // Whether a drained charge hands its order to the mount. Null: it does. Otherwise the reason its strike is skipped.
    // The mount's reach, capability and Standard are the ordinary pair order's own checks and are not repeated here.
    public static class MountedChargeFollowThroughPolicy
    {
        // What released a finished charge. A brain command arriving in the same tick is not the player's newer order.
        public const string OrdinaryUpdate = "bounded-update";
        public const string TerminalSweep = "terminal sweep";
        public const string OverNewRequest = "charge-over-new-request";
        public const string OverSuccessor = "charge-over-successor";
        public const string OverAutomaticRequest = "charge-over-automatic-request";
        // An attack of opportunity the game made: no order either, and named apart so that the log can show that it happened.
        public const string OverReaction = "charge-over-reaction";

        // One combat round and a frame's margin: every Standard spent before the charge has recovered by then.
        public const double MaximumWaitSeconds = 6.5d;

        public const string OutOfMountReach = "the target is out of the mount's reach";

        public static string OutOfMountReachFeedback(string mountDisplayName) =>
            mountDisplayName + " cannot reach the charge's target from here and does not attack.";

        // The rider's strike is admitted a few centimetres (RangeTolerance) beyond the reach the mount's own needs. A charge that ends its
        // run inside them leaves the mount just short of a target it stands beside. So the run, while it lasts, goes on over that strip and
        // no farther: a pair stopped by a reach weapon stands beyond it and does not walk closer. The limit keeps a run that makes no
        // headway from holding the rider's strike back.
        public const int MaximumReachTicks = 3;

        public static bool RunsOnIntoMountReach(bool running, float distance, float mountReach, int ticksSoFar) =>
            running && ticksSoFar < MaximumReachTicks && distance > mountReach && distance <= mountReach + MountedCombatSpatialPolicy.RangeTolerance;

        public static bool WaitExpired(double seconds) => !(seconds >= 0d && seconds <= MaximumWaitSeconds);

        public static bool IsNewerOrder(string trigger) => trigger == OverNewRequest || trigger == OverSuccessor;

        public static string EndedBy(string trigger) => IsNewerOrder(trigger) || trigger == OrdinaryUpdate || trigger == TerminalSweep ||
            trigger == OverAutomaticRequest || trigger == OverReaction ? null : string.IsNullOrEmpty(trigger) ? "an unnamed boundary" : trigger;

        public static string SkipReason(MountedChargeFollowThroughFacts facts)
        {
            if (facts.ChargeCancelled) return "the charge was cancelled";
            if (!facts.RiderStrikeDelivered) return "the rider's strike was not delivered";
            if (facts.NewerOrder) return "a newer order";
            if (facts.MountReactionWaits) return "the mount's own attack of opportunity waits";
            if (facts.EndedBy != null) return "ended by " + facts.EndedBy;
            if (!facts.SamePair) return "the pair is no longer mounted";
            if (!facts.SameCombatMode) return "the combat mode changed";
            if (!facts.RiderTurnLive) return "the rider's turn ended";
            return facts.MountSharesTurn ? null : "the mount takes its own separate turn";
        }
    }
}
