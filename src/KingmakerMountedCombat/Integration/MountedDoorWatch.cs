using System;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View.MapObjects;
using Kingmaker.Visual.FogOfWar;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // What the doors the rider uses mean for the pair. A pair does not shut a door on itself, and a door that moved takes or frees
    // ground the pair may be standing on.
    //   Refuses   before the order starts, so that a refusal costs no action
    //   Begin/End native is about to use the door, and has used it
    //   Update    once the order is over and the mount is free, the pair settles where it stands
    // Each use keeps its own report, from the use to the settlement.
    internal sealed class MountedDoorWatch
    {
        private readonly GameMountedRelationshipService relationship;
        private readonly IMountedInteractionHost host;
        private readonly IModLogger logger;
        // How the rider got to the door of this order, or null.
        private readonly Func<UnitCommand, MountedCarriedApproachOutcome> approachOf;
        // Native is using this door right now; between two frames only if that use threw.
        private MountedDoorUse current;
        // This door has moved, and the pair has not settled yet.
        private MountedDoorUse waiting;
        // The pair settling for that door; it begins anew whenever the mount was busy meanwhile.
        private MountedDoorOccupancySettlement settlement;
        // An order that was reported before native gave its result.
        private UnitCommand unfinished;
        private MountedDoorInteractionOutcome unfinishedOutcome;

        internal MountedDoorWatch(GameMountedRelationshipService relationship, IMountedInteractionHost host, IModLogger logger,
            Func<UnitCommand, MountedCarriedApproachOutcome> approachOf)
        {
            this.relationship = relationship;
            this.host = host;
            this.logger = logger;
            this.approachOf = approachOf;
        }

        internal MountedDoorInteractionOutcome LastOutcome { get; private set; }
        internal UnitCommand LastOrder { get; private set; }
        internal bool IsPending => waiting != null;
        internal UnitMoveTo RecoveryMove => settlement?.RecoveryMove;

        // The next order's report starts afresh.
        internal void Forget()
        {
            LastOutcome = null;
            LastOrder = null;
        }

        internal bool Refuses(UnitCommand command, StandardDoor door)
        {
            if (door == null || MountedInteractionJournal.NeedsApproach(command) || !WouldShutOnThePair(command, door)) return false;
            command.Interrupt();
            ReportRefusal(command, door);
            return true;
        }

        // False: the order fails without touching the door.
        internal bool Begin(UnitInteractWithObject command)
        {
            var door = command.Interaction as StandardDoor;
            if (host.Disposed || door == null || relationship.State != RelationshipState.Mounted ||
                command.Executor == null || command.Executor != relationship.Rider) return true;
            ConcludeAbandoned();
            // The door or the mount can have moved since the order began.
            if (WouldShutOnThePair(command, door))
            {
                ReportRefusal(command, door);
                return false;
            }
            current = new MountedDoorUse(command, door, relationship.Mount.Position);
            return true;
        }

        internal void End(UnitCommand command, bool used)
        {
            var use = current;
            if (use == null || !ReferenceEquals(use.Command, command)) return;
            current = null;
            if (used) Conclude(use);
        }

        internal void ApproachEnded(UnitCommand command)
        {
            if (settlement == null || !ReferenceEquals(waiting.Command, command)) Report(command);
        }

        internal void Update()
        {
            ConcludeAbandoned();
            if (unfinished != null && (unfinished.IsFinished || IsDropped(unfinished)))
            {
                unfinishedOutcome.Result = ResultOf(unfinished);
                unfinished = null;
                unfinishedOutcome = null;
            }
            Settle();
        }

        internal void CancelSettlement(string reason)
        {
            var use = waiting;
            var running = settlement;
            waiting = null;
            settlement = null;
            if (running != null) running.Cancel(reason);
            else if (use != null) Drop(use, "cancelled", reason);
        }

        internal void Cancel(string reason)
        {
            current = null;
            CancelSettlement(reason);
        }

        // Native threw out of the use. What it threw is native's; what became of the door still counts.
        private void ConcludeAbandoned()
        {
            var use = current;
            current = null;
            if (use == null) return;
            use.Abandoned = true;
            use.Done();
            if (use.Moved) Conclude(use);
        }

        private void Conclude(MountedDoorUse use)
        {
            use.Done();
            var outcome = Report(use.Command);
            outcome.InteractionCount = 1;
            outcome.DoorStateChanged = use.Moved;
            outcome.DistanceAtInteraction = use.Distance;
            outcome.LineOfSightAtInteraction = use.LineOfSight;
            // A door that stayed as it was changes nothing for one that has moved before it.
            if (!use.Moved) return;
            CancelSettlement("superseded by a later door interaction");
            outcome.OccupancyRecovery = "pending-settlement";
            use.Outcome = outcome;
            waiting = use;
        }

        // The mount may be busy with something else, for the pair or for a scene: the pair settles after that, unless the mount has
        // left the place by then. Whatever needs the mount for the pair meanwhile cancels it (CancelSettlement).
        private void Settle()
        {
            var use = waiting;
            if (use == null) return;
            if (settlement == null || !settlement.HasBegunToMove)
            {
                var mount = relationship.Mount;
                var lost = host.Disposed || relationship.State != RelationshipState.Mounted || relationship.Rider != use.Command.Executor ? "pair-lost" :
                    !use.Door ? "door-gone" :
                    MountedFootprintProbe.Horizontal(mount.Position, use.MountPosition) >= LeftMetres ? "mount-left" : null;
                if (lost != null)
                {
                    waiting = null;
                    settlement = null;
                    Drop(use, lost, null);
                    return;
                }
                // Its ground and its clocks count only from the moment on which the mount is free.
                if (MountIsBusy || !IsOver(use)) { settlement = null; return; }
                if (use.Command.IsFinished || IsDropped(use.Command)) use.Outcome.Result = ResultOf(use.Command);
                if (settlement == null)
                    settlement = new MountedDoorOccupancySettlement(relationship, relationship.Rider, mount, use.Door, use.IsOpen,
                        logger, use.Outcome, host.PairedActivation, () => host.MovementOpportunityRecently);
            }
            var settling = settlement;
            settling.Tick();
            if (!settling.IsFinished || !ReferenceEquals(settlement, settling)) return;
            waiting = null;
            settlement = null;
            var settled = use.Outcome;
            logger.Info("Mounted door occupancy settled: mountId=" + settled.MountId + "; settled=" + settled.OccupancySettled +
                " (" + settled.OccupancySettleGameSeconds.ToString("F2") + " s); footprintClear=" + settled.FootprintClear +
                "; recovery=" + settled.RecoveryDisposition + "/" + settled.RecoveryTerminal +
                "; footprintClearAfter=" + settled.FootprintClearAfterRecovery + "; slotRestored=" + settled.MountMoveSlotRestored);
        }

        // A mount that has come this far from where a door was used is no longer in that door's way.
        private const float LeftMetres = 0.3f;

        // An order whose use threw stands still until native interrupts it, nine seconds later. The door has moved all the same.
        private bool IsOver(MountedDoorUse use) => use.Abandoned || use.Command.IsFinished || IsDropped(use.Command);

        // Native can drop an order without finishing it; it never has a result.
        private bool IsDropped(UnitCommand command) => !MountedInteractionDirector.Holds(relationship.Rider?.Commands, command);
        private static string ResultOf(UnitCommand command) => command.IsFinished ? command.Result.ToString() : "dropped";

        private bool MountIsBusy =>
            host.HasActiveCommand || MountedCarriedApproach.MountMoveSlotHost.HasOtherLive(relationship.Mount?.Commands, null);

        private static void Drop(MountedDoorUse use, string disposition, string reason)
        {
            use.Outcome.OccupancyRecovery = "not-evaluated";
            use.Outcome.RecoveryDisposition = disposition;
            use.Outcome.RecoveryCancelReason = reason;
        }

        // What a scene or the party AI orders runs as it was written.
        private bool WouldShutOnThePair(UnitCommand command, StandardDoor door)
        {
            var origin = InteractionOrderOrigin.Of(command);
            return origin != OrderOrigin.Scene && origin != OrderOrigin.PartyAi && MountedFootprintProbe.ClosingWouldEmbed(door, relationship.Mount);
        }

        private void ReportRefusal(UnitCommand command, StandardDoor door)
        {
            var outcome = Report(command);
            outcome.PreventionRefused = true;
            outcome.TerminalReason = "closing " + door.name + " would embed the pair standing in its doorway";
            logger.Info("Mounted door order refused: " + outcome.TerminalReason + "; riderId=" + outcome.RiderId + "; mountId=" + outcome.MountId + ".");
            host.Warn(MountedCarriedApproachPolicy.DoorwayFeedback, MountedCombatRejectionCode.NoPath);
        }

        // One report for each order, however often there is something new to say about it. Only a real use counts as one: the game can
        // also end an order as a success without carrying it out.
        private MountedDoorInteractionOutcome Report(UnitCommand command)
        {
            if (LastOutcome == null || !ReferenceEquals(LastOrder, command))
            {
                LastOrder = command;
                LastOutcome = new MountedDoorInteractionOutcome
                {
                    RiderId = relationship.Rider?.UniqueId, MountId = relationship.Mount?.UniqueId, MountMoveSlotRestored = true, OccupancyRecovery = "not-evaluated"
                };
            }
            var outcome = LastOutcome;
            var approached = approachOf(command);
            outcome.Result = command.IsFinished ? command.Result.ToString() : approached?.Result ?? "running";
            unfinished = command.IsFinished ? null : command;
            unfinishedOutcome = command.IsFinished ? null : outcome;
            outcome.RiderPathSuppressed = relationship.Rider?.View?.AgentASP != null && !relationship.Rider.View.AgentASP.enabled;
            if (approached == null) return outcome;
            outcome.RiderId = approached.RiderId ?? outcome.RiderId;
            outcome.MountId = approached.MountId ?? outcome.MountId;
            outcome.DelegatedMoveStartCount = approached.DelegatedMoveStartCount;
            outcome.DelegatedMoveTickCount = approached.DelegatedMoveTickCount;
            outcome.MountMoveSlotRestored = approached.MountMoveSlotRestored;
            if (!outcome.PreventionRefused) outcome.TerminalReason = approached.TerminalReason;
            outcome.ApproachesWithoutProgress = approached.ApproachesWithoutProgress;
            outcome.ApproachElapsedGameSeconds = approached.ApproachElapsedGameSeconds;
            outcome.ApproachElapsedOperationalSeconds = approached.ApproachElapsedOperationalSeconds;
            if (outcome.InteractionCount > 0) return outcome;
            outcome.DistanceAtInteraction = approached.DistanceAtSatisfaction;
            outcome.LineOfSightAtInteraction = approached.LineOfSightAtSatisfaction;
            return outcome;
        }

        // One door as native found it when the rider used it, and as it was left right after.
        private sealed class MountedDoorUse
        {
            internal MountedDoorUse(UnitInteractWithObject command, StandardDoor door, Vector3 mountPosition)
            {
                Command = command;
                Door = door;
                MountPosition = mountPosition;
                wasOpen = IsOpen = door.GetState();
                var point = command.ApproachPoint;
                Distance = GeometryUtils.MechanicsDistance(point, command.Executor.Position);
                LineOfSight = !command.NeedLoS || !LineOfSightGeometry.Instance.HasObstacle(command.Executor.EyePosition, point, command.GetTargetLOSObjectId());
            }

            private readonly bool wasOpen;
            internal UnitCommand Command { get; }
            internal StandardDoor Door { get; }
            internal Vector3 MountPosition { get; }
            internal float Distance { get; }
            internal bool LineOfSight { get; }
            internal bool IsOpen { get; private set; }
            internal bool Moved => IsOpen != wasOpen;
            internal bool Abandoned { get; set; }
            internal MountedDoorInteractionOutcome Outcome { get; set; }

            // What the use set off can have taken the door away as well.
            internal void Done() { if (Door) IsOpen = Door.GetState(); }
        }
    }
}
