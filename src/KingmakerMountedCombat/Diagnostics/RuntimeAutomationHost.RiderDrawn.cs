using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Visual.MaterialEffects;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerMountedCombat.Diagnostics
{
    // Whether a rider is really drawn. "observe" with a seat label ending in "-drawn" renders one frame with and without the rider's own body (the merged meshes, no gear)
    // and counts the picture points that differ: a body that is switched on, in its place and outlined, and still not painted, changes none. "-hover-drawn" does it while
    // the game's highlight flag is set, as under the pointer: a direct write of the flag, no pointer. Everything else is only read; no material is assigned or copied.
    internal sealed partial class RuntimeAutomationHost
    {
        private const BindingFlags DrawnFields = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly FieldInfo DrawnMaterials = typeof(StandardMaterialController).GetField("m_Materials", DrawnFields);
        private static readonly FieldInfo DrawnSettings = typeof(StandardMaterialController).GetField("m_MaterialSettings", DrawnFields);

        private IEnumerator PlanRiderDrawn(UnitEntityData rider, UnitEntityData mount, string name, bool hover, JObject row)
        {
            var runner = UnityModManager.UI.Instance;
            if (runner == null || mount?.View == null || rider?.View?.CharacterAvatar == null) throw new InvalidOperationException("No drawn rider and mount to compare");
            yield return PlanWait(() => !planSeatCaptureActive, 20, "an earlier seat render");
            row["hover"] = hover; row["highlightedBefore"] = rider.View.IsHighlighted;
            try
            {
                if (hover) { rider.View.MouseHighlighted = true; yield return PlanFrames(30); }
                planSeatCaptureActive = true;
                runner.StartCoroutine(PlanDrawnCapture(rider, mount, name, row, () => planSeatCaptureActive = false));
                yield return PlanWait(() => !planSeatCaptureActive, 20, "the drawn rider " + name);
            }
            finally { if (hover && rider.View != null) rider.View.MouseHighlighted = false; }
        }

        private IEnumerator PlanDrawnCapture(UnitEntityData rider, UnitEntityData mount, string name, JObject row, Action done)
        {
            yield return new WaitForEndOfFrame();
            try
            {
                row["frame"] = Time.frameCount; row["highlighted"] = rider.View.IsHighlighted; row["facts"] = PlanDrawnFacts(rider, mount);
                var camera = Game.GetCamera(); var transform = camera.transform;
                var position = transform.position; var rotation = transform.rotation; var fieldOfView = camera.fieldOfView;
                var body = rider.View.CharacterAvatar.Renderers.Where(part => part != null).ToArray(); var were = body.Select(part => part.enabled).ToArray();
                var bounds = body.Length == 0 ? new Bounds(rider.View.transform.position, Vector3.one) : body[0].bounds;
                foreach (var part in body) bounds.Encapsulate(part.bounds);
                var pelvis = rider.View.CharacterAvatar.GetComponentsInChildren<Transform>(true).FirstOrDefault(bone => bone.name == "Pelvis");
                var centre = pelvis == null ? bounds.center : pelvis.position; var look = centre + Vector3.up * 0.2f;
                var lamp = new GameObject("KMC fixture capture light"); var views = new JArray(); row["views"] = views;
                try
                {
                    var light = lamp.AddComponent<Light>(); light.type = LightType.Point; light.range = 16f; light.intensity = 1.5f; light.shadows = LightShadows.None; light.renderMode = LightRenderMode.ForcePixel;
                    camera.fieldOfView = 30f;
                    foreach (var yaw in new[] { 90f, 270f })
                    {
                        transform.position = centre + Quaternion.Euler(0f, yaw, 0f) * mount.View.transform.forward * 5f + Vector3.up * 0.9f;
                        transform.rotation = Quaternion.LookRotation(look - transform.position); lamp.transform.position = transform.position + Vector3.up * 0.5f;
                        byte[] png, unused; Color32[] with, without, again;
                        with = PlanDrawnPicture(camera, out png);
                        try { foreach (var part in body) part.enabled = false; without = PlanDrawnPicture(camera, out unused); }
                        finally { for (var i = 0; i < body.Length; i++) body[i].enabled = were[i]; }
                        again = PlanDrawnPicture(camera, out unused);
                        int painted = 0, outline = 0, noise = 0;
                        for (var i = 0; i < with.Length; i++)
                        {
                            if (PlanDrawnApart(with[i], again[i])) noise++;
                            if (!PlanDrawnApart(with[i], without[i])) continue;
                            if (with[i].g > with[i].r + 60 && with[i].g > with[i].b + 60) outline++; else painted++;
                        }
                        var shot = new JObject { ["name"] = name + "-" + (int)yaw, ["frame"] = Time.frameCount, ["clear"] = true };
                        planSeatShots.Add(Sprint5Fixture.WriteShot(request.EvidenceRoot, "drawn-" + name + "-" + (int)yaw, png, shot));
                        views.Add(new JObject { ["yaw"] = yaw, ["points"] = with.Length, ["painted"] = painted, ["outline"] = outline, ["noise"] = noise, ["file"] = shot["file"] });
                    }
                }
                finally
                {
                    transform.position = position; transform.rotation = rotation; camera.fieldOfView = fieldOfView;
                    UnityEngine.Object.DestroyImmediate(lamp);
                }
            }
            catch (Exception exception) { row["error"] = exception.GetType().Name + ": " + exception.Message; }
            done();
        }

        // "inject" with "autosave": what the game's automatic save does to every unit's picture (SaveManager.SaveRoutine for SaveType.Auto), as a loading process of the game's own,
        // and no save: all units are shown for the save's picture, then hidden, and stay so for some frames while the game does not run. Afterwards the game shows them again by
        // itself, and they fade in. Until the fades are over, every change of the rider's own look and of what the mount's view holds of it is recorded.
        // "stay": the pair, mounted or on foot, stays as it is. "arrival": a mounted pair lets go first, as at an area's end, and is put back by the mod's own restoration of a carried
        // pair when the loader is done and nobody is shown yet, the order of an arrival from the world map (MountedRetainedIntent.RestoreRetainedPair); no area is left and nothing is moved.
        private IEnumerator PlanAutosaveLook(UnitEntityData rider, bool arrival, JObject result)
        {
            result["injected"] = true; result["arrival"] = arrival;
            var mount = rider.Descriptor.Pet; var loading = Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance;
            if (mount?.View == null || rider.View?.CharacterAvatar == null || loading.IsLoadingInProcess) throw new InvalidOperationException("No pair to show and hide, or the game is loading");
            var hidden = new JObject(); result["save"] = hidden;
            var pair = relationship.World.Registry.FindActive(rider); string failed = null;
            if (arrival && (pair == null || !PlanMounted(rider))) throw new InvalidOperationException("No mounted pair arrives");
            if (arrival)
            {
                var id = pair.Id.ToString("N"); var generation = pair.Generation; var profile = pair.Boundary.Runtime.MountProfileId;
                if (!pair.Boundary.GuardWorldBoundary(CleanupTrigger.AreaSuspension)) throw new InvalidOperationException("The pair did not let go");
                hidden["suspendedAt"] = Time.frameCount;
                loading.StartLoadingProcess(PlanAutosaveUnits(hidden), () =>
                {
                    // Inside the game's loader: a throw here would end its queue.
                    try
                    {
                        relationship.World.ReleaseSettledAdmissions();
                        var owner = relationship.World.CreateRestoredBoundary().Relationship;
                        owner.ImportSavedOwnership(rider, mount, id, generation, true);
                        var restored = owner.RestoreSavedPair(rider, mount, profile);
                        if (!restored.Succeeded) { failed = string.Join("; ", restored.Errors); owner.CancelSavedOwnershipImport(); return; }
                        owner.CompleteSavedParticipationImport();
                        hidden["seatedAt"] = Time.frameCount; hidden["seatedHidden"] = !rider.View.IsVisible;
                    }
                    catch (Exception exception) { failed = exception.GetType().Name + ": " + exception.Message; }
                });
            }
            else loading.StartLoadingProcess(PlanAutosaveUnits(hidden));
            yield return PlanWait(() => !loading.IsLoadingInProcess, 20, "the pictures of an automatic save");
            if (failed != null || arrival && !PlanMounted(rider)) throw new InvalidOperationException("The pair was not put back: " + failed);
            var changes = new JArray(); result["changes"] = changes; string last = null; var until = Time.unscaledTime + 4f;
            while (Time.unscaledTime < until)
            {
                var facts = PlanDrawnFacts(rider, mount); var painted = facts["parts"].SelectMany(part => part["materials"]).ToArray();
                var now = new JObject { ["visible"] = facts["viewVisible"], ["mountVisible"] = mount.View.IsVisible, ["nested"] = facts["nested"],
                    ["dissolving"] = painted.Count(material => (bool)material["dissolveOn"]), ["dissolve"] = painted.Length == 0 ? 0 : Math.Round(painted.Max(material => (double?)material["dissolve"] ?? 0), 1),
                    ["riderFades"] = facts["rider"]?["dissolves"], ["mountFades"] = facts["mount"]?["dissolves"], ["mountHolds"] = facts["mount"]?["ofBody"],
                    ["mountSaved"] = facts["mount"]?["savedDissolving"], ["mountSavedDissolve"] = facts["mount"]?["savedDissolve"], ["mountLists"] = facts["mountListsRider"] };
                var text = now.ToString(Newtonsoft.Json.Formatting.None);
                if (text != last && changes.Count < 120) { last = text; now["f"] = Time.frameCount; changes.Add(now); }
                yield return PlanFrames(1);
            }
        }

        private static IEnumerator PlanAutosaveUnits(JObject result)
        {
            yield return null;
            foreach (var unit in Game.Instance.State.Units)
                if (Kingmaker.Controllers.EntityVisibilityForPlayerController.IsVisible(unit) && unit.View) { unit.View.SetVisible(true, true); if (unit.View.Fader) unit.View.Fader.FastForward(); }
            result["shownAt"] = Time.frameCount;
            foreach (var unit in Game.Instance.State.Units)
                if (unit.View) { unit.View.SetVisible(false, true); if (unit.View.Fader) unit.View.Fader.FastForward(); }
            for (var frame = 0; frame < 10; frame++) yield return null;
            result["endedAt"] = Time.frameCount;
        }

        private static bool PlanDrawnApart(Color32 a, Color32 b) => Math.Abs(a.r - b.r) + Math.Abs(a.g - b.g) + Math.Abs(a.b - b.b) > 24;

        private static Color32[] PlanDrawnPicture(Camera camera, out byte[] png)
        {
            png = Kingmaker.Utility.Screenshot.CapturePNG(camera);
            var texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            try { if (!texture.LoadImage(png)) throw new InvalidOperationException("The picture cannot be read"); return texture.GetPixels32(); }
            finally { UnityEngine.Object.Destroy(texture); }
        }

        // What the game holds about the rider's body and its materials, and what the mount's own view holds of them.
        private static JObject PlanDrawnFacts(UnitEntityData rider, UnitEntityData mount)
        {
            var view = rider.View; var materials = new HashSet<Material>(); var parts = new JArray();
            foreach (var part in view.CharacterAvatar.Renderers.Where(part => part != null))
            {
                var painted = new JArray();
                foreach (var material in part.sharedMaterials.Where(material => material != null))
                {
                    materials.Add(material);
                    painted.Add(new JObject { ["id"] = material.GetInstanceID(), ["shader"] = material.shader?.name, ["dissolveOn"] = material.IsKeywordEnabled("DISSOLVE_ON"), ["queue"] = material.renderQueue,
                        ["dissolve"] = PlanDrawnNumber(material, "_Dissolve"), ["cutout"] = PlanDrawnNumber(material, "_DissolveCutout"), ["petrified"] = material.IsKeywordEnabled("PETRIFICATION_ON"),
                        ["alpha"] = material.HasProperty("_TintColor") ? (JToken)Math.Round(material.GetColor("_TintColor").a, 3) : null });
                }
                parts.Add(new JObject { ["name"] = part.name, ["enabled"] = part.enabled, ["active"] = part.gameObject.activeInHierarchy, ["seen"] = part.isVisible,
                    ["vertices"] = part.sharedMesh == null ? 0 : part.sharedMesh.vertexCount, ["materials"] = painted });
            }
            return new JObject { ["viewVisible"] = view.IsVisible, ["nested"] = view.transform.IsChildOf(mount.View.transform), ["parts"] = parts,
                ["rider"] = PlanDrawnHeld(view.GetComponent<StandardMaterialController>(), materials), ["mount"] = PlanDrawnHeld(mount.View.GetComponent<StandardMaterialController>(), materials),
                ["mountListsRider"] = mount.View.Renderers?.Count(part => part != null && part.transform.IsChildOf(view.transform)) ?? 0 };
        }

        private static JToken PlanDrawnNumber(Material material, string property) => material.HasProperty(property) ? (JToken)Math.Round(material.GetFloat(property), 3) : null;

        // How many of the rider's body materials a view's controller keeps, and in how many of them it has saved a dissolving look as the ordinary one.
        private static JObject PlanDrawnHeld(StandardMaterialController controller, HashSet<Material> body)
        {
            if (controller == null) return null;
            var held = DrawnMaterials?.GetValue(controller) as List<Material>; var settings = DrawnSettings?.GetValue(controller) as IDictionary; int dissolving = 0; double most = 0;
            if (settings != null) foreach (DictionaryEntry entry in settings)
            {
                if (!(entry.Key is Material material) || !body.Contains(material) || entry.Value == null) continue;
                var type = entry.Value.GetType(); var on = (bool)type.GetField("IsDissolveEnabled").GetValue(entry.Value); var saved = (float)type.GetField("Dissolve").GetValue(entry.Value);
                if (on) { dissolving++; most = Math.Max(most, saved); }
            }
            return new JObject { ["read"] = held != null && settings != null, ["materials"] = held?.Count ?? 0, ["ofBody"] = held?.Count(body.Contains) ?? 0, ["savedDissolving"] = dissolving, ["savedDissolve"] = Math.Round(most, 3),
                ["dissolves"] = controller.GetDissolveAnimationsCount(), ["petrifies"] = controller.GetPetrificationAnimationsCount(), ["rims"] = controller.GetRimAnimationsCount() };
        }
    }
}
