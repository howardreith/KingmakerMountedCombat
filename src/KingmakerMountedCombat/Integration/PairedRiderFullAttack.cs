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
        // The enemy the mount steps up to for the rider's attack, and the path native drew to it.
        private UnitEntityData riderStepTarget;
        private object riderStepTurn;
        private float riderNativePath = float.PositiveInfinity;
        // From how far away the pair strikes that enemy, what of its step the mount had used when it was offered, and the last way judged for it.
        private float riderStepReach, riderStepUsed;
        private object riderStepWay;
        private bool riderStepTooLong;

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
            riderNativePath = float.PositiveInfinity;
            if (!pathLength.HasValue || !IsRiderAttackInput(context)) return;
            riderNativePath = pathLength.Value;
            pathLength = PairCursorPath(context, pathLength.Value, context.ActionsStates.ApproachPoint, context.ActionsStates.ApproachRadius) ?? pathLength;
        }

        private float? PairCursorPath(TurnController context, float nativePath, UnityEngine.Vector3 enemy, float riderRadius)
        {
            float travelled, lastTick;
            if (!TryReadMountTravel(out travelled, out lastTick)) return null;
            // The attack after a Spell Combat spell ignores cooldowns, and with them native's movement question: its plan stays full.
            if (context.Unit.PreparedSpellCombat()) travelled = 0f;
            var mount = relationship.Mount;
            var needed = MountedRiderFullAttackPolicy.PairTravelMetres(nativePath, GeometryUtils.MechanicsDistance(enemy, mount.Position),
                riderRadius, context.Unit.View.Corpulence, mount.View.Corpulence);
            return MountedRiderFullAttackPolicy.CursorPathMetres(travelled, lastTick, needed, TurnController.MetersOfFiveFootStep);
        }

        // After native chose the variant: the mount steps to this enemy, or rides. A change needs one more native prediction, whose path is
        // then drawn with the limit the mount will use.
        internal void ResolveRiderStep(TurnController context)
        {
            if (activation == null || context == null || !ReferenceEquals(context, activation.Boundary)) return;
            var steps = IsRiderAttackInput(context) && MountedRiderFullAttackPolicy.StepsUpToAttack(
                (int)NativeSmartCursorIndex.GetValue(context) >= 0 &&
                    (TurnController.MovementLimit)NativeMovementLimit.GetValue(context) == TurnController.MovementLimit.FiveFootStep,
                partnerContext.HasFiveFootStep(), NativePathReaches(context), riderNativePath, partnerContext.GetRemainingFiveFootStepRange());
            var target = steps ? NativeHighlightedUnit.GetValue(context) as UnitEntityData : null;
            if (ReferenceEquals(target, riderStepTarget) && ReferenceEquals(context, riderStepTurn)) return;
            riderStepTarget = target; riderStepTurn = context;
            riderStepWay = null; riderStepTooLong = false;
            if (target != null)
            {
                riderStepReach = context.ActionsStates.ApproachRadius + relationship.Mount.View.Corpulence - context.Unit.View.Corpulence;
                riderStepUsed = partnerContext.MetersMovedByFiveFootStep;
            }
            NativeNeedNewPredictions.SetValue(context, true);
        }

        // Native's own question before it accepts the click.
        private static bool NativePathReaches(TurnController context) => PathVisualizer.Instance != null &&
            PathVisualizer.Instance.IsCurrentPathForPoint(context.Unit.Position, context.ActionsStates.ApproachPoint, context.ActionsStates.ApproachRadius);

        // While that enemy is hovered, and until the rider's attack on it ends.
        private bool IsRiderAttackStep(TurnController context) => riderStepTarget != null && ReferenceEquals(context, riderStepTurn) &&
            partnerContext.HasFiveFootStep() && (ReferenceEquals(NativeHighlightedUnit.GetValue(context), riderStepTarget) ||
                ReferenceEquals(PredictedStandard(context)?.TargetUnit, riderStepTarget));

        // The way the mount was really given, before it takes the first tick of its step. A step that cannot bring the pair into reach would be
        // spent for nothing: the mount then has its whole movement, as when there was no way to show, and the rider's attack follows from the
        // way walked.
        private void RideWhereStepFallsShort(TurnController context)
        {
            if (partnerContext != null && (TurnController.MovementLimit)NativeMovementLimit.GetValue(partnerContext) == TurnController.MovementLimit.FiveFootStep &&
                !(bool)NativeModifyCurrent.GetValue(partnerContext) && IsRiderAttackStep(context) && WayOutrunsStep())
                NativeMovementLimit.SetValue(partnerContext, hasMirroredGroundLimit ? mirroredGroundLimit : TurnController.MovementLimit.TwoActions);
        }

        private bool WayOutrunsStep()
        {
            var way = relationship.Mount?.View?.AgentASP?.Path;
            if (way?.vectorPath == null || ReferenceEquals(way, riderStepWay) || partnerContext.MetersMovedByFiveFootStep != riderStepUsed) return riderStepTooLong;
            riderStepWay = way;
            riderStepTooLong = MountedRiderFullAttackPolicy.WayOutrunsStep(MetresToReach(way.vectorPath, relationship.Mount.Position, riderStepTarget.Position, riderStepReach),
                partnerContext.GetRemainingFiveFootStepRange());
            if (riderStepTooLong) logger.Info("Mounted rider attack: the way to " + riderStepTarget.UniqueId + " is longer than the rest of the mount's step; it rides instead.");
            return riderStepTooLong;
        }

        // How much of the way is walked until the target is in reach; all of it when it never is.
        private static float MetresToReach(System.Collections.Generic.List<UnityEngine.Vector3> way, UnityEngine.Vector3 from, UnityEngine.Vector3 target, float reach)
        {
            var metres = 0f;
            for (var next = 1; next < way.Count; next++)
            {
                var length = GeometryUtils.MechanicsDistance(from, way[next]);
                metres += MountedRiderFullAttackPolicy.MetresToDisc(way[next].x - from.x, way[next].z - from.z, target.x - from.x, target.z - from.z, reach, length, out var arrives);
                if (arrives) return metres;
                from = way[next];
            }
            return metres;
        }

        // Native keeps the limit chosen for the ground when the pointer goes from the ground to somebody. While the rider's order runs, the limit
        // in place is still the attacked enemy's, a step perhaps, and would be kept as the player's choice for the rest of the turn.
        internal bool KeepsGroundLimit(TurnController context) => activation != null && context != null && ReferenceEquals(context, activation.Boundary) &&
            NativeHighlightedUnit.GetValue(context) == null && PredictedStandard(context) != null;

        // A five-foot step provokes nobody for leaving, and native says so on the turn of the unit that steps, in every tick of the step. The
        // rider holds the turn and does not move by itself, so an enemy that loses reach of the saddle would still get its attack. The rider's
        // turn therefore carries the mount's mark, and once more in the next tick, because the seat follows the mount one tick later.
        private bool seatFollowsStep;
        internal void MarkCarriedStep(TurnController turn)
        {
            if (partnerContext == null || turn == null || !ReferenceEquals(turn, activation?.Boundary) || !partnerContext.ImmuneAttackOfOpportunityOnDisengage) return;
            MountedMovementStateAdapter.MarkStepImmune(turn);
            seatFollowsStep = true;
        }

        // After native's turn tick, which clears the mark.
        internal void MarkSeatAfterStep(TurnController turn)
        {
            if (!seatFollowsStep || turn == null || !ReferenceEquals(turn, activation?.Boundary)) return;
            seatFollowsStep = false;
            MountedMovementStateAdapter.MarkStepImmune(turn);
        }

        // KMC accepted a click that native dropped. Without any path native's hover fails before it chooses an attack, and the turn's first
        // mode, a single attack, would stand; the attack then follows the same rule as every other one.
        private void ApplyAdmittedRiderMode(TurnController context, UnitAttack predicted)
        {
            if (!IsPairedMeleeRider(context.Unit)) return;
            var path = PairCursorPath(context, 0f, predicted.ApproachPoint, predicted.ApproachRadius);
            if (!path.HasValue || Convert.ToInt32(NativeAttackMode.GetValue(context)) != 0 ||
                !MountedRiderFullAttackPolicy.DefaultIsFull((bool)NativeSmartCursorManual.GetValue(context), (int)NativeSmartCursorIndex.GetValue(context) >= 0,
                    context.Unit.HasFullRoundAction() || context.Unit.PreparedSpellCombat(), UnitAttack.EstimateFullAttacks(context.Unit),
                    path.Value, TurnController.MetersOfFiveFootStep)) return;
            NativeSetAttackMode.Invoke(context, new object[] { Enum.ToObject(NativeAttackMode.FieldType, 1), false });
            logger.Info("Mounted rider attack mode set for an accepted click without a native choice: rider=" + context.Unit.UniqueId +
                "; mode=" + NativeAttackMode.GetValue(context) + "; travel=" + Metres(path.Value) + ".");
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
                "; restrictedByHorseTravel=" + RestrictsRiderFullAttack(rider) +
                "; horseStep=" + (partnerContext == null ? "unknown" : Metres(partnerContext.MetersMovedByFiveFootStep));
        }

        private static string Metres(float value) => value.ToString("0.00", CultureInfo.InvariantCulture);
    }
}
