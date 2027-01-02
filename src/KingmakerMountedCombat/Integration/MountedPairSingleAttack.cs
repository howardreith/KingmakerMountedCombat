using System;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.Utility;
using Kingmaker.Visual.FogOfWar;
using KingmakerMountedCombat.Domain;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    internal enum MountedPairNativeAdmissionState
    {
        Unavailable,
        OutsidePairRange,
        UnsupportedExecutorOffset,
        OutsideNativeDistance,
        BlockedLineOfSight,
        Admitted
    }

    // Native attack geometry/terminal adapter. The historical filename is retained;
    // Phase 3H permits native ordinary sequences as well as explicit single attacks.
    internal class MountedPairSingleAttack : UnitAttack
    {
        private readonly UnitEntityData rider;
        private readonly UnitEntityData mount;
        private readonly bool usesMountedRiderReach;
        private float pairApproachRadius;
        private float? projectionMinimum;
        // Set by the controller on the mount's one strike of a delivered charge, and on the probe that asks for it: the enemy the pair charged.
        internal UnitEntityData MountChargeTarget;
        private bool automaticOrigin;

        // UnitCommands.UpdateCombatTarget marks a command without AiAction as the player's manual target. PR #70 R6-F1 (round 7): a provisional
        // order (not yet accepted) writes no manual target at its Run; its acceptance makes the write once (MountedCombatController).
        public override bool MarkManualTarget => !automaticOrigin && !manualTargetWriteDeferred;
        private bool manualTargetWriteDeferred;
        internal void DeferManualTargetWrite(bool deferred) { manualTargetWriteDeferred = deferred; }

        internal bool IsAutomaticOrigin => automaticOrigin;

        // PR-1 review R3-F1/R3-F2: the order this exact wrapper served was retired before its strike was delivered. Held on the
        // wrapper itself (released with it): a late native queue promotion is refused, and no controller collection keeps
        // finished wrappers or their actor/target references.
        internal bool OrderRetired { get; private set; }

        internal void MarkOrderRetired() => OrderRetired = true;

        internal void MarkAutomaticOrigin()
        {
            automaticOrigin = true;
            CreatedByPlayer = false;
        }

        // A click on the brain's own target while its command waits in the queue: the later Run is the player's order.
        internal void PromoteToPlayerOrigin()
        {
            automaticOrigin = false;
            CreatedByPlayer = true;
        }

        public MountedPairSingleAttack(
            UnitEntityData target,
            UnitEntityData rider,
            UnitEntityData mount,
            bool usesMountedRiderReach,
            bool singleAttack = true)
            : base(target)
        {
            this.rider = rider;
            this.mount = mount;
            this.usesMountedRiderReach = usesMountedRiderReach;
            IsSingleAttack = singleAttack;
            CreatedByPlayer = true;
        }

        public override void Init(UnitEntityData executor)
        {
            projectionMinimum = null;
            base.Init(executor);
            float pairRadius;
            if (TryCalculatePairStoppingRadius(Target, out pairRadius))
            {
                pairApproachRadius = pairRadius;
                float nativeRadius;
                ApproachRadius = TryCalculateNativeApproachRadius(Target, out nativeRadius)
                    ? nativeRadius
                    : 0f;
            }
            else
            {
                pairApproachRadius = ApproachRadius;
            }
        }

        internal bool TryCalculateNativeApproachRadius(UnitEntityData target, out float radius)
        {
            radius = 0f;
            float stoppingRadius;
            if (!TryCalculatePairStoppingRadius(target, out stoppingRadius))
            {
                return false;
            }

            float pairDistance;
            float executorDistance;
            if (!TryObserveDistances(target, out pairDistance, out executorDistance))
            {
                return false;
            }

            float nativeRadius;
            if (MountedCombatSpatialPolicy.TryCalculateNativeExecutorAdmissionRadius(
                    stoppingRadius,
                    pairDistance,
                    executorDistance,
                    out nativeRadius))
            {
                radius = nativeRadius;
            }
            return true;
        }

        private bool TryCalculatePairStoppingRadius(UnitEntityData target, out float radius)
        {
            radius = 0f;
            if (!usesMountedRiderReach ||
                Executor != rider ||
                rider == null ||
                mount == null ||
                target == null ||
                rider.View == null ||
                mount.View == null ||
                target.View == null ||
                PlannedAttack == null)
            {
                return false;
            }

            radius = mount.View.Corpulence + target.View.Corpulence + PlannedAttack.WeaponRange;
            return radius >= 0f;
        }

        internal float PairApproachRadius => pairApproachRadius;

        // Match UnitCommand.IsUnitEnoughClose's visibility authority. HasLOS(Unit)
        // reads a different sight cache and is not the native command predicate.
        internal bool NativeCommandLineOfSightClear => Executor?.View != null &&
            (!NeedLoS || LineOfSightGeometry.Instance != null &&
                !LineOfSightGeometry.Instance.HasObstacle(Executor.EyePosition, ApproachPoint, GetTargetLOSObjectId()));

        internal float DelegatedMoveApproachRadius
        {
            get
            {
                UnitEntityData target = Target;
                if (mount?.View == null || target?.View == null || pairApproachRadius < 0f)
                {
                    return pairApproachRadius;
                }

                return MountedCombatSpatialPolicy.CalculateDelegatedMoveApproachRadius(
                    pairApproachRadius,
                    mount.View.Corpulence,
                    target.View.Corpulence);
            }
        }

        internal MountedPairNativeAdmissionState LastNativeAdmissionState { get; private set; }

        internal bool LastNativeDistanceSatisfied { get; private set; }
        protected bool ReachRejected { get; private set; }

        internal bool PairRangeSatisfiedAtNativeStart { get; private set; }

        internal float PairDistanceAtNativeStart { get; private set; }

        internal float NativeExecutorDistanceAtStart { get; private set; }

        internal float NativeAdmissionRadiusAtStart { get; private set; }

        internal bool NativeAdmissionAdjustedAtStart { get; private set; }

        internal MountedPairNativeAdmissionState NativeAdmissionStateAtStart { get; private set; }

        internal bool NativeDistanceSatisfiedAtStart { get; private set; }

        internal bool IsPairEnoughClose
        {
            get
            {
                return EvaluateCurrentNativeAdmission() == MountedPairNativeAdmissionState.Admitted;
            }
        }

        internal MountedPairNativeAdmissionState EvaluateCurrentNativeAdmission()
        {
            // A live order can search again after its reach or exemption changes.
            // PointArrivalWithoutStrike checks the current pose before every sight-goal search.
            projectionMinimum = null;
            LastNativeDistanceSatisfied = false;
            UnitEntityData target = Target;
            var origin = usesMountedRiderReach ? mount : Executor;
            var planned = AllAttacks.Count == 0 ? null : PlannedAttack;
            if (Executor == null || target?.View == null || origin?.View == null || planned == null)
            {
                LastNativeAdmissionState = MountedPairNativeAdmissionState.Unavailable;
                return LastNativeAdmissionState;
            }

            // Native sequences can change weapons (for example, bow iteratives
            // followed by a natural bite). The next native attack owns its range;
            // retaining the first weapon's radius would grant that bite bow reach.
            pairApproachRadius = origin.View.Corpulence + target.View.Corpulence + planned.WeaponRange;

            if (!usesMountedRiderReach)
            {
                // The rider's charge strike is admitted RangeTolerance beyond the reach (below), and the charge ends its run on it. The mount's
                // one strike in the same charge has the same few centimetres, or it would stand beside the enemy just short of its own attack.
                ApproachRadius = pairApproachRadius + (MountChargeTarget != null && ReferenceEquals(target, MountChargeTarget) ? MountedCombatSpatialPolicy.RangeTolerance : 0f);
                return EvaluateExactNativeGate();
            }

            float pairDistance;
            float executorDistance;
            if (!TryObserveDistances(target, out pairDistance, out executorDistance))
            {
                LastNativeAdmissionState = MountedPairNativeAdmissionState.Unavailable;
                return LastNativeAdmissionState;
            }
            if (pairDistance > pairApproachRadius + MountedCombatSpatialPolicy.RangeTolerance)
            {
                LastNativeAdmissionState = MountedPairNativeAdmissionState.OutsidePairRange;
                return LastNativeAdmissionState;
            }

            float nativeAdmissionRadius;
            if (!MountedCombatSpatialPolicy.TryCalculateNativeExecutorAdmissionRadius(
                    pairApproachRadius,
                    pairDistance,
                    executorDistance,
                    out nativeAdmissionRadius))
            {
                LastNativeAdmissionState = MountedPairNativeAdmissionState.UnsupportedExecutorOffset;
                return LastNativeAdmissionState;
            }

            ApproachRadius = nativeAdmissionRadius;
            return EvaluateExactNativeGate();
        }

        // MMR-02 (reviews R4-F1, R6-F2): the same admission evaluated for a hypothetical mount position on a route. The rider is
        // carried at its mount-local offset, so its position and eye offsets (taken now, in the mount's current orientation) are
        // rotated to the mount's heading at that point: the travel direction of the route segment (a zero travel vector keeps
        // the current orientation). Then the pair distance from the mount origin, the supported executor offset, and the native
        // distance and command line of sight from the projected rider eye. The route walker and revalidator
        // each create their own probe. Resolve optional reach facts once for each search's many samples.
        internal MountedPairNativeAdmissionState EvaluateNativeAdmissionAtMountPosition(UnityEngine.Vector3 mountPosition, UnityEngine.Vector3 travel)
        {
            UnitEntityData target = Target;
            var planned = AllAttacks.Count == 0 ? null : PlannedAttack;
            // The mount's own attack is asked from where the mount would stand, with its own reach.
            if (rider == null || mount?.View == null || target?.View == null || planned == null || Executor != (usesMountedRiderReach ? rider : mount))
                return MountedPairNativeAdmissionState.Unavailable;
            var radius = mount.View.Corpulence + target.View.Corpulence + planned.WeaponRange;
            var turn = MountedHeading.TurnDegrees(mount.Orientation, travel.x, travel.z);
            var executorPosition = mountPosition + RotateAboutVertical(Executor.Position - mount.Position, turn);
            var eye = mountPosition + RotateAboutVertical(Executor.EyePosition - mount.Position, turn);
            var pairDistance = GeometryUtils.MechanicsDistance(mountPosition, target.Position);
            if (pairDistance > radius + MountedCombatSpatialPolicy.RangeTolerance) return MountedPairNativeAdmissionState.OutsidePairRange;
            var executorDistance = GeometryUtils.MechanicsDistance(executorPosition, target.Position);
            var nativeRadius = radius;
            if (usesMountedRiderReach && !MountedCombatSpatialPolicy.TryCalculateNativeExecutorAdmissionRadius(radius, pairDistance, executorDistance, out nativeRadius))
                return MountedPairNativeAdmissionState.UnsupportedExecutorOffset;
            if (!projectionMinimum.HasValue) projectionMinimum = ProperFlankingReach.MinimumDistance(this, target);
            var point = ApproachPoint;
            if (projectionMinimum.Value > 0f && (point.Equals(target.Position) ||
                point.Equals(ReachPointAt(Executor.Position, target.Position, ApproachRadius, projectionMinimum.Value))))
            {
                point = ReachPointAt(executorPosition, target.Position, nativeRadius, projectionMinimum.Value);
            }
            if (GeometryUtils.SqrMechanicsDistance(point, executorPosition) > nativeRadius * nativeRadius)
                return MountedPairNativeAdmissionState.OutsideNativeDistance;
            return Kingmaker.UnitLogic.Commands.Base.UnitCommand.IsUnitCloseEnough(point, executorPosition, eye, nativeRadius, true,
                GetTargetLOSObjectId())
                ? MountedPairNativeAdmissionState.Admitted
                : MountedPairNativeAdmissionState.BlockedLineOfSight;
        }

        // Another provider can change ApproachPoint independently of GetTargetPoint. Only
        // reinterpret the target itself or PF2's exact outward steering offset for this pose.
        // PF2 measures the minimum in 3D. Native distance and sight then test the
        // resulting point, including on slopes where the two distance metrics differ.
        protected static UnityEngine.Vector3 ReachPointAt(UnityEngine.Vector3 position, UnityEngine.Vector3 target, float radius, float minimum)
        {
            var distance = UnityEngine.Vector3.Distance(position, target);
            if (distance >= minimum || GeometryUtils.SqrMechanicsDistance(target, position) > (double)radius * radius)
                return target;
            return position + (position - target).normalized * (radius + 1.1f * (minimum - distance));
        }

        protected static UnityEngine.Vector3 RotateAboutVertical(UnityEngine.Vector3 offset, float degrees)
        {
            float x, z;
            MountedHeading.Rotate(offset.x, offset.z, degrees, out x, out z);
            return new UnityEngine.Vector3(x, offset.y, z);
        }

        internal bool TryPrepareNativeStartAdmission()
        {
            PairRangeSatisfiedAtNativeStart = false;
            PairDistanceAtNativeStart = 0f;
            NativeExecutorDistanceAtStart = 0f;
            NativeAdmissionRadiusAtStart = pairApproachRadius;
            NativeAdmissionAdjustedAtStart = false;
            NativeAdmissionStateAtStart = MountedPairNativeAdmissionState.Unavailable;
            NativeDistanceSatisfiedAtStart = false;

            if (!usesMountedRiderReach)
            {
                UnitEntityData nativeTarget = Target;
                if (Executor == null || nativeTarget == null)
                {
                    return false;
                }
                var nativeDistance = GeometryUtils.MechanicsDistance(Executor.Position, nativeTarget.Position);
                PairDistanceAtNativeStart = nativeDistance;
                NativeExecutorDistanceAtStart = nativeDistance;
                NativeAdmissionRadiusAtStart = ApproachRadius;
                NativeAdmissionStateAtStart = EvaluateCurrentNativeAdmission();
                NativeDistanceSatisfiedAtStart = LastNativeDistanceSatisfied;
                PairRangeSatisfiedAtNativeStart =
                    NativeAdmissionStateAtStart == MountedPairNativeAdmissionState.Admitted;
                return PairRangeSatisfiedAtNativeStart;
            }

            float pairDistance;
            float executorDistance;
            UnitEntityData target = Target;
            if (!TryObserveDistances(target, out pairDistance, out executorDistance))
            {
                return false;
            }

            PairDistanceAtNativeStart = pairDistance;
            NativeExecutorDistanceAtStart = executorDistance;
            float nativeAdmissionRadius;
            if (!MountedCombatSpatialPolicy.TryCalculateNativeExecutorAdmissionRadius(
                    pairApproachRadius,
                    pairDistance,
                    executorDistance,
                    out nativeAdmissionRadius))
            {
                return false;
            }

            PairRangeSatisfiedAtNativeStart = true;
            NativeAdmissionRadiusAtStart = nativeAdmissionRadius;
            NativeAdmissionAdjustedAtStart = nativeAdmissionRadius > pairApproachRadius;
            ApproachRadius = nativeAdmissionRadius;
            NativeAdmissionStateAtStart = EvaluateExactNativeGate(true);
            NativeDistanceSatisfiedAtStart = LastNativeDistanceSatisfied;
            return NativeAdmissionStateAtStart == MountedPairNativeAdmissionState.Admitted;
        }
        // The isolated plan opts in for one target. Preserve the inputs and the
        // result of the first real weapon gate even if a later tick is admitted.
        [ThreadStatic] internal static string ObservedTarget;
        internal sealed class GateSample
        {
            internal UnityEngine.Vector3 Rider, Eye, Horse, Target, Point;
            internal float Radius, Weapon, Minimum;
            internal int Frame, Release;
            internal bool InRange, Shifted, DirectSight;
            internal string Decision;
            internal MountedPairNativeAdmissionState State;

            // Keep the Unity clock out of the ordinary action's JIT body.
            // The detached engine probes have no Unity internal calls.
            [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
            internal void MarkRelease() { Release = UnityEngine.Time.frameCount; }
        }
        internal GateSample FirstGate { get; private set; }

        internal GateSample StrikeGate;
        private MountedPairNativeAdmissionState EvaluateExactNativeGate(bool starting = false)
        {
            var point = ApproachPoint;
            var capture = usesMountedRiderReach && (starting || FirstGate == null) && ObservedTarget != null && Target.UniqueId == ObservedTarget;
            LastNativeDistanceSatisfied =
                GeometryUtils.SqrMechanicsDistance(point, Executor.Position) <= ApproachRadius * ApproachRadius;
            var decision = "unused";
            var minimum = 0f;
            var shifted = false;
            LastNativeAdmissionState = !LastNativeDistanceSatisfied
                ? MountedPairNativeAdmissionState.OutsideNativeDistance
                : IsUnitEnoughClose ? MountedPairNativeAdmissionState.Admitted : MountedPairNativeAdmissionState.BlockedLineOfSight;
            var blocked = LastNativeAdmissionState == MountedPairNativeAdmissionState.BlockedLineOfSight;
            if (capture || ((!LastNativeDistanceSatisfied || blocked) && usesMountedRiderReach && !point.Equals(Target.Position)))
            {
                minimum = ProperFlankingReach.Resolve(this, Target, out decision);
                shifted = minimum > 0f && !point.Equals(Target.Position) &&
                    point.Equals(ReachPointAt(rider.Position, Target.Position, ApproachRadius, minimum));
                if (shifted) projectionMinimum = minimum;
            }
            // Distinguish sight lost to the verified shift from an obstruction
            // of the real target. Keep the original native verdict for release.
            var directSight = (capture || (blocked && shifted)) && LineOfSightGeometry.Instance != null &&
                !LineOfSightGeometry.Instance.HasObstacle(rider.EyePosition, Target.Position, GetTargetLOSObjectId());
            ReachRejected = shifted && (!LastNativeDistanceSatisfied || (blocked && directSight));
            if (capture)
            {
                var sample = new GateSample
                {
                    Frame = UnityEngine.Time.frameCount, Rider = rider.Position, Eye = rider.EyePosition, Horse = mount.Position, Target = Target.Position, Point = point,
                    Radius = ApproachRadius, Weapon = PlannedAttack.WeaponRange, Minimum = minimum, Decision = decision,
                    InRange = GeometryUtils.SqrMechanicsDistance(Target.Position, rider.Position) <= ApproachRadius * ApproachRadius,
                    Shifted = shifted, DirectSight = directSight, State = LastNativeAdmissionState
                };
                if (FirstGate == null) FirstGate = sample;
                if (starting) StrikeGate = sample;
            }
            return LastNativeAdmissionState;
        }

        protected override void OnTick()
        {
            if (NativeSingleAttackTerminalPolicy.ShouldAwaitNativeAnimation(
                    CombatController.IsInTurnBasedCombat(),
                    IsActed,
                    Result == ResultType.Success,
                    LastAttackRule != null,
                    AllAttacks.Count,
                    GetAttackIndex(),
                    PlannedAttack != null))
            {
                return;
            }

            base.OnTick();
        }

        private bool TryObserveDistances(
            UnitEntityData target,
            out float pairDistance,
            out float executorDistance)
        {
            pairDistance = 0f;
            executorDistance = 0f;
            if (!usesMountedRiderReach || Executor != rider || rider == null || mount == null ||
                target == null || pairApproachRadius < 0f)
            {
                return false;
            }

            pairDistance = GeometryUtils.MechanicsDistance(mount.Position, target.Position);
            executorDistance = GeometryUtils.MechanicsDistance(rider.Position, target.Position);
            return !float.IsNaN(pairDistance) && !float.IsInfinity(pairDistance) && pairDistance >= 0f &&
                !float.IsNaN(executorDistance) && !float.IsInfinity(executorDistance) && executorDistance >= 0f;
        }
    }
}
