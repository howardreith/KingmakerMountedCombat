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

        private static bool IsInteractionOrder(UnitCommand command) =>
            command is UnitInteractWithObject || command is UnitInteractWithUnit || command is UnitLootUnit;

        private static double GameSeconds => Game.Instance?.TimeController?.GameTime.TotalSeconds ?? 0d;

        // Returns true when the order was declined and interrupted; the native approach must then be skipped.
        private bool SettleUncarriedInteraction(UnitCommand command, UnitInteractWithObject interaction, MountedCarriedInteractionFacts facts, string detail)
        {
            if (!IsInteractionOrder(command) || PointerController.SimulatingClick || relationship.State != RelationshipState.Mounted ||
                command.Executor == null || command.Executor != relationship.Rider || command.IsStarted || command.IsFinished) return false;
            var decision = MountedInteractionDecisionPolicy.Uncarried(command.AiAction != null, command.ShouldUnitApproach);
            var reason = decision == MountedInteractionDecision.Native
                ? command.AiAction != null ? "party AI order" : "already in range"
                : MountedInteractionDecisionPolicy.DeclineReason(facts);
            ObserveInteraction(command, interaction, decision, reason, facts, detail);
            if (decision != MountedInteractionDecision.Declined) return false;
            command.Interrupt();
            WarnPlayer(MountedInteractionDecisionPolicy.DeclinedFeedback(MountDisplayName), MountedCombatRejectionCode.NoPath);
            return true;
        }

        private void ObserveInteraction(UnitCommand command, UnitInteractWithObject interaction, MountedInteractionDecision decision, string reason,
            MountedCarriedInteractionFacts facts, string detail)
        {
            if (!IsInteractionOrder(command) || PointerController.SimulatingClick) return;
            var known = observedInteractions.Find(entry => ReferenceEquals(entry.Command, command));
            if (known != null && known.Decision == decision && known.Reason == reason) return;
            if (known == null)
            {
                if (observedInteractions.Count >= MaximumObservedInteractions) observedInteractions.RemoveAt(0);
                observedInteractions.Add(known = new ObservedInteraction { Command = command, At = GameSeconds });
            }
            known.Decision = decision;
            known.Reason = reason;
            TryLog(() => "Mounted interaction decision: part=" + (interaction?.Interaction?.GetType().Name ?? "unit") +
                "; type=" + (interaction?.Interaction?.Type.ToString() ?? "Approach") + "; command=" + command.GetType().Name +
                "; origin=" + (command.AiAction != null ? "party-ai" : MountedCarriedInteractionFactReader.IsPlayerOrder(command) ? "player" : "unmarked") +
                "; decision=" + MountedInteractionDecisionPolicy.Text(decision) + "; reason=" + reason +
                "; outcome=" + MountedCarriedInteractionClassifier.DescribeOutcome(facts) + (detail != null ? "(" + detail + ")" : string.Empty) +
                DescribeInteractionTarget(command, interaction) + "; radius=" + command.ApproachRadius.ToString("F2", CultureInfo.InvariantCulture) +
                "; frame=" + Time.frameCount + ".");
        }

        private string DescribeInteractionTarget(UnitCommand command, UnitInteractWithObject interaction) =>
            "; riderId=" + relationship.Rider?.UniqueId + "; target=" + (command.TargetUnit?.CharacterName ?? interaction?.Interaction?.name ?? "<none>") +
            "; targetId=" + (command.TargetUnit?.UniqueId ?? interaction?.Interaction?.MapObject?.Data?.UniqueId ?? "<none>") +
            "; distance=" + RiderDistance(command);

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

        private void ObserveDoorDecision(StandardDoor door, MountedInteractionDecision decision, string reason)
        {
            if (PointerController.SimulatingClick) return;
            TryLog(() => "Mounted interaction decision: part=" + door.GetType().Name + "; type=" + door.Type +
                "; command=" + nameof(MountedDoorInteractionCommand) + "; origin=player; decision=" + MountedInteractionDecisionPolicy.Text(decision) +
                "; reason=" + reason + "; outcome=door; riderId=" + relationship.Rider?.UniqueId + "; target=" + door.name +
                "; targetId=" + (door.MapObject?.Data?.UniqueId ?? "<none>") + "; frame=" + Time.frameCount + ".");
        }

        // A Direct interaction runs at once from any distance, without a command: nothing approaches and nothing can be left pending.
        internal bool ObserveDirectInteraction(UnitEntityData user, InteractionComponent interaction)
        {
            if (disposed || relationship.State != RelationshipState.Mounted || user == null || user != relationship.Rider) return false;
            TryLog(() => "Mounted interaction decision: part=" + interaction.GetType().Name + "; type=" + interaction.Type +
                "; command=none; origin=player; decision=native; reason=acts at once from any distance; riderId=" + relationship.Rider?.UniqueId +
                "; target=" + interaction.name + "; targetId=" + (interaction.MapObject?.Data?.UniqueId ?? "<none>") + "; frame=" + Time.frameCount + ".");
            return true;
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
