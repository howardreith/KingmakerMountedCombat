using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    // The act "draw" of the step "barding": the armor as it is drawn on an animal now, by objects and numbers, with pictures where the step asks for them. "by" switches the
    // drawing off for this run ("hidden"), lets every model count as unreadable ("unreadable"), and back ("shown").
    internal sealed partial class RuntimeAutomationHost
    {
        private IEnumerator PlanBardingDrawn(Game game, UnitEntityData unit, string how, bool pictures, string id, JObject result)
        {
            if (how == "hidden") BardingAppearanceService.Hidden = true;
            else if (how == "unreadable") BardingAppearanceService.Unreadable = true;
            else if (how == "shown") { BardingAppearanceService.Hidden = false; BardingAppearanceService.Unreadable = false; }
            else if (how != null) throw new InvalidOperationException("Unknown way to draw " + how);
            // The service looks twice a second; the view takes a new part into its list at the end of a frame.
            var asked = Time.unscaledTime;
            while (!BardingDrawnRightly(unit) && Time.unscaledTime - asked < 3f) yield return null;
            result["waited"] = Math.Round(Time.unscaledTime - asked, 3);
            yield return PlanFrames(5);
            var rider = unit.Descriptor.Master.Value;
            result["drawn"] = BardingDrawn(unit);
            result["others"] = new JArray(planUnits.Values.Distinct().Where(other => other != unit && other.Descriptor.IsPet && other.View != null).Select(other => (object)BardingDrawn(other)).ToArray());
            result["service"] = BardingDrawnTotals();
            result["rider"] = PlanMounted(unit) ? BardingAgainstRider(unit, rider) : null;
            result["seat"] = PlanMounted(unit) ? BardingSeat(unit, rider) : null;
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
            var look = BardingAppearanceService.Unreadable ? null : BardingAppearanceService.LookOf(unit); var on = BardingAppearanceService.On(unit.View);
            return look == null ? on == null : on != null && on.Key.Style == look.Style && on.Key.Pattern == look.Pattern && on.AdoptedByView;
        }

        private static JObject BardingDrawn(UnitEntityData unit)
        {
            var view = unit.View; var look = BardingAppearanceService.LookOf(unit); var on = BardingAppearanceService.On(view); var coat = view == null ? null : RidingDogTackService.BodyRenderer(view, true);
            // Every part under the view that carries the mark, counted without asking the service.
            var marks = view == null ? new BardingBinding[0] : view.GetComponentsInChildren<BardingBinding>(true).Where(mark => mark.GetComponentInParent<Kingmaker.View.UnitEntityView>() == view).ToArray();
            var row = new JObject
            {
                ["unit"] = unit.UniqueId, ["kind"] = unit.Blueprint.AssetGuid, ["frame"] = Time.frameCount, ["wears"] = unit.Body.Armor.MaybeArmor?.Blueprint.AssetGuid, ["shaped"] = unit.Body.IsPolymorphed,
                ["due"] = look == null ? null : look.Style + "/" + look.Pattern, ["count"] = marks.Length, ["view"] = view == null ? 0 : view.GetInstanceID(),
                ["coat"] = coat == null ? null : new JObject { ["name"] = coat.name, ["points"] = coat.sharedMesh.vertexCount, ["mesh"] = coat.sharedMesh.GetInstanceID(), ["armor"] = BardingAppearanceService.IsBarding(coat), ["material"] = coat.sharedMaterial == null ? 0 : coat.sharedMaterial.GetInstanceID() },
                ["saddle"] = new JObject { ["own"] = MountSaddleService.On(view) != null, ["due"] = MountSaddleService.WearsSaddles(unit) && MountSaddleService.IsDue(unit), ["tack"] = RidingDogTackService.Bindings(view).Length }
            };
            if (on == null) return row;
            var drawn = on.Renderer;
            row["style"] = on.Key.Style + "/" + on.Key.Pattern; row["open"] = on.Key.Saddle; row["points"] = drawn.sharedMesh.vertexCount; row["mesh"] = drawn.sharedMesh.GetInstanceID();
            row["material"] = drawn.sharedMaterial.GetInstanceID(); row["picture"] = drawn.sharedMaterial.mainTexture == null ? null : drawn.sharedMaterial.mainTexture.name; row["shader"] = drawn.sharedMaterial.shader.name;
            row["adopted"] = on.AdoptedByView; row["seen"] = drawn.enabled && drawn.gameObject.activeInHierarchy; row["layer"] = drawn.gameObject.layer == coat?.gameObject.layer;
            row["bones"] = coat != null && drawn.bones.Length == coat.bones.Length && drawn.bones.SequenceEqual(coat.bones) && drawn.rootBone == coat.rootBone;
            row["marked"] = marks.Length == 1 && ReferenceEquals(marks[0], on);
            // How far the drawn armor lies from the drawn coat: its box against the animal's, in the animal's own units.
            var armor = BardingBaked(drawn, view.transform); var skin = coat == null ? null : BardingBaked(coat, view.transform);
            if (skin != null) { row["armorBox"] = BardingBox(armor); row["coatBox"] = BardingBox(skin); }
            return row;
        }

        // What there is of it in the whole game, so that nothing piles up.
        private static JObject BardingDrawnTotals()
        {
            var service = BardingAppearanceService.Current;
            return new JObject
            {
                ["attachments"] = service.Attachments, ["builds"] = service.MeshBuilds, ["refusals"] = service.Refusals, ["fits"] = service.FitCount, ["pictures"] = service.PictureCount, ["lastFit"] = Math.Round(service.LastFitMilliseconds, 1),
                ["parts"] = Resources.FindObjectsOfTypeAll<BardingBinding>().Length,
                ["meshes"] = Resources.FindObjectsOfTypeAll<Mesh>().Count(mesh => mesh.name == BardingAppearanceService.ObjectName),
                ["materials"] = Resources.FindObjectsOfTypeAll<Material>().Count(own => own.name.StartsWith(BardingAppearanceService.ObjectName, StringComparison.Ordinal)),
                ["textures"] = Resources.FindObjectsOfTypeAll<Texture2D>().Count(own => own.name.StartsWith(BardingAppearanceService.ObjectName, StringComparison.Ordinal))
            };
        }

        private static Vector3[] BardingBaked(SkinnedMeshRenderer renderer, Transform root)
        {
            var mesh = new Mesh();
            try
            {
                renderer.BakeMesh(mesh);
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

        // The armor against its rider, asked without the seat's own measures: how many points of the drawn armor lie inside the rider's drawn body, and how deep. Then the same of a panel nobody
        // cut open for the legs: a flat one on either side, as long and as high as the armor, a point every two centimetres, from the armor's outermost side inward by four centimetres at a time.
        // It goes through a leg somewhere, and a sound check must find that. The game's own objects are not touched for it.
        private static JObject BardingAgainstRider(UnitEntityData mount, UnitEntityData rider)
        {
            var on = BardingAppearanceService.On(mount.View); if (on == null) return null;
            var root = mount.View.transform; var scale = root.lossyScale.x; var grids = new List<PlanSkinGrid>(); var unread = 0;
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
            var armor = BardingBaked(on.Renderer, root); var least = armor.Aggregate(Vector3.Min); var most = armor.Aggregate(Vector3.Max);
            Func<IEnumerable<Vector3>, JObject> against = asked =>
            {
                int inside = 0, deep = 0; var deepest = 0f; var at = Vector3.zero;
                foreach (var point in asked)
                    foreach (var grid in grids)
                    {
                        var depth = grid.Depth(point) * scale; if (!(depth > 0f)) continue;
                        inside++; if (depth > 0.02f) deep++; if (depth > deepest) { deepest = depth; at = point; }
                    }
                return new JObject { ["inside"] = inside, ["deep"] = deep, ["deepest"] = Math.Round(deepest, 4), ["at"] = new JArray(Math.Round(at.x, 3), Math.Round(at.y, 3), Math.Round(at.z, 3)) };
            };
            return new JObject
            {
                ["bodies"] = grids.Count, ["unread"] = unread, ["points"] = armor.Length, ["worn"] = against(armor),
                ["uncut"] = Enumerable.Range(0, 8).Select(step => against(BardingUncut(least, most, step * 0.04f / scale, 0.02f / scale))).OrderByDescending(row => (int)row["deep"]).First()
            };
        }

        private static IEnumerable<Vector3> BardingUncut(Vector3 least, Vector3 most, float inward, float apart)
        {
            for (var y = least.y; y <= most.y; y += apart)
                for (var z = least.z; z <= most.z; z += apart) { yield return new Vector3(least.x + inward, y, z); yield return new Vector3(most.x - inward, y, z); }
        }
    }
}
