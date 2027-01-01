using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using KingmakerMountedCombat.Domain;
using Kingmaker.EntitySystem.Entities;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // Stock companion seat evidence: the rider's own drawn body against the mount's drawn skin.
    // A joint or the middle of a bone can lie outside a coat while the boot around it is inside. So every vertex of the
    // rider's baked meshes (body, clothes, armour, boots, and the carried meshes that can be read) is placed in the mount's
    // frame and asked how deep it lies under the mount's baked skin. Fixture evidence only; never ordinary play.
    internal sealed partial class RuntimeAutomationHost
    {
        // One mount mesh on two grids, so that a point is tested along the axes only. Each mesh is closed on its own;
        // two overlapping meshes (a body and a coat shell) would cancel each other's crossings if they were merged.
        private sealed class PlanSkinGrid
        {
            private const float Cell = 0.08f;
            private readonly Vector3[] points;
            private readonly int[] triangles;
            internal void CoverWith(BootCover cover) => cover.Add(PlanFloats(points), triangles);
            private readonly Dictionary<long, List<int>> above = new Dictionary<long, List<int>>();
            private readonly Dictionary<long, List<int>> beside = new Dictionary<long, List<int>>();
            internal readonly Vector3 Minimum, Maximum;
            internal readonly int TriangleCount;

            internal PlanSkinGrid(Vector3[] points, int[] triangles)
            {
                this.points = points; this.triangles = triangles; TriangleCount = triangles.Length / 3;
                Minimum = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue); Maximum = new Vector3(float.MinValue, float.MinValue, float.MinValue);
                foreach (var point in points) { Minimum = Vector3.Min(Minimum, point); Maximum = Vector3.Max(Maximum, point); }
                for (var index = 0; index + 2 < triangles.Length; index += 3)
                {
                    var a = points[triangles[index]]; var b = points[triangles[index + 1]]; var c = points[triangles[index + 2]];
                    Insert(above, index, Math.Min(a.x, Math.Min(b.x, c.x)), Math.Max(a.x, Math.Max(b.x, c.x)), Math.Min(a.z, Math.Min(b.z, c.z)), Math.Max(a.z, Math.Max(b.z, c.z)));
                    Insert(beside, index, Math.Min(a.y, Math.Min(b.y, c.y)), Math.Max(a.y, Math.Max(b.y, c.y)), Math.Min(a.z, Math.Min(b.z, c.z)), Math.Max(a.z, Math.Max(b.z, c.z)));
                }
            }

            private static int CellOf(float value) => Mathf.FloorToInt(value / Cell);
            private static long Key(int first, int second) => ((long)first << 32) ^ (uint)second;
            private static void Insert(Dictionary<long, List<int>> grid, int triangle, float firstLow, float firstHigh, float secondLow, float secondHigh)
            {
                for (var first = CellOf(firstLow); first <= CellOf(firstHigh); first++)
                    for (var second = CellOf(secondLow); second <= CellOf(secondHigh); second++)
                    {
                        List<int> cell;
                        if (!grid.TryGetValue(Key(first, second), out cell)) grid[Key(first, second)] = cell = new List<int>();
                        cell.Add(triangle);
                    }
            }

            // The skin's crossings of the line through the point along one axis (1: up and down, 0: right and left):
            // how many lie on each side and how near the nearest one is.
            private void Cross(Vector3 point, int axis, out int ahead, out float aheadNearest, out int behind, out float behindNearest)
            {
                ahead = behind = 0; aheadNearest = behindNearest = float.MaxValue;
                var first = axis == 1 ? point.x : point.y; var second = point.z; var along = axis == 1 ? point.y : point.x;
                List<int> cell;
                if (!(axis == 1 ? above : beside).TryGetValue(Key(CellOf(first), CellOf(second)), out cell)) return;
                foreach (var index in cell)
                {
                    var a = points[triangles[index]]; var b = points[triangles[index + 1]]; var c = points[triangles[index + 2]];
                    float a1 = axis == 1 ? a.x : a.y, b1 = axis == 1 ? b.x : b.y, c1 = axis == 1 ? c.x : c.y;
                    var det = (b.z - c.z) * (a1 - c1) + (c1 - b1) * (a.z - c.z);
                    if (det > -1e-12f && det < 1e-12f) continue;
                    var u = ((b.z - c.z) * (first - c1) + (c1 - b1) * (second - c.z)) / det;
                    var v = ((c.z - a.z) * (first - c1) + (a1 - c1) * (second - c.z)) / det;
                    // A line exactly through an edge or a vertex can be counted twice or not at all: an exact tie of floats, one vertex's parity.
                    if (u < 0f || v < 0f || u + v >= 1f) continue;
                    float a2 = axis == 1 ? a.y : a.x, b2 = axis == 1 ? b.y : b.x, c2 = axis == 1 ? c.y : c.x;
                    var hit = u * a2 + v * b2 + (1f - u - v) * c2;
                    if (hit > along) { ahead++; aheadNearest = Math.Min(aheadNearest, hit - along); }
                    else { behind++; behindNearest = Math.Min(behindNearest, along - hit); }
                }
            }

            // How deep a point lies under this skin, in the mount's own units: zero outside. Inside means an odd number of
            // crossings above, below, to the right and to the left; the depth is the shortest of those four ways out.
            internal float Depth(Vector3 point)
            {
                if (point.x <= Minimum.x || point.y <= Minimum.y || point.z <= Minimum.z || point.x >= Maximum.x || point.y >= Maximum.y || point.z >= Maximum.z) return 0f;
                int up, down, right, left; float upNear, downNear, rightNear, leftNear;
                Cross(point, 1, out up, out upNear, out down, out downNear);
                if ((up & 1) == 0 || (down & 1) == 0) return 0f;
                Cross(point, 0, out right, out rightNear, out left, out leftNear);
                if ((right & 1) == 0 || (left & 1) == 0) return 0f;
                return Math.Min(Math.Min(upNear, downNear), Math.Min(rightNear, leftNear));
            }
        }

        // Every skinned mesh of the mount, baked in this frame's pose, each on its own grid, in the mount root's frame.
        private static List<PlanSkinGrid> PlanMountSkins(UnitEntityData mount, UnitEntityData rider) => PlanMountSkins(mount, rider, out _, out _);
        private static List<PlanSkinGrid> PlanMountSkins(UnitEntityData mount, UnitEntityData rider, out int failed, out JArray small)
        {
            failed = 0; small = new JArray();   // small: skins too little to be judged by, told by name and size
            var root = mount.View.transform;
            var skins = new List<PlanSkinGrid>();
            foreach (var renderer in mount.View.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(value => !MountSaddleService.IsSaddle(value))
                .Where(value => value.enabled && value.sharedMesh != null && (rider?.View == null || !value.transform.IsChildOf(rider.View.transform))))
            {
                var mesh = new Mesh();
                try
                {
                    renderer.BakeMesh(mesh);
                    var toWorld = Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                    var points = mesh.vertices.Select(vertex => root.InverseTransformPoint(toWorld.MultiplyPoint3x4(vertex))).ToArray();
                    if (points.Length >= 200) skins.Add(new PlanSkinGrid(points, mesh.triangles)); else if (points.Length != 0) small.Add(renderer.name + " " + points.Length);
                }
                catch (Exception) { failed++; }
                finally { UnityEngine.Object.Destroy(mesh); }
            }
            return skins;
        }

        private static float[] PlanFloats(Vector3[] points)
        {
            var floats = new float[3 * points.Length];
            for (var index = 0; index < points.Length; index++) { floats[3 * index] = points[index].x; floats[3 * index + 1] = points[index].y; floats[3 * index + 2] = points[index].z; }
            return floats;
        }

        // The animal's drawn skin and its drawn saddle, as one surface that can hide a boot (plan small-enlarged). Without its saddle there is nothing to judge.
        private static BootCover PlanBootCover(UnitEntityData mount, List<PlanSkinGrid> skins, out int leather)
        {
            var root = mount.View.transform; var cover = new BootCover(); foreach (var skin in skins) skin.CoverWith(cover);
            leather = -cover.Faces;
            foreach (var renderer in mount.View.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(value => value.enabled && value.sharedMesh != null && MountSaddleService.IsSaddle(value)))
            {
                var mesh = new Mesh();
                try
                {
                    renderer.BakeMesh(mesh); var toWorld = Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                    cover.Add(PlanFloats(mesh.vertices.Select(vertex => root.InverseTransformPoint(toWorld.MultiplyPoint3x4(vertex))).ToArray()), mesh.triangles);
                }
                finally { UnityEngine.Object.Destroy(mesh); }
            }
            leather += cover.Faces;
            return cover;
        }

        // Where the older fixed seats hang from, sideways in the mount's own frame: the live source bone under the Horse's animated seat, the
        // rider's own root on the Mammoth. The offline reader takes the two hands' mirror places about the same point (MirroredSeatChecks.ps1).
        private static Vector3 PlanSeatFrom(UnitEntityData rider, UnitEntityData mount)
        {
            var root = mount.View.transform; var adapter = rider.View.GetComponent<MountedRiderPoseAdapter>();
            if (adapter == null || string.IsNullOrEmpty(adapter.SeatCalibrationKind) || adapter.SeatCalibrationKind == "none") return root.InverseTransformPoint(rider.View.transform.position);
            var source = Sprint5Fixture.Bone(root, SupportedMountedProfiles.Resolve(rider, mount)?.SourceAnchorName ?? "none");
            if (source == null) throw new InvalidOperationException("the seat's source bone is missing");
            return root.InverseTransformPoint(source.position);
        }

        // Where the rider's own leg bones are along the mount's own axes, in metres of the world whatever size the mount has grown to: the middle of the hips from the place the seat hangs from, then each named knee,
        // foot and toe, left and right, from the middle of the hips. Null when a named bone is missing: nothing stands in for it.
        private static JArray PlanLegPlaces(UnitEntityData rider, UnitEntityData mount)
        {
            var root = mount.View.transform; var avatar = rider.View.CharacterAvatar.transform;
            var bones = new[] { "L_Up_leg", "R_Up_leg", "L_leg", "R_leg", "L_foot", "R_foot" }.Select(name => Sprint5Fixture.Bone(avatar, name)).ToList();
            if (bones.Any(value => value == null)) return null;
            foreach (var side in new[] { "L_toe", "R_toe" })
            {
                var under = bones[side == "L_toe" ? 4 : 5].GetComponentsInChildren<Transform>(true).Where(value => value.name == side || value.name == side + "_ADJ").ToArray();
                var toe = under.FirstOrDefault(value => value.name == side) ?? under.FirstOrDefault();
                if (toe == null) return null;
                bones.Add(toe);
            }
            var at = bones.Select(value => root.InverseTransformPoint(value.position)).ToArray();
            var between = 0.5f * (at[0] + at[1]); var places = new List<Vector3> { between - PlanSeatFrom(rider, mount) };
            places.AddRange(at.Skip(2).Select(value => value - between));
            var size = root.lossyScale; places = places.Select(value => Vector3.Scale(value, new Vector3(Math.Abs(size.x), Math.Abs(size.y), Math.Abs(size.z)))).ToList();
            return new JArray(places.SelectMany(value => new[] { value.x, value.y, value.z }).Select(value => (object)Math.Round(value, 4)).ToArray());
        }

        // Only the left-handed riders' own plans measure both hands (cavalier-plans/left-*.json); every other plan's evidence and work stay as they are.
        private bool PlanComparesHands => ((string)planDocument?["name"])?.StartsWith("left-", StringComparison.Ordinal) == true;

        private static float PlanSegmentDistance(Vector3 point, Vector3 from, Vector3 to)
        {
            var along = to - from; var length = along.sqrMagnitude;
            var t = length < 1e-8f ? 0f : Mathf.Clamp01(Vector3.Dot(point - from, along) / length);
            return (point - (from + along * t)).magnitude;
        }

        private sealed class PlanMeshPart
        {
            internal int Inside, Over2, Over5;
            internal float Deepest;
            internal Vector3 DeepestAt;
            internal JObject Report() => new JObject { ["inside"] = Inside, ["over2cm"] = Over2, ["over5cm"] = Over5, ["deepest"] = Math.Round(Deepest, 4),
                ["deepestAt"] = Inside == 0 ? null : PlanVector(DeepestAt) };
        }

        // The rider's drawn meshes against the mount's drawn skin, in this frame's pose. Depths are world metres.
        //  - thigh, shin, boot: the vertices moved mainly by those bones of either leg (their largest skin weight); upper: every
        //    other skinned vertex (the torso, the arms, and gear with bones of its own: a scabbard, a skirt's flaps, a cloak);
        //    carried: readable meshes that are not skinned (weapons, packs).
        //  - byBone names the deepest vertices by the bone that moves them, so that a scabbard is told from the leg beside it.
        //  - The game merges the body into one mesh whose weights cannot be read, so the body is skinned here from its own source parts
        //    (Sprint5BootObservation.DrawnBody) and held against the baked merged mesh: bodyCheck. If that fails, the baked body is
        //    sorted by the nearest bone and byNearest counts it. Other skinned meshes without readable weights count as upper.
        //  - otherHand, on the older fixed seats only: the same drawn shins and boots mirrored to the other side of what the seat hangs from,
        //    against the same skin. A left-handed body is the exact mirror image of the right-handed one, so this is how deep the other hand's
        //    legs lie at this very instant. Two watches of two riders never see the same moment of the animal's and the rider's motion.
        private JObject PlanRiderMesh(UnitEntityData rider, UnitEntityData mount)
        {
            var result = new JObject();
            try
            {
                var root = mount.View.transform; var avatar = rider.View.CharacterAvatar.transform;
                int mountSkinsLost; JArray smallSkins; var skins = PlanMountSkins(mount, rider, out mountSkinsLost, out smallSkins);
                var scale = Math.Abs(root.lossyScale.y);
                result["mountMeshes"] = skins.Count; result["mountTriangles"] = skins.Sum(skin => skin.TriangleCount);
                if (skins.Count == 0) { result["fault"] = "no mount skin could be baked"; return result; }
                Func<string, Transform> bone = name => Sprint5Fixture.Bone(avatar, name);
                var pelvis = bone("Pelvis"); var head = bone("Head");
                var hips = new[] { bone("L_Up_leg"), bone("R_Up_leg") }; var knees = new[] { bone("L_leg"), bone("R_leg") }; var feet = new[] { bone("L_foot"), bone("R_foot") };
                if (pelvis == null || hips.Any(value => value == null) || knees.Any(value => value == null) || feet.Any(value => value == null)) { result["fault"] = "the rider's leg bones are missing"; return result; }
                Func<Transform, Vector3> local = value => root.InverseTransformPoint(value.position);
                var pelvisAt = local(pelvis); var headAt = head != null ? local(head) : pelvisAt + Vector3.up * 0.6f / scale;
                var hipAt = hips.Select(local).ToArray(); var kneeAt = knees.Select(local).ToArray(); var footAt = feet.Select(local).ToArray();
                // The boot runs from the ankle to the toe bone where the rig has one, else a sixth of the shin ahead of the ankle.
                var toeAt = feet.Select((foot, side) => foot.childCount > 0 ? local(foot.GetChild(0)) : footAt[side] + root.InverseTransformDirection(mount.View.transform.forward) * (kneeAt[side] - footAt[side]).magnitude / 6f).ToArray();

                // Self-check of the skin test: the spine bone the seat rides on lies inside the animal; a point under the belly, between
                // the legs and inside the animal's bounds, does not. A fixed seat has no measured back: there it is the bone the seat hangs from.
                var spine = Sprint5Fixture.Bone(root, PlanSeatedBack(rider, mount)?.AnchorBoneName ?? SupportedMountedProfiles.Resolve(rider, mount)?.SourceAnchorName ?? "none");
                if (spine != null)
                {
                    var spineAt = root.InverseTransformPoint(spine.position);
                    var floor = skins.Min(skin => skin.Minimum.y);
                    // A bone exactly on the middle seam of a mirrored mesh sends the test's upward line along the seam's own edges, which
                    // miscounts the crossings; the same question a few millimetres beside the seam does not.
                    var probes = new[] { spineAt, spineAt + new Vector3(0.004f, 0f, 0.003f), spineAt + new Vector3(-0.004f, 0f, -0.003f) };
                    result["skinCheck"] = new JObject { ["spineBoneDepth"] = Math.Round(skins.Max(skin => probes.Max(probe => skin.Depth(probe))) * scale, 4),
                        ["underBellyDepth"] = Math.Round(skins.Max(skin => skin.Depth(new Vector3(spineAt.x, floor + 0.05f, spineAt.z))) * scale, 4) };
                }

                var otherHand = PlanComparesHands && PlanSeatedBack(rider, mount) == null ? new Dictionary<string, float> { { "shin", 0f }, { "boot", 0f } } : null;
                var middle = otherHand == null ? 0f : PlanSeatFrom(rider, mount).x;
                // The animal is not the same on both sides, so a mirrored place is another place on it. samePlace asks what a left-handed body would show where the
                // right-handed one sits, not mirrored: this left-handed body moved across, or this right-handed one turned about its own hips. A question, no seat.
                var samePlace = otherHand == null ? null : new Dictionary<string, float> { { "shin", 0f }, { "boot", 0f } };
                var hipMiddle = 0.5f * (hipAt[0].x + hipAt[1].x); var leftHanded = rider.View.CharacterAvatar.Mirror;
                var parts = new Dictionary<string, PlanMeshPart> { { "thigh", new PlanMeshPart() }, { "shin", new PlanMeshPart() }, { "boot", new PlanMeshPart() },
                    { "upper", new PlanMeshPart() }, { "carried", new PlanMeshPart() } };
                int vertices = 0, meshes = 0, unreadable = 0, byNearest = 0, skinsUnread = 0, legsUnweighted = 0;
                var byBone = new Dictionary<string, float>();
                // How thick this body's own legs are drawn: every vertex of a leg class by its distance from that bone's line (world metres).
                // Drawn points below each knee, left and right: a leg the game left on another bone counts none on its side. Shin and boot apart as well: a whole shin
                // must not stand for a boot of which nothing was measured.
                var below = new int[2]; var shinPoints = new int[2]; var bootPoints = new int[2];
                var thickness = new Dictionary<string, List<float>> { { "thigh", new List<float>() }, { "shin", new List<float>() }, { "boot", new List<float>() } };
                Func<Transform, string> classOf = moved =>
                {
                    // The skin hangs on helper bones under the leg's own (L_leg_ADJ, L_Ankle_ADJ): the nearest leg bone above decides.
                    // The flaps of a skirt or coat hang under the hips and thighs with bones of their own.
                    if (moved == null || moved.name.IndexOf("Sceart", StringComparison.OrdinalIgnoreCase) >= 0) return "upper";
                    for (var up = moved; up != null && up != avatar && up != pelvis; up = up.parent)
                    {
                        if (feet.Contains(up)) return "boot";
                        if (knees.Contains(up)) return "shin";
                        if (hips.Contains(up)) return "thigh";
                    }
                    return "upper";
                };
                var boots = PlanSeatSampling.WatchesBoots((string)planDocument?["name"]) ? new[] { new List<float[]>(), new List<float[]>() } : null;
                float nearHead = float.MaxValue, nearKnee = float.MaxValue, nearFoot = float.MaxValue;
                // movers: the bone that moves each point, or null where only the nearest bone can decide.
                Action<Vector3[], bool, Transform[]> measure = (points, skinned, movers) =>
                {
                    meshes++; vertices += points.Length;
                    var weighted = skinned && movers != null;
                    if (skinned && !weighted) byNearest++;
                    for (var index = 0; index < points.Length; index++)
                    {
                        var point = points[index];
                        if (skinned)
                        {
                            nearHead = Math.Min(nearHead, (point - headAt).sqrMagnitude);
                            nearKnee = Math.Min(nearKnee, Math.Max((point - kneeAt[0]).sqrMagnitude, 0f)); nearFoot = Math.Min(nearFoot, (point - footAt[0]).sqrMagnitude);
                        }
                        if (weighted)
                        {
                            var part0 = classOf(movers[index]);
                            if (boots != null && part0 == "boot") boots[movers[index].IsChildOf(feet[0]) ? 0 : 1].Add(new[] { point.x, point.y, point.z });
                            if (part0 == "shin" || part0 == "boot")
                                for (var side = 0; side < 2; side++) if (movers[index].IsChildOf(knees[side])) { below[side]++; (part0 == "shin" ? shinPoints : bootPoints)[side]++; }
                            if (part0 != "upper")
                                thickness[part0].Add(scale * Math.Min(
                                    part0 == "thigh" ? PlanSegmentDistance(point, hipAt[0], kneeAt[0]) : part0 == "shin" ? PlanSegmentDistance(point, kneeAt[0], footAt[0]) : PlanSegmentDistance(point, footAt[0], toeAt[0]),
                                    part0 == "thigh" ? PlanSegmentDistance(point, hipAt[1], kneeAt[1]) : part0 == "shin" ? PlanSegmentDistance(point, kneeAt[1], footAt[1]) : PlanSegmentDistance(point, footAt[1], toeAt[1])));
                        }
                        float otherBefore;
                        if (otherHand != null && weighted && otherHand.TryGetValue(classOf(movers[index]), out otherBefore))
                        {
                            var across = new Vector3(2f * middle - point.x, point.y, point.z);
                            foreach (var skin in skins) otherBefore = Math.Max(otherBefore, skin.Depth(across) * scale);
                            otherHand[classOf(movers[index])] = otherBefore;
                            var moved = new Vector3(leftHanded ? point.x + 2f * (middle - hipMiddle) : 2f * hipMiddle - point.x, point.y, point.z);
                            foreach (var skin in skins) samePlace[classOf(movers[index])] = Math.Max(samePlace[classOf(movers[index])], skin.Depth(moved) * scale);
                        }
                        var depth = 0f;
                        foreach (var skin in skins) depth = Math.Max(depth, skin.Depth(point));
                        if (depth <= 0f) continue;
                        var name = "carried";
                        if (weighted)
                        {
                            var moved = movers[index];
                            name = classOf(moved);
                            float before; var key = moved == null ? "?" : moved.name;
                            if (!byBone.TryGetValue(key, out before) || depth * scale > before) byBone[key] = depth * scale;
                        }
                        else if (skinned)
                        {
                            var best = PlanSegmentDistance(point, pelvisAt, headAt); name = "upper";
                            for (var side = 0; side < 2; side++)
                            {
                                var thigh = PlanSegmentDistance(point, hipAt[side], kneeAt[side]); if (thigh < best) { best = thigh; name = "thigh"; }
                                var shin = PlanSegmentDistance(point, kneeAt[side], footAt[side]); if (shin < best) { best = shin; name = "shin"; }
                                var boot = PlanSegmentDistance(point, footAt[side], toeAt[side]); if (boot < best) { best = boot; name = "boot"; }
                            }
                        }
                        var part = parts[name]; var world = depth * scale;
                        part.Inside++; if (world > 0.02f) part.Over2++; if (world > 0.05f) part.Over5++;
                        if (world > part.Deepest) { part.Deepest = world; part.DeepestAt = point; }
                    }
                };
                var body = rider.View.CharacterAvatar; var merged = body.Renderers.Where(value => value != null).ToArray();
                Transform[] bodyMovers; int expected;
                var drawnBody = Sprint5BootObservation.DrawnBody(body, out bodyMovers, out expected);
                var bodySkinned = drawnBody != null && drawnBody.Length == expected && drawnBody.Length != 0;
                var baked = new List<Vector3>();
                if (bodySkinned) measure(drawnBody.Select(value => root.InverseTransformPoint(value)).ToArray(), true, bodyMovers);
                foreach (var renderer in rider.View.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(value => value.enabled && value.sharedMesh != null))
                {
                    var mesh = new Mesh();
                    try
                    {
                        renderer.BakeMesh(mesh);
                        var toWorld = Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                        var world = mesh.vertices.Select(vertex => toWorld.MultiplyPoint3x4(vertex)).ToArray();
                        if (merged.Contains(renderer))
                        {
                            baked.AddRange(world);
                            if (!bodySkinned) measure(world.Select(value => root.InverseTransformPoint(value)).ToArray(), true, null);
                            continue;
                        }
                        var bones = renderer.bones; var weights = renderer.sharedMesh.isReadable ? renderer.sharedMesh.boneWeights : null;
                        var moversOf = Enumerable.Range(0, world.Length).Select(index =>
                        {
                            var bone0 = weights != null && index < weights.Length ? Sprint5BootObservation.Heaviest(weights[index]) : -1;
                            return bone0 >= 0 && bones != null && bone0 < bones.Length ? bones[bone0] : renderer.rootBone;
                        }).ToArray();
                        // A mesh of its own without a readable weight for every vertex hangs from its root bone; it is gear, never a leg. One that lies mostly along the shins and
                        // the feet is a leg's own cover, and nobody can say then which hand's leg it is.
                        if ((weights == null || weights.Length != world.Length) && world.Count(value =>
                        {
                            var at = root.InverseTransformPoint(value); var low = Math.Min(Math.Min(PlanSegmentDistance(at, kneeAt[0], footAt[0]), PlanSegmentDistance(at, footAt[0], toeAt[0])), Math.Min(PlanSegmentDistance(at, kneeAt[1], footAt[1]), PlanSegmentDistance(at, footAt[1], toeAt[1])));
                            return low < Math.Min(PlanSegmentDistance(at, pelvisAt, headAt), Math.Min(PlanSegmentDistance(at, hipAt[0], kneeAt[0]), PlanSegmentDistance(at, hipAt[1], kneeAt[1])));
                        }) * 2 > world.Length) legsUnweighted++;
                        if (weights == null) moversOf = moversOf.Select(value => classOf(value) == "upper" ? value : null).ToArray();
                        measure(world.Select(value => root.InverseTransformPoint(value)).ToArray(), true, moversOf);
                    }
                    catch (Exception) { unreadable++; skinsUnread++; }
                    finally { UnityEngine.Object.Destroy(mesh); }
                }
                foreach (var filter in rider.View.GetComponentsInChildren<MeshFilter>(false).Where(value => value.sharedMesh != null && value.GetComponent<MeshRenderer>()?.enabled == true))
                {
                    if (!filter.sharedMesh.isReadable) { unreadable++; continue; }
                    try { measure(filter.sharedMesh.vertices.Select(vertex => root.InverseTransformPoint(filter.transform.TransformPoint(vertex))).ToArray(), false, null); }
                    catch (Exception) { unreadable++; }
                }
                // The skinned source parts against the baked merged mesh: the farthest of forty spread points from its nearest baked vertex.
                var farthest = 0f; var step = Math.Max(1, (drawnBody?.Length ?? 0) / 40);
                if (bodySkinned && baked.Count != 0)
                    for (var index = 0; index < drawnBody.Length; index += step) { var at = drawnBody[index]; farthest = Math.Max(farthest, baked.Min(value => (value - at).sqrMagnitude)); }
                result["bodyCheck"] = new JObject { ["skinned"] = bodySkinned, ["points"] = drawnBody?.Length ?? 0, ["merged"] = expected, ["baked"] = baked.Count,
                    ["farthestFromBaked"] = bodySkinned && baked.Count != 0 ? new JValue(Math.Round(Math.Sqrt(farthest), 4)) : JValue.CreateNull() };
                result["meshes"] = meshes; result["vertices"] = vertices; result["unreadable"] = unreadable; result["byNearest"] = byNearest; result["unweightedLegs"] = legsUnweighted; result["unreadSkins"] = skinsUnread; result["lostMountSkins"] = mountSkinsLost; result["smallMountSkins"] = smallSkins;
                result["byBone"] = new JObject(byBone.OrderByDescending(entry => entry.Value).Take(8).Select(entry => new JProperty(entry.Key, Math.Round(entry.Value, 4))));
                // The bake is believed only when it puts drawn vertices where the rider's own bones are (world metres).
                result["bakeCheck"] = new JObject { ["nearestToHead"] = PlanMeasure((float)Math.Sqrt(nearHead) * scale), ["nearestToKnee"] = PlanMeasure((float)Math.Sqrt(nearKnee) * scale),
                    ["nearestToFoot"] = PlanMeasure((float)Math.Sqrt(nearFoot) * scale) };
                foreach (var part in parts) result[part.Key] = part.Value.Report();
                if (boots != null)
                {
                    int leather; var cover = PlanBootCover(mount, skins, out leather); var row = new JObject { ["leather"] = leather, ["coat"] = cover.Faces - leather };
                    for (var side = 0; side < 2; side++)
                    {
                        var seen = cover.Boot(boots[side], footAt[side].x >= footAt[1 - side].x ? 1 : -1, scale);
                        row[side == 0 ? "left" : "right"] = new JObject { ["points"] = (int)seen[0], ["covered"] = (int)seen[1], ["deepest"] = Math.Round(seen[2], 4) };
                    }
                    result["bootCover"] = row;
                }
                if (otherHand != null)
                {
                    // whole: every skin of the mount and every skinned mesh of the rider was read and every vertex classed by the bone that moves it. Otherwise the two hands' depths are not of
                    // the same vertices. legs: the bones themselves, apart from every depth.
                    float clipTime; var clip = PlanLeadingClip(rider, out clipTime);
                    result["otherHand"] = new JObject { ["clip"] = clip, ["clipTime"] = Math.Round(clipTime, 3), ["middle"] = Math.Round(middle, 4), ["whole"] = byNearest == 0 && bodySkinned && skinsUnread == 0 && mountSkinsLost == 0 && legsUnweighted == 0, ["skinsUnread"] = skinsUnread, ["mountSkinsLost"] = mountSkinsLost, ["legsUnweighted"] = legsUnweighted,
                        ["shin"] = Math.Round(otherHand["shin"], 4), ["boot"] = Math.Round(otherHand["boot"], 4), ["samePlaceShin"] = Math.Round(samePlace["shin"], 4), ["samePlaceBoot"] = Math.Round(samePlace["boot"], 4), ["legs"] = PlanLegPlaces(rider, mount) };
                }
                result["pointsBelowKnee"] = new JArray(below[0], below[1]); result["shinPoints"] = new JArray(shinPoints[0], shinPoints[1]); result["bootPoints"] = new JArray(bootPoints[0], bootPoints[1]);
                result["legThickness"] = new JObject(thickness.Select(entry =>
                {
                    var sorted = entry.Value.OrderBy(value => value).ToArray();
                    return new JProperty(entry.Key, sorted.Length == 0 ? null : new JArray(sorted.Length, Math.Round(sorted[sorted.Length / 2], 4), Math.Round(sorted[sorted.Length * 9 / 10], 4)));
                }));
            }
            catch (Exception error) { result["fault"] = error.GetType().Name + ": " + error.Message; }
            return result;
        }

        // Fit tuning (a seat label ending in "-tune"): the same seated pair under other numbers of the same solver, each measured and
        // rendered in the same place. The values are written into the running fixture's one profile object and put back at the end;
        // nothing of this is reachable from play, and a shipped number still comes only from the reviewed profile.
        private static readonly float[][] PlanTuneSettings =
        {
            // boot clearance and leg extension as fractions of the rider's leg, sole drop as a fraction of its hip width
            new[] { 0.05f, 0.97f, 0.45f }, new[] { 0.02f, 0.97f, 0.45f }, new[] { 0.05f, 0.97f, 0.25f }, new[] { 0.05f, 0.97f, 0.65f }, new[] { 0.08f, 0.97f, 0.45f }, new[] { 0.08f, 0.90f, 0f }
        };

        private IEnumerator PlanSeatTune(UnitEntityData rider, UnitEntityData mount, string name, JArray rows)
        {
            var back = SupportedMountedProfiles.Resolve(mount)?.Bareback;
            if (back == null) throw new InvalidOperationException("Only a bareback seat is tuned");
            var clearance = PlanTuneField("BootClearanceFraction"); var extension = PlanTuneField("LegExtension"); var sole = PlanTuneField("SoleDropFraction");
            var shippedClearance = back.BootClearanceFraction; var shippedExtension = back.LegExtension; var shippedSole = back.SoleDropFraction;
            try
            {
                for (var index = 0; index < PlanTuneSettings.Length; index++)
                {
                    clearance.SetValue(back, PlanTuneSettings[index][0]); extension.SetValue(back, PlanTuneSettings[index][1]); sole.SetValue(back, PlanTuneSettings[index][2]);
                    yield return PlanFrames(4);
                    var skin = PlanMountSurface(mount, rider); var seat = PlanSeatGeometry(rider, mount, skin);
                    rows.Add(new JObject { ["clearance"] = back.BootClearanceFraction, ["extension"] = back.LegExtension, ["sole"] = back.SoleDropFraction, ["hips"] = seat["hips"], ["leftKnee"] = seat["leftKnee"],
                        ["leftFoot"] = seat["leftFoot"], ["rightKnee"] = seat["rightKnee"], ["rightFoot"] = seat["rightFoot"], ["bend"] = seat["leftKneeBendDegrees"], ["mesh"] = seat["riderMesh"] });
                    yield return PlanSeatShotAndWait(name + "-t" + index + "-front", mount, rider, mount, 20f, 0.8f, 3.2f, 30f, 0.0f, true);
                    yield return PlanSeatShotAndWait(name + "-t" + index + "-side", mount, rider, mount, 270f, 0.3f, 3.2f, 30f, 0.0f, true);
                }
            }
            finally { clearance.SetValue(back, shippedClearance); extension.SetValue(back, shippedExtension); sole.SetValue(back, shippedSole); }
            rows.Add(new JObject { ["restored"] = back.BootClearanceFraction == shippedClearance && back.LegExtension == shippedExtension && back.SoleDropFraction == shippedSole });
            yield return PlanFrames(4);
        }

        private static FieldInfo PlanTuneField(string property)
        {
            var field = typeof(BarebackSeatProfile).GetField("<" + property + ">k__BackingField", BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null) throw new InvalidOperationException("The bareback profile holds no " + property);
            return field;
        }
    }
}
