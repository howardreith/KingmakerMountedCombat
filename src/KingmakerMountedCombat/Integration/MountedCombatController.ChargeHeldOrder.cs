using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Domain;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    // What the player orders while the pair's charge runs. The ordinary Charge cannot be called off once it has started: a new order
    // waits behind it, and Stop and Hold leave it alone. The pair's charge is several commands on two bodies, so the native queue cannot
    // hold that order (each carrier's own Run clears it, and a raw attack of the rider cannot close the distance). The last order is kept
    // here and given again whole, through the same admission as any other, when the charge and the mount's strike are over. Nothing is
    // paid, granted or prepared for it here. Every boundary that ends the charge from outside drops it.
    internal sealed partial class MountedCombatController
    {
        private sealed class HeldOrder
        {
            internal Action Give;
            internal string What;
            internal long Generation;
            internal bool TurnBased;
            internal TurnController Turn;
        }

        private HeldOrder heldOrder;
        private bool givingHeldOrder;
        internal bool HasHeldChargeOrder => heldOrder != null;
        internal bool ChargeUnderWay => IsChargeUnderWay(chargeOwner);

        private bool WaitsForCharge(UnitCommands container, UnitCommand command, MountedChargeRequestRoute route, bool attackWaiting)
        {
            if (route != MountedChargeRequestRoute.Run) return false;
            var unit = ReferenceEquals(container, chargeOwner.MountCommands) ? chargeOwner.Mount : chargeOwner.Rider;
            var kind = ClassifyOrder(unit, command);
            var inReach = false;
            if (kind == MountedChargeOrderKind.QuickAbility)
            {
                // Native Run gives the command its unit first, too.
                if (command.Executor == null) command.Init(unit);
                inReach = command.IsUnitEnoughClose;
            }
            return MountedChargeRequestPolicy.WaitsForCharge(route, kind, inReach, attackWaiting);
        }

        private MountedChargeOrderKind ClassifyOrder(UnitEntityData unit, UnitCommand command)
        {
            // First: the stick's native Init was already kept from it.
            if (command is UnitMoveContiniously) return MountedChargeOrderKind.Stick;
            if (command.Cutscene || command is UnitGroupCommand || command is UnitAttackOfOpportunity || unit == null || !unit.IsDirectlyControllable ||
                command.GetType().Assembly == typeof(MountedCombatController).Assembly || SceneMayOrder(chargeOwner.Rider))
                return MountedChargeOrderKind.Passing;
            // Only the player's click; the stock route refuses every other raw attack of the pair, as before.
            if (command.GetType() == typeof(UnitAttack))
                return !observedStockRequest.IsPlayerCommand(command) ? MountedChargeOrderKind.Passing
                    : ReferenceEquals(unit, chargeOwner.Mount) ? MountedChargeRequestPolicy.MountAttack(RiderSelected, CombatController.IsInTurnBasedCombat())
                    : MountedChargeOrderKind.Attack;
            var ability = command as UnitUseAbility;
            if (ability?.Spell?.Blueprint?.AssetGuid == NativeMountedControlService.DismountAbilityGuid) return MountedChargeOrderKind.Passing;
            if (command.Type == UnitCommand.CommandType.Standard || command.Type == UnitCommand.CommandType.Move) return MountedChargeOrderKind.Order;
            return ability != null ? MountedChargeOrderKind.QuickAbility : MountedChargeOrderKind.Passing;
        }

        // Apart, so that a decision that never asks it loads no engine state.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static bool SceneMayOrder(UnitEntityData rider)
        {
            var game = Game.Instance;
            return NativeSceneControl.IsUnderLiveSceneControl(rider) || MountedSceneContinuityPolicy.SceneActive(game.CutsceneLock,
                game.IsModeActive(GameModeType.Dialog), game.IsModeActive(GameModeType.Cutscene));
        }

        private void HoldForCharge(UnitCommands container, UnitCommand command, bool mountContainer)
        {
            // Read again on every frame the stick is held.
            if (command is UnitMoveContiniously) return;
            var attack = command.GetType() == typeof(UnitAttack) ? (UnitAttack)command : null;
            if (attack == null) { Hold(command.GetType().Name, () => container.Run(command)); return; }
            observedStockRequest.Consume(command);
            if (mountContainer && RiderSelected) return;
            var unit = mountContainer ? chargeOwner.Mount : chargeOwner.Rider;
            var target = attack.Target;
            Hold(mountContainer ? "mount attack" : "attack", () =>
            {
                if (target == null || !target.IsInState || target.Descriptor.State.IsDead) return;
                ObserveStockAttackRequested(unit, target);
                unit.Commands.Run(command);
                // The native click writes this after its Run.
                unit.CombatState.ManualTarget = target;
            });
        }

        private bool RiderSelected => UnifiedMountedStockAttackPolicy.ContainsExactPrincipal(SelectionManager.Instance?.SelectedUnits, relationship.Rider);

        internal bool HoldGroundOrder(UnitEntityData unit, Action give)
        {
            if (!ChargeUnderWay || unit != relationship.Rider && unit != relationship.Mount) return false;
            // The mount's part of a party order: the rider's is the pair's.
            if (unit == relationship.Rider || SelectionManager.Instance?.SingleSelectedUnit == unit) Hold("ground order", give);
            return true;
        }

        internal bool HoldClickApproach(UnitCommands commands, Action give)
        {
            if (!ChargeUnderWay || !ReferenceEquals(commands, relationship.Rider?.Commands) ||
                SceneMayOrder(relationship.Rider)) return false;
            Hold("walk to a creature", give);
            return true;
        }

        private void Hold(string what, Action give)
        {
            var turnBased = CombatController.IsInTurnBasedCombat();
            heldOrder = new HeldOrder
            {
                Give = give, What = what, Generation = relationship.MountedPairGeneration, TurnBased = turnBased,
                Turn = turnBased ? Game.Instance.TurnBasedCombatController.CurrentTurn : null
            };
            LastFeedback = "The pair does this after the charge.";
            TryLog(() => "Mounted charge: an order waits until the charge is over: order=" + what + "; frame=" + UnityEngine.Time.frameCount + ".");
        }

        private void ForgetHeldOrder(string reason)
        {
            var order = heldOrder;
            if (order == null || MountedChargeRequestPolicy.OutlivesCancellation(reason)) return;
            heldOrder = null;
            TryLog(() => "Mounted charge: the waiting order was dropped: order=" + order.What + "; reason=" + reason + ".");
        }

        // From the pair update, after the hand-over.
        private void GiveHeldOrder()
        {
            RestoreChargeAfterStop();
            var order = heldOrder;
            if (order == null) return;
            var rider = relationship.Rider;
            var turnBased = CombatController.IsInTurnBasedCombat();
            var lost = MountedChargeRequestPolicy.LostBecause(relationship.State == RelationshipState.Mounted && order.Generation == relationship.MountedPairGeneration &&
                    rider != null && rider.Descriptor.State.IsConscious && rider.IsDirectlyControllable, ChargeNativeWorldLoading, rider != null && SceneMayOrder(rider),
                turnBased, turnBased && order.TurnBased && ReferenceEquals(order.Turn, Game.Instance.TurnBasedCombatController.CurrentTurn));
            if (lost != null) { ForgetHeldOrder(lost); return; }
            if (chargeOwner != null || drainedCharge != null || pendingChargePush != null || ChargeAdmissionFenced || ChargeSerializationBusy ||
                chargeMountStrike != null && !chargeMountStrike.IsFinished) return;
            heldOrder = null;
            TryLog(() => "Mounted charge: the waiting order is given: order=" + order.What + "; frame=" + UnityEngine.Time.frameCount + ".");
            givingHeldOrder = true;
            try { order.Give(); }
            catch (Exception exception) { TryLogException("Order after the charge", exception); }
            finally { givingHeldOrder = false; }
        }

        private List<Action> chargeBesideStop;

        // Stop and Hold drop the waiting order and leave the charge alone. Native Stop then ends every command of the selected units that has
        // not started, which the pair's attack and carrier can be, and Hold every move; the charge's own stand aside for that one call.
        internal bool StopLeavesCharge()
        {
            if (!IsPairSelected()) return false;
            ForgetHeldOrder("stop or hold");
            return StandChargeAside();
        }

        // Also for the click on a trap or a trapped object, for which native ends every move of the selected units before the order itself.
        internal bool StandChargeAside()
        {
            var owner = chargeOwner;
            if (!IsChargeUnderWay(owner)) return false;
            var restore = chargeBesideStop ?? (chargeBesideStop = new List<Action>());
            foreach (var container in new[] { owner.RiderCommands, owner.MountCommands })
            {
                var slots = container.Raw;
                for (var i = 0; i < slots.Length; i++)
                {
                    var index = i;
                    var command = slots[i];
                    if (!IsChargeCommand(owner, command)) continue;
                    slots[i] = null;
                    restore.Add(() => { if (slots[index] == null) slots[index] = command; });
                }
                var queue = container.Queue;
                foreach (var command in queue.Where(queued => IsChargeCommand(owner, queued)).Reverse().ToArray())
                {
                    queue.Remove(command);
                    restore.Add(() => queue.AddFirst(command));
                }
            }
            return true;
        }

        internal void RestoreChargeAfterStop()
        {
            var restore = chargeBesideStop;
            chargeBesideStop = null;
            if (restore != null) foreach (var one in restore) one();
        }

        private bool IsChargeCommand(ChargeOwner owner, UnitCommand command) => command != null &&
            (ReferenceEquals(command, owner.Shell) || ReferenceEquals(command, owner.Command) || ReferenceEquals(command, chargeMountStrike) ||
             owner.Command?.OwnsChargeCarrier(command) == true);
    }
}
