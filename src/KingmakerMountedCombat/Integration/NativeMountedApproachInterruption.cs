using System;
using Kingmaker.Controllers.Clicks;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using TurnBased.Controllers;
using UnityEngine;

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
            return command != null && EndedFormerWay(actor, command) ? null : command;
        }

        // The way an order had when it was shortened (NativeMountedControlService.MountApproach.cs) ends where the former distance ended it. The game calls that an
        // interruption if it has given the walker the new distance in the meantime, which it does as soon as it looks for a new path. He has arrived where he was sent, and
        // the order's next approach tick asks for the rest. Only the end of that very way counts: a walker who is stuck (UnitMovementAgent.TickMovement, seven seconds) and
        // the end of any later path are interruptions like any other. Where he is, is asked as the game has just asked it: his model against the walk's own goal. His
        // recorded position is still the one of the step before (UnitMoveController.Tick writes it after the walk's tick).
        private bool EndedFormerWay(UnitEntityData actor, UnitUseAbility command)
        {
            NativeRelationshipShell shell;
            var agent = actor.View.AgentASP;
            var goal = agent == null ? null : WalkDestinationField.GetValue(agent) as Vector3?;
            float distance;
            // In a turn the game asks for no second path; there an end short of the companion stays an end.
            if (goal == null || agent.Path == null || CombatController.IsInTurnBasedCombat() && actor.IsInCombat || !relationshipShells.TryGetValue(command, out shell)) return false;
            return shell.FormerWays != null && shell.FormerWays.TryGetValue(agent.Path.pathID, out distance) && GeometryUtils.MechanicsDistance(agent.transform.position, goal.Value) <= distance && (float)StuckTimeField.GetValue(agent) <= 7f;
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
