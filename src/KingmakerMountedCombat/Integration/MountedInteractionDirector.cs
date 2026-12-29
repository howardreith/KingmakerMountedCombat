using System;
using System.Collections.Generic;
using System.Globalization;
using Kingmaker;
using Kingmaker.Controllers.Clicks;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View.MapObjects;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    // The one owner of everything a mounted rider does to the world: objects, doors, traps, people, corpses, and the approach of a
    // spell or an item. The rider's native command is never replaced. It keeps its own range, sight, rolls, costs and result; the
    // mount only does the walking the seated rider cannot do.
    //   Admit     an order on its way into native UnitCommands.Run
    //   Complete  what that Run really did to the rider's and the mount's slots
    //   Tick      the native approach of an unstarted command: carried, in reach, waiting, or declined in words
    //   Update    ended approaches, and the ground a moved door takes
    // MountedCarriedApproach walks one order, MountedRiderOrders ends older ones, MountedDoorWatch keeps the pair out of the way of
    // doors, MountedInteractionJournal decides and tells.
    internal sealed class MountedInteractionDirector : IMountedCarriedRequestHost
    {
        private readonly GameMountedRelationshipService relationship;
        private readonly IMountedInteractionHost host;
        private readonly IModLogger logger;
        // One per pair, released when its command ends or is replaced or the pair's ownership ends.
        private MountedCarriedApproach approach;
        private UnitCommand lastCarried;
        // Native is carrying out the order the approach is for right now; between two frames only if that threw.
        private UnitCommand inUse;

        internal MountedInteractionDirector(GameMountedRelationshipService relationship, IMountedInteractionHost host, IModLogger logger)
        {
            this.relationship = relationship ?? throw new ArgumentNullException(nameof(relationship));
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            Journal = new MountedInteractionJournal(relationship, host, logger);
            Orders = new MountedRiderOrders(relationship, host, logger, ReleaseApproachOf);
            Doors = new MountedDoorWatch(relationship, host, logger, command => ReferenceEquals(lastCarried, command) ? LastOutcome : null);
        }

        internal MountedInteractionJournal Journal { get; }
        internal MountedRiderOrders Orders { get; }
        internal MountedDoorWatch Doors { get; }

        internal bool HasLiveApproach => approach != null && approach.IsLive;
        internal bool HasLiveMove => approach != null && approach.HasLiveDelegatedMove;
        internal bool HasLiveDoorOrder => HasLiveApproach && approach.Kind == MountedCarriedCommandKind.DoorInteraction;
        internal bool HasPendingSettlement => Doors.IsPending;
        internal UnitMoveTo ApproachMove => approach?.DelegatedMove;
        internal UnitMoveTo SettlementMove => Doors.RecoveryMove;

        internal bool OwnsMove(UnitCommand command) =>
            command != null && (ReferenceEquals(command, SettlementMove) || ReferenceEquals(command, ApproachMove));

        // The rider's command a move of the mount walks for. A successor can take the mount's Move slot before that command is released.
        internal UnitCommand CommandCarriedBy(UnitCommand move) =>
            move != null && HasLiveApproach && ReferenceEquals(move, approach.DelegatedMove) && !move.IsFinished &&
            ReferenceEquals(move.Executor, relationship.Mount) ? approach.Command : null;

        internal MountedCarriedApproachOutcome LastOutcome { get; private set; }
        internal MountedDoorInteractionOutcome LastDoorOutcome => Doors.LastOutcome;
        internal UnitCommand LastDoorOrder => Doors.LastOrder;
        internal string LastObservation { get; private set; } = "not-observed";
        internal long BindCount { get; private set; }
        internal long ReleaseCount { get; private set; }
        internal long TerminalCount { get; private set; }
        internal long ReplacedTravelCount { get; private set; }

        // Every gate decides before anything is released. Only an order all of them admitted gets a ticket, which Complete settles
        // from what native Run actually did.
        internal bool Admit(UnitCommands container, UnitCommand command, IReadOnlyList<Func<bool>> otherGates, out MountedCarriedRequestTicket ticket)
        {
            var gates = new List<Func<bool>> { () => Journal.AllowInThisTurn(container, command) };
            gates.AddRange(otherGates);
            var admitted = MountedCarriedRequestFlow.Admit(this, container, command, gates.ToArray(), out ticket);
            if (host.Disposed) ticket = null;
            if (admitted) Orders.ObserveRun(container, command);
            return admitted;
        }

        internal void Complete(MountedCarriedRequestTicket ticket, UnitCommand executed)
        {
            if (host.Disposed || ticket == null) return;
            MountedCarriedRequestFlow.Complete(this, ticket, executed);
        }

        internal static MountedCarriedInteractionClass Classify(UnitCommand command) =>
            MountedCarriedInteractionClassifier.Classify(MountedCarriedInteractionFactReader.Read(command, command as UnitInteractWithObject));

        // Called for every unstarted native command before its own approach tick. True: the native approach must be skipped, because
        // the mount walks or the order was just declined. False: native continues, with an order that is not ours to carry, is in
        // reach, or waits until another operation of the pair is done.
        internal bool Tick(UnitCommand command, bool relationshipControlShell)
        {
            if (host.Disposed || command == null) return false;
            var ability = command as UnitUseAbility;
            var interaction = command as UnitInteractWithObject;
            string detail;
            var facts = MountedCarriedInteractionFactReader.Read(command, interaction, out detail);
            var kind = MountedCarriedApproachPolicy.Classify(ability != null, MountedCarriedInteractionClassifier.Classify(facts));
            var disposition = MountedCarriedApproachPolicy.Decide(relationship.State == RelationshipState.Mounted,
                command.Executor != null && command.Executor == relationship.Rider, command.IsStarted, command.IsFinished, kind,
                relationshipControlShell, ability != null && host.IsChargeAction(ability), command.AiAction != null, PointerController.SimulatingClick);
            if (disposition != MountedCarriedApproachDisposition.Carry)
            {
                if (!PointerController.SimulatingClick)
                {
                    Orders.ForgetTravel(command);
                    // Its object changed or the pair parted: the mount does not walk on for an order that native now ticks itself.
                    if (!command.IsStarted && !command.IsFinished) ReleaseApproachOf(command, "command no longer carried");
                }
                return Journal.SettleUncarried(command, facts, detail);
            }
            // Whoever moves the mount just now, the pair does not shut a door on itself.
            if (Doors.Refuses(command, interaction?.Interaction as StandardDoor)) return true;
            if (approach != null && !ReferenceEquals(approach.Command, command)) Release("replaced by another rider command");
            if (approach == null && !TryBind(command, interaction, kind, facts, detail)) return false;
            return approach.Tick();
        }

        private bool TryBind(UnitCommand command, UnitInteractWithObject interaction, MountedCarriedCommandKind kind,
            MountedCarriedInteractionFacts facts, string detail)
        {
            // An order already in reach is bound as well, but there the mount has nothing to do.
            var inReach = !MountedInteractionJournal.NeedsApproach(command);
            if (host.MountHasOtherWork) return Defer("another pair operation owns the mount", command, facts, detail);
            if (MountHasWorkBesides(SettlementMove, Orders.TravelOf(command))) return Defer("another command owns the mount's movement", command, facts, detail);
            // Stepping out of a door's way ends for an order that needs the mount and can have it, and for no other.
            if (!inReach) CancelSettlement("superseded by a carried approach");
            else if (SettlementMove != null) return Defer("the mount is stepping out of a door's way", command, facts, detail);
            ReplaceTravel(command, kind);
            if (MountedCarriedApproach.MountMoveSlotHost.HasOtherLive(relationship.Mount?.Commands, null))
                return Defer("another command owns the mount's movement", command, facts, detail);
            approach = new MountedCarriedApproach(relationship, relationship.Rider, relationship.Mount, command, kind, logger, HandleTerminal)
            {
                NativePartnerMovement = host.PairedActivation,
                MovementOpportunity = () => host.MovementOpportunityRecently
            };
            BindCount++;
            LastOutcome = null;
            Doors.Forget();
            LastObservation = "bound: " + command.GetType().Name;
            host.ApproachBegins();
            host.Say(MountedCarriedApproachPolicy.Feedback(kind, host.MountName));
            Journal.Observe(command, inReach ? MountedInteractionDecision.Native : MountedInteractionDecision.Carried,
                inReach ? "already in range" : kind.ToString(), facts, detail);
            var skill = interaction?.Interaction as InteractionSkillCheck;
            logger.TryInfo(() => "Mounted carried approach bound: kind=" + kind + "; command=" + command.GetType().Name +
                "; riderId=" + relationship.Rider.UniqueId + "; mountId=" + relationship.Mount.UniqueId +
                "; target=" + (command.TargetUnit?.UniqueId ?? interaction?.Interaction?.name ?? "<point>") +
                (skill != null ? "; targetId=" + (skill.MapObject?.Data?.UniqueId ?? "<none>") + "; skill=" + skill.Skill : string.Empty) +
                "; approachRadius=" + command.ApproachRadius.ToString("F2", CultureInfo.InvariantCulture) + ".");
            return true;
        }

        private bool MountHasWorkBesides(UnitCommand settling, UnitCommand travel)
        {
            var commands = relationship.Mount?.Commands;
            if (commands == null) return false;
            foreach (var command in commands.Raw)
                if (command != null && !command.IsFinished && !ReferenceEquals(command, settling) && !ReferenceEquals(command, travel)) return true;
            return commands.Queue.Count != 0;
        }

        // The native command waits unstarted, and nothing is cancelled on its behalf.
        private bool Defer(string reason, UnitCommand command, MountedCarriedInteractionFacts facts, string detail)
        {
            LastObservation = "deferred: " + reason;
            Journal.Observe(command, MountedInteractionDecision.Deferred, reason, facts, detail);
            return false;
        }

        // A unit's own walk yields to its new order; here the walk is the mount's. Only the very travel the mount held when the order
        // ran is ended, once: a later walk, or the move of another operation, is never cancelled for an older order that waits.
        private void ReplaceTravel(UnitCommand command, MountedCarriedCommandKind kind)
        {
            var travel = Orders.TakeTravel(command);
            var commands = relationship.Mount?.Commands;
            var move = commands?.GetCommand(UnitCommand.CommandType.Move);
            if (!MountedCarriedApproachPolicy.NewOrderReplacesOwnTravel(kind, travel != null, CombatController.IsInTurnBasedCombat(),
                InteractionOrderOrigin.IsPlayers(command), move != null && ReferenceEquals(move, travel) && !move.IsFinished,
                commands != null && (commands.Standard != null || commands.GetCommand(UnitCommand.CommandType.Free) != null ||
                    commands.GetCommand(UnitCommand.CommandType.Swift) != null),
                commands != null && commands.Queue.Count == 0)) return;
            move.Interrupt();
            if (commands.Queue.Count == 0) commands.RemoveFinishedAndUpdateQueue();
            // A successor that the interrupt or the sweep installed keeps its path.
            if (!MountedCarriedApproach.MountMoveSlotHost.HasOtherLive(commands, null)) relationship.Mount.View?.StopMoving();
            ReplacedTravelCount++;
            logger.Info("Mounted " + (kind == MountedCarriedCommandKind.SkillCheckInteraction ? "skill check" :
                kind == MountedCarriedCommandKind.ContainerInteraction ? "container" : "interaction") +
                " order replaced the " + host.MountName + " travel: command=" + command.GetType().Name + ".");
        }

        // Around the native use of an object. False: the order fails without touching it.
        internal bool BeginUse(UnitInteractWithObject command)
        {
            if (!Doors.Begin(command)) return false;
            if (approach != null && ReferenceEquals(approach.Command, command)) inUse = command;
            return true;
        }

        internal void EndUse(UnitCommand command, bool used)
        {
            if (ReferenceEquals(inUse, command)) inUse = null;
            Doors.End(command, used);
        }

        internal void Update()
        {
            // An order whose use threw keeps its place for nine more seconds; the mount has nothing left to do for it.
            var thrown = inUse;
            inUse = null;
            if (thrown != null) ReleaseApproachOf(thrown, "the use threw");
            // Native can finish or drop an order without interrupting it or ticking its approach.
            Orders.CheckTravel();
            if (approach != null && (!approach.IsLive || !MountedInteractionJournal.Holds(relationship.Rider?.Commands, approach.Command))) Release("carried command ended");
            Doors.Update();
            Journal.Settle();
        }

        internal void ObserveInterrupt(UnitCommand command)
        {
            Orders.ForgetTravel(command);
            ReleaseApproachOf(command, "carried command interrupted");
        }

        // The native InterruptMove, before the stick takes over and at a trap order's group stop, reaches only an order that ticked its
        // own approach, which a carried one never does.
        internal bool InterruptApproaching()
        {
            var carried = approach?.Command;
            if (carried == null || carried.IsStarted || carried.IsFinished || !IsWalking(carried)) return false;
            carried.Interrupt();
            return true;
        }

        // The player's Stop or Hold for this pair, whichever of the two is selected. The game does to each selected unit what is done here
        // to the rider: Stop ends every order that has not started, Hold only one that is walking. A held rider acts within reach.
        internal void EndForStop(bool hold)
        {
            if (relationship.State != RelationshipState.Mounted) return;
            relationship.Rider?.Commands?.InterruptAll(command => !command.IsStarted && !command.IsFinished && Orders.IsOrdinary(command) &&
                (!hold || IsWalking(command)));
        }

        // The game's IsMoveUnit: an order that has set out. For a carried one the mount did.
        private bool IsWalking(UnitCommand command) =>
            command.IsMoveUnit || approach != null && ReferenceEquals(approach.Command, command) && approach.HasSetOut;

        // Dismount, load, mod disable and whatever else ends the pair's work: nothing of an interaction outlives it.
        internal void Cancel(string reason)
        {
            Orders.ForgetTravel();
            Release(reason);
            Doors.Cancel(reason);
        }

        // The stick wants the mount and may yet be refused. A door that has moved is not forgotten for that: the pair settles once the
        // mount is free, or not at all if the mount has left by then.
        internal void CancelForStick(string reason)
        {
            Orders.ForgetTravel();
            Release(reason);
            if (SettlementMove != null) CancelSettlement(reason);
        }

        internal void Release(string reason)
        {
            var releasing = approach;
            if (releasing == null) return;
            approach = null;
            ReleaseCount++;
            releasing.Release(reason);
        }

        private void ReleaseApproachOf(UnitCommand command, string reason)
        {
            if (approach != null && ReferenceEquals(approach.Command, command)) Release(reason);
        }

        internal void CancelSettlement(string reason) => Doors.CancelSettlement(reason);

        private void HandleTerminal(MountedCarriedApproach ended, MountedCarriedApproachOutcome outcome)
        {
            LastOutcome = outcome;
            lastCarried = ended.Command;
            TerminalCount++;
            if (ReferenceEquals(approach, ended)) approach = null;
            var message = !outcome.Satisfied && outcome.TerminalReason != null ? MountedCarriedApproachPolicy.ExhaustedFeedback(ended.Kind, host.MountName)
                : !outcome.Satisfied && outcome.NativeApproachEndSignalled ? MountedCarriedApproachPolicy.ShortEndFeedback(ended.Kind, host.MountName) : null;
            // What a cutscene ordered is not the player's to be told about.
            if (message != null && ended.Command?.Cutscene != true) host.Warn(message, MountedCombatRejectionCode.NoPath);
            if (!ReferenceEquals(ended.Door, null)) Doors.ApproachEnded(ended.Command);
            LastObservation = "released: " + outcome.Result + "; satisfied=" + outcome.Satisfied;
            logger.Info("Mounted carried approach terminal: kind=" + outcome.Kind + "; command=" + outcome.CommandType +
                "; targetId=" + (outcome.TargetId ?? "<none>") +
                "; result=" + outcome.Result + "; satisfied=" + outcome.Satisfied +
                "; moveStarts=" + outcome.DelegatedMoveStartCount + "; replans=" + outcome.ReplanCount +
                "; withoutProgress=" + outcome.ApproachesWithoutProgress +
                "; nativeApproachEndSignalled=" + outcome.NativeApproachEndSignalled +
                "; trapSafePoint=" + outcome.TrapSafePointApplied +
                "; distance=" + outcome.DistanceAtSatisfaction.ToString("F2", CultureInfo.InvariantCulture) +
                "; los=" + outcome.LineOfSightAtSatisfaction +
                "; operationalSeconds=" + outcome.ApproachElapsedOperationalSeconds.ToString("F2", CultureInfo.InvariantCulture) +
                "; slotRestored=" + outcome.MountMoveSlotRestored +
                "; reason=" + (outcome.TerminalReason ?? "<none>") + ".");
        }

        // The rule of MountedCarriedRequestFlow about a newer order, asked of the real command slots. An approach whose command native
        // Run just ended without the patched slot removal is still bound here, so its walk ends with that Run, not at the next update.
        object IMountedCarriedRequestHost.LiveApproach => approach;
        bool IMountedCarriedRequestHost.IsRiderContainer(object container) => container != null && ReferenceEquals(container, relationship.Rider?.Commands);
        bool IMountedCarriedRequestHost.IsMountContainer(object container) => container != null && ReferenceEquals(container, relationship.Mount?.Commands);
        bool IMountedCarriedRequestHost.IsCarriedCommand(object owner, object command) =>
            command != null && ReferenceEquals((owner as MountedCarriedApproach)?.Command, command);
        bool IMountedCarriedRequestHost.IsDelegatedMove(object owner, object command) =>
            command != null && ReferenceEquals((owner as MountedCarriedApproach)?.DelegatedMove, command);
        bool IMountedCarriedRequestHost.IsPlayerRequest(object command) => command is UnitCommand unit && host.IsPlayerOrder(unit) && unit.AiAction == null;

        bool IMountedCarriedRequestHost.CarriedCommandDisplaced(object owner)
        {
            var carried = (owner as MountedCarriedApproach)?.Command;
            var commands = relationship.Rider?.Commands;
            return carried == null || carried.IsFinished || !MountedInteractionJournal.Holds(commands, carried);
        }

        bool IMountedCarriedRequestHost.OwnMoveHeld(object owner) => MountedMovementDisplacementPolicy.OwnMoveHeld(MountSlots(owner));

        // A queued command displaces nothing: native Run left the approach's move in its slot.
        bool IMountedCarriedRequestHost.MountMovementDisplaced(object owner, bool ownMoveHeldAtAdmission) =>
            MountedMovementDisplacementPolicy.Displaced(ownMoveHeldAtAdmission, MountSlots(owner));

        void IMountedCarriedRequestHost.Release(object owner, string reason)
        {
            if (ReferenceEquals(approach, owner)) Release(reason);
        }

        void IMountedCarriedRequestHost.InterruptCarriedCommand(object owner)
        {
            var carried = (owner as MountedCarriedApproach)?.Command;
            if (carried != null && !carried.IsFinished && !carried.IsStarted) carried.Interrupt();
        }

        private List<MountedSlotCommandFacts> MountSlots(object owner)
        {
            var facts = new List<MountedSlotCommandFacts>();
            var commands = relationship.Mount?.Commands;
            if (!(owner is MountedCarriedApproach) || commands == null) return facts;
            var own = ((MountedCarriedApproach)owner).DelegatedMove;
            var raw = commands.Raw;
            for (var index = 0; index < raw.Length; index++)
            {
                var command = raw[index];
                if (command == null) continue;
                var unstarted = !command.IsStarted && !command.IsFinished;
                facts.Add(new MountedSlotCommandFacts
                {
                    IsCarrierMove = own != null && ReferenceEquals(command, own),
                    Finished = command.IsFinished,
                    InMoveSlot = index == (int)UnitCommand.CommandType.Move,
                    Started = command.IsStarted,
                    EnoughClose = !unstarted || command.IsUnitEnoughClose
                });
            }
            return facts;
        }
    }
}
