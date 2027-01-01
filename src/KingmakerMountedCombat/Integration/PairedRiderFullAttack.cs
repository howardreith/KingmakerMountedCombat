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
        // What the cursor last offered for the rider's attack on an enemy out of reach: all its attacks or one, by a step or a ride, and how far
        // the mount had gone by then. And the last way judged for it.
        private UnitEntityData riderOfferTarget;
        private object riderOfferTurn;
        private bool riderOfferFull, riderOfferStep;
        private float riderOfferTravelled;
        private object riderOfferWay;
        private bool riderOfferUnkept;
        private float riderOfferNeeded, riderOfferLeft;
        // A way found longer than the cursor's, and where the mount and that enemy stood then.
        private UnitEntityData riderKnownTarget;
        private UnityEngine.Vector3 riderKnownFrom, riderKnownAt;
        private float riderKnownWay;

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
            MeasureKnownWay(context);
            riderNativePath = Math.Max(pathLength.Value, KnownWay(context));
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
            needed = Math.Max(needed, KnownWay(context));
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
            NoteRiderOffer(context, steps);
            if (ReferenceEquals(target, riderStepTarget) && ReferenceEquals(context, riderStepTurn)) return;
            riderStepTarget = target; riderStepTurn = context;
            NativeNeedNewPredictions.SetValue(context, true);
        }

        // Native's own question before it accepts the click.
        private static bool NativePathReaches(TurnController context) => PathVisualizer.Instance != null &&
            PathVisualizer.Instance.IsCurrentPathForPoint(context.Unit.Position, context.ActionsStates.ApproachPoint, context.ActionsStates.ApproachRadius);

        // While that enemy is hovered, and until the rider's attack on it ends.
        private bool IsRiderAttackStep(TurnController context) => riderStepTarget != null && ReferenceEquals(context, riderStepTurn) &&
            partnerContext.HasFiveFootStep() && (ReferenceEquals(NativeHighlightedUnit.GetValue(context), riderStepTarget) ||
                ReferenceEquals(PredictedStandard(context)?.TargetUnit, riderStepTarget));

        // Noted at every new prediction, until the rider's order on that enemy runs. Nothing is noted for an enemy in reach: nobody has to move.
        private void NoteRiderOffer(TurnController context, bool steps)
        {
            if (riderOfferTarget != null && ReferenceEquals(context, riderOfferTurn) && combat != null && combat.RunsRiderAttackOn(riderOfferTarget)) return;
            riderOfferTarget = null; riderOfferTurn = context; riderOfferWay = null; riderOfferUnkept = false;
            float travelled, lastTick;
            if (!IsRiderAttackInput(context) || riderNativePath <= 0f || !TryReadMountTravel(out travelled, out lastTick)) return;
            riderOfferTarget = NativeHighlightedUnit.GetValue(context) as UnitEntityData;
            riderOfferFull = (int)NativeSmartCursorIndex.GetValue(context) >= 0 && Convert.ToInt32(NativeAttackMode.GetValue(context)) == 1;
            riderOfferStep = steps; riderOfferTravelled = travelled;
            // One attack after a ride is promised only where the cursor's way ends in reach and the mount can go that far in this turn.
            if (!steps && !riderOfferFull && !(NativePathReaches(context) && riderNativePath <= partnerContext.GetRemainingMovementRange(true, false))) riderOfferTarget = null;
        }

        // The way the mount was really given, asked before it takes the first tick towards the enemy that the cursor made an offer for. The offer
        // holds if the pair comes to strike on that way within what is left of the step; for all the rider's attacks after a ride, within the
        // travel after which native still allows them; for one attack, within the mount's movement in this turn. If not, the mount stands still,
        // nothing is spent, and the order ends at its next tick (TakeStepRefusal). Only for the rider's own attack on that enemy.
        private bool HoldsUnkeptOffer(TurnController context)
        {
            if (partnerContext == null || riderOfferTarget == null || !ReferenceEquals(context, riderOfferTurn) ||
                combat == null || !combat.RunsRiderAttackOn(riderOfferTarget)) return false;
            // What the mount will take. A step only while the limit is the offer's: a player who holds the key for a step has chosen anew.
            var steps = (TurnController.MovementLimit)NativeMovementLimit.GetValue(partnerContext) == TurnController.MovementLimit.FiveFootStep;
            if (steps && (!riderOfferStep || (bool)NativeModifyCurrent.GetValue(partnerContext))) return false;
            float travelled, lastTick;
            if (!TryReadMountTravel(out travelled, out lastTick) || travelled != riderOfferTravelled) return false;
            var way = relationship.Mount?.View?.AgentASP?.Path;
            if (way?.vectorPath != null && !ReferenceEquals(way, riderOfferWay))
            {
                riderOfferWay = way;
                riderOfferLeft = steps ? partnerContext.GetRemainingFiveFootStepRange() :
                    riderOfferFull ? Math.Max(0f, TurnController.MetersOfFiveFootStep - travelled) : partnerContext.GetRemainingMovementRange(true, false);
                var needed = MetresToStrike(way.vectorPath, riderOfferTarget);
                riderOfferUnkept = MountedRiderFullAttackPolicy.WayOutrunsStep(needed, riderOfferLeft);
                if (riderOfferUnkept) riderOfferNeeded = needed;
            }
            return riderOfferUnkept;
        }

        // Asked by that order at its next tick: what to tell the player, or null. The cursor is worked out anew. It remembers that the mount's
        // way from here differs from the one the cursor sees, and now offers the ride and its one attack; a second click is taken.
        internal string TakeStepRefusal()
        {
            if (!riderOfferUnkept) return null;
            riderOfferUnkept = false;
            var open = !float.IsInfinity(riderOfferNeeded);
            if (open)
            {
                riderKnownWay = riderOfferNeeded; riderKnownTarget = riderOfferTarget;
                riderKnownFrom = relationship.Mount.Position; riderKnownAt = riderOfferTarget.Position;
            }
            if (riderOfferTurn is TurnController turn) NativeNeedNewPredictions.SetValue(turn, true);
            logger.Info("Mounted rider attack refused before the mount moves: target=" + riderOfferTarget.UniqueId + "; offered=" + (riderOfferFull ? "full" : "single") +
                (riderOfferStep ? " after a step" : " after a ride") + "; way=" + (open ? Metres(riderOfferNeeded) : "none") + "; allowed=" + Metres(riderOfferLeft) + ".");
            return !open ? "Mounted attack not started: the mount has no way to the enemy." :
                riderOfferStep ? "Mounted attack not started: the way to the enemy is longer than the rest of the mount's step." :
                riderOfferFull ? "Mounted attack not started: the way to the enemy is too long for a full attack." :
                "Mounted attack not started: the way to the enemy is longer than the mount can go in this turn.";
        }

        // The longer way to this enemy, if one was found from here.
        private float KnownWay(TurnController context) => riderKnownTarget != null && ReferenceEquals(NativeHighlightedUnit.GetValue(context), riderKnownTarget) ? riderKnownWay : 0f;

        // That both stand where they stood does not say that the way is still the same. So the mount's way is asked for again at each new
        // prediction for that enemy, as native asks for the cursor's, and what was known is replaced or, with nothing in the way, forgotten.
        private void MeasureKnownWay(TurnController context)
        {
            if (riderKnownTarget == null || !ReferenceEquals(NativeHighlightedUnit.GetValue(context), riderKnownTarget)) return;
            var agent = relationship.Mount?.View?.AgentASP;
            if (agent == null || GeometryUtils.MechanicsDistance(relationship.Mount.Position, riderKnownFrom) >= 0.01f ||
                GeometryUtils.MechanicsDistance(riderKnownTarget.Position, riderKnownAt) >= 0.01f) { riderKnownTarget = null; return; }
            System.Collections.Generic.List<UnityEngine.Vector3> points;
            var found = PairedAttackClickProbe.Query(agent, riderKnownTarget.Position, StrikeProbe(riderKnownTarget).DelegatedMoveApproachRadius,
                MountedCombatSpatialPolicy.DelegatedPointMoveRequiresLineOfSight, 0, out points);
            // The mover is busy with a request of its own: what is known stands until the next prediction.
            if (found == PairedAttackClickProbe.PathOutcome.None) return;
            var needed = points == null || points.Count == 0 ? float.PositiveInfinity : MetresToStrike(points, riderKnownTarget);
            if (float.IsInfinity(needed)) riderKnownTarget = null; else riderKnownWay = needed;
        }

        private MountedPairSingleAttack StrikeProbe(UnitEntityData target)
        {
            var probe = new MountedPairSingleAttack(target, relationship.Rider, relationship.Mount, true, false);
            probe.Init(relationship.Rider);
            return probe;
        }

        // How much of the way the mount walks until the rider can strike, by the very test that admits the blow: distance from both, and sight.
        // Endless when it never can. The test is asked every five centimetres, from where the enemy first comes near enough.
        private float MetresToStrike(System.Collections.Generic.List<UnityEngine.Vector3> way, UnitEntityData target)
        {
            const float Every = 0.05f;
            var probe = StrikeProbe(target);
            var metres = 0f; var from = relationship.Mount.Position;
            var reach = probe.PairApproachRadius + MountedCombatSpatialPolicy.RangeTolerance;
            for (var next = 0; next < way.Count; next++)
            {
                var length = GeometryUtils.MechanicsDistance(from, way[next]);
                var near = MountedRiderFullAttackPolicy.MetresToDisc(way[next].x - from.x, way[next].z - from.z, target.Position.x - from.x, target.Position.z - from.z, reach, length, out var arrives);
                for (var at = near; arrives; at = Math.Min(length, at + Every))
                {
                    var place = length > 0f ? UnityEngine.Vector3.Lerp(from, way[next], at / length) : way[next];
                    if (probe.EvaluateNativeAdmissionAtMountPosition(place, way[next] - from) == MountedPairNativeAdmissionState.Admitted) return metres + at;
                    if (at >= length) break;
                }
                metres += length; from = way[next];
            }
            return float.PositiveInfinity;
        }

        // Native keeps the limit chosen for the ground when the pointer goes from the ground to somebody. While the rider's order runs, the limit
        // in place is still the attacked enemy's, a step perhaps, and would be kept as the player's choice for the rest of the turn. For the rider
        // of a live pair only: after a dismount the turn is still accounted with the pair's, but its input is the game's own again.
        internal bool KeepsGroundLimit(TurnController context) => activation != null && !activation.Split && context != null && ReferenceEquals(context, activation.Boundary) &&
            relationship.State == RelationshipState.Mounted && ReferenceEquals(context.Unit, activation.Principal) && ReferenceEquals(relationship.Rider, context.Unit) &&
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
