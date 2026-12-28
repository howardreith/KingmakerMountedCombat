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
using TurnBased.Controllers;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // What becomes of an interaction the rider was ordered to make while mounted. Every one is carried, acts natively from
    // where the rider is, waits for a pair operation that will end, or is declined with a message: none is left to a
    // native approach the carried rider's disabled agent cannot walk. Each decision is logged once, and an interaction
    // that was not carried also logs how it ended.
    internal sealed partial class MountedCombatController
    {
        private const int MaximumObservedInteractions = 8;
        private readonly List<ObservedInteraction> observedInteractions = new List<ObservedInteraction>();

        private sealed class ObservedInteraction
        {
            internal UnitCommand Command;
            internal MountedInteractionDecision Decision;
            internal string Reason;
            internal double At;
        }

        private static double GameSeconds => Game.Instance?.TimeController?.GameTime.TotalSeconds ?? 0d;

        // Returns true when the order was declined and interrupted; the native approach must then be skipped.
        private bool SettleUncarriedInteraction(UnitCommand command, UnitInteractWithObject interaction, MountedCarriedInteractionFacts facts, string detail)
        {
            if (!InteractionOrderOrigin.IsInteraction(command) || PointerController.SimulatingClick || relationship.State != RelationshipState.Mounted ||
                command.Executor == null || command.Executor != relationship.Rider || command.IsStarted || command.IsFinished) return false;
            var origin = InteractionOrderOrigin.Of(command);
            // The game marks what a cutscene issues. Those orders and the party AI's are not the player's to be told about.
            var decision = MountedInteractionDecisionPolicy.Uncarried(origin == OrderOrigin.PartyAi || origin == OrderOrigin.Scene, NeedsApproach(command));
            var reason = decision == MountedInteractionDecision.Native
                ? origin == OrderOrigin.PartyAi ? "party AI order" : origin == OrderOrigin.Scene ? "cutscene order" : "already in range"
                : MountedInteractionDecisionPolicy.DeclineReason(facts);
            var declinedBefore = observedInteractions.Exists(entry => ReferenceEquals(entry.Command, command) && entry.Decision == MountedInteractionDecision.Declined);
            ObserveInteraction(command, interaction, decision, reason, facts, detail);
            if (decision != MountedInteractionDecision.Declined) return false;
            if (declinedBefore) return true;
            // Native ends the command first and then plays the object's stop sound, which a destroyed object cannot do.
            TryContain("Declined interaction", () => command.Interrupt());
            WarnPlayer(MountedInteractionDecisionPolicy.DeclinedFeedback(MountDisplayName), MountedCombatRejectionCode.NoPath);
            return true;
        }

        // An object the game destroyed has no position left to measure: nobody can reach it.
        private static bool NeedsApproach(UnitCommand command)
        {
            try { return command.ShouldUnitApproach; }
            catch (Exception) { return true; }
        }

        private void ObserveInteraction(UnitCommand command, UnitInteractWithObject interaction, MountedInteractionDecision decision, string reason,
            MountedCarriedInteractionFacts facts, string detail)
        {
            if (!InteractionOrderOrigin.IsInteraction(command) || PointerController.SimulatingClick) return;
            var known = observedInteractions.Find(entry => ReferenceEquals(entry.Command, command));
            if (known != null && known.Decision == decision && known.Reason == reason) return;
            if (known == null)
            {
                if (observedInteractions.Count >= MaximumObservedInteractions) observedInteractions.RemoveAt(0);
                observedInteractions.Add(known = new ObservedInteraction { Command = command, At = GameSeconds });
            }
            known.Decision = decision;
            known.Reason = reason;
            TryLog(() => "Mounted interaction decision: part=" + (interaction == null ? "unit" : interaction.Interaction?.GetType().Name ?? "<none>") +
                "; type=" + (interaction?.Interaction?.Type.ToString() ?? "Approach") + "; command=" + command.GetType().Name +
                "; origin=" + OriginText(InteractionOrderOrigin.Of(command)) +
                "; decision=" + MountedInteractionDecisionPolicy.Text(decision) + "; reason=" + reason +
                "; outcome=" + MountedCarriedInteractionClassifier.DescribeOutcome(facts) + (detail != null ? "(" + detail + ")" : string.Empty) +
                DescribeInteractionTarget(command, interaction) + "; radius=" + command.ApproachRadius.ToString("F2", CultureInfo.InvariantCulture) +
                "; frame=" + Time.frameCount + ".");
        }

        private static string OriginText(OrderOrigin origin) =>
            origin == OrderOrigin.PartyAi ? "party-ai" : origin == OrderOrigin.Scene ? "cutscene" : origin == OrderOrigin.Player ? "player" : "unmarked";

        private string DescribeInteractionTarget(UnitCommand command, UnitInteractWithObject interaction) =>
            "; riderId=" + relationship.Rider?.UniqueId + "; target=" + (command.TargetUnit?.CharacterName ?? ObjectName(interaction?.Interaction)) +
            "; targetId=" + (command.TargetUnit?.UniqueId ?? ObjectId(interaction?.Interaction)) + "; distance=" + RiderDistance(command);

        // Unity's own test: a destroyed object keeps its reference but no longer answers for its name.
        private static string ObjectName(InteractionComponent target) => target == null ? "<gone>" : target.name;
        private static string ObjectId(InteractionComponent target) => target == null ? "<none>" : target.MapObject?.Data?.UniqueId ?? "<none>";

        private static string RiderDistance(UnitCommand command)
        {
            try { return GeometryUtils.MechanicsDistance(command.ApproachPoint, command.Executor.Position).ToString("F2", CultureInfo.InvariantCulture); }
            catch (Exception) { return "<unreadable>"; }
        }

        // From the pair update: the end of each interaction that was not carried (a carried one has its own terminal line).
        private void SettleObservedInteractions()
        {
            for (var index = observedInteractions.Count - 1; index >= 0; index--)
            {
                var entry = observedInteractions[index];
                if (!entry.Command.IsFinished) continue;
                observedInteractions.RemoveAt(index);
                if (entry.Decision == MountedInteractionDecision.Carried) continue;
                TryLog(() => "Mounted interaction terminal: command=" + entry.Command.GetType().Name + "; decision=" +
                    MountedInteractionDecisionPolicy.Text(entry.Decision) + "; reason=" + entry.Reason + "; outcome=" + entry.Command.Result +
                    DescribeInteractionTarget(entry.Command, entry.Command as UnitInteractWithObject) +
                    "; elapsedSeconds=" + (GameSeconds - entry.At).ToString("F2", CultureInfo.InvariantCulture) + "; frame=" + Time.frameCount + ".");
            }
        }

        // The rider acts only in the rider's own turn. An order the player gives at any other time is refused in words and replaces
        // nothing; the game itself would take it and quietly drop it when the turn begins.
        private bool AllowInteractionInThisTurn(UnitCommands container, UnitCommand command)
        {
            if (disposed || PointerController.SimulatingClick || !InteractionOrderOrigin.IsInteraction(command) ||
                relationship.State != RelationshipState.Mounted || container == null || container != relationship.Rider?.Commands) return true;
            var origin = InteractionOrderOrigin.Of(command);
            if (origin == OrderOrigin.Scene || origin == OrderOrigin.PartyAi) return true;
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            if (MountedInteractionRoutingPolicy.CanAdmitInCurrentTurn(CombatController.IsInTurnBasedCombat(), turn?.Unit == relationship.Rider,
                turn != null && turn.Status == TurnController.TurnStatus.Preparing, turn != null && turn.IsActing)) return true;
            TryLog(() => "Mounted interaction refused (nothing replaced): not the rider's turn; command=" + command.GetType().Name + "; frame=" + Time.frameCount + ".");
            WarnPlayer(MountedCarriedApproachPolicy.WrongTurnFeedback, MountedCombatRejectionCode.WrongTurn);
            return false;
        }

        private static string ObjectDistance(UnitEntityData unit, InteractionComponent target) => unit == null || target == null ? "<unreadable>"
            : GeometryUtils.MechanicsDistance(target.transform.position, unit.Position).ToString("F2", CultureInfo.InvariantCulture);
        private static string ObjectRadius(InteractionComponent target) =>
            target == null ? "<unreadable>" : target.ProximityRadius.ToString("F2", CultureInfo.InvariantCulture);

        // A Direct interaction runs at once from any distance, without a command: nothing approaches and nothing can be left pending.
        internal bool ObserveDirectInteraction(UnitEntityData user, InteractionComponent interaction)
        {
            if (disposed || relationship.State != RelationshipState.Mounted || user == null || user != relationship.Rider) return false;
            TryLog(() => "Mounted interaction decision: part=" + interaction.GetType().Name + "; type=" + interaction.Type +
                "; command=none; origin=player; decision=native; reason=acts at once from any distance; outcome=native; riderId=" +
                relationship.Rider?.UniqueId + "; target=" + ObjectName(interaction) + "; targetId=" + ObjectId(interaction) +
                "; distance=" + ObjectDistance(user, interaction) + "; radius=" + ObjectRadius(interaction) + "; frame=" + Time.frameCount + ".");
            return true;
        }

        // An order a cutscene issued is not the player's to be told about.
        private void WarnUnlessScripted(bool scripted, string message, MountedCombatRejectionCode code)
        {
            if (!scripted) WarnPlayer(message, code);
        }

        private void WarnPlayer(string message, MountedCombatRejectionCode code)
        {
            if (PointerController.SimulatingClick) return;
            LastFeedback = message;
            LastRejectionCodes = new[] { code };
            TryContain("Mounted order warning", ShowStockFeedback);
        }
    }
}
