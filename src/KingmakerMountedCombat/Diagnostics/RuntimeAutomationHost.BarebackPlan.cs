using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerMountedCombat.Diagnostics
{
    // Bear and Boar: what the native plan engine needs to put a rider of a chosen body on a stock companion and to record
    // the seat. Fixture setup and evidence only; never ordinary play.
    //  - inject body: a native Doll and race on a disposable hire (Sprint5Fixture.ApplyBody), recorded as injected setup.
    //  - inject fact that creates a companion: the game's own AddPet makes the pet; the plan only names it "<owner>Mount".
    //  - observe seat: sizes, the Mount control's own answer, the rider's legs, the seated joints in the mount's frame,
    //    the mount's live skinned surface under them, and labelled renders. Between two observations every sixth frame
    //    of a mounted bareback pair is measured against that live surface, and moving or attacking frames are rendered.
    internal sealed partial class RuntimeAutomationHost
    {
        private static readonly Dictionary<string, string> PlanBodyRaces = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "human", "0a5d473ead98b0646b94495af250fdc4" }, { "dwarf", "c4faf439f0e70bd40b5e36ee80d06be7" },
            { "halfling", "b0c3ef2729c498f47970bb50fa1acd30" }, { "gnome", "ef35a22c9a27da345a4528f0d5889157" }
        };

        private readonly JArray planSeatShots = new JArray();
        // Set when a plan's injected companion is a bareback mount: only then is a mounted pair measured between observations.
        private bool planSeatArmed;
        private bool planSeatCaptureActive;
        private PlanSeatWatch planSeatWatch;

        // race:Sex[:preset index][:left], for example dwarf:Female, halfling:Male:1, gnome:Female:2:left.
        private IEnumerator PlanBody(UnitEntityData unit, string body, JObject result)
        {
            var parts = (body ?? "").Split(':');
            string raceGuid;
            if (parts.Length < 2 || parts.Length > 4 || !PlanBodyRaces.TryGetValue(parts[0], out raceGuid) || (parts[1] != "Male" && parts[1] != "Female"))
                throw new InvalidOperationException("Unknown plan body " + body);
            var left = parts[parts.Length - 1] == "left";
            var presetIndex = parts.Length > 2 && parts[2] != "left" ? int.Parse(parts[2], System.Globalization.CultureInfo.InvariantCulture) : -1;
            if (PlanMounted(unit) || !PlanPeace(Game.Instance) || unit.Descriptor.Pet != null && PlanMounted(unit.Descriptor.Pet))
                throw new InvalidOperationException("A body is changed on foot and out of combat");
            var race = BlueprintRoot.Instance.Progression.CharacterRaces.Single(value => value.AssetGuid == raceGuid);
            string preset = null;
            if (presetIndex >= 0)
            {
                if (presetIndex >= race.Presets.Count()) throw new InvalidOperationException("The race has no preset " + presetIndex);
                preset = race.Presets.ElementAt(presetIndex).AssetGuid;
            }
            yield return PlanWait(() => unit.Commands.Empty, 20, "an idle unit before its body changes");
            Sprint5Fixture.ApplyBody(unit, raceGuid, parts[1] == "Male" ? Gender.Male : Gender.Female, left, preset);
            yield return PlanWait(() => Sprint5Fixture.BodyReady(unit) && unit.View.AgentASP != null, 30, "the rebuilt body");
            yield return PlanFrames(4);
            result["body"] = PlanRiderRig(unit);
        }

        // The injected fact was a companion feature: the game's own AddPet has made the pet. It joins the plan under its owner's name.
        private IEnumerator PlanAdopt(UnitEntityData owner, JObject result)
        {
            yield return PlanFrames(2);
            var pet = owner.Descriptor.Pet;
            if (pet == null) yield break;
            var key = PlanName(owner);
            if (key == null || planUnits.ContainsKey(key + "Mount") || planNames.ContainsKey(pet))
                throw new InvalidOperationException("An injected companion needs a named owner whose companion name is free");
            yield return PlanWait(() => pet.IsInState && pet.View != null && pet.View.AgentASP != null && owner.Commands.Empty, 30, "the injected companion");
            PlanBind(key + "Mount", pet);
            planSeatArmed = SupportedMountedProfiles.Resolve(pet)?.Bareback != null;
            result["companion"] = new JObject { ["id"] = pet.UniqueId, ["blueprint"] = pet.Blueprint.AssetGuid, ["name"] = pet.Blueprint.name,
                ["size"] = pet.Descriptor.State.Size.ToString(), ["originalSize"] = pet.Descriptor.OriginalSize.ToString(),
                ["level"] = pet.Descriptor.Progression.CharacterLevel, ["master"] = pet.Descriptor.Master.Value?.UniqueId };
            yield return PlanWait(() => pet.Commands.Empty, 20, "an idle companion");
            PlanLease(fixturePair.Concat(new[] { pet }).Distinct().ToArray());
        }

        // The owner's companion feature was removed: the game has released the pet (AddPet.OnFactDeactivate). The disposable pet
        // leaves the plan's AI lease and the world, and its owner holds no mount control any more.
        private IEnumerator PlanRelinquish(string key, UnitEntityData pet, JObject result)
        {
            UnitEntityData named;
            if (!planUnits.TryGetValue(key + "Mount", out named) || !ReferenceEquals(named, pet) || PlanMounted(pet))
                throw new InvalidOperationException("Only a named companion on foot is released");
            yield return PlanWait(() => pet.Commands.Empty, 20, "an idle companion before it leaves");
            PlanLease(fixturePair.Where(unit => unit != pet).ToArray());
            planUnits.Remove(key + "Mount");
            planSeatArmed = false;
            result["released"] = pet.UniqueId;
            pet.Destroy();
            yield return PlanWait(() => !pet.IsInState, 20, "the released companion leaving the world");
            yield return PlanWait(PlanControlsSettled, 20, "the settled mounted controls after the release");
        }

        // A measurement, or nothing where there was no surface to measure against.
        private static JToken PlanMeasure(float value) => float.IsNaN(value) || float.IsInfinity(value) ? JValue.CreateNull() : new JValue(Math.Round(value, 4));

        private static JObject PlanVector(Vector3 value) => new JObject { ["x"] = Math.Round(value.x, 4), ["y"] = Math.Round(value.y, 4), ["z"] = Math.Round(value.z, 4) };

        private static JObject PlanRiderRig(UnitEntityData unit)
        {
            var avatar = unit.View?.CharacterAvatar;
            if (avatar == null) return new JObject { ["available"] = false };
            var root = avatar.transform; var view = unit.View.transform;
            var pelvis = Sprint5Fixture.Bone(root, "Pelvis"); var left = Sprint5Fixture.Bone(root, "L_Up_leg"); var right = Sprint5Fixture.Bone(root, "R_Up_leg");
            var leftKnee = Sprint5Fixture.Bone(root, "L_leg"); var leftFoot = Sprint5Fixture.Bone(root, "L_foot");
            var rightKnee = Sprint5Fixture.Bone(root, "R_leg"); var rightFoot = Sprint5Fixture.Bone(root, "R_foot");
            var rig = new JObject { ["available"] = true, ["skeleton"] = avatar.Skeleton?.name, ["race"] = unit.Descriptor.Progression.Race?.name,
                ["gender"] = unit.Descriptor.Doll?.Gender.ToString(), ["preset"] = unit.Descriptor.Doll?.RacePreset?.name, ["mirror"] = avatar.Mirror,
                ["originalSize"] = unit.Descriptor.OriginalSize.ToString(), ["effectiveSize"] = unit.Descriptor.State.Size.ToString(),
                ["worldScale"] = PlanVector(view.lossyScale), ["corpulence"] = unit.View.Corpulence };
            if (pelvis == null || left == null || right == null || leftKnee == null || leftFoot == null || rightKnee == null || rightFoot == null) { rig["bones"] = false; return rig; }
            var hips = 0.5f * (left.position + right.position);
            rig["bones"] = true;
            rig["hipWidth"] = Math.Round(Vector3.Distance(left.position, right.position), 4);
            rig["thigh"] = Math.Round(0.5f * (Vector3.Distance(left.position, leftKnee.position) + Vector3.Distance(right.position, rightKnee.position)), 4);
            rig["shin"] = Math.Round(0.5f * (Vector3.Distance(leftKnee.position, leftFoot.position) + Vector3.Distance(rightKnee.position, rightFoot.position)), 4);
            rig["hipHeightAboveRoot"] = Math.Round(hips.y - view.position.y, 4);
            rig["pelvisHeightAboveRoot"] = Math.Round(pelvis.position.y - view.position.y, 4);
            rig["pelvisAboveHips"] = Math.Round(pelvis.position.y - hips.y, 4);
            return rig;
        }

        // The mount's live skinned surface in its own root frame (the two largest skinned meshes, baked in their current pose).
        private static Vector3[] PlanMountSurface(UnitEntityData mount, UnitEntityData rider)
        {
            var root = mount.View.transform;
            var points = new List<Vector3>();
            foreach (var renderer in mount.View.GetComponentsInChildren<SkinnedMeshRenderer>(false)
                .Where(value => value.sharedMesh != null && (rider?.View == null || !value.transform.IsChildOf(rider.View.transform)))
                .OrderByDescending(value => value.sharedMesh.vertexCount).Take(2))
            {
                var mesh = new Mesh();
                try
                {
                    renderer.BakeMesh(mesh);
                    var toWorld = Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                    foreach (var vertex in mesh.vertices) points.Add(root.InverseTransformPoint(toWorld.MultiplyPoint3x4(vertex)));
                }
                // A mesh that cannot be baked leaves no surface: the seat row then says so instead of measuring against nothing.
                catch (Exception) { }
                finally { UnityEngine.Object.Destroy(mesh); }
            }
            return points.ToArray();
        }

        // The surface's cut near one z: its top, its centre line and how far it reaches sideways at a height.
        private sealed class PlanSurfaceCut
        {
            private readonly Vector3[] slab;
            internal readonly float Top, Centre;
            internal readonly int Count;
            internal PlanSurfaceCut(Vector3[] surface, float z, float halfThickness)
            {
                slab = surface.Where(point => Math.Abs(point.z - z) <= halfThickness).ToArray();
                Count = slab.Length;
                if (Count == 0) return;
                Top = slab.Max(point => point.y);
                var upper = slab.Where(point => point.y > Top - 0.35f).ToArray();
                Centre = 0.5f * (upper.Max(point => point.x) + upper.Min(point => point.x));
            }
            // The widest the coat is at or above this height (the outline seen from above down to it).
            internal float HalfWidthAt(float height)
            {
                var above = slab.Where(point => point.y >= height - 0.03f).ToArray();
                return above.Length == 0 ? 0f : above.Max(point => Math.Abs(point.x - Centre));
            }
            // Positive: outside the coat (beside it, or above its top). Negative: inside by that much.
            internal float Outside(Vector3 point) => Count == 0 ? float.NaN : point.y >= Top ? point.y - Top : Math.Abs(point.x - Centre) - HalfWidthAt(point.y);
        }

        private JObject PlanSeatGeometry(UnitEntityData rider, UnitEntityData mount, Vector3[] surface)
        {
            var root = mount.View.transform; var avatar = rider.View.CharacterAvatar.transform;
            Func<string, Vector3> at = name => root.InverseTransformPoint(Sprint5Fixture.Bone(avatar, name).position);
            var leftHip = at("L_Up_leg"); var rightHip = at("R_Up_leg"); var hips = 0.5f * (leftHip + rightHip);
            var leftKnee = at("L_leg"); var rightKnee = at("R_leg"); var leftFoot = at("L_foot"); var rightFoot = at("R_foot");
            var cut = new PlanSurfaceCut(surface, hips.z, 0.10f);
            var kneeCut = new PlanSurfaceCut(surface, 0.5f * (leftKnee.z + rightKnee.z), 0.10f);
            var footCut = new PlanSurfaceCut(surface, 0.5f * (leftFoot.z + rightFoot.z), 0.10f);
            var seat = new JObject
            {
                ["pelvis"] = PlanVector(at("Pelvis")), ["hips"] = PlanVector(hips), ["leftHip"] = PlanVector(leftHip), ["rightHip"] = PlanVector(rightHip),
                ["leftKnee"] = PlanVector(leftKnee), ["rightKnee"] = PlanVector(rightKnee), ["leftFoot"] = PlanVector(leftFoot), ["rightFoot"] = PlanVector(rightFoot),
                ["riderRoot"] = PlanVector(root.InverseTransformPoint(rider.View.transform.position)),
                ["riderWorldScale"] = PlanVector(rider.View.transform.lossyScale), ["mountWorldScale"] = PlanVector(root.lossyScale),
                ["surfacePoints"] = surface.Length, ["surfaceTop"] = Math.Round(cut.Top, 4), ["surfaceCentre"] = Math.Round(cut.Centre, 4),
                ["hipsAboveSurface"] = PlanMeasure(cut.Count == 0 ? float.NaN : hips.y - cut.Top),
                ["leftKneeOutside"] = PlanMeasure(kneeCut.Outside(leftKnee)), ["rightKneeOutside"] = PlanMeasure(kneeCut.Outside(rightKnee)),
                ["leftFootOutside"] = PlanMeasure(footCut.Outside(leftFoot)), ["rightFootOutside"] = PlanMeasure(footCut.Outside(rightFoot)),
                ["leftKneeBendDegrees"] = Math.Round(Vector3.Angle(leftHip - leftKnee, leftFoot - leftKnee), 1),
                ["rightKneeBendDegrees"] = Math.Round(Vector3.Angle(rightHip - rightKnee, rightFoot - rightKnee), 1)
            };
            var back = SupportedMountedProfiles.Resolve(mount)?.Bareback;
            var bone = back == null ? null : Sprint5Fixture.Bone(root, back.AnchorBoneName);
            if (bone != null)
            {
                var top = root.InverseTransformPoint(bone.TransformPoint(new Vector3(back.SeatTopInAnchorBone.X, back.SeatTopInAnchorBone.Y, back.SeatTopInAnchorBone.Z)));
                seat["anchorBone"] = PlanVector(root.InverseTransformPoint(bone.position));
                seat["declaredSeatTop"] = PlanVector(top);
                // The declared seat point against the live coat under it, and the declared outline against the live one.
                var own = new PlanSurfaceCut(surface, top.z, 0.08f);
                seat["declaredTopMinusSurface"] = PlanMeasure(own.Count == 0 ? float.NaN : top.y - own.Top);
                var outline = new JArray();
                foreach (var depth in new[] { 0.03f, 0.06f, 0.10f, 0.16f, 0.20f, 0.30f, 0.40f, 0.50f })
                    outline.Add(new JArray(depth, Math.Round(back.HalfWidthAt(depth), 3), Math.Round(own.HalfWidthAt(own.Top - depth), 3)));
                seat["outlineDepthDeclaredLive"] = outline;
            }
            return seat;
        }

        private JObject PlanSeatRow(UnitEntityData rider, bool wholeRig)
        {
            var row = new JObject { ["unit"] = PlanName(rider), ["riderSize"] = rider.Descriptor.State.Size.ToString(), ["riderOriginalSize"] = rider.Descriptor.OriginalSize.ToString() };
            var mount = rider.Descriptor.Pet;
            row["rig"] = PlanRiderRig(rider);
            try
            {
                var control = nativeControls.Evaluate(NativeMountedControlKind.MountCompanion, rider);
                row["mountControl"] = new JObject { ["visible"] = control.IsVisible, ["enabled"] = control.IsEnabled, ["ready"] = control.IsTransitionReady, ["reason"] = control.Reason };
            }
            catch (Exception error) { row["mountControlError"] = error.GetType().Name + ": " + error.Message; }
            if (mount == null) { row["companion"] = null; return row; }
            var profile = SupportedMountedProfiles.Resolve(rider, mount);
            row["companion"] = new JObject { ["name"] = PlanName(mount), ["id"] = mount.UniqueId, ["blueprint"] = mount.Blueprint.AssetGuid, ["blueprintName"] = mount.Blueprint.name,
                ["size"] = mount.Descriptor.State.Size.ToString(), ["originalSize"] = mount.Descriptor.OriginalSize.ToString(),
                ["viewScale"] = PlanVector(mount.View.transform.lossyScale), ["corpulence"] = mount.View.Corpulence,
                ["level"] = mount.Descriptor.Progression.CharacterLevel, ["hp"] = mount.HPLeft,
                ["species"] = SupportedMountedProfiles.Resolve(mount)?.DisplayName, ["pairProfile"] = profile?.Id,
                ["pairRefusal"] = SupportedMountedProfiles.DescribeRefusal(rider, mount) };
            var mounted = PlanMounted(rider);
            row["mounted"] = mounted;
            if (!mounted) return row;
            var pair = relationship.World.ForActor(rider);
            var owner = relationship.World.Registry.FindActive(rider);
            row["pair"] = new JObject { ["id"] = owner.Id.ToString("D"), ["generation"] = owner.Generation };
            row["presentation"] = pair.Relationship.CapturePresentationObservation(false);
            row["poseHealthy"] = pair.Relationship.Runtime.PoseHealthy;
            row["poseFailure"] = pair.Relationship.Runtime.PoseFailure;
            row["poseProfile"] = pair.Relationship.Runtime.PoseProfileId;
            row["footClamps"] = pair.Relationship.Runtime.PoseFootTargetClampCount;
            row["maximumApplyMicroseconds"] = Math.Round(pair.Relationship.Runtime.PoseMaximumApplyMicroseconds, 1);
            row["riderEntityFromMount"] = PlanVector(mount.View.transform.InverseTransformPoint(rider.Position));
            row["riderEntityDistance"] = Math.Round((PlanFlat(rider.Position) - PlanFlat(mount.Position)).magnitude, 4);
            var surface = PlanMountSurface(mount, rider);
            row["seat"] = PlanSeatGeometry(rider, mount, surface);
            if (wholeRig)
            {
                var root = mount.View.transform;
                row["mountBones"] = new JArray(root.GetComponentsInChildren<Transform>(true)
                    .Where(node => !node.name.StartsWith("Locator", StringComparison.Ordinal) && !node.IsChildOf(rider.View.transform)).Take(120)
                    .Select(node => new JArray(node.name, node.parent?.name, Math.Round(root.InverseTransformPoint(node.position).x, 3),
                        Math.Round(root.InverseTransformPoint(node.position).y, 3), Math.Round(root.InverseTransformPoint(node.position).z, 3))));
                if (surface.Length != 0)
                {
                    var minimum = surface.Min(point => point.z); var maximum = surface.Max(point => point.z);
                    var slices = new JArray();
                    for (var z = (float)Math.Ceiling(minimum * 10f) / 10f; z <= maximum; z += 0.1f)
                    {
                        var cut = new PlanSurfaceCut(surface, z, 0.05f);
                        if (cut.Count != 0) slices.Add(new JArray(Math.Round(z, 2), Math.Round(cut.Top, 3), Math.Round(cut.Centre, 3),
                            Math.Round(cut.HalfWidthAt(cut.Top - 0.10f), 3), Math.Round(cut.HalfWidthAt(cut.Top - 0.30f), 3), cut.Count));
                    }
                    row["mountSlicesZTopCentreWidth10Width30Count"] = slices;
                }
            }
            return row;
        }

        // Everything measured between two seat observations: only a mounted bareback pair, every sixth frame.
        private sealed class PlanSeatWatch
        {
            internal int Frames, Moving, Acting;
            internal float MinimumHipsAboveSurface = float.MaxValue, MaximumHipsAboveSurface = float.MinValue, MinimumKneeOutside = float.MaxValue,
                MinimumFootOutside = float.MaxValue, MaximumRootDistance, MaximumDeclaredTopError;
            internal string WorstHips, WorstKnee, WorstFoot, Fault;
            internal string Step; internal double StepStarted; internal int StepShots;
            internal JObject Report() => new JObject { ["frames"] = Frames, ["moving"] = Moving, ["acting"] = Acting, ["fault"] = Fault,
                ["minimumHipsAboveSurface"] = Frames == 0 ? (double?)null : Math.Round(MinimumHipsAboveSurface, 4), ["maximumHipsAboveSurface"] = Frames == 0 ? (double?)null : Math.Round(MaximumHipsAboveSurface, 4),
                ["minimumKneeOutside"] = Frames == 0 ? (double?)null : Math.Round(MinimumKneeOutside, 4), ["minimumFootOutside"] = Frames == 0 ? (double?)null : Math.Round(MinimumFootOutside, 4),
                ["maximumDeclaredTopError"] = Math.Round(MaximumDeclaredTopError, 4), ["maximumRiderEntityDistance"] = Math.Round(MaximumRootDistance, 4),
                ["worstHips"] = WorstHips, ["worstKnee"] = WorstKnee, ["worstFoot"] = WorstFoot };
        }

        // Called from every waiting frame of the plan. It never orders anything and never fails the plan: a fault is recorded.
        private void PlanSeatTick()
        {
            if (planTrace == null) return;
            try
            {
                var rider = PlanMountedRider();
                var mount = rider == null ? null : PlanMountOf(rider);
                if (rider == null || mount?.View == null || rider.View?.CharacterAvatar == null || SupportedMountedProfiles.Resolve(mount)?.Bareback == null) return;
                var watch = planSeatWatch ?? (planSeatWatch = new PlanSeatWatch());
                var step = planTrace.Step;
                if (watch.Step != step) { watch.Step = step; watch.StepStarted = elapsedSeconds; watch.StepShots = 0; }
                var moving = mount.View.AgentASP != null && mount.View.AgentASP.Speed > 0.05f;
                var acting = !mount.Commands.Empty || !rider.Commands.Empty;
                if (Time.frameCount % 6 == 0)
                {
                    var seat = PlanSeatGeometry(rider, mount, PlanMountSurface(mount, rider));
                    if (seat["hipsAboveSurface"].Type == JTokenType.Null || seat["leftKneeOutside"].Type == JTokenType.Null || seat["leftFootOutside"].Type == JTokenType.Null ||
                        seat["rightKneeOutside"].Type == JTokenType.Null || seat["rightFootOutside"].Type == JTokenType.Null) { if (watch.Fault == null) watch.Fault = "no live surface under the seat"; return; }
                    var where = step + "@" + Time.frameCount + (moving ? ":moving" : "") + (acting ? ":acting" : "");
                    watch.Frames++; if (moving) watch.Moving++; if (acting) watch.Acting++;
                    var hips = (float)seat["hipsAboveSurface"];
                    if (hips < watch.MinimumHipsAboveSurface) { watch.MinimumHipsAboveSurface = hips; watch.WorstHips = where; }
                    watch.MaximumHipsAboveSurface = Math.Max(watch.MaximumHipsAboveSurface, hips);
                    var knee = Math.Min((float)seat["leftKneeOutside"], (float)seat["rightKneeOutside"]);
                    if (knee < watch.MinimumKneeOutside) { watch.MinimumKneeOutside = knee; watch.WorstKnee = where; }
                    var foot = Math.Min((float)seat["leftFootOutside"], (float)seat["rightFootOutside"]);
                    if (foot < watch.MinimumFootOutside) { watch.MinimumFootOutside = foot; watch.WorstFoot = where; }
                    if (seat["declaredTopMinusSurface"] != null && seat["declaredTopMinusSurface"].Type != JTokenType.Null) watch.MaximumDeclaredTopError = Math.Max(watch.MaximumDeclaredTopError, Math.Abs((float)seat["declaredTopMinusSurface"]));
                    watch.MaximumRootDistance = Math.Max(watch.MaximumRootDistance, (PlanFlat(rider.Position) - PlanFlat(mount.Position)).magnitude);
                }
                // Renders of the pair in motion or acting: at most three per step, about half a second apart.
                var since = elapsedSeconds - watch.StepStarted;
                if ((moving || acting) && !planSeatCaptureActive && watch.StepShots < 3 && since >= 0.35 + 0.5 * watch.StepShots)
                {
                    watch.StepShots++;
                    PlanSeatShot(step + "-live" + watch.StepShots, mount, rider, mount, watch.StepShots == 2 ? 45f : 90f, 1.6f, 9f, 26f, 1.0f, false);
                }
            }
            catch (Exception error)
            {
                if (planSeatWatch == null) planSeatWatch = new PlanSeatWatch();
                if (planSeatWatch.Fault == null) planSeatWatch.Fault = error.GetType().Name + ": " + error.Message;
            }
        }

        private void PlanSeatShot(string name, UnitEntityData focus, UnitEntityData rider, UnitEntityData mount, float yaw, float height, float distance, float fieldOfView,
            float look, bool frameRider, bool ordinaryCamera = false)
        {
            var runner = UnityModManager.UI.Instance;
            if (runner == null) throw new InvalidOperationException("No end-of-frame runner for a seat render");
            planSeatCaptureActive = true;
            runner.StartCoroutine(Sprint5Fixture.Capture(request.EvidenceRoot, planSeatShots, "bareback-" + name, focus, rider, mount, yaw, height, distance, fieldOfView,
                () => planSeatCaptureActive = false, look, frameRider ? 0.03f : 0.004f, frameRider, true, ordinaryCamera));
        }

        private IEnumerator PlanSeatShotAndWait(string name, UnitEntityData focus, UnitEntityData rider, UnitEntityData mount, float yaw, float height, float distance, float fieldOfView,
            float look, bool frameRider, bool ordinaryCamera = false)
        {
            yield return PlanWait(() => !planSeatCaptureActive, 20, "an earlier seat render");
            PlanSeatShot(name, focus, rider, mount, yaw, height, distance, fieldOfView, look, frameRider, ordinaryCamera);
            yield return PlanWait(() => !planSeatCaptureActive, 20, "the seat render " + name);
        }

        // observe seat: the label names the renders. A label ending in "-rig" also records the mount's bones and surface slices.
        private IEnumerator PlanSeat(string label, UnitEntityData[] units, JObject result)
        {
            var rows = new JArray();
            result["seat"] = rows;
            var first = planSeatShots.Count;
            foreach (var rider in units.Where(unit => unit.Descriptor.Pet != null || PlanMounted(unit)).Where(unit => PlanMountOf(unit) == null || ReferenceEquals(relationship.World.Registry.FindActive(unit).Rider, unit)))
            {
                var row = PlanSeatRow(rider, label.EndsWith("-rig", StringComparison.Ordinal));
                rows.Add(row);
                // A label ending in "-quick" keeps four renders: both sides whole, both sides close.
                var quick = label.EndsWith("-quick", StringComparison.Ordinal);
                var mount = rider.Descriptor.Pet;
                if (mount?.View == null) continue;
                var mounted = (bool?)row["mounted"] == true;
                var tall = mount.View.transform.lossyScale.y;
                var name = label + "-" + PlanName(rider);
                var distance = 7f * Math.Max(1f, tall);
                // The whole pair from both sides, a front and a rear quarter, then the rider's legs close, then what a player sees.
                yield return PlanSeatShotAndWait(name + "-side", mount, rider, mount, 90f, 1.4f * tall, distance, 26f, 1.0f * tall, false);
                yield return PlanSeatShotAndWait(name + "-other", mount, rider, mount, 270f, 1.4f * tall, distance, 26f, 1.0f * tall, false);
                if (!quick)
                {
                    yield return PlanSeatShotAndWait(name + "-front", mount, rider, mount, 35f, 1.7f * tall, distance, 26f, 1.0f * tall, false);
                    yield return PlanSeatShotAndWait(name + "-rear", mount, rider, mount, 150f, 2.0f * tall, distance, 26f, 1.0f * tall, false);
                }
                if (mounted)
                {
                    yield return PlanSeatShotAndWait(name + "-close-side", mount, rider, mount, 90f, 0.3f, 3.2f, 30f, 0.0f, true);
                    yield return PlanSeatShotAndWait(name + "-close-other", mount, rider, mount, 270f, 0.3f, 3.2f, 30f, 0.0f, true);
                    if (!quick) yield return PlanSeatShotAndWait(name + "-close-front", mount, rider, mount, 20f, 0.8f, 3.2f, 30f, 0.0f, true);
                }
                if (!quick) yield return PlanSeatShotAndWait(name + "-play", mount, rider, mount, 0f, 0f, 0f, 26f, 0f, false, true);
            }
            yield return PlanWait(() => !planSeatCaptureActive, 20, "the last seat render");
            result["sinceLast"] = planSeatWatch?.Report();
            planSeatWatch = null;
            result["shots"] = new JArray(planSeatShots.Skip(first).Select(shot => new JObject { ["name"] = shot["name"], ["file"] = shot["file"], ["sha256"] = shot["sha256"],
                ["clear"] = shot["clear"], ["silhouette"] = shot["silhouette"], ["error"] = shot["error"], ["seat"] = shot["seat"] }));
        }
    }
}
