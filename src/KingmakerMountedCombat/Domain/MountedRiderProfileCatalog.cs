using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace KingmakerMountedCombat.Domain
{
    public static class MountedRiderBodySelectionPolicy
    {
        // A native Medium body preserves its historical path. A declared Small
        // match is an independent alternative, never permission for any Small
        // body and never a second simultaneous profile claim.
        public static bool IsSupported(bool exactlyMedium, SmallRiderBodyMatch small) => exactlyMedium != (small != null);
    }

    public static class NativeRigMergePolicy
    {
        // Every bone a body part's list names that the avatar's hierarchy lacks, once each, in first-seen order.
        public static IReadOnlyList<string> MissingBones(IEnumerable<string> partBones, ISet<string> avatarBones) =>
            partBones.Where(bone => !avatarBones.Contains(bone)).Distinct(StringComparer.Ordinal).ToArray();

        // The same bones with every missing parent ahead of its children, whatever order the part lists name them in: a child made
        // first would hang on the avatar's root with an offset meant for its parent. Otherwise the order is kept.
        public static IReadOnlyList<string> ParentsFirst(IReadOnlyList<string> missing, Func<string, string> parentOf)
        {
            var wanted = new HashSet<string>(missing, StringComparer.Ordinal); var placed = new HashSet<string>(StringComparer.Ordinal); var ordered = new List<string>(missing.Count);
            foreach (var bone in missing)
            {
                var chain = new List<string>(); var seen = new HashSet<string>(StringComparer.Ordinal);
                for (var next = bone; next != null && wanted.Contains(next) && !placed.Contains(next) && seen.Add(next); next = parentOf(next)) chain.Add(next);
                for (var index = chain.Count - 1; index >= 0; index--) { placed.Add(chain[index]); ordered.Add(chain[index]); }
            }
            return ordered;
        }
    }

    public static class MountedRiderProfileCatalog
    {
        public const string MediumMammothId = "medium-humanoid-mammoth-v1";
        public const string MediumHorseId = "medium-humanoid-horse-v1";
        // The stock companions. One identity per species for every legal mount size: the fit is solved
        // live from the mount's current scale, so growth never changes the saved profile.
        public const string MediumBearId = "medium-humanoid-bear-v1";
        public const string MediumBoarId = "medium-humanoid-boar-v1";
        public const string BearBlueprintGuid = MountedRiderPoseProfiles.BearBlueprintGuid;
        public const string BoarBlueprintGuid = MountedRiderPoseProfiles.BoarBlueprintGuid;

        public const string OriginalSmallHorseId = "small-default-halfling-horse-v1";
        private const string HalflingRaceGuid = "b0c3ef2729c498f47970bb50fa1acd30";
        private const string GnomeRaceGuid = "ef35a22c9a27da345a4528f0d5889157";
        // The first batch70 declaration's identity now names the whole MaleHalfling
        // rig on the Horse. Keeping the one ID makes existing archives load unchanged
        // and needs no migration. Every other Small rig or mount has its own ID.
        private static readonly DeclaredSmallMountedProfile halflingHorse = InitialHalflingCalibration();
        private static readonly ReadOnlyCollection<DeclaredSmallMountedProfile> small = Array.AsReadOnly(new[]
        {
            halflingHorse,
            HorseFamily("small-halfling-female-horse-v1", HalflingRaceGuid, "Female", "FemaleHalfling", 0.324f, HalflingSaddleHeight),
            HorseFamily("small-gnome-male-horse-v1", GnomeRaceGuid, "Male", "MaleGnome", 0.465f, GnomeSaddleHeight),
            HorseFamily("small-gnome-female-horse-v1", GnomeRaceGuid, "Female", "FemaleGnome", 0.452f, GnomeSaddleHeight),
            DogFamily("small-halfling-male-ridingdog-v1", HalflingRaceGuid, "Male", "MaleHalfling", 0.351f, HalflingDogBackHeight),
            DogFamily("small-halfling-female-ridingdog-v1", HalflingRaceGuid, "Female", "FemaleHalfling", 0.324f, HalflingDogBackHeight),
            DogFamily("small-gnome-male-ridingdog-v1", GnomeRaceGuid, "Male", "MaleGnome", 0.465f, GnomeDogBackHeight),
            DogFamily("small-gnome-female-ridingdog-v1", GnomeRaceGuid, "Female", "FemaleGnome", 0.452f, GnomeDogBackHeight),
            // The fat and thin character-creation presets are their own native skeletons. Run g1 measured their thigh and shin
            // within 0.002 of the default build's, so they share its reach; only the hips differ.
            HorseFamily("small-halfling-male-fat-horse-v1", HalflingRaceGuid, "Male", "MaleHalfling_fat", 0.351f, HalflingSaddleHeight),
            HorseFamily("small-halfling-male-thin-horse-v1", HalflingRaceGuid, "Male", "MaleHalfling_thin", 0.351f, HalflingSaddleHeight),
            HorseFamily("small-halfling-female-fat-horse-v1", HalflingRaceGuid, "Female", "FemaleHalfling_fat", 0.324f, HalflingSaddleHeight),
            HorseFamily("small-halfling-female-thin-horse-v1", HalflingRaceGuid, "Female", "FemaleHalfling_thin", 0.324f, HalflingSaddleHeight),
            HorseFamily("small-gnome-male-fat-horse-v1", GnomeRaceGuid, "Male", "MaleGnome_fat", 0.465f, GnomeSaddleHeight),
            HorseFamily("small-gnome-male-thin-horse-v1", GnomeRaceGuid, "Male", "MaleGnome_thin", 0.465f, GnomeSaddleHeight),
            HorseFamily("small-gnome-female-fat-horse-v1", GnomeRaceGuid, "Female", "FemaleGnome_fat", 0.452f, GnomeSaddleHeight),
            HorseFamily("small-gnome-female-thin-horse-v1", GnomeRaceGuid, "Female", "FemaleGnome_thin", 0.452f, GnomeSaddleHeight),
            DogFamily("small-halfling-male-fat-ridingdog-v1", HalflingRaceGuid, "Male", "MaleHalfling_fat", 0.351f, HalflingDogBackHeight),
            DogFamily("small-halfling-male-thin-ridingdog-v1", HalflingRaceGuid, "Male", "MaleHalfling_thin", 0.351f, HalflingDogBackHeight),
            DogFamily("small-halfling-female-fat-ridingdog-v1", HalflingRaceGuid, "Female", "FemaleHalfling_fat", 0.324f, HalflingDogBackHeight),
            DogFamily("small-halfling-female-thin-ridingdog-v1", HalflingRaceGuid, "Female", "FemaleHalfling_thin", 0.324f, HalflingDogBackHeight),
            DogFamily("small-gnome-male-fat-ridingdog-v1", GnomeRaceGuid, "Male", "MaleGnome_fat", 0.465f, GnomeDogBackHeight),
            DogFamily("small-gnome-male-thin-ridingdog-v1", GnomeRaceGuid, "Male", "MaleGnome_thin", 0.465f, GnomeDogBackHeight),
            DogFamily("small-gnome-female-fat-ridingdog-v1", GnomeRaceGuid, "Female", "FemaleGnome_fat", 0.452f, GnomeDogBackHeight),
            DogFamily("small-gnome-female-thin-ridingdog-v1", GnomeRaceGuid, "Female", "FemaleGnome_thin", 0.452f, GnomeDogBackHeight),
            // The same twelve rigs on the stock Bear and the stock Boar, after the original twenty-four, whose order and IDs stay.
            Bareback("small-halfling-male-bear-v1", BearBlueprintGuid, "Bear", HalflingRaceGuid, "Male", "MaleHalfling"),
            Bareback("small-halfling-female-bear-v1", BearBlueprintGuid, "Bear", HalflingRaceGuid, "Female", "FemaleHalfling"),
            Bareback("small-gnome-male-bear-v1", BearBlueprintGuid, "Bear", GnomeRaceGuid, "Male", "MaleGnome"),
            Bareback("small-gnome-female-bear-v1", BearBlueprintGuid, "Bear", GnomeRaceGuid, "Female", "FemaleGnome"),
            Bareback("small-halfling-male-fat-bear-v1", BearBlueprintGuid, "Bear", HalflingRaceGuid, "Male", "MaleHalfling_fat"),
            Bareback("small-halfling-male-thin-bear-v1", BearBlueprintGuid, "Bear", HalflingRaceGuid, "Male", "MaleHalfling_thin"),
            Bareback("small-halfling-female-fat-bear-v1", BearBlueprintGuid, "Bear", HalflingRaceGuid, "Female", "FemaleHalfling_fat"),
            Bareback("small-halfling-female-thin-bear-v1", BearBlueprintGuid, "Bear", HalflingRaceGuid, "Female", "FemaleHalfling_thin"),
            Bareback("small-gnome-male-fat-bear-v1", BearBlueprintGuid, "Bear", GnomeRaceGuid, "Male", "MaleGnome_fat"),
            Bareback("small-gnome-male-thin-bear-v1", BearBlueprintGuid, "Bear", GnomeRaceGuid, "Male", "MaleGnome_thin"),
            Bareback("small-gnome-female-fat-bear-v1", BearBlueprintGuid, "Bear", GnomeRaceGuid, "Female", "FemaleGnome_fat"),
            Bareback("small-gnome-female-thin-bear-v1", BearBlueprintGuid, "Bear", GnomeRaceGuid, "Female", "FemaleGnome_thin"),
            Bareback("small-halfling-male-boar-v1", BoarBlueprintGuid, "Boar", HalflingRaceGuid, "Male", "MaleHalfling"),
            Bareback("small-halfling-female-boar-v1", BoarBlueprintGuid, "Boar", HalflingRaceGuid, "Female", "FemaleHalfling"),
            Bareback("small-gnome-male-boar-v1", BoarBlueprintGuid, "Boar", GnomeRaceGuid, "Male", "MaleGnome"),
            Bareback("small-gnome-female-boar-v1", BoarBlueprintGuid, "Boar", GnomeRaceGuid, "Female", "FemaleGnome"),
            Bareback("small-halfling-male-fat-boar-v1", BoarBlueprintGuid, "Boar", HalflingRaceGuid, "Male", "MaleHalfling_fat"),
            Bareback("small-halfling-male-thin-boar-v1", BoarBlueprintGuid, "Boar", HalflingRaceGuid, "Male", "MaleHalfling_thin"),
            Bareback("small-halfling-female-fat-boar-v1", BoarBlueprintGuid, "Boar", HalflingRaceGuid, "Female", "FemaleHalfling_fat"),
            Bareback("small-halfling-female-thin-boar-v1", BoarBlueprintGuid, "Boar", HalflingRaceGuid, "Female", "FemaleHalfling_thin"),
            Bareback("small-gnome-male-fat-boar-v1", BoarBlueprintGuid, "Boar", GnomeRaceGuid, "Male", "MaleGnome_fat"),
            Bareback("small-gnome-male-thin-boar-v1", BoarBlueprintGuid, "Boar", GnomeRaceGuid, "Male", "MaleGnome_thin"),
            Bareback("small-gnome-female-fat-boar-v1", BoarBlueprintGuid, "Boar", GnomeRaceGuid, "Female", "FemaleGnome_fat"),
            Bareback("small-gnome-female-thin-boar-v1", BoarBlueprintGuid, "Boar", GnomeRaceGuid, "Female", "FemaleGnome_thin")
        }.Concat(StockCompanionMounts.All.Where(mount => mount.CarriesSmallRiders).SelectMany(CompanionRigs)).ToArray());
        // The same twelve rigs on each later companion, after the forty-eight above, whose order and IDs stay.
        private static IEnumerable<DeclaredSmallMountedProfile> CompanionRigs(StockCompanionMount mount) =>
            from build in new[] { "", "_fat", "_thin" }
            from race in new[] { "Halfling", "Gnome" }
            from sex in new[] { "Male", "Female" }
            select new DeclaredSmallMountedProfile(new DeclaredSmallRiderBody(
                    ("small-" + race + "-" + sex + build.Replace('_', '-') + "-" + mount.Slug + "-v1").ToLowerInvariant(), mount.UnitBlueprintGuid,
                    race == "Halfling" ? HalflingRaceGuid : GnomeRaceGuid, sex, sex + race + build),
                MountedRiderPoseProfiles.BarebackPose(("small-" + race + "-" + sex + build.Replace('_', '-') + "-" + mount.Slug + "-v1").ToLowerInvariant()),
                CompanionSeatRecordSha256, new PoseVector3(0f, 0f, 0f), new PoseVector3(0f, 0f, 0f), new PoseVector3(0f, 0f, 0f), mount.DisplayName, mount.Back.AnchorBoneName);
        public static IReadOnlyList<DeclaredSmallMountedProfile> Small => small;
        // Names the exact body so an unsupported form is never described by a claim that would cover it.
        public static string NoMeasuredSeatRefusal(string mountDisplayName, string skeletonName) =>
            "This Small body" + (string.IsNullOrEmpty(skeletonName) ? "" : " (" + skeletonName + ")") + " has no measured seat on a " + mountDisplayName +
            ". Supported: Halfling and Gnome riders of either sex, in the default, fat or thin build, on a Horse, Riding Dog, Bear, Boar, Dog, Wolf, Elk, Smilodon, Leopard or Monitor Lizard.";
        // Retain the exact F09 calibration lease for reproducible diagnostics;
        // it names the same declaration as ordinary admission.
        private static readonly ReadOnlyCollection<DeclaredSmallMountedProfile> privateCalibrationSmall =
            Array.AsReadOnly(new[] { halflingHorse });
        internal static IReadOnlyList<DeclaredSmallMountedProfile> PrivateCalibrationSmall => privateCalibrationSmall;
        private static DeclaredSmallMountedProfile InitialHalflingCalibration()
        {
            const string id = OriginalSmallHorseId;
            var body = new DeclaredSmallRiderBody(id,
                "dcdc6cdce0265a221b2f3d890d34229385098235d2546df4a9c6a399239e48a9",
                "b0c3ef2729c498f47970bb50fa1acd30", "639cebe8cbc098345af429d62fd79578",
                "Male", "MaleHalfling", false, false, new PoseVector3(1f, 1f, 1f),
                new[] { "bb0d12a522c0c294ba3d6558682450e6", "5ab700946d8459c42a26d193eb77624d",
                    "fe9ed93cd7abb9f4ab164f0e7e4676eb", "f283c87e2db77e648a7d4c1ae1b1f79c" },
                new string[] { "201f6150321e09048bd59e9b7f558cb0", null,
                    "afbe88d27a0eb544583e00fa78ffb2c7", null, null, null, null, null, null, null, null, null },
                new[] { "EE_Naked_M_HL", "EE_Head_Face01_M_HL", "EE_Eyebrows_Face01_M_HL",
                    "EE_Hair_HairUncombed_M_HL", "EE_FacialandHair_Empty_U_Any",
                    "EE_Armor_StuddedLeatherlUnpadded_M", "EE_Ranger_M_Cap_HL_Colorize",
                    "Ranger_M_Accessories", "EE_RangerAccesories_M_Any_Colorize",
                    "EE_Ranger_M_Any_Colorize", "EE_Ranger_M_Cape" });
            return new DeclaredSmallMountedProfile(body, SmallPose(id, 0.351f), SeatRecordSha256,
                SmallHorseRootOffset, HorseSeat(HalflingSaddleHeight), new PoseVector3(0f, 0f, 0f));
        }

        // The old seat aimed the feet at the Horse's stirrups. Small legs reach only 0.35 of
        // the 0.75 from saddle to stirrup, so the pelvis sank about 0.59 below the accepted
        // Medium seat, into the Horse (mount-local height 1.63 against 2.22). The seat now
        // comes from the measured saddle (its surface is about 1.82 high at z 0.22, with the
        // pommel over the Chest bone at z 0.47); the legs straddle instead of reaching down.
        // A Small seat is a fixed offset from the mount's anchor bone, so it cannot depend on
        // the animation pose playing at the moment of mounting.
        private const string SeatRecordSha256 = "88f615962dc513334dd47cf6c3df3fee531d9ce14739181c0d7564289a22d269";
        private const float HorseChestHeight = MountedRiderPoseProfiles.HorseChestHeight, HorseChestForward = MountedRiderPoseProfiles.HorseChestForward, HorseSaddleForward = 0.22f;
        private const float HalflingSaddleHeight = 1.95f, GnomeSaddleHeight = 1.98f;
        // Explicit zero: the accepted Horse seat always ran with none, because the -0.16 once written here initialized after the profiles that read it.
        private static readonly PoseVector3 SmallHorseRootOffset = new PoseVector3(0f, 0f, 0f);
        private static PoseVector3 HorseSeat(float height) => new PoseVector3(0f, height - HorseChestHeight, HorseSaddleForward - HorseChestForward);
        // Foot and knee are sized by the rig's own thigh-and-shin reach.
        private static MountedRiderPoseProfile SmallPose(string id, float reach, float footSpread = HorseFootSpread, float footDrop = HorseFootDrop) => new MountedRiderPoseProfile(id, "Pelvis",
            new PoseVector3(0f, 0f, 0f), new PoseVector3(0f, 0f, 0f),
            new MountedRiderLegPoseProfile("L_Up_leg", "L_leg", "L_foot",
                new PoseVector3(-footSpread * reach, -footDrop * reach, 0.13f * reach), new PoseVector3(-0.80f * reach, -0.06f * reach, 0.46f * reach), new PoseVector3(0f, 0f, 0f)),
            new MountedRiderLegPoseProfile("R_Up_leg", "R_leg", "R_foot",
                new PoseVector3(footSpread * reach, -footDrop * reach, 0.13f * reach), new PoseVector3(0.80f * reach, -0.06f * reach, 0.46f * reach), new PoseVector3(0f, 0f, 0f)));
        // The Riding Dog's back under the saddle is about 0.89 high at z 0.12, between hips and shoulders, and
        // 0.22 wide to each side, measured on the Medium dog. The seat is mount-local, so it follows native growth.
        public const string RidingDogBlueprintGuid = "b7a14f25d3c94e0d8e6f1a2c5d90e431";
        private const string RidingDogAnchor = "UpperTorso";
        private const float DogTorsoHeight = MountedRiderPoseProfiles.RidingDogTorsoHeight, DogTorsoForward = MountedRiderPoseProfiles.RidingDogTorsoForward, DogSeatForward = 0.12f;
        private const float HalflingDogBackHeight = 1.05f, GnomeDogBackHeight = 1.07f;
        // The saddle skirt is about 0.32 to each side at seat height; 0.72 clears it, and the smaller drop leaves the knee a visible bend.
        // The Dog's 0.80 and 0.52 were a mistaken answer to a boot that never followed its bones at all; see SmallRiderRigCompletion.
        private const float DogFootSpread = 0.68f, DogFootDrop = 0.67f, HorseFootSpread = 0.72f, HorseFootDrop = 0.60f;
        private static DeclaredSmallMountedProfile DogFamily(string id, string raceGuid, string gender, string skeleton, float reach, float seatHeight) =>
            new DeclaredSmallMountedProfile(new DeclaredSmallRiderBody(id, RidingDogBlueprintGuid, raceGuid, gender, skeleton),
                SmallPose(id, reach, DogFootSpread, DogFootDrop), SeatRecordSha256, new PoseVector3(0f, -0.40f, 0f),
                new PoseVector3(0f, seatHeight - DogTorsoHeight, DogSeatForward - DogTorsoForward), new PoseVector3(0f, 0f, 0f), "Riding Dog", RidingDogAnchor);
        private static DeclaredSmallMountedProfile HorseFamily(string id, string raceGuid, string gender, string skeleton, float reach, float seatHeight) =>
            new DeclaredSmallMountedProfile(new DeclaredSmallRiderBody(id, DeclaredSmallRiderBody.HorseBlueprintGuid, raceGuid, gender, skeleton),
                SmallPose(id, reach), SeatRecordSha256, SmallHorseRootOffset, HorseSeat(seatHeight), new PoseVector3(0f, 0f, 0f));
        // A bareback rig declaration carries no numbers of its own: the seat comes from the mount's measured back
        // (MountedRiderPoseProfiles.BearBack, BoarBack) and this rig's own live legs.
        private const string BarebackSeatRecordSha256 = "4b031e67abf64e0817e3a5edda2cc18445abfd88c4ed7ba36aff28987170f2ba";
        private const string CompanionSeatRecordSha256 = "38fc6a5ec3d9d3e7cdb5582265b8f6af23f24abbfd1dad3f0c6ce6ab0a0613a2";
        public static BarebackSeatProfile BarebackSeat(string mountBlueprintGuid) =>
            mountBlueprintGuid == BearBlueprintGuid ? MountedRiderPoseProfiles.BearBack :
            mountBlueprintGuid == BoarBlueprintGuid ? MountedRiderPoseProfiles.BoarBack : StockCompanionMounts.ByUnit(mountBlueprintGuid)?.Back;
        private static DeclaredSmallMountedProfile Bareback(string id, string mountGuid, string mountName, string raceGuid, string gender, string skeleton) =>
            new DeclaredSmallMountedProfile(new DeclaredSmallRiderBody(id, mountGuid, raceGuid, gender, skeleton),
                MountedRiderPoseProfiles.BarebackPose(id), BarebackSeatRecordSha256, new PoseVector3(0f, 0f, 0f), new PoseVector3(0f, 0f, 0f),
                new PoseVector3(0f, 0f, 0f), mountName, BarebackSeat(mountGuid).AnchorBoneName);
        internal static bool IsDeclaredSmallProfile(string profileId) =>
            small.Any(profile => string.Equals(profile.Body.ProfileId, profileId, StringComparison.Ordinal));

        // What an archive of schema 3 may name: the profiles that existed while it was written. The later companions were never saved in it, so one
        // that names them is no such archive (docs/COMPANION-MOUNTS.md).
        public static bool IsSchema3ArchiveProfile(string profileId) =>
            IsSupportedArchiveProfile(profileId) && StockCompanionMounts.ByMediumProfile(profileId) == null &&
            !small.Any(profile => string.Equals(profile.Body.ProfileId, profileId, StringComparison.Ordinal) && StockCompanionMounts.ByUnit(profile.Body.MountBlueprintGuid) != null);

        // The current archive's policy. Historical schema 1/2 validation must keep its
        // existing independent Medium whitelist in MountedSaveData unchanged.
        // A recognized ID is data eligibility, not native restore authority.
        public static bool IsSupportedArchiveProfile(string profileId) =>
            profileId == MediumMammothId || profileId == MediumHorseId || profileId == MediumBearId || profileId == MediumBoarId ||
            StockCompanionMounts.ByMediumProfile(profileId) != null ||
            IsDeclaredSmallProfile(profileId);
    }

    // The provisional pose is usable only during one owned native calibration.
    // Ordinary profile and archive admission continue to consult Small above.
    internal sealed class PrivateSmallCalibrationGate
    {
        private readonly IReadOnlyList<DeclaredSmallMountedProfile> allowed;
        private Lease active;
        internal PrivateSmallCalibrationGate(IReadOnlyList<DeclaredSmallMountedProfile> allowed)
        { this.allowed = allowed ?? throw new ArgumentNullException(nameof(allowed)); }
        internal IDisposable Acquire(DeclaredSmallMountedProfile profile, string riderId, string mountId,
            object rider, object mount, Func<bool> currentScope)
        {
            if (active != null || profile == null || !allowed.Any(value => ReferenceEquals(value, profile)) ||
                !CanonicalId(riderId) || !CanonicalId(mountId) || riderId == mountId ||
                rider == null || mount == null || ReferenceEquals(rider, mount) ||
                currentScope == null || !SafeCurrent(currentScope))
                throw new InvalidOperationException("An exact unleased private Small calibration pair is required.");
            active = new Lease(this, profile, riderId, mountId, rider, mount, currentScope);
            return active;
        }
        internal DeclaredSmallMountedProfile Resolve(string riderId, string mountId, object rider, object mount) =>
            active != null && active.RiderId == riderId && active.MountId == mountId &&
                ReferenceEquals(active.Rider, rider) && ReferenceEquals(active.Mount, mount) &&
                SafeCurrent(active.CurrentScope) ? active.Profile : null;
        internal DeclaredSmallMountedProfile ResolveProfileId(string profileId) =>
            active != null && active.Profile.Body.ProfileId == profileId &&
                SafeCurrent(active.CurrentScope) ? active.Profile : null;
        private static bool SafeCurrent(Func<bool> probe)
        { try { return probe(); } catch { return false; } }
        private static bool CanonicalId(string value) => Guid.TryParseExact(value, "D", out var id) &&
            id != Guid.Empty && id.ToString("D") == value;
        private sealed class Lease : IDisposable
        {
            private readonly PrivateSmallCalibrationGate owner;
            internal readonly DeclaredSmallMountedProfile Profile;
            internal readonly string RiderId, MountId;
            internal readonly object Rider, Mount;
            internal readonly Func<bool> CurrentScope;
            internal Lease(PrivateSmallCalibrationGate owner, DeclaredSmallMountedProfile profile, string riderId, string mountId,
                object rider, object mount, Func<bool> currentScope)
            { this.owner = owner; Profile = profile; RiderId = riderId; MountId = mountId; Rider = rider; Mount = mount; CurrentScope = currentScope; }
            public void Dispose()
            {
                if (!ReferenceEquals(owner.active, this))
                    throw new InvalidOperationException("Private Small calibration lease identity changed.");
                owner.active = null;
            }
        }
    }
}
