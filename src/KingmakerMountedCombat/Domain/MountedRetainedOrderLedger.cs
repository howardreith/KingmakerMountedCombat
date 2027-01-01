using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // Where native accepted a command into a pair actor's container (UnitCommands, Kingmaker 2.1.7b): a slot (the private
    // Run overload 060026B3 placed it, reached by the public Run, queue promotion and a custom ExecuteBefore) or the queue
    // (AddToQueueInternal 060026B8, reached by AddToQueue/AddToQueueFirst, Run's queue-instead path and custom handlers).
    // A refused submission (unconscious owner, foreign executor, a KMC admission refusal) or a merge into an already
    // running command reaches neither, so it is never observed as new work.
    public enum MountedAcceptedWorkRoute
    {
        Slot,
        Queue,
        // Native queue promotion (private Run with fromQueue): the same command, already accepted into the queue earlier.
        Promotion
    }

    // Where the private Run overload's postfix observed a command (review R5-F5, PR-1 review R1-F11): promotion (native fromQueue)
    // only when the promoted command is now installed in its slot (a refused promotion installed nothing and wrote nothing);
    // otherwise its slot or the queue (Run's queue-instead path); a refused or merged submission is in neither.
    public static class MountedAcceptedWorkRoutes
    {
        public static MountedAcceptedWorkRoute? AfterRun(bool fromQueue, bool installedInSlot, bool inQueue) =>
            fromQueue ? (installedInSlot ? (MountedAcceptedWorkRoute?)MountedAcceptedWorkRoute.Promotion : null)
            : installedInSlot ? MountedAcceptedWorkRoute.Slot : inQueue ? MountedAcceptedWorkRoute.Queue : (MountedAcceptedWorkRoute?)null;
    }

    public enum MountedAcceptedWorkClass
    {
        // The retained order's own wrapper or one of the exact delegated moves it issued (a repath replacement included).
        RetainedOwn,
        // Another pair attack command: the pair's own command, never a newer order against itself.
        PairCommand,
        // A native reaction (attack of opportunity).
        Reaction,
        // Brain (AI) or other non-player work.
        NotPlayerWork,
        // A Free or Swift action that is started or already in reach: it coexists with the attack and moves nobody.
        CoexistingFreeOrSwift,
        // Newer player work on either actor: it supersedes the retained order.
        Competing
    }

    public struct MountedAcceptedWorkFacts
    {
        public bool PairCommand;
        public bool Reaction;
        public bool AiOrigin;
        public bool PlayerOrder;
        public bool FreeOrSwift;
        // Not started and not yet close enough to its own target: native would move its actor (the mount carries the pair).
        public bool NeedsApproach;
    }

    // MMR-03 and the real-time order lifecycle (reviews R3-F3, R1-F5, R2-F5, R2-F1). One retained ordinary order (one stock
    // intent generation): its attack kind is fixed when the order is accepted, the exact commands it issued are recorded by
    // identity as it issues them, and every command native later ACCEPTS into either actor's container is classified once at
    // acceptance. Competing work latches for the order's lifetime, whether it stays queued, runs or has already finished.
    // PR-1 round-4 lifecycle correction (docs/missions/mmr-split/PR-1-lifecycle-record.md). What one actor's terminal means for
    // the order generation that issued it.
    public enum MountedOrderTerminalDisposition
    {
        // The terminal is not the current order's command (the intent no longer owns it).
        NotOrdersCommand,
        // The terminal kind keeps the order (MountedAttackTerminalPolicy.RetainsIntent).
        Keep,
        // Review R1-F3: an evidenced rider-only refusal with zero delivery: the rider attempt ends, the generation stays for one
        // independently legal horse recheck in the same activation; the rider is never redispatched.
        RiderEndedForHorse,
        // The order retires after its attempt (delivered, or failed for the order as a whole).
        Retire,
        // The order retires without execution (a player's order is answered once).
        RetireUnexecuted
    }

    public struct MountedOrderTerminalFacts
    {
        public bool OwnedByOrder, OrderCurrent, RetainsIntent, EndedWithoutExecution;
        public bool TurnBased, AutomaticOrder, MountActorOrder;
        // Codex review R1-F5 (2026-12-09): whether the horse can follow a rider's order at all in this configuration (paired activation
        // or the legacy unified turn). With separate turns it never can, so the rider's refusal is answered at its own terminal.
        public bool MountMayFollow;
        public bool RiderAttackCommand, CapabilityIsCause, TargetInvalid;
        // The order is the rider's with a bow, and what its animal was sent to do ended through the animal alone: the enemy was out of its
        // reach before a blow, and it may not ride for such an order, or it could not act any more.
        public bool RangedOrder, MountLostItsOpportunity;
        // Delivery evidence of the ending wrapper: its own OnAction ran, an attack rule was raised, or attacks completed.
        // Native IsActed is NOT delivery: UnitCommand.ForceFinish sets it without calling OnAction (review R1-F3).
        public bool Delivered, AttackRuleObserved;
        public int CompletedAttacks;
    }

    // Review R2-F1/R3-F1/R3-F2: what retiring an order does to its exact wrapper.
    public enum MountedWrapperRetirement
    {
        // No live wrapper.
        None,
        // The first strike was delivered: native owns its completion; the order still retires, so it cannot repeat.
        LeaveToNative,
        // Unreleased and holding its slot (started or installed): marked retired and interrupted.
        InterruptInSlot,
        // Unreleased and only queued: marked retired, removed from the native queue; a late promotion is refused.
        RefuseQueued
    }

    // Review R1-F11: ownership of one actor's manual target by the order generation that wrote it. Any actual assignment by
    // anything else (the same target included) takes the selection over; a queue insertion or a refused promotion writes
    // nothing and changes nothing. A write made inside a click that issued this order (the click handler then assigns the same
    // target after its Run) stays the order's.
    public sealed class MountedManualTargetOwnership
    {
        public long Generation { get; private set; } = -1;
        public object Target { get; private set; }
        public long WrittenInClick { get; private set; } = -1;
        public bool Owned => Generation >= 0;

        // The pair's own write. An actor-specific write outside any order generation (generation < 0) owns nothing and ends any
        // earlier ownership: it is the actor's newest selection.
        public void RecordOwnWrite(long generation, object target, long clickSerial)
        {
            if (generation < 0 || target == null) { Release(); return; }
            Generation = generation; Target = target; WrittenInClick = clickSerial;
        }

        // An actual assignment of this actor's selection by a command that is not the order's own.
        public void ObserveForeignAssignment() => Release();

        // ClickUnitHandler.OnClick's own post-Run assignment: a selection equal to the clicked unit, written by a click that did
        // not issue this order, is the player's.
        // Review R1-F11 (round 5): only a click that commanded THIS actor (it was among the click's selected units, the units the
        // handler assigns) can have written its selection; a click for another companion on the same target changes nothing.
        public void ObserveClickAssignment(long clickSerial, object currentSelection, object clicked, bool actorCommandedByClick)
        {
            if (Owned && actorCommandedByClick && clicked != null && WrittenInClick != clickSerial && ReferenceEquals(currentSelection, clicked)) Release();
        }

        // Retirement of the generation clears the selection only if this generation still owns it and it is still that target.
        public bool ClearsOnRetirement(long generation, object currentSelection) =>
            Owned && Generation == generation && currentSelection != null && ReferenceEquals(Target, currentSelection);

        public void Release() { Generation = -1; Target = null; WrittenInClick = -1; }
    }

    // PR-1 round 5 (reviews R3-F4, R3-F5): the next-dispatch plan the turn-based and real-time drive uses, one production operation
    // that owns the decision, which actor acts, and whether that actor's wrapper may approach. The horse strike-plan probe
    // (MountInReach) runs only when a horse dispatch can actually follow from it.
    public struct MountedDispatchFacts
    {
        public bool ExactPair, TargetValid, PairCommandActive, TurnBased, RiderEligible, MountEligible, Ranged, Stationary;
        public bool MountAlreadyInRange, ExplicitMountOrder, LegacyUnifiedTurn, PairedActivation, Automatic, MountAddressable;
        public bool Superseded, PreferMount;
        public System.Func<bool> MountInReach;
    }

    public struct MountedDispatchPlan
    {
        public MountedStockAttackDecision Decision;
        public bool HorseAction;
        public bool AllowApproach;
        public bool MountReachProbed;
        // PR #75 review F1: a carried order whose permitted actors (its bound actor, else both) cannot strike from where the pair stands.
        public bool CarriedOutOfReach;
    }

    // PR-1 review R4-F6: the Standard expenditure a terminal outcome attributes: only a delivered strike (the wrapper's own native act)
    // spends; a force-finish marks IsActed without an act and spends nothing.
    public struct MountedStandardCharge
    {
        public string ActorId;
        public bool RiderStandardCharged;
        public bool ActionStandardCharged;
    }

    public static class MountedDispatchPlanner
    {
        public static MountedDispatchPlan Plan(MountedDispatchFacts facts)
        {
            var probed = false;
            // The reach term matters only where MountJoinsIntent reads it (turn-based, rider's order) and only if DecideNext can pick
            // the horse: no active pair command (DecideNext waits), the rider not eligible (it would win), the horse
            // eligible and addressable.
            var reach = !facts.TurnBased || facts.ExplicitMountOrder ||
                !facts.PairCommandActive && !facts.RiderEligible && facts.MountEligible && facts.MountAddressable &&
                (probed = true) && facts.MountInReach != null && facts.MountInReach();
            // Codex review R1-F1 (2026-12-09): a paired turn-based follow-through has one range authority, the planned horse strike's own
            // admission (reach), which is also what the partner cursor shows. The approximate primary-range reading stays the rule for a
            // ranged order in real time and under the legacy unified turn (an explicit mount order keeps its own approach); it must not
            // refuse a strike the cursor offered.
            var pairedFollowThrough = facts.TurnBased && !facts.ExplicitMountOrder && !facts.LegacyUnifiedTurn && facts.PairedActivation;
            var decision = UnifiedMountedStockAttackPolicy.DecideNext(facts.ExactPair, facts.TargetValid, facts.PairCommandActive, facts.TurnBased,
                facts.RiderEligible, facts.MountEligible, facts.Ranged || facts.Stationary, pairedFollowThrough ? reach : facts.MountAlreadyInRange,
                !facts.TurnBased || !facts.ExplicitMountOrder,
                UnifiedMountedStockAttackPolicy.MountJoinsIntent(facts.TurnBased, facts.ExplicitMountOrder, facts.LegacyUnifiedTurn,
                    facts.PairedActivation, facts.Automatic, facts.MountAddressable, facts.Superseded, reach),
                facts.PairedActivation && facts.PreferMount);
            var horse = decision == MountedStockAttackDecision.DispatchMount;
            return new MountedDispatchPlan
            {
                Decision = decision,
                HorseAction = horse,
                MountReachProbed = probed,
                // PR-1 review R1-F1: a turn-based horse follow-through on a rider's order has no movement authority of its own.
                AllowApproach = !facts.Stationary && (!facts.Ranged || !horse) && !(facts.TurnBased && horse && !facts.ExplicitMountOrder)
            };
        }
    }

    // alpha.8 playtest (section 5, L16140-L16147): when an ordinary melee order's target falls, the partner's unopened attack used to
    // lose the order with it. After this pair has struck on the order, the order is carried to an enemy (native UnitAttack.UpdateTarget's
    // nearest-remembered-enemy rule) that an actor can strike from where the pair stands; the carried order never approaches, and its
    // reach is re-checked before each dispatch (PR #75 review F1). It never applies to an automatic order (the party brain proposes its
    // own next target), a charge or a ranged order, an order newer player work superseded, or one the pair never struck (an ally's kill of
    // an untouched target retires it as before).
    // PR #75 review round 4: what a fall hands on is decided from the facts when the target falls. The killing command is the order's last
    // delivered strike (its actor: the killer). Its remaining planned swings are native's own in-routine continuation (never a new
    // command). Its partner owes an attack when it has a legal attack now (real time: its own Standard ready; turn-based: its own stock
    // admission) and has not already played a routine since the order was first carried (the killer at each carry, a bound partner once it
    // took its attack). A replacement is bound to the owing partner when it reaches one; otherwise only to the killer's live continuation.
    // Earlier cycles on the original target spend nothing (a durable target's earlier horse strike is not this attack).
    public enum MountedHandoffBinding
    {
        None,
        // The killing command's partner: one fresh routine on the replacement.
        Partner,
        // The killing command's own remaining swings (native continuation): no new command; the order follows it.
        KillerContinuation
    }

    public static class MountedOrderHandoffPolicy
    {
        public static bool MayCarry(bool exactPair, bool explicitOrder, bool meleeOrder, bool chargeOrRanged, bool superseded,
            bool targetDown, bool pairStruckThisOrder)
        {
            return exactPair && explicitOrder && meleeOrder && !chargeOrRanged && !superseded && targetDown && pairStruckThisOrder;
        }

        // The killing command continues natively only while it is live, delivered and has a planned swing left.
        public static bool KillerContinues(bool liveCommandIsKillers, bool released, bool finished, bool planExhausted) =>
            liveCommandIsKillers && released && !finished && !planExhausted;

        public static bool PartnerOwes(bool partnerHasLegalAttack, bool partnerPlayedSinceCarry) => partnerHasLegalAttack && !partnerPlayedSinceCarry;

        // One candidate's binding: the owing partner that reaches it first; else the killer's live continuation that reaches it. Never the
        // killer's fresh routine (its full attack is finished), and never a cooling actor's reach for the other.
        public static MountedHandoffBinding Bind(bool partnerOwes, bool partnerReach, bool killerContinues, bool killerReach)
        {
            if (partnerOwes && partnerReach) return MountedHandoffBinding.Partner;
            if (killerContinues && killerReach) return MountedHandoffBinding.KillerContinuation;
            return MountedHandoffBinding.None;
        }
    }

    // The handoff's generation-bound state: the order's last striker; per carry chain (from the order's first carry) which actors played a
    // routine; the current binding and whether it was taken (a bound partner's strike delivered on the replacement after the carry, a command
    // live at the carry counted from its delivery count then; a bound continuation when that command ends); and a partner that owed its
    // attack at a carry bound to the killer's continuation (it may still take it on the replacement). A carry made while a command of the
    // order was still running is recognised at that command's own TargetInvalid terminal (review F3).
    public sealed class MountedOrderHandoffLedger
    {
        private long struckGeneration = -1;
        private bool lastStrikerMount;
        private long carryGeneration = -1;
        private bool riderPlayed, mountPlayed;
        private MountedHandoffBinding binding;
        private bool boundMount;
        private bool boundTaken;
        private bool pendingPartner;
        private bool pendingPartnerMount;
        private object carriedTarget;
        private object baselineCommand;
        private int baselineDeliveries;
        public int Carries { get; private set; }
        public long HandoffCount { get; private set; }

        public void ObserveStrike(long generation, bool mountActor)
        {
            struckGeneration = generation;
            lastStrikerMount = mountActor;
        }

        public bool Struck(long generation) => struckGeneration == generation;
        // The actor of the order's last delivered strike (true: the mount); null before any.
        public bool? Killer(long generation) => Struck(generation) ? lastStrikerMount : (bool?)null;
        public bool Carried(long generation) => carryGeneration == generation;
        public int CarriesFor(long generation) => Carried(generation) ? Carries : 0;
        public bool PlayedSinceCarry(long generation, bool mountActor) => Carried(generation) && (mountActor ? mountPlayed : riderPlayed);

        // killerMount: the killing command's actor; partnerOwed: its partner owed an attack at this fall (bound or not).
        // target: the replacement; liveCommand and its deliveries: the order's command still running at the carry, whose earlier strikes
        // (on the fallen target) are never credited to the replacement.
        public void ObserveCarry(long generation, bool killerMount, MountedHandoffBinding bindingKind, bool partnerOwed, object target,
            object liveCommand, int liveDeliveries)
        {
            if (carryGeneration != generation) { carryGeneration = generation; Carries = 0; riderPlayed = mountPlayed = false; }
            if (killerMount) mountPlayed = true; else riderPlayed = true;
            binding = bindingKind;
            boundMount = bindingKind == MountedHandoffBinding.Partner ? !killerMount : killerMount;
            boundTaken = false;
            pendingPartner = partnerOwed && bindingKind != MountedHandoffBinding.Partner;
            pendingPartnerMount = !killerMount;
            carriedTarget = target;
            baselineCommand = liveCommand;
            baselineDeliveries = liveDeliveries;
            Carries++;
            HandoffCount++;
        }

        // True: the mount; false: the rider; null: no binding (not carried, or its binding was taken).
        public bool? BoundActor(long generation) => Carried(generation) && !boundTaken ? boundMount : (bool?)null;
        public MountedHandoffBinding Binding(long generation) => Carried(generation) ? binding : MountedHandoffBinding.None;

        // Which actor a carried order may dispatch (a new command): its bound partner until it took its attack; a bound continuation
        // dispatches nothing; then only a partner that owed its attack at the carry and has not taken it.
        public bool Permits(long generation, bool mountActor)
        {
            if (!Carried(generation)) return false;
            if (!boundTaken) return binding == MountedHandoffBinding.Partner && boundMount == mountActor;
            return pendingPartner && pendingPartnerMount == mountActor;
        }

        // An owing actor's own strike delivered on the replacement after the carry is its attack taken.
        public void ObserveDelivery(long generation, bool mountActor, object command, IReadOnlyList<object> deliveredTargets)
        {
            if (!Carried(generation) || deliveredTargets == null) return;
            var boundPartner = !boundTaken && binding == MountedHandoffBinding.Partner && boundMount == mountActor;
            var pending = boundTaken && pendingPartner && pendingPartnerMount == mountActor;
            if (!boundPartner && !pending) return;
            var from = ReferenceEquals(command, baselineCommand) ? baselineDeliveries : 0;
            for (var index = Math.Max(0, from); index < deliveredTargets.Count; index++)
            {
                if (!ReferenceEquals(deliveredTargets[index], carriedTarget)) continue;
                if (boundPartner) boundTaken = true; else pendingPartner = false;
                if (mountActor) mountPlayed = true; else riderPlayed = true;
                ObserveStrike(generation, mountActor);
                return;
            }
        }

        // A bound continuation is taken when the killing command it follows ends.
        public void ObserveCommandEnded(long generation, object command)
        {
            if (Carried(generation) && !boundTaken && binding == MountedHandoffBinding.KillerContinuation && ReferenceEquals(command, baselineCommand))
                boundTaken = true;
        }

        // A carried order is complete once its binding was taken and no partner still owes its attack on it.
        public bool Complete(long generation) => Carried(generation) && boundTaken && !pendingPartner;

        // The ending command's strike was on a target the order has already been carried past.
        public bool CarriedPast(long generation, bool commandTargetIsOrderTarget) => Carried(generation) && !commandTargetIsOrderTarget;
    }

    public sealed class MountedRetainedOrderLedger
    {
        // Review R2-F4: the rider's evidenced refusal, bound to its generation. Horse admission does not settle it; the horse's
        // actual delivery settles it silently; a final retirement with neither actor delivering presents it once; every
        // replacement or cancellation (Begin/Clear) drops it.
        private long refusalGeneration = -1;
        private string pendingRefusal;
        public void HoldRiderRefusal(long generation, string message)
        {
            if (!IsCurrent(generation) || string.IsNullOrEmpty(message)) return;
            refusalGeneration = generation; pendingRefusal = message;
        }
        public bool HasPendingRefusal(long generation) => IsCurrent(generation) && refusalGeneration == generation && pendingRefusal != null;
        public void SettleRefusalDelivered(long generation) { if (refusalGeneration == generation) DropRefusal(); }
        // Review R2-F4 (round 5): presentable is false when newer work ended the generation (supersession or replacement): the old
        // refusal is then dropped silently, exactly as controller-first retirement drops it with Clear.
        public string TakeRefusalOnRetirement(long generation, bool presentable = true)
        {
            if (!HasPendingRefusal(generation)) return null;
            var message = pendingRefusal;
            DropRefusal();
            return presentable ? message : null;
        }
        private void DropRefusal() { refusalGeneration = -1; pendingRefusal = null; }

        // Review R1-F3: the terminal disposition from the recorded native facts of the ending wrapper.
        public static MountedOrderTerminalDisposition DecideTerminal(MountedOrderTerminalFacts facts)
        {
            if (!facts.OwnedByOrder) return MountedOrderTerminalDisposition.NotOrdersCommand;
            if (facts.RetainsIntent) return MountedOrderTerminalDisposition.Keep;
            // Without turns the rider goes on shooting for as long as the player's order stands. What the animal alone has missed is no
            // reason to end that; it is sent again only to a strike it can make (PlanStockDispatch). In turns the order ends as before.
            if (facts.MountLostItsOpportunity && facts.RangedOrder && facts.OrderCurrent && !facts.TurnBased && !facts.AutomaticOrder &&
                !facts.MountActorOrder && !facts.RiderAttackCommand && !facts.TargetInvalid)
                return MountedOrderTerminalDisposition.Keep;
            if (facts.TurnBased && !facts.AutomaticOrder && !facts.MountActorOrder && facts.RiderAttackCommand && facts.CapabilityIsCause &&
                !facts.Delivered && !facts.AttackRuleObserved && facts.CompletedAttacks == 0 && !facts.TargetInvalid && facts.OrderCurrent)
                // Codex review R2-G1: where the horse cannot follow, the same evidenced rider-only refusal is answered now, once, whatever
                // native result ended the attempt (a force-finish or an interrupt of the first windup); it is never retired silently.
                return facts.MountMayFollow ? MountedOrderTerminalDisposition.RiderEndedForHorse : MountedOrderTerminalDisposition.RetireUnexecuted;
            return facts.EndedWithoutExecution ? MountedOrderTerminalDisposition.RetireUnexecuted : MountedOrderTerminalDisposition.Retire;
        }

        // Review R2-F1/R3-F1/R3-F2: one decision for every retirement path (turn-based supersession, real-time retirement,
        // perception loss): an unreleased wrapper is stopped (slot) or refused (queue), a released strike is left to native.
        public static MountedWrapperRetirement RetireWrapper(bool present, bool finished, bool released, bool holdsSlot)
        {
            if (!present || finished) return MountedWrapperRetirement.None;
            if (released) return MountedWrapperRetirement.LeaveToNative;
            return holdsSlot ? MountedWrapperRetirement.InterruptInSlot : MountedWrapperRetirement.RefuseQueued;
        }

        // PR-1 review R1-F3: the rider's attempt for this generation ended for the rider's own (evidenced) capability block: the
        // rider is not redispatched; an independently eligible horse may still follow through on the valid target.
        private long riderEndedGeneration = -1;
        public void MarkRiderEnded(long generation) { if (IsCurrent(generation)) riderEndedGeneration = generation; }
        public bool RiderEnded(long generation) => IsCurrent(generation) && riderEndedGeneration == generation;

        private readonly List<object> own = new List<object>();
        private int competingCount;

        public long Generation { get; private set; } = -1;
        public bool Automatic { get; private set; }
        // The order's accepted attack kind (a rider ranged order is not melee), captured at acceptance.
        public bool Melee { get; private set; }
        public bool Overridden { get; private set; }
        public string OverrideDetail { get; private set; }
        public int OwnCommandCount => own.Count;
        public int CompetingCount => competingCount;

        public bool IsCurrent(long generation) => generation >= 0 && generation == Generation;

        // A player's order to shoot is not an order to ride up and strike, nor the other way round: once the weapon in hand is of the other
        // kind the order has nothing left to ask for. Another weapon of the same kind carries on. An automatic order is the brain's to renew.
        public bool WeaponKindChanged(long generation, bool rangedNow) => IsCurrent(generation) && !Automatic && Melee == rangedNow;

        public void Begin(long generation, bool automatic, bool melee)
        {
            own.Clear();
            Generation = generation;
            Automatic = automatic;
            Melee = melee;
            Overridden = false;
            OverrideDetail = null;
            competingCount = 0;
            DropRefusal();
        }

        // A click on the automatic order's own target makes it the player's order (MountedStockIntent.PromoteToPlayer).
        public void PromoteToPlayer()
        {
            Automatic = false;
        }

        public void Clear()
        {
            own.Clear();
            Generation = -1;
            Automatic = false;
            Melee = false;
            Overridden = false;
            OverrideDetail = null;
            competingCount = 0;
            DropRefusal();
        }

        // The retained order's wrapper, or an exact move it is about to submit (recorded before native Run sees it).
        public void RecordOwnIssued(long generation, object command)
        {
            if (command == null || !IsCurrent(generation)) return;
            foreach (var item in own)
                if (ReferenceEquals(item, command)) return;
            own.Add(command);
        }

        // Review R4-F8: identities of commands that have finished (and whose acceptance and cleanup callbacks have therefore
        // run) are released; the live carrier, its live repath replacement and anything the caller keeps stay recognized.
        public int ReleaseFinished(System.Func<object, bool> finished)
        {
            if (finished == null) return 0;
            return own.RemoveAll(item => finished(item));
        }

        // Review R4-F3: what counts as newer player work against a retained order. An explicit order yields only to work
        // accepted AFTER it (the acceptance latch), so an older action already occupying a slot when the player clicked never
        // retires it; an automatic order also keeps the occupied-slot protection (any live player operation).
        public static bool NewerPlayerWork(bool automaticOrder, bool livePlayerOperation, bool acceptedAfterOrder) =>
            acceptedAfterOrder || automaticOrder && livePlayerOperation;

        public bool IsRetainedOwn(object command)
        {
            if (command == null || Generation < 0) return false;
            foreach (var item in own)
                if (ReferenceEquals(item, command)) return true;
            return false;
        }

        public static MountedAcceptedWorkClass Classify(bool retainedOwn, MountedAcceptedWorkFacts facts)
        {
            if (retainedOwn) return MountedAcceptedWorkClass.RetainedOwn;
            if (facts.PairCommand) return MountedAcceptedWorkClass.PairCommand;
            if (facts.Reaction) return MountedAcceptedWorkClass.Reaction;
            if (facts.AiOrigin || !facts.PlayerOrder) return MountedAcceptedWorkClass.NotPlayerWork;
            if (facts.FreeOrSwift && !facts.NeedsApproach) return MountedAcceptedWorkClass.CoexistingFreeOrSwift;
            return MountedAcceptedWorkClass.Competing;
        }

        // Called only after native accepted the command (slot or queue). Idempotent: a command observed by both seams (Run's
        // queue-instead path reaches AddToQueueInternal inside Run) latches once.
        public MountedAcceptedWorkClass ObserveAccepted(object command, MountedAcceptedWorkFacts facts, MountedAcceptedWorkRoute route,
            string detail)
        {
            var kind = Classify(IsRetainedOwn(command), facts);
            // Review R5-F5: promotion is not acceptance. Work queued before the order was accepted is older work; work queued
            // after it already latched at its own queue insertion.
            if (kind != MountedAcceptedWorkClass.Competing || Generation < 0 || route == MountedAcceptedWorkRoute.Promotion) return kind;
            if (!Overridden) OverrideDetail = route + ":" + (detail ?? "<command>");
            Overridden = true;
            competingCount++;
            return kind;
        }

        public bool Superseded(long generation) => IsCurrent(generation) && Overridden;
    }
}
