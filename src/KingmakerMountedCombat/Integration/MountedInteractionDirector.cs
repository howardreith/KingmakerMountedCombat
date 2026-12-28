using System;
using System.Collections.Generic;
using System.Globalization;
using Kingmaker;
using Kingmaker.Controllers.Clicks;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View.MapObjects;
using Kingmaker.Visual.FogOfWar;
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
    //   BeginUse  native is about to do what an order is for; EndUse what it did, whoever brought the rider there
    //   Update    ended approaches, and the ground a moved door takes
    // MountedCarriedApproach walks one order, MountedRiderOrders ends older ones, MountedInteractionJournal decides and tells.
    internal sealed class MountedInteractionDirector : IMountedCarriedRequestHost
    {
        private readonly GameMountedRelationshipService relationship;
        private readonly IMountedInteractionHost host;
        private readonly IModLogger logger;
        // One per pair, released when its command ends or is replaced or the pair's ownership ends.
        private MountedCarriedApproach approach;
        private MountedDoorOccupancySettlement settlement;
        // The door the rider's running order has moved; what that means for the pair is settled once the order is over.
        private MountedDoorUse doorUse;
        private UnitCommand lastCarried;
        // A mount that has come this far from where a door was used is no longer in that door's way.
        private const float MovedOnMetres = 0.3f;

        internal MountedInteractionDirector(GameMountedRelationshipService relationship, IMountedInteractionHost host, IModLogger logger)
        {
            this.relationship = relationship ?? throw new ArgumentNullException(nameof(relationship));
            this.host = host ?? throw new ArgumentNullException(nameof(host));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            Journal = new MountedInteractionJournal(relationship, host, logger);
            Orders = new MountedRiderOrders(relationship, host, logger, ReleaseApproachOf);
        }

        internal MountedInteractionJournal Journal { get; }
        internal MountedRiderOrders Orders { get; }

        internal bool HasLiveApproach => approach != null && approach.IsLive;
        internal bool HasLiveMove => approach != null && approach.HasLiveDelegatedMove;
        internal bool HasLiveDoorOrder => HasLiveApproach && approach.Kind == MountedCarriedCommandKind.DoorInteraction;
        internal bool HasPendingSettlement => settlement != null && !settlement.IsFinished;
        internal UnitMoveTo ApproachMove => approach?.DelegatedMove;
        internal UnitMoveTo SettlementMove => settlement?.RecoveryMove;

        internal bool OwnsMove(UnitCommand command) =>
            command != null && (ReferenceEquals(command, SettlementMove) || ReferenceEquals(command, ApproachMove));

        // The rider's command a move of the mount walks for. A successor can take the mount's Move slot before that command is released.
        internal UnitCommand CommandCarriedBy(UnitCommand move) =>
            move != null && HasLiveApproach && ReferenceEquals(move, approach.DelegatedMove) && !move.IsFinished &&
            ReferenceEquals(move.Executor, relationship.Mount) ? approach.Command : null;

        internal MountedCarriedApproachOutcome LastOutcome { get; private set; }
        internal MountedDoorInteractionOutcome LastDoorOutcome { get; private set; }
        internal UnitCommand LastDoorOrder { get; private set; }
        internal string LastObservation { get; private set; } = "not-observed";
        internal long BindCount { get; private set; }
        internal long ReleaseCount { get; private set; }
        internal long TerminalCount { get; private set; }
        internal long ExhaustedCount { get; private set; }
        internal long ReplacedTravelCount { get; private set; }
        internal long SettlementCount { get; private set; }
        internal int ReleasedByNewerOrderCount { get; private set; }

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
            if (MountedCarriedRequestFlow.Complete(this, ticket, executed) != MountedCarriedRequestAction.Keep) ReleasedByNewerOrderCount++;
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
            if (RefuseInDoorway(command, interaction?.Interaction as StandardDoor)) return true;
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
            // Stepping out of a door's way ends for an order that needs the mount, and for no other.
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
            LastDoorOutcome = null;
            LastDoorOrder = null;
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

        internal void Update()
        {
            // Native can finish or drop an order without interrupting it or ticking its approach.
            Orders.CheckTravel();
            if (approach != null && !approach.IsLive) Release("carried command ended");
            if (doorUse != null && doorUse.Command.IsFinished) SettleDoor(doorUse.Command);
            var settling = settlement;
            if (settling != null)
            {
                settling.Tick();
                if (settling.IsFinished)
                {
                    var settled = settling.Outcome;
                    logger.Info("Mounted door occupancy settled: mountId=" + settled.MountId + "; settled=" + settled.OccupancySettled +
                        " (" + settled.OccupancySettleGameSeconds.ToString("F2") + " s); footprintClear=" + settled.FootprintClear +
                        "; recovery=" + settled.RecoveryDisposition + "/" + settled.RecoveryTerminal +
                        "; footprintClearAfter=" + settled.FootprintClearAfterRecovery + "; slotRestored=" + settled.MountMoveSlotRestored);
                    if (ReferenceEquals(settlement, settling)) settlement = null;
                }
            }
            Journal.Settle();
        }

        internal void ObserveInterrupt(UnitCommand command)
        {
            Orders.ForgetTravel(command);
            ReleaseApproachOf(command, "carried command interrupted");
        }

        // The native group stop reaches only commands that ticked their own approach, which a carried one never does.
        internal bool InterruptApproaching()
        {
            var carried = approach?.Command;
            if (carried == null || carried.IsStarted || carried.IsFinished) return false;
            carried.Interrupt();
            return true;
        }

        // The player's Stop or Hold for this pair. The game ends orders only on the units selected and, for Hold, only those that walk
        // by themselves; the pair is one, whichever of the two is selected and whichever of them walks. Within reach a held rider acts.
        internal void EndForStop(bool hold)
        {
            var order = hold ? "hold" : "stop";
            Orders.EndFor(order, true, hold);
            var carried = approach?.Command;
            if (carried != null && !carried.IsStarted && (!hold || MountedInteractionJournal.NeedsApproach(carried))) InterruptApproaching();
        }

        // Dismount, load, mod disable and whatever else ends the pair's work: nothing of an interaction outlives it.
        internal void Cancel(string reason)
        {
            Orders.ForgetTravel();
            Release(reason);
            doorUse = null;
            CancelSettlement(reason);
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

        internal void CancelSettlement(string reason)
        {
            var yielding = settlement;
            settlement = null;
            if (yielding != null && !yielding.IsFinished) yielding.Cancel(reason);
        }

        private void HandleTerminal(MountedCarriedApproach ended, MountedCarriedApproachOutcome outcome)
        {
            LastOutcome = outcome;
            lastCarried = ended.Command;
            TerminalCount++;
            if (ReferenceEquals(approach, ended)) approach = null;
            var message = !outcome.Satisfied && outcome.TerminalReason != null ? MountedCarriedApproachPolicy.ExhaustedFeedback(ended.Kind, host.MountName)
                : !outcome.Satisfied && outcome.NativeApproachEndSignalled ? MountedCarriedApproachPolicy.ShortEndFeedback(ended.Kind, host.MountName) : null;
            if (!outcome.Satisfied && outcome.TerminalReason != null) ExhaustedCount++;
            // What a cutscene ordered is not the player's to be told about.
            if (message != null && ended.Command?.Cutscene != true) host.Warn(message, MountedCombatRejectionCode.NoPath);
            if (!ReferenceEquals(ended.Door, null)) SettleDoor(ended.Command);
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

        // Native UnitInteractWithObject.OnAction, the one place where an order does what it is for, whether the mount brought the rider
        // there, the rider was in reach already or somebody else moves the mount. False: the order fails without touching the door.
        internal bool BeginUse(UnitInteractWithObject command)
        {
            var door = command.Interaction as StandardDoor;
            if (host.Disposed || door == null || relationship.State != RelationshipState.Mounted ||
                command.Executor == null || command.Executor != relationship.Rider) return true;
            if (doorUse != null && doorUse.Command.IsFinished) SettleDoor(doorUse.Command);
            // The door or the mount can have moved since the order began.
            if (WouldShutOnThePair(command, door))
            {
                ReportDoorway(command, door);
                return false;
            }
            doorUse = new MountedDoorUse(command, door, relationship.Mount.Position);
            return true;
        }

        internal void EndUse(UnitInteractWithObject command, bool used)
        {
            if (doorUse == null || !ReferenceEquals(doorUse.Command, command)) return;
            if (used) doorUse.Done(); else doorUse = null;
        }

        // What a scene or the party AI orders runs as it was written.
        private bool WouldShutOnThePair(UnitCommand command, StandardDoor door)
        {
            var origin = InteractionOrderOrigin.Of(command);
            return origin != OrderOrigin.Scene && origin != OrderOrigin.PartyAi && MountedFootprintProbe.ClosingWouldEmbed(door, relationship.Mount);
        }

        // Before the order starts, so that a refusal costs no action.
        private bool RefuseInDoorway(UnitCommand command, StandardDoor door)
        {
            if (door == null || MountedInteractionJournal.NeedsApproach(command) || !WouldShutOnThePair(command, door)) return false;
            command.Interrupt();
            ReportDoorway(command, door);
            return true;
        }

        private void ReportDoorway(UnitCommand command, StandardDoor door)
        {
            LastDoorOutcome = Report(command, null);
            LastDoorOutcome.PreventionRefused = true;
            LastDoorOutcome.TerminalReason = "closing " + door.name + " would embed the pair standing in its doorway";
            logger.Info("Mounted door order refused: " + LastDoorOutcome.TerminalReason + "; riderId=" + LastDoorOutcome.RiderId +
                "; mountId=" + LastDoorOutcome.MountId + ".");
            host.Warn(MountedCarriedApproachPolicy.DoorwayFeedback, MountedCombatRejectionCode.NoPath);
        }

        // How the pair got there, and what the order did at the door. Only a real use counts: the game can also end an order as a
        // success without carrying it out.
        private MountedDoorInteractionOutcome Report(UnitCommand command, MountedDoorUse use)
        {
            var approached = ReferenceEquals(lastCarried, command) && LastOutcome != null ? LastOutcome :
                new MountedCarriedApproachOutcome { MountMoveSlotRestored = true };
            LastDoorOrder = command;
            return new MountedDoorInteractionOutcome
            {
                Result = command.IsFinished ? command.Result.ToString() : approached.Result ?? "running",
                RiderId = approached.RiderId ?? relationship.Rider?.UniqueId,
                MountId = approached.MountId ?? relationship.Mount?.UniqueId,
                InteractionCount = use != null && use.IsDone ? 1 : 0,
                DelegatedMoveStartCount = approached.DelegatedMoveStartCount,
                DelegatedMoveTickCount = approached.DelegatedMoveTickCount,
                DoorStateChanged = use != null && use.Moved,
                RiderPathSuppressed = relationship.Rider?.View?.AgentASP != null && !relationship.Rider.View.AgentASP.enabled,
                MountMoveSlotRestored = approached.MountMoveSlotRestored,
                TerminalReason = approached.TerminalReason,
                ApproachesWithoutProgress = approached.ApproachesWithoutProgress,
                ApproachElapsedGameSeconds = approached.ApproachElapsedGameSeconds,
                ApproachElapsedOperationalSeconds = approached.ApproachElapsedOperationalSeconds,
                DistanceAtInteraction = use != null ? use.Distance : approached.DistanceAtSatisfaction,
                LineOfSightAtInteraction = use != null ? use.LineOfSight : approached.LineOfSightAtSatisfaction,
                OccupancyRecovery = use != null && use.Moved ? "pending-settlement" : "not-evaluated"
            };
        }

        // A door that opened or shut takes ground the pair may be standing on: once the order is done and the mount is free the pair
        // settles there, unless the mount has left the place by then. Whatever needs the mount after that ends it (TryBind, native Run
        // of another order on the mount).
        private void SettleDoor(UnitCommand command)
        {
            var use = doorUse != null && ReferenceEquals(doorUse.Command, command) ? doorUse : null;
            if (use == null || !use.IsReported) LastDoorOutcome = Report(command, use);
            if (use == null || !command.IsFinished) return;
            var settles = use.Moved && !host.Disposed && relationship.State == RelationshipState.Mounted &&
                relationship.Rider == command.Executor && !host.HasActiveCommand;
            if (settles && !use.IsReported) CancelSettlement("superseded by a later door interaction");
            use.IsReported = true;
            var there = settles && MountedFootprintProbe.Horizontal(relationship.Mount.Position, use.MountPosition) < MovedOnMetres;
            if (there && MountedCarriedApproach.MountMoveSlotHost.HasOtherLive(relationship.Mount.Commands, null)) return;
            doorUse = null;
            if (!there) return;
            settlement = new MountedDoorOccupancySettlement(relationship, relationship.Rider, relationship.Mount, use.Door, use.IsOpen,
                logger, LastDoorOutcome, host.PairedActivation, () => host.MovementOpportunityRecently);
            SettlementCount++;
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
            return carried == null || carried.IsFinished || commands == null || !commands.Contains(carried) && !commands.Queue.Contains(carried);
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

    // One door as native found it when the rider used it, and as it was left right after.
    internal sealed class MountedDoorUse
    {
        internal MountedDoorUse(UnitInteractWithObject command, StandardDoor door, UnityEngine.Vector3 mountPosition)
        {
            MountPosition = mountPosition;
            Command = command;
            Door = door;
            WasOpen = IsOpen = door.GetState();
            var point = command.ApproachPoint;
            Distance = GeometryUtils.MechanicsDistance(point, command.Executor.Position);
            LineOfSight = !command.NeedLoS || !LineOfSightGeometry.Instance.HasObstacle(command.Executor.EyePosition, point, command.GetTargetLOSObjectId());
        }

        internal UnitCommand Command { get; }
        internal StandardDoor Door { get; }
        internal bool WasOpen { get; }
        internal bool IsOpen { get; private set; }
        internal bool IsDone { get; private set; }
        internal bool Moved => IsDone && IsOpen != WasOpen;
        internal UnityEngine.Vector3 MountPosition { get; }
        internal bool IsReported { get; set; }
        internal float Distance { get; }
        internal bool LineOfSight { get; }

        internal void Done()
        {
            IsDone = true;
            IsOpen = Door.GetState();
        }
    }
}
