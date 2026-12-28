using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Domain
{
    // One of the game's own animal companions that carries a rider in a saddle on its measured back. The exact pet unit decides: a wild animal, a
    // summon or a lookalike has another blueprint. The identities are saved with a pair and never change with the animal's size.
    public sealed class StockCompanionMount
    {
        internal StockCompanionMount(string displayName, string slug, string unitBlueprintGuid, bool carriesSmallRiders, BarebackSeatProfile back)
        {
            DisplayName = displayName; Slug = slug; UnitBlueprintGuid = unitBlueprintGuid; CarriesSmallRiders = carriesSmallRiders;
            Back = back ?? throw new ArgumentNullException(nameof(back));
            MediumProfileId = "medium-humanoid-" + slug + "-v1"; MediumPose = MountedRiderPoseProfiles.BarebackPose(MediumProfileId);
        }
        public string DisplayName { get; }
        public string Slug { get; }
        public string UnitBlueprintGuid { get; }
        public bool CarriesSmallRiders { get; }
        public BarebackSeatProfile Back { get; }
        public string MediumProfileId { get; }
        public MountedRiderPoseProfile MediumPose { get; }
    }

    // Dog, Wolf, Elk, Smilodon, Leopard and Monitor Lizard, read from the installed 2.1.7b data and measured on their own models through their idle,
    // walk, run and attack clips: docs/COMPANION-SEATS.json. The Bear and the Boar keep their own older entries. The Giant Centipede is no mount.
    public static class StockCompanionMounts
    {
        public const string DogBlueprintGuid = "918939943bf32ba4a95470ea696c2ba5", WolfBlueprintGuid = "eab864d9ca3415644a792792fd81bf87",
            EkundayoWolfBlueprintGuid = "ef4e6551044872b4cb99dff10f707971", ElkBlueprintGuid = "8e43d402ca1a2ad44ac9d2c9fe99f32c",
            SmilodonBlueprintGuid = "8a6986e17799d7d4b90f0c158b31c5b9", LeopardBlueprintGuid = "54cf380dee486ff42b803174d1b9da1b",
            MonitorLizardBlueprintGuid = "57381165c3f4b4740a872e54f62c3a14";

        // Dog: the waist behind the shoulders. Its skeleton is kept in centimetres, unlike every other one here.
        public static readonly BarebackSeatProfile DogBack = Back("LowerTorso", new PoseVector3(-13.159f, -11.2924f, 0f),
            new PoseVector3(-0.2084f, -0.978f, 0f), new PoseVector3(-0.978f, 0.2084f, 0f), new PoseVector3(0f, 0.85f, -0.05f), 0.20f,
            new[] { 0f, 0.12f, 0.15f, 0.20f, 0.25f, 0.29f, 0.36f, 0.39f, 0.41f, 0.42f }, 100f);
        // Wolf: long and low, with shoulders that work under the coat; the seat stays behind them.
        public static readonly BarebackSeatProfile WolfBack = Back("spine_0", new PoseVector3(0f, 0.174f, 0.0639f),
            new PoseVector3(0f, 0.9999f, -0.0148f), new PoseVector3(0f, 0.0148f, 0.9999f), new PoseVector3(0f, 0.90f, -0.25f), 0.20f,
            0f, 0.13f, 0.18f, 0.24f, 0.29f, 0.32f, 0.39f, 0.42f, 0.43f, 0.44f);
        // Elk: high and narrow. The antlers belong to the body's mesh and are left out of the outline.
        // Watching out, it turns its trunk ten degrees under the seat, and a dwarf's toes went 9 cm into its flank: boots on top of the back are held higher here.
        public static readonly BarebackSeatProfile ElkBack = Back("cent_back1_jnt", new PoseVector3(-0.1036f, 0.1749f, 0f),
            new PoseVector3(0f, 1f, 0f), new PoseVector3(1f, 0f, 0f), new PoseVector3(0f, 0.99f, -0.10f), 0.15f,
            new[] { 0f, 0.10f, 0.13f, 0.16f, 0.19f, 0.20f, 0.23f, 0.24f, 0.24f, 0.24f }, 1f, 0.80f);
        // Smilodon: the dip behind the maned shoulder hump. Its forelegs swing far back in a claw strike, which sets the lower widths.
        public static readonly BarebackSeatProfile SmilodonBack = Back("LowerTorso", new PoseVector3(0f, 0.1765f, 0.1283f),
            new PoseVector3(0f, 0.9998f, -0.0193f), new PoseVector3(0f, 0.0193f, 0.9998f), new PoseVector3(0f, 1.05f, -0.15f), 0.20f,
            0f, 0.09f, 0.13f, 0.18f, 0.24f, 0.28f, 0.33f, 0.36f, 0.38f, 0.40f);
        // Leopard: born Small, so its model is stored at that size. The seat stands in the dip between the hips and the shoulder blades.
        public static readonly BarebackSeatProfile LeopardBack = Back("UpperTorso", new PoseVector3(0.0486f, 0.1401f, 0f),
            new PoseVector3(-0.1034f, 0.9946f, 0f), new PoseVector3(-0.9946f, -0.1034f, 0f), new PoseVector3(0f, 0.66f, 0.10f), 0.25f,
            0f, 0.10f, 0.12f, 0.14f, 0.17f, 0.18f, 0.21f, 0.22f, 0.23f, 0.24f);
        // Monitor Lizard: its legs stand out sideways and row past the waist, so a long leg is set wider than the trunk alone would ask.
        public static readonly BarebackSeatProfile MonitorLizardBack = Back("cent_spine1_jnt", new PoseVector3(-0.1664f, 0.2387f, 0.0085f),
            new PoseVector3(0.1086f, 0.9941f, -0.0056f), new PoseVector3(-0.9928f, 0.1087f, 0.051f), new PoseVector3(0f, 0.71f, -0.15f), 0.20f,
            0f, 0.10f, 0.16f, 0.26f, 0.38f, 0.43f, 0.49f, 0.51f, 0.53f, 0.55f);

        // The order is the order of the Small declarations after the first forty-eight and never changes.
        public static readonly IReadOnlyList<StockCompanionMount> All = Array.AsReadOnly(new[]
        {
            new StockCompanionMount("Dog", "dog", DogBlueprintGuid, true, DogBack),
            new StockCompanionMount("Wolf", "wolf", WolfBlueprintGuid, true, WolfBack),
            new StockCompanionMount("Elk", "elk", ElkBlueprintGuid, true, ElkBack),
            new StockCompanionMount("Smilodon", "smilodon", SmilodonBlueprintGuid, true, SmilodonBack),
            new StockCompanionMount("Leopard", "leopard", LeopardBlueprintGuid, true, LeopardBack),
            new StockCompanionMount("Monitor Lizard", "monitorlizard", MonitorLizardBlueprintGuid, true, MonitorLizardBack),
            // Ekundayo's own pet is a unit of its own on the Wolf's model and growth. Only he can have it, so it has no Small seat.
            new StockCompanionMount("Wolf", "ekunwolf", EkundayoWolfBlueprintGuid, false, WolfBack)
        });

        // Asked for units every frame, so without garbage.
        public static StockCompanionMount ByUnit(string unitBlueprintGuid)
        {
            for (var index = 0; index < All.Count; index++) if (All[index].UnitBlueprintGuid == unitBlueprintGuid) return All[index];
            return null;
        }
        public static StockCompanionMount ByMediumProfile(string profileId) =>
            profileId == null ? null : All.FirstOrDefault(mount => mount.MediumProfileId == profileId);

        private static BarebackSeatProfile Back(string anchorBone, PoseVector3 seatTop, PoseVector3 up, PoseVector3 forward, PoseVector3 mechanicsSeat,
            float riseAhead, params float[] halfWidths) => Back(anchorBone, seatTop, up, forward, mechanicsSeat, riseAhead, halfWidths, 1f);
        private static BarebackSeatProfile Back(string anchorBone, PoseVector3 seatTop, PoseVector3 up, PoseVector3 forward, PoseVector3 mechanicsSeat,
            float riseAhead, float[] halfWidths, float boneUnitsPerMetre, float soleDrop = 0.55f) =>
            new BarebackSeatProfile(anchorBone, seatTop, up, forward, mechanicsSeat, new[] { 0f, 0.03f, 0.06f, 0.10f, 0.16f, 0.20f, 0.30f, 0.40f, 0.50f, 0.70f },
                halfWidths, 0.18f, 0.93f, 0.05f, 0.08f, soleDrop, new PoseVector3(1f, 0.30f, 0.55f), riseAhead, boneUnitsPerMetre);
    }
}
