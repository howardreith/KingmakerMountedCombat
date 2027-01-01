using System;
using System.Collections.Generic;
using System.Diagnostics;
using Kingmaker.View;
using Kingmaker.Visual.Animation.Kingmaker;
using KingmakerMountedCombat.Domain;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    [DefaultExecutionOrder(32000)]
    internal sealed class MountedRiderPoseAdapter : MonoBehaviour
    {
        private ScopedPoseBaselineLease<Transform, Vector3, Quaternion, Vector3> baselineLease;
        private UnitEntityView riderView;
        private MountedRiderPoseProfile profile;
        private Transform pelvis;
        private LegBinding leftLeg;
        private LegBinding rightLeg;
        private bool configured;
        private bool baselineCaptured;
        private long totalApplyTicks;
        private readonly AnimatedSaddlePosition animatedSaddle = new AnimatedSaddlePosition();
        private Transform saddleMountRoot;
        private Transform saddleSource;
        private bool animatedSaddleRequired;
        private Transform scaleCompensatedAnchor;
        private PoseVector3 mountScaleAtAttach;
        // The stock companions: the seat and both legs are solved every frame from the mount's back (Domain/BarebackSeatSolver).
        private BarebackSeatProfile bareback;
        private PoseVector3 barebackTop, barebackRight, barebackUp, barebackForward;
        private float barebackAnchorScale, barebackAnchorLeg;
        // Horse and Mammoth: the measured back for a rider with short legs, and the back this frame's rider sits on, if any.
        private BarebackSeatProfile shortLegSeat, seatedBack;
        // The Riding Dog's saddle, and how far the legs are laid over it: none while the Dog and its rider keep their usual proportion.
        private BarebackSeatProfile outgrownSaddle;
        private float outgrownTurn, outgrown = 1f, legsTurn;
        private Transform shortLegSource;
        internal BarebackSeatProfile SeatedBack => seatedBack;
        // Horse and Mammoth: the back the rider is refitted to while the animal is larger than usual, the anchor's place at the ordinary size, and how
        // much larger the animal is in this frame (1 at the ordinary size). A declared Small seat follows with its anchor only.
        private BarebackSeatProfile grownBack;
        private Vector3 ordinaryAnchor;
        private float ordinaryMountScale, grown = 1f, riderGrowth = 1f, relativeGrowth = 1f, grownShare;
        private float fixedSeatClearance;
        private bool grownRulesPlace, grownRefitsSeat;
        // Horse: the saddle's place seen from the bone the drawn seat follows, both at rest.
        private PoseVector3? backFromSource;
        // The stock companions: the saddle this mount wears now, as its size in world units, or 0 for none (Integration/MountSaddleService). A rider on
        // a mount without one, because the installation's own saddle could not be read, keeps the bareback seat.
        internal static Func<Transform, float> SaddleWorn;
        private SaddleTransition saddle;
        private float fittedSaddleSize;
        internal float SaddleSize => saddle.Size * saddle.Share;

        public bool IsConfigured => configured;

        public bool IsHealthy => configured && string.IsNullOrEmpty(LastFailure) && baselineLease != null && baselineLease.IsAcquired &&
            (!animatedSaddleRequired || animatedSaddle.IsAcquired && saddleMountRoot != null && saddleSource != null &&
                saddleSource.IsChildOf(saddleMountRoot)) &&
            (bareback == null || saddleMountRoot != null && saddleSource != null && saddleSource.IsChildOf(saddleMountRoot) &&
                scaleCompensatedAnchor != null && scaleCompensatedAnchor.parent == saddleMountRoot);

        public long AnimatedSaddleSampleCount { get; private set; }
        // MMR-01 (review R1-F12): the rider pose's own pelvis-to-source vector at attachment, the basis applied now (the
        // attachment sample, early resting pose, then confirmed resting pose), and the settle state.
        public PoseVector3 CalibrationObservedSeatFromSource { get; private set; }
        public PoseVector3 CalibrationAppliedSeatFromSource { get; private set; }
        public bool SeatCalibrationSettled => seatSampler != null && seatSampler.Settled;
        public bool SeatCalibrationSettles => seatSampler != null;

        // PR-3 review R1-F4: which seat basis this adapter actually applies: none (no animated saddle, e.g. the Mammoth), fixed (a Small
        // fixed-from-source seat; CalibrationAppliedSeatFromSource is its fixed basis, nothing is measured), attachment (the posed pelvis
        // sampled once), or settling (the Horse's provisional-then-settled sample).
        public string SeatCalibrationKind { get; private set; } = "none";

        // The presentation observation's seat-calibration fields, scoped to what this adapter measured or applied.
        internal static string FormatSeatCalibration(MountedRiderPoseAdapter adapter)
        {
            if (adapter == null) return "<none>";
            switch (adapter.SeatCalibrationKind)
            {
                case "fixed":
                    return "fixed;observedSeatFromSource=<not-measured>;appliedSeatFromSource=" + AnimatedSaddleCalibration.Format(adapter.CalibrationAppliedSeatFromSource);
                case "attachment":
                    return "attachment;observedSeatFromSource=" + AnimatedSaddleCalibration.Format(adapter.CalibrationObservedSeatFromSource) +
                        ";appliedSeatFromSource=" + AnimatedSaddleCalibration.Format(adapter.CalibrationAppliedSeatFromSource);
                case "settling":
                    return (adapter.SeatCalibrationSettled ? "settled" : "provisional") +
                        ";observedSeatFromSource=" + AnimatedSaddleCalibration.Format(adapter.CalibrationObservedSeatFromSource) +
                        ";appliedSeatFromSource=" + AnimatedSaddleCalibration.Format(adapter.CalibrationAppliedSeatFromSource) +
                        ";settleFrames=" + adapter.SeatSettleFrames + ";seatIneligibleFrames=" + adapter.SeatIneligibleFrames;
                case "bareback":
                    return "bareback;observedSeatFromSource=<not-measured>;backTopMountLocal=" + AnimatedSaddleCalibration.Format(adapter.barebackTop) +
                        ";mountScale=" + adapter.barebackAnchorScale.ToString("F4", System.Globalization.CultureInfo.InvariantCulture);
                default:
                    return "none(no animated saddle)";
            }
        }
        public int SeatSettleFrames => seatSampler == null ? 0 : seatSampler.FramesToSettle;
        public float SeatSettleAnimationSeconds => seatSampler == null ? 0f : seatSampler.AnimationSecondsToSettle;
        public int SeatIgnoredFrames => seatSampler == null ? 0 : seatSampler.IgnoredFrames;
        public int SeatIneligibleFrames => seatSampler == null ? 0 : seatSampler.IneligibleFrames;
        // Review R5-F3: the attachment-frame anchor relation (rider position anchor minus Chest, mount root frame).
        public PoseVector3 CalibrationAnchorFromSource { get; private set; }
        // Set by the pair runtime before ConfigureAnimatedSaddle: (phase, observed, applied, frames, animation seconds, anchor
        // relation) for its seatCalibration line.
        internal Action<string, PoseVector3, PoseVector3, int, float, PoseVector3> SeatCalibrationNotice;
        private SettledSeatSampler seatSampler;
        private Transform seatRiderAnchor;
        private PoseVector3 seatCorrection;
        // The correction this rider's seat really uses: the profile's, or its mirror image under a left-handed rider.
        internal PoseVector3 AppliedSeatCorrection => seatCorrection;
        public double MaximumAnimatedSeatError { get; private set; }
        public Vector3 LastAnimatedSeatPosition { get; private set; }

        internal double? ObserveCurrentAnimatedSeatResidual()
        {
            if (!animatedSaddleRequired || !IsHealthy || pelvis == null) { return null; }
            if (seatedBack != null)
                return Vector3.Distance(0.5f * (leftLeg.Thigh.position + rightLeg.Thigh.position), HipCentreOn(seatedBack, shortLegSource, MountScale()));
            return Vector3.Distance(pelvis.position, saddleMountRoot.TransformPoint(ToUnity(SeatOnBone())));
        }

        public bool HasPoseResidue => baselineLease != null && (baselineLease.IsAcquired || baselineLease.IsFrameActive);

        internal string ObserveSeatGeometry()
        {
            if (!animatedSaddleRequired || !IsHealthy || pelvis == null) { return "unavailable"; }
            // Cached joints only: Chest supplies the anatomical centerline.
            return "pelvisMountLocal=" + saddleMountRoot.InverseTransformPoint(pelvis.position).ToString("F4") +
                ";chestMountLocal=" + saddleMountRoot.InverseTransformPoint(saddleSource.position).ToString("F4") +
                ";anatomicalRiderRightMountLocal=" + saddleMountRoot.InverseTransformDirection(
                    (rightLeg.Thigh.position - leftLeg.Thigh.position).normalized).ToString("F4") +
                ";mountRightWorld=" + saddleMountRoot.right.ToString("F4") +
                ";chestWorld=" + saddleSource.position.ToString("F4") +
                ";chestLocalRotation=" + saddleSource.localRotation.ToString("F4");
        }

        public bool BaselineRestoreVerified => !baselineCaptured || (baselineLease != null && baselineLease.LastRestoreVerified);

        public bool FramePoseApplied => baselineLease != null && baselineLease.IsFrameActive;

        public int BoneCount => baselineLease == null ? 0 : baselineLease.NodeCount;

        public long PoseApplicationFrameCount { get; private set; }

        public long FootTargetClampCount { get; private set; }

        public double MaximumFootTargetResidualWorldUnits { get; private set; }

        public double MaximumKneeTargetResidualWorldUnits { get; private set; }

        public double MaximumSegmentLengthResidualWorldUnits { get; private set; }

        public double MaximumApplyMicroseconds { get; private set; }

        public double AverageApplyMicroseconds => PoseApplicationFrameCount == 0
            ? 0d
            : TicksToMicroseconds(totalApplyTicks) / PoseApplicationFrameCount;

        public string ProfileId => profile == null ? null : profile.Id;

        public string LastFailure { get; private set; }

        public string BoneInventory => pelvis == null || leftLeg == null || rightLeg == null
            ? null
            : string.Join(",", new[]
            {
                pelvis.name,
                leftLeg.Thigh.name,
                leftLeg.LowerLeg.name,
                leftLeg.Foot.name,
                rightLeg.Thigh.name,
                rightLeg.LowerLeg.name,
                rightLeg.Foot.name
            });

        public void Configure(UnitEntityView exactRiderView, MountedRiderPoseProfile exactProfile)
        {
            if (configured || (baselineLease != null && baselineLease.IsAcquired))
            {
                throw new InvalidOperationException("A mounted rider pose adapter is already configured.");
            }
            riderView = exactRiderView ?? throw new ArgumentNullException(nameof(exactRiderView));
            profile = exactProfile ?? throw new ArgumentNullException(nameof(exactProfile));
            string surfaceError;
            if (!TryResolveSupportedRig(riderView, profile, out pelvis, out leftLeg, out rightLeg, out surfaceError))
            {
                throw new InvalidOperationException(surfaceError);
            }

            baselineLease = CreateBaselineLease();
            baselineLease.Acquire(new[]
            {
                pelvis,
                leftLeg.Thigh,
                leftLeg.LowerLeg,
                leftLeg.Foot,
                rightLeg.Thigh,
                rightLeg.LowerLeg,
                rightLeg.Foot
            });
            baselineCaptured = true;
            PrimeTimedPosePath();
            LastFailure = null;
            PoseApplicationFrameCount = 0;
            FootTargetClampCount = 0;
            MaximumFootTargetResidualWorldUnits = 0d;
            MaximumKneeTargetResidualWorldUnits = 0d;
            MaximumSegmentLengthResidualWorldUnits = 0d;
            MaximumApplyMicroseconds = 0d;
            totalApplyTicks = 0;
            configured = true;
            enabled = true;
        }

        private void PrimeTimedPosePath()
        {
            // Keep one-time CLR/Unity call-site initialization outside the
            // per-frame budget while exercising the exact same pose mutation
            // and exact restoration path. Normal evidence counters start only
            // after this reversible prime succeeds.
            var started = Stopwatch.GetTimestamp();
            baselineLease.PrimeFrame(ApplyPose);
            var elapsedMicroseconds = TicksToMicroseconds(Stopwatch.GetTimestamp() - started);
            if (elapsedMicroseconds < 0d || double.IsNaN(elapsedMicroseconds) || double.IsInfinity(elapsedMicroseconds))
            {
                throw new InvalidOperationException("Mounted rider pose priming produced an invalid elapsed time.");
            }
        }

        public void ConfigureAnimatedSaddle(Transform exactMountRoot, Transform exactSource, Vector3 anatomicalCorrection, bool seatIsFixedFromSource = false,
            bool settleSeatFromIdlePose = false, Transform exactRiderAnchor = null, Vector3? sourceAtAnchor = null)
        {
            if (!configured || exactMountRoot == null || exactSource == null ||
                !exactSource.IsChildOf(exactMountRoot) ||
                settleSeatFromIdlePose && (exactRiderAnchor == null || !exactRiderAnchor.IsChildOf(exactMountRoot)))
            {
                throw new InvalidOperationException("Horse saddle requires the exact live mount rig.");
            }
            saddleMountRoot = exactMountRoot;
            saddleSource = exactSource;
            seatRiderAnchor = settleSeatFromIdlePose ? exactRiderAnchor : null;
            baselineLease.PrimeFrame(() =>
            {
                ApplyPose();
                AcquireSaddleCalibration(anatomicalCorrection, seatIsFixedFromSource, settleSeatFromIdlePose, sourceAtAnchor);
            });
            animatedSaddleRequired = true;
        }

        // MMR-01 (review R1-F12): the attachment calibration of the animated saddle, inside the primed frame after the profile
        // pose. Small profiles keep their fixed-from-source seat. Otherwise the posed pelvis is sampled; the Horse treats that
        // sample as provisional and settles on the rider's own still pose later (ObserveSettlingSeat, AnimatedSaddleCalibration).
        private void AcquireSaddleCalibration(Vector3 anatomicalCorrection, bool seatIsFixedFromSource, bool settleSeatFromIdlePose, Vector3? sourceAtAnchor)
        {
            var source = ToPose(saddleMountRoot.InverseTransformPoint(saddleSource.position));
            backFromSource = grownBack != null && sourceAtAnchor is Vector3 atRest ? grownBack.MechanicsSeat - ToPose(atRest) : (PoseVector3?)null;
            seatSampler = null;
            if (seatIsFixedFromSource)
            {
                animatedSaddle.Acquire(source, source + ToPose(anatomicalCorrection), new PoseVector3(0f, 0f, 0f));
                // A fixed Small seat follows the animal's bone. Only the lift of the pelvis above the
                // measured surface follows the rider, even if both models change size at different times.
                if (sourceAtAnchor is Vector3 resting)
                {
                    var surface = grownBack != null ? MountedRiderPoseProfiles.SmallHorseSurface : MountedRiderPoseProfiles.RidingDogSurface;
                    fixedSeatClearance = resting.y + anatomicalCorrection.y - surface;
                }
                SeatCalibrationKind = "fixed";
                CalibrationObservedSeatFromSource = new PoseVector3(0f, 0f, 0f);
                CalibrationAppliedSeatFromSource = ToPose(anatomicalCorrection);
            }
            else if (settleSeatFromIdlePose)
            {
                // Review R5-F3: the normalized sample (AnimatedSaddleCalibration.NormalizedSeatFromSource): the anchor relation
                // plus the rider's own rider-local pelvis. The anchor was placed from sourceAtAnchor, the bone's declared resting place, so the
                // relation is taken to that; without one it was placed from the bone in this very frame.
                seatCorrection = OwnSide(ToPose(anatomicalCorrection));
                CalibrationAnchorFromSource = ToPose(grownBack != null ? ordinaryAnchor : saddleMountRoot.InverseTransformPoint(seatRiderAnchor.position)) -
                    (sourceAtAnchor is Vector3 rest ? ToPose(rest) : source);
                var normalized = NormalizedSeatSample();
                CalibrationObservedSeatFromSource = normalized;
                CalibrationAppliedSeatFromSource = normalized;
                animatedSaddle.Acquire(source, source + normalized, seatCorrection);
                seatSampler = new SettledSeatSampler();
                SeatCalibrationKind = "settling";
                NotifySeatCalibration("attach", CalibrationObservedSeatFromSource, CalibrationAppliedSeatFromSource, 0, 0f);
            }
            else
            {
                var observed = ToPose(saddleMountRoot.InverseTransformPoint(pelvis.position));
                seatCorrection = OwnSide(ToPose(anatomicalCorrection));
                CalibrationObservedSeatFromSource = observed - source;
                CalibrationAppliedSeatFromSource = observed - source;
                animatedSaddle.Acquire(source, observed, seatCorrection);
                SeatCalibrationKind = "attachment";
            }
        }

        // The game mirrors a left-handed body as a whole when it builds the view, and rebuilds the view when that changes. Everything
        // measured from the body is then mirrored by itself; the fixed numbers beside it (this correction, ApplyPose's leg targets) are not.
        private bool IsMirrored() => riderView.CharacterAvatar.Mirror;
        private PoseVector3 OwnSide(PoseVector3 value) => IsMirrored() ? MountedRiderLegPoseProfile.Mirror(value) : value;

        // MMR-01 (review R1-F12): every seat frame until the rider's resting pose is confirmed: the normalized sample (after native
        // animation and the profile pelvis offset, before this frame's seat write; the frame lease restored the previous write
        // before the animator pass), the frame's fresh-evaluation advance and its rest eligibility (reviews R5-F4, R7-F2, R7-F3).
        // Display a resting sample as soon as two consecutive eligible frames agree and it moves the displayed seat by more than
        // PreviewMinimumShiftMetres, so that a high area-load bind pose is not displayed throughout the confirmation window. Once
        // confirmed the resting reference stays fixed.
        private void ObserveSettlingSeat()
        {
            if (seatSampler == null || !seatSampler.Observing) return;
            var source = ToPose(saddleMountRoot.InverseTransformPoint(saddleSource.position));
            var observed = NormalizedSeatSample();
            var advance = SeatAnimationAdvanceSeconds();
            var outcome = seatSampler.Observe(observed, advance, advance > 0f && SeatRestEligible());
            if (outcome == SeatSampleOutcome.Unsettled)
            {
                NotifySeatCalibration("unsettled", observed, CalibrationAppliedSeatFromSource, seatSampler.Frames, seatSampler.AnimationSeconds);
                return;
            }
            if (outcome != SeatSampleOutcome.RestingPreview && outcome != SeatSampleOutcome.Settled) return;
            if (outcome == SeatSampleOutcome.RestingPreview &&
                !SettledSeatSampler.PreviewChangesDisplay(observed, CalibrationAppliedSeatFromSource)) return;
            var seat = outcome == SeatSampleOutcome.Settled ? seatSampler.SettledSample : observed;
            animatedSaddle.Release();
            animatedSaddle.Acquire(source, source + seat, seatCorrection);
            CalibrationAppliedSeatFromSource = seat;
            if (outcome == SeatSampleOutcome.Settled)
                NotifySeatCalibration("settled", seat, seat, seatSampler.FramesToSettle, seatSampler.AnimationSecondsToSettle);
        }

        // Review R5-F3: the attachment-frame anchor relation plus the rider-local pelvis (pelvis minus the rider root, which
        // RiderMovementAgent keeps on the anchor), in the mount root frame; independent of where the Chest stood at attachment.
        // Measure the rider at the ordinary proportions of both bodies, even if either spell preceded the first sample.
        private PoseVector3 NormalizedSeatSample() => AnimatedSaddleCalibration.NormalizedSeatFromSource(CalibrationAnchorFromSource,
            ToPose(saddleMountRoot.InverseTransformPoint(pelvis.position)) * relativeGrowth, ToPose(saddleMountRoot.InverseTransformPoint(riderView.transform.position)) * relativeGrowth);

        // Review R5-F4: how far the rider's freshly evaluated animation advanced this frame (0 = not evaluated or not advancing).
        // Installed contracts (Test-MmrHorseSeatNativeContract.ps1): UnitEntityView.OnDataAttached sets every unit Animator's
        // cullingMode to AlwaysAnimate, so off-screen culling does not stop the skeleton's transform writes; the native
        // AnimationManager's PlayableGraph (created in OnEnable, output bound to that Animator) is evaluated by the Animator's
        // update while it plays. Not evaluated: the manager or Animator inactive or disabled, the graph invalid or stopped, or a
        // culling mode other than AlwaysAnimate (Kingmaker never sets one for a unit; treated as unverified). Not advancing: the
        // manager Disabled (its graph speed 0: StandUp, resurrection) or a paused game (TimeController.Suspend: Time.timeScale 0).
        private float SeatAnimationAdvanceSeconds()
        {
            var manager = riderView == null ? null : riderView.AnimationManager;
            if (manager == null || !manager.isActiveAndEnabled || manager.Disabled) return 0f;
            var animator = manager.Animator;
            if (animator == null || !animator.isActiveAndEnabled || animator.cullingMode != AnimatorCullingMode.AlwaysAnimate) return 0f;
            var graph = manager.PlayableGraph;
            if (!graph.IsValid() || !graph.IsPlaying()) return 0f;
            var delta = Time.deltaTime;
            return delta > 0f ? delta : 0f;
        }

        // Reviews R7-F2, R7-F3: whether the rider's current pose is a resting reference, by the native idle stage itself:
        // UnitAnimationManager.CanRunIdleAction (installed: animation Speed <= 0, and every active action is the locomotion
        // handle, additive or released). The carried rider's Speed follows the mount's movement (RiderMovementAgent reports the
        // mount agent's speed; UnitAnimationController.TickOnUnit sets the animation Speed from it), so the pair moving is not
        // rest. A released action still blending out (an active animation of a released, non-additive handle with weight > 0)
        // is a transition, not rest. A command that waits (queued, or not yet started and not moving) plays no action and stays
        // eligible; an approach, attack, cast, idle variant or transition does not.
        private bool SeatRestEligible()
        {
            var manager = riderView == null ? null : riderView.AnimationManager;
            if (manager == null || !manager.CanRunIdleAction()) return false;
            // PR-3 review R1-F1: rest requires (1) native idle eligibility (CanRunIdleAction above), (2) a positively weighted current
            // locomotion composition: an animation whose unreleased handle's action is a UnitAnimationAction of Type LocoMotion and whose
            // handle.ActiveAnimation is that animation, with GetWeight() > 0, and (3) no outgoing released non-additive contribution.
            // It does not require the transition-in to have finished. Installed 2.1.7b trace (docs/missions/mmr-split/evidence/
            // PR-3-idle-weight-trace.md, pinned by Test-MmrHorseSeatNativeContract.ps1): the stationary humanoid idle is registered by
            // UnitAnimationActionLocoMotionHuman.UpdateCurrentClips through AnimationManager.AddAnimationClip, which stores the one
            // PlayableInfo (or off-hand AnimationComposition) as handle.ActiveAnimation and in ActiveAnimations; its GetWeight is
            // PlayableInfo.m_Weight (Reset to 0, ramped by UpdateInternal over TransitionIn), and MixerInfo.NormalizeWeights gives the
            // clip a positive mixer input exactly when m_Weight * m_WeightMultiplier (always 1) is above zero.
            var animations = manager.ActiveAnimations;
            if (animations == null) return false;
            var restingContributes = false;
            foreach (var animation in animations)
            {
                var handle = animation == null ? null : animation.Handle;
                if (handle == null) continue;
                var additive = handle.Action != null && handle.Action.IsAdditive;
                if (handle.IsReleased)
                {
                    if (!additive && animation.GetWeight() > 0f) return false;
                    continue;
                }
                var locomotion = handle.Action as UnitAnimationAction;
                if (locomotion != null && locomotion.Type == UnitAnimationType.LocoMotion && ReferenceEquals(handle.ActiveAnimation, animation) &&
                    animation.GetWeight() > 0f)
                    restingContributes = true;
            }
            return restingContributes;
        }

        private void NotifySeatCalibration(string phase, PoseVector3 observed, PoseVector3 applied, int frames, float animationSeconds)
        {
            try { SeatCalibrationNotice?.Invoke(phase, observed, applied, frames, animationSeconds, CalibrationAnchorFromSource); }
            catch (Exception) { }
        }

        // The world scale the owned anchor was given at the attachment, which it then keeps whatever the mount's scale becomes.
        private static PoseVector3 AnchorWorldScale(Transform exactAnchor, Transform exactMountRoot) => new PoseVector3(
            exactAnchor.localScale.x * exactMountRoot.lossyScale.x, exactAnchor.localScale.y * exactMountRoot.lossyScale.y,
            exactAnchor.localScale.z * exactMountRoot.lossyScale.z);

        internal void CompensateMountScale(Transform exactAnchor)
        {
            if (!animatedSaddleRequired || exactAnchor == null || exactAnchor.parent != saddleMountRoot)
                throw new InvalidOperationException("Mount scale compensation requires the owned anchor under the exact mount root.");
            mountScaleAtAttach = AnchorWorldScale(exactAnchor, saddleMountRoot);
            scaleCompensatedAnchor = exactAnchor;
        }

        // Horse and Mammoth, before the ordinary seat is set up. The rider keeps their own size from the first frame, and the anchor follows the mount's.
        internal void FollowMountSize(Transform exactMountRoot, Transform exactAnchor, Vector3 anchorAtOrdinarySize, BarebackSeatProfile back, float ordinaryScale,
            bool rulesPlaceOnly, bool refitsSeat)
        {
            if (!configured || bareback != null || grownBack != null || back == null || exactMountRoot == null || exactAnchor == null || exactAnchor.parent != exactMountRoot)
                throw new InvalidOperationException("A seat that follows the mount's size requires the owned anchor under the exact mount root.");
            saddleMountRoot = exactMountRoot;
            grownBack = back; ordinaryAnchor = anchorAtOrdinarySize; ordinaryMountScale = ordinaryScale;
            grownRulesPlace = rulesPlaceOnly; grownRefitsSeat = refitsSeat;
            mountScaleAtAttach = AnchorWorldScale(exactAnchor, exactMountRoot);
            scaleCompensatedAnchor = exactAnchor;
            grown = GrownMountSeat.Of(MountScale(), ordinaryMountScale);
        }

        // The Horse holds its usual horizontal distance. The Mammoth follows its back up to the attack allowance.
        internal static Vector3 GrownAnchor(Vector3 anchorAtOrdinarySize, BarebackSeatProfile back, bool rulesPlaceOnly, float size, float mountScale) =>
            size == 1f ? anchorAtOrdinarySize : ToUnity(rulesPlaceOnly
                ? GrownMountSeat.RulesPlace(ToPose(anchorAtOrdinarySize), back.MechanicsSeat, size)
                : GrownMountSeat.LimitRulesOffset(GrownMountSeat.Hold(ToPose(anchorAtOrdinarySize), back.MechanicsSeat, size), mountScale));

        // The stock companions. Nothing is sampled here: the seat's top rides on the mount's spine bone, the rider's hips rest a
        // thigh's thickness above it, and each leg is solved from its own length against the mount's measured back. The
        // rider keeps its own world scale while the mount grows or shrinks, and the mechanics anchor is placed from the
        // mount root's own fixed frame and the rider's bone lengths, never from a pose.
        internal void ConfigureBarebackSeat(Transform exactMountRoot, Transform exactSource, BarebackSeatProfile exactProfile, Transform exactRiderAnchor, bool smallRider)
        {
            if (!configured || animatedSaddleRequired || bareback != null || exactProfile == null || exactMountRoot == null || exactSource == null ||
                !exactSource.IsChildOf(exactMountRoot) || exactRiderAnchor == null || exactRiderAnchor.parent != exactMountRoot)
            {
                throw new InvalidOperationException("A bareback seat requires the exact live mount rig and its owned rider anchor.");
            }
            saddleMountRoot = exactMountRoot;
            saddleSource = exactSource;
            mountScaleAtAttach = AnchorWorldScale(exactRiderAnchor, exactMountRoot);
            scaleCompensatedAnchor = exactRiderAnchor;
            bareback = exactProfile;
            fittedSaddleSize = SaddleSeat.WorldScale(smallRider);
            SeatCalibrationKind = "bareback";
            PlaceBarebackAnchor(MountScale());
            baselineLease.PrimeFrame(ApplyPose);
        }

        // Riding Dog: after its fixed seat is set up. Only the legs change, and only while the Dog is drawn larger for its rider than usual.
        internal void LayLegsOverSaddle(BarebackSeatProfile saddled)
        {
            if (!configured || !animatedSaddleRequired || fixedSeatClearance == 0f || outgrownSaddle != null || saddled == null || saddleSource.name != saddled.AnchorBoneName)
                throw new InvalidOperationException("Legs over a saddle require the fixed seat on that saddle's own bone.");
            outgrownSaddle = saddled;
        }

        // Horse and Mammoth: after the ordinary seat is set up. It moves no anchor, so the rider's place for the rules stays.
        internal void ConfigureShortLegSeat(Transform exactMountRoot, Transform exactSource, BarebackSeatProfile exactProfile)
        {
            if (!configured || bareback != null || shortLegSeat != null || exactProfile == null || exactMountRoot == null || exactSource == null ||
                !exactSource.IsChildOf(exactMountRoot) || saddleMountRoot != null && saddleMountRoot != exactMountRoot)
            {
                throw new InvalidOperationException("A short-legged rider's seat requires the exact live mount rig.");
            }
            saddleMountRoot = exactMountRoot;
            shortLegSource = exactSource;
            shortLegSeat = exactProfile;
        }

        private bool HasShortLegs() => shortLegSeat != null && saddleMountRoot != null && shortLegSource != null &&
            MountedRiderPoseProfiles.HasShortLegs(LegLength(), Math.Abs(riderView.transform.lossyScale.y));

        private float MountScale()
        {
            var scale = saddleMountRoot.lossyScale.y;
            if (float.IsNaN(scale) || float.IsInfinity(scale) || scale <= 0.0001f)
                throw new InvalidOperationException("The mount's scale is not a positive finite number.");
            return scale;
        }

        private float HipWidth() => Vector3.Distance(leftLeg.Thigh.position, rightLeg.Thigh.position);
        private float ThighLength() => 0.5f * (Vector3.Distance(leftLeg.Thigh.position, leftLeg.LowerLeg.position) +
            Vector3.Distance(rightLeg.Thigh.position, rightLeg.LowerLeg.position));

        private float LegLength() => ThighLength() + 0.5f * (Vector3.Distance(leftLeg.LowerLeg.position, leftLeg.Foot.position) +
            Vector3.Distance(rightLeg.LowerLeg.position, rightLeg.Foot.position));

        // The rider's root for the rules. It moves only when the mount's own scale or the rider's own measured legs do (a
        // skeleton that the game finishes building after a load), so the rider keeps its own size there too.
        private void PlaceBarebackAnchor(float mountScale)
        {
            var leg = LegLength();
            var place = BarebackSeatSolver.MechanicsAnchor(bareback, ThighLength() / mountScale, leg / mountScale);
            scaleCompensatedAnchor.localPosition = ToUnity(GrownMountSeat.LimitRulesOffset(place, mountScale));
            barebackAnchorScale = mountScale;
            barebackAnchorLeg = leg;
        }

        // The same place, before any adapter exists: the pair runtime puts its anchor here first, so the rider's root and
        // entity position are written once, at their final place.
        internal static bool TryPlaceBarebackAnchor(UnitEntityView exactRiderView, MountedRiderPoseProfile exactPose, BarebackSeatProfile exactProfile,
            Transform exactMountRoot, Transform exactAnchor)
        {
            Transform exactPelvis; LegBinding left, right; string error;
            if (exactProfile == null || exactMountRoot == null || exactAnchor == null ||
                !TryResolveSupportedRig(exactRiderView, exactPose, out exactPelvis, out left, out right, out error)) return false;
            var mountScale = exactMountRoot.lossyScale.y;
            if (float.IsNaN(mountScale) || float.IsInfinity(mountScale) || mountScale <= 0.0001f) return false;
            var thigh = 0.5f * (Vector3.Distance(left.Thigh.position, left.LowerLeg.position) + Vector3.Distance(right.Thigh.position, right.LowerLeg.position));
            var leg = thigh + 0.5f * (Vector3.Distance(left.LowerLeg.position, left.Foot.position) + Vector3.Distance(right.LowerLeg.position, right.Foot.position));
            if (!(thigh > 0.0001f) || !(leg > thigh)) return false;
            var place = BarebackSeatSolver.MechanicsAnchor(exactProfile, thigh / mountScale, leg / mountScale);
            exactAnchor.localPosition = ToUnity(GrownMountSeat.LimitRulesOffset(place, mountScale));
            return true;
        }

        internal static bool TryValidateSupportedSurface(
            UnitEntityView exactRiderView,
            MountedRiderPoseProfile exactProfile,
            out string error)
        {
            Transform ignoredPelvis;
            LegBinding ignoredLeft;
            LegBinding ignoredRight;
            return TryResolveSupportedRig(
                exactRiderView,
                exactProfile,
                out ignoredPelvis,
                out ignoredLeft,
                out ignoredRight,
                out error);
        }

        public void Deconfigure()
        {
            configured = false;
            enabled = false;
            baselineLease?.Restore();
            animatedSaddle.Release();
            animatedSaddleRequired = false;
            seatSampler = null;
            SeatCalibrationKind = "none";
            seatRiderAnchor = null;
            scaleCompensatedAnchor = null;
            bareback = null;
            saddle = default(SaddleTransition);
            fittedSaddleSize = 0f;
            shortLegSeat = null;
            seatedBack = null;
            outgrownSaddle = null; outgrownTurn = legsTurn = 0f; outgrown = 1f;
            grownBack = null; backFromSource = null; fixedSeatClearance = 0f; riderGrowth = relativeGrowth = grown = 1f; grownShare = 0f; grownRefitsSeat = false;
            shortLegSource = null;
            saddleMountRoot = null;
            saddleSource = null;
            riderView = null;
            profile = null;
            pelvis = null;
            leftLeg = null;
            rightLeg = null;
        }

        private void Update()
        {
            if (!configured)
            {
                return;
            }

            try
            {
                baselineLease.RestoreFrame();
            }
            catch (Exception exception)
            {
                LatchFailure("Could not restore the previous evaluated animation baseline before the next animator pass.", exception);
            }
        }

        private void LateUpdate()
        {
            if (!configured)
            {
                return;
            }

            try
            {
                ValidateLiveRig();
                var started = Stopwatch.GetTimestamp();
                baselineLease.BeginFrame();
                ApplyPose();
                var elapsed = Stopwatch.GetTimestamp() - started;
                totalApplyTicks += elapsed;
                var microseconds = TicksToMicroseconds(elapsed);
                MaximumApplyMicroseconds = Math.Max(MaximumApplyMicroseconds, microseconds);
                PoseApplicationFrameCount++;
            }
            catch (Exception exception)
            {
                LatchFailure("Mounted rider pose application failed.", exception);
            }
        }

        private void ApplyPose()
        {
            // A mount's later native growth is the mount's own. The rider keeps its own body size.
            if (scaleCompensatedAnchor != null && saddleMountRoot != null)
            {
                scaleCompensatedAnchor.localScale = ToUnity(MountScaleCompensation.AnchorScale(mountScaleAtAttach, ToPose(saddleMountRoot.lossyScale)));
            }
            riderGrowth = GrownMountSeat.Of(Math.Abs(riderView.transform.localScale.y), Math.Abs(riderView.OriginalScale.y));
            if (grownBack != null)
            {
                var mountScale = MountScale();
                var size = GrownMountSeat.Of(mountScale, ordinaryMountScale);
                if (size != grown) scaleCompensatedAnchor.localPosition = GrownAnchor(ordinaryAnchor, grownBack, grownRulesPlace, size, mountScale);
                grown = size;
                // Only the mount moves the rules anchor. Fit the drawn body to the relative size of the two models
                // throughout a native size transition, including when they grow by the same amount.
                relativeGrowth = grown / riderGrowth;
            }
            var pelvisPosition = pelvis.localPosition;
            var pelvisRotation = pelvis.localRotation;
            pelvis.localPosition = pelvisPosition + ToUnity(profile.PelvisPositionOffset);
            pelvis.localRotation = pelvisRotation * Quaternion.Euler(ToUnity(profile.PelvisEulerOffset));

            if (animatedSaddleRequired)
            {
                ApplyAnimatedSeat();
            }
            else if (bareback != null)
            {
                ApplyBarebackSeat();
            }
            seatedBack = bareback ?? (HasShortLegs() ? shortLegSeat : null);
            if (bareback == null && seatedBack != null) SeatHipsOn(seatedBack, shortLegSource, MountScale());
            else if (grownRefitsSeat && !grownRulesPlace && seatedBack == null && (grown != 1f || relativeGrowth != 1f))
            {
                // The drawn Mammoth seat follows the full back offset even if the combat anchor had to stay closer.
                var drawn = GrownMountSeat.Hold(ToPose(ordinaryAnchor), grownBack.MechanicsSeat, relativeGrowth);
                pelvis.position += saddleMountRoot.TransformPoint(ToUnity(drawn)) - scaleCompensatedAnchor.position;
            }
            // Blend to the measured back as the mount becomes wider relative to the rider.
            grownShare = grownRefitsSeat && seatedBack == null && shortLegSeat != null && shortLegSource != null ? GrownMountSeat.MeasuredShare(relativeGrowth) : 0f;
            if (grownShare > 0f) ObserveBack(shortLegSeat, shortLegSource);
            outgrown = outgrownSaddle != null ? GrownMountSeat.Proportion(MountScale(), Math.Abs(riderView.transform.localScale.y), Math.Abs(riderView.OriginalScale.y)) : 1f;
            outgrownTurn = SaddleSeat.OutgrownTurn(outgrown);
            if (outgrownSaddle != null)
            {
                ObserveBack(outgrownSaddle, saddleSource);
                legsTurn = SaddleSeat.TurnOfBack(barebackForward);
            }

            ApplyLeg(leftLeg, profile.LeftLeg.On(IsMirrored()));
            ApplyLeg(rightLeg, profile.RightLeg.On(IsMirrored()));
        }

        // This executes after native animation and the mechanics-only RiderMovementAgent.
        // Project position through the root basis; never inherit the Chest rest quaternion.
        // The seven-bone frame lease restores this visual-only pelvis write before animation.
        private void ApplyAnimatedSeat()
        {
            if (!IsHealthy) { throw new InvalidOperationException("Owned Horse saddle frame changed."); }
            ObserveSettlingSeat();
            LastAnimatedSeatPosition = saddleMountRoot.TransformPoint(ToUnity(SeatOnBone()));
            pelvis.position = LastAnimatedSeatPosition;
            MaximumAnimatedSeatError = Math.Max(MaximumAnimatedSeatError,
                Vector3.Distance(pelvis.position, LastAnimatedSeatPosition));
            AnimatedSaddleSampleCount++;
        }

        // The drawn pelvis from the back's bone as it stands now, in the mount root's measure; on a grown animal as far from the saddle as ever.
        private PoseVector3 SeatOnBone()
        {
            var source = ToPose(saddleMountRoot.InverseTransformPoint(saddleSource.position));
            var seat = animatedSaddle.Project(source);
            if (fixedSeatClearance != 0f)
                return new PoseVector3(seat.X, seat.Y + fixedSeatClearance * (riderGrowth / MountScale() - 1f), seat.Z);
            return grownRefitsSeat && relativeGrowth != 1f && backFromSource is PoseVector3 back ? GrownMountSeat.Hold(seat, source + back, relativeGrowth) : seat;
        }

        // After native animation: put the midpoint of the rider's hip joints over the seat's top. The seven-bone frame
        // lease restores this visual-only pelvis write before the next animator pass.
        private void ApplyBarebackSeat()
        {
            if (!IsHealthy) { throw new InvalidOperationException("Owned bareback seat frame changed."); }
            var mountScale = MountScale();
            if (Math.Abs(mountScale - barebackAnchorScale) > 0.0005f || Math.Abs(LegLength() - barebackAnchorLeg) > 0.002f) PlaceBarebackAnchor(mountScale);
            // A saddle can come off on the same update as Reduce Person, before the rider's model starts shrinking.
            // Check the target scale at removal. The transition then runs on the saddle clock even while paused.
            var worn = SaddleWorn == null ? 0f : SaddleWorn(saddleMountRoot);
            var reduced = riderGrowth < 1f || (worn == 0f && saddle.Share == 1f && riderView.GetSizeScale() < 1f);
            saddle.Advance(worn, reduced, Time.unscaledDeltaTime);
            SeatHipsOn(bareback, saddleSource, mountScale);
            AnimatedSaddleSampleCount++;
        }

        private void ObserveBack(BarebackSeatProfile back, Transform source)
        {
            // The tilt of the back under the seat, for the legs (ApplyLeg) and for a saddle, which is rigid on the back. The hips stay upright.
            BarebackSeatSolver.BackFrame(
                ToPose(saddleMountRoot.InverseTransformDirection(source.TransformDirection(ToUnity(back.UpInAnchorBone)))),
                ToPose(saddleMountRoot.InverseTransformDirection(source.TransformDirection(ToUnity(back.ForwardInAnchorBone)))),
                out barebackRight, out barebackUp, out barebackForward);
            barebackTop = ToPose(saddleMountRoot.InverseTransformPoint(source.TransformPoint(ToUnity(back.SeatTopInAnchorBone))));
        }

        private void SeatHipsOn(BarebackSeatProfile back, Transform source, float mountScale)
        {
            ObserveBack(back, source);
            var hipCentre = HipCentreOn(back, source, mountScale);
            pelvis.position += hipCentre - 0.5f * (leftLeg.Thigh.position + rightLeg.Thigh.position);
            LastAnimatedSeatPosition = pelvis.position;
        }

        private Vector3 HipCentreOn(BarebackSeatProfile back, Transform source, float mountScale)
        {
            barebackTop = ToPose(saddleMountRoot.InverseTransformPoint(source.TransformPoint(ToUnity(back.SeatTopInAnchorBone))));
            var thigh = ThighLength() / mountScale;
            if (back != bareback || saddle.Share == 0f)
                return saddleMountRoot.TransformPoint(ToUnity(BarebackSeatSolver.HipCentre(back, barebackTop, thigh)));
            var hips = SaddleSeat.HipCentre(barebackTop, barebackUp, barebackForward, saddle.Size / mountScale, thigh);
            if (saddle.Share < 1f)
            {
                var bare = BarebackSeatSolver.HipCentre(back, barebackTop, thigh);
                hips = bare + (hips - bare) * saddle.Share;
            }
            return saddleMountRoot.TransformPoint(ToUnity(hips));
        }

        // Left or right by the two hip joints, so a mirrored avatar needs no special case and a rolling or swaying back changes nothing.
        private float SideByHips(LegBinding binding, PoseVector3 hip) => PoseVector3.Dot(hip - ToPose(saddleMountRoot.InverseTransformPoint(
            (ReferenceEquals(binding, leftLeg) ? rightLeg : leftLeg).Thigh.position)), barebackRight) >= 0f ? 1f : -1f;

        private void ApplyLeg(LegBinding binding, MountedRiderLegPoseProfile legProfile)
        {
            var firstLengthBefore = Vector3.Distance(binding.Thigh.position, binding.LowerLeg.position);
            var secondLengthBefore = Vector3.Distance(binding.LowerLeg.position, binding.Foot.position);
            if (firstLengthBefore <= 0.0001f || secondLengthBefore <= 0.0001f)
            {
                throw new InvalidOperationException("A supported rider leg contains a zero-length segment.");
            }

            var evaluatedFootRotation = binding.Foot.rotation;
            var animatedFootRotation = evaluatedFootRotation;
            var root = binding.Thigh.position;
            var requestedTarget = root + riderView.transform.TransformVector(ToUnity(legProfile.FootTargetFromThigh));
            var bendHint = root + riderView.transform.TransformVector(ToUnity(legProfile.KneeHintFromThigh));
            var side = 1f; var hanging = default(PoseVector3);
            if (outgrownSaddle != null)
            {
                // Riding Dog: the feet belong to the seat and turn with the back under it, whatever the hip joints do. On a Dog far too large the leg hangs from the hip and keeps still.
                var turned = SaddleSeat.LegTurn(outgrown, legsTurn);
                var hip = ToPose(saddleMountRoot.InverseTransformPoint(root));
                var usual = ToPose(saddleMountRoot.InverseTransformVector(requestedTarget - root));
                var knee = ToPose(saddleMountRoot.InverseTransformVector(bendHint - root));
                requestedTarget = saddleMountRoot.TransformPoint(ToUnity(SaddleSeat.FootFromSeat(usual, hip, ToPose(saddleMountRoot.InverseTransformPoint(pelvis.position)), legsTurn)));
                hanging = hip + SaddleSeat.Turned(usual, turned);
                bendHint = saddleMountRoot.TransformPoint(ToUnity(hip + SaddleSeat.Turned(knee, turned)));
                evaluatedFootRotation = animatedFootRotation = Quaternion.AngleAxis(turned, saddleMountRoot.TransformDirection(Vector3.up)) * evaluatedFootRotation;
            }
            if (seatedBack != null && seatedBack == bareback && saddle.Share > 0f)
            {
                var mountScale = MountScale();
                var hip = ToPose(saddleMountRoot.InverseTransformPoint(root));
                side = SideByHips(binding, hip);
                SaddleSeat.Leg(seatedBack, barebackTop, barebackRight, barebackUp, barebackForward, hip, side, saddle.Size / mountScale,
                    firstLengthBefore / mountScale, secondLengthBefore / mountScale, HipWidth() / mountScale,
                    riderGrowth, fittedSaddleSize / mountScale, out var knee, out var foot, saddle.Share);
                requestedTarget = saddleMountRoot.TransformPoint(ToUnity(foot));
                bendHint = saddleMountRoot.TransformPoint(ToUnity(knee));
                // The boots lie along the back; level ones would dig their toes into a back that slopes up ahead of them.
                evaluatedFootRotation = Quaternion.FromToRotation(saddleMountRoot.TransformDirection(Vector3.up), saddleMountRoot.TransformDirection(ToUnity(barebackUp))) * evaluatedFootRotation;
            }
            else if (seatedBack != null || grownShare > 0f)
            {
                var back = seatedBack ?? shortLegSeat; var share = seatedBack != null ? 1f : grownShare;
                // The leg is on whichever side of the back its hip joint really is, so a mirrored avatar needs no special
                // case, and it lies on the back as the back is tilted now.
                var mountScale = MountScale();
                var hip = ToPose(saddleMountRoot.InverseTransformPoint(root));
                var legLength = (firstLengthBefore + secondLengthBefore) / mountScale;
                // The hips of a fixed seat do not follow a grown animal's back from side to side: there each leg keeps the side of its own hip joint.
                var told = seatedBack != null ? 0f : SideByHips(binding, hip);
                var onBack = saddleMountRoot.TransformPoint(ToUnity(BarebackSeatSolver.FootTarget(back, barebackTop,
                    barebackRight, barebackUp, barebackForward, hip, legLength, HipWidth() / mountScale, told)));
                var bendOnBack = saddleMountRoot.TransformPoint(ToUnity(BarebackSeatSolver.KneeHint(back, barebackTop,
                    barebackRight, barebackUp, barebackForward, hip, legLength, told)));
                requestedTarget = share < 1f ? requestedTarget + (onBack - requestedTarget) * share : onBack;
                bendHint = share < 1f ? bendHint + (bendOnBack - bendHint) * share : bendOnBack;
            }
            else if (SaddleSeat.IsOutgrown(outgrown))
            {
                var hip = ToPose(saddleMountRoot.InverseTransformPoint(root));
                side = SideByHips(binding, hip);
                requestedTarget = saddleMountRoot.TransformPoint(ToUnity(SaddleSeat.OnLeather(ToPose(saddleMountRoot.InverseTransformPoint(requestedTarget)), hip, barebackTop, barebackRight, barebackUp,
                    barebackForward, side, (firstLengthBefore + secondLengthBefore) / MountScale(), outgrown, hanging)));
                if (outgrownTurn > 0f) evaluatedFootRotation = Quaternion.FromToRotation(saddleMountRoot.TransformDirection(Vector3.up), saddleMountRoot.TransformDirection(ToUnity(barebackUp))) * evaluatedFootRotation;
            }
            var solution = TwoBonePoseSolver.Solve(
                ToPose(root),
                ToPose(requestedTarget),
                ToPose(bendHint),
                firstLengthBefore,
                secondLengthBefore);
            if (solution.TargetClamped)
            {
                FootTargetClampCount++;
            }

            var desiredJoint = ToUnity(solution.Joint);
            var desiredTarget = ToUnity(solution.Target);
            var currentThighDirection = binding.LowerLeg.position - binding.Thigh.position;
            var desiredThighDirection = desiredJoint - binding.Thigh.position;
            binding.Thigh.rotation = Quaternion.FromToRotation(currentThighDirection, desiredThighDirection) * binding.Thigh.rotation;

            var currentLowerDirection = binding.Foot.position - binding.LowerLeg.position;
            var desiredLowerDirection = desiredTarget - binding.LowerLeg.position;
            binding.LowerLeg.rotation = Quaternion.FromToRotation(currentLowerDirection, desiredLowerDirection) * binding.LowerLeg.rotation;
            var footOffset = Quaternion.Euler(ToUnity(legProfile.FootEulerOffset));
            binding.Foot.rotation = evaluatedFootRotation * footOffset;
            var inSaddle = seatedBack != null && seatedBack == bareback ? saddle.Share : outgrownTurn;
            if (inSaddle > 0f && binding.Toe != null)
            {
                var toes = binding.Toe.position - binding.Foot.position;
                SaddleSeat.ToesAlong(ToPose(saddleMountRoot.InverseTransformDirection(toes)), barebackRight, barebackUp, barebackForward, side, out var level, out var turn);
                binding.Foot.rotation = Quaternion.AngleAxis(turn, saddleMountRoot.TransformDirection(ToUnity(barebackUp))) *
                    Quaternion.FromToRotation(toes, saddleMountRoot.TransformDirection(ToUnity(level))) * binding.Foot.rotation;
            }
            if (inSaddle > 0f && inSaddle < 1f)
                binding.Foot.rotation = Quaternion.Slerp(animatedFootRotation * footOffset, binding.Foot.rotation, inSaddle);

            var footResidual = Vector3.Distance(binding.Foot.position, desiredTarget);
            var kneeResidual = Vector3.Distance(binding.LowerLeg.position, desiredJoint);
            var firstLengthAfter = Vector3.Distance(binding.Thigh.position, binding.LowerLeg.position);
            var secondLengthAfter = Vector3.Distance(binding.LowerLeg.position, binding.Foot.position);
            var segmentResidual = Math.Max(
                Math.Abs(firstLengthAfter - firstLengthBefore),
                Math.Abs(secondLengthAfter - secondLengthBefore));
            MaximumFootTargetResidualWorldUnits = Math.Max(MaximumFootTargetResidualWorldUnits, footResidual);
            MaximumKneeTargetResidualWorldUnits = Math.Max(MaximumKneeTargetResidualWorldUnits, kneeResidual);
            MaximumSegmentLengthResidualWorldUnits = Math.Max(MaximumSegmentLengthResidualWorldUnits, segmentResidual);
        }

        private void ValidateLiveRig()
        {
            if (riderView == null || riderView.gameObject != gameObject || riderView.Animator == null || riderView.CharacterAvatar == null ||
                pelvis == null || leftLeg == null || rightLeg == null || baselineLease == null || !baselineLease.IsAcquired)
            {
                throw new InvalidOperationException("The exact rider view or pose baseline was detached/replaced.");
            }
            if (!leftLeg.IsHierarchyValid(pelvis) || !rightLeg.IsHierarchyValid(pelvis))
            {
                throw new InvalidOperationException("The supported rider pelvis/leg hierarchy changed while mounted.");
            }
        }

        private void LatchFailure(string message, Exception exception)
        {
            LastFailure = message + " " + exception.GetType().Name + ": " + exception.Message;
            enabled = false;
        }

        private void OnDisable()
        {
            BestEffortRestore();
        }

        private void OnDestroy()
        {
            configured = false;
            BestEffortRestore();
        }

        private void BestEffortRestore()
        {
            try
            {
                baselineLease?.Restore();
            }
            catch (Exception exception)
            {
                if (string.IsNullOrEmpty(LastFailure))
                {
                    LastFailure = "Pose teardown restoration failed. " + exception.GetType().Name + ": " + exception.Message;
                }
            }
        }

        private static bool TryResolveSupportedRig(
            UnitEntityView exactRiderView,
            MountedRiderPoseProfile exactProfile,
            out Transform exactPelvis,
            out LegBinding exactLeftLeg,
            out LegBinding exactRightLeg,
            out string error)
        {
            exactPelvis = null;
            exactLeftLeg = null;
            exactRightLeg = null;
            error = null;
            if (exactRiderView == null)
            {
                error = "The exact rider view is required for pose-surface validation.";
                return false;
            }
            if (exactProfile == null)
            {
                error = "The exact rider pose profile is required.";
                return false;
            }
            var profileError = exactProfile.Validate();
            if (profileError != null)
            {
                error = "Mounted rider pose profile is invalid: " + profileError;
                return false;
            }
            if (exactRiderView.Animator == null || exactRiderView.CharacterAvatar == null)
            {
                error = "The exact rider view has no active native humanoid animator/character surface.";
                return false;
            }

            var searchRoot = exactRiderView.CharacterAvatar.transform;
            exactPelvis = FindUniqueTransform(searchRoot, exactProfile.PelvisBoneName);
            exactLeftLeg = ResolveLeg(searchRoot, exactPelvis, exactProfile.LeftLeg);
            exactRightLeg = ResolveLeg(searchRoot, exactPelvis, exactProfile.RightLeg);
            if (exactPelvis == null || exactLeftLeg == null || exactRightLeg == null)
            {
                error = "The exact rider does not expose one unambiguous supported humanoid pelvis/leg rig.";
                return false;
            }
            return true;
        }

        private static LegBinding ResolveLeg(Transform searchRoot, Transform exactPelvis, MountedRiderLegPoseProfile leg)
        {
            if (searchRoot == null || exactPelvis == null || leg == null)
            {
                return null;
            }
            var thigh = FindUniqueTransform(searchRoot, leg.ThighBoneName);
            var lowerLeg = FindUniqueTransform(searchRoot, leg.LowerLegBoneName);
            var foot = FindUniqueTransform(searchRoot, leg.FootBoneName);
            var toeName = leg.FootBoneName.Replace("foot", "toe");
            var toe = foot == null || toeName == leg.FootBoneName ? null : FindUniqueTransform(foot, toeName);
            var binding = new LegBinding(thigh, lowerLeg, foot, toe);
            return binding.IsHierarchyValid(exactPelvis) ? binding : null;
        }

        private static Transform FindUniqueTransform(Transform root, string exactName)
        {
            Transform found = null;
            var count = 0;
            FindTransforms(root, exactName, ref found, ref count);
            return count == 1 ? found : null;
        }

        private static void FindTransforms(Transform current, string exactName, ref Transform found, ref int count)
        {
            if (current == null || count > 1)
            {
                return;
            }
            if (string.Equals(current.name, exactName, StringComparison.Ordinal))
            {
                found = current;
                count++;
            }
            for (var index = 0; index < current.childCount; index++)
            {
                FindTransforms(current.GetChild(index), exactName, ref found, ref count);
            }
        }

        private static PoseVector3 ToPose(Vector3 value)
        {
            return new PoseVector3(value.x, value.y, value.z);
        }

        private static Vector3 ToUnity(PoseVector3 value)
        {
            return new Vector3(value.X, value.Y, value.Z);
        }

        private static double TicksToMicroseconds(long ticks)
        {
            return ticks * (1000000d / Stopwatch.Frequency);
        }

        private static ScopedPoseBaselineLease<Transform, Vector3, Quaternion, Vector3> CreateBaselineLease()
        {
            return new ScopedPoseBaselineLease<Transform, Vector3, Quaternion, Vector3>(
                transform => transform.localPosition,
                transform => transform.localRotation,
                transform => transform.localScale,
                (transform, position) => transform.localPosition = position,
                (transform, rotation) => transform.localRotation = rotation,
                (transform, scale) => transform.localScale = scale,
                null,
                new BoundedVector3Comparer(0.0001f),
                new BoundedQuaternionComparer(0.01f),
                new BoundedVector3Comparer(0.0001f));
        }

        private sealed class LegBinding
        {
            public LegBinding(Transform thigh, Transform lowerLeg, Transform foot, Transform toe)
            {
                Thigh = thigh;
                LowerLeg = lowerLeg;
                Foot = foot;
                Toe = toe;
            }

            public Transform Thigh { get; }

            public Transform LowerLeg { get; }

            public Transform Foot { get; }

            // The toe joint, only read. A body without one keeps its foot as the animation turns it.
            public Transform Toe { get; }

            public bool IsHierarchyValid(Transform exactPelvis)
            {
                return exactPelvis != null && Thigh != null && LowerLeg != null && Foot != null &&
                    Thigh.IsChildOf(exactPelvis) && LowerLeg.IsChildOf(Thigh) && Foot.IsChildOf(LowerLeg);
            }
        }

        private sealed class BoundedVector3Comparer : IEqualityComparer<Vector3>
        {
            private readonly float maximumDistance;

            public BoundedVector3Comparer(float maximumDistance)
            {
                this.maximumDistance = maximumDistance;
            }

            public bool Equals(Vector3 first, Vector3 second)
            {
                return Vector3.Distance(first, second) <= maximumDistance;
            }

            public int GetHashCode(Vector3 value)
            {
                return 0;
            }
        }

        private sealed class BoundedQuaternionComparer : IEqualityComparer<Quaternion>
        {
            private readonly float maximumAngleDegrees;

            public BoundedQuaternionComparer(float maximumAngleDegrees)
            {
                this.maximumAngleDegrees = maximumAngleDegrees;
            }

            public bool Equals(Quaternion first, Quaternion second)
            {
                return Quaternion.Angle(first, second) <= maximumAngleDegrees;
            }

            public int GetHashCode(Quaternion value)
            {
                return 0;
            }
        }
    }
}
