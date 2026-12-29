using System;
using Kingmaker.Controllers.Clicks;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    internal sealed partial class NativeMountedControlService
    {
        // The pinned native handler reads Commands.Move, which returns only UnitMoveTo.
        // A registered Mount is a UnitUseAbility in that same slot. Capture its exact
        // identity before the native handler, then revalidate after any native callbacks.
        internal UnitUseAbility CaptureNativeMountApproachInterruption(UnitEntityView view)
        {
            if (disposed || !enabled || !registered || serializationSuspended || PointerController.SimulatingClick)
                return null;
            var actor = view?.EntityData;
            if (actor == null || !ReferenceEquals(actor.View, view)) return null;
            var command = ResolveUnactedNativeMount(actor, actor.Commands.GetCommand(UnitCommand.CommandType.Move));
            return command != null && ArrivedForFormerDistance(actor, command) ? null : command;
        }

        // The way of an order that was shortened on it (NativeMountedControlService.MountApproach.cs) may end where the former distance ended it. The game calls that an
        // interruption if it has given the walker the new distance in the meantime, which it does whenever it renews his path. He has arrived where he was sent, once; the
        // order's next approach tick asks for the rest of the way. The next end short of the companion counts like any other.
        private bool ArrivedForFormerDistance(UnitEntityData actor, UnitUseAbility command)
        {
            NativeRelationshipShell shell;
            var mount = command.Target?.Unit;
            // In a turn the game asks for no second path; there an end short of the companion stays an end.
            if (mount == null || CombatController.IsInTurnBasedCombat() && actor.IsInCombat || !relationshipShells.TryGetValue(command, out shell) || !(actor.DistanceTo(mount) <= shell.FormerApproach)) return false;
            shell.FormerApproach = 0f;
            return true;
        }

        internal UnitUseAbility ResolveUnactedNativeMount(UnitEntityData actor, UnitCommand currentMove)
        {
            var command = currentMove as UnitUseAbility;
            if (actor == null || command == null || command.Executor != actor || command.Type != UnitCommand.CommandType.Move ||
                command.IsStarted || command.IsActed || command.IsFinished || command.ExecutionProcess != null)
                return null;
            NativeRelationshipShell shell;
            if (!relationshipShells.TryGetValue(command, out shell) || shell == null ||
                shell.Kind != NativeMountedControlKind.MountCompanion || shell.ProcessBound || shell.Consumed || shell.Retired)
                return null;
            return command;
        }

        internal void CompleteNativeMountApproachInterruption(UnitEntityView view, UnitUseAbility command)
        {
            if (command == null || !ReferenceEquals(command, CaptureNativeMountApproachInterruption(view))) return;
            NativeRelationshipShell shell;
            if (!relationshipShells.TryGetValue(command, out shell)) return;
            // Retire before native OnEnded callbacks can re-enter. Interrupt owns Result,
            // IsFinished and the native end event; no acted flag, cooldown or ledger write.
            RetireShell(shell, "native-movement-interrupted");
            command.Interrupt();
            RecordShellLifecycle(NativeShellStage.ApproachInterrupted, shell.ControlIdentity,
                "native-movement-interrupted", "result=" + command.Result + ";acted=" + command.IsActed +
                ";finished=" + command.IsFinished);
        }
    }
}
