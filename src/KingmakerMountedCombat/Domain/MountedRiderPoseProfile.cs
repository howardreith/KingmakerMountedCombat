using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    public sealed class MountedRiderLegPoseProfile
    {
        public MountedRiderLegPoseProfile(
            string thighBoneName,
            string lowerLegBoneName,
            string footBoneName,
            PoseVector3 footTargetFromThigh,
            PoseVector3 kneeHintFromThigh,
            PoseVector3 footEulerOffset)
        {
            ThighBoneName = thighBoneName;
            LowerLegBoneName = lowerLegBoneName;
            FootBoneName = footBoneName;
            FootTargetFromThigh = footTargetFromThigh;
            KneeHintFromThigh = kneeHintFromThigh;
            FootEulerOffset = footEulerOffset;
        }

        private MountedRiderLegPoseProfile mirrored;

        // The same leg on a left-handed body. The game mirrors that whole body (a negative X scale on its animator), so its L_ bones are
        // on the right: the targets change side with them. A body that is not mirrored gets this very object back.
        public MountedRiderLegPoseProfile On(bool mirroredBody) => !mirroredBody ? this :
            mirrored ?? (mirrored = new MountedRiderLegPoseProfile(ThighBoneName, LowerLegBoneName, FootBoneName, Mirror(FootTargetFromThigh),
                Mirror(KneeHintFromThigh), new PoseVector3(FootEulerOffset.X, -FootEulerOffset.Y, -FootEulerOffset.Z)));

        // A place or direction beside the rider, in the mirror of its left and right.
        public static PoseVector3 Mirror(PoseVector3 value) => new PoseVector3(-value.X, value.Y, value.Z);

        public string ThighBoneName { get; }

        public string LowerLegBoneName { get; }

        public string FootBoneName { get; }

        public PoseVector3 FootTargetFromThigh { get; }

        public PoseVector3 KneeHintFromThigh { get; }

        public PoseVector3 FootEulerOffset { get; }

        public string Validate()
        {
            if (string.IsNullOrWhiteSpace(ThighBoneName) || string.IsNullOrWhiteSpace(LowerLegBoneName) || string.IsNullOrWhiteSpace(FootBoneName))
            {
                return "Every leg pose bone name is required.";
            }
            if (string.Equals(ThighBoneName, LowerLegBoneName, StringComparison.Ordinal) ||
                string.Equals(ThighBoneName, FootBoneName, StringComparison.Ordinal) ||
                string.Equals(LowerLegBoneName, FootBoneName, StringComparison.Ordinal))
            {
                return "A leg pose cannot reuse one transform for multiple joints.";
            }
            if (!FootTargetFromThigh.IsFinite || !KneeHintFromThigh.IsFinite || !FootEulerOffset.IsFinite)
            {
                return "Leg pose values must be finite.";
            }
            if (FootTargetFromThigh.Magnitude < 0.05f || FootTargetFromThigh.Magnitude > 2f ||
                KneeHintFromThigh.Magnitude > 2f || FootEulerOffset.Magnitude > 360f)
            {
                return "Leg pose targets exceed the bounded Medium-humanoid profile envelope.";
            }
            return null;
        }
    }

    public sealed class MountedRiderPoseProfile
    {
        public MountedRiderPoseProfile(
            string id,
            string pelvisBoneName,
            PoseVector3 pelvisPositionOffset,
            PoseVector3 pelvisEulerOffset,
            MountedRiderLegPoseProfile leftLeg,
            MountedRiderLegPoseProfile rightLeg)
        {
            Id = id;
            PelvisBoneName = pelvisBoneName;
            PelvisPositionOffset = pelvisPositionOffset;
            PelvisEulerOffset = pelvisEulerOffset;
            LeftLeg = leftLeg;
            RightLeg = rightLeg;
        }

        public string Id { get; }

        public string PelvisBoneName { get; }

        public PoseVector3 PelvisPositionOffset { get; }

        public PoseVector3 PelvisEulerOffset { get; }

        public MountedRiderLegPoseProfile LeftLeg { get; }

        public MountedRiderLegPoseProfile RightLeg { get; }

        public string Validate()
        {
            if (string.IsNullOrWhiteSpace(Id) || string.IsNullOrWhiteSpace(PelvisBoneName))
            {
                return "Pose profile identity and pelvis bone are required.";
            }
            if (!PelvisPositionOffset.IsFinite || !PelvisEulerOffset.IsFinite ||
                PelvisPositionOffset.Magnitude > 0.5f || PelvisEulerOffset.Magnitude > 360f)
            {
                return "Pelvis pose values exceed the bounded Medium-humanoid profile envelope.";
            }
            if (LeftLeg == null || RightLeg == null)
            {
                return "Both typed leg profiles are required.";
            }
            var error = LeftLeg.Validate() ?? RightLeg.Validate();
            if (error != null)
            {
                return error;
            }

            var names = new HashSet<string>(StringComparer.Ordinal) { PelvisBoneName };
            foreach (var name in EnumerateLegBoneNames(LeftLeg))
            {
                if (!names.Add(name)) { return "Pose profile bone names must be unique."; }
            }
            foreach (var name in EnumerateLegBoneNames(RightLeg))
            {
                if (!names.Add(name)) { return "Pose profile bone names must be unique."; }
            }
            return null;
        }

        private static IEnumerable<string> EnumerateLegBoneNames(MountedRiderLegPoseProfile leg)
        {
            yield return leg.ThighBoneName;
            yield return leg.LowerLegBoneName;
            yield return leg.FootBoneName;
        }
    }

    // Bear and Boar (bareback). The seat is solved every frame from the mount's own back and the rider's own legs, so it
    // never depends on the animation frame of mounting, on a size category, or on which mods are installed.
    // Mount values are in the mount root's local frame at the model's own scale (metres; X right, Y up, Z forward), so
    // they follow native growth without a second table. Rider values are fractions of that rider's own thigh or leg
    // length, measured live, so a Halfling, a Gnome, a Dwarf and a Human each straddle the same back with their own legs.
    public sealed class BarebackSeatProfile
    {
        private readonly float[] depths, halfWidths;

        public BarebackSeatProfile(string anchorBoneName, PoseVector3 seatTopInAnchorBone, PoseVector3 upInAnchorBone,
            PoseVector3 forwardInAnchorBone, PoseVector3 mechanicsSeat, float[] crossSectionDepths, float[] crossSectionHalfWidths, float seatPadFraction, float legExtension,
            float footForwardFraction, float bootClearanceFraction, float soleDropFraction, PoseVector3 kneeHintDirection, float riseAhead = 0.05f, float boneUnitsPerMetre = 1f)
        {
            if (string.IsNullOrWhiteSpace(anchorBoneName)) throw new ArgumentException("The back's anchor bone is required.");
            if (crossSectionDepths == null || crossSectionHalfWidths == null || crossSectionDepths.Length < 2 ||
                crossSectionDepths.Length != crossSectionHalfWidths.Length || crossSectionDepths.Length > 32)
                throw new ArgumentException("The back's cross-section needs two to thirty-two matched samples.");
            for (var index = 0; index < crossSectionDepths.Length; index++)
            {
                var depth = crossSectionDepths[index]; var width = crossSectionHalfWidths[index];
                if (float.IsNaN(depth) || float.IsInfinity(depth) || float.IsNaN(width) || float.IsInfinity(width) || width < 0f || width > 3f ||
                    (index == 0 ? depth != 0f : depth <= crossSectionDepths[index - 1]) || depth > 4f)
                    throw new ArgumentException("The back's cross-section must start at the top and descend with finite bounded widths.");
            }
            if (!upInAnchorBone.IsFinite || !forwardInAnchorBone.IsFinite || Math.Abs(upInAnchorBone.Magnitude - 1f) > 0.05f ||
                Math.Abs(forwardInAnchorBone.Magnitude - 1f) > 0.05f || Math.Abs(PoseVector3.Dot(upInAnchorBone, forwardInAnchorBone)) > 0.3f)
                throw new ArgumentException("The back's up and forward in its anchor bone must be unit directions at a right angle.");
            // The seat point is in the bone's own units: metres, but centimetres on the Dog's skeleton, which says so.
            if (boneUnitsPerMetre != 1f && boneUnitsPerMetre != 100f || !seatTopInAnchorBone.IsFinite || seatTopInAnchorBone.Magnitude > 3f * boneUnitsPerMetre || !Bounded(riseAhead, 0f, 0.5f) || !mechanicsSeat.IsFinite || mechanicsSeat.Magnitude > 6f ||
                !Bounded(seatPadFraction, 0f, 1f) || !Bounded(legExtension, 0.5f, 0.99f) || !Bounded(footForwardFraction, -1f, 1f) ||
                !Bounded(bootClearanceFraction, 0f, 0.5f) || !Bounded(soleDropFraction, 0f, 1f) || !kneeHintDirection.IsFinite || kneeHintDirection.Magnitude < 0.1f ||
                kneeHintDirection.Magnitude > 4f || kneeHintDirection.X <= 0f)
                throw new ArgumentException("Bareback seat values exceed their bounded envelope.");
            AnchorBoneName = anchorBoneName; SeatTopInAnchorBone = seatTopInAnchorBone; MechanicsSeat = mechanicsSeat;
            UpInAnchorBone = upInAnchorBone; ForwardInAnchorBone = forwardInAnchorBone;
            depths = (float[])crossSectionDepths.Clone(); halfWidths = (float[])crossSectionHalfWidths.Clone();
            SeatPadFraction = seatPadFraction; LegExtension = legExtension; FootForwardFraction = footForwardFraction;
            BootClearanceFraction = bootClearanceFraction; SoleDropFraction = soleDropFraction; KneeHintDirection = kneeHintDirection; RiseAhead = riseAhead;
        }

        // The spine bone under the seat.
        public string AnchorBoneName { get; }
        // The top of the coat under the seat, in that bone's own local frame. The point rides rigidly on the bone, so it
        // stays on the skin through a stride, a lunge or a rearing swing. Only this position is taken from the bone: the
        // rider's own orientation never inherits its roll or pitch.
        public PoseVector3 SeatTopInAnchorBone { get; }
        // The mount's own up and forward as that bone holds them when the mount stands at rest. From the bone's current
        // orientation they give the tilt of the back under the seat. Only the rider's legs follow that tilt, so they stay on
        // the coat when the mount pitches into a stride or rears into a swing; the rider's hips and torso stay upright.
        public PoseVector3 UpInAnchorBone { get; }
        public PoseVector3 ForwardInAnchorBone { get; }
        // Where the rider is for the rules (position, reach, line of sight), on the mount root's own fixed frame. It is
        // never read from an animated bone, so it cannot depend on the frame of mounting or on a pose.
        public PoseVector3 MechanicsSeat { get; }
        // How far above the coat the rider's hip joints rest, as a fraction of the rider's thigh length (the thigh's own thickness).
        public float SeatPadFraction { get; }
        // Hip-to-foot distance as a fraction of the whole leg; below one, so the knee keeps a visible bend.
        public float LegExtension { get; }
        public float FootForwardFraction { get; }
        // How far outside the coat the foot bone rests, as a fraction of the whole leg (the boot's own thickness).
        public float BootClearanceFraction { get; }
        // How far the drawn boot reaches below the foot bone, as a fraction of the rider's hip width (a dwarf's broad boot on a
        // short leg, a human's on a long one). The coat is read at the sole: high on the back, where it still slopes outward, a
        // foot placed beside the coat at the ankle's own height has its sole inside it.
        public float SoleDropFraction { get; }
        // Outward (X, away from the mount's centre line), up and forward, in leg lengths from the hip.
        public PoseVector3 KneeHintDirection { get; }
        // How steeply the coat climbs ahead of the seat, where the toes of short legs are: height per length.
        public float RiseAhead { get; }
        public int CrossSectionSampleCount => depths.Length;
        public float DeepestSample => depths[depths.Length - 1];

        // The back's half width at a depth below its top. It never narrows again below the widest sample, so a leg
        // longer than the flank hangs straight down beside the belly instead of curling under it.
        public float HalfWidthAt(float depthBelowTop)
        {
            if (float.IsNaN(depthBelowTop) || depthBelowTop <= 0f) return halfWidths[0];
            var widest = halfWidths[0];
            for (var index = 1; index < depths.Length; index++)
            {
                var previous = widest;
                widest = Math.Max(widest, halfWidths[index]);
                if (depthBelowTop <= depths[index])
                    return previous + (widest - previous) * ((depthBelowTop - depths[index - 1]) / (depths[index] - depths[index - 1]));
            }
            return widest;
        }

        private static bool Bounded(float value, float minimum, float maximum) =>
            !float.IsNaN(value) && value >= minimum && value <= maximum;
    }

    // Pure geometry in the mount root's local frame. Rider lengths arrive already divided by the mount's current scale,
    // which is the only place size enters: a grown mount is a wider back under the same legs.
    public static class BarebackSeatSolver
    {
        private const int SearchSteps = 96;

        // Where the midpoint between the rider's hip joints rests: over the seat's top, one thigh thickness above the coat.
        public static PoseVector3 HipCentre(BarebackSeatProfile profile, PoseVector3 backTop, float thighLength)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            RequireLength(thighLength);
            if (!backTop.IsFinite) throw new ArgumentException("The back's top must be finite.");
            return new PoseVector3(backTop.X, backTop.Y + profile.SeatPadFraction * thighLength, backTop.Z);
        }

        // A standing rider's hip joints are about this many leg lengths (thigh plus shin) above its root: the ankle and
        // sole add the rest. Bone lengths do not change with a pose, so the anchor never depends on an animation frame.
        public const float StandingHipHeightPerLegLength = 1.08f;

        // The mechanics anchor (the rider's root): under the declared seat by the rider's own standing hip height, so the
        // unposed body already stands at the height the seated body is drawn at.
        public static PoseVector3 MechanicsAnchor(BarebackSeatProfile profile, float thighLength, float legLength)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            RequireLength(thighLength);
            RequireLength(legLength);
            return new PoseVector3(profile.MechanicsSeat.X,
                profile.MechanicsSeat.Y + profile.SeatPadFraction * thighLength - StandingHipHeightPerLegLength * legLength,
                profile.MechanicsSeat.Z);
        }

        // The foot bone's place for one leg: on the coat (plus the boot's thickness), on the hip's own side, at the leg's
        // bent length from the hip. side is +1 for the mount's right (+X) and -1 for its left.
        public static PoseVector3 FootTarget(BarebackSeatProfile profile, PoseVector3 backTop, PoseVector3 hip, float side, float legLength, float hipWidth)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            RequireLength(legLength); RequireLength(hipWidth);
            if (!backTop.IsFinite || !hip.IsFinite || side != 1f && side != -1f)
                throw new ArgumentException("A bareback leg needs finite joints and a side.");
            var wanted = profile.LegExtension * legLength;
            var clearance = profile.BootClearanceFraction * legLength;
            var sole = profile.SoleDropFraction * hipWidth;
            var forward = hip.Z + profile.FootForwardFraction * legLength;
            var limit = profile.DeepestSample + 2f * legLength + Math.Max(0f, hip.Y - backTop.Y);
            var step = limit / SearchSteps;
            var first = Along(profile, backTop, side, clearance, sole, forward, 0f);
            // With a very short leg the ankle cannot descend to the top of the coat. Start one sole higher
            // if that puts the boot within reach. Keep the old fallback for a wholly unreachable back.
            var atTop = (first - hip).Magnitude;
            var above = atTop >= wanted;
            if (above && (atTop < 0.99f * legLength ||
                (Along(profile, backTop, side, clearance, sole, forward, -sole) - hip).Magnitude > wanted)) return first;
            // Walk down the coat to the first sample at or beyond the bent length, then close in between the two depths.
            var shallow = above ? -sole : 0f;
            for (var index = above ? 0 : 1; index <= SearchSteps; index++)
            {
                var deep = step * index;
                if ((Along(profile, backTop, side, clearance, sole, forward, deep) - hip).Magnitude < wanted) { shallow = deep; continue; }
                for (var pass = 0; pass < 24; pass++)
                {
                    var middle = 0.5f * (shallow + deep);
                    if ((Along(profile, backTop, side, clearance, sole, forward, middle) - hip).Magnitude < wanted) shallow = middle; else deep = middle;
                }
                return Along(profile, backTop, side, clearance, sole, forward, deep);
            }
            return Along(profile, backTop, side, clearance, sole, forward, limit);
        }

        // The back's own frame in the mount root's coordinates, from the spine bone's current up and forward: exactly
        // perpendicular unit axes, right-handed as Unity's (right = up x forward).
        public static void BackFrame(PoseVector3 upNow, PoseVector3 forwardNow, out PoseVector3 right, out PoseVector3 up, out PoseVector3 forward)
        {
            if (!upNow.IsFinite || !forwardNow.IsFinite || upNow.Magnitude < 0.5f || forwardNow.Magnitude < 0.5f)
                throw new ArgumentException("The back's current up and forward must be finite directions.");
            up = upNow.Normalized;
            var along = forwardNow - up * PoseVector3.Dot(forwardNow, up);
            if (along.Magnitude < 0.1f) throw new ArgumentException("The back's up and forward have collapsed onto one line.");
            forward = along.Normalized;
            right = PoseVector3.Cross(up, forward);
        }

        // The same foot, on a back that is tilted: the outline is the profile's, held in the back's own frame, and the hip
        // is wherever the upright rider's hip joint is. The leg's side is the side of the back the hip is on, unless
        // the caller tells it (1 right, -1 left): hips that do not follow the back can both stand on one side of it for a moment.
        public static PoseVector3 FootTarget(BarebackSeatProfile profile, PoseVector3 backTop, PoseVector3 right, PoseVector3 up,
            PoseVector3 forward, PoseVector3 hip, float legLength, float hipWidth, float side = 0f)
        {
            if (!backTop.IsFinite || !hip.IsFinite || !right.IsFinite || !up.IsFinite || !forward.IsFinite)
                throw new ArgumentException("A bareback leg needs finite joints and a finite back frame.");
            var offset = hip - backTop;
            var local = new PoseVector3(PoseVector3.Dot(offset, right), PoseVector3.Dot(offset, up), PoseVector3.Dot(offset, forward));
            var foot = FootTarget(profile, new PoseVector3(0f, 0f, 0f), local, side != 0f ? side : local.X >= 0f ? 1f : -1f, legLength, hipWidth);
            return backTop + right * foot.X + up * foot.Y + forward * foot.Z;
        }

        // The knee's bend on a tilted back: outward on the hip's own side of it, up and forward along it.
        public static PoseVector3 KneeHint(BarebackSeatProfile profile, PoseVector3 backTop, PoseVector3 right, PoseVector3 up,
            PoseVector3 forward, PoseVector3 hip, float legLength, float side = 0f)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            RequireLength(legLength);
            if (side != 0f && side != 1f && side != -1f) throw new ArgumentException("A bareback knee needs a side.");
            if (!backTop.IsFinite || !hip.IsFinite || !right.IsFinite || !up.IsFinite || !forward.IsFinite)
                throw new ArgumentException("A bareback knee needs finite joints and a finite back frame.");
            if (side == 0f) side = PoseVector3.Dot(hip - backTop, right) >= 0f ? 1f : -1f;
            var direction = profile.KneeHintDirection;
            return hip + right * (side * direction.X * legLength) + up * (direction.Y * legLength) + forward * (direction.Z * legLength);
        }

        // The knee bends away from the coat: outward on the leg's own side, up and forward.
        public static PoseVector3 KneeHint(BarebackSeatProfile profile, PoseVector3 hip, float side, float legLength)
        {
            if (profile == null) throw new ArgumentNullException(nameof(profile));
            RequireLength(legLength);
            if (!hip.IsFinite || side != 1f && side != -1f) throw new ArgumentException("A bareback knee needs a finite hip and a side.");
            var direction = profile.KneeHintDirection;
            return new PoseVector3(hip.X + side * direction.X * legLength, hip.Y + direction.Y * legLength, hip.Z + direction.Z * legLength);
        }

        private static PoseVector3 Along(BarebackSeatProfile profile, PoseVector3 backTop, float side, float clearance, float sole, float forward, float depth) =>
            new PoseVector3(backTop.X + side * (profile.HalfWidthAt(depth + sole) + clearance), backTop.Y - depth, forward);

        private static void RequireLength(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value <= 0.0001f || value > 10f)
                throw new ArgumentException("A rider leg length must be positive, finite and bounded.");
        }
    }

    // A reduced rider can remain seated when the companion loses or gains its saddle. Keep the full size
    // of the last saddle while crossing between the two poses. The first frame always takes the actual seat.
    internal struct SaddleTransition
    {
        private bool started;
        public float Size { get; private set; }
        public float Share { get; private set; }

        public void Advance(float worn, bool reduced, float seconds)
        {
            var goal = worn > 0f ? 1f : 0f;
            if (!started || (!reduced && (Share == 0f || Share == 1f))) Share = goal;
            else
            {
                const float duration = 0.25f;
                var step = Math.Max(0f, seconds) / duration;
                Share = goal > Share ? Math.Min(goal, Share + step) : Math.Max(goal, Share - step);
            }
            started = true;
            if (Share == 0f) Size = 0f;
            else if (worn > 0f) Size = SaddleSeat.Ease(Size, worn, seconds);
        }
    }

    // The rider in that saddle. A saddle is made for its rider, so its size and height follow the rider's body and not the animal's: on a
    // large animal it is simply a small saddle on a broad back. The thighs go forward over the flaps, the knees bend and the lower legs
    // hang down beside the saddle, on the coat. All values are in the mount root's frame; rider lengths arrive divided by its scale.
    public static class SaddleSeat
    {
        // Of the horse's saddle: what fits a Medium and a Small rider, in world units.
        public const float MediumScale = 0.90f, SmallScale = 0.55f;
        // How far the seat's dip stands above the back, and the hip joints above the dip and behind it, clear of the pommel.
        public const float LiftPerScale = 0.30f, HipPadPerThigh = 0.30f, HipsBehindPerScale = 0.06f;
        // The Riding Dog: its riders keep their own declared seat, close above the coat, so the saddle lies low. Its place is measured
        // on the stored pose, its directions in the three idle clips, which agree.
        public const string RidingDogAnchor = "UpperTorso";
        public const float RidingDogScale = 0.50f, RidingDogLiftPerScale = 0.05f;
        public static readonly PoseVector3 RidingDogSeatTop = new PoseVector3(-4.3727f, -10.6146f, 1.0435f),
            RidingDogUp = new PoseVector3(-0.0855f, -0.9963f, 0f), RidingDogForward = new PoseVector3(-0.9963f, 0.0855f, 0f);
        // The Riding Dog's saddle grows with the Dog, its rider does not: on a Dog drawn half as large again a Halfling's legs, spread as usual, ended inside the flaps
        // (cav08-plan-small-enlarged-01). This is how high leather or coat stands so far beside the middle, over the length of a boot: measured on the installed model with its
        // saddle, through its own clips. The profile gives the frame of the back it is told in, and carries the same outline.
        private static readonly float[] LeatherBeside = { 0f, 0.06f, 0.10f, 0.16f, 0.20f, 0.24f, 0.28f, 0.40f }, LeatherHeight = { 0.09f, 0.07f, 0.03f, 0.01f, -0.03f, -0.08f, -0.15f, -0.33f };
        public static readonly BarebackSeatProfile RidingDogSaddled = new BarebackSeatProfile(RidingDogAnchor, RidingDogSeatTop, RidingDogUp, RidingDogForward,
            new PoseVector3(0f, 0.89f, 0.12f), new[] { 0f, 0.03f, 0.06f, 0.10f, 0.16f, 0.20f, 0.30f, 0.40f, 0.50f, 0.70f },
            new[] { 0.17f, 0.20f, 0.224f, 0.251f, 0.287f, 0.313f, 0.38f, 0.447f, 0.513f, 0.647f }, 0.18f, 0.97f, 0.05f, 0.05f, 0.65f, new PoseVector3(1f, 0.30f, 0.55f), 0.20f, 100f);
        // From the ankle to the inner side and to the sole of a Small body's boot, its toes along the back, in metres. A boot is as large as the body, whatever the hip joints do.
        private const float BootInner = 0.03f, BootSole = 0.075f;
        // For each 1.0 of growth a boot under the leather comes up by so much, and moves out by so much, in the Dog's own measure; and no leg is spread wider than this share of its length.
        private const float OutgrownRise = 0.75f, OutgrownOut = 0.10f, WidestSpread = 0.80f, StretchedLeg = 0.99f, TurnFrom = 0.15f, TurnOver = 0.15f;
        // GrownMountSeat.OrdinaryBand, written down again: many save and protocol tests compile this file without that one, and SaddleFitTests holds the two together.
        public const float OrdinaryBand = 0.005f;
        // The game draws a body 1/0.66 times as large for each size category, and its nine sizes lie eight steps apart (UnitEntityView.GetSizeScale). So no two bodies can change
        // their proportion by more than this, whatever spells they carry; a larger number is a broken scale. The boot is bounded at every proportion up to here.
        public static readonly float LargestProportion = (float)Math.Pow(1.0 / 0.66, 8);
        private static readonly float TwoSizes = (float)Math.Pow(1.0 / 0.66, 2), FourSizes = (float)Math.Pow(1.0 / 0.66, 4);
        // The Riding Dog twists its back up to 25 degrees to either side when it looks about on the alert, and the saddle goes with it. Feet that kept to the Dog's root came to lie in
        // its shoulder (left boot 0.337 of its points covered, run 52913095104). And each foot hung from its own hip joint: those come together and sway in the rider's idle clips, and the
        // feet went into the flaps with them. So on this mount the feet belong to the seat, which does neither: as far beside its middle as legs with their joints apart reach, and turned
        // with the back. BesideSeat is that place as a multiple of the profile's own distance from the hip joint; WidestLeg the share of the leg that may point sideways.
        private const float BesideSeat = 1.25f, WidestLeg = 0.90f, MostTurn = 40f, LevelFrom = 0.25f, LevelFull = 0.50f;
        // How far the back is turned from the animal's own direction, in degrees about its upright axis, to its right positive. A back that stands on end has no such direction.
        public static float TurnOfBack(PoseVector3 forward)
        {
            if (!forward.IsFinite) throw new ArgumentException("The turn of a back needs a finite direction.");
            var level = (float)Math.Sqrt(forward.X * forward.X + forward.Z * forward.Z); if (level <= LevelFrom) return 0f;
            var turn = (float)(Math.Atan2(forward.X, forward.Z) * 180.0 / Math.PI);
            return Math.Max(-MostTurn, Math.Min(MostTurn, turn)) * Math.Min(1f, (level - LevelFrom) / (LevelFull - LevelFrom));
        }

        public static PoseVector3 Turned(PoseVector3 offset, float degrees)
        {
            var turn = degrees * Math.PI / 180.0; float sine = (float)Math.Sin(turn), cosine = (float)Math.Cos(turn);
            return new PoseVector3(offset.X * cosine + offset.Z * sine, offset.Y, offset.Z * cosine - offset.X * sine);
        }

        // The ankle of a rider on the Riding Dog, in the root's own measure: usual is the profile's place from the hip joint, seat the drawn pelvis. The leg is never straighter than in
        // that usual place: where the hips lean away from a foot, the foot comes up.
        public static PoseVector3 FootFromSeat(PoseVector3 usual, PoseVector3 hip, PoseVector3 seat, float turn)
        {
            if (!usual.IsFinite || !hip.IsFinite || !seat.IsFinite || float.IsNaN(turn) || Math.Abs(turn) > MostTurn || !(usual.Magnitude > 0.0001f))
                throw new ArgumentException("A foot beside the seat needs finite places and a turn in its bounds.");
            var way = seat + Turned(new PoseVector3(usual.X * BesideSeat, usual.Y, usual.Z), turn) - hip;
            float reach = usual.Magnitude, flat = (float)Math.Sqrt(way.X * way.X + way.Z * way.Z), wide = Math.Min(flat, WidestLeg * reach), share = flat > 0.0001f ? wide / flat : 1f;
            return hip + new PoseVector3(way.X * share, Math.Max(way.Y, -(float)Math.Sqrt(reach * reach - wide * wide)), way.Z * share);
        }

        public static bool IsOutgrown(float growth) => growth - 1f - OrdinaryBand > 0f;
        // How far a boot is turned to lie along the leather: not before it has come up.
        public static float OutgrownTurn(float growth) => Math.Max(0f, Math.Min(1f, (growth - 1f - OrdinaryBand - TurnFrom) / TurnOver));

        // The foot of a rider whom the Dog has outgrown (growth: how much larger than usual the Dog is drawn for this rider). It stays on the Dog where it rests at the edge of the ordinary
        // size, and from there it only rises, a little outward, until it stands on the leather measured there. So a boot that is to be seen cannot sink into anything the Dog does under it.
        // Only when the leg cannot be spread as wide any more does the foot come nearer to the hip, standing on the leather. The knee is never straighter than at the ordinary size: near
        // straight it would jump. The leg's length is in the Dog's own measure, like all places here.
        // The leather is measured over the length of an ordinary boot, with the pommel and cantle in it. A rider far too small for the Dog sits down between those, lower than that edge, and
        // lifting the boot onto it would point the legs at the sky. So from two sizes too small on (one body reduced, the other grown: until there it has not begun) the foot passes over,
        // until four sizes, to its usual place under
        // the hip, whatever the leather does there. The leg then hangs as in the ordinary pose and moves with the hips alone, so that no tilt of the back can throw it; the leather may hide it.
        // hanging: that usual place under the hip joint, where the foot itself is told from the seat (FootFromSeat).
        public static PoseVector3 OnLeather(PoseVector3 foot, PoseVector3 hip, PoseVector3 backTop, PoseVector3 right, PoseVector3 up, PoseVector3 forward, float side, float legLength, float growth, PoseVector3? hanging = null)
        {
            var under = hanging ?? foot;
            if (!foot.IsFinite || !under.IsFinite || !hip.IsFinite || !backTop.IsFinite || !right.IsFinite || !up.IsFinite || !forward.IsFinite || side != 1f && side != -1f || !(legLength > 0f) || legLength > 100f || !(growth > 0.1f) || growth > LargestProportion)
                throw new ArgumentException("A boot on the leather needs finite places, a finite back frame, a side, a leg and a proportion.");
            if (!IsOutgrown(growth)) return foot;
            var over = growth - 1f - OrdinaryBand; var larger = growth / (1f + OrdinaryBand); var seat = new PoseVector3(0f, RidingDogScale * RidingDogLiftPerScale, 0.01f);
            var rest = seat + (OnBack(foot, backTop, right, up, forward, side) - seat) * larger; var from = OnBack(hip, backTop, right, up, forward, side);
            float beside = rest.X - from.X, ahead = rest.Z - from.Z, spread = (float)Math.Sqrt(beside * beside + ahead * ahead), reach = (float)Math.Sqrt(spread * spread + (from.Y - rest.Y) * (from.Y - rest.Y)) / larger;
            beside += OutgrownOut * over; var wide = (float)Math.Sqrt(beside * beside + ahead * ahead); var keep = wide > 0.0001f ? Math.Min(1f, Spread(wide, spread / larger, legLength, reach, growth) / wide) : 1f;
            float x = from.X + beside * keep, z = from.Z + ahead * keep; var stand = LeatherAt(x - BootInner / growth) + BootSole / growth;
            var y = Math.Max(rest.Y + Math.Min(Math.Max(0f, stand - rest.Y), OutgrownRise * over), from.Y - Below(reach, wide * keep, growth));
            // Too far for the leg: nearer along the same line, as the solver would draw it. Shortening the height alone would throw the foot as the leg comes to lie level.
            // Never quite straight: of a leg at 0.999 of its length the next small step threw the knee 64 mm (outside review of KI11B).
            var place = new PoseVector3(x, y, z); float most = StretchedLeg * legLength, far = (place - from).Magnitude; if (far > most) place = from + (place - from) * (most / far);
            var passed = Hanging(growth);
            if (passed > 0f) place += (OnBack(under, backTop, right, up, forward, side) - place) * passed;
            return backTop + right * (place.X * side) + up * place.Y + forward * place.Z;
        }

        // How far the foot has passed over to that usual place under the hip: 0 until two sizes, 1 from four on. It comes to rest there gently: the first step of a change of size is the
        // longest, and one that begins at four sizes would else throw a knee that hangs still into a back that is turned (outside review of KI11B).
        private static float Hanging(float growth)
        {
            var way = PastTwoSizes(growth);
            return way * (2f - way);
        }
        private static float PastTwoSizes(float growth) => Math.Max(0f, Math.Min(1f, (growth - TwoSizes * (1f + OrdinaryBand)) / (FourSizes - TwoSizes * (1f + OrdinaryBand))));
        // How wide the foot may stand that the grown Dog would spread to wide; first is the width at the ordinary size. At most the widest spread, and it comes to that gently: growing fast
        // and stopping at once, the foot went 76 mm in one step on a back that turned as well. And from one size to two it comes to keep a little nearer than the leg reaches, for a foot
        // as far out as that lies at the height of the hip, and the next small step dropped it by 70 mm.
        private static float Spread(float wide, float first, float legLength, float reach, float growth)
        {
            var most = Math.Max(WidestSpread * legLength, first); if (NearerThanReach * reach < most) most += (NearerThanReach * reach - most) * PastOneSize(growth);
            var room = most - first; if (room <= 0.0001f) return Math.Min(wide, most);
            var way = (wide - first) / room; if (way <= 1f - SpreadEase) return wide; if (way >= 1f + SpreadEase) return most;
            var past = way - 1f + SpreadEase; return first + room * (way - past * past / (4f * SpreadEase));
        }
        // 0 up to one size apart, 1 from two sizes on.
        private static float PastOneSize(float growth) { const float one = OneSize * (1f + OrdinaryBand); return Math.Max(0f, Math.Min(1f, (growth - one) / (TwoSizes - one))); }
        // How far under the hip a leg of that reach puts the foot that stands so wide. Of a leg that lies nearly level the foot falls far as it comes a little nearer: that height is a
        // root, and steep at its beginning. So up to SoftDrop of the reach it begins with a slope instead and passes into the root without a kink (outside reviews of KI11B: in a change of
        // size a foot went up to 82 mm in one step, and 89 mm on a back that turned as well). Nothing of it where the two are one size apart, all of it from two sizes on.
        private static float Below(float reach, float wide, float growth)
        {
            var square = Math.Max(0f, reach * reach - wide * wide);
            var soft = SoftDrop * reach * PastOneSize(growth); if (square >= soft * soft) return (float)Math.Sqrt(square);
            var share = square / (soft * soft); return 0.5f * soft * share * (3f - share);
        }
        private const float OneSize = 1f / 0.66f, SoftDrop = 0.8f, NearerThanReach = 0.97f, SpreadEase = 0.6f;
        // By how much a leg turns with the back. One that hangs from the hip does not: a back that dips and rolls turns to and fro with that, and the leg would swing under a still hip.
        public static float LegTurn(float growth, float turn) => turn * (1f - Hanging(growth));

        // A place in the frame of the back, its first axis toward the leg's own side.
        private static PoseVector3 OnBack(PoseVector3 place, PoseVector3 backTop, PoseVector3 right, PoseVector3 up, PoseVector3 forward, float side)
        {
            var offset = place - backTop; return new PoseVector3(PoseVector3.Dot(offset, right) * side, PoseVector3.Dot(offset, up), PoseVector3.Dot(offset, forward));
        }

        private static float LeatherAt(float beside)
        {
            beside = Math.Max(0f, beside); var last = LeatherBeside.Length - 1; var at = 1; while (at < last && beside > LeatherBeside[at]) at++;
            return LeatherHeight[at - 1] + (LeatherHeight[at] - LeatherHeight[at - 1]) * (beside - LeatherBeside[at - 1]) / (LeatherBeside[at] - LeatherBeside[at - 1]);
        }
        private const float Degrees = (float)(Math.PI / 180.0), ThighOut = 30f, ThighDown = 35f, ShinBack = 12f, ShinClearance = 0.30f, SoleClearance = 0.05f, ToeAhead = 0.60f, SoleFlat = 31f, WidestToes = 35f;
        // Hip height over the back as a share of what the bent leg reaches down, from the rider's lengths and its saddle alone. Measured in the game: every
        // human, elf, half-elf, half-orc, aasimar and tiefling 0.54 to 0.59; Gnome 0.63, Halfling 0.78 to 0.82, dwarf 0.83 to 0.90. The first group hangs
        // its legs beside the back, the second lifts its knees until it stands on the coat with its shins at most so far out, and draws its feet back:
        // under upright shins its toes lay 12 cm in the Bear's shoulders as they rose in a claw swing.
        private const float LongLegReach = 0.595f, ShortLegReach = 0.625f, ShortShinOut = 8f, ShortShinBack = 32f;
        private const int WidestShin = 75;

        // The measured outline is the coat's at the seat. Ahead of it the Boar's back climbs to its crest, a fifth of the way forward, and the toes of
        // short legs are there, for their feet end on top of it. A longer leg hangs beside the back and needs no more room: seen in the game. The Bear's back
        // stays level (coat heights 0 to 0.4 ahead of the seat and 0.15 beside it, on the idle models), but its shoulders come up when it swings a claw.
        // Every back carries its own measured value.
        public static float RiseAhead(BarebackSeatProfile back) => back.RiseAhead;

        public static float WorldScale(bool smallRider) => smallRider ? SmallScale : MediumScale;

        public static PoseVector3 HipCentre(PoseVector3 backTop, PoseVector3 up, PoseVector3 forward, float saddleScale, float thighLength) =>
            backTop + up * (LiftPerScale * saddleScale) - forward * (HipsBehindPerScale * saddleScale) + new PoseVector3(0f, HipPadPerThigh * thighLength, 0f);

        // Knee and foot of one leg, on its own side of the back: 1 for the hip joint that lies to the right of the other, -1 for the left one. Told by the joint's
        // place over the back instead, a back rolled by 40 degrees sent both legs of a Gnome to one side. The thigh lies forward over the flap and the shin swings outward only as
        // far as the coat needs. A leg so short that its boot would end in the top of the back has its knee higher, at most level with the hip, and stands on the coat:
        // swinging out instead would be the split legs again. How high the knees are depends on the rider's own lengths and saddle on a level back, never on the moment:
        // with the hip's present height in it, a rolling back drove the two knees of a Gnome in opposite directions.
        public static void Leg(BarebackSeatProfile back, PoseVector3 backTop, PoseVector3 right, PoseVector3 up, PoseVector3 forward,
            PoseVector3 hip, float side, float saddleScale, float thighLength, float shinLength, float hipWidth, out PoseVector3 knee, out PoseVector3 foot) =>
            Leg(back, backTop, right, up, forward, hip, side, saddleScale, thighLength, shinLength, hipWidth, 1f, saddleScale, out knee, out foot);

        internal static void Leg(BarebackSeatProfile back, PoseVector3 backTop, PoseVector3 right, PoseVector3 up, PoseVector3 forward,
            PoseVector3 hip, float side, float saddleScale, float thighLength, float shinLength, float hipWidth,
            float riderGrowth, float fittedSaddleScale, out PoseVector3 knee, out PoseVector3 foot, float saddleShare = 1f)
        {
            if (back == null) throw new ArgumentNullException(nameof(back));
            if (!backTop.IsFinite || !hip.IsFinite || !right.IsFinite || !up.IsFinite || !forward.IsFinite || !(thighLength > 0.0001f) || !(shinLength > 0.0001f) || thighLength > 10f || shinLength > 10f || !(hipWidth >= 0f) || hipWidth > 10f || !(saddleScale > 0f) || saddleScale > 10f)
                throw new ArgumentException("A saddle leg needs finite joints, a finite back frame and bounded lengths.");
            if (!(riderGrowth > 0f) || float.IsInfinity(riderGrowth)) throw new ArgumentOutOfRangeException(nameof(riderGrowth));
            if (!(fittedSaddleScale > 0f) || fittedSaddleScale > 10f) throw new ArgumentOutOfRangeException(nameof(fittedSaddleScale));
            if (side != 1f && side != -1f) throw new ArgumentException("A saddle leg needs a side.");
            // The given hip follows the transition. Solve each endpoint at its own hip height on this frame's back.
            var shift = new PoseVector3();
            if (saddleShare < 1f)
            {
                shift = HipCentre(backTop, up, forward, saddleScale, thighLength) - BarebackSeatSolver.HipCentre(back, backTop, thighLength);
                hip += shift * (1f - saddleShare);
            }
            var offset = hip - backTop;
            float x = PoseVector3.Dot(offset, right), y = PoseVector3.Dot(offset, up), z = PoseVector3.Dot(offset, forward);
            // Use the saddle fitted to the original body to classify the legs. The drawn saddle changes size
            // between fittings and would turn a Gnome into a long-legged rider mid-stride. Use its live height below.
            var reach = (LiftPerScale * fittedSaddleScale * riderGrowth + HipPadPerThigh * thighLength) / (thighLength * Sin(ThighDown) + shinLength);
            var onTop = Math.Max(0f, Math.Min(1f, (reach - LongLegReach) / (ShortLegReach - LongLegReach)));
            float shinBack = ShinBack + (ShortShinBack - ShinBack) * onTop, down = ThighDown, rise = RiseAhead(back) * onTop;
            float kx = 0f, ky = 0f, kz = 0f, fx = 0f, fy = 0f, fz = 0f;
            Func<float, bool> place = angle =>
            {
                kx = x + side * thighLength * Sin(ThighOut) * Cos(down); ky = y - thighLength * Sin(down); kz = z + thighLength * Cos(ThighOut) * Cos(down);
                fx = kx + side * shinLength * Sin(angle) * Cos(shinBack); fy = ky - shinLength * Cos(angle) * Cos(shinBack); fz = kz - shinLength * Sin(shinBack);
                return Clear(back, fx, fy, side, ShinClearance * shinLength) && Clear(back, 0.5f * (kx + fx), 0.5f * (ky + fy), side, ShinClearance * shinLength) &&
                    Clear(back, fx, fy - back.SoleDropFraction * hipWidth - rise * Math.Max(0f, fz + ToeAhead * shinLength), side, SoleClearance * shinLength);
            };
            if (onTop > 0f)
            {
                // The lowest thigh with which this rider's boot clears a level back.
                float px = x, py = y, pz = z, level = 0f, steep = ThighDown;
                x = side * 0.5f * hipWidth; y = LiftPerScale * saddleScale + HipPadPerThigh * thighLength; z = -HipsBehindPerScale * saddleScale;
                if (!place(ShortShinOut)) for (var step = 0; step < 10; step++) { down = 0.5f * (level + steep); if (place(ShortShinOut)) level = down; else steep = down; }
                else level = ThighDown;
                x = px; y = py; z = pz; down = ThighDown + onTop * (level - ThighDown);
            }
            var least = 0;
            while (!place(least) && least < WidestShin) least++;
            if (least > 0 && least < WidestShin)
            {
                // Between the two whole degrees, so a breathing back moves the boot smoothly.
                float low = least - 1, high = least;
                for (var step = 0; step < 5; step++) { var middle = 0.5f * (low + high); if (place(middle)) high = middle; else low = middle; }
                place(high);
            }
            knee = backTop + right * kx + up * ky + forward * kz;
            foot = backTop + right * fx + up * fy + forward * fz;
            if (saddleShare < 1f)
            {
                var bareHip = hip - shift;
                var leg = thighLength + shinLength;
                var target = BarebackSeatSolver.FootTarget(back, backTop, right, up, forward, bareHip, leg, hipWidth);
                var hint = BarebackSeatSolver.KneeHint(back, backTop, right, up, forward, bareHip, leg);
                // Let the boot clear the convex flank between the two contact points.
                var lift = 4f * saddleShare * (1f - saddleShare) * back.BootClearanceFraction * leg;
                foot = target + (foot - target) * saddleShare + up * lift;
                knee = hint + (knee - hint) * saddleShare;
            }
        }

        // Where a boot points in the saddle: its own heading, never inward and at most so far outward, its sole along the back. The game's animations are made for
        // a standing body: in a sword stroke the heel lifts, and the toes went 12 cm into the Bear. On every playable body of the game the line from the
        // ankle to the toe joint drops by 30 to 32 degrees when the foot stands flat. All directions are in one frame; the result has length one.
        // The way there has two turns, so that a flat sole stays flat: first the lifted heel comes down with the heading kept (toes to level), then the boot
        // turns about the back's upright by so many degrees, toward the right (level to the result). One direct turn left a sole 11 degrees askew.
        public static PoseVector3 ToesAlong(PoseVector3 toes, PoseVector3 right, PoseVector3 up, PoseVector3 forward, float side, out PoseVector3 level, out float turn)
        {
            if (!toes.IsFinite || !right.IsFinite || !up.IsFinite || !forward.IsFinite || side != 1f && side != -1f) throw new ArgumentException("A boot needs a finite direction, a finite back frame and a side.");
            float outward = PoseVector3.Dot(toes, right) * side, ahead = PoseVector3.Dot(toes, forward), flat = (float)Math.Sqrt(outward * outward + ahead * ahead), length = toes.Magnitude;
            var heading = flat > 0.0001f * length ? (float)(Math.Atan2(outward, ahead) / Degrees) : 0f;
            // Toes lifted past straight down point back under the foot, but the boot still faces ahead: read the other way it would be rolled over onto its instep.
            if (flat < 0.5f * length && PoseVector3.Dot(toes, up) < 0f && Math.Abs(heading) > 90f) heading += heading > 0f ? -180f : 180f;
            // From sideways to straight back the turn fades out again, and so it does when the toes point nearly straight down and have hardly a heading: no jump anywhere.
            var turned = heading <= 0f ? 0f : heading <= 90f ? Math.Min(WidestToes, heading) : WidestToes * (180f - heading) / 90f;
            turned *= Math.Min(1f, length > 0f ? flat / (0.25f * length) : 0f);
            turn = (turned - heading) * side;
            level = right * (side * Sin(heading) * Cos(SoleFlat)) + forward * (Cos(heading) * Cos(SoleFlat)) - up * Sin(SoleFlat);
            return right * (side * Sin(turned) * Cos(SoleFlat)) + forward * (Cos(turned) * Cos(SoleFlat)) - up * Sin(SoleFlat);
        }

        // The saddle size the rider sits by. An animal that changes its size gets another saddle within half a second, in one frame and while it is still growing; the rider
        // moves over to it at this pace, faster than any animal grows. At once, a human's feet went 34 cm in one frame and a Gnome's 18. A first saddle, and none, count at once.
        public const float ChangePerSecond = 0.5f;
        public static float Ease(float seated, float worn, float seconds)
        {
            if (!(seated > 0f) || !(worn > 0f)) return worn;
            var most = ChangePerSecond * Math.Max(0f, seconds);
            return Math.Abs(worn - seated) <= most ? worn : seated + Math.Sign(worn - seated) * most;
        }

        private static bool Clear(BarebackSeatProfile back, float x, float y, float side, float clearance) =>
            y > 0f || x * side >= back.HalfWidthAt(-y) + clearance;
        private static float Sin(float degrees) => (float)Math.Sin(degrees * Degrees);
        private static float Cos(float degrees) => (float)Math.Cos(degrees * Degrees);
    }

    public static class MountedRiderPoseProfiles
    {
        public static readonly PoseVector3 MediumHumanoidOnMammothMountRootPositionOffset =
            new PoseVector3(0f, 0f, 0f);
        // Where the Mammoth's Spine rests, in the mount root's own frame: the middle of 82 of 90 recorded mountings, which lie within 0.05 in
        // height and 0.01 across and along. In five others the bone was swinging as the rider mounted, and the seat stayed up to 0.17 ahead for the whole ride.
        public static readonly PoseVector3 MammothRestingSeat = new PoseVector3(0f, 1.054f, -0.15f);
        // The scale at which the companion Mammoth is drawn while it is Large (the Horse's is 1): the size its seat was measured at.
        public const float MammothOrdinaryScale = 1.5152f;
        // Where the anchor bones of the Horse (Chest) and the Riding Dog (UpperTorso) rest, likewise. The declared Small seats are built on these
        // numbers, and the rider's place for the rules is taken from them. Of 149 recorded mountings of a Medium rider on the Horse 109 lie within 1 cm along
        // the back of each other, at 1.504 and 0.472; the others were made while the back swung, up to 0.34 behind.
        public const float HorseChestHeight = 1.505f, HorseChestForward = 0.468f, RidingDogTorsoHeight = 0.77f, RidingDogTorsoForward = 0.08f;
        // Surface under the fixed Small seats at the measured forward points in MountedRiderProfileCatalog.
        public const float SmallHorseSurface = 1.82f;
        public const float RidingDogSurface = 0.89f + SaddleSeat.RidingDogScale * SaddleSeat.RidingDogLiftPerScale;
        public static readonly PoseVector3 HorseRestingSeat = new PoseVector3(0f, HorseChestHeight, HorseChestForward);
        public static readonly PoseVector3 RidingDogRestingSeat = new PoseVector3(0f, RidingDogTorsoHeight, RidingDogTorsoForward);

        // Visual mount-root basis only. Preview.3 measured pelvis X=-0.1892,
        // Chest X=0, and anatomical rider-right aligned with positive root X. Measured on a right-handed rider: a left-handed one
        // stands mirrored, 0.17 to the other side, so the pose adapter mirrors this correction for it.
        public const float HorseSeatLoweringMetres = 0.16f;
        public const float HorseSeatCenteringRightMetres = 0.19f;
        public static readonly PoseVector3 MediumHumanoidOnHorseMountRootPositionOffset =
            new PoseVector3(0f, -0.08f, 0f);

        public static readonly PoseVector3 HorseAnimatedSeatCorrection =
            new PoseVector3(HorseSeatCenteringRightMetres, -HorseSeatLoweringMetres, -0.18f);

        // Bear and Boar: docs/BEAR-BOAR-MOUNTS.md and docs/BEAR-BOAR-SEATS.json. Measured on the installed 2.1.7b companion
        // models (BearMedium, Boar) through their own idle, walk, run and attack clips. Both models are stored at their
        // Medium size; the game multiplies the whole view by 1/0.66 per size category, which these mount-local values follow.
        // Bear: seat on Spine1_M, just behind the shoulders, where the back is flat from hips to shoulders (top 1.17).
        public const string BearBlueprintGuid = "a207eff7953731b44acf1a3fa4354c2d";
        public const string BoarBlueprintGuid = "3eb6ad60c8b9fe34fafa32e1f429ff5b";
        // The outline is the widest the coat is, over the stretch of back the legs lie on, through the idle, walk and run.
        // Its flank swells to one side as the spine sways, most in the alert stance and while casting: the leg is bent and set wider
        // than on the Boar, so that calf and boot stay near the coat's surface through its idle, alert, walk, run and attack clips, not only in one frame.
        public static readonly BarebackSeatProfile BearBack = new BarebackSeatProfile("Spine1_M",
            new PoseVector3(-0.0825f, -0.4897f, 0.0135f), new PoseVector3(0.0647f, -0.9978f, 0.0117f), new PoseVector3(-0.9956f, -0.0637f, 0.0688f),
            new PoseVector3(0f, 1.17f, 0.10f),
            new[] { 0f, 0.03f, 0.06f, 0.10f, 0.16f, 0.20f, 0.30f, 0.40f, 0.50f, 0.70f },
            new[] { 0f, 0.12f, 0.20f, 0.28f, 0.33f, 0.37f, 0.41f, 0.46f, 0.50f, 0.54f },
            0.18f, 0.93f, 0.05f, 0.08f, 0.65f, new PoseVector3(1f, 0.30f, 0.55f));
        // Boar: seat on MiddleTorso in the dip behind the shoulder crest (top 1.25; the crest rises to 1.39 ahead of it).
        // The model stands behind its own root (its root is under the neck), so the seat is 0.74 behind the root while the
        // rider's rule position stays 0.30 behind it: mounted reach admits a rider at most 0.75 m beyond the pair's radius.
        public static readonly BarebackSeatProfile BoarBack = new BarebackSeatProfile("MiddleTorso",
            new PoseVector3(0.0126f, -0.0977f, -0.3677f), new PoseVector3(0.0423f, -0.0479f, -0.9980f), new PoseVector3(0.0391f, 0.9982f, -0.0463f),
            new PoseVector3(0f, 1.25f, -0.30f),
            new[] { 0f, 0.03f, 0.06f, 0.10f, 0.16f, 0.20f, 0.30f, 0.40f, 0.50f, 0.70f },
            new[] { 0f, 0.11f, 0.11f, 0.23f, 0.30f, 0.34f, 0.41f, 0.44f, 0.47f, 0.48f },
            0.18f, 0.97f, 0.05f, 0.05f, 0.45f, new PoseVector3(1f, 0.30f, 0.55f), 0.20f);
        // The bones a bareback seat poses. The leg targets written here are a placeholder for a 0.8 m leg: every frame's
        // real targets come from BarebackSeatSolver with the rider's own measured legs.
        public static MountedRiderPoseProfile BarebackPose(string id) => new MountedRiderPoseProfile(id, "Pelvis",
            new PoseVector3(0f, 0f, 0f), new PoseVector3(0f, 0f, 0f),
            new MountedRiderLegPoseProfile("L_Up_leg", "L_leg", "L_foot",
                new PoseVector3(-0.45f, -0.50f, 0.10f), new PoseVector3(-0.80f, 0.24f, 0.44f), new PoseVector3(0f, 0f, 0f)),
            new MountedRiderLegPoseProfile("R_Up_leg", "R_leg", "R_foot",
                new PoseVector3(0.45f, -0.50f, 0.10f), new PoseVector3(0.80f, 0.24f, 0.44f), new PoseVector3(0f, 0f, 0f)));
        public static readonly MountedRiderPoseProfile MediumHumanoidOnBear = BarebackPose("medium-humanoid-bear-v1");
        public static readonly MountedRiderPoseProfile MediumHumanoidOnBoar = BarebackPose("medium-humanoid-boar-v1");

        // A rider with short legs (a dwarf) on the Horse and the Mammoth. The two fixed poses below were made for a human: they leave
        // the hips at the rider's own standing height and ask for a foot 0.60 to 0.65 below them. A dwarf's leg is 0.49 to 0.52 long, so
        // it sat a third of a metre lower than a human with both legs straight down inside the animal. Such a rider sits on the
        // animal's measured back instead, as on the Bear and Boar. The draw alone changes: its place for the rules, the profile
        // identity and every longer-legged rider stay as they are. Humans measure 0.84; no Medium body lies between.
        public const float ShortLegMetres = 0.70f;
        public static bool HasShortLegs(float legLength, float riderScale) =>
            legLength > 0f && riderScale > 0.0001f && legLength / riderScale < ShortLegMetres;
        // Measured on the installed 2.1.7b models through idle, walk, run and attack clips (docs/DWARF-SEAT.md). Horse: the dip of its
        // own saddle between pommel and cantle; the point stays within 0.02 of the leather on UpperTorso, while the Chest bone of the
        // other seats lets it drift by 0.06. The hips rest higher than on fur, for leather does not give. The outline is saddle and flank.
        public static readonly BarebackSeatProfile HorseSaddle = new BarebackSeatProfile("UpperTorso",
            new PoseVector3(0f, 0.3517f, -0.1862f), new PoseVector3(0f, 1f, 0.009f), new PoseVector3(0f, 0.009f, -1f),
            new PoseVector3(0f, 1.78f, 0.22f),
            new[] { 0f, 0.03f, 0.06f, 0.10f, 0.16f, 0.20f, 0.30f, 0.40f, 0.50f, 0.70f },
            new[] { 0f, 0.13f, 0.18f, 0.20f, 0.33f, 0.33f, 0.40f, 0.46f, 0.46f, 0.46f },
            0.55f, 0.93f, 0.05f, 0.08f, 0.65f, new PoseVector3(1f, 0.30f, 0.55f));
        // Mammoth: on Spine, just behind the shoulder hump, where every rider sits already.
        public static readonly BarebackSeatProfile MammothBack = new BarebackSeatProfile("Spine",
            new PoseVector3(-0.1563f, -0.7487f, 0f), new PoseVector3(-0.3274f, -0.9449f, 0f), new PoseVector3(-0.9459f, 0.3245f, 0f),
            new PoseVector3(0f, 1.28f, -0.18f),
            new[] { 0f, 0.03f, 0.06f, 0.10f, 0.16f, 0.20f, 0.30f, 0.40f, 0.50f, 0.70f },
            new[] { 0f, 0.18f, 0.20f, 0.26f, 0.33f, 0.37f, 0.42f, 0.44f, 0.48f, 0.54f },
            0.55f, 0.93f, 0.05f, 0.15f, 0.65f, new PoseVector3(1f, 0.30f, 0.55f));

        public static readonly MountedRiderPoseProfile MediumHumanoidOnMammoth = new MountedRiderPoseProfile(
            "medium-humanoid-mammoth-v1",
            "Pelvis",
            new PoseVector3(0f, 0.04f, -0.05f),
            new PoseVector3(8f, 0f, 0f),
            new MountedRiderLegPoseProfile(
                "L_Up_leg",
                "L_leg",
                "L_foot",
                new PoseVector3(-0.32f, -0.50f, 0.10f),
                new PoseVector3(-0.42f, -0.08f, 0.42f),
                new PoseVector3(0f, 0f, 0f)),
            new MountedRiderLegPoseProfile(
                "R_Up_leg",
                "R_leg",
                "R_foot",
                new PoseVector3(0.32f, -0.50f, 0.10f),
                new PoseVector3(0.42f, -0.08f, 0.42f),
                new PoseVector3(0f, 0f, 0f)));

        // Independent native-horse profile. The exact HorseRiding Chest children
        // L_Stirrup/R_Stirrup are 0.6103663 world units apart, but the solver's
        // target is a delta from each thigh rather than an absolute Chest-local
        // coordinate. The narrower lateral deltas therefore account for the
        // rider's existing hip span instead of adding that span to the stirrup
        // span. Phase 3C Candidate C was lowered 0.14 from the human-reviewed
        // dev.23 value but still showed a visible saddle gap. Phase 3D runtime
        // evidence proved that another pelvis-local delta is projected through
        // animation-dependent bone axes: local -0.12 became a diagonal ~0.29
        // world-unit displacement and put the right foot 0.533 from its native
        // stirrup. Keep the accepted Phase 3C procedural pose here. The final
        // Horse-only lowering is an exact -0.08 mount-root-local translation in
        // the profile catalog and applied by SupportedMountedProfiles; Mammoth
        // retains a zero root translation.
        // Candidate A proved stable but left the feet 0.557/0.598 world units
        // above and behind the assigned native stirrups. Candidate B was stable
        // and materially improved the human silhouette but remained slightly
        // high. The final bounded Candidate C lowers the seat another 0.05,
        // narrows the feet/knees by 0.03/0.04, and lowers the feet/knees by
        // 0.04/0.02. Bend values remain Horse-specific and do not reuse the
        // Mammoth pose. Final human visual acceptance remains required.
        public static readonly MountedRiderPoseProfile MediumHumanoidOnHorse = new MountedRiderPoseProfile(
            "medium-humanoid-horse-v1",
            "Pelvis",
            new PoseVector3(0f, -0.17f, -0.02f),
            new PoseVector3(5f, 0f, 0f),
            new MountedRiderLegPoseProfile(
                "L_Up_leg",
                "L_leg",
                "L_foot",
                new PoseVector3(-0.15f, -0.62f, 0.11f),
                new PoseVector3(-0.16f, -0.16f, 0.16f),
                new PoseVector3(0f, 0f, 0f)),
            new MountedRiderLegPoseProfile(
                "R_Up_leg",
                "R_leg",
                "R_foot",
                new PoseVector3(0.15f, -0.62f, 0.11f),
                new PoseVector3(0.16f, -0.16f, 0.16f),
                new PoseVector3(0f, 0f, 0f)));
    }
}
