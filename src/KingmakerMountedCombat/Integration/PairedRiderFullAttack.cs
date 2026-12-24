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
        private static readonly System.Reflection.FieldInfo NativeSmartCursorVariants = ResolveField(typeof(TurnController), "m_SmartCursorVariants", 0x04000682);
        private static readonly Type NativeSmartCursorVariant = NativeSmartCursorVariants.FieldType.GetGenericArguments()[0];
        private static readonly System.Reflection.FieldInfo NativeVariantEnabled = ResolveField(NativeSmartCursorVariant, "Enabled", 0x0400708A);
        private static readonly System.Reflection.FieldInfo NativeVariantAttack = ResolveField(NativeSmartCursorVariant, "Attack", 0x0400708C);
        private static readonly System.Reflection.MethodInfo NativeSetSmartCursorVariant =
            ResolveMethod(typeof(TurnController), "SetSmartCursorVariant", 0x06000C30, new[] { typeof(int) });
        private object riderChoiceTurn;
        private bool riderChoseFull;

        // The exact rider of the current paired turn, holding a melee weapon (or none).
        private bool IsPairedMeleeRider(UnitEntityData unit)
        {
            if (!PairedLifecycleEnabled || activation == null || unit == null || !ReferenceEquals(unit, activation.Principal) ||
                CurrentPairedGrant(relationship.Rider, relationship.Mount) == null || !ReferenceEquals(relationship.Rider, unit)) return false;
            return unit.GetFirstWeapon()?.Blueprint?.IsRanged != true;
        }

        private bool TryReadMountTravel(out float metres, out float lastTick) => movementState.TryReadCurrentMountMetres(relationship.Mount,
            CurrentPairedGrant(relationship.Rider, relationship.Mount), PairedLifecycleEnabled, out metres, out lastTick);

        // Native's one movement question before it plans a full attack (UnitCombatState.IsFullAttackRestrictedBecauseOfMoveAction).
        internal bool RestrictsRiderFullAttack(UnitEntityData unit)
        {
            float travelled, lastTick;
            return IsPairedMeleeRider(unit) && TryReadMountTravel(out travelled, out lastTick) &&
                !MountedRiderFullAttackPolicy.TravelAllowsFullAttack(travelled, lastTick, TurnController.MetersOfFiveFootStep);
        }

        private bool IsRiderAttackInput(TurnController context) => activation != null && context != null && partnerContext != null &&
            ReferenceEquals(context, activation.Boundary) && ReferenceEquals(SelectedNativeInputContext(context), context) &&
            NativeHighlightedUnit.GetValue(context) != null && IsPairedMeleeRider(context.Unit) && PredictedStandard(context) is UnitAttack;

        private static UnitCommand PredictedStandard(TurnController context) =>
            context.Unit?.Commands?.GetCommand(UnitCommand.CommandType.Standard);

        // Before native chooses the attack variant for the hovered enemy: the pair's travel instead of the rider's own path.
        internal void AdjustRiderCursorPath(TurnController context, ref float? pathLength)
        {
            float travelled, lastTick;
            if (!pathLength.HasValue || !IsRiderAttackInput(context) || !TryReadMountTravel(out travelled, out lastTick)) return;
            // The attack after a Spell Combat spell ignores cooldowns, and with them native's movement question: its plan stays full.
            if (context.Unit.PreparedSpellCombat()) travelled = 0f;
            var states = context.ActionsStates;
            var mount = relationship.Mount;
            var needed = MountedRiderFullAttackPolicy.PairTravelMetres(pathLength.Value, GeometryUtils.MechanicsDistance(states.ApproachPoint, mount.Position),
                states.ApproachRadius, context.Unit.View.Corpulence, mount.View.Corpulence);
            pathLength = MountedRiderFullAttackPolicy.CursorPathMetres(travelled, lastTick, needed, TurnController.MetersOfFiveFootStep);
        }

        // After a right-click native only updates which variants are allowed. A chosen full attack is made single over an enemy that is too far
        // for it, and is full again over one that is not.
        internal void ResolveRiderManualMode(TurnController context, float? pathLength)
        {
            if (!pathLength.HasValue || !IsRiderAttackInput(context)) return;
            if (!ReferenceEquals(riderChoiceTurn, context)) { riderChoiceTurn = context; riderChoseFull = false; }
            var variants = (System.Collections.IList)NativeSmartCursorVariants.GetValue(context);
            var index = (int)NativeSmartCursorIndex.GetValue(context);
            Func<int, bool> isFull = i => Convert.ToInt32(NativeVariantAttack.GetValue(variants[i])) == 1;
            riderChoseFull = MountedRiderFullAttackPolicy.ChoseFull((bool)NativeSmartCursorManual.GetValue(context), index,
                index >= 0 && isFull(index), riderChoseFull);
            if (!riderChoseFull) return;
            // Native has two full variants, with and without a spellstrike charge, and allows at most one of them.
            var full = variants.Count - 1;
            while (full >= 0 && !(isFull(full) && (bool)NativeVariantEnabled.GetValue(variants[full]))) full--;
            var allowed = full >= 0;
            if (allowed == (Convert.ToInt32(NativeAttackMode.GetValue(context)) == 1)) return;
            // The variant also carries the step limit a full attack with an approach needs; native applies it only to a new index.
            if (allowed && index != full) NativeSetSmartCursorVariant.Invoke(context, new object[] { full });
            else NativeSetAttackMode.Invoke(context, new object[] { Enum.ToObject(NativeAttackMode.FieldType, allowed ? 1 : 0), false });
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
            float travelled, lastTick;
            var read = TryReadMountTravel(out travelled, out lastTick);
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
