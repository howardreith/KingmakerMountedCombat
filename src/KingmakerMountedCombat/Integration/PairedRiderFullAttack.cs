using System;
using System.Globalization;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.TurnBasedMode;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    // The mounted melee rider's full attack in a paired turn (MountedRiderFullAttackPolicy).
    internal sealed partial class MountedPairTurnParticipant
    {
        private static readonly System.Reflection.FieldInfo NativeSmartCursorIndex = ResolveField(typeof(TurnController), "m_CurrentSmartCursorIndex", 0x04000683);
        private bool riderFullSuspended;
        private object riderFullSuspendedTurn;

        // The exact rider of the current paired turn, holding a melee weapon (or none).
        private bool IsPairedMeleeRider(UnitEntityData unit)
        {
            if (!PairedLifecycleEnabled || activation == null || unit == null || !ReferenceEquals(unit, activation.Principal) ||
                CurrentPairedGrant(relationship.Rider, relationship.Mount) == null || !ReferenceEquals(relationship.Rider, unit)) return false;
            return unit.GetFirstWeapon()?.Blueprint?.IsRanged != true;
        }

        private bool TryReadMountTravel(out float metres) => movementState.TryReadCurrentMountMetres(relationship.Mount,
            CurrentPairedGrant(relationship.Rider, relationship.Mount), PairedLifecycleEnabled, out metres);

        // Native's one movement question before it plans a full attack (UnitCombatState.IsFullAttackRestrictedBecauseOfMoveAction).
        internal bool RestrictsRiderFullAttack(UnitEntityData unit)
        {
            float travelled;
            return IsPairedMeleeRider(unit) && TryReadMountTravel(out travelled) &&
                !MountedRiderFullAttackPolicy.TravelAllowsFullAttack(travelled, TurnController.MetersOfFiveFootStep);
        }

        private bool IsRiderAttackInput(TurnController context) => activation != null && context != null && partnerContext != null &&
            ReferenceEquals(context, activation.Boundary) && ReferenceEquals(SelectedNativeInputContext(context), context) &&
            NativeHighlightedUnit.GetValue(context) != null && IsPairedMeleeRider(context.Unit) && PredictedStandard(context) is UnitAttack;

        private static UnitCommand PredictedStandard(TurnController context) =>
            context.Unit?.Commands?.GetCommand(UnitCommand.CommandType.Standard);

        // Before native chooses the attack variant for the hovered enemy: the pair's travel instead of the rider's own path.
        internal void AdjustRiderCursorPath(TurnController context, ref float? pathLength)
        {
            float travelled;
            if (!pathLength.HasValue || !IsRiderAttackInput(context) || !TryReadMountTravel(out travelled)) return;
            var states = context.ActionsStates;
            var mount = relationship.Mount;
            var needed = MountedRiderFullAttackPolicy.PairTravelMetres(pathLength.Value, GeometryUtils.MechanicsDistance(states.ApproachPoint, mount.Position),
                states.ApproachRadius, context.Unit.View.Corpulence, mount.View.Corpulence);
            pathLength = MountedRiderFullAttackPolicy.CursorPathMetres(travelled, needed, TurnController.MetersOfFiveFootStep);
        }

        internal void ResolveRiderManualMode(TurnController context, float? pathLength)
        {
            if (!ReferenceEquals(riderFullSuspendedTurn, context)) { riderFullSuspendedTurn = null; riderFullSuspended = false; }
            if (!pathLength.HasValue || !IsRiderAttackInput(context)) return;
            var decision = MountedRiderFullAttackPolicy.ResolveManual((bool)NativeSmartCursorManual.GetValue(context),
                Convert.ToInt32(NativeAttackMode.GetValue(context)) == 1, riderFullSuspended, pathLength.Value, TurnController.MetersOfFiveFootStep);
            if (decision == MountedRiderFullAttackPolicy.ManualMode.Keep) return;
            riderFullSuspended = decision == MountedRiderFullAttackPolicy.ManualMode.SuspendFull;
            riderFullSuspendedTurn = context;
            NativeSetAttackMode.Invoke(context, new object[] { Enum.ToObject(NativeAttackMode.FieldType, riderFullSuspended ? 0 : 1), false });
            logger.Info("Mounted rider attack mode follows the horse's travel: rider=" + context.Unit.UniqueId + "; mode=" +
                NativeAttackMode.GetValue(context) + "; chosen=manual; travel=" + Metres(pathLength.Value) + ".");
        }

        // The path under a hovered enemy is the mount's. Native would write its cost into the rider's own actions, find the rider unable
        // to pay for a full attack and drop to a single one.
        internal float RiderPathUse(ActionsState states, float metres) => activation?.Boundary != null &&
            ReferenceEquals(states, activation.Boundary.ActionsStates) && IsRiderAttackInput(activation.Boundary) ? 0f : metres;

        // One line when native has planned the rider's attack: which of its rules allowed or refused the full attack.
        internal string DescribeRiderAttackPlan(UnitAttack attack)
        {
            var rider = attack?.Executor;
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            if (rider == null || activation == null || !ReferenceEquals(rider, activation.Principal) || !ReferenceEquals(turn, activation.Boundary)) return null;
            float travelled;
            var read = TryReadMountTravel(out travelled);
            var cooldown = rider.CombatState.Cooldown;
            return "mode=" + NativeAttackMode.GetValue(turn) + "; cursorVariant=" + NativeSmartCursorIndex.GetValue(turn) +
                "; manual=" + NativeSmartCursorManual.GetValue(turn) + "; enabledFullAttack=" + turn.EnabledFullAttack +
                "; hasFullRound=" + rider.HasFullRoundAction() + "; usedOneMove=" + rider.UsedOneMoveAction() +
                "; moveRestricted=" + rider.IsMoveActionRestricted() + "; estimate=" + UnitAttack.EstimateFullAttacks(rider) +
                "; riderStandard=" + Metres(cooldown.StandardAction) + "; riderMove=" + Metres(cooldown.MoveAction) +
                "; ranged=" + (rider.GetFirstWeapon()?.Blueprint?.IsRanged == true) +
                "; horseTravel=" + (read ? Metres(travelled) : "unknown") + "; travelLimit=" + Metres(TurnController.MetersOfFiveFootStep) +
                "; restrictedByHorseTravel=" + RestrictsRiderFullAttack(rider);
        }

        private static string Metres(float value) => value.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
