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
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // What becomes of an interaction the rider was ordered to make while mounted. Every one is carried, acts natively from where the
    // rider is, waits for a pair operation that will end, or is declined with a message: none is left to a native approach the seated
    // rider cannot walk. Each decision is logged once, and an interaction that was not carried also logs how it ended.
    internal sealed class MountedInteractionJournal
    {
        private const int MaximumObserved = 8;
        private readonly GameMountedRelationshipService relationship;
        private readonly IMountedInteractionHost host;
        private readonly IModLogger logger;
        private readonly List<Entry> entries = new List<Entry>();

        private sealed class Entry
        {
            internal UnitCommand Command;
            internal MountedInteractionDecision Decision;
            internal string Reason;
            internal double At;
        }

        internal MountedInteractionJournal(GameMountedRelationshipService relationship, IMountedInteractionHost host, IModLogger logger)
        {
            this.relationship = relationship;
            this.host = host;
            this.logger = logger;
        }

        internal int ObservedCount => entries.Count;

        private static double GameSeconds => Game.Instance?.TimeController?.GameTime.TotalSeconds ?? 0d;

        // An object the game destroyed has no position left to measure: nobody can reach it.
        internal static bool NeedsApproach(UnitCommand command)
        {
            try { return command.ShouldUnitApproach; }
            catch (Exception) { return true; }
        }

        // Still in a slot or in the queue. The game drops an order without a word when another takes its place in some ways.
        internal static bool Holds(UnitCommands commands, UnitCommand command)
        {
            return commands != null && (commands.Contains(command) || commands.Queue.Contains(command) || ReferenceEquals(commands.PreviousCommand, command));
        }

        // The rider acts only in the rider's own turn. An order the player gives at any other time is refused in words and replaces
        // nothing; the game itself would take it and quietly drop it when the turn begins.
        internal bool AllowInThisTurn(UnitCommands container, UnitCommand command)
        {
            if (host.Disposed || PointerController.SimulatingClick || !InteractionOrderOrigin.IsInteraction(command) ||
                relationship.State != RelationshipState.Mounted || container == null || container != relationship.Rider?.Commands) return true;
            var origin = InteractionOrderOrigin.Of(command);
            if (origin == OrderOrigin.Scene || origin == OrderOrigin.PartyAi) return true;
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            if (MountedInteractionRoutingPolicy.CanAdmitInCurrentTurn(CombatController.IsInTurnBasedCombat(), turn?.Unit == relationship.Rider,
                turn != null && turn.Status == TurnController.TurnStatus.Preparing, turn != null && turn.IsActing)) return true;
            logger.TryInfo(() => "Mounted interaction refused (nothing replaced): not the rider's turn; command=" + command.GetType().Name +
                "; frame=" + Time.frameCount + ".");
            host.Warn(MountedCarriedApproachPolicy.WrongTurnFeedback, MountedCombatRejectionCode.WrongTurn);
            return false;
        }

        // An interaction the mount does not walk for. True when it was declined and interrupted; its native approach must then be skipped.
        internal bool SettleUncarried(UnitCommand command, MountedCarriedInteractionFacts facts, string detail)
        {
            if (!InteractionOrderOrigin.IsInteraction(command) || PointerController.SimulatingClick || relationship.State != RelationshipState.Mounted ||
                command.Executor == null || command.Executor != relationship.Rider || command.IsStarted || command.IsFinished) return false;
            var origin = InteractionOrderOrigin.Of(command);
            // What a cutscene or the party AI ordered is not the player's to be told about.
            var decision = MountedInteractionDecisionPolicy.Uncarried(origin == OrderOrigin.PartyAi || origin == OrderOrigin.Scene, NeedsApproach(command));
            var reason = decision == MountedInteractionDecision.Native
                ? origin == OrderOrigin.PartyAi ? "party AI order" : origin == OrderOrigin.Scene ? "cutscene order" : "already in range"
                : MountedInteractionDecisionPolicy.DeclineReason(facts);
            var declinedBefore = entries.Exists(entry => ReferenceEquals(entry.Command, command) && entry.Decision == MountedInteractionDecision.Declined);
            Observe(command, decision, reason, facts, detail);
            if (decision != MountedInteractionDecision.Declined) return false;
            if (declinedBefore) return true;
            // Native ends the command first and then plays the object's stop sound, which a destroyed object cannot do.
            try { command.Interrupt(); }
            catch (Exception exception) { logger.TryException("Declined interaction", exception); }
            host.Warn(MountedInteractionDecisionPolicy.DeclinedFeedback(host.MountName), MountedCombatRejectionCode.NoPath);
            return true;
        }

        internal void Observe(UnitCommand command, MountedInteractionDecision decision, string reason, MountedCarriedInteractionFacts facts, string detail)
        {
            if (!InteractionOrderOrigin.IsInteraction(command) || PointerController.SimulatingClick) return;
            var known = entries.Find(entry => ReferenceEquals(entry.Command, command));
            if (known != null && known.Decision == decision && known.Reason == reason) return;
            if (known == null)
            {
                if (entries.Count >= MaximumObserved) entries.RemoveAt(0);
                entries.Add(known = new Entry { Command = command, At = GameSeconds });
            }
            known.Decision = decision;
            known.Reason = reason;
            var interaction = command as UnitInteractWithObject;
            logger.TryInfo(() => "Mounted interaction decision: part=" + (interaction == null ? "unit" : interaction.Interaction?.GetType().Name ?? "<none>") +
                "; type=" + (interaction?.Interaction?.Type.ToString() ?? "Approach") + "; command=" + command.GetType().Name +
                "; origin=" + OriginText(InteractionOrderOrigin.Of(command)) +
                "; decision=" + MountedInteractionDecisionPolicy.Text(decision) + "; reason=" + reason +
                "; outcome=" + MountedCarriedInteractionClassifier.DescribeOutcome(facts) + (detail != null ? "(" + detail + ")" : string.Empty) +
                DescribeTarget(command) + "; radius=" + command.ApproachRadius.ToString("F2", CultureInfo.InvariantCulture) +
                "; frame=" + Time.frameCount + ".");
        }

        // The end of each interaction that was not carried (a carried one has its own terminal line). Native can drop one without a result.
        internal void Settle()
        {
            for (var index = entries.Count - 1; index >= 0; index--)
            {
                var entry = entries[index];
                var finished = entry.Command.IsFinished;
                if (!finished && Holds(relationship.Rider?.Commands, entry.Command)) continue;
                entries.RemoveAt(index);
                if (entry.Decision == MountedInteractionDecision.Carried) continue;
                logger.TryInfo(() => "Mounted interaction terminal: command=" + entry.Command.GetType().Name + "; decision=" +
                    MountedInteractionDecisionPolicy.Text(entry.Decision) + "; reason=" + entry.Reason + "; outcome=" + (finished ? entry.Command.Result.ToString() : "dropped") +
                    DescribeTarget(entry.Command) + "; elapsedSeconds=" + (GameSeconds - entry.At).ToString("F2", CultureInfo.InvariantCulture) +
                    "; frame=" + Time.frameCount + ".");
            }
        }

        // A Direct interaction runs at once from any distance, without a command: nothing approaches and nothing can be left pending.
        internal bool ObserveDirect(UnitEntityData user, InteractionComponent interaction)
        {
            if (host.Disposed || relationship.State != RelationshipState.Mounted || user == null || user != relationship.Rider) return false;
            logger.TryInfo(() => "Mounted interaction decision: part=" + interaction.GetType().Name + "; type=" + interaction.Type +
                "; command=none; origin=player; decision=native; reason=acts at once from any distance; outcome=native; riderId=" +
                relationship.Rider?.UniqueId + "; target=" + ObjectName(interaction) + "; targetId=" + ObjectId(interaction) +
                "; distance=" + (interaction == null ? "<unreadable>" : Metres(GeometryUtils.MechanicsDistance(interaction.transform.position, user.Position))) +
                "; radius=" + (interaction == null ? "<unreadable>" : Metres(interaction.ProximityRadius)) + "; frame=" + Time.frameCount + ".");
            return true;
        }

        private static string OriginText(OrderOrigin origin) =>
            origin == OrderOrigin.PartyAi ? "party-ai" : origin == OrderOrigin.Scene ? "cutscene" : origin == OrderOrigin.Player ? "player" : "unmarked";

        private string DescribeTarget(UnitCommand command)
        {
            var target = (command as UnitInteractWithObject)?.Interaction;
            return "; riderId=" + relationship.Rider?.UniqueId + "; target=" + (command.TargetUnit?.CharacterName ?? ObjectName(target)) +
                "; targetId=" + (command.TargetUnit?.UniqueId ?? ObjectId(target)) + "; distance=" + RiderDistance(command);
        }

        // Unity's own test: a destroyed object keeps its reference but no longer answers for its name.
        private static string ObjectName(InteractionComponent target) => target == null ? "<gone>" : target.name;
        private static string ObjectId(InteractionComponent target) => target == null ? "<none>" : target.MapObject?.Data?.UniqueId ?? "<none>";
        private static string Metres(float value) => value.ToString("F2", CultureInfo.InvariantCulture);

        private static string RiderDistance(UnitCommand command)
        {
            try { return Metres(GeometryUtils.MechanicsDistance(command.ApproachPoint, command.Executor.Position)); }
            catch (Exception) { return "<unreadable>"; }
        }
    }
}
