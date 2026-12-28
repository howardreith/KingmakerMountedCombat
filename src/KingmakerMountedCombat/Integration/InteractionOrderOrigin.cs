using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using Harmony12;
using Kingmaker.Controllers.Clicks;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;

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
    // cutscenes issue. It does not mark what the player orders with an object's icon or with the gamepad; the three native inputs
    // that do so say it here, about the one order they are about to run and its target only.
    internal static class InteractionOrderOrigin
    {
        private static readonly ConditionalWeakTable<UnitCommand, object> inputOrders = new ConditionalWeakTable<UnitCommand, object>();

        // Called inside those inputs with the order they built, on its way to UnitCommands.Run.
        internal static UnitCommand FromPlayerInput(UnitCommand command)
        {
            var target = command != null && IsInteraction(command) && !PointerController.SimulatingClick ? Target(command) : null;
            if (target != null) inputOrders.GetValue(command, _ => target);
            return command;
        }

        // The input keeps its own calls and values: only the order passes through FromPlayerInput just before each native Run.
        internal static IEnumerable<CodeInstruction> MarkOrders(IEnumerable<CodeInstruction> instructions, MethodBase input)
        {
            var run = typeof(UnitCommands).GetMethod(nameof(UnitCommands.Run), new[] { typeof(UnitCommand) });
            var mark = typeof(InteractionOrderOrigin).GetMethod(nameof(FromPlayerInput), BindingFlags.Static | BindingFlags.NonPublic);
            var output = new List<CodeInstruction>();
            var marked = 0;
            foreach (var instruction in instructions)
            {
                if (run != null && run.Equals(instruction.operand))
                {
                    // A branch to the call must pass through the mark as well.
                    var call = new CodeInstruction(OpCodes.Call, mark);
                    call.labels.AddRange(instruction.labels);
                    instruction.labels.Clear();
                    output.Add(call);
                    marked++;
                }
                output.Add(instruction);
            }
            if (marked == 0) throw new InvalidOperationException("Native player input runs no order: " + input?.DeclaringType?.Name + "." + input?.Name + ".");
            return output;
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
