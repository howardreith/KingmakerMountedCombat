using System;
using System.Linq;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    internal static class SmallProfilePolicyTests
    {
        // Synthetic policy data only; these are not admitted native race/rig IDs.
        private const string Profile = "small-fixture-female-horse-v1";
        private static readonly string Race = new string('b', 32), Preset = new string('c', 32), Equipment = new string('d', 32);

        internal static void Register(TestRunner runner)
        {
            runner.Run("the native merge's missing bones are reported once each, in first-seen order", () =>
            {
                var avatar = new System.Collections.Generic.HashSet<string> { "Pelvis", "R_leg" };
                var missing = NativeRigMergePolicy.MissingBones(new[] { "Pelvis", "slot_10", "R_leg", "slot_11", "slot_10" }, avatar);
                TestRunner.True(missing.SequenceEqual(new[] { "slot_10", "slot_11" }), "Missing bones differ.");
                TestRunner.True(NativeRigMergePolicy.MissingBones(new[] { "Pelvis", "R_leg" }, avatar).Count == 0, "A complete rig reported a missing bone.");
                // A cloak's list may name a chain's end before its start; a bone whose parent the avatar has, or that has none, stays in place.
                var parents = new System.Collections.Generic.Dictionary<string, string> { { "tip", "middle" }, { "middle", "start" }, { "start", "Pelvis" }, { "slot", null }, { "a", "b" }, { "b", "a" } };
                TestRunner.True(string.Join(",", NativeRigMergePolicy.ParentsFirst(new[] { "slot", "tip", "start", "middle" }, bone => parents[bone])) == "slot,start,middle,tip", "A missing bone came before its missing parent.");
                TestRunner.True(NativeRigMergePolicy.ParentsFirst(new[] { "a", "b" }, bone => parents[bone]).Count == 2, "A looped parent chain lost a bone or did not end.");
            });
            runner.Run("a tine that crosses a body between its own corners is found, and a near one is measured", () =>
            {
                Func<float, float, float, PoseVector3> at = (x, y, z) => new PoseVector3(x, y, z);
                // A flat wall and a tine: through it with every corner 10 cm off, 3 cm before it, edge against edge, in its own plane, and beside it.
                var wall = new[] { at(-1f, -1f, 0f), at(1f, -1f, 0f), at(0f, 1f, 0f) };
                Action<string, float, PoseVector3[]> gap = (name, wanted, tine) =>
                {
                    float one = TriangleGap.Between(wall, tine), other = TriangleGap.Between(tine, wall);
                    TestRunner.True(Math.Abs(one - wanted) < 0.0001f && Math.Abs(other - wanted) < 0.0001f, name + ": " + one + " and " + other + ", not " + wanted);
                };
                gap("a tine through the face", 0f, new[] { at(0f, 0f, -0.1f), at(0f, 0f, 0.1f), at(0.01f, 0f, 0.1f) });
                gap("a tine before the face", 0.03f, new[] { at(0f, 0f, 0.03f), at(0f, 0.1f, 0.2f), at(0.1f, 0f, 0.2f) });
                gap("a tine along the face", 0.02f, new[] { at(-3f, 0f, 0.02f), at(3f, 0f, 0.02f), at(0f, 0.1f, 0.5f) });
                gap("a tine in the same plane", 0f, new[] { at(0f, 0f, 0f), at(0.1f, 0f, 0f), at(0f, 0.1f, 0f) });
                gap("a tine beside the edge", 0.5f, new[] { at(0f, -1.5f, 0f), at(0f, -2f, 0.1f), at(0.1f, -2f, 0f) });
                gap("a tine crossing before an edge", 0.04f, new[] { at(0f, -1.04f, -1f), at(0f, -1.04f, 1f), at(0f, -2f, 0f) });
                // What lies under the lap is cut away, the rest of the same face stays.
                Func<PoseVector3[], float, float> kept = (face, height) => TriangleGap.Above(face, at(0f, 0f, 0f), at(0f, 1f, 0f), height).Sum(part => PoseVector3.Cross(part[1] - part[0], part[2] - part[0]).Magnitude / 2f);
                var cloth = new[] { at(0f, 0.12f, 0f), at(0.1f, 0.12f, 0f), at(0f, 0.20f, 0f) };
                TestRunner.True(Math.Abs(kept(cloth, 0.15f) - 0.0015625f) < 0.000001f && Math.Abs(kept(cloth, 0.1f) - 0.004f) < 0.000001f && kept(cloth, 0.21f) == 0f, "The lap cuts a face wrongly: " + kept(cloth, 0.15f));
                var skirt = new[] { at(0f, 0.10f, 0f), at(0.1f, 0.20f, 0f), at(-0.1f, 0.20f, 0f) };
                TestRunner.True(TriangleGap.Above(skirt, at(0f, 0f, 0f), at(0f, 1f, 0f), 0.15f).Length == 2 && Math.Abs(kept(skirt, 0.15f) - 0.0075f) < 0.000001f, "A face cut below two corners is not whole: " + kept(skirt, 0.15f));
                // A long edge can pass a line nearer than both its ends.
                gap("a line beside a long edge", 0.16f, new[] { at(0f, -1.16f, -0.2f), at(0f, -1.16f, -0.2f), at(0f, -1.16f, 0.3f) });
                // Against many points on both triangles: never farther than the nearest two of them, never nearer than their spacing allows.
                var chance = new Random(26);
                Func<PoseVector3> any = () => at((float)chance.NextDouble(), (float)chance.NextDouble(), (float)chance.NextDouble());
                for (var turn = 0; turn < 60; turn++)
                {
                    var first = new[] { any(), any(), any() }; var second = new[] { any() + at(0.7f, 0f, 0f), any() + at(0.7f, 0f, 0f), any() + at(0.7f, 0f, 0f) };
                    Func<PoseVector3[], PoseVector3[]> spread = corners => Enumerable.Range(0, 21).SelectMany(u => Enumerable.Range(0, 21 - u).Select(v => corners[0] + (corners[1] - corners[0]) * (u / 20f) + (corners[2] - corners[0]) * (v / 20f))).ToArray();
                    var others = spread(second); var sampled = spread(first).Min(point => others.Min(value => PoseVector3.Distance(point, value))); var exact = TriangleGap.Between(first, second);
                    TestRunner.True(exact <= sampled + 0.0001f && exact >= sampled - 0.13f, "Pair " + turn + " measures " + exact + ", its points " + sampled);
                }
            });
            runner.Run("exact declared Small observation produces one named body match", () =>
            { string error; var match = Declaration().Match(Observation(), out error); TestRunner.True(match != null && error == null && match.ProfileId == Profile, "Exact body was rejected."); });
            Refuse(runner, "original Medium reduced to Small", value => value.OriginalSizeOrdinal = 4);
            Admit(runner, "original Small enlarged to Medium on Large", value => value.EffectiveSizeOrdinal = 4);
            Admit(runner, "original Small reduced to Tiny on Small", value => { value.EffectiveSizeOrdinal = 2; value.MountSizeOrdinal = 3; });
            Refuse(runner, "enlarged Small rider on an equal Medium mount", value => { value.EffectiveSizeOrdinal = 4; value.MountSizeOrdinal = 4; });
            Refuse(runner, "enlarged rider with an unknown skeleton", value => { value.EffectiveSizeOrdinal = 4; value.SkeletonName = "Unknown"; });
            ExactFixture(runner, "enlarged rider on the calibration Horse", value => value.EffectiveSizeOrdinal = 4);
            Refuse(runner, "rider polymorph", value => value.RiderPolymorphed = true);
            Refuse(runner, "mount polymorph", value => value.MountPolymorphed = true);
            Refuse(runner, "Small body borrowed for Mammoth", value => value.MountBlueprintGuid = "e7aa96d15a45238438ae4cfb476f6bb9");
            Refuse(runner, "mount no larger than Small rider", value => value.MountSizeOrdinal = 3);
            Refuse(runner, "other Small race", value => value.RaceGuid = new string('e', 32));
            Refuse(runner, "other sex", value => value.Gender = "Male");
            Refuse(runner, "other skeleton name", value => value.SkeletonName = "OtherSmallSkeleton");
            Refuse(runner, "unavailable native rig", value => value.NativeRigAvailable = false);
            Refuse(runner, "changed avatar scale", value => value.AvatarLocalScale = new PoseVector3(1.1f, 1f, 1f));
            Refuse(runner, "nonfinite avatar scale", value => value.AvatarLocalScale = new PoseVector3(float.NaN, 1f, 1f));
            // POSE-01: gear, cosmetics and a mirrored native rig do not change the rig family.
            Admit(runner, "other race preset", value => value.PresetGuid = new string('e', 32));
            Admit(runner, "other handedness", value => value.LeftHanded = true);
            Admit(runner, "a mirrored left-handed avatar", value => { value.AvatarMirrored = true; value.AvatarLocalScale = new PoseVector3(-1f, 1f, 1f); });
            Admit(runner, "missing Doll equipment", value => value.DollEquipmentEntityIds = null);
            Admit(runner, "other Doll equipment", value => value.DollEquipmentEntityIds = new[] { new string('e', 32) });
            Admit(runner, "another active weapon", value => value.CurrentEquipmentBlueprints[0] = new string('e', 32));
            Admit(runner, "other worn armor", value => value.CurrentEquipmentBlueprints[2] = new string('e', 32));
            Admit(runner, "other visual equipment", value => value.ActiveVisualEquipmentNames = new[] { "skin", "clothes", "wings" });
            Admit(runner, "a natural limb", value => value.AdditionalLimbCount = 1);
            // SIZE-01: native categories decide; a larger or reduced mount stays legal while it is larger than the rider.
            Admit(runner, "a Medium mount", value => value.MountSizeOrdinal = 4);
            Admit(runner, "a Huge mount", value => value.MountSizeOrdinal = 6);
            runner.Run("mount scale compensation undoes only later growth", () =>
            {
                var attach = new PoseVector3(1.515f, 1.515f, 1.515f);
                var same = MountScaleCompensation.AnchorScale(attach, attach);
                TestRunner.True(same.X == 1f && same.Y == 1f && same.Z == 1f, "A rider already compensated at attach was scaled again.");
                var grown = MountScaleCompensation.AnchorScale(attach, new PoseVector3(3.03f, 3.03f, 3.03f));
                TestRunner.True(Math.Abs(grown.Y - 0.5f) < 0.0001f, "Native mount growth reached the rider.");
                // Mounting an already enlarged animal: the anchor stands at the world's scale, so the rider under it keeps its own local
                // scale. A rider carrying the mount's inverse scale is another body to its rig check, and the pair ended.
                var unit = new PoseVector3(1f, 1f, 1f); var enlarged = new PoseVector3(1.5152f, 1.5152f, 1.5152f);
                TestRunner.True(Math.Abs(MountScaleCompensation.AnchorScale(unit, enlarged).Y * enlarged.Y - 1f) < 0.0001f, "The anchor kept an enlarged mount's scale.");
                var shrunk = Observation(); shrunk.AvatarLocalScale = new PoseVector3(0.66f, 0.66f, 0.66f);
                TestRunner.True(Declaration().Refusal(Observation()) == null && Declaration().Refusal(shrunk) != null, "The rig check does not read the rider's local scale.");
                Throws2(() => MountScaleCompensation.AnchorScale(attach, new PoseVector3(0f, 1f, 1f)));
            });
            runner.Run("size policy requires one whole native category", () =>
            {
                TestRunner.True(MountedSizePolicy.Refusal(3, 4) == null && MountedSizePolicy.Refusal(3, 5) == null && MountedSizePolicy.Refusal(4, 5) == null, "A legal size pair was refused.");
                TestRunner.True(MountedSizePolicy.Refusal(4, 4) == MountedSizePolicy.TooSmallRefusal && MountedSizePolicy.Refusal(3, 3) != null && MountedSizePolicy.Refusal(4, 3) != null, "An equal or smaller mount was allowed.");
            });
            runner.Run("the published Small matrix has one profile per rig and mount", () =>
            {
                var ids = MountedRiderProfileCatalog.Small.Select(profile => profile.Body.ProfileId).ToArray();
                TestRunner.True(ids.Distinct().Count() == ids.Length && ids.Contains(MountedRiderProfileCatalog.OriginalSmallHorseId), "The Small matrix lost a profile or the original ID.");
                foreach (var id in ids) TestRunner.True(MountedRiderProfileCatalog.IsSupportedArchiveProfile(id), "A declared rig is not archive-eligible: " + id);
                foreach (var profile in MountedRiderProfileCatalog.Small)
                {
                    var rig = Observation(); rig.RaceGuid = profile.Body.RaceGuid; rig.Gender = profile.Body.Gender; rig.SkeletonName = profile.Body.SkeletonName;
                    rig.MountBlueprintGuid = profile.Body.MountBlueprintGuid; rig.MountSizeOrdinal = 5;
                    var claims = MountedRiderProfileCatalog.Small.Count(other => other.Body.Refusal(rig) == null);
                    TestRunner.True(profile.Body.Refusal(rig) == null && claims == 1, "A rig is claimed by " + claims + " profiles: " + profile.Body.ProfileId);
                    rig.MountSizeOrdinal = 3;
                    TestRunner.True(profile.Body.Refusal(rig) == MountedSizePolicy.TooSmallRefusal, "A mount no larger than its rider was admitted: " + profile.Body.ProfileId);
                }
            });
            runner.Run("each Small rig has a Riding Dog profile and no Medium rig does", () =>
            {
                var dog = MountedRiderProfileCatalog.Small.Where(profile => profile.Body.MountBlueprintGuid == MountedRiderProfileCatalog.RidingDogBlueprintGuid).ToArray();
                TestRunner.True(dog.Length == 12 && dog.Select(profile => profile.Body.SkeletonName).Distinct().Count() == 12 && dog.All(profile => profile.MountAnchorName == "UpperTorso" && profile.MountDisplayName == "Riding Dog"), "The Riding Dog profiles differ from the published matrix.");
            });
            runner.Run("every known preset rig has exactly one profile on each supported mount", () =>
            {
                var races = new[] { "Halfling", "Gnome" }; var sexes = new[] { "Male", "Female" }; var builds = new[] { "", "_fat", "_thin" };
                var mounts = new[] { DeclaredSmallRiderBody.HorseBlueprintGuid, MountedRiderProfileCatalog.RidingDogBlueprintGuid,
                    MountedRiderProfileCatalog.BearBlueprintGuid, MountedRiderProfileCatalog.BoarBlueprintGuid,
                    StockCompanionMounts.DogBlueprintGuid, StockCompanionMounts.WolfBlueprintGuid, StockCompanionMounts.ElkBlueprintGuid,
                    StockCompanionMounts.SmilodonBlueprintGuid, StockCompanionMounts.LeopardBlueprintGuid, StockCompanionMounts.MonitorLizardBlueprintGuid };
                TestRunner.True(MountedRiderProfileCatalog.Small.Count == 120, "The Small matrix is not twelve rigs on ten mounts.");
                foreach (var race in races) foreach (var sex in sexes) foreach (var build in builds) foreach (var mount in mounts)
                {
                    var skeleton = sex + race + build;
                    TestRunner.True(MountedRiderProfileCatalog.Small.Count(profile => profile.Body.SkeletonName == skeleton && profile.Body.MountBlueprintGuid == mount && profile.Body.Gender == sex) == 1, "A preset rig lost its profile: " + skeleton);
                }
            });
            runner.Run("the original twenty-four Small declarations keep their order and IDs", () =>
            {
                var original = new[] { "small-default-halfling-horse-v1", "small-halfling-female-horse-v1", "small-gnome-male-horse-v1", "small-gnome-female-horse-v1",
                    "small-halfling-male-ridingdog-v1", "small-halfling-female-ridingdog-v1", "small-gnome-male-ridingdog-v1", "small-gnome-female-ridingdog-v1",
                    "small-halfling-male-fat-horse-v1", "small-halfling-male-thin-horse-v1", "small-halfling-female-fat-horse-v1", "small-halfling-female-thin-horse-v1",
                    "small-gnome-male-fat-horse-v1", "small-gnome-male-thin-horse-v1", "small-gnome-female-fat-horse-v1", "small-gnome-female-thin-horse-v1",
                    "small-halfling-male-fat-ridingdog-v1", "small-halfling-male-thin-ridingdog-v1", "small-halfling-female-fat-ridingdog-v1", "small-halfling-female-thin-ridingdog-v1",
                    "small-gnome-male-fat-ridingdog-v1", "small-gnome-male-thin-ridingdog-v1", "small-gnome-female-fat-ridingdog-v1", "small-gnome-female-thin-ridingdog-v1" };
                TestRunner.True(MountedRiderProfileCatalog.Small.Take(24).Select(profile => profile.Body.ProfileId).SequenceEqual(original), "An original Small declaration moved.");
                foreach (var profile in MountedRiderProfileCatalog.Small.Take(24))
                    TestRunner.True(MountedRiderProfileCatalog.BarebackSeat(profile.Body.MountBlueprintGuid) == null &&
                        (profile.MountAnchorName == "Chest" || profile.MountAnchorName == "UpperTorso"), "A Horse or Riding Dog seat became a bareback seat: " + profile.Body.ProfileId);
            });
            runner.Run("each Small rig has one Bear and one Boar profile on that animal's measured back", () =>
            {
                foreach (var species in new[] { new[] { MountedRiderProfileCatalog.BearBlueprintGuid, "Bear", "bear", "Spine1_M" },
                    new[] { MountedRiderProfileCatalog.BoarBlueprintGuid, "Boar", "boar", "MiddleTorso" } })
                {
                    var own = MountedRiderProfileCatalog.Small.Where(profile => profile.Body.MountBlueprintGuid == species[0]).ToArray();
                    TestRunner.True(own.Length == 12 && own.Select(profile => profile.Body.SkeletonName).Distinct().Count() == 12 &&
                        own.All(profile => profile.MountDisplayName == species[1] && profile.MountAnchorName == species[3] &&
                            profile.Body.ProfileId.EndsWith("-" + species[2] + "-v1") && profile.Pose.Id == profile.Body.ProfileId && profile.Pose.Validate() == null &&
                            !profile.Body.HasExactFixturePins), "The " + species[1] + " rig matrix is incomplete.");
                    TestRunner.True(ReferenceEquals(MountedRiderProfileCatalog.BarebackSeat(species[0]),
                        species[1] == "Bear" ? MountedRiderPoseProfiles.BearBack : MountedRiderPoseProfiles.BoarBack), "A species lost its own back.");
                    foreach (var profile in own)
                        foreach (var mountSize in new[] { 4, 5, 6 })
                        {
                            // One stable identity for every legal mount size: growth never changes the saved profile.
                            var rig = Observation(); rig.RaceGuid = profile.Body.RaceGuid; rig.Gender = profile.Body.Gender; rig.SkeletonName = profile.Body.SkeletonName;
                            rig.MountBlueprintGuid = species[0]; rig.MountSizeOrdinal = mountSize;
                            TestRunner.True(MountedRiderProfileCatalog.Small.Count(other => other.Body.Refusal(rig) == null) == 1 && profile.Body.Refusal(rig) == null,
                                "A rig has no single profile at mount size " + mountSize + ": " + profile.Body.ProfileId);
                        }
                }
                TestRunner.True(MountedRiderProfileCatalog.BarebackSeat(DeclaredSmallRiderBody.HorseBlueprintGuid) == null &&
                    MountedRiderProfileCatalog.BarebackSeat("e7aa96d15a45238438ae4cfb476f6bb9") == null && MountedRiderProfileCatalog.BarebackSeat(null) == null,
                    "A saddled or unknown mount was given a bareback seat.");
            });
            runner.Run("the forty-eight released Small declarations keep their order, IDs, mounts and numbers' record", () =>
            {
                var released = MountedRiderProfileCatalog.Small.Take(48).ToArray(); var order = new[] { "halfling-male", "halfling-female", "gnome-male", "gnome-female",
                    "halfling-male-fat", "halfling-male-thin", "halfling-female-fat", "halfling-female-thin", "gnome-male-fat", "gnome-male-thin", "gnome-female-fat", "gnome-female-thin" };
                TestRunner.True(released.Skip(24).Select(profile => profile.Body.ProfileId).SequenceEqual(order.Select(rig => "small-" + rig + "-bear-v1").Concat(order.Select(rig => "small-" + rig + "-boar-v1"))),
                    "A released Bear or Boar declaration moved.");
                TestRunner.True(released.Skip(24).Take(12).All(profile => profile.Body.MountBlueprintGuid == MountedRiderProfileCatalog.BearBlueprintGuid) &&
                    released.Skip(36).All(profile => profile.Body.MountBlueprintGuid == MountedRiderProfileCatalog.BoarBlueprintGuid), "A released declaration changed its animal.");
            });
            runner.Run("each later companion has its exact unit, one Medium profile, twelve Small ones and its own measured back", () =>
            {
                // Unit, name, slug, seat bone, selection feature, whether Small riders have a seat.
                var species = new[] {
                    new[] { "918939943bf32ba4a95470ea696c2ba5", "Dog", "dog", "LowerTorso", "f894e003d31461f48a02f5caec4e3359", "small" },
                    new[] { "eab864d9ca3415644a792792fd81bf87", "Wolf", "wolf", "spine_0", "67a9dc42b15d0954ca4689b13e8dedea", "small" },
                    new[] { "8e43d402ca1a2ad44ac9d2c9fe99f32c", "Elk", "elk", "cent_back1_jnt", "aa92fea676be33d4dafd176d699d7996", "small" },
                    new[] { "8a6986e17799d7d4b90f0c158b31c5b9", "Smilodon", "smilodon", "LowerTorso", "126712ef923ab204983d6f107629c895", "small" },
                    new[] { "54cf380dee486ff42b803174d1b9da1b", "Leopard", "leopard", "UpperTorso", "2ee2ba60850dd064e8b98bf5c2c946ba", "small" },
                    new[] { "57381165c3f4b4740a872e54f62c3a14", "Monitor Lizard", "monitorlizard", "cent_spine1_jnt", "ece6bde3dfc76ba4791376428e70621a", "small" },
                    new[] { "ef4e6551044872b4cb99dff10f707971", "Wolf", "ekunwolf", "spine_0", "e992949eba096644784592dc7f51a5c7", "" } };
                TestRunner.True(StockCompanionMounts.All.Select(mount => mount.UnitBlueprintGuid).SequenceEqual(species.Select(row => row[0])), "The companion set or its order changed.");
                TestRunner.Equal(7, StockCompanionMounts.All.Select(mount => mount.MediumProfileId).Distinct().Count(), "Two companions share a Medium identity.");
                foreach (var row in species)
                {
                    var mount = StockCompanionMounts.ByUnit(row[0]); var own = MountedRiderProfileCatalog.Small.Where(profile => profile.Body.MountBlueprintGuid == row[0]).ToArray();
                    TestRunner.True(mount != null && mount.DisplayName == row[1] && mount.Slug == row[2] && mount.Back.AnchorBoneName == row[3] &&
                        ReferenceEquals(MountedRiderProfileCatalog.BarebackSeat(row[0]), mount.Back) && MountedRiderProfileCatalog.BarebackSeat(row[4]) == null, "A companion's identity or back differs: " + row[2]);
                    TestRunner.True(mount.MediumProfileId == "medium-humanoid-" + row[2] + "-v1" && mount.MediumPose.Id == mount.MediumProfileId && mount.MediumPose.Validate() == null &&
                        ReferenceEquals(StockCompanionMounts.ByMediumProfile(mount.MediumProfileId), mount) && MountedRiderProfileCatalog.IsSupportedArchiveProfile(mount.MediumProfileId), "A Medium identity differs: " + row[2]);
                    TestRunner.True(own.Length == (row[5] == "small" ? 12 : 0) && own.Select(profile => profile.Body.SkeletonName).Distinct().Count() == own.Length &&
                        own.All(profile => profile.MountDisplayName == row[1] && profile.MountAnchorName == row[3] && profile.Body.ProfileId.EndsWith("-" + row[2] + "-v1") &&
                            profile.Pose.Id == profile.Body.ProfileId && profile.Pose.Validate() == null && MountedRiderProfileCatalog.IsSupportedArchiveProfile(profile.Body.ProfileId)), "A Small matrix differs: " + row[2]);
                    foreach (var profile in own) foreach (var mountSize in new[] { 3, 4, 5, 6 })
                    {
                        var rig = Observation(); rig.RaceGuid = profile.Body.RaceGuid; rig.Gender = profile.Body.Gender; rig.SkeletonName = profile.Body.SkeletonName; rig.MountBlueprintGuid = row[0]; rig.MountSizeOrdinal = mountSize;
                        TestRunner.True(MountedRiderProfileCatalog.Small.Count(other => other.Body.Refusal(rig) == null) == (mountSize > 3 ? 1 : 0), "A rig's claims differ at mount size " + mountSize + ": " + profile.Body.ProfileId);
                    }
                }
                TestRunner.True(MountedRiderProfileCatalog.Small.Any(profile => profile.Body.ProfileId == "small-halfling-male-dog-v1") && MountedRiderProfileCatalog.Small.Any(profile => profile.Body.ProfileId == "small-gnome-female-thin-monitorlizard-v1"),
                    "The Small identities are spelled differently.");
                // Seat bones are read by name on the live model; no two different animals share one measured back.
                var backs = StockCompanionMounts.All.Where(mount => mount.CarriesSmallRiders).Select(mount => mount.Back).Concat(new[] { MountedRiderPoseProfiles.BearBack, MountedRiderPoseProfiles.BoarBack }).ToArray();
                TestRunner.Equal(8, backs.Distinct().Count(), "Two animals share a back.");
                TestRunner.True(SaddleSeat.RiseAhead(MountedRiderPoseProfiles.BearBack) == 0.05f && SaddleSeat.RiseAhead(MountedRiderPoseProfiles.BoarBack) == 0.20f &&
                    SaddleSeat.RiseAhead(MountedRiderPoseProfiles.HorseSaddle) == 0.05f && SaddleSeat.RiseAhead(MountedRiderPoseProfiles.MammothBack) == 0.05f, "An accepted back lost its rise.");
                TestRunner.True(StockCompanionMounts.ElkBack.SoleDropFraction == 0.80f && StockCompanionMounts.All.All(mount => mount.Back == StockCompanionMounts.ElkBack || mount.Back.SoleDropFraction == 0.55f),
                    "Boots on the Elk are not held above the flank it turns out while watching, or another animal changed with it.");
            });
            runner.Run("the Giant Centipede, its feature and the other dog are never one of the later companions", () =>
            {
                foreach (var other in new[] { "f9df16ffd0c8cec4d99a0ae6f025a3f8", "f9ef7717531f5914a9b6ecacfad63f46", MountedRiderProfileCatalog.RidingDogBlueprintGuid, DeclaredSmallRiderBody.HorseBlueprintGuid, "918939943BF32BA4A95470EA696C2BA5", "", null })
                    TestRunner.True(StockCompanionMounts.ByUnit(other) == null && MountedRiderProfileCatalog.BarebackSeat(other) == null, "Taken for a stock companion: " + other);
            });
            runner.Run("the stock Bear and Boar are named by their exact pet units", () =>
            {
                TestRunner.Equal("a207eff7953731b44acf1a3fa4354c2d", MountedRiderProfileCatalog.BearBlueprintGuid, "The Bear's pet unit moved.");
                TestRunner.Equal("3eb6ad60c8b9fe34fafa32e1f429ff5b", MountedRiderProfileCatalog.BoarBlueprintGuid, "The Boar's pet unit moved.");
                // The companion selection features that create those pets are other objects and never name a mount.
                foreach (var feature in new[] { "f6f1cdcc404f10c4493dc1e51208fd6f", "afb817d80b843cc4fa7b12289e6ebe3d" })
                    TestRunner.True(MountedRiderProfileCatalog.BarebackSeat(feature) == null, "A selection feature was taken for a pet unit.");
            });
            runner.Run("only the effective size categories reverse the size verdict", () =>
            {
                // All live sizes from Fine through Colossal.
                for (var rider = 0; rider <= 8; rider++)
                    for (var mount = 0; mount <= 8; mount++)
                        TestRunner.True((MountedSizePolicy.Refusal(rider, mount) == null) == (mount > rider) &&
                            (MountedSizePolicy.Refusal("Boar", rider, mount) == null) == (mount > rider), "Size verdict differs: rider " + rider + " mount " + mount);
                var equal = MountedSizePolicy.Refusal("Boar", 4, 4);
                TestRunner.True(equal.Contains("This Boar is Medium now") && equal.Contains(MountedSizePolicy.TooSmallRefusal) && equal.Contains("Medium rider") &&
                    equal.Contains("Large or larger"), "The refusal does not name the sizes: " + equal);
                TestRunner.True(MountedSizePolicy.Refusal("Bear", 3, 3).Contains("Small rider once it is Medium or larger") &&
                    MountedSizePolicy.Refusal(null, 4, 3).StartsWith("This companion is Small now"), "The refusal names the wrong sizes.");
                // No growth is promised where it would still be refused (a native Medium rider on a Riding Dog).
                var unpromised = MountedSizePolicy.Refusal("Riding Dog", 4, 4, false);
                TestRunner.True(unpromised.Contains("This Riding Dog is Medium now") && unpromised.EndsWith(MountedSizePolicy.TooSmallRefusal) && !unpromised.Contains("once it is") &&
                    MountedSizePolicy.Refusal("Riding Dog", 3, 4, false) == null, "A refusal promised a seat that does not exist: " + unpromised);
            });
            runner.Run("from one legal pair, only a change of effective size reverses the size verdict", () =>
            {
                TestRunner.True(Declaration().Refusal(Observation()) == null, "The baseline pair (a Small rider, a Large mount) is not legal.");
                // Only the drawn scale changes. Whatever is then said is about the rig; the size verdict stays.
                foreach (var scale in new[] { 0.5f, 0.66f, 1.5152f, 3f })
                {
                    var drawn = Observation(); drawn.AvatarLocalScale = new PoseVector3(scale, scale, scale);
                    var said = Declaration().Refusal(drawn);
                    TestRunner.True(said == "The rider's native body scale differs from the measured rig.", "A drawn scale of " + scale + " changed the size verdict or was not told as a rig difference: " + said);
                }
                // Only the effective size changes: the verdict reverses, and no drawn scale buys it back.
                foreach (var scale in new[] { 1f, 0.5f, 3f })
                {
                    var equal = Observation(); equal.MountSizeOrdinal = 3; equal.AvatarLocalScale = new PoseVector3(scale, scale, scale);
                    TestRunner.True(Declaration().Refusal(equal) == MountedSizePolicy.TooSmallRefusal, "An equal pair drawn at " + scale + " was not refused for its size.");
                }
            });
            runner.Run("no mod list, level, rank or effect name can reach the size verdict", () =>
            {
                // The verdict's whole input is the two effective size categories, and the policy keeps no state an installation could set.
                var verdict = typeof(MountedSizePolicy).GetMethod("Refusal", new[] { typeof(int), typeof(int) });
                TestRunner.True(verdict != null && verdict.IsStatic && verdict.GetParameters().Length == 2, "The size verdict takes more than two size categories.");
                var worded = typeof(MountedSizePolicy).GetMethods().Where(method => method.Name == "Refusal" && method.GetParameters().Length != 2).ToArray();
                TestRunner.True(worded.Length == 1 && worded[0].GetParameters().Select(parameter => parameter.ParameterType)
                    .SequenceEqual(new[] { typeof(string), typeof(int), typeof(int), typeof(bool) }), "The worded refusal gained an input.");
                foreach (var policy in new[] { typeof(MountedSizePolicy), typeof(MountedSizeExpiryPolicy) })
                    TestRunner.True(policy.GetFields(System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic)
                        .All(field => field.IsInitOnly || field.IsLiteral), policy.Name + " holds state that could differ between installations.");
                // The wording follows the verdict for every name and promise: it can add words, never another answer.
                foreach (var name in new[] { null, "Bear", "Boar", "Boar (another mod's)" })
                    foreach (var promise in new[] { true, false })
                        for (var rider = 0; rider <= 8; rider++)
                            for (var mount = 0; mount <= 8; mount++)
                                TestRunner.True((MountedSizePolicy.Refusal(name, rider, mount, promise) == null) == (MountedSizePolicy.Refusal(rider, mount) == null),
                                    "The wording changed the verdict: " + name + " " + rider + " " + mount);
            });
            runner.Run("only proportional changes in rider scale preserve the same body", () =>
            {
                var left = new PoseVector3(-0.8f, 1f, 0.9f);
                TestRunner.True(MountScaleCompensation.IsUniformResize(left, left * 1.5f) &&
                    MountScaleCompensation.IsUniformResize(left, left * 0.66f), "A mirrored rider could not change size.");
                foreach (var different in new[] { new PoseVector3(0.8f, 1f, 0.9f), new PoseVector3(-0.8f, 1.1f, 0.9f),
                    new PoseVector3(-0.8f, 1f, 0f), new PoseVector3(-0.8f, float.NaN, 0.9f), new PoseVector3(-0.8f, 1f, float.PositiveInfinity) })
                    TestRunner.True(!MountScaleCompensation.IsUniformResize(left, different) && !MountScaleCompensation.IsUniformResize(different, left),
                        "A changed or invalid shape counted as growth.");
            });
            runner.Run("growth advice for an enlarged Small rider requires the same rig as the eventual seat", () =>
            {
                var body = Declaration();
                foreach (var change in new Action<SmallRiderBodyObservation>[]
                {
                    rig => { }, rig => rig.RaceGuid = new string('e', 32), rig => rig.Gender = "Male",
                    rig => rig.NativeRigAvailable = false, rig => rig.AvatarLocalScale = new PoseVector3(1f, 1.2f, 1f)
                })
                {
                    var rider = Observation();
                    rider.EffectiveSizeOrdinal = rider.MountSizeOrdinal = 4;
                    change(rider);
                    var promise = MountedSizePolicy.GrowthWouldSeat(3, 4, false, body.FitsIgnoringSizeGap(rider));
                    var reason = MountedSizePolicy.Refusal("Horse", 4, 4, promise);
                    TestRunner.True(body.Refusal(rider) == MountedSizePolicy.TooSmallRefusal, "The size refusal changed.");
                    rider.MountSizeOrdinal = 5;
                    TestRunner.True(reason.Contains("once it is Large") == (body.Refusal(rider) == null),
                        "The advice disagreed with admission after the Horse grew.");
                }
            });
            runner.Run("growth advice follows the rider's seat and current size up to Colossal", () =>
            {
                foreach (var current in new[] { 2, 3, 4, 5, 6, 7 })
                {
                    TestRunner.True(MountedSizePolicy.GrowthWouldSeat(4, current, true, false) && !MountedSizePolicy.GrowthWouldSeat(4, current, false, true),
                        "The Medium body needs a Medium seat even when resized.");
                    TestRunner.True(MountedSizePolicy.GrowthWouldSeat(3, current, false, true) && !MountedSizePolicy.GrowthWouldSeat(3, current, true, false),
                        "The Small body needs its own declared seat even when resized.");
                }
                TestRunner.True(!MountedSizePolicy.GrowthWouldSeat(5, 5, true, true) && !MountedSizePolicy.GrowthWouldSeat(2, 2, true, true),
                    "An unsupported body was promised a seat.");
                TestRunner.True(MountedSizePolicy.Refusal("Horse", 5, 5).Contains("Large rider once it is Huge or larger") &&
                    MountedSizePolicy.Refusal("Horse", 7, 7).Contains("once it is Colossal") &&
                    !MountedSizePolicy.Refusal("Horse", 8, 8).Contains("once it is") && !MountedSizePolicy.GrowthWouldSeat(4, 8, true, false),
                    "A refusal named an incorrect or impossible mount size.");
            });
            runner.Run("resized riders keep their own seat through mounting, combat and save restoration", () =>
            {
                foreach (var medium in new[] { true, false })
                    for (var rider = 0; rider <= 8; rider++)
                        for (var mount = 0; mount <= 8; mount++)
                        {
                            var rig = Observation(); rig.EffectiveSizeOrdinal = rider; rig.MountSizeOrdinal = mount;
                            var match = medium ? null : Declaration().Match(rig, out _);
                            var legal = mount > rider;
                            if (!medium) TestRunner.True(legal ? match?.ProfileId == Profile : match == null, "Small rig changed or took an illegal seat.");
                            var pair = Candidate(medium, match); pair.RiderSizeOrdinal = rider; pair.MountSizeOrdinal = mount;
                            var control = Context(medium, match); control.MountIsStrictlyLarger = legal;
                            TestRunner.True(MountedPlayerActionEvaluator.Evaluate(control).IsEnabled == legal &&
                                (pair.Validate() == null) == legal && (pair.ValidateSavedRelationship() == null) == legal &&
                                (MountedSizeExpiryPolicy.Describe(true, true, true, false, "Horse", medium ? 4 : 3, rider, mount) == null) == legal,
                                "Mount or restore disagrees for rider " + rider + " on mount " + mount);
                            pair.PartyIsInCombat = true;
                            TestRunner.True((pair.Validate(MountedRelationshipAdmission.VoluntaryCombat) == null) == legal, "Combat changed the size rule.");
                        }
            });
            runner.Run("a restored pair refused by its sizes alone is ordinary play, and every other change stays strict", () =>
            {
                // The exact saved pair (known profile, same mount species, exact ownership, no polymorph), Medium rider.
                var ended = MountedSizeExpiryPolicy.Describe(true, true, true, false, "Boar", 4, 4, 4);
                TestRunner.True(ended == MountedSizePolicy.Refusal("Boar", 4, 4) && ended.Contains("This Boar is Medium now"), "Ended growth is not described by size: " + ended);
                TestRunner.True(MountedSizeExpiryPolicy.Describe(true, true, true, false, "Bear", 4, 5, 5) == MountedSizePolicy.Refusal("Bear", 5, 5),
                    "An enlarged rider on an equal mount needs a Huge mount.");
                TestRunner.True(MountedSizeExpiryPolicy.Describe(true, true, true, false, "Bear", 3, 4, 5) == null &&
                    MountedSizeExpiryPolicy.Describe(true, true, true, false, "Bear", 4, 3, 5) == null,
                    "A legal resized pair expired.");
                // Nothing expired: the caller keeps whatever else it found.
                TestRunner.True(MountedSizeExpiryPolicy.Describe(true, true, true, false, "Bear", 4, 4, 5) == null &&
                    MountedSizeExpiryPolicy.Describe(true, true, true, false, "Boar", 3, 3, 4) == null, "A legal pair was called expired.");
                // Identity stays strict: an unknown profile, another species, changed ownership or a polymorph is never excused by size.
                TestRunner.True(MountedSizeExpiryPolicy.Describe(true, true, true, false, "Boar", 5, 4, 4) == null &&
                    MountedSizeExpiryPolicy.Describe(false, true, true, false, "Boar", 4, 4, 4) == null &&
                    MountedSizeExpiryPolicy.Describe(true, false, true, false, "Boar", 4, 4, 4) == null &&
                    MountedSizeExpiryPolicy.Describe(true, true, false, false, "Boar", 4, 4, 4) == null &&
                    MountedSizeExpiryPolicy.Describe(true, true, true, true, "Boar", 4, 4, 4) == null, "A changed identity was excused as a size expiry.");
                // So does the saved profile itself: a Small seat belongs to a rider born Small, of its race, sex and build, a Medium one to a rider born Medium.
                const string halfling = "b0c3ef2729c498f47970bb50fa1acd30", gnome = "ef35a22c9a27da345a4528f0d5889157", dwarf = "c4faf439f0e70bd40b5e36ee80d06be7";
                var seat = MountedRiderProfileCatalog.Small.Select(profile => profile.Body).First(body => body.RaceGuid == halfling && body.Gender == "Male" && body.SkeletonName.EndsWith("_fat", StringComparison.Ordinal));
                var slim = MountedRiderProfileCatalog.Small.Select(profile => profile.Body).First(body => body.RaceGuid == halfling && body.Gender == "Male" && body.SkeletonName.EndsWith("_thin", StringComparison.Ordinal)).SkeletonName;
                TestRunner.True(MountedSizeExpiryPolicy.FitsRider(null, 4, dwarf, "Male", null) && MountedSizeExpiryPolicy.FitsRider(seat, 3, halfling, "Male", seat.SkeletonName) &&
                    MountedSizeExpiryPolicy.FitsRider(seat, 3, halfling, "Male", null), "A rider lost its own saved seat.");
                TestRunner.True(!MountedSizeExpiryPolicy.FitsRider(seat, 4, dwarf, "Male", null) && !MountedSizeExpiryPolicy.FitsRider(seat, 3, gnome, "Male", null) &&
                    !MountedSizeExpiryPolicy.FitsRider(null, 3, halfling, "Male", null) && !MountedSizeExpiryPolicy.FitsRider(seat, 3, null, "Male", null) &&
                    !MountedSizeExpiryPolicy.FitsRider(seat, 3, halfling, "Female", null) && !MountedSizeExpiryPolicy.FitsRider(seat, 3, halfling, null, null) &&
                    !MountedSizeExpiryPolicy.FitsRider(seat, 3, halfling, "Male", slim), "Another body's saved seat was called this rider's.");
            });
            runner.Run("an unknown rig or a build suffix is never matched by a nearby declaration", () =>
            {
                foreach (var skeleton in new[] { "MaleHalfling_huge", "MaleHalfling_", "malehalfling_fat", "MaleHalfling_fat2", "MaleElf_fat" })
                {
                    var rig = Observation(); rig.RaceGuid = "b0c3ef2729c498f47970bb50fa1acd30"; rig.Gender = "Male"; rig.SkeletonName = skeleton;
                    TestRunner.True(MountedRiderProfileCatalog.Small.All(profile => profile.Body.Refusal(rig) != null), "An undeclared rig was admitted: " + skeleton);
                }
                var fat = Observation(); fat.RaceGuid = "b0c3ef2729c498f47970bb50fa1acd30"; fat.Gender = "Male"; fat.SkeletonName = "MaleHalfling_fat";
                TestRunner.True(MountedRiderProfileCatalog.Small.Single(profile => profile.Body.Refusal(fat) == null).Body.ProfileId == "small-halfling-male-fat-horse-v1", "The fat rig resolved to another profile.");
                fat.CurrentEquipmentBlueprints[2] = new string('e', 32); fat.ActiveVisualEquipmentNames = new[] { "other" };
                TestRunner.True(MountedRiderProfileCatalog.Small.Single(profile => profile.Body.Refusal(fat) == null).Body.ProfileId == "small-halfling-male-fat-horse-v1", "Gear changed the fat rig's profile.");
            });
            runner.Run("the first eight Small profile IDs are unchanged and stay archive-eligible", () =>
            {
                foreach (var id in new[] { "small-default-halfling-horse-v1", "small-halfling-female-horse-v1", "small-gnome-male-horse-v1", "small-gnome-female-horse-v1",
                    "small-halfling-male-ridingdog-v1", "small-halfling-female-ridingdog-v1", "small-gnome-male-ridingdog-v1", "small-gnome-female-ridingdog-v1" })
                    TestRunner.True(MountedRiderProfileCatalog.IsSupportedArchiveProfile(id) && MountedRiderProfileCatalog.Small.Count(profile => profile.Body.ProfileId == id) == 1, "A published Small ID moved: " + id);
            });
            runner.Run("a refusal names the exact body and the supported builds", () =>
            {
                var text = MountedRiderProfileCatalog.NoMeasuredSeatRefusal("Mammoth", "MaleHalfling_fat");
                TestRunner.True(text.Contains("MaleHalfling_fat") && text.Contains("Mammoth") && text.Contains("fat or thin"), "The refusal does not describe what is supported: " + text);
                TestRunner.True(!MountedRiderProfileCatalog.NoMeasuredSeatRefusal("Horse", null).Contains("()"), "A missing skeleton name printed an empty name.");
            });
            runner.Run("the original Small profile ID still names the male Halfling on the Horse", () =>
            {
                var body = MountedRiderProfileCatalog.Small.Single(profile => profile.Body.ProfileId == MountedRiderProfileCatalog.OriginalSmallHorseId).Body;
                TestRunner.True(body.SkeletonName == "MaleHalfling" && body.MountBlueprintGuid == DeclaredSmallRiderBody.HorseBlueprintGuid && body.HasExactFixturePins, "The original Small identity moved.");
            });
            ExactFixture(runner, "other race preset", value => value.PresetGuid = new string('e', 32));
            ExactFixture(runner, "same-name replacement native race object", value => value.NativeRaceAndPresetIdentityExact = false);
            ExactFixture(runner, "same-name replacement skeleton object", value => value.NativeSkeletonIsExactPreset = false);
            ExactFixture(runner, "other handedness", value => value.LeftHanded = true);
            ExactFixture(runner, "other mirror state", value => value.AvatarMirrored = true);
            ExactFixture(runner, "missing Doll equipment", value => value.DollEquipmentEntityIds = null);
            ExactFixture(runner, "duplicate Doll equipment", value => value.DollEquipmentEntityIds = new[] { Equipment, Equipment });
            ExactFixture(runner, "other Doll equipment", value => value.DollEquipmentEntityIds = new[] { new string('e', 32) });
            ExactFixture(runner, "undeclared active weapon", value => value.CurrentEquipmentBlueprints[0] = new string('e', 32));
            ExactFixture(runner, "undeclared worn armor", value => value.CurrentEquipmentBlueprints[2] = new string('e', 32));
            ExactFixture(runner, "missing explicit equipment slots", value => value.CurrentEquipmentBlueprints = new string[11]);
            ExactFixture(runner, "extra visual equipment", value => value.ActiveVisualEquipmentNames = new[] { "skin", "clothes", "wings" });
            ExactFixture(runner, "visual duplicate hides missing garment", value => value.ActiveVisualEquipmentNames = new[] { "skin", "skin" });
            ExactFixture(runner, "unexpected natural limb", value => value.AdditionalLimbCount = 1);
            ExactFixture(runner, "Horse enlarged to Huge", value => value.MountSizeOrdinal = 6);
            runner.Run("a rig-family declaration carries no exact fixture pins", () =>
            {
                var family = new DeclaredSmallRiderBody(Profile, DeclaredSmallRiderBody.HorseBlueprintGuid, Race, "Female", "SyntheticSmallSkeleton");
                TestRunner.True(!family.HasExactFixturePins && family.ExactFixtureRefusal(Observation()) != null && family.Refusal(Observation()) == null, "Rig-family pins differ.");
            });
            runner.Run("visual equipment comparison is order independent with exact multiplicity", () =>
            { var body = Observation(); body.ActiveVisualEquipmentNames = new[] { "clothes", "skin" }; TestRunner.True(Declaration().ExactFixtureRefusal(body) == null, "Equivalent visual multiset was rejected."); });
            runner.Run("repeated visual names retain their exact multiplicity", () =>
            {
                var declaration = Declaration(visual: new[] { "skin", "clothes", "skin" });
                var body = Observation(); body.ActiveVisualEquipmentNames = new[] { "skin", "skin", "clothes" };
                TestRunner.True(declaration.ExactFixtureRefusal(body) == null, "Equivalent repeated visual names were rejected.");
                body.ActiveVisualEquipmentNames = new[] { "skin", "clothes", "clothes" };
                TestRunner.True(declaration.ExactFixtureRefusal(body) != null, "A missing visual name was hidden by another duplicate.");
            });
            runner.Run("declaration owns copied equipment values", () =>
            {
                var slots = new string[12]; var declaration = Declaration(slots); slots[0] = new string('e', 32);
                TestRunner.True(declaration.ExactFixtureRefusal(Observation()) == null, "External array mutation changed declared equipment.");
            });
            runner.Run("Small size alone cannot enter pair admission", () =>
            { var candidate = Candidate(false, null); TestRunner.True(candidate.Validate() != null, "Undeclared Small pair was admitted."); });
            runner.Run("declared Small exploration candidate uses connected admission", () =>
            { TestRunner.True(Candidate(false, Match()).Validate() == null, "Exact Small candidate was refused."); });
            runner.Run("Small does not bypass exact reciprocal companion rule", () =>
            { var candidate = Candidate(false, Match()); candidate.ExactReciprocalCompanionRelationship = false; TestRunner.True(candidate.Validate() != null, "Unowned Small pair admitted."); });
            runner.Run("Small does not bypass exploration versus combat admission", () =>
            {
                var candidate = Candidate(false, Match()); candidate.PartyIsInCombat = true;
                TestRunner.True(candidate.Validate() != null && candidate.Validate(MountedRelationshipAdmission.VoluntaryCombat) == null,
                    "Small changed the explicit exploration/combat contract.");
            });
            runner.Run("Small saved candidate still refuses unavailable stock agent", () =>
            { var candidate = Candidate(false, Match()); candidate.RiderStockAgentEnabled = false; TestRunner.True(candidate.ValidateSavedRelationship() != null, "Restore bypassed native stock-agent gate."); });
            runner.Run("ordinary Medium candidate retains legacy admission", () =>
            { TestRunner.True(Candidate(true, null).Validate() == null, "Medium candidate changed."); });
            runner.Run("simultaneous Medium and Small profile claims refuse", () =>
            { TestRunner.True(Candidate(true, Match()).Validate() != null && !MountedPlayerActionEvaluator.Evaluate(Context(true, Match())).IsEnabled, "Ambiguous body profile admitted."); });
            runner.Run("Small profile control retains native Move and turn gates", () =>
            {
                var context = Context(false, Match()); context.InCombat = true; context.RiderHasMoveAction = false;
                TestRunner.True(!MountedPlayerActionEvaluator.Evaluate(context).IsEnabled, "Small fabricated Move entitlement.");
                context.NativeMoveActionShellAdmitted = true;
                TestRunner.True(MountedPlayerActionEvaluator.Evaluate(context).IsEnabled, "Native committed shell was dropped.");
                context.CombatTurnEligible = false;
                TestRunner.True(!MountedPlayerActionEvaluator.Evaluate(context).IsEnabled, "Native shell bypassed exact turn eligibility.");
            });
            runner.Run("Small profile control requires its independently valid pose surface", () =>
            { var context = Context(false, Match()); context.RiderBodyProfileSupported = false; TestRunner.True(!MountedPlayerActionEvaluator.Evaluate(context).IsEnabled, "Small bypassed live pose surface."); });
            runner.Run("qualified catalogue cannot admit synthetic Small profiles", () =>
            { TestRunner.True(MountedRiderProfileCatalog.Small.Count != 0 && !MountedRiderProfileCatalog.IsSupportedArchiveProfile(Profile), "Unmeasured synthetic profile was globally enabled."); });
            runner.Run("schema3 profile policy preserves both Medium IDs and rejects guessed/unknown IDs", () =>
            {
                TestRunner.True(MountedRiderProfileCatalog.IsSupportedArchiveProfile("medium-humanoid-horse-v1") &&
                    MountedRiderProfileCatalog.IsSupportedArchiveProfile("medium-humanoid-mammoth-v1") &&
                    MountedRiderProfileCatalog.IsSupportedArchiveProfile("medium-humanoid-bear-v1") &&
                    MountedRiderProfileCatalog.IsSupportedArchiveProfile("medium-humanoid-boar-v1") &&
                    MountedRiderProfileCatalog.IsSupportedArchiveProfile("medium-humanoid-wolf-v1") &&
                    new[] { "medium-humanoid-centipede-v1", "medium-humanoid-giantcentipede-v1", "small-halfling-male-centipede-v1", "medium-humanoid-wolf-v2", "medium-humanoid-wolf-v01", "medium-humanoid-wolf", "medium-humanoid-Wolf-v1",
                        "medium-humanoid-wolf-v1 ", "medium-humanoid-monitor-v1", "medium-humanoid-monitor-lizard-v1", "medium-humanoid-ridingdog-v1", "small-halfling-male-ekunwolf-v1", "small-human-male-wolf-v1", "small-halfling-male-wolf-v2",
                        "small-halfling-male-tall-wolf-v1", "medium-humanoid-lion-v1", "wolf", "" }.All(id => !MountedRiderProfileCatalog.IsSupportedArchiveProfile(id)) &&
                    !MountedRiderProfileCatalog.IsSupportedArchiveProfile("medium-humanoid-bear-v2") &&
                    !MountedRiderProfileCatalog.IsSupportedArchiveProfile("small-humanoid-horse-v1") &&
                    !MountedRiderProfileCatalog.IsSupportedArchiveProfile("MEDIUM-HUMANOID-HORSE-V1") &&
                    !MountedRiderProfileCatalog.IsSupportedArchiveProfile(null), "Versioned profile policy widened.");
            });
            runner.Run("Small declaration cannot silently reuse the Medium Horse pose", () =>
            { Throws(() => new DeclaredSmallMountedProfile(Declaration(), MountedRiderPoseProfiles.MediumHumanoidOnHorse, new string('a', 64), Vector(), Vector(), Vector())); });
            runner.Run("Small declaration cannot silently reuse the Medium Mammoth pose", () =>
            { Throws(() => new DeclaredSmallMountedProfile(Declaration(), MountedRiderPoseProfiles.MediumHumanoidOnMammoth, new string('a', 64), Vector(), Vector(), Vector())); });
            runner.Run("independent synthetic Small pose requires explicit native calibration identity", () =>
            {
                var pose = new MountedRiderPoseProfile(Profile, "Pelvis", Vector(), Vector(),
                    new MountedRiderLegPoseProfile("L_Up_leg", "L_leg", "L_foot", new PoseVector3(-0.1f, -0.3f, 0.1f), Vector(), Vector()),
                    new MountedRiderLegPoseProfile("R_Up_leg", "R_leg", "R_foot", new PoseVector3(0.1f, -0.3f, 0.1f), Vector(), Vector()));
                Throws(() => new DeclaredSmallMountedProfile(Declaration(), pose, null, Vector(), Vector(), Vector()));
                var declaration = new DeclaredSmallMountedProfile(Declaration(), pose, new string('a', 64), Vector(), Vector(), Vector());
                TestRunner.Equal(Profile, declaration.Pose.Id, "Exact independent pose identity changed.");
                TestRunner.True(!MountedRiderProfileCatalog.IsSupportedArchiveProfile(Profile), "Constructing policy data changed the qualified native catalogue.");
            });
            runner.Run("qualified Halfling declaration and private calibration share exact identity", () =>
            {
                var provisional = MountedRiderProfileCatalog.PrivateCalibrationSmall.Single();
                var id = provisional.Body.ProfileId;
                TestRunner.True(id == "small-default-halfling-horse-v1" &&
                    provisional.Body.NativeInventorySha256 == "dcdc6cdce0265a221b2f3d890d34229385098235d2546df4a9c6a399239e48a9" &&
                    ReferenceEquals(MountedRiderProfileCatalog.Small[0], provisional) &&
                    MountedRiderProfileCatalog.IsSupportedArchiveProfile(id),
                    "Native-qualified Small declaration differs from its private calibration identity.");
                var gate = new PrivateSmallCalibrationGate(MountedRiderProfileCatalog.PrivateCalibrationSmall);
                const string rider = "c4e2c853-4b72-4904-ad84-d0b7bfba7470";
                const string horse = "0e0c7d2d-06b4-4510-9f81-d847340d1424";
                var riderObject = new object(); var horseObject = new object();
                var current = true;
                Func<bool> currentScope = () => current;
                TestRunner.True(gate.Resolve(rider, horse, riderObject, horseObject) == null && gate.ResolveProfileId(id) == null,
                    "Private Small profile resolved without owned calibration.");
                var refused = false; try { gate.Acquire(provisional, rider.ToUpperInvariant(), horse, riderObject, horseObject, currentScope); }
                catch (InvalidOperationException) { refused = true; }
                TestRunner.True(refused, "Noncanonical rider acquired private Small admission.");
                var lease = gate.Acquire(provisional, rider, horse, riderObject, horseObject, currentScope);
                TestRunner.True(ReferenceEquals(gate.Resolve(rider, horse, riderObject, horseObject), provisional) &&
                    ReferenceEquals(gate.ResolveProfileId(id), provisional) &&
                    gate.Resolve(horse, rider, horseObject, riderObject) == null &&
                    gate.Resolve(rider, horse, new object(), horseObject) == null &&
                    gate.Resolve(rider, horse, riderObject, new object()) == null &&
                    gate.Resolve("11111111-1111-4111-8111-111111111111", horse, riderObject, horseObject) == null,
                    "Private Small admission escaped its exact rider/Horse pair.");
                current = false;
                TestRunner.True(gate.Resolve(rider, horse, riderObject, horseObject) == null && gate.ResolveProfileId(id) == null,
                    "Changed native scope retained provisional Small admission.");
                current = true;
                var throwScope = false;
                Func<bool> guardedScope = () => { if (throwScope) throw new InvalidOperationException("Native scope changed."); return true; };
                lease.Dispose();
                lease = gate.Acquire(provisional, rider, horse, riderObject, horseObject, guardedScope);
                throwScope = true;
                TestRunner.True(gate.Resolve(rider, horse, riderObject, horseObject) == null && gate.ResolveProfileId(id) == null,
                    "Throwing native scope retained provisional Small admission.");
                throwScope = false;
                refused = false; try { gate.Acquire(provisional, rider, horse, riderObject, horseObject, currentScope); }
                catch (InvalidOperationException) { refused = true; }
                TestRunner.True(refused, "Duplicate private Small admission was accepted.");
                lease.Dispose();
                TestRunner.True(gate.Resolve(rider, horse, riderObject, horseObject) == null && gate.ResolveProfileId(id) == null &&
                    MountedRiderProfileCatalog.IsSupportedArchiveProfile(id),
                    "Released private Small calibration changed ordinary profile admission.");
            });
        }

        private static void Refuse(TestRunner runner, string name, Action<SmallRiderBodyObservation> change) => runner.Run("Small refuses " + name, () =>
        { var observed = Observation(); change(observed); string error; TestRunner.True(Declaration().Match(observed, out error) == null && error != null, "Changed body was admitted."); });
        private static void Admit(TestRunner runner, string name, Action<SmallRiderBodyObservation> change) => runner.Run("Small admits " + name, () =>
        { var observed = Observation(); change(observed); string error; TestRunner.True(Declaration().Match(observed, out error) != null && error == null, "A supported rig was refused: " + error); });
        private static void ExactFixture(TestRunner runner, string name, Action<SmallRiderBodyObservation> change) => runner.Run("Exact fixture pin refuses " + name, () =>
        { var observed = Observation(); change(observed); TestRunner.True(Declaration().ExactFixtureRefusal(observed) != null, "The exact fixture accepted a changed body."); });
        private static SmallRiderBodyMatch Match() { string error; return Declaration().Match(Observation(), out error); }
        private static DeclaredSmallRiderBody Declaration(string[] slots = null, string[] visual = null) => new DeclaredSmallRiderBody(Profile, new string('a', 64), Race, Preset,
            "Female", "SyntheticSmallSkeleton", false, false, new PoseVector3(1f, 1f, 1f), new[] { Equipment }, slots ?? new string[12], visual ?? new[] { "skin", "clothes" });
        private static SmallRiderBodyObservation Observation() => new SmallRiderBodyObservation
        {
            OriginalSizeOrdinal = 3, EffectiveSizeOrdinal = 3, MountBlueprintGuid = DeclaredSmallRiderBody.HorseBlueprintGuid, MountSizeOrdinal = 5,
            RaceGuid = Race, PresetGuid = Preset, Gender = "Female", SkeletonName = "SyntheticSmallSkeleton",
            NativeRaceAndPresetIdentityExact = true, NativeSkeletonIsExactPreset = true, NativeRigAvailable = true,
            AvatarLocalScale = new PoseVector3(1f, 1f, 1f), DollEquipmentEntityIds = new[] { Equipment }, CurrentEquipmentBlueprints = new string[12],
            ActiveVisualEquipmentNames = new[] { "skin", "clothes" }
        };
        private static MountedPairCandidate Candidate(bool medium, SmallRiderBodyMatch small) => new MountedPairCandidate("rider", "mount")
        {
            RiderIsDirectlyControllable = true, MountIsDirectlyControllable = true, RiderIsAliveAndConscious = true, MountIsAliveAndConscious = true,
            ExactReciprocalCompanionRelationship = true, RiderSizeOrdinal = medium ? 4 : 3, MountSizeOrdinal = 5,
            RiderViewAndStockAgentAvailable = true, MountViewAndStockAgentAvailable = true, RiderStockAgentEnabled = true,
            MountStockAgentEnabled = true, RiderAgentOverrideAvailable = true, MountAgentOverrideAvailable = true,
            RiderIsExactlyMedium = medium, SmallRiderBodyMatch = small, SafeMovementMode = true
        };
        private static MountedPlayerActionContext Context(bool medium, SmallRiderBodyMatch small) => new MountedPlayerActionContext
        {
            RelationshipState = RelationshipState.Unmounted, GameAvailable = true, FeatureEnabled = true, ExactlyOneRiderSelected = true,
            RiderIsExactlyMedium = medium, SmallRiderBodyMatch = small, RiderBodyProfileSupported = true, ExactActiveOwnedSupportedMount = true,
            MountIsStrictlyLarger = true, RiderIsAliveAndConscious = true, MountIsAliveAndConscious = true,
            RiderIsDirectlyControllableAndInGame = true, MountIsDirectlyControllableAndInGame = true, SafeGameMode = true,
            ViewsAndStockAgentsAvailable = true, StockAgentsReady = true, AgentOverridesAvailable = true,
            CombatTurnEligible = true, RiderHasMoveAction = true, PairAdjacent = true
        };
        private static PoseVector3 Vector() => new PoseVector3(0f, 0f, 0f);
        private static void Throws2(Action action)
        { var threw = false; try { action(); } catch (InvalidOperationException) { threw = true; } TestRunner.True(threw, "An invalid mount scale was accepted."); }
        private static void Throws(Action action)
        { var threw = false; try { action(); } catch (ArgumentException) { threw = true; } TestRunner.True(threw, "Invalid declaration was accepted."); }
    }
}
