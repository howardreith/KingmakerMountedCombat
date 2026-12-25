using System;

namespace KingmakerMountedCombat.Domain
{
    // How a request reaches a pair container while a charge owner exists. Native UnitCommands has three separate routes, and only
    // an admitted public Run can displace anything: it may still merge or queue, and a later gate can still refuse it.
    public enum MountedChargeRequestRoute
    {
        Run,
        Enqueue,
        QueuePromotion
    }

    public enum MountedChargeRequestDecision
    {
        Pass,
        Refuse,
        RefuseMountEnqueue,
        RefuseStarting,
        ReturnToQueue,
        DrainThenPass,
        DrainThenRefuse,
        DrainElseReturnToQueue,
        HoldUntilOver
    }

    // What a request that is not the charge's own asks for, while the charge is under way.
    public enum MountedChargeOrderKind
    {
        // A scene's command, a group or area command, an attack of opportunity, a dismount, or work of this mod: never held.
        Passing,
        Attack,
        Stick,
        QuickAbility,
        Order
    }

    // No outcome of a live charge is destructive: cleanup belongs to the charge's own terminal, reached when native Run actually
    // displaces it or a deliberate Stop ends it. Only a charge already over may be drained here.
    public static class MountedChargeRequestPolicy
    {
        public static MountedChargeRequestDecision Decide(MountedChargeRequestRoute route, bool ownedRequest, bool chargeLive,
            bool attackWaitingInQueue, bool mountContainer, bool brainProposal, bool mountRunWouldQueue = false, bool waitsForCharge = false)
        {
            if (!chargeLive)
            {
                if (ownedRequest) return MountedChargeRequestDecision.DrainThenRefuse; // A retired shell or carrier may never resume.
                return route == MountedChargeRequestRoute.QueuePromotion
                    ? MountedChargeRequestDecision.DrainElseReturnToQueue
                    : MountedChargeRequestDecision.DrainThenPass;
            }

            if (ownedRequest) return MountedChargeRequestDecision.Pass;
            // Native removed a promotion from the queue before asking; refusing it would lose the order.
            if (route == MountedChargeRequestRoute.QueuePromotion) return MountedChargeRequestDecision.ReturnToQueue;
            if (brainProposal) return MountedChargeRequestDecision.Refuse;
            if (waitsForCharge) return MountedChargeRequestDecision.HoldUntilOver;
            // Native Run clears the queue that holds the waiting attack, so nothing may race the shell's few frames.
            if (attackWaitingInQueue) return MountedChargeRequestDecision.RefuseStarting;
            // A carrier's own native Run clears the mount's queue, so an order accepted here would be dropped silently. A Run that
            // native would queue first marks the carrier to end, so it is the same request and is refused before that mark.
            if (mountContainer && (route == MountedChargeRequestRoute.Enqueue || mountRunWouldQueue)) return MountedChargeRequestDecision.RefuseMountEnqueue;
            return MountedChargeRequestDecision.Pass;
        }

        // Paid and running, as an ordinary Charge that has started. Until then, and while an opener waits for its initiative or its
        // turn, a new order or a Stop ends it as before.
        public static bool UnderWay(bool chargeLive, bool attackIssued, bool paid, bool openerWaits) =>
            chargeLive && (attackIssued || paid) && !openerWaits;

        // A new order given during the run waits behind it, as it does behind the ordinary Charge. Only a quick ability that needs no
        // step goes beside it, and only once the attack has left the queue, which native Run would clear.
        public static bool WaitsForCharge(MountedChargeRequestRoute route, MountedChargeOrderKind kind, bool inReach, bool attackWaitingInQueue)
        {
            if (route != MountedChargeRequestRoute.Run || kind == MountedChargeOrderKind.Passing) return false;
            return kind != MountedChargeOrderKind.QuickAbility || !inReach || attackWaitingInQueue;
        }

        // The battle is often over because the charge won it, and the pair still goes where it was sent. Every other boundary drops the order.
        public static bool OutlivesCancellation(string reason) =>
            reason == "combat ended" || reason == "unit left combat" || reason == "party combat ended";

        // Why the waiting order can no longer be given, or null. An order from a turn is good for that turn, or for the time after the battle.
        public static string LostBecause(bool pairCanTakeIt, bool worldLoading, bool sceneMayOrder, bool turnBased, bool sameTurn) =>
            !pairCanTakeIt ? "the pair cannot take it" : worldLoading ? "the area changed" : sceneMayOrder ? "a scene began" :
            turnBased && !sameTurn ? "the turn is over" : null;

        // One party click visits both bodies: the mount's part is dropped, because the pair's attack is the rider's order. The mount alone
        // selected can be given an order only turn-based; in real time the ordinary route answers with its message.
        public static MountedChargeOrderKind MountAttack(bool riderSelected, bool turnBased) =>
            riderSelected || turnBased ? MountedChargeOrderKind.Attack : MountedChargeOrderKind.Passing;
    }

    // The forced lane's body rule. Pure over a navmesh probe, so the mount's width and the sampling are one tested decision.
    public static class MountedChargeLane
    {
        private const float FlankShare = 0.8f;

        // Both flanks up to the landing point, which is always sampled: that is the footprint the mount will occupy. Ground the mount
        // stands on now is not asked. flankClear(along, lateral) reads the navmesh on both sides, at that distance along the line.
        public static bool Clear(float total, float reach, float corpulence, Func<float, float, bool> flankClear)
        {
            var landing = total - reach;
            // A stop inside the body's own length stands on ground it already occupies. The native landing check still reads other units.
            if (landing <= corpulence) return true;
            var lateral = corpulence * FlankShare;
            var step = Math.Max(corpulence * 0.5f, 0.25f);
            for (var along = corpulence; along < landing; along += step)
                if (!flankClear(along, lateral)) return false;
            return flankClear(landing, lateral);
        }

        // A forced line is installed only here: asking this first is what keeps a re-force from running on an unread lane.
        public static bool MustAuthorizeReforce(bool carrierAlive, bool forceMode, bool pathPresent) =>
            carrierAlive && !(forceMode && pathPresent);
    }
}