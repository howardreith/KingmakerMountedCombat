using System.Runtime.CompilerServices;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    internal enum OrderOrigin
    {
        // Nothing says who gave the order. It is carried like the player's, but it cancels nothing the player ordered before.
        Unmarked,
        Player,
        PartyAi,
        Scene
    }

    // Who gave a unit an order: the one answer for every interaction rule. The game marks what its mouse handlers, the brain and
    // cutscenes issue. It does not mark what the player orders with an object's icon or with the gamepad; an interaction order
    // that runs inside one of those three native inputs is remembered as the player's, for that command and its target only.
    internal static class InteractionOrderOrigin
    {
        private static readonly ConditionalWeakTable<UnitCommand, object> inputOrders = new ConditionalWeakTable<UnitCommand, object>();

        // The frame counts too, so an input that failed half-way marks nothing later.
        private static int inputFrame = -1;

        internal static void OpenInput() => inputFrame = Time.frameCount;

        internal static void CloseInput() => inputFrame = -1;

        internal static void ObserveRun(UnitCommand command)
        {
            if (inputFrame >= 0 && inputFrame == Time.frameCount && IsInteraction(command)) Remember(command);
        }

        private static void Remember(UnitCommand command)
        {
            var target = Target(command);
            if (target != null) inputOrders.GetValue(command, _ => target);
        }

        internal static OrderOrigin Of(UnitCommand command)
        {
            if (!ReferenceEquals(command.AiAction, null)) return OrderOrigin.PartyAi;
            if (command.Cutscene) return OrderOrigin.Scene;
            object target;
            return command.CreatedByPlayer || inputOrders.TryGetValue(command, out target) && ReferenceEquals(target, Target(command))
                ? OrderOrigin.Player : OrderOrigin.Unmarked;
        }

        internal static bool IsPlayers(UnitCommand command) => Of(command) == OrderOrigin.Player;

        internal static bool IsInteraction(UnitCommand command) =>
            command is UnitInteractWithObject || command is UnitInteractWithUnit || command is UnitLootUnit;

        private static object Target(UnitCommand command)
        {
            var order = command as UnitInteractWithObject;
            return order != null ? (object)order.Interaction : command.TargetUnit;
        }
    }
}
