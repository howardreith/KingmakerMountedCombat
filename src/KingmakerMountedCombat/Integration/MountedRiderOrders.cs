using System;
using System.Collections.Generic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // A newer order ends an older one, although the pair carries them out on two units. On foot the game sees to that by itself: a new
    // command takes the slot of the old one. While mounted a walk runs on the mount and an interaction on the rider, so neither finds
    // the other in its slots.
    //   the player walks, or attacks with the mount:  the rider's waiting interactions end (EndFor), and so does an ability that
    //                                                 the mount would have to carry the rider to; one in reach is used while riding
    //   the player sends only the mount, in a turn:   what the mount would have to carry the rider to ends, and nothing else
    //                                                 (EndCarriedFor); otherwise the mount would come back for it afterwards
    //   the player takes the stick:                   those that waited at that moment end, once the stick command is really running
    //   the player interacts:                         the travel the mount had at that moment ends (TakeTravel)
    internal sealed class MountedRiderOrders
    {
        private readonly GameMountedRelationshipService relationship;
        private readonly IMountedInteractionHost host;
        private readonly IModLogger logger;
        private readonly Action<UnitCommand, string> releaseApproach;
        private readonly MountedStickOrderCapture stickCapture = new MountedStickOrderCapture();
        private List<object> stagedForStick;
        private UnitCommand underStick;
        private int underStickFrame = -2;
        private UnitCommand travelOrder, travel;

        internal MountedRiderOrders(GameMountedRelationshipService relationship, IMountedInteractionHost host, IModLogger logger,
            Action<UnitCommand, string> releaseApproach)
        {
            this.relationship = relationship;
            this.host = host;
            this.logger = logger;
            this.releaseApproach = releaseApproach;
        }

        private bool PairIsLive => !host.Disposed && relationship.State == RelationshipState.Mounted;

        private static MountedCarriedCommandKind Kind(UnitCommand command) =>
            MountedCarriedApproachPolicy.Classify(command is UnitUseAbility, MountedInteractionDirector.Classify(command));

        internal static bool YieldsToNewerOrder(UnitCommand pending) =>
            MountedCarriedApproachPolicy.NewerOrderDisplacesRiderOrder(Kind(pending), pending.IsStarted, pending.IsFinished, pending.AiAction != null);

        // What this service answers for: what the rider was told to use, by the player or by nobody in particular. A scene's and the
        // party AI's orders run as they were given; attacks, a charge, mounting and dismounting have owners of their own.
        internal bool IsOrdinary(UnitCommand command)
        {
            var origin = InteractionOrderOrigin.Of(command);
            if (origin == OrderOrigin.Scene || origin == OrderOrigin.PartyAi) return false;
            var ability = command as UnitUseAbility;
            return ability != null ? !host.IsChargeAction(ability) && !host.IsPairAction(ability) :
                MountedInteractionDirector.Classify(command) != MountedCarriedInteractionClass.NotInteraction;
        }

        private bool Yields(UnitCommand pending) => YieldsInQueue(pending) && (!(pending is UnitUseAbility) || MountedInteractionJournal.NeedsApproach(pending));

        // Native Run clears the queue for a newer order, in reach or not, and the stick's command takes the slot as well.
        private bool YieldsInQueue(UnitCommand pending) => IsOrdinary(pending) &&
            (pending is UnitUseAbility ? !pending.IsStarted && !pending.IsFinished : YieldsToNewerOrder(pending));

        // Slot commands are interrupted, as native Run of the newer order on the rider would do; queued ones are dropped without an end,
        // as its queue clear does. Returns what was retired and from where.
        internal static List<KeyValuePair<UnitCommand, string>> Retire(UnitCommands commands, Func<UnitCommand, bool> endSlot,
            Func<UnitCommand, bool> dropQueued, Action<UnitCommand> interrupt)
        {
            var retired = new List<KeyValuePair<UnitCommand, string>>();
            if (commands == null) return retired;
            if (endSlot != null)
            {
                var raw = commands.Raw;
                for (var index = 0; index < raw.Length; index++)
                {
                    var pending = raw[index];
                    if (pending == null || !endSlot(pending)) continue;
                    interrupt?.Invoke(pending);
                    retired.Add(new KeyValuePair<UnitCommand, string>(pending, "slot"));
                }
            }
            var queue = commands.Queue;
            if (dropQueued == null || queue == null || queue.Count == 0) return retired;
            var dropped = new List<UnitCommand>();
            foreach (var queued in queue) if (queued != null && dropQueued(queued)) dropped.Add(queued);
            foreach (var queued in dropped) { queue.Remove(queued); retired.Add(new KeyValuePair<UnitCommand, string>(queued, "queue")); }
            return retired;
        }

        // The rider's newer order that runs elsewhere than on the rider. The stick (slots false) drops only the queued ones here.
        internal void EndFor(string newerOrder, bool slots = true)
        {
            if (!PairIsLive) return;
            foreach (var entry in Retire(relationship.Rider?.Commands, slots ? Yields : (Func<UnitCommand, bool>)null, YieldsInQueue,
                pending => Interrupt(pending, newerOrder)))
            {
                ForgetTravel(entry.Key);
                Note(entry, newerOrder);
            }
        }

        // The mount's own newer walk, already accepted: what would bring the mount back afterwards ends, waiting in the slot or in the
        // queue. An ability in reach stays in both, unlike for the rider's own walk: nobody told the rider to do something else.
        internal void EndCarriedFor(string newerOrder)
        {
            if (!PairIsLive) return;
            foreach (var entry in Retire(relationship.Rider?.Commands, Yields, Yields, pending => Interrupt(pending, newerOrder)))
            {
                ForgetTravel(entry.Key);
                Note(entry, newerOrder);
            }
        }

        // Before the native stick layer creates its command: the waiting orders whose place it takes, as native Run does to the unit it
        // drives on foot: what waits in its own slots, in reach or not, and elsewhere what is out of reach. Staged until that command
        // exists, so an aborted takeover ends nothing.
        // An order given under a held stick interrupts its drive until the stick has the mount again. That is no new stick: what is in
        // reach is used. The game asks on every frame while the stick is held, so a frame without that means it was let go.
        internal void StageForStick(int frame)
        {
            stagedForStick = null;
            if (frame - underStickFrame > 1) underStick = null;
            underStickFrame = frame;
            if (!PairIsLive) { stickCapture.Discard(); return; }
            var waiting = new List<object>();
            var raw = relationship.Rider?.Commands?.Raw;
            if (raw != null)
            {
                foreach (var pending in raw)
                {
                    if (pending == null) continue;
                    if (!YieldsInQueue(pending)) continue;
                    var sharesSlots = pending.Type == UnitCommand.CommandType.Standard || pending.Type == UnitCommand.CommandType.Move;
                    if (MountedInteractionJournal.NeedsApproach(pending) || sharesSlots && !ReferenceEquals(pending, underStick)) waiting.Add(pending);
                }
            }
            stagedForStick = waiting;
        }

        // driving: the stick had the mount until this order. Otherwise it is held only if the game asked for it just now.
        internal void GivenUnderStick(UnitCommand order, bool driving, int frame)
        {
            if (driving) underStickFrame = frame;
            else if (frame - underStickFrame > 1) return;
            underStick = order;
        }

        internal List<object> TakeStaged()
        {
            var staged = stagedForStick;
            stagedForStick = null;
            return staged;
        }

        internal void BindToStick(UnitCommand stick, List<object> staged)
        {
            if (staged == null || stick == null || !PairIsLive) { stickCapture.Discard(); return; }
            stickCapture.Begin(relationship.MountedPairGeneration, staged);
            stickCapture.Bind(stick);
        }

        // The stick command was not admitted, or the pair parts.
        internal void ForgetStick(UnitCommand stick) => stickCapture.DiscardIfBoundTo(stick);
        internal void ForgetStick() { stagedForStick = null; underStick = null; stickCapture.Discard(); }
        internal void ForgetStickUnless(UnitCommand running) { stagedForStick = null; stickCapture.DiscardUnlessBoundTo(running); }

        // The stick command owns the mount's Move slot now.
        internal void EndForStick(UnitCommand admitted)
        {
            underStick = null;
            var orders = stickCapture.TakeForAdmission(admitted, relationship.MountedPairGeneration);
            if (orders.Count == 0 || !PairIsLive) return;
            foreach (var entry in Retire(relationship.Rider?.Commands, pending => orders.Contains(pending) && !pending.IsStarted && !pending.IsFinished,
                null, pending => Interrupt(pending, "stick movement"))) Note(entry, "stick movement");
        }

        // The travel an interaction may replace is the one the mount has when that order runs, never a later one.
        internal void ObserveRun(UnitCommands container, UnitCommand command)
        {
            if (!PairIsLive || command == null || container == null || container != relationship.Rider?.Commands ||
                !InteractionOrderOrigin.IsPlayers(command) || !MountedCarriedApproachPolicy.ReplacesOwnPlayerTravel(Kind(command))) return;
            var move = relationship.Mount?.Commands?.GetCommand(UnitCommand.CommandType.Move);
            var replaceable = move is UnitMoveTo && !move.IsFinished && !(move is MountedApproachMove) && host.IsPlayersTravel(move);
            travelOrder = replaceable ? command : null;
            travel = replaceable ? move : null;
        }

        internal UnitCommand TravelOf(UnitCommand order) => ReferenceEquals(travelOrder, order) ? travel : null;

        internal UnitCommand TakeTravel(UnitCommand order)
        {
            if (!ReferenceEquals(travelOrder, order)) return null;
            var taken = travel;
            ForgetTravel();
            return taken;
        }

        internal void CheckTravel() => CheckTravel(travelOrder, relationship.Rider?.Commands);

        internal void CheckTravel(UnitCommand order, UnitCommands commands)
        {
            if (order == null || !ReferenceEquals(travelOrder, order)) return;
            if (commands == null || order.IsFinished || travel.IsFinished || !commands.Contains(order) && !commands.Queue.Contains(order)) ForgetTravel();
        }

        // A late interrupt or tick of an older order cannot spend the newer order's travel.
        internal void ForgetTravel(UnitCommand order)
        {
            if (order != null && ReferenceEquals(travelOrder, order)) ForgetTravel();
        }

        internal void ForgetTravel() { travelOrder = null; travel = null; }

        private void Interrupt(UnitCommand pending, string newerOrder)
        {
            ForgetTravel(pending);
            releaseApproach(pending, "superseded by the pair's " + newerOrder);
            pending.Interrupt();
        }

        private void Note(KeyValuePair<UnitCommand, string> ended, string newerOrder)
        {
            logger.TryInfo(() => "Mounted " + newerOrder + " ended the rider's pending order: kind=" + Kind(ended.Key) + "; command=" +
                ended.Key.GetType().Name + "; from=" + ended.Value + "; riderId=" + relationship.Rider.UniqueId + ".");
        }
    }
}
