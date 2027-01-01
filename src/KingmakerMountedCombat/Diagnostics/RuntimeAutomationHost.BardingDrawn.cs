using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // The act "draw" of the step "barding": the armor as it is drawn on an animal now, by objects and numbers, with pictures where the step asks for them. "by" switches the
    // drawing off for this run ("hidden"), lets every model count as unreadable ("unreadable"), does what switching the mod off does to it ("stopped"), and back ("shown"); it also
    // hides the animal alone for a moment ("apart"), opens the equipment page's figure of it ("figure"), or measures it from now until the next plain look or the next watch, through all that goes on ("watch"). To "count" is to say what is there, without the seconds it takes to measure how it lies.
    internal sealed partial class RuntimeAutomationHost
    {
        private IEnumerator PlanBardingDrawn(Game game, UnitEntityData unit, string how, bool pictures, string id, JObject result)
        {
            if (how == "hidden") BardingAppearanceService.Hidden = true;
            else if (how == "unreadable") BardingAppearanceService.Unreadable = true;
            else if (how == "misfit") BardingAppearanceService.Misfit = unit;
            else if (how == "shown") { BardingAppearanceService.Hidden = false; BardingAppearanceService.Unreadable = false; BardingAppearanceService.Misfit = null; BardingAppearanceService.Current.Show(true); }
            else if (how == "stopped") { BardingAppearanceService.Current.Show(false); result["atOnce"] = BardingMarks(unit.View).Length; }
            else if (how != null && how != "apart" && how != "figure" && how != "watch" && how != "count") throw new InvalidOperationException("Unknown way to draw " + how);
            // The service looks twice a second; the view takes a new part into its list at the end of a frame.
            var asked = Time.unscaledTime;
            while (!BardingDrawnRightly(unit) && Time.unscaledTime - asked < 3f) yield return null;
            result["waited"] = Math.Round(Time.unscaledTime - asked, 3);
            yield return PlanFrames(5);
            var rider = unit.Descriptor.Master.Value;
            if (how == "apart") result["apart"] = BardingApart(unit, rider);
            if (how == "figure") { var figure = new JObject(); result["figure"] = figure; yield return PlanBardingFigure(game, unit, figure); }
            if ((how == null || how == "watch") && planBardingWatch != null) { planBardingWatch.Tell(result, planTrace.Events.Count); planBardingWatch = null; }
            result["drawn"] = BardingDrawn(unit); if (how != "count") result["lies"] = BardingLies(unit);
            result["others"] = new JArray(planUnits.Values.Distinct().Where(other => other != unit && other.Descriptor.IsPet && other.View != null).Select(other => (object)BardingDrawn(other)).ToArray());
            result["service"] = BardingDrawnTotals(); if (how == "count") yield break;
            result["rider"] = PlanMounted(unit) ? BardingAgainstRider(unit, rider) : null;
            result["seat"] = PlanMounted(unit) ? BardingSeat(unit, rider) : null;
            if (how == "watch") planBardingWatch = new BardingRide { Unit = unit, Rider = rider, Read = planTrace.Events.Count, From = planTrace.Events.Count }.Begin(() => PlanMounted(unit), planUnits.Values.Distinct().Where(other => other != unit && other.Descriptor.IsPet).ToArray());
            if (!pictures) yield break;
            var tall = unit.View.transform.lossyScale.y; var distance = 7f * Math.Max(1f, tall); var name = "barding-" + id;
            foreach (var view in new[] { new { Name = "side", Yaw = 90f, High = 1.4f }, new { Name = "front", Yaw = 35f, High = 1.7f }, new { Name = "rear", Yaw = 150f, High = 2.0f } })
                yield return PlanSeatShotAndWait(name + "-" + view.Name, unit, rider, unit, view.Yaw, view.High * tall, distance, 26f, 1.0f * tall, false);
            yield return PlanSeatShotAndWait(name + "-play", unit, rider, unit, 0f, 0f, 0f, 26f, 0f, false, true);
            var first = planSeatShotsReported; planSeatShotsReported = planSeatShots.Count;
            result["shots"] = new JArray(planSeatShots.Skip(first).Select(shot => new JObject { ["name"] = shot["name"], ["file"] = shot["file"], ["sha256"] = shot["sha256"], ["frame"] = shot["frame"], ["error"] = shot["error"] }));
        }

        private static bool BardingDrawnRightly(UnitEntityData unit)
        {
            var look = BardingAppearanceService.Unreadable || BardingAppearanceService.Current.Stopped || ReferenceEquals(BardingAppearanceService.Misfit, unit) || BardingAppearanceService.Current.Refuses(unit.View) ? null : BardingAppearanceService.LookOf(unit); var on = BardingAppearanceService.On(unit.View);
            return look == null ? on == null : on != null && on.Key.Style == look.Style && on.Key.Pattern == look.Pattern && on.AdoptedByView;
        }

        private static BardingBinding[] BardingMarks(Kingmaker.View.UnitEntityView view) => view == null ? new BardingBinding[0] : view.GetComponentsInChildren<BardingBinding>(true).Where(mark => mark.GetComponentInParent<Kingmaker.View.UnitEntityView>() == view).ToArray();

        private static JObject BardingDrawn(UnitEntityData unit)
        {
            var view = unit.View; var look = BardingAppearanceService.LookOf(unit); var on = BardingAppearanceService.On(view); var coat = view == null ? null : RidingDogTackService.BodyRenderer(view, true);
            // Every part under the view that carries the mark, counted without asking the service.
            var marks = BardingMarks(view);
            var row = new JObject
            {
                ["unit"] = unit.UniqueId, ["kind"] = unit.Blueprint.AssetGuid, ["frame"] = Time.frameCount, ["wears"] = unit.Body.Armor.MaybeArmor?.Blueprint.AssetGuid, ["shaped"] = unit.Body.IsPolymorphed,
                ["due"] = look == null ? null : look.Style + "/" + look.Pattern, ["count"] = marks.Length, ["view"] = view == null ? 0 : view.GetInstanceID(), ["strays"] = MountViewParts.Strays(view) + (view == null ? 0 : BardingClicks(view).Count(part => !part.transform.IsChildOf(view.transform))),
                ["theirs"] = BardingTheirs(view), ["size"] = unit.Descriptor.State.Size.ToString(), ["dead"] = unit.Descriptor.State.IsDead,
                ["coat"] = coat == null ? null : new JObject { ["name"] = coat.name, ["points"] = coat.sharedMesh.vertexCount, ["mesh"] = coat.sharedMesh.GetInstanceID(), ["armor"] = BardingAppearanceService.IsBarding(coat), ["material"] = coat.sharedMaterial == null ? 0 : coat.sharedMaterial.GetInstanceID() },
                ["saddle"] = new JObject { ["own"] = MountSaddleService.On(view) != null, ["due"] = MountSaddleService.WearsSaddles(unit) && MountSaddleService.IsDue(unit), ["tack"] = RidingDogTackService.Bindings(view).Length }
            };
            if (on == null) return row;
            var drawn = on.Renderer;
            row["style"] = on.Key.Style + "/" + on.Key.Pattern; row["open"] = on.Key.Saddle; row["points"] = drawn.sharedMesh.vertexCount; row["mesh"] = drawn.sharedMesh.GetInstanceID();
            // Where the fit has this animal's back: each kind's own, also of two kinds with one body.
            var back = BardingAppearanceService.Current.BackOf(on); row["back"] = back == null ? null : new JArray(Math.Round(back.Value.X, 3), Math.Round(back.Value.Y, 3), Math.Round(back.Value.Z, 3));
            row["material"] = drawn.sharedMaterial.GetInstanceID(); row["picture"] = drawn.sharedMaterial.mainTexture == null ? null : drawn.sharedMaterial.mainTexture.name; row["shader"] = drawn.sharedMaterial.shader.name;
            // Blood lies on the coat and the armor of a wounded animal alike, if the game shows blood at all; the service keeps none (StainedCount).
            row["blood"] = new JObject { ["coat"] = coat != null && BardingBloody(coat), ["armor"] = BardingBloody(drawn) };
            row["adopted"] = on.AdoptedByView; row["seen"] = drawn.enabled && drawn.gameObject.activeInHierarchy; row["layer"] = drawn.gameObject.layer == coat?.gameObject.layer;
            row["bones"] = coat != null && drawn.bones.Length == coat.bones.Length && drawn.bones.SequenceEqual(coat.bones) && drawn.rootBone == coat.rootBone;
            row["marked"] = marks.Length == 1 && ReferenceEquals(marks[0], on);
            // How far the drawn armor lies from the drawn coat: its box against the animal's, in the animal's own units.
            var armor = BardingBaked(drawn, view.transform); var skin = coat == null ? null : BardingBaked(coat, view.transform);
            if (skin != null) { row["armorBox"] = BardingBox(armor); row["coatBox"] = BardingBox(skin); }
            return row;
        }

        private static bool BardingBloody(SkinnedMeshRenderer part) => part.sharedMaterial != null && part.sharedMaterial.IsKeywordEnabled("PETRIFICATION_ON");

        // What there is of it in the whole game, so that nothing piles up.
        private static JObject BardingDrawnTotals()
        {
            var service = BardingAppearanceService.Current;
            return new JObject
            {
                ["attachments"] = service.Attachments, ["builds"] = service.MeshBuilds, ["refusals"] = service.Refusals, ["fits"] = service.FitCount, ["pictures"] = service.PictureCount, ["stained"] = service.StainedCount, ["lastFit"] = Math.Round(service.LastFitMilliseconds, 1), ["longest"] = Math.Round(service.LongestLookMilliseconds, 1), ["cleared"] = service.LongestLookCollections,
                ["parts"] = Resources.FindObjectsOfTypeAll<BardingBinding>().Length,
                // The same without the marks: whatever in the game shows a mesh of this service.
                ["renderers"] = Resources.FindObjectsOfTypeAll<SkinnedMeshRenderer>().Count(own => own.sharedMesh != null && own.sharedMesh.name == BardingAppearanceService.ObjectName),
                ["meshes"] = Resources.FindObjectsOfTypeAll<Mesh>().Count(mesh => mesh.name == BardingAppearanceService.ObjectName),
                ["materials"] = Resources.FindObjectsOfTypeAll<Material>().Count(own => own.name.StartsWith(BardingAppearanceService.ObjectName, StringComparison.Ordinal)),
                ["textures"] = Resources.FindObjectsOfTypeAll<Texture2D>().Count(own => own.name.StartsWith(BardingAppearanceService.ObjectName, StringComparison.Ordinal))
            };
        }

        private static Vector3[] BardingBaked(SkinnedMeshRenderer renderer, Transform root) => BardingBaked(renderer, root, out _);
        private static Vector3[] BardingBaked(SkinnedMeshRenderer renderer, Transform root, out int[] triangles)
        {
            var mesh = new Mesh();
            try
            {
                renderer.BakeMesh(mesh); triangles = mesh.triangles;
                var toRoot = root.worldToLocalMatrix * Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                return mesh.vertices.Select(point => toRoot.MultiplyPoint3x4(point)).ToArray();
            }
            finally { UnityEngine.Object.Destroy(mesh); }
        }

        private static JArray BardingBox(Vector3[] points)
        {
            var low = points.Aggregate(Vector3.Min); var high = points.Aggregate(Vector3.Max);
            return new JArray(new[] { low.x, low.y, low.z, high.x, high.y, high.z }.Select(value => (object)Math.Round(value, 3)).ToArray());
        }

        // The seat with armor and without: where the rider's bones are, and which body the seat's own measures read.
        private static JObject BardingSeat(UnitEntityData mount, UnitEntityData rider)
        {
            var root = mount.View.transform; var skins = PlanMountSkins(mount, rider, out var lost); var bones = new JObject();
            foreach (var name in new[] { "Pelvis", "Head", "L_foot", "R_foot" })
            {
                var bone = rider.View.GetComponentsInChildren<Transform>(true).FirstOrDefault(node => node.name == name); if (bone == null) { bones[name] = null; continue; }
                var at = root.InverseTransformPoint(bone.position); bones[name] = new JArray(Math.Round(at.x, 3), Math.Round(at.y, 3), Math.Round(at.z, 3));
            }
            return new JObject { ["skins"] = skins.Count, ["lost"] = lost, ["triangles"] = skins.Sum(skin => skin.TriangleCount), ["points"] = PlanMountSurface(mount, rider).Points.Length, ["bones"] = bones };
        }

        // The rider's legs in the mount's frame: from hip to knee, to foot, to toe.
        private static List<KeyValuePair<string, Vector3[]>> BardingLegs(UnitEntityData mount, UnitEntityData rider)
        {
            var root = mount.View.transform; var avatar = rider.View.CharacterAvatar.transform; var legs = new List<KeyValuePair<string, Vector3[]>>();
            foreach (var side in new[] { "L", "R" })
            {
                var joints = new[] { "_Up_leg", "_leg", "_foot", "_toe" }.Select(name => Sprint5Fixture.Bone(avatar, side + name)).ToArray(); if (joints.Any(joint => joint == null)) throw new InvalidOperationException("The rider has no " + side + " leg");
                for (var part = 0; part < 3; part++) legs.Add(new KeyValuePair<string, Vector3[]>(side + new[] { "Thigh", "Calf", "Foot" }[part], new[] { root.InverseTransformPoint(joints[part].position), root.InverseTransformPoint(joints[part + 1].position) }));
            }
            return legs;
        }

        private static float BardingFar(Vector3 point, Vector3 from, Vector3 to) { var way = to - from; var along = Mathf.Clamp01(Vector3.Dot(point - from, way) / Math.Max(1e-9f, way.sqrMagnitude)); return (from + way * along - point).magnitude; }

        // Which part of the rider a point is at: the nearest stretch of a leg, or the rest of the body where no leg is within a hand's length.
        private static string BardingWhere(Vector3 point, List<KeyValuePair<string, Vector3[]>> legs, float scale)
        {
            string at = "body"; var least = 0.18f / scale;
            foreach (var leg in legs) { var far = BardingFar(point, leg.Value[0], leg.Value[1]); if (far < least) { least = far; at = leg.Key; } }
            return at;
        }

        private static List<PlanSkinGrid> BardingRiderSkins(UnitEntityData mount, UnitEntityData rider, out int unread)
        {
            var root = mount.View.transform; var grids = new List<PlanSkinGrid>(); unread = 0;
            foreach (var renderer in rider.View.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(value => value.enabled && value.sharedMesh != null))
            {
                var mesh = new Mesh();
                try
                {
                    renderer.BakeMesh(mesh);
                    var toRoot = root.worldToLocalMatrix * Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                    var points = mesh.vertices.Select(point => toRoot.MultiplyPoint3x4(point)).ToArray();
                    if (points.Length >= 200) grids.Add(new PlanSkinGrid(points, mesh.triangles));
                }
                catch (Exception) { unread++; }
                finally { UnityEngine.Object.Destroy(mesh); }
            }
            return grids;
        }

        private static JObject BardingInside(IEnumerable<Vector3> asked, List<PlanSkinGrid> grids, List<KeyValuePair<string, Vector3[]>> legs, float scale)
        {
            int inside = 0, deep = 0; var deepest = 0f; var at = Vector3.zero; var where = new SortedDictionary<string, int>(StringComparer.Ordinal);
            foreach (var point in asked)
            {
                var depth = 0f; foreach (var grid in grids) depth = Math.Max(depth, grid.Depth(point) * scale); if (!(depth > 0f)) continue;
                inside++; if (depth > deepest) { deepest = depth; at = point; }
                if (depth > 0.02f) { deep++; var part = BardingWhere(point, legs, scale); where[part] = (where.TryGetValue(part, out var known) ? known : 0) + 1; }
            }
            return new JObject { ["inside"] = inside, ["deep"] = deep, ["deepest"] = Math.Round(deepest, 4), ["at"] = new JArray(Math.Round(at.x, 3), Math.Round(at.y, 3), Math.Round(at.z, 3)), ["where"] = new JObject(where.Select(part => new JProperty(part.Key, part.Value)).ToArray()) };
        }

        // The armor against its rider, asked without the seat's own measures: how many points of the drawn armor lie inside the rider's drawn body, how deep, and at which part of them. Then the
        // same of armor nobody cut open for the legs: a strip that goes right through each leg from hip to toe, eight centimetres to the front and to the back of it, a point every fifteen millimetres. A sound
        // check must find it at both legs, however the rider leans just then and whether the legs hang on the coat, beside a narrow dog or above a mammoth's back. The game's own objects are not touched for it.
        private static JObject BardingAgainstRider(UnitEntityData mount, UnitEntityData rider)
        {
            var on = BardingAppearanceService.On(mount.View); if (on == null) return null;
            var root = mount.View.transform; var scale = root.lossyScale.x; var grids = BardingRiderSkins(mount, rider, out var unread); var legs = BardingLegs(mount, rider); var armor = BardingBaked(on.Renderer, root);
            return new JObject
            {
                ["bodies"] = grids.Count, ["unread"] = unread, ["points"] = armor.Length, ["worn"] = BardingInside(armor, grids, legs, scale),
                ["uncut"] = BardingInside(new[] { "L", "R" }.SelectMany(side => BardingUncut(legs, side, 0.015f / scale, 0.08f / scale)), grids, legs, scale)
            };
        }

        private static IEnumerable<Vector3> BardingUncut(List<KeyValuePair<string, Vector3[]>> legs, string side, float apart, float around)
        {
            foreach (var part in legs.Where(leg => leg.Key.StartsWith(side, StringComparison.Ordinal)))
            {
                var way = part.Value[1] - part.Value[0]; var across = Vector3.Cross(way.normalized, Vector3.right).normalized;
                for (var along = 0f; along <= way.magnitude; along += apart) for (var off = -around; off <= around; off += apart) yield return part.Value[0] + way.normalized * along + across * off;
            }
        }

        // The coat as it is drawn now, to ask how far a point lies off it, or how deep under it.
        private sealed class BardingCoat
        {
            private readonly Vector3[] points; private readonly int[] triangles; private readonly List<int>[] at; private readonly PlanSkinGrid grid;
            internal BardingCoat(Vector3[] points, int[] triangles)
            {
                this.points = points; this.triangles = triangles; at = new List<int>[points.Length]; grid = new PlanSkinGrid(points, triangles);
                for (var i = 0; i < triangles.Length; i++) (at[triangles[i]] ?? (at[triangles[i]] = new List<int>())).Add(i / 3 * 3);
            }
            internal float Under(Vector3 point) => grid.Depth(point);
            // Whether the coat lies right before a point, seen the given way: a line from it comes out of the coat within that length. Coats are not closed bodies (a mammoth's wool), so this asks the
            // sheet of the coat itself and not what is inside.
            internal bool Before(Vector3 point, Vector3 way, float from, float to)
            {
                for (var i = 0; i < triangles.Length; i += 3)
                {
                    Vector3 a = points[triangles[i]], e = points[triangles[i + 1]] - a, f = points[triangles[i + 2]] - a, h = Vector3.Cross(way, f); var det = Vector3.Dot(e, h);
                    // Out of the coat: the way goes along with the triangle's own outward side.
                    if (!(-det > 1e-14f)) continue;
                    var s = point - a; var u = Vector3.Dot(s, h) / det; if (u < 0f || u > 1f) continue; var k = Vector3.Cross(s, e); var v = Vector3.Dot(way, k) / det; if (v < 0f || u + v > 1f) continue;
                    var far = Vector3.Dot(f, k) / det; if (far > from && far < to) return true;
                }
                return false;
            }
            // From the triangles around the three nearest corners.
            internal float Off(Vector3 point)
            {
                int a = -1, b = -1, c = -1; float fa = float.MaxValue, fb = float.MaxValue, fc = float.MaxValue;
                for (var i = 0; i < points.Length; i++)
                {
                    if (at[i] == null) continue; float x = points[i].x - point.x, y = points[i].y - point.y, z = points[i].z - point.z, far = x * x + y * y + z * z;
                    if (far < fa) { fc = fb; c = b; fb = fa; b = a; fa = far; a = i; } else if (far < fb) { fc = fb; c = b; fb = far; b = i; } else if (far < fc) { fc = far; c = i; }
                }
                var least = float.MaxValue;
                foreach (var corner in new[] { a, b, c }) if (corner >= 0) foreach (var first in at[corner]) least = Math.Min(least, ToTriangle(point, points[triangles[first]], points[triangles[first + 1]], points[triangles[first + 2]]));
                return least;
            }
            private static float ToTriangle(Vector3 p, Vector3 a, Vector3 b, Vector3 c)
            {
                var normal = Vector3.Cross(b - a, c - a); var size = normal.sqrMagnitude;
                if (size > 1e-16f)
                {
                    var q = p - a; var u = Vector3.Dot(Vector3.Cross(q, c - a), normal) / size; var v = Vector3.Dot(Vector3.Cross(b - a, q), normal) / size;
                    if (u >= 0f && v >= 0f && u + v <= 1f) return Math.Abs(Vector3.Dot(q, normal)) / Mathf.Sqrt(size);
                }
                return Math.Min(BardingFar(p, a, b), Math.Min(BardingFar(p, b, c), BardingFar(p, c, a)));
            }
        }

        // The drawn armor on the drawn coat of one moment.
        private sealed class BardingLie
        {
            internal readonly Vector3[] Armor; internal readonly string[] Parts; internal readonly BardingCoat Coat; internal readonly float Scale; private readonly int[][] panels, pieces; private readonly Vector3[] ways;
            internal BardingLie(UnitEntityData unit)
            {
                var root = unit.View.transform; Scale = root.lossyScale.x; var skin = BardingBaked(RidingDogTackService.BodyRenderer(unit.View, true), root, out var coat); Coat = new BardingCoat(skin, coat);
                var drawn = BardingAppearanceService.On(unit.View).Renderer; Armor = BardingBaked(drawn, root, out var triangles); Parts = BardingOwnParts(drawn, unit.Blueprint.AssetGuid);
                // A panel is what hangs together: corners at one place, and the corners of one triangle.
                var of = new int[Armor.Length]; var known = new Dictionary<Vector3, int>(); Func<int, int> first = i => { while (of[i] != i) { of[i] = of[of[i]]; i = of[i]; } return i; };
                for (var i = 0; i < of.Length; i++) { of[i] = i; if (known.TryGetValue(Armor[i], out var same)) of[i] = first(same); else known[Armor[i]] = i; }
                for (var i = 0; i < triangles.Length; i += 3) for (var k = 1; k < 3; k++) { int x = first(triangles[i]), y = first(triangles[i + k]); if (x != y) of[Math.Max(x, y)] = Math.Min(x, y); }
                panels = Enumerable.Range(0, of.Length).GroupBy(first).OrderBy(group => group.Key).Select(group => group.ToArray()).ToArray();
                // A piece is what BardingShape made in one go, also where it touches another: an outer sheet, an inner one and a rim, none of which shares a corner with the next. Its outer sheet is what one sees.
                var own = Enumerable.Range(0, Armor.Length).ToArray(); Func<int, int> root_ = i => { while (own[i] != i) { own[i] = own[own[i]]; i = own[i]; } return i; }; ways = new Vector3[Armor.Length];
                for (var i = 0; i < triangles.Length; i += 3)
                {
                    int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2]; foreach (var next in new[] { b, c }) { int x = root_(a), y = root_(next); if (x != y) own[Math.Max(x, y)] = Math.Min(x, y); }
                    var way = Vector3.Cross(Armor[b] - Armor[a], Armor[c] - Armor[a]); ways[a] += way; ways[b] += way; ways[c] += way;
                }
                var sheets = Enumerable.Range(0, own.Length).GroupBy(root_).OrderBy(group => group.Key).Select(group => group.ToArray()).ToArray();
                if (sheets.Length % 3 != 0 || Enumerable.Range(0, sheets.Length / 3).Any(i => sheets[3 * i].Length != sheets[3 * i + 1].Length)) throw new InvalidOperationException("The armor is not made of pieces with an outer and an inner side: " + sheets.Length);
                pieces = sheets.Where((sheet, i) => i % 3 == 0).ToArray();
            }
            internal int Pieces => pieces.Length;
            // The share of a piece's outer side with coat right before it, up to thirty centimetres off: nobody sees that. The piece as it is, or moved. In the animal's own measure, not in metres, so a grown one is asked the same.
            internal double Covered(int which, int asked) => Covered(pieces[which], asked, 0f);
            internal double Covered(int[] piece, int asked, float inward) { var step = Math.Max(1, piece.Length / asked); var hid = 0; var all = 0; for (var i = 0; i < piece.Length; i += step) { all++; if (Coat.Before(Out(piece[i], -inward), ways[piece[i]].normalized, 0.0005f, 0.3f)) hid++; } return Math.Round(hid / (double)all, 3); }
            // One side of the armor for the planted faults: of the pieces in the middle of its length, those points of one whose outer side looks to the same side of the animal. Chosen and moved by the armor's
            // own surface and not by left and right, so an animal that turns, lies askew or lifts its chest is asked the same.
            internal int[] Flank()
            {
                float least = Armor.Min(point => point.z), most = Armor.Max(point => point.z); Func<int[], bool> middle = piece => { var at = (piece.Average(k => Armor[k].z) - least) / (most - least); return at > 0.2f && at < 0.8f; };
                return pieces.Where(middle).SelectMany(piece => new[] { 1f, -1f }.Select(side => piece.Where(k => ways[k].normalized.x * side > 0.7f).ToArray())).OrderByDescending(part => part.Length).First();
            }
            internal Vector3 Out(int k, float far) => Armor[k] + ways[k].normalized * far;
            internal int Panels => panels.Length;
            internal JObject Panel(int which, int asked) { var row = Panel(panels[which], asked, 0f); row["panel"] = which; return row; }
            internal JObject Panel(int[] own, int asked, float outward)
            {
                var step = Math.Max(1, own.Length / asked); var row = BardingRow(Enumerable.Range(0, own.Length / step).Select(i => Out(own[i * step], outward)), Coat, Scale); return row;
            }
        }

        // How the drawn armor lies on the drawn coat, by twelve parts of it (rear, middle, front; upper and lower half; left and right) and by each of its panels, in metres: the middle distance, the
        // distance nineteen in twenty stay under, and the share more than three centimetres under the coat. Then the same of that armor lifted by forty centimetres and pressed to half its width, and
        // of one side panel alone moved by fifteen centimetres into the animal and thirty away from it: a sound rule refuses all four.
        private static JObject BardingLies(UnitEntityData unit)
        {
            if (BardingAppearanceService.On(unit.View) == null) return null; var lie = new BardingLie(unit); var armor = lie.Armor; var scale = lie.Scale; var middle = (armor.Aggregate(Vector3.Min) + armor.Aggregate(Vector3.Max)) * 0.5f; var flank = lie.Flank();
            return new JObject
            {
                ["worn"] = BardingParts(lie, 500, point => point), ["lifted"] = BardingParts(lie, 300, point => point + Vector3.up * (0.4f / scale)), ["pressed"] = BardingParts(lie, 300, point => new Vector3(middle.x + (point.x - middle.x) * 0.5f, point.y, point.z)),
                ["panels"] = new JArray(Enumerable.Range(0, lie.Panels).Select(i => (object)lie.Panel(i, 40)).ToArray()), ["sunk"] = lie.Panel(flank, 40, -0.15f / scale), ["loose"] = lie.Panel(flank, 40, 0.3f / scale),
                // How much of each piece the coat covers, and of one side piece alone, moved in by ten centimetres of the animal's own measure.
                ["covered"] = new JArray(Enumerable.Range(0, lie.Pieces).Select(i => (object)lie.Covered(i, 40)).ToArray()), ["concealed"] = lie.Covered(flank, 40, 0.1f)
            };
        }

        // Which of the twelve parts each point of the armor belongs to, by the armor as it was made, before any pose. On a slope the game tilts the whole animal; divided by an upright box around the posed
        // armor, the parts then moved over it and one of them could be nine points at its rim, so that the ground decided what was asked.
        private static string[] BardingOwnParts(SkinnedMeshRenderer drawn, string unit)
        {
            var fit = BardingFits.Of(unit); var mesh = drawn.sharedMesh; var bone = Array.FindIndex(drawn.bones, item => item != null && item.name == fit.Anchor); var back = mesh.bindposes[bone].inverse;
            Vector3 up = back.MultiplyVector(new Vector3(fit.Up.X, fit.Up.Y, fit.Up.Z)).normalized, along = back.MultiplyVector(new Vector3(fit.Forward.X, fit.Forward.Y, fit.Forward.Z)).normalized, side = Vector3.Cross(up, along);
            var own = mesh.vertices.Select(point => new Vector3(Vector3.Dot(point, side), Vector3.Dot(point, up), Vector3.Dot(point, along))).ToArray(); var least = own.Aggregate(Vector3.Min); var most = own.Aggregate(Vector3.Max); var middle = (least + most) * 0.5f;
            return own.Select(point => new[] { "rear", "middle", "front" }[Math.Min(2, (int)(3f * (point.z - least.z) / Math.Max(1e-6f, most.z - least.z)))] + (point.y > middle.y ? "-upper" : "-lower") + (point.x > middle.x ? "-right" : "-left")).ToArray();
        }

        private static JArray BardingParts(BardingLie lie, int asked, Func<Vector3, Vector3> moved)
        {
            var step = Math.Max(1, lie.Armor.Length / asked);
            return new JArray(Enumerable.Range(0, lie.Armor.Length / step).Select(i => i * step).GroupBy(i => lie.Parts[i])
                .OrderBy(part => part.Key, StringComparer.Ordinal).Select(part =>
                { var row = BardingRow(part.Select(i => moved(lie.Armor[i])), lie.Coat, lie.Scale); row["part"] = part.Key; return (object)row; }).ToArray());
        }

        private static JObject BardingRow(IEnumerable<Vector3> points, BardingCoat coat, float scale)
        {
            var rows = points.Select(at => { var under = coat.Under(at) * scale; return new { Under = under, Off = under > 0f ? 0f : coat.Off(at) * scale }; }).ToArray(); var off = rows.Select(row => row.Off).OrderBy(value => value).ToArray();
            return new JObject { ["points"] = rows.Length, ["middle"] = Math.Round(off[off.Length / 2], 3), ["far"] = Math.Round(off[Math.Min(off.Length - 1, (int)(off.Length * 0.95f))], 3), ["under"] = Math.Round(rows.Count(row => row.Under > 0.03f) / (double)rows.Length, 3) };
        }

        // What of a view can be clicked, by the game's own list. Asked by name: the mod does not refer to the engine's part for bodies.
        private static readonly System.Reflection.PropertyInfo BardingClickList = typeof(Kingmaker.View.UnitEntityView).GetProperty("Colliders", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic);
        private static Component[] BardingClicks(Kingmaker.View.UnitEntityView view) => ((System.Collections.IEnumerable)BardingClickList.GetValue(view, null))?.Cast<Component>().Where(part => part != null).ToArray() ?? new Component[0];

        // Parts of others below this view, its rider's while somebody rides, that the game keeps for this view: drawn ones, those that can be clicked, and materials.
        private static readonly System.Reflection.FieldInfo BardingMaterialList = typeof(Kingmaker.Visual.MaterialEffects.StandardMaterialController).GetField("m_Materials", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private static int BardingTheirs(Kingmaker.View.UnitEntityView view)
        {
            var count = 0; if (view == null) return count;
            foreach (var other in view.GetComponentsInChildren<Kingmaker.View.UnitEntityView>(true).Where(own => own != view))
            {
                count += view.Renderers.Count(part => part != null && part.transform.IsChildOf(other.transform)) + BardingClicks(view).Count(part => part.transform.IsChildOf(other.transform));
                var gathered = view.GetComponent<Kingmaker.Visual.MaterialEffects.StandardMaterialController>(); if (gathered == null) continue;
                var own = new HashSet<Material>(other.GetComponentsInChildren<Renderer>(true).SelectMany(part => part.sharedMaterials).Where(material => material != null)); count += ((List<Material>)BardingMaterialList.GetValue(gathered)).Count(own.Contains);
            }
            return count;
        }

        // The animal alone is hidden and shown again within one frame, as the game hides one that fell into a pit or was swallowed: whether its rider, in the saddle or beside it, stays in sight and can
        // be clicked. While it is hidden the game's own call makes its lists anew, as it does when a suit is changed then.
        private static readonly System.Reflection.MethodInfo BardingListAnew = typeof(Kingmaker.View.EntityViewBase).GetMethod("UpdateCachedRenderersAndColliders", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private JObject BardingApart(UnitEntityData unit, UnitEntityData rider)
        {
            var view = unit.View; var was = view.IsVisible; var on = BardingAppearanceService.On(view);
            Func<JObject> look = () => new JObject { ["riderShown"] = rider.View.Renderers.Count(part => part != null && part.enabled), ["riderClicks"] = BardingClicks(rider.View).Count(part => part.gameObject.layer == 10 && (bool)part.GetType().GetProperty("enabled").GetValue(part, null)), ["animalShown"] = view.Renderers.Count(part => part != null && part.enabled), ["armorShown"] = on != null && on.Renderer.enabled };
            var result = new JObject { ["mounted"] = PlanMounted(unit), ["before"] = look() };
            try { view.SetVisible(false, true); result["hidden"] = look(); BardingListAnew.Invoke(view, new object[] { true }); result["listed"] = look(); result["theirs"] = BardingTheirs(view); } finally { view.SetVisible(was, true); }
            result["after"] = look(); return result;
        }

        // The figure the equipment page shows of an animal, made by the game's own call, while the suit's look changes under it.
        private IEnumerator PlanBardingFigure(Game game, UnitEntityData unit, JObject result)
        {
            var room = game.UI.Common.DollRoom; room.SetupInfo(unit); room.Show(true);
            try
            {
                yield return PlanFrames(10); result["open"] = BardingFigureLook(room, unit);
                BardingAppearanceService.Hidden = true; yield return PlanBardingFigureWait(room, unit, 0); result["without"] = BardingFigureLook(room, unit);
                BardingAppearanceService.Hidden = false; yield return PlanBardingFigureWait(room, unit, 1); result["with"] = BardingFigureLook(room, unit);
            }
            finally { BardingAppearanceService.Hidden = false; room.Show(false); }
            yield return PlanFrames(10); result["closed"] = BardingFigureLook(room, unit);
        }

        private static readonly System.Reflection.FieldInfo BardingFigureField = typeof(Kingmaker.UI.ServiceWindow.DollRoom).GetField("m_SimpleAvatar", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
        private IEnumerator PlanBardingFigureWait(Kingmaker.UI.ServiceWindow.DollRoom room, UnitEntityData unit, int count)
        {
            var asked = Time.unscaledTime; while (((int?)BardingFigureLook(room, unit)["count"] != count || BardingMarks(unit.View).Length != count) && Time.unscaledTime - asked < 3f) yield return null;
            yield return PlanFrames(3);
        }

        private static JObject BardingFigureLook(Kingmaker.UI.ServiceWindow.DollRoom room, UnitEntityData unit)
        {
            var figure = BardingFigureField.GetValue(room) as Kingmaker.View.UnitEntityView; if (figure == null) return new JObject { ["there"] = false };
            var parts = figure.GetComponentsInChildren<BardingBinding>(true); var on = BardingAppearanceService.On(unit.View);
            var row = new JObject { ["there"] = true, ["of"] = figure.UniqueId, ["count"] = parts.Length, ["animal"] = BardingMarks(unit.View).Length };
            if (parts.Length == 1 && on != null) { var part = parts[0].Part; row["same"] = part.sharedMesh == on.Renderer.sharedMesh; row["seen"] = part.enabled && part.gameObject.activeInHierarchy; row["bones"] = part.bones.Length == on.Renderer.bones.Length && part.bones.All(bone => bone != null && bone.IsChildOf(figure.transform)); row["ownMaterial"] = part.sharedMaterial != null && part.sharedMaterial != on.Renderer.sharedMaterial; }
            return row;
        }

        // What the armor does while the pair moves and strikes: three times a second and at every blow, by what the two are doing then. The worst of each kind is kept; and of each kind, and of the
        // whole ride, what never got better at any look: a panel that stayed in the animal, a piece the coat covered, a leg that stayed in the armor; and how often there was no armor to look at.
        private sealed class BardingRide
        {
            internal UnitEntityData Unit, Rider; internal readonly JObject Seen = new JObject(); internal float Next; internal int Looks, Missed;
            // How far the trace was read, where it stood when the watch began, and the swings that were looked at, by their numbers in it.
            internal int Read, From; internal readonly JArray Blows = new JArray(), At = new JArray(); internal readonly BardingLasting Always = new BardingLasting(); internal readonly Dictionary<string, BardingLasting> By = new Dictionary<string, BardingLasting>();
            // The first drawn frames in which somebody rides, up to 240 (900 if the watch began in the saddle, where a whole growth has to fit in), as the camera is about to draw them, after everything that changes a view: the frame, its time, how wide the back of the armor that is seen is
            // open (-1 when none is seen), and how many other animals' armors are seen. An armor is made beside the game, so a closed one could lie across the rider's legs in just these frames.
            // And the last drawn frame before the ride, so that nobody takes a later stretch for its beginning.
            private readonly JArray first = new JArray(); private UnitEntityData[] others; private int frame, before = -1; private string fault; private Camera.CameraCallback drawn;
            internal BardingRide Begin(Func<bool> ridden, UnitEntityData[] beside)
            {
                others = beside; drawn = camera =>
                {
                    if (camera != Camera.main || Time.frameCount == frame || first.Count >= (before == -1 ? 900 : 240) || fault != null) return; frame = Time.frameCount;
                    try
                    {
                        if (!ridden()) { if (first.Count == 0) before = frame; return; } Func<BardingBinding, bool> seen = part => part != null && part.Renderer != null && part.Renderer.enabled && part.Renderer.gameObject.activeInHierarchy;
                        var marks = BardingMarks(Unit.View).Where(seen).ToArray();
                        first.Add(new JArray(frame, Math.Round(Time.unscaledTime, 3), marks.Length == 0 ? -1.0 : Math.Round(marks.Min(mark => mark.Key.Saddle), 3), others.Count(other => seen(BardingAppearanceService.On(other.View)))));
                    }
                    catch (Exception exception) { fault = exception.GetType().Name + ": " + exception.Message; }
                };
                Camera.onPreCull += drawn; return this;
            }
            // Whoever began in the saddle is looked at in it: a look that finds nobody there has missed.
            internal bool FromSaddle => before == -1 && first.Count != 0;
            internal void Stop() { Camera.onPreCull -= drawn; }
            internal void Tell(JObject result, int to)
            {
                Stop(); result["first"] = new JObject { ["before"] = before, ["due"] = Math.Round(BardingFits.Of(Unit.Blueprint.AssetGuid).Opening(false, true), 3), ["frames"] = first, ["fault"] = fault };
                foreach (var kind in By) ((JObject)Seen[kind.Key])["lasts"] = kind.Value.Told();
                result["motion"] = Seen; var always = Always.Told(); always["looks"] = Looks; always["missed"] = Missed; always["from"] = From; always["to"] = to; always["blows"] = Blows; always["at"] = At; result["always"] = always;
            }
        }
        // What was so at every look: by panel, piece and leg the least of all looks, and of those the worst.
        private sealed class BardingLasting
        {
            internal readonly Dictionary<int, double> Buried = new Dictionary<int, double>(), Away = new Dictionary<int, double>(), Covered = new Dictionary<int, double>(), Legs = new Dictionary<int, double>(), Deep = new Dictionary<int, double>();
            internal static void Least(Dictionary<int, double> all, int which, double now) => all[which] = all.TryGetValue(which, out var known) ? Math.Min(known, now) : now;
            internal JObject Told()
            {
                Func<Dictionary<int, double>, double> worst = all => all.Count == 0 ? 0 : all.Values.Max();
                return new JObject { ["panels"] = Buried.Count, ["pieces"] = Covered.Count, ["buried"] = worst(Buried), ["away"] = worst(Away), ["covered"] = worst(Covered), ["leg"] = worst(Legs), ["legDeep"] = worst(Deep) };
            }
        }
        private BardingRide planBardingWatch;
        private void BardingWatchFrame()
        {
            var watch = planBardingWatch; if (watch == null) return; var kinds = new List<string>();
            // Every swing is looked at in the frame it falls, or in the next: one order can hold several.
            var swings = new List<int>(); string mount = planTrace.Who(watch.Unit), man = planTrace.Who(watch.Rider);
            for (; watch.Read < planTrace.Events.Count; watch.Read++)
            {
                var swing = planTrace.Events[watch.Read]; if ((string)swing["k"] != "attack") continue; var by = (string)swing["by"]; if (by != mount && by != man) continue;
                swings.Add((int)swing["n"]); var kind = by == mount ? "mountBlow" : "riderBlow"; if (!kinds.Contains(kind)) kinds.Add(kind);
            }
            if (kinds.Count == 0 && Time.unscaledTime < watch.Next) return; watch.Next = Time.unscaledTime + 0.33f;
            // It must be there at every look, in its look, as long as the watch goes on.
            var on = watch.Unit.View == null ? null : BardingAppearanceService.On(watch.Unit.View); if (on == null || !on.Renderer.enabled || !on.Renderer.gameObject.activeInHierarchy || !BardingDrawnRightly(watch.Unit)) { watch.Missed++; return; }
            if (watch.Rider.View == null || !PlanMounted(watch.Unit)) { if (watch.FromSaddle) watch.Missed++; return; }
            Func<UnitEntityData, bool> strikes = who => who.Commands.Raw.Any(order => order is Kingmaker.UnitLogic.Commands.UnitAttack && order.IsStarted && !order.IsFinished);
            // Rider and mount often strike at the same moment: then it counts for both.
            if (watch.Unit.Descriptor.State.IsCharging || watch.Rider.Descriptor.State.IsCharging) kinds.Add("charge"); if (strikes(watch.Unit)) kinds.Add("mountStrikes"); if (strikes(watch.Rider)) kinds.Add("riderStrikes");
            if (watch.Unit.View.AgentASP != null && watch.Unit.View.AgentASP.IsReallyMoving) kinds.Add("moves"); if (kinds.Count == 0) kinds.Add("stands");
            var lie = new BardingLie(watch.Unit); var armor = lie.Armor.Where((point, i) => i % 4 == 0).ToArray(); var grids = BardingRiderSkins(watch.Unit, watch.Rider, out var unread); var legs = BardingLegs(watch.Unit, watch.Rider);
            var rider = BardingInside(armor, grids, legs, lie.Scale); var lies = BardingParts(lie, 300, point => point); var panels = Enumerable.Range(0, lie.Panels).Select(i => lie.Panel(i, 12)).ToArray(); watch.Looks++; watch.At.Add(Time.frameCount); foreach (var swing in swings) watch.Blows.Add(swing);
            var lasts = new List<BardingLasting> { watch.Always }; foreach (var kind in kinds) { if (!watch.By.TryGetValue(kind, out var own)) watch.By[kind] = own = new BardingLasting(); lasts.Add(own); }
            Action<Func<BardingLasting, Dictionary<int, double>>, int, double> note = (of, which, now) => { foreach (var last in lasts) BardingLasting.Least(of(last), which, now); };
            foreach (var panel in panels) { note(last => last.Buried, (int)panel["panel"], (double)panel["under"]); note(last => last.Away, (int)panel["panel"], (double)panel["middle"]); }
            for (var i = 0; i < lie.Pieces; i++) note(last => last.Covered, i, lie.Covered(i, 12));
            for (var side = 0; side < 2; side++)
            {
                var deep = 0; var deepest = 0f;
                foreach (var point in armor) { var depth = 0f; foreach (var grid in grids) depth = Math.Max(depth, grid.Depth(point) * lie.Scale); if (depth > 0.02f && BardingWhere(point, legs, lie.Scale).StartsWith(side == 0 ? "L" : "R", StringComparison.Ordinal)) { deep++; deepest = Math.Max(deepest, depth); } }
                note(last => last.Legs, side, deep); note(last => last.Deep, side, Math.Round(deepest, 4));
            }
            foreach (var kind in kinds)
            {
                var row = (JObject)watch.Seen[kind]; if (row == null) watch.Seen[kind] = row = new JObject { ["looks"] = 0, ["asked"] = armor.Length, ["unread"] = 0, ["deep"] = 0, ["deepest"] = 0.0, ["middle"] = 0.0, ["under"] = 0.0, ["far"] = 0.0, ["panel"] = 0.0 };
                row["looks"] = (int)row["looks"] + 1; row["unread"] = (int)row["unread"] + unread + (grids.Count == 0 ? 1 : 0);
                if ((int)rider["deep"] >= (int)row["deep"]) { row["deep"] = rider["deep"]; row["where"] = rider["where"]; }
                row["deepest"] = Math.Max((double)row["deepest"], (double)rider["deepest"]);
                foreach (var name in new[] { "middle", "under" }) row[name] = Math.Max((double)row[name], lies.Where(part => (int)part["points"] >= 8).Max(part => (double)part[name]));
                row["far"] = Math.Max((double)row["far"], panels.Max(panel => (double)panel["far"])); row["panel"] = Math.Max((double)row["panel"], panels.Max(panel => (double)panel["middle"]));
            }
        }
    }
}
