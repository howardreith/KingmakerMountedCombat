using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    internal sealed class SupportedMountedProfile
    {
        public SupportedMountedProfile(string id, string blueprintGuid, string displayName, string sourceAnchorName,
            PoseVector3 sourceAnchorOffset, PoseVector3 mountRootPositionOffset, PoseVector3 riderEulerOffset,
            MountedRiderPoseProfile riderPoseProfile, bool usesDiagnosticMammothOffsets)
            : this(id, blueprintGuid, displayName, sourceAnchorName, sourceAnchorOffset, mountRootPositionOffset,
                riderEulerOffset, riderPoseProfile, usesDiagnosticMammothOffsets,
                usesDiagnosticMammothOffsets ? new PoseVector3(0f, 0f, 0f) : MountedRiderPoseProfiles.HorseAnimatedSeatCorrection,
                !usesDiagnosticMammothOffsets, null, null) { }

        // A bareback mount (every stock companion but the Mammoth): no saddle sample and no fixed offsets. The mount's measured back
        // and the rider's own live legs give the seat, for a Medium body and for each declared Small rig alike.
        private SupportedMountedProfile(string id, string blueprintGuid, string displayName, MountedRiderPoseProfile riderPoseProfile,
            BarebackSeatProfile bareback, DeclaredSmallRiderBody smallRiderBody)
            : this(id, blueprintGuid, displayName, (bareback ?? throw new ArgumentNullException(nameof(bareback))).AnchorBoneName,
                new PoseVector3(0f, 0f, 0f), new PoseVector3(0f, 0f, 0f), new PoseVector3(0f, 0f, 0f), riderPoseProfile, false,
                new PoseVector3(0f, 0f, 0f), false, smallRiderBody, bareback) { }
        internal static SupportedMountedProfile MediumBareback(string id, string blueprintGuid, string displayName,
            MountedRiderPoseProfile riderPoseProfile) =>
            new SupportedMountedProfile(id, blueprintGuid, displayName, riderPoseProfile,
                MountedRiderProfileCatalog.BarebackSeat(blueprintGuid), null);

        private SupportedMountedProfile(string id, string blueprintGuid, string displayName, string sourceAnchorName,
            PoseVector3 sourceAnchorOffset, PoseVector3 mountRootPositionOffset, PoseVector3 riderEulerOffset,
            MountedRiderPoseProfile riderPoseProfile, bool usesDiagnosticMammothOffsets,
            PoseVector3 animatedSeatCorrection, bool usesAnimatedSaddle, DeclaredSmallRiderBody smallRiderBody, BarebackSeatProfile bareback)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            BlueprintGuid = blueprintGuid ?? throw new ArgumentNullException(nameof(blueprintGuid));
            DisplayName = displayName ?? throw new ArgumentNullException(nameof(displayName));
            SourceAnchorName = sourceAnchorName ?? throw new ArgumentNullException(nameof(sourceAnchorName));
            SourceAnchorOffset = sourceAnchorOffset; MountRootPositionOffset = mountRootPositionOffset;
            RiderEulerOffset = riderEulerOffset;
            RiderPoseProfile = riderPoseProfile ?? throw new ArgumentNullException(nameof(riderPoseProfile));
            UsesDiagnosticMammothOffsets = usesDiagnosticMammothOffsets;
            AnimatedSeatCorrection = animatedSeatCorrection; UsesAnimatedSaddle = usesAnimatedSaddle;
            SmallRiderBody = smallRiderBody; Bareback = bareback;
        }
        public string Id { get; }
        public string BlueprintGuid { get; }
        public string DisplayName { get; }
        public string SourceAnchorName { get; }
        public PoseVector3 SourceAnchorOffset { get; }
        public PoseVector3 MountRootPositionOffset { get; }
        public PoseVector3 RiderEulerOffset { get; }
        public MountedRiderPoseProfile RiderPoseProfile { get; }
        public bool UsesDiagnosticMammothOffsets { get; }
        public PoseVector3 AnimatedSeatCorrection { get; }
        public bool UsesAnimatedSaddle { get; }
        public DeclaredSmallRiderBody SmallRiderBody { get; }
        // Set for the Bear, the Boar and the companions of Domain/StockCompanionMounts. Such a profile has no animated saddle and no Small fixed seat.
        public BarebackSeatProfile Bareback { get; }
        // The Horse's and the Mammoth's measured back for a Medium rider with short legs (MountedRiderPoseProfiles.HasShortLegs). Every
        // other rider keeps the fixed pose. Null for a declared Small seat and for a bareback mount.
        public BarebackSeatProfile ShortLegSeat => SmallRiderBody != null || Bareback != null ? null :
            BlueprintGuid == SupportedMountedProfiles.HorseBlueprintGuid ? MountedRiderPoseProfiles.HorseSaddle :
            BlueprintGuid == SupportedMountedProfiles.MammothBlueprintGuid ? MountedRiderPoseProfiles.MammothBack : null;
        // The rider's place for the rules is fixed under the mount's root, so it takes the back's resting place and not the place the bone has in the
        // frame of mounting: sight and threatened enemies are measured from it for the whole ride. The Mammoth's drawn seat hangs on it as well; the
        // Horse's and the Riding Dog's drawn seats follow their bone. A bareback seat declares its own place.
        // The back a rider is refitted to while the animal is larger than usual (Domain GrownMountSeat). A declared Small seat keeps its own fit and takes
        // only its place for the rules from it, on the Horse. The Riding Dog's place is 0.08 m from its own point and needs nothing.
        public BarebackSeatProfile GrownBack => Bareback != null ? null :
            BlueprintGuid == SupportedMountedProfiles.HorseBlueprintGuid ? MountedRiderPoseProfiles.HorseSaddle :
            BlueprintGuid == SupportedMountedProfiles.MammothBlueprintGuid && SmallRiderBody == null ? MountedRiderPoseProfiles.MammothBack : null;
        // The Riding Dog's back with its saddle, for the legs of a rider it has outgrown. The seat stays the declared one.
        public BarebackSeatProfile OutgrownSaddle => Bareback == null && SmallRiderBody != null && BlueprintGuid == SupportedMountedProfiles.RidingDogBlueprintGuid ? SaddleSeat.RidingDogSaddled : null;
        public float OrdinaryMountScale => BlueprintGuid == SupportedMountedProfiles.MammothBlueprintGuid ? MountedRiderPoseProfiles.MammothOrdinaryScale : 1f;
        public PoseVector3? RestingSeat => Bareback != null ? (PoseVector3?)null :
            BlueprintGuid == SupportedMountedProfiles.HorseBlueprintGuid ? MountedRiderPoseProfiles.HorseRestingSeat :
            BlueprintGuid == SupportedMountedProfiles.RidingDogBlueprintGuid ? MountedRiderPoseProfiles.RidingDogRestingSeat :
            BlueprintGuid == SupportedMountedProfiles.MammothBlueprintGuid && SmallRiderBody == null ? MountedRiderPoseProfiles.MammothRestingSeat : (PoseVector3?)null;
        // MMR-01 (review R1-F12): the Horse seat settles on the rider's own still pose instead of the attachment frame's
        // sample (Domain/AnimatedSaddleCalibration.cs). Other animated-saddle profiles keep the attachment sample.
        public bool SettlesSeatFromIdlePose =>
            BlueprintGuid == SupportedMountedProfiles.HorseBlueprintGuid && Id == "medium-humanoid-horse-v1";

        internal static SupportedMountedProfile FromDeclaredSmall(DeclaredSmallMountedProfile declared)
        {
            if (declared == null) throw new ArgumentNullException(nameof(declared));
            // The anchor identity is native mount geometry. Every rider pose,
            // mechanics-root translation and animated seat correction is an
            // explicit independent Small calibration, supplied by declaration.
            var bareback = MountedRiderProfileCatalog.BarebackSeat(declared.Body.MountBlueprintGuid);
            if (bareback != null)
                return new SupportedMountedProfile(declared.Body.ProfileId, declared.Body.MountBlueprintGuid, declared.MountDisplayName,
                    declared.Pose, bareback, declared.Body);
            return new SupportedMountedProfile(declared.Body.ProfileId, declared.Body.MountBlueprintGuid,
                declared.MountDisplayName, declared.MountAnchorName, new PoseVector3(0f, 0f, 0f), declared.MountRootOffset,
                declared.RiderEulerOffset, declared.Pose, false, declared.AnimatedSeatCorrection, true, declared.Body, null);
        }
    }

    internal static class SupportedMountedProfiles
    {
        internal const string MammothBlueprintGuid = "e7aa96d15a45238438ae4cfb476f6bb9";
        internal const string HorseBlueprintGuid = "4016c7db400ab721ff125aef9e65e202";
        internal const string RidingDogBlueprintGuid = MountedRiderProfileCatalog.RidingDogBlueprintGuid;
        // The stock companions' own pet units (AnimalCompanionUnitBear, AnimalCompanionUnitBoar), read from the installed
        // 2.1.7b data. The exact unit decides: a wild animal, a summon or a lookalike has another blueprint.
        internal const string BearBlueprintGuid = MountedRiderProfileCatalog.BearBlueprintGuid;
        internal const string BoarBlueprintGuid = MountedRiderProfileCatalog.BoarBlueprintGuid;
        internal const string SupportedMountNames = "Horse, Riding Dog, Mammoth, Bear, Boar, Dog, Wolf, Elk, Smilodon, Leopard and Monitor Lizard";
        internal static readonly SupportedMountedProfile Mammoth = new SupportedMountedProfile(
            "medium-humanoid-mammoth-v1", MammothBlueprintGuid, "Mammoth", "Spine", new PoseVector3(0f, 0f, 0f),
            MountedRiderPoseProfiles.MediumHumanoidOnMammothMountRootPositionOffset, new PoseVector3(0f, 0f, 0f),
            MountedRiderPoseProfiles.MediumHumanoidOnMammoth, true);
        internal static readonly SupportedMountedProfile Horse = new SupportedMountedProfile(
            "medium-humanoid-horse-v1", HorseBlueprintGuid, "Horse", "Chest", new PoseVector3(0f, 0f, 0f),
            MountedRiderPoseProfiles.MediumHumanoidOnHorseMountRootPositionOffset, new PoseVector3(0f, 0f, 0f),
            MountedRiderPoseProfiles.MediumHumanoidOnHorse, false);
        internal static readonly SupportedMountedProfile Bear = SupportedMountedProfile.MediumBareback(
            MountedRiderProfileCatalog.MediumBearId, BearBlueprintGuid, "Bear", MountedRiderPoseProfiles.MediumHumanoidOnBear);
        internal static readonly SupportedMountedProfile Boar = SupportedMountedProfile.MediumBareback(
            MountedRiderProfileCatalog.MediumBoarId, BoarBlueprintGuid, "Boar", MountedRiderPoseProfiles.MediumHumanoidOnBoar);
        // The other stock companions, Ekundayo's own wolf among them (Domain/StockCompanionMounts).
        private static readonly SupportedMountedProfile[] companions = StockCompanionMounts.All.Select(mount =>
            SupportedMountedProfile.MediumBareback(mount.MediumProfileId, mount.UnitBlueprintGuid, mount.DisplayName, mount.MediumPose)).ToArray();
        // Mount classification only (names, native controls, lifecycle). A Riding Dog is Medium, so it
        // carries only Small rigs, and each of those has its own declared profile below.
        private static readonly SupportedMountedProfile ridingDogClassification = new SupportedMountedProfile(
            "ridingdog-classification-only", RidingDogBlueprintGuid, "Riding Dog", "UpperTorso", new PoseVector3(0f, 0f, 0f),
            new PoseVector3(0f, 0f, 0f), new PoseVector3(0f, 0f, 0f), MountedRiderPoseProfiles.MediumHumanoidOnHorse, false);
        private static readonly SupportedMountedProfile[] small = MountedRiderProfileCatalog.Small
            .Select(SupportedMountedProfile.FromDeclaredSmall).ToArray();
        private static readonly SupportedMountedProfile[] noSmall = new SupportedMountedProfile[0];
        private static readonly Dictionary<string, SupportedMountedProfile[]> smallByMount = small.GroupBy(profile => profile.BlueprintGuid, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.ToArray(), StringComparer.Ordinal);
        private static readonly SupportedMountedProfile[] privateCalibrationSmall =
            MountedRiderProfileCatalog.PrivateCalibrationSmall.Select(SupportedMountedProfile.FromDeclaredSmall).ToArray();
        private static readonly PrivateSmallCalibrationGate privateCalibrationGate =
            new PrivateSmallCalibrationGate(MountedRiderProfileCatalog.PrivateCalibrationSmall);
        internal static IDisposable AcquirePrivateSmallCalibration(DeclaredSmallMountedProfile declaration,
            UnitEntityData rider, UnitEntityData mount, Func<bool> currentScope)
        {
            if (rider == null || mount == null) throw new ArgumentNullException(rider == null ? nameof(rider) : nameof(mount));
            return privateCalibrationGate.Acquire(declaration, rider.UniqueId, mount.UniqueId, rider, mount, currentScope);
        }
        internal static SupportedMountedProfile ResolveProfileId(string profileId)
        {
            if (profileId == Mammoth.Id) return Mammoth;
            if (profileId == Horse.Id) return Horse;
            if (profileId == Bear.Id) return Bear;
            if (profileId == Boar.Id) return Boar;
            foreach (var companion in companions) if (companion.Id == profileId) return companion;
            var qualified = small.SingleOrDefault(profile => profile.Id == profileId);
            var privateDeclaration = privateCalibrationGate.ResolveProfileId(profileId);
            return qualified ?? (privateDeclaration == null ? null :
                privateCalibrationSmall.Single(profile => profile.Id == privateDeclaration.Body.ProfileId));
        }

        // Mount-only resolution remains for names and exact supported mount
        // blueprint classification. It is not relationship/profile admission.
        internal static SupportedMountedProfile Resolve(UnitEntityData mount) => Resolve(mount?.Blueprint?.AssetGuid);
        internal static SupportedMountedProfile Resolve(string blueprintGuid)
        {
            if (blueprintGuid == MammothBlueprintGuid) return Mammoth;
            if (blueprintGuid == HorseBlueprintGuid) return Horse;
            if (blueprintGuid == RidingDogBlueprintGuid) return ridingDogClassification;
            if (blueprintGuid == BearBlueprintGuid) return Bear;
            if (blueprintGuid == BoarBlueprintGuid) return Boar;
            foreach (var companion in companions) if (companion.BlueprintGuid == blueprintGuid) return companion;
            return null;
        }

        internal static SupportedMountedProfile Resolve(UnitEntityData rider, UnitEntityData mount) =>
            ResolveExplained(rider, mount, out _);

        // One refusal per pair, phrased for the player. Null means supported.
        internal static string DescribeRefusal(UnitEntityData rider, UnitEntityData mount)
        {
            string refusal;
            return mount == null || ResolveExplained(rider, mount, out refusal) != null ? null : refusal;
        }

        private static bool SmallRigDeclared(UnitEntityData rider, UnitEntityData mount)
        {
            SupportedMountedProfile[] declared;
            if (!smallByMount.TryGetValue(mount.Blueprint.AssetGuid, out declared)) return false;
            var observed = NativeSmallRiderBody.CaptureRig(rider, mount);
            return declared.Count(profile => profile.SmallRiderBody.FitsIgnoringSizeGap(observed)) == 1;
        }

        private static SupportedMountedProfile ResolveExplained(UnitEntityData rider, UnitEntityData mount, out string refusal)
        {
            var mountProfile = Resolve(mount);
            refusal = null;
            if (rider?.Descriptor?.State == null || mount?.Descriptor?.State == null)
            { refusal = "The rider or companion is unavailable."; return null; }
            if (mountProfile == null)
            { refusal = (mount.CharacterName ?? "This companion") + " is not a supported mount. Supported mounts: " + SupportedMountNames + "."; return null; }
            if (rider.GetActivePolymorph() != null || mount.GetActivePolymorph() != null ||
                rider.Descriptor.Body?.IsPolymorphed != false || mount.Descriptor.Body?.IsPolymorphed != false)
            { refusal = "A polymorphed rider or mount has no supported seat."; return null; }
            // The effective size categories of the two live units decide, whatever gave the companion its size.
            // Growth is promised only where a seat would follow it (MountedSizePolicy.GrowthWouldSeat). The rider's rig is
            // read only for a refusal, never on the ordinary path.
            if (MountedSizePolicy.Refusal((int)rider.Descriptor.State.Size, (int)mount.Descriptor.State.Size) != null)
                refusal = MountedSizePolicy.Refusal(mountProfile.DisplayName, (int)rider.Descriptor.State.Size, (int)mount.Descriptor.State.Size,
                    MountedSizePolicy.GrowthWouldSeat((int)rider.Descriptor.OriginalSize, (int)rider.Descriptor.State.Size,
                        !ReferenceEquals(mountProfile, ridingDogClassification),
                        rider.Descriptor.OriginalSize == Size.Small && SmallRigDeclared(rider, mount)));
            if (refusal != null) return null;
            // Size effects leave the skeleton and saved seat identity alone. A reduced human still uses the human seat,
            // and an enlarged Halfling still has to match its own declared rig.
            if (rider.Descriptor.OriginalSize == Size.Medium)
            {
                if (ReferenceEquals(mountProfile, ridingDogClassification))
                { refusal = "A rider with a native Medium body has no seat on a Riding Dog."; return null; }
                return mountProfile;
            }
            var privateDeclaration = privateCalibrationGate.Resolve(rider.UniqueId, mount.UniqueId, rider, mount);
            if (rider.Descriptor.OriginalSize != Size.Small)
            { refusal = "This rider has no supported body profile for the " + mountProfile.DisplayName + "."; return null; }
            var observed = NativeSmallRiderBody.CaptureRig(rider, mount);
            SupportedMountedProfile result = null;
            // Only this mount's own declarations: twelve, not the whole catalog, for every pair and frame.
            SupportedMountedProfile[] declared;
            if (!smallByMount.TryGetValue(mountProfile.BlueprintGuid, out declared)) declared = noSmall;
            foreach (var profile in declared)
            {
                if (profile.SmallRiderBody.Refusal(observed) != null) continue;
                if (result != null) { refusal = "This Small rider matches more than one declared rig."; return null; } // No ambiguous declared body/profile owner.
                result = profile;
            }
            if (privateDeclaration != null && privateDeclaration.Body.Refusal(observed) == null)
            {
                // The diagnostic lease can coexist only with the same exact
                // qualified declaration; it must not create a second claim.
                if (result != null && !ReferenceEquals(result.SmallRiderBody, privateDeclaration.Body))
                { refusal = "This Small rider matches more than one declared rig."; return null; }
                if (result == null)
                    result = privateCalibrationSmall.Single(profile => profile.Id == privateDeclaration.Body.ProfileId);
            }
            if (result == null)
                refusal = MountedRiderProfileCatalog.NoMeasuredSeatRefusal(mountProfile.DisplayName, observed?.SkeletonName);
            return result;
        }

        // Restoration only (save, area entry, travel, an event): the pair is exactly the saved one and only its current
        // effective sizes refuse it. Null for everything else, including units whose native state is not available yet,
        // which is a wait for the caller and never an expiry.
        internal static string OrdinarySizeExpiry(UnitEntityData rider, UnitEntityData mount, string savedProfileId)
        {
            var riderState = rider?.Descriptor?.State; var mountState = mount?.Descriptor?.State;
            if (riderState == null || mountState == null) return null;
            var saved = ResolveProfileId(savedProfileId);
            if (saved != null && !MountedSizeExpiryPolicy.FitsRider(saved.SmallRiderBody, (int)rider.Descriptor.OriginalSize, rider.Descriptor.Progression.Race?.AssetGuid,
                rider.Descriptor.Doll?.Gender.ToString(), FinishedSkeleton(rider))) return null;
            return MountedSizeExpiryPolicy.Describe(saved != null,
                saved != null && string.Equals(saved.BlueprintGuid, mount.Blueprint?.AssetGuid, StringComparison.Ordinal),
                ReferenceEquals(rider.Descriptor.Pet, mount) && ReferenceEquals(mount.Descriptor.Master.Value, rider) && mount.Descriptor.IsPet,
                rider.GetActivePolymorph() != null || mount.GetActivePolymorph() != null ||
                    rider.Descriptor.Body?.IsPolymorphed != false || mount.Descriptor.Body?.IsPolymorphed != false,
                saved?.DisplayName, (int)rider.Descriptor.OriginalSize, (int)riderState.Size, (int)mountState.Size);
        }

        // The build of the drawn body once the game has finished it, else null: while a view is missing or being rebuilt its skeleton says nothing, and
        // neither may hold up a load nor pass for damage. Without it the rider is known by size, race and sex, and an expiry only ends on foot.
        private static string FinishedSkeleton(UnitEntityData rider)
        {
            var avatar = rider.View?.CharacterAvatar;
            return avatar == null || avatar.IsDirty || avatar.Skeleton == null || avatar.Skeleton.IsDirty() ? null : avatar.Skeleton.name;
        }

        internal static SmallRiderBodyMatch MatchSmall(UnitEntityData rider, UnitEntityData mount, SupportedMountedProfile profile)
        {
            string refusal;
            return profile?.SmallRiderBody?.Match(NativeSmallRiderBody.CaptureRig(rider, mount), out refusal);
        }
        internal static bool IsSupported(UnitEntityData unit) => Resolve(unit) != null;
        internal static bool IsSupportedPair(UnitEntityData rider, UnitEntityData mount) => Resolve(rider, mount) != null;
    }
}
