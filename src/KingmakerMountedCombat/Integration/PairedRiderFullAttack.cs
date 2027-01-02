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
        // What the cursor last offered the selected one of the pair, the rider or the mount, for its attack on an enemy out of reach: all its
        // attacks or one, by a step or a ride, and how far the mount had gone by then. And the last way judged for it.
        private UnitEntityData offerBy, offerTarget;
        private object offerTurn;
        private TurnController offerContext;
        private bool offerFull, offerStep;
        private float offerTimeMoved;
        private object offerWay;
        private bool offerUnkept;
        private float offerNeeded, offerLeft;
        // A way found longer than the cursor's, whose attack it was for, and where the mount and that enemy stood then.
        private UnitEntityData riderKnownBy, riderKnownTarget;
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

        // The mount is selected and the mouse rests on an enemy it would attack. Native works out that cursor in the mount's own context.
        private bool IsMountAttackInput(TurnController context) => PairedLifecycleEnabled && activation != null && context != null && partnerContext != null &&
            ReferenceEquals(context, partnerContext) && ReferenceEquals(SelectedNativeInputContext(activation.Boundary), context) && ReferenceEquals(context.Unit, relationship.Mount) &&
            CurrentPairedGrant(relationship.Rider, relationship.Mount) != null && NativeHighlightedUnit.GetValue(context) != null && PredictedStandard(context) is UnitAttack;

        private static UnitCommand PredictedStandard(TurnController context) =>
            context.Unit?.Commands?.GetCommand(UnitCommand.CommandType.Standard);

        // Before native chooses the attack variant for the hovered enemy: the pair's travel instead of the rider's own path.
        internal void AdjustRiderCursorPath(TurnController context, ref float? pathLength)
        {
            riderNativePath = float.PositiveInfinity;
            if (pathLength.HasValue && IsMountAttackInput(context))
            {
                MeasureKnownWay(context);
                riderNativePath = Math.Max(pathLength.Value, KnownWay(context));
                // Native offers the mount a step for every way up to the length of a whole one. A way that its step cannot carry it is a ride; from
                // where it reaches the enemy (native's own hundredth of a metre) there is none.
                pathLength = riderNativePath >= 0.01f && riderNativePath > movementState.StepMetresLeft(context.Unit)
                    ? Math.Max(riderNativePath, TurnController.MetersOfFiveFootStep + 0.01f) : riderNativePath;
                return;
            }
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
            if (activation == null || context == null) return;
            if (ReferenceEquals(context, partnerContext))
            {
                NoteOffer(context, (TurnController.MovementLimit)NativeMovementLimit.GetValue(context) == TurnController.MovementLimit.FiveFootStep, IsMountAttackInput(context));
                return;
            }
            if (!ReferenceEquals(context, activation.Boundary)) return;
            var steps = IsRiderAttackInput(context) && MountedRiderFullAttackPolicy.StepsUpToAttack(
                (int)NativeSmartCursorIndex.GetValue(context) >= 0 &&
                    (TurnController.MovementLimit)NativeMovementLimit.GetValue(context) == TurnController.MovementLimit.FiveFootStep,
                partnerContext.HasFiveFootStep(), NativePathReaches(context), riderNativePath, movementState.StepMetresLeft(partnerContext.Unit));
            var target = steps ? NativeHighlightedUnit.GetValue(context) as UnitEntityData : null;
            NoteOffer(context, steps, IsRiderAttackInput(context));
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

        // Noted at every new prediction, until the order on that enemy runs. Nothing is noted for an enemy in reach: nobody has to move.
        private void NoteOffer(TurnController context, bool steps, bool attack)
        {
            if (offerTarget != null && ReferenceEquals(activation.Boundary, offerTurn) && combat != null && combat.RunsAttackOn(offerBy, offerTarget)) return;
            offerTarget = null; offerTurn = activation.Boundary; offerContext = context; offerWay = null; offerUnkept = false;
            float travelled, lastTick;
            if (!attack || riderNativePath <= 0f || !TryReadMountTravel(out travelled, out lastTick)) return;
            offerBy = context.Unit;
            offerTarget = NativeHighlightedUnit.GetValue(context) as UnitEntityData;
            offerFull = (int)NativeSmartCursorIndex.GetValue(context) >= 0 && Convert.ToInt32(NativeAttackMode.GetValue(context)) == 1;
            offerStep = steps; offerTimeMoved = partnerContext.TimeMoved;
            // One attack after a ride is promised only where the cursor's way ends in reach and the mount can go that far in this turn; its own
            // attack only where its Standard action is still there on arrival. Farther off the order is an approach, as it is on foot.
            if (!steps && !offerFull && !(NativePathReaches(context) && riderNativePath <= (ReferenceEquals(offerBy, relationship.Mount)
                ? movementState.MetresKeepingStandard(relationship.Mount, true) : partnerContext.GetRemainingMovementRange(true, false)))) offerTarget = null;
        }

        // The way the mount was really given, asked before it takes the first tick towards the enemy that the cursor made an offer for. The offer
        // holds if the pair comes to strike on that way within what the mount may really walk for it: the allowance that this very tick is charged
        // against, in metres at the speed of its mover, with the limit of the order (PairedMountGrantedMetres). That is the rest of the step, or for
        // one attack after a ride the movement of this turn; for all the rider's attacks after a ride no more than the travel after which native
        // still allows them, and for an attack of the mount itself no more than leaves it the Standard action. If not, the mount stands still, nothing is spent, and the order ends at its next tick (TakeStepRefusal). Only for the
        // attack of the one the offer was made to, on that enemy. Until something is charged the allowance is read anew: the speed can change.
        private bool HoldsUnkeptOffer(TurnController context, float tick)
        {
            if (partnerContext == null || offerTarget == null || !ReferenceEquals(context, offerTurn) ||
                combat == null || !combat.RunsAttackOn(offerBy, offerTarget)) return false;
            // What the mount will take. A step only while the limit is the offer's: a player who holds the key for a step has chosen anew.
            var steps = (TurnController.MovementLimit)NativeMovementLimit.GetValue(partnerContext) == TurnController.MovementLimit.FiveFootStep;
            if (steps && (!offerStep || (bool)NativeModifyCurrent.GetValue(partnerContext))) return false;
            // Something was charged: its time says so. The metres do not, for those of a turn from a save are worked out from the time and the speed now.
            float travelled, lastTick;
            if (partnerContext.TimeMoved != offerTimeMoved || !TryReadMountTravel(out travelled, out lastTick)) return false;
            var way = relationship.Mount?.View?.AgentASP?.Path;
            if (way?.vectorPath == null) return offerUnkept;
            bool step, single; string grant;
            var left = PairedMountGrantedMetres(context, out step, out single, out grant, MovementInputContext(context));
            // Of a restricted move only the first tick is granted, and that ends at a corner. Who cannot move at all is not asked to keep a way.
            if (grant == "single-move-first-tick")
            {
                var speed = movementState.MoverSpeed(relationship.Mount);
                left = Math.Min(left, movementState.DecidesFirstTick(relationship.Mount) ? tick * speed :
                    MountedAgentSteering.MetresOfTick(relationship.Mount.View.AgentASP, relationship.Mount.Position, speed, tick));
            }
            else if (grant != "granted" && grant != "mount-movement-spent") return offerUnkept;
            if (offerFull && !steps && ReferenceEquals(offerBy, relationship.Rider)) left = Math.Min(left, Math.Max(0f, TurnController.MetersOfFiveFootStep - travelled));
            if (!steps && ReferenceEquals(offerBy, relationship.Mount)) left = Math.Min(left, movementState.MetresKeepingStandard(relationship.Mount, false));
            if (!ReferenceEquals(way, offerWay)) { offerWay = way; offerNeeded = MetresToStrike(way.vectorPath, offerBy, offerTarget); }
            offerLeft = left;
            return offerUnkept = MountedRiderFullAttackPolicy.WayOutrunsStep(offerNeeded, left);
        }

        // All the rider's attacks were promised after a ride. Native allows them up to a five-foot step of travel, and a long frame of a fast mount can
        // begin before the first place for the blow and end beyond that. Such a frame ends at that place, or up to two centimetres behind it.
        private float TickOfPromisedRide(TurnController context, float tick)
        {
            if (!offerFull || offerStep || offerWay == null || offerUnkept || partnerContext == null || !ReferenceEquals(context, offerTurn) || !ReferenceEquals(offerBy, relationship.Rider) ||
                !combat.RunsAttackOn(offerBy, offerTarget) || movementState.DecidesFirstTick(relationship.Mount)) return tick;
            float travelled, lastTick;
            var speed = movementState.MoverSpeed(relationship.Mount);
            if (!(speed > 0f) || !TryReadMountTravel(out travelled, out lastTick)) return tick;
            // Less than a centimetre before the limit nothing is cut: the tolerance of the arrival is there for that, and no tick becomes nothing.
            var left = TurnController.MetersOfFiveFootStep - travelled;
            if (left < 0.01f || tick * speed <= left) return tick;
            var needed = MetresLeftToStrike(offerBy, offerTarget);
            return needed > left ? tick : Math.Min(left, needed + 0.02f) / speed;
        }

        // An attack of the mount itself: it strikes with its Standard action, so the blow has to be reached within the first Move. Asked where native would lend the
        // last frame. What the cursor promised was measured before the first tick; the ticks since then may have added up to a few millimetres less.
        private bool PaidRideBringsTheBlow(UnitEntityData attacker)
        {
            if (attacker == null || !ReferenceEquals(attacker, relationship.Mount) || relationship.Mount.View?.AgentASP == null || !relationship.Mount.View.AgentASP.NearTheEnd) return false;
            var promised = !offerStep && offerWay != null && ReferenceEquals(offerBy, attacker) && combat.RunsAttackOn(offerBy, offerTarget);
            return MetresLeftToStrike(attacker, combat.OrderedEnemy) <= movementState.MetresKeepingStandard(relationship.Mount, false) + (promised ? 0.005f : 0f);
        }

        // Native sets a walker who comes within five centimetres of the end of its way on that end, for nothing. That gift may not bring the mount to a blow
        // which the rest of its first Move does not reach: such a frame ends just before, and the next one is paid, beyond that Move.
        private float TickOfUnpaidRide(UnitEntityData attacker, float tick)
        {
            const float Given = 0.051f;
            var agent = relationship.Mount.View?.AgentASP;
            var speed = movementState.MoverSpeed(relationship.Mount);
            var left = movementState.MetresKeepingStandard(relationship.Mount, false);
            System.Collections.Generic.List<UnityEngine.Vector3> path; int next; UnityEngine.Vector2 waypoint;
            if (agent == null || agent.NearTheEnd || !(speed > 0f) || !(left > 0f) || !MountedAgentSteering.TryRead(agent, out path, out next, out waypoint) || next != path.Count - 1) return tick;
            var end = GeometryUtils.MechanicsDistance(relationship.Mount.Position, path[next]);
            if (end <= Given || end - Math.Min(tick * speed, left) >= Given) return tick;
            return MetresLeftToStrike(attacker, combat.OrderedEnemy) <= left + 0.005f ? tick : (end - Given) / speed;
        }

        // Along what is left of the way the mount walks.
        private float MetresLeftToStrike(UnitEntityData by, UnitEntityData target)
        {
            System.Collections.Generic.List<UnityEngine.Vector3> path; int next; UnityEngine.Vector2 waypoint;
            return target?.View == null || !MountedAgentSteering.TryRead(relationship.Mount?.View?.AgentASP, out path, out next, out waypoint) || next < 0 || next >= path.Count
                ? float.PositiveInfinity : MetresToStrike(path.GetRange(next, path.Count - next), by, target);
        }

        // Asked by that order at its next tick: what to tell the player, or null. The cursor is worked out anew. It remembers that the mount's
        // way from here differs from the one the cursor sees, and now offers the ride and its one attack; a second click is taken.
        internal string TakeStepRefusal()
        {
            if (!offerUnkept) return null;
            offerUnkept = false;
            var open = !float.IsInfinity(offerNeeded);
            if (open)
            {
                riderKnownWay = offerNeeded; riderKnownBy = offerBy; riderKnownTarget = offerTarget;
                riderKnownFrom = relationship.Mount.Position; riderKnownAt = offerTarget.Position;
            }
            if (offerContext != null) NativeNeedNewPredictions.SetValue(offerContext, true);
            logger.Info("Mounted attack refused before the mount moves: by=" + offerBy.UniqueId + "; target=" + offerTarget.UniqueId + "; offered=" + (offerFull ? "full" : "single") +
                (offerStep ? " after a step" : " after a ride") + "; way=" + (open ? Metres(offerNeeded) : "none") + "; allowed=" + Metres(offerLeft) + ".");
            return !open ? "Mounted attack not started: the mount has no way to the enemy." :
                offerStep ? "Mounted attack not started: the way to the enemy is longer than the rest of the mount's step." :
                offerFull ? "Mounted attack not started: the way to the enemy is too long for a full attack." :
                ReferenceEquals(offerBy, relationship.Mount) ? "Mounted attack not started: after this ride the mount would have no action left to attack." :
                "Mounted attack not started: the way to the enemy is longer than the mount can go in this turn.";
        }

        // The longer way to this enemy, if one was found from here.
        private float KnownWay(TurnController context) => riderKnownTarget != null && ReferenceEquals(context.Unit, riderKnownBy) && ReferenceEquals(NativeHighlightedUnit.GetValue(context), riderKnownTarget) ? riderKnownWay : 0f;

        // That both stand where they stood does not say that the way is still the same. So the mount's way is asked for again at each new
        // prediction for that enemy, as native asks for the cursor's, and what was known is replaced or, with nothing in the way, forgotten.
        private void MeasureKnownWay(TurnController context)
        {
            if (riderKnownTarget == null || !ReferenceEquals(context.Unit, riderKnownBy) || !ReferenceEquals(NativeHighlightedUnit.GetValue(context), riderKnownTarget)) return;
            var agent = relationship.Mount?.View?.AgentASP;
            if (agent == null || GeometryUtils.MechanicsDistance(relationship.Mount.Position, riderKnownFrom) >= 0.01f ||
                GeometryUtils.MechanicsDistance(riderKnownTarget.Position, riderKnownAt) >= 0.01f) { riderKnownTarget = null; return; }
            System.Collections.Generic.List<UnityEngine.Vector3> points;
            var found = PairedAttackClickProbe.Query(agent, riderKnownTarget.Position, StrikeProbe(riderKnownBy, riderKnownTarget).DelegatedMoveApproachRadius,
                MountedCombatSpatialPolicy.DelegatedPointMoveRequiresLineOfSight, 0, out points);
            // The mover is busy with a request of its own: what is known stands until the next prediction.
            if (found == PairedAttackClickProbe.PathOutcome.None) return;
            var needed = points == null || points.Count == 0 ? float.PositiveInfinity : MetresToStrike(points, riderKnownBy, riderKnownTarget);
            if (float.IsInfinity(needed)) riderKnownTarget = null; else riderKnownWay = needed;
        }

        private MountedPairSingleAttack StrikeProbe(UnitEntityData by, UnitEntityData target)
        {
            var probe = new MountedPairSingleAttack(target, relationship.Rider, relationship.Mount, ReferenceEquals(by, relationship.Rider), false);
            probe.Init(by);
            return probe;
        }

        // How much of the way the mount walks until the one who is ordered can strike, by the very test that admits the blow: distance from both, and sight.
        // Endless when it never can. The test is asked every five centimetres, from where the enemy first comes near enough,
        // and between the last place that fails it and the first that passes it down to a hundredth of a millimetre, less than which no tick moves the mount.
        private float MetresToStrike(System.Collections.Generic.List<UnityEngine.Vector3> way, UnitEntityData by, UnitEntityData target)
        {
            const float Every = 0.05f;
            var probe = StrikeProbe(by, target);
            var metres = 0f; var from = relationship.Mount.Position;
            var reach = probe.PairApproachRadius + MountedCombatSpatialPolicy.RangeTolerance;
            for (var next = 0; next < way.Count; next++)
            {
                var length = GeometryUtils.MechanicsDistance(from, way[next]);
                var near = MountedRiderFullAttackPolicy.MetresToDisc(way[next].x - from.x, way[next].z - from.z, target.Position.x - from.x, target.Position.z - from.z, reach, length, out var arrives);
                var start = from; var end = way[next];
                Func<float, bool> strikes = at => probe.EvaluateNativeAdmissionAtMountPosition(length > 0f ? UnityEngine.Vector3.Lerp(start, end, at / length) : end, end - start) == MountedPairNativeAdmissionState.Admitted;
                for (var at = near; arrives; at = Math.Min(length, at + Every))
                {
                    if (strikes(at))
                    {
                        var fails = Math.Max(near, at - Every);
                        while (at - fails > 0.00001f) { var half = (at + fails) / 2f; if (strikes(half)) at = half; else fails = half; }
                        return metres + at;
                    }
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
