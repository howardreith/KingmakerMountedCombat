using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Visual.MaterialEffects;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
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
            var view = rider.View; var pointed = view.MouseHighlighted;
            row["hover"] = hover; row["highlightedBefore"] = view.IsHighlighted; row["companion"] = mount.Blueprint.name;
            row["buffs"] = new JArray(rider.Descriptor.Buffs.Enumerable.Select(buff => buff.Blueprint.AssetGuid).ToArray());
            var wanted = true;
            try
            {
                if (hover) { view.MouseHighlighted = true; yield return PlanFrames(30); }
                planSeatCaptureActive = true;
                runner.StartCoroutine(PlanDrawnCapture(rider, mount, name, row, () => wanted && PlayMayGoOn(), () => planSeatCaptureActive = false));
                yield return PlanWait(() => !planSeatCaptureActive, 20, "the drawn rider " + name);
                if (!ReferenceEquals(rider.View, view)) throw new InvalidOperationException("The rider got another view while it was looked at");
            }
            finally { wanted = false; if (hover && view != null) view.MouseHighlighted = pointed; }
        }

        private IEnumerator PlanDrawnCapture(UnitEntityData rider, UnitEntityData mount, string name, JObject row, Func<bool> goesOn, Action done)
        {
            yield return new WaitForEndOfFrame();
            try
            {
                // The step that asked may be over by now: then nothing is touched.
                if (!goesOn()) { row["error"] = "The run did not go on"; yield break; }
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
                        // A mounted pair is one subject; beside a rider on foot the mount may stand in the way.
                        var blocked = Sprint5Fixture.BlockingUnit(transform.position, look, PlanMounted(rider) ? mount : rider, rider, mount);
                        byte[] png, unused; Color32[] with, without, again;
                        with = PlanDrawnPicture(camera, out png);
                        try { foreach (var part in body) part.enabled = false; without = PlanDrawnPicture(camera, out unused); }
                        finally { for (var i = 0; i < body.Length; i++) body[i].enabled = were[i]; }
                        again = PlanDrawnPicture(camera, out unused);
                        int painted = 0, outline = 0, behind = 0, noise = 0;
                        for (var i = 0; i < with.Length; i++)
                        {
                            if (PlanDrawnApart(with[i], again[i])) noise++;
                            if (!PlanDrawnApart(with[i], without[i])) continue;
                            // Strong green is the outline; blue is the game's silhouette of a unit behind something (Sprint5SmallScenario.SilhouetteFraction).
                            if (with[i].g > with[i].r + 60 && with[i].g > with[i].b + 60) outline++;
                            else if (with[i].b >= 90 && with[i].b > 1.2f * with[i].g && with[i].g > 1.5f * with[i].r) behind++;
                            else painted++;
                        }
                        var shot = new JObject { ["name"] = name + "-" + (int)yaw, ["frame"] = Time.frameCount, ["clear"] = blocked == null };
                        planSeatShots.Add(Sprint5Fixture.WriteShot(request.EvidenceRoot, "drawn-" + name + "-" + (int)yaw, png, shot));
                        views.Add(new JObject { ["yaw"] = yaw, ["points"] = with.Length, ["painted"] = painted, ["outline"] = outline, ["behind"] = behind, ["noise"] = noise, ["blockedBy"] = blocked, ["file"] = shot["file"] });
                    }
                }
                finally
                {
                    transform.position = position; transform.rotation = rotation; camera.fieldOfView = fieldOfView;
                    UnityEngine.Object.DestroyImmediate(lamp);
                }
            }
            catch (Exception exception) { row["error"] = exception.GetType().Name + ": " + exception.Message; }
            finally { done(); }
        }

        // "inject" with "autosave": what the game's automatic save does to every unit's picture (SaveManager.SaveRoutine for SaveType.Auto), as a loading process of the game's own,
        // and no save: all units are shown for the save's picture, then hidden, and stay so for some frames while the game does not run. Afterwards the game shows them again by
        // itself, and they fade in. Until the fades are over, every change of the rider's own look and of what the mount's view holds of it is recorded.
        // "stay": the pair, mounted or on foot, stays as it is. "arrival": a mounted pair lets go first, as at an area's end, and is put back by the mod's own restoration of a carried
        // pair when the loader is done and nobody is shown yet, the order of an arrival from the world map (MountedRetainedIntent.RestoreRetainedPair); no area is left. In between the rider
        // stands where the mod puts a rider who gets off.
        private IEnumerator PlanAutosaveLook(UnitEntityData rider, bool arrival, JObject result)
        {
            result["injected"] = true; result["arrival"] = arrival;
            var mount = rider.Descriptor.Pet; var loading = Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance;
            if (mount?.View == null || rider.View?.CharacterAvatar == null || loading.IsLoadingInProcess || loading.QueuedNames.Any() || NativePersistenceIsolation.HasPendingWrites) throw new InvalidOperationException("No pair to show and hide, or the game is loading");
            var hidden = new JObject(); result["save"] = hidden;
            // Recording begins with the very frame in which the loader ends, so that no gathering goes unseen.
            var recording = true; var wanted = true;
            UnityModManager.UI.Instance.StartCoroutine(PlanDrawnChanges(rider, mount, hidden, result, () => wanted && PlayMayGoOn(), () => recording = false));
            try
            {
                yield return PlanAutosaveSteps(rider, mount, arrival, hidden);
                yield return PlanWait(() => !recording, 20, "the record of the fades");
                if (result["error"] != null) throw new InvalidOperationException("The fades were not recorded to their end: " + result["error"]);
            }
            finally { wanted = false; }
        }

        private IEnumerator PlanAutosaveSteps(UnitEntityData rider, UnitEntityData mount, bool arrival, JObject hidden)
        {
            var loading = Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance;
            var pair = relationship.World.Registry.FindActive(rider); string failed = null; GameMountedRelationshipService unfinished = null;
            if (arrival && (pair == null || !PlanMounted(rider))) throw new InvalidOperationException("No mounted pair arrives");
            if (arrival)
            {
                var id = pair.Id.ToString("N"); var generation = pair.Generation; var profile = pair.Boundary.Runtime.MountProfileId;
                if (!pair.Boundary.GuardWorldBoundary(CleanupTrigger.AreaSuspension)) throw new InvalidOperationException("The pair did not let go");
                hidden["suspendedAt"] = Time.frameCount;
                loading.StartLoadingProcess(PlanAutosaveUnits(rider, mount, hidden), () =>
                {
                    // Inside the game's loader: a throw here would end its queue. A run that may not go on puts nobody back; the two are then an ordinary pair on foot.
                    GameMountedRelationshipService owner = null; var seated = false;
                    try
                    {
                        if (!PlayMayGoOn()) { failed = "the run may not go on"; return; }
                        relationship.World.ReleaseSettledAdmissions();
                        owner = relationship.World.CreateRestoredBoundary().Relationship;
                        owner.ImportSavedOwnership(rider, mount, id, generation, true);
                        var restored = owner.RestoreSavedPair(rider, mount, profile); seated = restored.Succeeded;
                        if (!seated) { failed = string.Join("; ", restored.Errors); return; }
                        owner.CompleteSavedParticipationImport();
                        hidden["seatedAt"] = Time.frameCount; hidden["seatedHidden"] = !rider.View.IsVisible;
                    }
                    catch (Exception exception) { failed = exception.GetType().Name + ": " + exception.Message; }
                    finally
                    {
                        if (owner != null && !seated) unfinished = owner;
                    }
                });
            }
            else loading.StartLoadingProcess(PlanAutosaveUnits(rider, mount, hidden));
            yield return PlanWait(() => !loading.IsLoadingInProcess, 20, "the pictures of an automatic save");
            // The mod's own way out of a restoration that did not come about, tried until nothing of it is left; the run fails in any case.
            if (unfinished != null)
            {
                unfinished.CancelSavedOwnershipImport();
                yield return PlanWait(() => unfinished.GuardWorldBoundary(CleanupTrigger.AreaSuspension) && unfinished.Runtime.NoPreparedPairResidue && !unfinished.Runtime.HasPresentationAttachmentResidue, 20, "the end of a failed arrival (" + failed + ")");
                relationship.World.ReleaseSettledAdmissions();
            }
            if (hidden["error"] != null) throw new InvalidOperationException("The units were not shown and hidden: " + hidden["error"]);
            var back = relationship.World.Registry.FindActive(rider);
            if (failed != null || arrival && (!PlanMounted(rider) || back.Id != pair.Id || back.Generation != pair.Generation || !ReferenceEquals(back.Mount, mount))) throw new InvalidOperationException("The pair was not put back: " + failed);
        }

        // Read at the end of each frame. The game begins a fade in its own tick and gathers a view's parts after it, in LateUpdate: a gathering seen at the end of a frame in which the rider
        // fades came after that fade began.
        private IEnumerator PlanDrawnChanges(UnitEntityData rider, UnitEntityData mount, JObject hidden, JObject result, Func<bool> goesOn, Action done)
        {
            var changes = new JArray(); result["changes"] = changes; string last = null; var until = float.MaxValue; var gathered = 0;
            while (Time.unscaledTime < until)
            {
                yield return new WaitForEndOfFrame();
                try
                {
                    // A record that was broken off says so, also when the run may go on again later.
                    if (!goesOn()) { result["error"] = "The run did not go on"; break; }
                    if (hidden["endedAt"] == null) continue;
                    if (until == float.MaxValue) until = Time.unscaledTime + 4f;
                    // The game makes a new record of every look each time it gathers a view's materials: another record of the mount's own material is another gathering.
                    if (!ReferenceEquals(PlanDrawnSaved(mount), planDrawnSaved)) { PlanDrawnKeep(rider, mount); gathered++; }
                    var facts = PlanDrawnFacts(rider, mount); var painted = facts["parts"].SelectMany(part => part["materials"]).ToArray();
                    var now = new JObject { ["visible"] = facts["viewVisible"], ["mountVisible"] = mount.View.IsVisible, ["nested"] = facts["nested"],
                        ["dissolving"] = painted.Count(material => (bool)material["dissolveOn"]), ["dissolve"] = painted.Length == 0 ? 0 : Math.Round(painted.Max(material => (double?)material["dissolve"] ?? 0), 1),
                        ["riderFades"] = facts["rider"]?["dissolves"], ["mountFades"] = facts["mount"]?["dissolves"], ["mountGathered"] = gathered, ["mountHolds"] = facts["mount"]?["ofBody"],
                        ["mountSaved"] = facts["mount"]?["savedDissolving"], ["mountSavedDissolve"] = facts["mount"]?["savedDissolve"], ["mountLists"] = facts["mountListsRider"] };
                    var text = now.ToString(Newtonsoft.Json.Formatting.None);
                    if (text != last && changes.Count < 200) { last = text; now["f"] = Time.frameCount; changes.Add(now); }
                }
                catch (Exception exception) { result["error"] = exception.GetType().Name + ": " + exception.Message; break; }
            }
            done();
        }

        private object planDrawnSaved;
        private Material planDrawnKey;

        private object PlanDrawnSaved(UnitEntityData mount)
        {
            var settings = DrawnSettings?.GetValue(mount.View.GetComponent<StandardMaterialController>()) as IDictionary;
            return settings == null || planDrawnKey == null || !settings.Contains(planDrawnKey) ? null : settings[planDrawnKey];
        }

        // One material of the mount's own, never the rider's: its record tells one gathering from the next.
        private void PlanDrawnKeep(UnitEntityData rider, UnitEntityData mount)
        {
            var theirs = new HashSet<Material>(rider.View.GetComponentsInChildren<Renderer>(true).SelectMany(part => part.sharedMaterials));
            var settings = DrawnSettings?.GetValue(mount.View.GetComponent<StandardMaterialController>()) as IDictionary; planDrawnKey = null;
            if (settings != null) foreach (DictionaryEntry entry in settings) if (entry.Key is Material material && !theirs.Contains(material)) { planDrawnKey = material; break; }
            planDrawnSaved = PlanDrawnSaved(mount);
            if (planDrawnSaved == null) throw new InvalidOperationException("The mount's view holds no material of its own");
        }

        // Runs in the game's loader, where a throw would end its queue: a fault is named and the step fails afterwards. The game itself shows every unit again on its next tick.
        private IEnumerator PlanAutosaveUnits(UnitEntityData rider, UnitEntityData mount, JObject result)
        {
            yield return null;
            try
            {
                if (!PlayMayGoOn()) { result["error"] = "the run may not go on"; yield break; }
                foreach (var unit in Game.Instance.State.Units)
                    if (Kingmaker.Controllers.EntityVisibilityForPlayerController.IsVisible(unit) && unit.View) { unit.View.SetVisible(true, true); if (unit.View.Fader) unit.View.Fader.FastForward(); }
                result["shownAt"] = Time.frameCount;
                foreach (var unit in Game.Instance.State.Units)
                    if (unit.View) { unit.View.SetVisible(false, true); if (unit.View.Fader) unit.View.Fader.FastForward(); }
            }
            catch (Exception exception) { result["error"] = exception.GetType().Name + ": " + exception.Message; }
            for (var frame = 0; frame < 10; frame++) yield return null;
            try { PlanDrawnKeep(rider, mount); } catch (Exception exception) { result["error"] = exception.GetType().Name + ": " + exception.Message; }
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
