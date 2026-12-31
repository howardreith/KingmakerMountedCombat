using System;
using KingmakerMountedCombat.Diagnostics;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    internal static class MountedRiderPoseTests
    {
        public static void Register(TestRunner runner)
        {
            runner.Run("two-bone pose solver preserves reachable segment lengths", SolverPreservesReachableSegmentLengths);
            runner.Run("two-bone pose solver clamps unreachable target", SolverClampsUnreachableTarget);
            runner.Run("two-bone pose solver follows deterministic bend hint", SolverFollowsBendHint);
            runner.Run("two-bone pose solver rejects invalid lengths", SolverRejectsInvalidLengths);
            runner.Run("pose per-frame state uses allocation-free value types", PosePerFrameStateUsesValueTypes);
            runner.Run("pose frame priming restores before measured frames", PoseFramePrimingRestoresBeforeMeasuredFrames);
            runner.Run("pose frame priming restores after application failure", PoseFramePrimingRestoresAfterApplicationFailure);
            runner.Run("pose baseline lease prevents cumulative frame mutation", PoseLeasePreventsCumulativeMutation);
            runner.Run("pose baseline lease restores exact acquisition values", PoseLeaseRestoresAcquisitionValues);
            runner.Run("pose baseline lease retains failed restoration for retry", PoseLeaseRetainsFailedRestorationForRetry);
            runner.Run("pose baseline lease rejects duplicate nodes", PoseLeaseRejectsDuplicateNodes);
            runner.Run("supported Mammoth rider pose profile validates", SupportedProfileValidates);
            runner.Run("independent Horse rider pose profile validates", HorseProfileValidates);
            runner.Run("a left-handed body's legs are the exact mirror of the same legs, a right-handed body's the very same object", MirroredLegsFollowTheBody);
            runner.Run("pose profile rejects duplicate bone ownership", ProfileRejectsDuplicateBones);
            runner.Run("Bear and Boar bareback pose profiles validate with their own identities", BarebackPoseProfilesValidate);
            runner.Run("a bareback back never narrows below its widest sample", BarebackBackNeverNarrows);
            runner.Run("bareback hips rest one thigh thickness above the coat at every mount scale", BarebackHipsRestOnTheCoat);
            runner.Run("bareback feet stay outside the coat on their own side at the bent leg length", BarebackFeetStayOutsideTheCoat);
            runner.Run("bareback knees bend away from the coat for every rider and mount size", BarebackKneesStayOutsideTheCoat);
            runner.Run("bareback soles stay outside the coat for short and long legs", BarebackSolesStayOutsideTheCoat);
            runner.Run("a bareback foot stays on the coat's top when the hip is beyond the leg's reach of it", BarebackFootStaysOnTheCoatWhenTheLegIsShorterThanItsClearance);
            runner.Run("bareback legs follow the tilt of the back while the hips stay where they are", BarebackLegsFollowTheBackTilt);
            runner.Run("a reduced dwarf can rest the boot on the back without straightening the knee", ReducedDwarfKeepsBentKnees);
            runner.Run("a bareback rider keeps its own height for the rules while the mount grows", BarebackAnchorKeepsRiderHeight);
            runner.Run("the bareback rule position stays inside the mounted reach allowance", BarebackRulePositionWithinReachAllowance);
            runner.Run("a grown Horse or Mammoth keeps the rider's place inside the reach allowance on every side", GrownRulesPlaceWithinReachAllowance);
            runner.Run("a rider stays as far from a grown back as from the ordinary one, and nothing changes at the ordinary size", GrownSeatHoldsItsDistance);
            runner.Run("a bareback profile refuses unbounded or malformed measurements", BarebackProfileRefusesMalformedValues);
            runner.Run("only a rider with short legs leaves the fixed Horse and Mammoth pose", ShortLegsAlone);
            runner.Run("the Horse's saddle and the Mammoth's back keep a dwarf's hips above and its feet outside", DwarfSitsAstride);
            runner.Run("pose cost evidence retains the latest cumulative average", PoseCostEvidenceRetainsLatestCumulativeAverage);
            runner.Run("stationary presentation phase coverage accepts LateUpdate only", StationaryPresentationPhaseCoverageAcceptsLateUpdateOnly);
            runner.Run("moving presentation phase coverage requires Update and LateUpdate", MovingPresentationPhaseCoverageRequiresBothPhases);
        }

        private static void SolverPreservesReachableSegmentLengths()
        {
            var root = new PoseVector3(0f, 0f, 0f);
            var solution = TwoBonePoseSolver.Solve(
                root,
                new PoseVector3(1f, 0f, 0f),
                new PoseVector3(0f, 1f, 0f),
                1f,
                1f);
            Near(1f, PoseVector3.Distance(root, solution.Joint), 0.0001f, "First segment length changed.");
            Near(1f, PoseVector3.Distance(solution.Joint, solution.Target), 0.0001f, "Second segment length changed.");
            TestRunner.True(!solution.TargetClamped, "Reachable target was unexpectedly clamped.");
        }

        private static void SolverClampsUnreachableTarget()
        {
            var root = new PoseVector3(0f, 0f, 0f);
            var solution = TwoBonePoseSolver.Solve(
                root,
                new PoseVector3(3f, 0f, 0f),
                new PoseVector3(0f, 1f, 0f),
                1f,
                1f);
            TestRunner.True(solution.TargetClamped, "Unreachable target was not clamped.");
            TestRunner.True(solution.SolvedDistance < 2f && solution.SolvedDistance > 1.99f, "Clamped target left the safe reachable envelope.");
            Near(1f, PoseVector3.Distance(root, solution.Joint), 0.0001f, "First segment length changed after clamping.");
            Near(1f, PoseVector3.Distance(solution.Joint, solution.Target), 0.0002f, "Second segment length changed after clamping.");
        }

        private static void SolverFollowsBendHint()
        {
            var up = TwoBonePoseSolver.Solve(
                new PoseVector3(0f, 0f, 0f),
                new PoseVector3(1f, 0f, 0f),
                new PoseVector3(0f, 1f, 0f),
                1f,
                1f);
            var down = TwoBonePoseSolver.Solve(
                new PoseVector3(0f, 0f, 0f),
                new PoseVector3(1f, 0f, 0f),
                new PoseVector3(0f, -1f, 0f),
                1f,
                1f);
            TestRunner.True(up.Joint.Y > 0f && down.Joint.Y < 0f, "Bend hint did not control the deterministic joint side.");
        }

        private static void SolverRejectsInvalidLengths()
        {
            var threw = false;
            try
            {
                TwoBonePoseSolver.Solve(
                    new PoseVector3(0f, 0f, 0f),
                    new PoseVector3(1f, 0f, 0f),
                    new PoseVector3(0f, 1f, 0f),
                    0f,
                    1f);
            }
            catch (ArgumentOutOfRangeException)
            {
                threw = true;
            }
            TestRunner.True(threw, "Invalid zero-length limb was accepted.");
        }

        private static void PosePerFrameStateUsesValueTypes()
        {
            TestRunner.True(typeof(TwoBonePoseSolution).IsValueType,
                "Two-bone solver retained a per-leg heap allocation.");
            var leaseType = typeof(ScopedPoseBaselineLease<FakeNode, double, double, double>);
            var snapshotType = leaseType.GetNestedType("Snapshot", System.Reflection.BindingFlags.NonPublic);
            TestRunner.True(snapshotType != null && snapshotType.IsValueType,
                "Pose baseline lease retained a per-node per-frame heap allocation.");
        }

        private static void PoseLeasePreventsCumulativeMutation()
        {
            var node = new FakeNode { Position = 1d, Rotation = 2d, Scale = 3d };
            var lease = CreateLease();
            lease.Acquire(new[] { node });
            lease.BeginFrame();
            node.Position += 10d;
            node.Rotation += 20d;
            node.Scale += 30d;

            lease.BeginFrame();
            TestRunner.Equal(1d, node.Position, "Next frame accumulated the prior position mutation.");
            TestRunner.Equal(2d, node.Rotation, "Next frame accumulated the prior rotation mutation.");
            TestRunner.Equal(3d, node.Scale, "Next frame accumulated the prior scale mutation.");
            node.Position = 11d;
            lease.RestoreFrame();
            TestRunner.Equal(1d, node.Position, "Frame baseline did not restore after repeated application.");
        }

        private static void PoseFramePrimingRestoresBeforeMeasuredFrames()
        {
            var node = new FakeNode { Position = 1d, Rotation = 2d, Scale = 3d };
            var lease = CreateLease();
            lease.Acquire(new[] { node });

            lease.PrimeFrame(() =>
            {
                node.Position = 11d;
                node.Rotation = 22d;
                node.Scale = 33d;
            });

            TestRunner.Equal(1d, node.Position, "Pose prime retained its temporary position mutation.");
            TestRunner.Equal(2d, node.Rotation, "Pose prime retained its temporary rotation mutation.");
            TestRunner.Equal(3d, node.Scale, "Pose prime retained its temporary scale mutation.");
            TestRunner.True(lease.IsAcquired && !lease.IsFrameActive && lease.FrameCaptureCount == 1,
                "Pose prime did not retain only the acquisition lease after exact restoration.");

            lease.BeginFrame();
            TestRunner.True(lease.FrameCaptureCount == 2,
                "First measured frame did not begin after the unmeasured reversible prime.");
            lease.Restore();
        }

        private static void PoseFramePrimingRestoresAfterApplicationFailure()
        {
            var node = new FakeNode { Position = 1d, Rotation = 2d, Scale = 3d };
            var lease = CreateLease();
            lease.Acquire(new[] { node });
            var failed = false;
            try
            {
                lease.PrimeFrame(() =>
                {
                    node.Position = 99d;
                    throw new InvalidOperationException("injected prime failure");
                });
            }
            catch (InvalidOperationException exception)
            {
                failed = exception.Message == "injected prime failure";
            }

            TestRunner.True(failed, "Pose prime swallowed or changed the application failure.");
            TestRunner.Equal(1d, node.Position, "Failed pose prime retained its temporary mutation.");
            TestRunner.True(lease.IsAcquired && !lease.IsFrameActive,
                "Failed pose prime did not restore its exact frame before reporting failure.");
            lease.Restore();
        }

        private static void PoseLeaseRestoresAcquisitionValues()
        {
            var node = new FakeNode { Position = 1d, Rotation = 2d, Scale = 3d };
            var lease = CreateLease();
            lease.Acquire(new[] { node });
            lease.BeginFrame();
            node.Position = 99d;
            lease.RestoreFrame();
            node.Position = 4d;
            node.Rotation = 5d;
            node.Scale = 6d;
            lease.BeginFrame();
            node.Position = 100d;
            lease.Restore();
            TestRunner.Equal(1d, node.Position, "Acquisition position was not restored.");
            TestRunner.Equal(2d, node.Rotation, "Acquisition rotation was not restored.");
            TestRunner.Equal(3d, node.Scale, "Acquisition scale was not restored.");
            TestRunner.True(lease.LastRestoreVerified && !lease.IsAcquired && !lease.IsFrameActive, "Successful pose cleanup retained lease state.");
        }

        private static void PoseLeaseRejectsDuplicateNodes()
        {
            var node = new FakeNode();
            var lease = CreateLease();
            var threw = false;
            try { lease.Acquire(new[] { node, node }); }
            catch (ArgumentException) { threw = true; }
            TestRunner.True(threw, "Duplicate pose node ownership was accepted.");
            TestRunner.True(!lease.IsAcquired, "Rejected pose acquisition retained ownership.");
        }

        private static void PoseLeaseRetainsFailedRestorationForRetry()
        {
            var node = new FakeNode { Position = 1d, Rotation = 2d, Scale = 3d };
            var failPositionRestore = true;
            var lease = new ScopedPoseBaselineLease<FakeNode, double, double, double>(
                value => value.Position,
                value => value.Rotation,
                value => value.Scale,
                (value, position) =>
                {
                    if (failPositionRestore)
                    {
                        failPositionRestore = false;
                        throw new InvalidOperationException("injected position restore failure");
                    }
                    value.Position = position;
                },
                (value, rotation) => value.Rotation = rotation,
                (value, scale) => value.Scale = scale);
            lease.Acquire(new[] { node });
            lease.BeginFrame();
            node.Position = 9d;
            node.Rotation = 10d;

            var failed = false;
            try { lease.Restore(); }
            catch (AggregateException) { failed = true; }
            TestRunner.True(failed, "Injected pose restoration failure was not reported.");
            TestRunner.True(lease.IsAcquired && !lease.LastRestoreVerified,
                "Failed pose restoration discarded its retryable acquisition snapshot.");

            lease.Restore();
            TestRunner.Equal(1d, node.Position, "Pose cleanup retry did not restore acquisition position.");
            TestRunner.Equal(2d, node.Rotation, "Pose cleanup retry did not restore acquisition rotation.");
            TestRunner.Equal(3d, node.Scale, "Pose cleanup retry did not restore acquisition scale.");
            TestRunner.True(!lease.IsAcquired && lease.LastRestoreVerified,
                "Successful pose cleanup retry retained lease state.");
        }

        private static void SupportedProfileValidates()
        {
            TestRunner.Equal(null, MountedRiderPoseProfiles.MediumHumanoidOnMammoth.Validate(), "Supported pose profile is invalid.");
            TestRunner.Equal("medium-humanoid-mammoth-v1", MountedRiderPoseProfiles.MediumHumanoidOnMammoth.Id, "Supported profile identity changed.");
        }

        private static void HorseProfileValidates()
        {
            var profile = MountedRiderPoseProfiles.MediumHumanoidOnHorse;
            TestRunner.Equal(null, profile.Validate(), "Horse pose profile is invalid.");
            TestRunner.Equal("medium-humanoid-horse-v1", profile.Id, "Horse profile identity changed.");
            TestRunner.Equal(-0.17f, profile.PelvisPositionOffset.Y, "Horse accepted procedural pelvis calibration changed.");
            TestRunner.Equal(-0.08f, MountedRiderPoseProfiles.MediumHumanoidOnHorseMountRootPositionOffset.Y,
                "Horse final Phase 3D mount-root vertical calibration changed.");
            TestRunner.Equal(-0.16f, MountedRiderPoseProfiles.HorseAnimatedSeatCorrection.Y,
                "Horse height correction must be confined to visual saddle projection.");
            TestRunner.Equal(-0.18f, MountedRiderPoseProfiles.HorseAnimatedSeatCorrection.Z,
                "Horse height correction changed the accepted backward correction.");
            TestRunner.Equal(0f, MountedRiderPoseProfiles.MediumHumanoidOnMammothMountRootPositionOffset.Magnitude,
                "Horse calibration changed the Mammoth mount-root position offset.");
            TestRunner.Equal(-0.15f, profile.LeftLeg.FootTargetFromThigh.X, "Horse left thigh-relative stirrup target changed.");
            TestRunner.Equal(0.15f, profile.RightLeg.FootTargetFromThigh.X, "Horse right thigh-relative stirrup target changed.");
            TestRunner.Equal(-0.62f, profile.LeftLeg.FootTargetFromThigh.Y, "Horse left foot height target changed.");
            TestRunner.Equal(-0.62f, profile.RightLeg.FootTargetFromThigh.Y, "Horse right foot height target changed.");
            TestRunner.Equal(0.11f, profile.LeftLeg.FootTargetFromThigh.Z, "Horse left stirrup-plane target changed.");
            TestRunner.Equal(0.11f, profile.RightLeg.FootTargetFromThigh.Z, "Horse right stirrup-plane target changed.");
            TestRunner.Equal(-0.16f, profile.LeftLeg.KneeHintFromThigh.X, "Horse left knee calibration changed.");
            TestRunner.Equal(0.16f, profile.RightLeg.KneeHintFromThigh.X, "Horse right knee calibration changed.");
            TestRunner.Equal(-0.16f, profile.LeftLeg.KneeHintFromThigh.Y, "Horse left knee height calibration changed.");
            TestRunner.Equal(-0.16f, profile.RightLeg.KneeHintFromThigh.Y, "Horse right knee height calibration changed.");
            TestRunner.True(
                profile.LeftLeg.FootTargetFromThigh.Z != MountedRiderPoseProfiles.MediumHumanoidOnMammoth.LeftLeg.FootTargetFromThigh.Z &&
                profile.LeftLeg.KneeHintFromThigh.Z != MountedRiderPoseProfiles.MediumHumanoidOnMammoth.LeftLeg.KneeHintFromThigh.Z,
                "Horse pose reused Mammoth longitudinal leg values.");
            var mammoth = MountedRiderPoseProfiles.MediumHumanoidOnMammoth;
            TestRunner.Equal(0.04f, mammoth.PelvisPositionOffset.Y, "Horse calibration mutated the accepted Mammoth pelvis height.");
            TestRunner.Equal(-0.50f, mammoth.LeftLeg.FootTargetFromThigh.Y, "Horse calibration mutated the accepted Mammoth left foot target.");
            TestRunner.Equal(-0.50f, mammoth.RightLeg.FootTargetFromThigh.Y, "Horse calibration mutated the accepted Mammoth right foot target.");
            TestRunner.Equal(-0.08f, mammoth.LeftLeg.KneeHintFromThigh.Y, "Horse calibration mutated the accepted Mammoth left knee target.");
            TestRunner.Equal(-0.08f, mammoth.RightLeg.KneeHintFromThigh.Y, "Horse calibration mutated the accepted Mammoth right knee target.");
        }

        private static void MirroredLegsFollowTheBody()
        {
            foreach (var profile in new[] { MountedRiderPoseProfiles.MediumHumanoidOnHorse, MountedRiderPoseProfiles.MediumHumanoidOnMammoth })
                foreach (var leg in new[] { profile.LeftLeg, profile.RightLeg })
                {
                    TestRunner.True(ReferenceEquals(leg, leg.On(false)), profile.Id + ": a right-handed rider's leg is not the measured one.");
                    var other = leg.On(true);
                    TestRunner.True(ReferenceEquals(other, leg.On(true)), profile.Id + ": the mirrored leg is made again every frame.");
                    TestRunner.Equal(leg.ThighBoneName + leg.LowerLegBoneName + leg.FootBoneName, other.ThighBoneName + other.LowerLegBoneName + other.FootBoneName, profile.Id + ": the mirrored leg names other bones.");
                    TestRunner.Equal(-leg.FootTargetFromThigh.X, other.FootTargetFromThigh.X, profile.Id + ": the foot target did not change side.");
                    TestRunner.Equal(leg.FootTargetFromThigh.Y, other.FootTargetFromThigh.Y, profile.Id + ": the foot target changed height.");
                    TestRunner.Equal(leg.FootTargetFromThigh.Z, other.FootTargetFromThigh.Z, profile.Id + ": the foot target moved along the animal.");
                    TestRunner.Equal(-leg.KneeHintFromThigh.X, other.KneeHintFromThigh.X, profile.Id + ": the knee did not change side.");
                    TestRunner.Equal(leg.KneeHintFromThigh.Y, other.KneeHintFromThigh.Y, profile.Id + ": the knee changed height.");
                    TestRunner.Equal(leg.KneeHintFromThigh.Z, other.KneeHintFromThigh.Z, profile.Id + ": the knee moved along the animal.");
                    TestRunner.Equal(leg.FootEulerOffset.X, other.FootEulerOffset.X, profile.Id + ": the foot's pitch changed.");
                    TestRunner.Equal(-leg.FootEulerOffset.Y, other.FootEulerOffset.Y, profile.Id + ": the foot does not turn the other way.");
                    TestRunner.Equal(-leg.FootEulerOffset.Z, other.FootEulerOffset.Z, profile.Id + ": the foot does not roll the other way.");
                }
        }

        private static void ProfileRejectsDuplicateBones()
        {
            var left = new MountedRiderLegPoseProfile(
                "shared",
                "left-knee",
                "left-foot",
                new PoseVector3(-0.2f, -0.4f, 0f),
                new PoseVector3(-0.3f, 0f, 0.3f),
                new PoseVector3(0f, 0f, 0f));
            var right = new MountedRiderLegPoseProfile(
                "shared",
                "right-knee",
                "right-foot",
                new PoseVector3(0.2f, -0.4f, 0f),
                new PoseVector3(0.3f, 0f, 0.3f),
                new PoseVector3(0f, 0f, 0f));
            var profile = new MountedRiderPoseProfile(
                "invalid",
                "pelvis",
                new PoseVector3(0f, 0f, 0f),
                new PoseVector3(0f, 0f, 0f),
                left,
                right);
            TestRunner.True(profile.Validate() != null, "Profile with duplicate bone ownership was accepted.");
        }

        private static void PoseCostEvidenceRetainsLatestCumulativeAverage()
        {
            var average = PresentationRuntimeEvidencePolicy.SelectLatestCumulativeAverage(0L, 0.0d, 1L, 1560.6d);
            average = PresentationRuntimeEvidencePolicy.SelectLatestCumulativeAverage(1L, average, 209L, 18.5d);
            TestRunner.Equal(18.5d, average, "First-frame warm-up cost contaminated the completed cumulative average.");
            TestRunner.Equal(
                18.5d,
                PresentationRuntimeEvidencePolicy.SelectLatestCumulativeAverage(209L, average, 209L, 999.0d),
                "An observation without a new pose frame changed the completed cumulative average.");
        }

        private static void StationaryPresentationPhaseCoverageAcceptsLateUpdateOnly()
        {
            foreach (var row in new[] { "pose-idle", "pose-equipment-variants", "ui-selection-portrait-actionbar" })
            {
                TestRunner.True(
                    PresentationRuntimeEvidencePolicy.HasRequiredSynchronizationPhaseCoverage(row, 0L, 10L),
                    "Stationary row rejected continuous LateUpdate synchronization: " + row + ".");
            }
            TestRunner.True(
                !PresentationRuntimeEvidencePolicy.HasRequiredSynchronizationPhaseCoverage("pose-idle", 0L, 0L),
                "Stationary row accepted no synchronization samples.");
        }

        private static void MovingPresentationPhaseCoverageRequiresBothPhases()
        {
            TestRunner.True(
                !PresentationRuntimeEvidencePolicy.HasRequiredSynchronizationPhaseCoverage("pose-walk-run", 0L, 10L),
                "Moving row accepted LateUpdate-only synchronization.");
            TestRunner.True(
                !PresentationRuntimeEvidencePolicy.HasRequiredSynchronizationPhaseCoverage("pose-walk-run", 10L, 0L),
                "Moving row accepted Update-only synchronization.");
            TestRunner.True(
                PresentationRuntimeEvidencePolicy.HasRequiredSynchronizationPhaseCoverage("pose-walk-run", 10L, 10L),
                "Moving row rejected complete synchronization phase coverage.");
        }

        private static ScopedPoseBaselineLease<FakeNode, double, double, double> CreateLease()
        {
            return new ScopedPoseBaselineLease<FakeNode, double, double, double>(
                node => node.Position,
                node => node.Rotation,
                node => node.Scale,
                (node, value) => node.Position = value,
                (node, value) => node.Rotation = value,
                (node, value) => node.Scale = value);
        }

        private static readonly BarebackSeatProfile[] Backs = { MountedRiderPoseProfiles.BearBack, MountedRiderPoseProfiles.BoarBack, StockCompanionMounts.DogBack, StockCompanionMounts.WolfBack,
            StockCompanionMounts.ElkBack, StockCompanionMounts.SmilodonBack, StockCompanionMounts.LeopardBack, StockCompanionMounts.MonitorLizardBack };
        // Thigh plus shin in metres: Halfling, Gnome, a short Medium rig and a tall one. The model's own scale, then one and two size steps.
        private static readonly float[] RiderLegs = { 0.324f, 0.465f, 0.62f, 0.90f };
        private static readonly float[] MountScales = { 1f, 1f / 0.66f, 1f / (0.66f * 0.66f) };

        private static void ShortLegsAlone()
        {
            // Live rigs of the installed game, metres: every dwarf body, then both humans.
            foreach (var leg in new[] { 0.502f, 0.520f, 0.487f, 0.485f }) foreach (var scale in new[] { 0.66f, 1f, 1.5152f })
                TestRunner.True(MountedRiderPoseProfiles.HasShortLegs(leg * scale, scale), "A dwarf keeps the human's seat at scale " + scale);
            foreach (var leg in new[] { 0.835f, 0.843f }) foreach (var scale in new[] { 0.66f, 1f, 1.5152f })
                TestRunner.True(!MountedRiderPoseProfiles.HasShortLegs(leg * scale, scale), "A human left the accepted seat at scale " + scale);
            TestRunner.True(!MountedRiderPoseProfiles.HasShortLegs(0f, 1f) && !MountedRiderPoseProfiles.HasShortLegs(0.5f, 0f), "An unmeasured leg changed the seat.");
        }

        private static void DwarfSitsAstride()
        {
            TestRunner.Equal("UpperTorso", MountedRiderPoseProfiles.HorseSaddle.AnchorBoneName, "The dwarf's Horse seat bone moved.");
            TestRunner.Equal("Spine", MountedRiderPoseProfiles.MammothBack.AnchorBoneName, "The dwarf's Mammoth seat bone moved.");
            foreach (var back in new[] { MountedRiderPoseProfiles.HorseSaddle, MountedRiderPoseProfiles.MammothBack })
            {
                foreach (var scale in new[] { 0.66f, 1f, 1.5152f }) foreach (var rig in new[] { new[] { 0.251f, 0.251f, 0.275f }, new[] { 0.249f, 0.271f, 0.252f }, new[] { 0.243f, 0.244f, 0.300f }, new[] { 0.242f, 0.243f, 0.259f } })
                {
                    var leg = (rig[0] + rig[1]) / scale; var top = new PoseVector3(0f, 1.5f, 0f);
                    var centre = BarebackSeatSolver.HipCentre(back, top, rig[0] / scale);
                    TestRunner.True((centre.Y - top.Y) * scale > 0.08f, "The hips sink into the seat.");
                    var hip = new PoseVector3(0.5f * rig[2] / scale, centre.Y, centre.Z);
                    var foot = BarebackSeatSolver.FootTarget(back, top, hip, 1f, leg, rig[2] / scale);
                    TestRunner.True((foot - hip).Magnitude < 0.99f * leg, "A dwarf's foot is out of reach.");
                    TestRunner.True((hip.Y - foot.Y) > 0.2f * leg, "A dwarf's foot does not hang below its hip.");
                    TestRunner.True(foot.X >= back.HalfWidthAt(top.Y - foot.Y) + 0.03f / scale, "A dwarf's foot is inside the animal.");
                }
            }
        }

        private static void BarebackPoseProfilesValidate()
        {
            TestRunner.True(MountedRiderPoseProfiles.MediumHumanoidOnBear.Validate() == null && MountedRiderPoseProfiles.MediumHumanoidOnBoar.Validate() == null,
                "A bareback pose profile is invalid.");
            TestRunner.Equal("medium-humanoid-bear-v1", MountedRiderPoseProfiles.MediumHumanoidOnBear.Id, "The Bear pose identity moved.");
            TestRunner.Equal("medium-humanoid-boar-v1", MountedRiderPoseProfiles.MediumHumanoidOnBoar.Id, "The Boar pose identity moved.");
            TestRunner.True(!ReferenceEquals(MountedRiderPoseProfiles.MediumHumanoidOnBear, MountedRiderPoseProfiles.MediumHumanoidOnHorse) &&
                !ReferenceEquals(MountedRiderPoseProfiles.MediumHumanoidOnBoar, MountedRiderPoseProfiles.MediumHumanoidOnMammoth),
                "A bareback mount borrowed another mount's pose.");
            TestRunner.Equal("Spine1_M", MountedRiderPoseProfiles.BearBack.AnchorBoneName, "The Bear's seat bone moved.");
            TestRunner.Equal("MiddleTorso", MountedRiderPoseProfiles.BoarBack.AnchorBoneName, "The Boar's seat bone moved.");
        }

        private static void BarebackBackNeverNarrows()
        {
            foreach (var back in Backs)
            {
                Near(0f, back.HalfWidthAt(0f), 0.0001f, "The top of a back is not its centre line.");
                Near(0f, back.HalfWidthAt(-1f), 0.0001f, "A point above the back has a width.");
                var previous = 0f;
                for (var depth = 0f; depth <= back.DeepestSample + 1f; depth += 0.01f)
                {
                    var width = back.HalfWidthAt(depth);
                    TestRunner.True(width >= previous - 0.00001f && width <= 0.6f, "The back narrowed or left its measured width at depth " + depth);
                    previous = width;
                }
                Near(back.HalfWidthAt(back.DeepestSample), back.HalfWidthAt(back.DeepestSample + 5f), 0.0001f, "The flank changed below its last sample.");
            }
        }

        private static void BarebackHipsRestOnTheCoat()
        {
            var top = new PoseVector3(-0.02f, 1.17f, 0.11f);
            foreach (var back in Backs) foreach (var leg in RiderLegs) foreach (var scale in MountScales)
            {
                var thigh = 0.52f * leg;
                var hips = BarebackSeatSolver.HipCentre(back, top, thigh / scale);
                Near(top.X, hips.X, 0.0001f, "The hips left the centre line.");
                Near(top.Z, hips.Z, 0.0001f, "The hips slid along the back.");
                // In metres the clearance is the rider's own, whatever the mount's scale.
                Near(back.SeatPadFraction * thigh, (hips.Y - top.Y) * scale, 0.0001f, "The seat's clearance changed with the mount's size.");
            }
        }

        private static void BarebackFeetStayOutsideTheCoat()
        {
            var top = new PoseVector3(0.01f, 1.2f, -0.2f);
            foreach (var back in Backs) foreach (var leg in RiderLegs) foreach (var scale in MountScales)
            {
                var length = leg / scale;
                var hips = BarebackSeatSolver.HipCentre(back, top, 0.52f * length);
                foreach (var side in new[] { 1f, -1f })
                {
                    var hip = new PoseVector3(hips.X + side * 0.11f * length, hips.Y, hips.Z);
                    var foot = BarebackSeatSolver.FootTarget(back, top, hip, side, length, 0.4f * length);
                    // The shortest leg on a Huge back can already be past its bent length at the very top of the coat: it is straighter there,
                    // but still within its own reach, so nothing is stretched or clamped. Everywhere else it is exactly at the bent length.
                    var reach = (foot - hip).Magnitude;
                    if (foot.Y > top.Y - 0.00001f) TestRunner.True(scale > 2f && reach >= back.LegExtension * length - 0.0001f && reach < 0.99f * length, "A leg at the top of the coat is out of reach: leg " + leg + " scale " + scale);
                    else Near(back.LegExtension * length, reach, 0.002f * length, "The leg is not at its bent length: leg " + leg + " scale " + scale);
                    TestRunner.True(side * (foot.X - top.X) > 0f, "A foot crossed to the other side.");
                    var coat = back.HalfWidthAt(top.Y - foot.Y + back.SoleDropFraction * 0.4f * length);
                    Near(coat + back.BootClearanceFraction * length, Math.Abs(foot.X - top.X), 0.0001f, "The foot is not on the coat with its boot's clearance.");
                    TestRunner.True(foot.Y <= top.Y + 0.0001f, "A foot rose above the back.");
                    Near(hip.Z + back.FootForwardFraction * length, foot.Z, 0.0001f, "The foot's forward placement changed.");
                    var mirrored = BarebackSeatSolver.FootTarget(back, top, new PoseVector3(hips.X - side * 0.11f * length, hips.Y, hips.Z), -side, length, 0.4f * length);
                    Near(foot.Y, mirrored.Y, 0.0001f, "The two legs differ.");
                    Near(foot.X - top.X, -(mirrored.X - top.X), 0.0001f, "The two legs are not mirror images.");
                }
            }
        }

        // The drawn boot reaches below the foot bone. High on the back, where the coat still slopes outward, a foot placed beside the
        // coat at its own height would have its sole inside: a short-legged rider needs more room there than a long-legged one, whose
        // foot hangs where the flank is upright.
        private static void BarebackSolesStayOutsideTheCoat()
        {
            var top = new PoseVector3(0f, 1.2f, 0f); const float scale = 1.5152f;
            // Live rigs, metres: leg and hip width of a male dwarf, a male human, a male Halfling.
            foreach (var rig in new[] { new[] { 0.502f, 0.275f }, new[] { 0.835f, 0.236f }, new[] { 0.351f, 0.117f } }) foreach (var back in Backs)
            {
                var leg = rig[0] / scale; var hips = rig[1] / scale; var sole = back.SoleDropFraction * hips;
                var centre = BarebackSeatSolver.HipCentre(back, top, 0.5f * leg);
                var foot = BarebackSeatSolver.FootTarget(back, top, new PoseVector3(centre.X + 0.5f * hips, centre.Y, centre.Z), 1f, leg, hips);
                TestRunner.True(foot.X - top.X >= back.HalfWidthAt(top.Y - foot.Y + sole) - 0.0001f, "A sole lies inside the coat: leg " + rig[0]);
            }
            foreach (var back in Backs) TestRunner.True(back.SoleDropFraction > 0.2f, "A back is read at the ankle's height.");
        }

        private static void BarebackFootStaysOnTheCoatWhenTheLegIsShorterThanItsClearance()
        {
            // A hip already farther from the top of the coat than the bent leg: the foot is the top's own point on its side, never beyond it.
            foreach (var back in Backs)
            {
                var top = new PoseVector3(0f, 1.2f, 0f);
                var far = new PoseVector3(0.2f, 3.2f, 0f);
                var foot = BarebackSeatSolver.FootTarget(back, top, far, 1f, 0.4f, 0.16f);
                Near(top.Y, foot.Y, 0.0001f, "An unreachable coat moved the foot below its top.");
                Near(back.HalfWidthAt(back.SoleDropFraction * 0.16f) + back.BootClearanceFraction * 0.4f, foot.X - top.X, 0.0001f, "An unreachable coat moved the foot off its side.");
            }
        }

        private static void BarebackLegsFollowTheBackTilt()
        {
            var top = new PoseVector3(0.02f, 1.2f, 0.1f);
            foreach (var back in Backs)
            {
                // The bone's rest directions are a perpendicular unit pair.
                Near(1f, back.UpInAnchorBone.Magnitude, 0.01f, "The back's rest up is not a unit direction.");
                Near(1f, back.ForwardInAnchorBone.Magnitude, 0.01f, "The back's rest forward is not a unit direction.");
                Near(0f, PoseVector3.Dot(back.UpInAnchorBone, back.ForwardInAnchorBone), 0.02f, "The back's rest up and forward are not at a right angle.");
                foreach (var leg in RiderLegs)
                {
                    var hips = BarebackSeatSolver.HipCentre(back, top, 0.52f * leg);
                    foreach (var side in new[] { 1f, -1f })
                    {
                        var hip = new PoseVector3(hips.X + side * 0.11f * leg, hips.Y, hips.Z);
                        PoseVector3 right, up, forward;
                        // A level back: the framed solve is the upright one.
                        BarebackSeatSolver.BackFrame(new PoseVector3(0f, 1f, 0f), new PoseVector3(0f, 0.2f, 1f), out right, out up, out forward);
                        Near(1f, right.X, 0.0001f, "A level back has another right."); Near(1f, up.Y, 0.0001f, "A level back has another up."); Near(1f, forward.Z, 0.0001f, "A level back has another forward.");
                        var level = BarebackSeatSolver.FootTarget(back, top, right, up, forward, hip, leg, 0.4f * leg);
                        var upright = BarebackSeatSolver.FootTarget(back, top, hip, side, leg, 0.4f * leg);
                        Near(0f, (level - upright).Magnitude, 0.0001f, "A level back moved the foot.");
                        Near(0f, (BarebackSeatSolver.KneeHint(back, top, right, up, forward, hip, leg) - BarebackSeatSolver.KneeHint(back, hip, side, leg)).Magnitude, 0.0001f, "A level back moved the knee.");
                        // A back reared 40 degrees: the foot lies on the tilted outline, on the same side, at the same bent length from the unmoved hip.
                        var angle = 40.0 * Math.PI / 180.0;
                        BarebackSeatSolver.BackFrame(new PoseVector3(0f, (float)Math.Cos(angle), -(float)Math.Sin(angle)), new PoseVector3(0f, (float)Math.Sin(angle), (float)Math.Cos(angle)), out right, out up, out forward);
                        Near(0f, PoseVector3.Dot(right, up), 0.0001f, "The tilted frame is skewed."); Near(0f, PoseVector3.Dot(up, forward), 0.0001f, "The tilted frame is skewed.");
                        Near(1f, right.X, 0.0001f, "A pitch turned the back's right.");
                        var foot = BarebackSeatSolver.FootTarget(back, top, right, up, forward, hip, leg, 0.4f * leg);
                        var offset = foot - top;
                        var across = PoseVector3.Dot(offset, right); var below = -PoseVector3.Dot(offset, up);
                        TestRunner.True(side * across > 0f && below >= -0.0001f, "A reared back put the foot on the wrong side of it or above it.");
                        Near(back.HalfWidthAt(below + back.SoleDropFraction * 0.4f * leg) + back.BootClearanceFraction * leg, Math.Abs(across), 0.0002f, "The foot left the tilted coat.");
                        var distance = (foot - hip).Magnitude;
                        TestRunner.True(distance <= back.LegExtension * leg + 0.002f * leg, "A reared back stretched the leg: " + distance);
                        TestRunner.True((foot - upright).Magnitude > 0.02f * leg, "A reared back left the foot where a level one puts it.");
                    }
                }
            }
            Func<Action, bool> throws = action => { try { action(); return false; } catch (ArgumentException) { return true; } };
            PoseVector3 a, b, c;
            TestRunner.True(throws(() => BarebackSeatSolver.BackFrame(new PoseVector3(0f, 1f, 0f), new PoseVector3(0f, 1f, 0f), out a, out b, out c)) &&
                throws(() => BarebackSeatSolver.BackFrame(new PoseVector3(float.NaN, 1f, 0f), new PoseVector3(0f, 0f, 1f), out a, out b, out c)), "A collapsed back frame was accepted.");
        }

        private static void BarebackKneesStayOutsideTheCoat()
        {
            var top = new PoseVector3(0f, 1.2f, 0f);
            foreach (var back in Backs) foreach (var leg in RiderLegs) foreach (var scale in MountScales)
            {
                var length = leg / scale;
                var hips = BarebackSeatSolver.HipCentre(back, top, 0.52f * length);
                var hip = new PoseVector3(hips.X + 0.11f * length, hips.Y, hips.Z);
                // The narrowest live rigs' hips, about 0.28 of the leg: a wider one would move the foot outward and flatter the test.
                var foot = BarebackSeatSolver.FootTarget(back, top, hip, 1f, length, 0.28f * length);
                var solution = TwoBonePoseSolver.Solve(hip, foot, BarebackSeatSolver.KneeHint(back, hip, 1f, length), 0.52f * length, 0.48f * length);
                TestRunner.True(!solution.TargetClamped, "A bareback leg was stretched past its reach.");
                var knee = solution.Joint;
                TestRunner.True(knee.X > hip.X && knee.Z > hip.Z, "The knee does not bend outward and forward: leg " + leg + " scale " + scale);
                var coat = back.HalfWidthAt(top.Y - knee.Y);
                TestRunner.True(knee.Y > top.Y || knee.X - top.X > coat, "The knee is inside the mount: leg " + leg + " scale " + scale +
                    " knee " + knee.X + "," + knee.Y + " coat " + coat);
            }
        }

        private static void ReducedDwarfKeepsBentKnees()
        {
            // A Medium pet can carry a reduced dwarf without a saddle. Use the measured dwarf legs and hip width.
            foreach (var back in Backs) foreach (var steps in new[] { 1, 2, 3, 4 })
            {
                var scale = back == StockCompanionMounts.LeopardBack ? 1f / 0.66f : 1f;
                var relative = (float)Math.Pow(0.66f, steps) / scale;
                var thigh = 0.251f * relative;
                var width = 0.275f * relative;
                var top = new PoseVector3();
                var hip = BarebackSeatSolver.HipCentre(back, top, thigh) + new PoseVector3(0.5f * width, 0f, 0f);
                var target = BarebackSeatSolver.FootTarget(back, top, hip, 1f, 2f * thigh, width);
                var hint = BarebackSeatSolver.KneeHint(back, hip, 1f, 2f * thigh);
                var leg = TwoBonePoseSolver.Solve(hip * scale, target * scale, hint * scale, thigh * scale, thigh * scale);
                TestRunner.True(!leg.TargetClamped && target.X >= back.HalfWidthAt(back.SoleDropFraction * width - target.Y),
                    "Boot unreachable or inside " + back.AnchorBoneName + " after " + steps + " reductions.");
            }
        }

        private static void BarebackAnchorKeepsRiderHeight()
        {
            foreach (var back in Backs) foreach (var leg in RiderLegs)
            {
                var thigh = 0.52f * leg;
                foreach (var scale in MountScales)
                {
                    var anchor = BarebackSeatSolver.MechanicsAnchor(back, thigh / scale, leg / scale);
                    Near(back.MechanicsSeat.X, anchor.X, 0.0001f, "The rule position left the declared seat.");
                    Near(back.MechanicsSeat.Z, anchor.Z, 0.0001f, "The rule position left the declared seat.");
                    // Metres below the declared seat: the rider's own standing hip height less its seat clearance, at every scale.
                    Near(BarebackSeatSolver.StandingHipHeightPerLegLength * leg - back.SeatPadFraction * thigh,
                        (back.MechanicsSeat.Y - anchor.Y) * scale, 0.0002f, "The rider's own height changed with the mount's size.");
                }
            }
        }

        private static void BarebackRulePositionWithinReachAllowance()
        {
            // MountedCombatSpatialPolicy admits a rider at most 0.75 m beyond the pair's own radius. Two size steps above the model.
            foreach (var back in Backs)
                TestRunner.True(Math.Sqrt(back.MechanicsSeat.X * back.MechanicsSeat.X + back.MechanicsSeat.Z * back.MechanicsSeat.Z) / (0.66 * 0.66) <=
                    MountedCombatSpatialPolicy.MaximumNativeExecutorRadiusAdjustment - MountedCombatSpatialPolicy.RangeTolerance,
                    "A bareback rider's rule position is too far from its mount's own position: " + back.AnchorBoneName);
            // With more growth, keep the drawn back at its measured point and the combat anchor in attack range.
            foreach (var back in Backs)
            for (var steps = 0; steps <= (back == StockCompanionMounts.LeopardBack ? 5 : 4); steps++)
            {
                var scale = (float)Math.Pow(1f / 0.66f, steps);
                var place = BarebackSeatSolver.MechanicsAnchor(back, 0.4f / scale, 0.85f / scale);
                var bounded = GrownMountSeat.LimitRulesOffset(place, scale);
                var horizontal = scale * (float)Math.Sqrt(bounded.X * bounded.X + bounded.Z * bounded.Z);
                const float reach = 3f, edge = reach + MountedCombatSpatialPolicy.RangeTolerance;
                TestRunner.True(bounded.Y == place.Y && (steps > 2 || bounded.Equals(place)) &&
                    MountedCombatSpatialPolicy.TryCalculateNativeExecutorAdmissionRadius(reach, edge, edge + horizontal, out _),
                    "A stock companion left an enemy out of reach on " + back.AnchorBoneName + " after " + steps + " growth steps.");
            }
        }

        // The Horse's anchor (its resting Chest and the root offset) and the Mammoth's, as the pair runtime places them.
        private static PoseVector3 HorseAnchor => MountedRiderPoseProfiles.HorseRestingSeat + MountedRiderPoseProfiles.MediumHumanoidOnHorseMountRootPositionOffset;

        private static void GrownRulesPlaceWithinReachAllowance()
        {
            foreach (var horse in new[] { true, false }) foreach (var step in new[] { 1f, 1f / 0.66f, 1f / (0.66f * 0.66f), 1f / (0.66f * 0.66f * 0.66f) })
            {
                var usual = horse ? 1f : MountedRiderPoseProfiles.MammothOrdinaryScale; var grown = GrownMountSeat.Of(usual * step, usual);
                var place = horse ? GrownMountSeat.RulesPlace(HorseAnchor, MountedRiderPoseProfiles.HorseSaddle.MechanicsSeat, grown)
                    : GrownMountSeat.LimitRulesOffset(GrownMountSeat.Hold(MountedRiderPoseProfiles.MammothRestingSeat, MountedRiderPoseProfiles.MammothBack.MechanicsSeat, grown), usual * step);
                var x = place.X * usual * step; var z = place.Z * usual * step;
                if (horse) Near(0.468f, z, 0.0001f, "The Horse carries the rider's place ahead of itself as it grows.");
                // An enemy on every side, at the last distance at which the pair itself is still in reach: the rider's own attack must be admitted there.
                const float reach = 2.7f;
                for (var turn = 0; turn < 72; turn++)
                {
                    var angle = turn * Math.PI / 36; var far = reach + MountedCombatSpatialPolicy.RangeTolerance - 0.0002f;
                    var dx = (float)(Math.Sin(angle) * far) - x; var dz = (float)(Math.Cos(angle) * far) - z; float admitted;
                    TestRunner.True(MountedCombatSpatialPolicy.TryCalculateNativeExecutorAdmissionRadius(reach, far, (float)Math.Sqrt(dx * dx + dz * dz), out admitted),
                        "An enemy in the pair's reach cannot be attacked: " + (horse ? "Horse" : "Mammoth") + " x" + step + " at " + turn * 5 + " degrees.");
                }
            }
            // The place that grew with the Horse, as until 0.3.3: an enemy straight behind a Huge Horse was threatened by the pair and out of the rider's admitted reach.
            float ignored; var old = 0.468f / 0.66f;
            TestRunner.True(!MountedCombatSpatialPolicy.TryCalculateNativeExecutorAdmissionRadius(2.7f, 2.7f + 0.0495f, 2.7f + 0.0495f + old, out ignored), "The old place no longer shows the fault this test is for.");
        }

        private static void GrownSeatHoldsItsDistance()
        {
            TestRunner.True(GrownMountSeat.Of(1.0004f, 1f) == 1f && GrownMountSeat.Of(1.515151f, MountedRiderPoseProfiles.MammothOrdinaryScale) == 1f && GrownMountSeat.Of(1.515f, 1f) == 1.515f, "The ordinary size is not recognised.");
            TestRunner.True(GrownMountSeat.MeasuredShare(1f) == 0f && GrownMountSeat.MeasuredShare(0.7f) == 0f && GrownMountSeat.MeasuredShare(1.515f) == 1f, "The passage to the measured back is wrong at its ends.");
            var ordinary = new PoseVector3(0.02f, 2.16f, 0.286f); var back = MountedRiderPoseProfiles.HorseSaddle.MechanicsSeat;
            foreach (var grown in new[] { 0.66f, 1f, 1.1f, 1.515f, 2.2957f })
            {
                var held = GrownMountSeat.Hold(ordinary, back, grown);
                TestRunner.True(((held - back) * grown - (ordinary - back)).Magnitude < 0.0001f, "The rider moved away from the back at x" + grown);
            }
            // Hips at -0.029 and 0.064 over a back that has swayed to -0.040: both stand right of it. Told by their own joints the legs stay on two sides.
            var saddle = MountedRiderPoseProfiles.HorseSaddle; var x = new PoseVector3(1f, 0f, 0f); var y = new PoseVector3(0f, 1f, 0f); var z = new PoseVector3(0f, 0f, 1f);
            var top = new PoseVector3(-0.040f, saddle.MechanicsSeat.Y, saddle.MechanicsSeat.Z);
            Func<float, float, float> foot = (hip, side) => BarebackSeatSolver.FootTarget(saddle, top, x, y, z, new PoseVector3(hip, top.Y + 0.15f, top.Z), 0.6f, 0.06f, side).X - top.X;
            Func<float, float, float> knee = (hip, side) => BarebackSeatSolver.KneeHint(saddle, top, x, y, z, new PoseVector3(hip, top.Y + 0.15f, top.Z), 0.6f, side).X - hip;
            TestRunner.True(foot(-0.029f, 0f) > 0f && foot(0.064f, 0f) > 0f, "The swayed back no longer shows the fault this test is for.");
            TestRunner.True(foot(-0.029f, -1f) < 0f && foot(0.064f, 1f) > 0f && knee(-0.029f, -1f) < 0f && knee(0.064f, 1f) > 0f, "Both legs went to one side of a grown, swaying back.");
            Near(foot(0.064f, 0f), foot(0.064f, 1f), 0.000001f, "A told side changed the leg that was right already.");
            foreach (var bad in new[] { 0f, -1f, float.NaN, float.PositiveInfinity })
            {
                var refused = false; try { GrownMountSeat.Of(bad, 1f); } catch (InvalidOperationException) { refused = true; }
                TestRunner.True(refused, "A scale of " + bad + " was accepted.");
            }
        }

        private static void BarebackProfileRefusesMalformedValues()
        {
            var zero = new PoseVector3(0f, 0f, 0f); var knee = new PoseVector3(1f, 0.3f, 0.5f);
            var up = new PoseVector3(0f, 1f, 0f); var ahead = new PoseVector3(0f, 0f, 1f);
            Func<Func<BarebackSeatProfile>, bool> refused = create => { try { create(); return false; } catch (ArgumentException) { return true; } };
            TestRunner.True(refused(() => new BarebackSeatProfile("Spine", zero, up, up, zero, new[] { 0f, 0.1f }, new[] { 0f, 0.2f }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, knee)) &&
                refused(() => new BarebackSeatProfile("Spine", zero, zero, ahead, zero, new[] { 0f, 0.1f }, new[] { 0f, 0.2f }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, knee)),
                "A back without a perpendicular up and forward was accepted.");
            TestRunner.True(refused(() => new BarebackSeatProfile(" ", zero, up, ahead, zero, new[] { 0f, 0.1f }, new[] { 0f, 0.2f }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, knee)), "A nameless bone was accepted.");
            TestRunner.True(refused(() => new BarebackSeatProfile("Spine", zero, up, ahead, zero, new[] { 0.1f, 0.2f }, new[] { 0f, 0.2f }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, knee)), "A cross-section that does not start at the top was accepted.");
            TestRunner.True(refused(() => new BarebackSeatProfile("Spine", zero, up, ahead, zero, new[] { 0f, 0.2f, 0.1f }, new[] { 0f, 0.2f, 0.3f }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, knee)), "An unordered cross-section was accepted.");
            TestRunner.True(refused(() => new BarebackSeatProfile("Spine", zero, up, ahead, zero, new[] { 0f, 0.1f }, new[] { 0f }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, knee)), "Unmatched samples were accepted.");
            TestRunner.True(refused(() => new BarebackSeatProfile("Spine", zero, up, ahead, zero, new[] { 0f, 0.1f }, new[] { 0f, float.NaN }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, knee)), "A width that is not a number was accepted.");
            TestRunner.True(refused(() => new BarebackSeatProfile("Spine", zero, up, ahead, zero, new[] { 0f, 0.1f }, new[] { 0f, 0.2f }, 0.2f, 1.2f, 0.1f, 0.08f, 0.4f, knee)), "A leg stretched past its length was accepted.");
            TestRunner.True(refused(() => new BarebackSeatProfile("Spine", zero, up, ahead, zero, new[] { 0f, 0.1f }, new[] { 0f, 0.2f }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, new PoseVector3(-1f, 0f, 0f))), "A knee bending into the mount was accepted.");
            var far = new PoseVector3(0f, 4f, 0f);
            TestRunner.True(refused(() => new BarebackSeatProfile("Spine", far, up, ahead, zero, new[] { 0f, 0.1f }, new[] { 0f, 0.2f }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, knee)) &&
                refused(() => new BarebackSeatProfile("Spine", new PoseVector3(0f, 301f, 0f), up, ahead, zero, new[] { 0f, 0.1f }, new[] { 0f, 0.2f }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, knee, 0.05f, 100f)) &&
                refused(() => new BarebackSeatProfile("Spine", zero, up, ahead, zero, new[] { 0f, 0.1f }, new[] { 0f, 0.2f }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, knee, 0.05f, 50f)) &&
                !refused(() => new BarebackSeatProfile("Spine", far, up, ahead, zero, new[] { 0f, 0.1f }, new[] { 0f, 0.2f }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, knee, 0.05f, 100f)), "A seat four metres from its bone was accepted, or one in centimetres refused.");
            TestRunner.True(refused(() => new BarebackSeatProfile("Spine", new PoseVector3(float.PositiveInfinity, 0f, 0f), up, ahead, zero, new[] { 0f, 0.1f }, new[] { 0f, 0.2f }, 0.2f, 0.9f, 0.1f, 0.08f, 0.4f, knee)), "An unbounded seat point was accepted.");
            var back = MountedRiderPoseProfiles.BearBack;
            Func<Action, bool> throws = action => { try { action(); return false; } catch (ArgumentException) { return true; } };
            TestRunner.True(throws(() => BarebackSeatSolver.HipCentre(back, zero, 0f)) && throws(() => BarebackSeatSolver.HipCentre(back, zero, float.NaN)) &&
                throws(() => BarebackSeatSolver.FootTarget(back, zero, zero, 0f, 0.8f, 0.2f)) && throws(() => BarebackSeatSolver.FootTarget(back, zero, zero, 1f, -0.8f, 0.2f)) &&
                throws(() => BarebackSeatSolver.MechanicsAnchor(back, 0.4f, float.PositiveInfinity)) &&
                throws(() => BarebackSeatSolver.KneeHint(back, new PoseVector3(float.NaN, 0f, 0f), 1f, 0.8f)), "The solver accepted an impossible rider.");
        }

        private static void Near(float expected, float actual, float tolerance, string message)
        {
            if (Math.Abs(expected - actual) > tolerance)
            {
                throw new InvalidOperationException(message + " Expected=" + expected + " Actual=" + actual);
            }
        }

        private sealed class FakeNode
        {
            public double Position { get; set; }

            public double Rotation { get; set; }

            public double Scale { get; set; }
        }
    }
}
