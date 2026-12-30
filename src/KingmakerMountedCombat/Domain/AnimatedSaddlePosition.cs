using System;

namespace KingmakerMountedCombat.Domain
{
    /// <summary>Mount-root coordinates only. Bone orientation never enters this position lease.</summary>
    // A rider parented with its world transform kept is already compensated for the mount's scale at
    // that moment. Only a later change of the mount's scale (native growth) still has to be undone.
    public static class MountScaleCompensation
    {
        // Native size effects animate all three axes together, including the frames after the size category
        // changes back. A stretched, collapsed or reflected view is a different change.
        public static bool IsUniformResize(PoseVector3 original, PoseVector3 current)
        {
            if (!original.IsFinite || !current.IsFinite || Math.Abs(original.X) < 0.0001f || Math.Abs(current.X) < 0.0001f ||
                original.Y < 0.0001f || original.Z < 0.0001f || current.Y < 0.0001f || current.Z < 0.0001f) return false;
            if (Math.Sign(original.X) != Math.Sign(current.X)) return false;
            var ratio = current.Y / original.Y;
            return Math.Abs(current.X / original.X - ratio) <= 0.0001f && Math.Abs(current.Z / original.Z - ratio) <= 0.0001f;
        }

        public static PoseVector3 AnchorScale(PoseVector3 mountScaleAtAttach, PoseVector3 currentMountScale)
        {
            if (!mountScaleAtAttach.IsFinite || !currentMountScale.IsFinite || currentMountScale.X == 0f || currentMountScale.Y == 0f || currentMountScale.Z == 0f)
                throw new InvalidOperationException("Mount scale compensation requires finite nonzero scales.");
            return new PoseVector3(mountScaleAtAttach.X / currentMountScale.X, mountScaleAtAttach.Y / currentMountScale.Y, mountScaleAtAttach.Z / currentMountScale.Z);
        }
    }

    // A Horse or Mammoth that is larger than it usually is. The rider keeps their own body, so only what belongs to the animal grows: its back.
    // Places are in the mount root's own measure, in which the back does not move; "grown" is the mount's scale over its ordinary one.
    public static class GrownMountSeat
    {
        // Within half a percent of its ordinary size nothing is refitted: that seat is the one measured and accepted.
        public const float OrdinaryBand = 0.005f;
        // From here on the legs lie wholly on the measured back, spread to its width; in between they pass over without a jump.
        public const float MeasuredFrom = 1.25f;

        public static float Of(float mountScale, float ordinaryScale)
        {
            if (!(mountScale > 0f) || !(ordinaryScale > 0f) || float.IsInfinity(mountScale) || float.IsInfinity(ordinaryScale))
                throw new InvalidOperationException("A mount's growth requires finite positive scales.");
            var grown = mountScale / ordinaryScale;
            return Math.Abs(grown - 1f) <= OrdinaryBand ? 1f : grown;
        }

        // How much larger than usual the mount is drawn for its rider, as it is. Rounding either size by itself would bring a rest back while both change (Codex, walk-fix round 17).
        public static float Proportion(float mountScale, float riderScale, float ordinaryRiderScale)
        {
            if (!(mountScale > 0f) || !(riderScale > 0f) || !(ordinaryRiderScale > 0f) || float.IsInfinity(mountScale) || float.IsInfinity(riderScale) || float.IsInfinity(ordinaryRiderScale))
                throw new InvalidOperationException("A pair's proportion requires finite positive scales.");
            return mountScale * ordinaryRiderScale / riderScale;
        }

        public static float MeasuredShare(float grown) => Math.Max(0f, Math.Min(1f, (grown - 1f) / (MeasuredFrom - 1f)));

        // A target at the far edge of the pair's reach must remain within the rider's native attack allowance
        // from any heading. Leave room for the admission epsilon and for rounding. Keep the full drawn seat offset.
        public static PoseVector3 LimitRulesOffset(PoseVector3 place, float mountScale)
        {
            const float limit = MountedCombatSpatialPolicy.MaximumNativeExecutorRadiusAdjustment -
                MountedCombatSpatialPolicy.RangeTolerance - 2f * MountedCombatSpatialPolicy.NativeAdmissionEpsilon;
            var distance = mountScale * (float)Math.Sqrt(place.X * place.X + place.Z * place.Z);
            if (distance <= limit) return place;
            var ratio = limit / distance;
            return new PoseVector3(place.X * ratio, place.Y, place.Z * ratio);
        }

        // A place of the rider's body near the back: as far from the back as at the ordinary size, in metres.
        public static PoseVector3 Hold(PoseVector3 ordinary, PoseVector3 back, float grown) => back + (ordinary - back) * (1f / grown);

        // The rider's place for the rules on a mount whose drawn seat does not hang on it (the Horse). Forward it stays as many metres from the mount's own
        // point as at the ordinary size: growing with the Horse it came so far ahead that an attack to the rear passed MountedCombatSpatialPolicy's allowance.
        public static PoseVector3 RulesPlace(PoseVector3 ordinary, PoseVector3 back, float grown)
        {
            var held = Hold(ordinary, back, grown);
            return new PoseVector3(ordinary.X / grown, held.Y, ordinary.Z / grown);
        }
    }

    public sealed class AnimatedSaddlePosition
    {
        private PoseVector3 seatFromSource;
        private PoseVector3 anatomicalCorrection;
        public bool IsAcquired { get; private set; }

        public void Acquire(PoseVector3 source, PoseVector3 posedPelvis, PoseVector3 correction)
        {
            if (IsAcquired || !source.IsFinite || !posedPelvis.IsFinite || !correction.IsFinite ||
                correction.Magnitude > 0.5f)
            {
                throw new InvalidOperationException("Animated saddle requires a fresh finite bounded calibration.");
            }
            seatFromSource = posedPelvis - source;
            anatomicalCorrection = correction;
            IsAcquired = true;
        }

        public PoseVector3 Project(PoseVector3 animatedSource)
        {
            if (!IsAcquired || !animatedSource.IsFinite)
            {
                throw new InvalidOperationException("Animated saddle source or lease is unavailable.");
            }
            return animatedSource + seatFromSource + anatomicalCorrection;
        }

        public void Release()
        {
            IsAcquired = false;
            seatFromSource = new PoseVector3(0f, 0f, 0f);
            anatomicalCorrection = new PoseVector3(0f, 0f, 0f);
        }
    }
}
