using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Blueprints.Root;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerMountedCombat.Diagnostics
{
    // Stock companions: what the native plan engine needs to put a rider of a chosen body on a stock companion and to record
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
        private readonly PlanSeatSampling planSeats = new PlanSeatSampling();
        private bool planSeatCaptureActive;
        private int planSeatSharpRenders;
        // How many renders earlier observations have already reported: the next one also reports the moving frames before it.
        private int planSeatShotsReported;
        private PlanSeatWatch planSeatWatch;
        // The last frame a watch measured: a step's last tick and the next step's first can fall into one frame.
        private int planSeatSampled = -1;

        // race:Sex[:preset index][:left], for example dwarf:Female, halfling:Male:1, gnome:Female:2:left.
        private IEnumerator PlanBody(UnitEntityData unit, string body, JObject result)
        {
            var parts = (body ?? "").Split(':');
            string raceGuid;
            // The other Medium races of the base game by their blueprint name (several share one RaceId), for the leg measurement of cavalier-plans/medium-legs.json.
            if (!PlanBodyRaces.TryGetValue(parts[0], out raceGuid) && Array.IndexOf(new[] { "elf", "halfelf", "halforc", "aasimar", "tiefling" }, parts[0]) >= 0)
                raceGuid = BlueprintRoot.Instance.Progression.CharacterRaces.Single(value => string.Equals(value.name, parts[0] + "Race", StringComparison.OrdinalIgnoreCase)).AssetGuid;
            if (parts.Length < 2 || parts.Length > 4 || raceGuid == null || (parts[1] != "Male" && parts[1] != "Female"))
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
            if (preset != null) result["preset"] = new JObject { ["index"] = presetIndex, ["asset"] = preset, ["name"] = race.Presets.ElementAt(presetIndex).name };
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
            planSeats.Armed = SupportedMountedProfiles.Resolve(pet)?.Bareback != null || SupportedMountedProfiles.Resolve(pet)?.ShortLegSeat != null;
            result["companion"] = new JObject { ["id"] = pet.UniqueId, ["blueprint"] = pet.Blueprint.AssetGuid, ["name"] = pet.Blueprint.name,
                ["size"] = pet.Descriptor.State.Size.ToString(), ["originalSize"] = pet.Descriptor.OriginalSize.ToString(),
                ["level"] = pet.Descriptor.Progression.CharacterLevel, ["master"] = pet.Descriptor.Master.Value?.UniqueId };
            yield return PlanWait(() => pet.Commands.Empty, 20, "an idle companion");
            PlanLease(fixturePair.Concat(new[] { pet }).Distinct().ToArray());
        }

        // Who owns an animal, changed for two seconds each and put back in the same step: first with its owner's own word for it withdrawn (it still names that
        // owner, as an exchanged animal does), then under each named owner in turn. What it wears is read each time. Only the two references of the pair are
        // written, never a faction or a fact, and both ends are restored whatever happens.
        private IEnumerator PlanOwners(UnitEntityData animal, UnitEntityData[] owners, JObject result)
        {
            if (PlanMounted(animal) || owners.Concat(new[] { animal.Descriptor.Master.Value }).Any(owner => owner != null && PlanMounted(owner))) throw new InvalidOperationException("An owner is changed on foot, and only for one on foot");
            var held = typeof(UnitDescriptor).GetField("m_Pet", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (held == null || held.FieldType != typeof(UnitReference)) throw new InvalidOperationException("The game's link from an owner to its animal differs");
            var first = animal.Descriptor.Master; var former = first.Value;
            var before = owners.Concat(new[] { former }).Where(owner => owner != null).Distinct().ToDictionary(owner => owner, owner => (UnitReference)held.GetValue(owner.Descriptor));
            var rows = new JArray(); result["owners"] = rows;
            Func<UnitEntityData, bool> drawn = unit => unit.IsInGame && unit.View != null && unit.View.GetComponentsInChildren<SkinnedMeshRenderer>().Any(part => part.enabled);
            Action<string> read = name =>
            {
                var owner = animal.Descriptor.Master.Value;
                rows.Add(new JObject { ["as"] = name, ["owner"] = owner == null ? null : PlanName(owner) ?? owner.UniqueId, ["mutual"] = owner != null && ReferenceEquals(owner.Descriptor.Pet, animal),
                    ["size"] = animal.Descriptor.State.Size.ToString(), ["ownerSize"] = owner?.Descriptor.OriginalSize.ToString(),
                    ["due"] = MountSaddleService.IsDue(animal), ["worn"] = MountSaddleService.On(animal.View) != null, ["drawn"] = drawn(animal),
                    ["others"] = new JArray(planUnits.Where(entry => entry.Value != animal && entry.Value.IsInState && MountSaddleService.WearsSaddles(entry.Value)).Select(entry => (object)new JObject { ["unit"] = entry.Key,
                        ["due"] = MountSaddleService.IsDue(entry.Value), ["worn"] = MountSaddleService.On(entry.Value.View) != null, ["drawn"] = drawn(entry.Value) }).ToArray()) });
            };
            try
            {
                yield return PlanSeconds(2f);
                read("found");
                foreach (var owner in owners)
                {
                    animal.Descriptor.Master = owner ?? former;
                    held.SetValue((owner ?? former).Descriptor, owner == null ? default(UnitReference) : (UnitReference)animal);
                    yield return PlanSeconds(2f);
                    read(owner == null ? "withdrawn" : "given");
                    foreach (var pair in before) held.SetValue(pair.Key.Descriptor, pair.Value);
                    animal.Descriptor.Master = first;
                }
                yield return PlanSeconds(2f);
                read("returned");
            }
            finally
            {
                // Each is put back on its own: one that fails keeps none of the others.
                Exception fault = null;
                foreach (var pair in before) try { held.SetValue(pair.Key.Descriptor, pair.Value); } catch (Exception error) { fault = fault ?? error; }
                try { animal.Descriptor.Master = first; } catch (Exception error) { fault = fault ?? error; }
                if (fault != null) result["restoreFault"] = fault.GetType().Name + ": " + fault.Message;
            }
            if (result["restoreFault"] != null) throw new InvalidOperationException("The owners were not put back: " + result["restoreFault"]);
            yield return PlanWait(PlanControlsSettled, 20, "the settled mounted controls after the owners' return");
        }

        private IEnumerator PlanSeconds(float seconds)
        {
            var until = Time.unscaledTime + seconds;
            return PlanWait(() => Time.unscaledTime >= until, 20, "a short while");
        }

        // The owner's companion feature is removed. The disposable pet first leaves the plan's AI lease, exactly restored
        // while it still has its master (as a retraining drops a unit before it leaves); then the game releases it
        // (AddPet.OnFactDeactivate), it leaves the world, and its owner holds no mount control any more.
        private IEnumerator PlanRelinquish(string key, UnitEntityData owner, BlueprintUnitFact feature, JObject result)
        {
            var pet = owner.Descriptor.Pet;
            UnitEntityData named;
            if (!planUnits.TryGetValue(key + "Mount", out named) || !ReferenceEquals(named, pet) || PlanMounted(pet))
                throw new InvalidOperationException("Only a named companion on foot is released");
            yield return PlanWait(() => pet.Commands.Empty && owner.Commands.Empty, 20, "an idle pair before the companion leaves");
            PlanLease(fixturePair.Where(unit => unit != pet).ToArray());
            planUnits.Remove(key + "Mount");
            planSeats.Armed = false;
            owner.Descriptor.RemoveFact(feature);
            if (owner.Descriptor.Pet != null) throw new InvalidOperationException("The game kept the companion after its feature was removed");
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
                ["worldScale"] = PlanVector(view.lossyScale), ["avatarLocalScale"] = PlanVector(avatar.transform.localScale), ["avatarIsView"] = avatar.transform == view, ["corpulence"] = unit.View.Corpulence,
                ["armor"] = unit.Body.Armor.MaybeItem?.Blueprint.AssetGuid };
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
        private sealed class PlanSurface
        {
            internal Vector3[] Points = new Vector3[0];
            internal int[] Triangles = new int[0];
            // Which points the head and neck carry. An Elk that throws its head back holds an antler over its own spine: that is no back to sit on.
            // None is known for a mesh whose weights cannot be read (the Monitor Lizard's).
            internal bool[] Head = new bool[0];
            internal IEnumerable<Vector3> HeadPoints => Points.Where((point, index) => Head[index]);
            internal Vector3[] Body => Points.Where((point, index) => !Head[index]).ToArray();

            // How deep a point lies under the skin: zero outside it. Inside is decided by three rays through the triangles
            // (two of three must cross an odd number), the depth is the distance to the nearest vertex.
            internal float Inside(Vector3 point)
            {
                if (Triangles.Length == 0) return float.NaN;
                var votes = 0;
                foreach (var ray in InsideRays)
                {
                    var crossings = 0;
                    for (var index = 0; index + 2 < Triangles.Length; index += 3)
                    {
                        var first = Points[Triangles[index]]; var edge1 = Points[Triangles[index + 1]] - first; var edge2 = Points[Triangles[index + 2]] - first;
                        var h = Vector3.Cross(ray, edge2); var det = Vector3.Dot(edge1, h);
                        if (det > -1e-9f && det < 1e-9f) continue;
                        var inverse = 1f / det; var from = point - first; var u = Vector3.Dot(from, h) * inverse;
                        if (u < 0f || u > 1f) continue;
                        var q = Vector3.Cross(from, edge1); var v = Vector3.Dot(ray, q) * inverse;
                        if (v < 0f || u + v > 1f) continue;
                        if (Vector3.Dot(edge2, q) * inverse > 1e-5f) crossings++;
                    }
                    votes += crossings & 1;
                }
                if (votes < 2) return 0f;
                var nearest = float.MaxValue;
                foreach (var vertex in Points) nearest = Math.Min(nearest, (vertex - point).sqrMagnitude);
                return (float)Math.Sqrt(nearest);
            }
            private static readonly Vector3[] InsideRays = { new Vector3(1f, 0.013f, 0.007f), new Vector3(-1f, 0.011f, -0.009f), new Vector3(0.009f, 1f, 0.013f) };
        }

        private static PlanSurface PlanMountSurface(UnitEntityData mount, UnitEntityData rider)
        {
            var root = mount.View.transform;
            var points = new List<Vector3>(); var triangles = new List<int>(); var head = new List<bool>();
            foreach (var renderer in mount.View.GetComponentsInChildren<SkinnedMeshRenderer>(false)
                .Where(value => value.sharedMesh != null && !MountSaddleService.IsSaddle(value) && value.GetComponentInParent<Kingmaker.View.UnitEntityView>() == mount.View && (rider?.View == null || !value.transform.IsChildOf(rider.View.transform)))
                .OrderByDescending(value => value.sharedMesh.vertexCount).Take(2))
            {
                var mesh = new Mesh();
                try
                {
                    renderer.BakeMesh(mesh);
                    var toWorld = Matrix4x4.TRS(renderer.transform.position, renderer.transform.rotation, Vector3.one);
                    var first = points.Count;
                    foreach (var vertex in mesh.vertices) points.Add(root.InverseTransformPoint(toWorld.MultiplyPoint3x4(vertex)));
                    foreach (var index in mesh.triangles) triangles.Add(first + index);
                    head.AddRange(PlanHeadPoints(renderer, root, points.Count - first));
                }
                // A mesh that cannot be baked leaves no surface: the seat row then says so instead of measuring against nothing.
                catch (Exception) { }
                finally { UnityEngine.Object.Destroy(mesh); }
            }
            while (head.Count < points.Count) head.Add(false);
            return new PlanSurface { Points = points.ToArray(), Triangles = triangles.ToArray(), Head = head.ToArray() };
        }

        // The points of one mesh that bones from the neck on carry by more than half.
        private static bool[] PlanHeadPoints(SkinnedMeshRenderer renderer, Transform root, int count)
        {
            var result = new bool[count];
            var bones = renderer.bones; var weights = renderer.sharedMesh.isReadable ? renderer.sharedMesh.boneWeights : null;
            if (weights == null || weights.Length != count || bones == null) return result;
            var carried = bones.Select(bone =>
            {
                for (var up = bone; up != null && up != root; up = up.parent)
                    if (up.name.IndexOf("neck", StringComparison.OrdinalIgnoreCase) >= 0 || up.name.IndexOf("head", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                return false;
            }).ToArray();
            Func<int, float, float> share = (bone, weight) => bone >= 0 && bone < carried.Length && carried[bone] ? weight : 0f;
            for (var index = 0; index < count; index++)
            {
                var weight = weights[index];
                result[index] = share(weight.boneIndex0, weight.weight0) + share(weight.boneIndex1, weight.weight1) + share(weight.boneIndex2, weight.weight2) + share(weight.boneIndex3, weight.weight3) > 0.5f;
            }
            return result;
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

        // The saddle as it is drawn in this frame, against the back it was made for: metres in the back's own frame, from the declared top of the coat.
        // Read from the baked mesh alone, so a saddle of the wrong size, height or direction shows whatever the service says of it.
        private static JObject PlanDrawnSaddle(UnitEntityData mount, UnitEntityData rider, MountSaddleBinding saddle)
        {
            var back = MountedRiderProfileCatalog.BarebackSeat(mount.Blueprint.AssetGuid);
            return back == null ? null : PlanDrawnSaddle(mount, rider, saddle?.Renderer, saddle?.Data.PadVertexEnd ?? 0, back.AnchorBoneName, back.SeatTopInAnchorBone, back.UpInAnchorBone, back.ForwardInAnchorBone);
        }

        // The Riding Dog's, worn by the renderer that held its older pad.
        internal static JObject PlanDrawnDogSaddle(UnitEntityData dog, UnitEntityData rider)
        {
            var tack = RidingDogTackService.Bindings(dog.View).FirstOrDefault();
            return tack == null || !tack.WearsHorseSaddle ? null : PlanDrawnSaddle(dog, rider, tack.Renderer, tack.SaddlePadStart, SaddleSeat.RidingDogAnchor, SaddleSeat.RidingDogSeatTop, SaddleSeat.RidingDogUp, SaddleSeat.RidingDogForward);
        }

        private static JObject PlanDrawnSaddle(UnitEntityData mount, UnitEntityData rider, SkinnedMeshRenderer drawn, int padStart, string anchorName, PoseVector3 seatTop, PoseVector3 seatUp, PoseVector3 seatForward)
        {
            var root = mount.View.transform;
            var bone = Sprint5Fixture.Bone(root, anchorName);
            if (drawn?.sharedMesh == null || bone == null) return null;
            var mesh = new Mesh();
            try
            {
                drawn.BakeMesh(mesh);
                var toWorld = Matrix4x4.TRS(drawn.transform.position, drawn.transform.rotation, Vector3.one);
                var top = bone.TransformPoint(new Vector3(seatTop.X, seatTop.Y, seatTop.Z));
                PoseVector3 right, up, forward;
                Func<PoseVector3, PoseVector3> turned = value => { var now = bone.TransformDirection(new Vector3(value.X, value.Y, value.Z)); return new PoseVector3(now.x, now.y, now.z); };
                BarebackSeatSolver.BackFrame(turned(seatUp), turned(seatForward), out right, out up, out forward);
                Func<Vector3, Vector3> inBack = world => { var p = world - top; var q = new PoseVector3(p.x, p.y, p.z); return new Vector3(PoseVector3.Dot(q, right), PoseVector3.Dot(q, up), PoseVector3.Dot(q, forward)); };
                var points = mesh.vertices.Select(vertex => inBack(toWorld.MultiplyPoint3x4(vertex))).ToArray();
                // The live coat right under the seat, read along the back's own upright, so a slope changes nothing: near zero, or saddle and rider float or sink together.
                var tall = root.lossyScale.y;
                var skin = PlanMountSurface(mount, rider); var body = skin.Points.Select(point => inBack(root.TransformPoint(point))).ToArray(); var coat = float.NaN;
                // Where that upright leaves the skin, on the triangle itself: a dog's back has too few vertices to stand for it.
                for (var index = 0; index + 2 < skin.Triangles.Length; index += 3)
                {
                    Vector3 a = body[skin.Triangles[index]], b = body[skin.Triangles[index + 1]], c = body[skin.Triangles[index + 2]];
                    var area = (b.x - a.x) * (c.z - a.z) - (c.x - a.x) * (b.z - a.z); if (Math.Abs(area) < 1e-9f) continue;
                    float u = (c.x * a.z - a.x * c.z) / area, v = (a.x * b.z - b.x * a.z) / area; if (u < 0f || v < 0f || u + v > 1f) continue;
                    var height = a.y + u * (b.y - a.y) + v * (c.y - a.y); if (float.IsNaN(coat) || height > coat) coat = height;
                }
                float first = points.Min(p => p.z), last = points.Max(p => p.z), length = last - first;
                var seat = points.Where(p => Math.Abs(p.x) < 0.08f * length && Math.Abs(p.z) < 0.08f * length).Select(p => p.y).DefaultIfEmpty(float.NaN).Max();
                // Its direction, from the middles of the front and the rear of what stands above the seat: pommel, cantle and bedroll. The flaps are no
                // measure, for an uneven coat pushes one farther out than the other.
                var raised = points.Where(p => p.y > seat + 0.01f * length).ToArray(); float foremost = raised.Max(p => p.z), rearmost = raised.Min(p => p.z);
                Func<Vector3[], Vector2> middle = part => new Vector2(0.5f * (part.Min(p => p.x) + part.Max(p => p.x)), part.Average(p => p.z));
                Vector2 front = middle(raised.Where(p => p.z > foremost - 0.15f * length).ToArray()), rear = middle(raised.Where(p => p.z < rearmost + 0.15f * length).ToArray());
                return new JObject { ["length"] = PlanMeasure(length), ["seatHeight"] = PlanMeasure(seat), ["askewDegrees"] = Math.Round(Math.Atan2(front.x - rear.x, front.y - rear.y) * 180.0 / Math.PI, 2),
                    ["width"] = PlanMeasure(points.Max(p => p.x) - points.Min(p => p.x)), ["coat"] = PlanMeasure(coat), ["blanket"] = PlanMeasure(points.Skip(padStart).Select(p => p.z).DefaultIfEmpty(float.NaN).Average()), ["mountScale"] = PlanMeasure(tall) };
            }
            catch (Exception error) { return new JObject { ["fault"] = error.GetType().Name + ": " + error.Message }; }
            finally { UnityEngine.Object.Destroy(mesh); }
        }

        // How far the declared seat point is off the live coat in this frame. The coat is read in a column 0.08 to either side along the
        // spine, so on a tilted back its highest point lies up to 0.08 x tan(tilt) above the seat's own place: only that side is excused.
        private static float PlanTopError(float declaredMinusCoat, float tiltDegrees) => declaredMinusCoat >= 0f ? declaredMinusCoat :
            Math.Max(0f, -declaredMinusCoat - 0.08f * Mathf.Tan(Math.Min(60f, tiltDegrees) * Mathf.Deg2Rad));

        // How far the middle of the hip joints is from its place on the saddle, in world metres: that place from the live bone of the back, the rider's own thigh and the saddle of a Medium
        // rider, which every pair of these plans wears before the Mount order already. Not from what the pose takes for the saddle: a rider that dropped to the bare back would be in its place.
        private static float PlanHipsOffSeat(UnitEntityData rider, UnitEntityData mount)
        {
            var root = mount.View.transform; var avatar = rider.View.CharacterAvatar.transform; var scale = Math.Abs(root.lossyScale.y);
            var back = PlanSeatedBack(rider, mount); var bone = back == null ? null : Sprint5Fixture.Bone(root, back.AnchorBoneName);
            if (bone == null) throw new InvalidOperationException("The seat's own bone was not found");
            Func<Vector3, PoseVector3> pose = value => new PoseVector3(value.x, value.y, value.z); Func<PoseVector3, Vector3> point = value => new Vector3(value.X, value.Y, value.Z);
            PoseVector3 right, up, forward;
            BarebackSeatSolver.BackFrame(pose(root.InverseTransformDirection(bone.TransformDirection(point(back.UpInAnchorBone)))), pose(root.InverseTransformDirection(bone.TransformDirection(point(back.ForwardInAnchorBone)))), out right, out up, out forward);
            Vector3 left = Sprint5Fixture.Bone(avatar, "L_Up_leg").position, other = Sprint5Fixture.Bone(avatar, "R_Up_leg").position;
            var thigh = Vector3.Distance(left, Sprint5Fixture.Bone(avatar, "L_leg").position) / scale; var top = pose(root.InverseTransformPoint(bone.TransformPoint(point(back.SeatTopInAnchorBone))));
            return (root.InverseTransformPoint(0.5f * (left + other)) - point(SaddleSeat.HipCentre(top, up, forward, SaddleSeat.MediumScale / scale, thigh))).magnitude * scale;
        }

        // What one look measured, value by value, so that a recorded run can be judged again by a stricter reader: the seat's places in the animal's own frame, the depths and the head in metres
        // of the world. One line of text a look, for the record is written with every number of a list on a line of its own.
        private static readonly string[] PlanLookPlaces = { "hips", "declaredSeatTop", "backUp", "backForward", "leftKnee", "rightKnee", "leftFoot", "rightFoot", "riderRoot", "mountWorldScale" };
        private static readonly string[] PlanLookValues = { "hipsAboveSurface", "hipsInside", "thighInside", "kneeInside", "shinInside", "footInside", "besideBack.leftKnee", "besideBack.rightKnee", "besideBack.leftFoot", "besideBack.rightFoot",
            "legsOnOneSide", "declaredTopMinusSurface", "backTiltDegrees", "leftKneeBendDegrees", "rightKneeBendDegrees", "headToTrunk", "headBoneToTrunk", "headContact.gap", "headContact.line", "headContact.touching", "headContact.headTriangles", "headContact.riderTriangles", "headContact.unread", "headContact.part", "headContact.fault",
            "riderMesh.thigh.deepest", "riderMesh.shin.deepest", "riderMesh.boot.deepest", "riderMesh.upper.deepest", "riderMesh.carried.deepest", "riderMesh.shinPoints", "riderMesh.bootPoints", "riderMesh.vertices", "riderMesh.mountTriangles",
            "riderMesh.skinCheck.spineBoneDepth", "riderMesh.skinCheck.underBellyDepth", "riderMesh.bakeCheck.nearestToHead", "riderMesh.bakeCheck.nearestToKnee", "riderMesh.bakeCheck.nearestToFoot", "riderMesh.fault" };
        private static JArray PlanLookFields() => new JArray(new[] { "step", "frame", "moving", "acting", "striking", "hipsOffSeat", "saddleSize", "thigh", "ruleDistance", "untrusted" }.Concat(PlanLookPlaces).Concat(PlanLookValues).Select(name => (object)name).ToArray());
        private static string PlanLook(string step, bool moving, bool acting, bool striking, float off, UnitEntityData rider, UnitEntityData mount, JObject seat, string untrusted)
        {
            var avatar = rider.View.CharacterAvatar.transform;
            var row = new JArray(step, Time.frameCount, moving, acting, striking, Math.Round(off, 4), rider.View.GetComponent<MountedRiderPoseAdapter>()?.SaddleSize,
                Math.Round(Vector3.Distance(Sprint5Fixture.Bone(avatar, "L_Up_leg").position, Sprint5Fixture.Bone(avatar, "L_leg").position), 4), Math.Round((PlanFlat(rider.Position) - PlanFlat(mount.Position)).magnitude, 4), untrusted);
            foreach (var name in PlanLookPlaces) row.Add(seat[name] is JObject at ? new JArray(at["x"], at["y"], at["z"]) : null);
            foreach (var name in PlanLookValues) row.Add(seat.SelectToken(name));
            return row.ToString(Newtonsoft.Json.Formatting.None);
        }

        private JObject PlanSeatGeometry(UnitEntityData rider, UnitEntityData mount, PlanSurface skin)
        {
            var surface = skin.Points;
            var root = mount.View.transform; var avatar = rider.View.CharacterAvatar.transform;
            Func<string, Vector3> at = name => root.InverseTransformPoint(Sprint5Fixture.Bone(avatar, name).position);
            var leftHip = at("L_Up_leg"); var rightHip = at("R_Up_leg"); var hips = 0.5f * (leftHip + rightHip);
            var leftKnee = at("L_leg"); var rightKnee = at("R_leg"); var leftFoot = at("L_foot"); var rightFoot = at("R_foot");
            var body = skin.Body; var cut = new PlanSurfaceCut(body, hips.z, 0.10f);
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
                // The upright outline seen from above (only meaningful while the back is level).
                ["leftKneeOutside"] = PlanMeasure(kneeCut.Outside(leftKnee)), ["rightKneeOutside"] = PlanMeasure(kneeCut.Outside(rightKnee)),
                ["leftFootOutside"] = PlanMeasure(footCut.Outside(leftFoot)), ["rightFootOutside"] = PlanMeasure(footCut.Outside(rightFoot)),
                // How deep each joint and the middle of each limb lies under the live skin, in the pose of this frame: zero is outside.
                ["hipsInside"] = PlanMeasure(skin.Inside(hips)),
                ["thighInside"] = PlanMeasure(Math.Max(skin.Inside(0.5f * (leftHip + leftKnee)), skin.Inside(0.5f * (rightHip + rightKnee)))),
                ["kneeInside"] = PlanMeasure(Math.Max(skin.Inside(leftKnee), skin.Inside(rightKnee))),
                ["shinInside"] = PlanMeasure(Math.Max(skin.Inside(0.5f * (leftKnee + leftFoot)), skin.Inside(0.5f * (rightKnee + rightFoot)))),
                ["footInside"] = PlanMeasure(Math.Max(skin.Inside(leftFoot), skin.Inside(rightFoot))),
                ["leftKneeBendDegrees"] = Math.Round(Vector3.Angle(leftHip - leftKnee, leftFoot - leftKnee), 1),
                ["rightKneeBendDegrees"] = Math.Round(Vector3.Angle(rightHip - rightKnee, rightFoot - rightKnee), 1)
            };
            var back = PlanSeatedBack(rider, mount);
            var bone = back == null ? null : Sprint5Fixture.Bone(root, back.AnchorBoneName);
            if (bone != null)
            {
                var top = root.InverseTransformPoint(bone.TransformPoint(new Vector3(back.SeatTopInAnchorBone.X, back.SeatTopInAnchorBone.Y, back.SeatTopInAnchorBone.Z)));
                seat["anchorBone"] = PlanVector(root.InverseTransformPoint(bone.position));
                // How far the back under the seat is tilted from the mount's own upright (the legs follow it, the torso does not).
                seat["backTiltDegrees"] = Math.Round(Vector3.Angle(root.up, bone.TransformDirection(new Vector3(back.UpInAnchorBone.X, back.UpInAnchorBone.Y, back.UpInAnchorBone.Z))), 1);
                seat["declaredSeatTop"] = PlanVector(top);
                // The directions a saddle is raised in and the hips sit behind its dip in; the hips' own clearance over it is upright.
                seat["backForward"] = PlanVector(root.InverseTransformDirection(bone.TransformDirection(new Vector3(back.ForwardInAnchorBone.X, back.ForwardInAnchorBone.Y, back.ForwardInAnchorBone.Z))).normalized);
                seat["backUp"] = PlanVector(root.InverseTransformDirection(bone.TransformDirection(new Vector3(back.UpInAnchorBone.X, back.UpInAnchorBone.Y, back.UpInAnchorBone.Z))).normalized);
                // The declared seat point against the live coat under it, and the declared outline against the live one.
                var own = new PlanSurfaceCut(body, top.z, 0.08f);
                seat["declaredTopMinusSurface"] = PlanMeasure(own.Count == 0 ? float.NaN : top.y - own.Top);
                var outline = new JArray();
                foreach (var depth in new[] { 0.03f, 0.06f, 0.10f, 0.16f, 0.20f, 0.30f, 0.40f, 0.50f })
                    outline.Add(new JArray(depth, Math.Round(back.HalfWidthAt(depth), 3), Math.Round(own.HalfWidthAt(own.Top - depth), 3)));
                seat["outlineDepthDeclaredLive"] = outline;
            }
            // Both legs on one side of the back they sit on. A measured back sways by up to 36 cm and rolls in the animal's own animations (the Dog's)
            // and the rider with it, so its own middle and its own right are asked, not the animal's standing place.
            var legsFrom = PlanSeatSampling.LegsFrom((string)planDocument?["name"], back != null, mount.Blueprint.AssetGuid == MountedRiderProfileCatalog.RidingDogBlueprintGuid, mount.Blueprint.AssetGuid == SupportedMountedProfiles.HorseBlueprintGuid);
            var middle = new[] { 0f, 0f, 0f }; var up = new[] { 0f, 1f, 0f }; var ahead = new[] { 0f, 0f, 1f };
            var dogSaddle = legsFrom == PlanSeatSampling.Dog; var horseSaddle = legsFrom == PlanSeatSampling.Horse ? MountedRiderPoseProfiles.HorseSaddle : null;
            var under = dogSaddle || horseSaddle != null ? Sprint5Fixture.Bone(root, dogSaddle ? SaddleSeat.RidingDogAnchor : horseSaddle.AnchorBoneName) : bone;
            if (under == null && (dogSaddle || horseSaddle != null)) throw new InvalidOperationException("The " + legsFrom + " was not found");
            if (under != null)
            {
                var on = horseSaddle ?? back; Func<Vector3, float[]> three = value => new[] { value.x, value.y, value.z };
                Func<PoseVector3, float[]> direction = value => three(root.InverseTransformDirection(under.TransformDirection(new Vector3(value.X, value.Y, value.Z))));
                var top = dogSaddle ? SaddleSeat.RidingDogSeatTop : on.SeatTopInAnchorBone;
                middle = three(root.InverseTransformPoint(under.TransformPoint(new Vector3(top.X, top.Y, top.Z))));
                up = direction(dogSaddle ? SaddleSeat.RidingDogUp : on.UpInAnchorBone); ahead = direction(dogSaddle ? SaddleSeat.RidingDogForward : on.ForwardInAnchorBone);
            }
            Func<Vector3, float> beside = point => PlanSeatSampling.Beside(new[] { point.x, point.y, point.z }, middle, up, ahead);
            seat["legsFrom"] = legsFrom;
            seat["besideBack"] = new JObject { ["leftKnee"] = Math.Round(beside(leftKnee), 4), ["rightKnee"] = Math.Round(beside(rightKnee), 4), ["leftFoot"] = Math.Round(beside(leftFoot), 4), ["rightFoot"] = Math.Round(beside(rightFoot), 4) };
            seat["legsOnOneSide"] = PlanSeatSampling.OneSide(beside(leftKnee), beside(rightKnee), beside(leftFoot), beside(rightFoot));
            // How far the hips are beside what the seat hangs from: the live source bone of an animated seat (the Horse's whole back sways by
            // some centimetres while it idles, and the seat with it), else the rider's own root.
            var profile = SupportedMountedProfiles.Resolve(rider, mount);
            var source = profile != null && profile.UsesAnimatedSaddle ? Sprint5Fixture.Bone(root, profile.SourceAnchorName) : null;
            seat["hipsBesideSeat"] = Math.Round(hips.x - root.InverseTransformPoint(source != null ? source.position : rider.View.transform.position).x, 4);
            // How near the animal's own head (its antlers with it) comes to the line from the rider's hips to their head: world metres.
            // A tine thinner than the body it enters lies under no skin of the rider's, so this is asked apart from the mesh depths below.
            var riderHead = Sprint5Fixture.Bone(avatar, "Head"); var headPoints = skin.HeadPoints.ToArray();
            seat["headPoints"] = headPoints.Length;
            seat["headToTrunk"] = PlanMeasure(riderHead == null || headPoints.Length == 0 ? float.NaN :
                headPoints.Min(point => PlanSegmentDistance(point, hips, root.InverseTransformPoint(riderHead.position))) * Math.Abs(root.lossyScale.y));
            // A skin whose weights cannot be read (the Monitor Lizard's) names no head: there the head bones themselves are followed, which lie inside it.
            seat["headBoneToTrunk"] = null;
            if (headPoints.Length == 0 && riderHead != null)
            {
                var trunkEnd = root.InverseTransformPoint(riderHead.position);
                // Switched-off nodes too, as the seat's own bone is found: a search without them found none on the Monitor Lizard (run 52255371648).
                var nodes = root.GetComponentsInChildren<Transform>(true); var skulls = nodes.Where(value => !value.IsChildOf(rider.View.transform) &&
                    (value.name.IndexOf("head", StringComparison.OrdinalIgnoreCase) >= 0 || value.name.IndexOf("jaw", StringComparison.OrdinalIgnoreCase) >= 0)).ToArray();
                seat["headBones"] = skulls.Length + " of " + nodes.Length + " nodes, " + skulls.Count(value => value.gameObject.activeInHierarchy) + " switched on";
                if (skulls.Length > 0) seat["headBoneToTrunk"] = Math.Round(skulls.Min(value => PlanSegmentDistance(root.InverseTransformPoint(value.position), hips, trunkEnd)) * Math.Abs(root.lossyScale.y), 4);
            }
            // The drawn rider against the drawn mount: the bones above only say where the skeleton is.
            seat["riderMesh"] = PlanRiderMesh(rider, mount);
            // The line says nothing of a thin or a broad body, nor of what passes between two corners: the drawn faces do.
            if (riderHead != null && headPoints.Length != 0) seat["headContact"] = PlanHeadContact(rider, mount, skin, hips, root.InverseTransformPoint(riderHead.position));
            return seat;
        }

        private static JArray PlanNaturalWeapons(UnitEntityData animal) =>
            new JArray(new[] { animal.Body.PrimaryHand.MaybeWeapon, animal.Body.SecondaryHand.MaybeWeapon }.Concat(animal.Body.AdditionalLimbs.Select(limb => limb.MaybeWeapon))
                .Where(weapon => weapon != null && weapon.Blueprint.Category != Kingmaker.Enums.WeaponCategory.UnarmedStrike).Select(weapon => (object)CavalierPlanTrace.Of(weapon.Blueprint)).ToArray());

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
                ["pairRefusal"] = SupportedMountedProfiles.DescribeRefusal(rider, mount),
                // The animal's own weapons as the game holds them now: what one full attack on foot has to swing, whatever a mod gave it.
                ["naturalWeapons"] = PlanNaturalWeapons(mount) };
            if (MountSaddleService.WearsSaddles(mount))
            {
                var saddle = MountSaddleService.On(mount.View);
                // Drawn: the view's own renderer list holds it, so fog and fading treat it as part of the animal.
                row["companion"]["saddle"] = new JObject { ["worn"] = saddle != null, ["size"] = saddle == null ? 0.0 : Math.Round(saddle.FitScale * mount.View.transform.lossyScale.y, 4), ["key"] = saddle?.Key,
                    ["settled"] = MountSaddleService.IsSettled(mount), ["brightness"] = Math.Round(MountSaddleService.Current?.Brightness ?? 0f, 1), ["drawn"] = PlanDrawnSaddle(mount, rider, saddle), ["vertices"] = saddle?.Renderer.sharedMesh?.vertexCount,
                    ["drawnWithAnimal"] = saddle != null && mount.View.Renderers != null && mount.View.Renderers.Contains(saddle.Renderer), ["enabled"] = saddle?.Renderer.enabled,
                    ["material"] = saddle?.Renderer.sharedMaterial?.shader?.name, ["texture"] = saddle?.Renderer.sharedMaterial?.mainTexture?.width,
                    ["made"] = saddle?.Renderer.GetInstanceID(), ["textureMade"] = saddle?.Renderer.sharedMaterial?.mainTexture?.GetInstanceID() };
            }
            if (RidingDogTackService.IsRidingDog(mount))
            {
                var tacks = RidingDogTackService.Bindings(mount.View).ToList(); var tack = tacks.FirstOrDefault();
                // Its own renderer and leather by identity, so a saddle made anew shows; one dog wears one.
                row["companion"]["tack"] = new JObject { ["worn"] = tack != null, ["count"] = tacks.Count, ["shown"] = tack?.Renderer != null && tack.Renderer.enabled && tack.Renderer.gameObject.activeInHierarchy, ["meshMade"] = tack?.Renderer?.sharedMesh?.GetInstanceID(), ["brightness"] = Math.Round(MountSaddleService.Current?.Brightness ?? 0f, 1),
                    ["made"] = tack?.Renderer?.GetInstanceID(), ["texture"] = tack?.Renderer?.sharedMaterial?.mainTexture?.width, ["textureMade"] = tack?.Renderer?.sharedMaterial?.mainTexture?.GetInstanceID(), ["horseSaddle"] = tack?.WearsHorseSaddle, ["vertices"] = tack?.Renderer?.sharedMesh?.vertexCount, ["drawnWithAnimal"] = tack?.AdoptedByView, ["drawn"] = PlanDrawnDogSaddle(mount, rider) };
            }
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
            row["saddleSize"] = rider.View.GetComponent<MountedRiderPoseAdapter>()?.SaddleSize;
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
                if (surface.Points.Length != 0)
                {
                    var points = surface.Points;
                    var minimum = points.Min(point => point.z); var maximum = points.Max(point => point.z);
                    var slices = new JArray();
                    for (var z = (float)Math.Ceiling(minimum * 10f) / 10f; z <= maximum; z += 0.1f)
                    {
                        var cut = new PlanSurfaceCut(points, z, 0.05f);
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
            internal int Frames, Moving, Acting, LegsOnOneSide, Striking, Strikes;
            internal double Struck = double.MinValue;
            internal float MaximumHipsBesideCentre, MaximumHipsOffSeat = -1f; internal string WorstOffSeat;
            internal float MinimumHipsAboveSurface = float.MaxValue, MaximumHipsAboveSurface = float.MinValue, MaximumRootDistance, MaximumDeclaredTopError,
                MaximumHipsInside, MaximumThighInside, MaximumKneeInside, MaximumShinInside, MaximumFootInside, MaximumTiltDegrees, MaximumYawDegrees;
            internal string WorstHips, WorstLeg, WorstHead, WorstSide, WorstYaw, Fault;
            internal float MinimumHeadToTrunk = float.MaxValue, MinimumHeadGap = float.MaxValue; internal string WorstHeadGap, FirstHeadUnclear; internal JArray HeadContacts = new JArray(); internal float MinimumHeadBone = float.MaxValue; internal string WorstHeadBone; internal int HeadBoneFrames; internal int HeadFrames, HeadNear, HeadUnclear;
            // The drawn rider's deepest vertex under the mount's skin, by part, over the sampled frames (world metres).
            internal readonly Dictionary<string, float> MeshDeepest = new Dictionary<string, float>(); internal readonly Dictionary<string, int> MeshOver5 = new Dictionary<string, int>();
            internal readonly Dictionary<string, string> MeshWorst = new Dictionary<string, string>(); internal int MeshFrames; internal string MeshFault;
            internal readonly BootCoverWatch Boots = new BootCoverWatch(); internal int Resizing; // The plans that watch the boots only.
            // There one row for every look: step, frame, the animal's clip and its time, then the covered points and all points of the left and of the right boot.
            internal readonly JArray BootFrames = new JArray(); internal int BootFramesLost;
            internal readonly Dictionary<string, float> StillYaw = new Dictionary<string, float>();
            // The frames of each step: a watch opened as an observation ends outlives the dismount, and its first frames can be the last rider's.
            internal readonly Dictionary<string, int> ByStep = new Dictionary<string, int>(), OneSideByStep = new Dictionary<string, int>();
            internal string Step; internal double StepStarted; internal int StepShots; internal bool StepReared; internal int StepRuns; internal double StepRan;
            internal readonly Dictionary<string, float> BoneDeepest = new Dictionary<string, float>();
            // The plans that look at a rider throughout only: every look by itself (PlanLook). The reader wants one for every frame that was measured.
            internal readonly JArray Looks = new JArray(); internal bool KeepsLooks; internal int LooksLost;
            // The left-handed riders' plans only, one row a sampled frame: step, frame, the animal's clip and its time, the rider's clip and its
            // time, then the depth of the drawn shin and boot, and the depth of the other hand's shin and boot in the same frame. The reader wants
            // one row for every measured frame (meshFrames): a row that is not kept, or not whole, is counted and refuses the watch.
            internal readonly JArray Hands = new JArray(); internal bool ComparesHands; internal int HandsDropped, HandsBroken;
            // The rider's own leg bones on every second frame, and on every frame of a blow: a swing is over in a second, and a leg moves four centimetres in it.
            internal readonly JArray Poses = new JArray(); internal int PosesLost, PoseFrame = -1;
            // Every skin of the animal too little to be judged by that any sampled frame drew, by name and size, for the one who reads the run.
            internal readonly SortedSet<string> SmallSkins = new SortedSet<string>(StringComparer.Ordinal);
            internal JObject Report() => new JObject { ["frames"] = Frames, ["framesByStep"] = new JObject(ByStep.Select(entry => new JProperty(entry.Key, entry.Value))), ["legsOnOneSideByStep"] = new JObject(OneSideByStep.Select(entry => new JProperty(entry.Key, entry.Value))), ["moving"] = Moving, ["acting"] = Acting, ["striking"] = Striking, ["fault"] = Fault,
                ["framesLegsOnOneSide"] = LegsOnOneSide, ["firstLegsOnOneSide"] = WorstSide, ["maximumHipsBesideCentre"] = Math.Round(MaximumHipsBesideCentre, 4),
                ["maximumHipsOffSeat"] = MaximumHipsOffSeat < 0f ? (double?)null : Math.Round(MaximumHipsOffSeat, 4), ["worstHipsOffSeat"] = WorstOffSeat,
                ["minimumHipsAboveSurface"] = Frames == 0 ? (double?)null : Math.Round(MinimumHipsAboveSurface, 4), ["maximumHipsAboveSurface"] = Frames == 0 ? (double?)null : Math.Round(MaximumHipsAboveSurface, 4),
                ["maximumHipsInside"] = Math.Round(MaximumHipsInside, 4), ["maximumThighInside"] = Math.Round(MaximumThighInside, 4), ["maximumKneeInside"] = Math.Round(MaximumKneeInside, 4),
                ["maximumShinInside"] = Math.Round(MaximumShinInside, 4), ["maximumFootInside"] = Math.Round(MaximumFootInside, 4), ["maximumBackTiltDegrees"] = Math.Round(MaximumTiltDegrees, 1), ["maximumBackYawDegrees"] = Math.Round(MaximumYawDegrees, 1), ["worstYaw"] = WorstYaw, ["stillYaw"] = new JObject(StillYaw.Select(entry => new JProperty(entry.Key, Math.Round(entry.Value, 1)))),
                ["maximumDeclaredTopError"] = Math.Round(MaximumDeclaredTopError, 4), ["maximumRiderEntityDistance"] = Math.Round(MaximumRootDistance, 4),
                ["headContacts"] = HeadContacts, ["headBoneFrames"] = HeadBoneFrames, ["minimumHeadBoneToTrunk"] = HeadBoneFrames == 0 ? (double?)null : Math.Round(MinimumHeadBone, 4), ["worstHeadBone"] = WorstHeadBone, ["headFrames"] = HeadFrames, ["minimumHeadToTrunk"] = HeadFrames == 0 ? (double?)null : Math.Round(MinimumHeadToTrunk, 4), ["worstHead"] = WorstHead, ["framesHeadNear"] = HeadNear, ["framesHeadUnclear"] = HeadUnclear, ["firstHeadUnclear"] = FirstHeadUnclear, ["minimumHeadGap"] = MinimumHeadGap == float.MaxValue ? (double?)null : Math.Round(MinimumHeadGap, 4), ["worstHeadGap"] = WorstHeadGap, ["worstHips"] = WorstHips, ["worstLeg"] = WorstLeg, ["meshFrames"] = MeshFrames, ["meshFault"] = MeshFault,
                ["smallMountSkins"] = new JArray(SmallSkins), ["meshDeepest"] = new JObject(MeshDeepest.Select(part => new JProperty(part.Key, Math.Round(part.Value, 4)))),
                ["boneDeepest"] = new JObject(BoneDeepest.OrderByDescending(entry => entry.Value).Take(10).Select(entry => new JProperty(entry.Key, Math.Round(entry.Value, 4)))),
                ["meshOver5cm"] = new JObject(MeshOver5.Select(part => new JProperty(part.Key, part.Value))),
                ["framesResizing"] = Resizing, ["bootCover"] = Boots.Frames == 0 ? null : new JObject { ["frames"] = Boots.Frames, ["leather"] = Boots.LeastLeather, ["coat"] = Boots.LeastCoat, ["leftPoints"] = Boots.LeastPoints[0], ["rightPoints"] = Boots.LeastPoints[1],
                    ["left"] = Boots.Covered[0], ["right"] = Boots.Covered[1], ["leftAt"] = Boots.At[0], ["rightAt"] = Boots.At[1], ["byFrame"] = BootFrames, ["byFrameLost"] = BootFramesLost },
                ["lookFields"] = KeepsLooks ? PlanLookFields() : null, ["looks"] = KeepsLooks ? Looks : null, ["looksLost"] = LooksLost,
                ["meshWorst"] = new JObject(MeshWorst.Select(part => new JProperty(part.Key, part.Value))) };
        }

        // How far the drawn size of a body still is from the one the game gives it, as a share of its own size.
        private static float PlanSizeLeft(UnitEntityData unit) => Math.Abs(unit.View.transform.localScale.y / unit.View.OriginalScale.y - unit.View.GetSizeScale());

        // The measured back under this rider: the Bear's and the Boar's always, the Horse's and the Mammoth's only while the seat uses it.
        private static BarebackSeatProfile PlanSeatedBack(UnitEntityData rider, UnitEntityData mount) =>
            SupportedMountedProfiles.Resolve(mount)?.Bareback ?? rider?.View?.GetComponent<MountedRiderPoseAdapter>()?.SeatedBack;

        // Called from every waiting frame of the plan. It never orders anything and never fails the plan: a fault is recorded.
        private void PlanSeatTick()
        {
            if (planTrace == null) return;
            try
            {
                var rider = PlanMountedRider();
                var mount = rider == null ? null : PlanMountOf(rider);
                if (rider == null || mount?.View == null || rider.View?.CharacterAvatar == null || !planSeats.Samples(PlanSeatedBack(rider, mount) != null))
                {
                    // Where a look was due and there was nothing to look at, the ones that are left do not speak for it.
                    if (Time.frameCount % 6 != 0 || !PlanSeatSampling.LookedAtThroughout((string)planDocument?["name"], planTrace.Step)) return;
                    if (planSeatWatch == null) planSeatWatch = new PlanSeatWatch();
                    if (planSeatWatch.Fault == null) planSeatWatch.Fault = "no mounted rider to look at in " + planTrace.Step + "@" + Time.frameCount;
                    return;
                }
                var watch = planSeatWatch ?? (planSeatWatch = new PlanSeatWatch());
                var step = planTrace.Step;
                if (watch.Step != step) { watch.Step = step; watch.StepStarted = elapsedSeconds; watch.StepShots = 0; watch.StepReared = false; watch.StepRuns = 0; watch.StepRan = 0; }
                var moving = mount.View.AgentASP != null && mount.View.AgentASP.Speed > 0.05f;
                var acting = !mount.Commands.Empty || !rider.Commands.Empty;
                // The animal's own strike is being played.
                var striking = mount.Commands.Raw.Any(command => command is Kingmaker.UnitLogic.Commands.UnitAttack && command.IsRunning && command.IsAnimating);
                var rearing = false;
                if (PlanComparesHands && planSeats.Fixed && Time.frameCount != watch.PoseFrame)
                {
                    watch.PoseFrame = Time.frameCount;
                    float poseTime; var poseClip = PlanLeadingClip(rider, out poseTime); // A blow's own clip in every frame, all else in every second one.
                    var kept = Time.frameCount % 2 == 0 || poseClip != null && poseClip.IndexOf("_attack", StringComparison.OrdinalIgnoreCase) >= 0;
                    var places = kept ? PlanLegPlaces(rider, mount) : null;
                    if (!kept) { }
                    else if (places == null || watch.Poses.Count >= 1500) watch.PosesLost++;
                    else watch.Poses.Add(new JArray(step, Time.frameCount, poseClip, Math.Round(poseTime, 3), places));
                }
                // In the left-handed plans one drawn frame counts once, however often the plan asks within it; elsewhere all stays as it was.
                // While a body of plan small-enlarged changes its size every frame counts, once: a boot hidden for three frames would fall between the others (Codex, walk-fix round 17).
                var plan = (string)planDocument?["name"]; var resizing = PlanSeatSampling.EveryFrameOfAChange(plan, PlanSizeLeft(rider), PlanSizeLeft(mount));
                float dogTime = 0f; var dogClip = PlanSeatSampling.WatchesBoots(plan) ? PlanLeadingClip(mount, out dogTime) : null;
                var every = resizing || PlanSeatSampling.EveryFrameOfAClip(plan, dogClip);
                if ((every || Time.frameCount % 6 == 0) && (!PlanComparesHands && !every && !PlanSeatSampling.OncePerFrame(plan) || Time.frameCount != planSeatSampled))
                {
                    planSeatSampled = Time.frameCount;
                    var seat = PlanSeatGeometry(rider, mount, PlanMountSurface(mount, rider));
                    if (seat["hipsAboveSurface"].Type == JTokenType.Null || seat["footInside"].Type == JTokenType.Null) { if (watch.Fault == null) watch.Fault = "no live surface under the seat"; return; }
                    var where = step + "@" + Time.frameCount + (moving ? ":moving" : "") + (acting ? ":acting" : "") + (striking ? ":striking" : "");
                    int ofStep; watch.ByStep.TryGetValue(step, out ofStep); watch.ByStep[step] = ofStep + 1;
                    watch.Frames++; if (resizing) watch.Resizing++; if (moving) watch.Moving++; if (acting) watch.Acting++; if (striking) watch.Striking++;
                    var once = PlanSeatSampling.OncePerFrame(plan); var legsBeside = seat["besideBack"];
                    var off = once ? PlanHipsOffSeat(rider, mount) : 0f;
                    // The Mount order's own frames are kept in the looks; what is due of the seat is due from the settling on.
                    if (PlanSeatSampling.LookedAtThroughout(plan, step)) { if (!float.IsNaN(watch.MaximumHipsOffSeat) && !(off <= watch.MaximumHipsOffSeat)) { watch.MaximumHipsOffSeat = off; watch.WorstOffSeat = where; } }
                    if ((bool)seat["legsOnOneSide"] || once && PlanSeatSampling.Crossed((float)legsBeside["leftKnee"], (float)legsBeside["rightKnee"], (float)legsBeside["leftFoot"], (float)legsBeside["rightFoot"])) { int crossed; watch.OneSideByStep.TryGetValue(step, out crossed); watch.OneSideByStep[step] = crossed + 1; if (PlanSeatSampling.LegsAreDue(plan, step)) { watch.LegsOnOneSide++; if (watch.WorstSide == null) watch.WorstSide = where; } }
                    watch.MaximumHipsBesideCentre = Math.Max(watch.MaximumHipsBesideCentre, Math.Abs((float)seat["hipsBesideSeat"]));
                    var hips = (float)seat["hipsAboveSurface"];
                    if (hips < watch.MinimumHipsAboveSurface) { watch.MinimumHipsAboveSurface = hips; watch.WorstHips = where; }
                    watch.MaximumHipsAboveSurface = Math.Max(watch.MaximumHipsAboveSurface, hips);
                    watch.MaximumHipsInside = Math.Max(watch.MaximumHipsInside, (float)seat["hipsInside"]);
                    if (seat["headBoneToTrunk"].Type != JTokenType.Null)
                    {
                        watch.HeadBoneFrames++;
                        if ((float)seat["headBoneToTrunk"] < watch.MinimumHeadBone) { watch.MinimumHeadBone = (float)seat["headBoneToTrunk"]; watch.WorstHeadBone = where; }
                    }
                    if (seat["headToTrunk"].Type != JTokenType.Null)
                    {
                        watch.HeadFrames++;
                        if ((float)seat["headToTrunk"] < watch.MinimumHeadToTrunk) { watch.MinimumHeadToTrunk = (float)seat["headToTrunk"]; watch.WorstHead = where; }
                        // One frame is judged by its own faces: no other frame can lend it a clearance.
                        var contact = (JObject)seat["headContact"]; var headGap = (float?)contact["gap"]; var headNear = (float)seat["headToTrunk"] < 0.17f || (float?)contact["line"] < 0.17f;
                        if (headNear) watch.HeadNear++;
                        if (headGap < watch.MinimumHeadGap) { watch.MinimumHeadGap = headGap.Value; watch.WorstHeadGap = where + "/" + (string)contact["part"]; }
                        if (contact["fault"] != null || (int)contact["unread"] != 0 || (int)contact["touching"] != 0 || headNear && ((int)contact["headTriangles"] == 0 || (int)contact["riderTriangles"] == 0 || headGap < 0.02f))
                        { watch.HeadUnclear++; if (watch.FirstHeadUnclear == null) watch.FirstHeadUnclear = where + "/" + ((string)contact["fault"] ?? (string)contact["part"] ?? "unread");
                            // What of the rider it was, for the first few: the bone of the rider's drawn meshes that lies nearest to the middle of the nearest face. A hint, not a proof: the face may hang on another.
                            if (watch.HeadContacts.Count < 6)
                                watch.HeadContacts.Add(new JObject { ["when"] = where, ["touching"] = contact["touching"], ["at"] = contact["at"], ["hips"] = seat["hips"], ["bone"] = PlanNearestBone(rider, mount, contact["at"] as JObject) });
                        }
                    }
                    var legs = Math.Max(Math.Max((float)seat["thighInside"], (float)seat["kneeInside"]), Math.Max((float)seat["shinInside"], (float)seat["footInside"]));
                    if (legs > Math.Max(Math.Max(watch.MaximumThighInside, watch.MaximumKneeInside), Math.Max(watch.MaximumShinInside, watch.MaximumFootInside))) watch.WorstLeg = where;
                    watch.MaximumThighInside = Math.Max(watch.MaximumThighInside, (float)seat["thighInside"]);
                    watch.MaximumKneeInside = Math.Max(watch.MaximumKneeInside, (float)seat["kneeInside"]);
                    watch.MaximumShinInside = Math.Max(watch.MaximumShinInside, (float)seat["shinInside"]);
                    watch.MaximumFootInside = Math.Max(watch.MaximumFootInside, (float)seat["footInside"]);
                    if (seat["backTiltDegrees"] != null) watch.MaximumTiltDegrees = Math.Max(watch.MaximumTiltDegrees, (float)seat["backTiltDegrees"]);
                    // How far the back under the seat turns away from the animal's own heading: the legs turn with it, the flanks do not.
                    var yaw = seat["backForward"] is JObject ahead ? Mathf.Abs(Mathf.Atan2((float)ahead["x"], (float)ahead["z"])) * Mathf.Rad2Deg : 0f;
                    // By step, and only while nobody moves or acts: what an idle did in one step is not hidden by a greater turn in the next.
                    float still; if (!moving && !acting && (!watch.StillYaw.TryGetValue(step, out still) || yaw > still)) watch.StillYaw[step] = yaw;
                    if (yaw > watch.MaximumYawDegrees) { watch.MaximumYawDegrees = yaw; watch.WorstYaw = where; }
                    rearing = seat["backTiltDegrees"] != null && (float)seat["backTiltDegrees"] > 30f;
                    if (seat["declaredTopMinusSurface"] != null && seat["declaredTopMinusSurface"].Type != JTokenType.Null) watch.MaximumDeclaredTopError = Math.Max(watch.MaximumDeclaredTopError, PlanTopError((float)seat["declaredTopMinusSurface"], (float)seat["backTiltDegrees"]));
                    watch.MaximumRootDistance = Math.Max(watch.MaximumRootDistance, (PlanFlat(rider.Position) - PlanFlat(mount.Position)).magnitude);
                    var drawn = seat["riderMesh"] as JObject; var whole = drawn == null || drawn["fault"] != null || !PlanSeatSampling.OncePerFrame(plan) ? null : PlanSeatSampling.Unmeasured(
                        (bool)drawn["bodyCheck"]["skinned"], (double?)drawn["bodyCheck"]["farthestFromBaked"], (int)drawn["byNearest"], (int)drawn["unweightedLegs"], (int)drawn["unreadSkins"], (int)drawn["lostMountSkins"], drawn["shinPoints"].ToObject<int[]>(), drawn["bootPoints"].ToObject<int[]>()) ??
                        PlanSeatSampling.Unsound((int?)drawn["vertices"] ?? 0, (int?)drawn["mountTriangles"] ?? 0, (double?)drawn["skinCheck"]?["spineBoneDepth"], (double?)drawn["skinCheck"]?["underBellyDepth"], (double?)drawn["bakeCheck"]?["nearestToHead"],
                            (double?)drawn["bakeCheck"]?["nearestToKnee"], (double?)drawn["bakeCheck"]?["nearestToFoot"], ((double?)seat["declaredTopMinusSurface"]).HasValue, !moving && !acting && !striking);
                    if (once) { watch.KeepsLooks = true; if (watch.Looks.Count >= 6000) watch.LooksLost++; else watch.Looks.Add(PlanLook(step, moving, acting, striking, off, rider, mount, seat, whole)); }
                    if (drawn == null || drawn["fault"] != null) { if (watch.MeshFault == null) watch.MeshFault = (string)drawn?["fault"] ?? "no rider mesh"; }
                    else if (whole != null) { if (watch.MeshFault == null) watch.MeshFault = whole + " at " + where; }
                    else
                    {
                        watch.MeshFrames++;
                        foreach (var skin in drawn["smallMountSkins"]) watch.SmallSkins.Add((string)skin);
                        var otherHand = drawn["otherHand"] as JObject;
                        if (otherHand != null)
                        {
                            watch.ComparesHands = true;
                            if (!(bool)otherHand["whole"]) watch.HandsBroken++;
                            if (watch.Hands.Count >= 1500) watch.HandsDropped++;
                            else
                            {
                                float mountTime, riderTime; var mountClip = PlanLeadingClip(mount, out mountTime); var riderClip = PlanLeadingClip(rider, out riderTime);
                                watch.Hands.Add(new JArray(step, Time.frameCount, mountClip, Math.Round(mountTime, 3), riderClip, Math.Round(riderTime, 3),
                                    drawn["shin"]["deepest"], drawn["boot"]["deepest"], otherHand["shin"], otherHand["boot"], otherHand["samePlaceShin"], otherHand["samePlaceBoot"]));
                            }
                        }
                        foreach (var moved in ((JObject)drawn["byBone"]).Properties())
                        {
                            float deepestOf;
                            if (!watch.BoneDeepest.TryGetValue(moved.Name, out deepestOf) || (float)moved.Value > deepestOf) watch.BoneDeepest[moved.Name] = (float)moved.Value;
                        }
                        var cover = drawn["bootCover"] as JObject;
                        if (cover != null)
                        {
                            watch.Boots.Add((int)cover["leather"], (int)cover["coat"], new[] { (int)cover["left"]["points"], (int)cover["right"]["points"] },
                                new[] { (int)cover["left"]["covered"], (int)cover["right"]["covered"] }, where);
                            if (watch.BootFrames.Count >= 3000) watch.BootFramesLost++;
                            else watch.BootFrames.Add(new JArray(step, Time.frameCount, dogClip, Math.Round(dogTime, 3), cover["left"]["covered"], cover["left"]["points"], cover["right"]["covered"], cover["right"]["points"]));
                        }
                        foreach (var name in new[] { "thigh", "shin", "boot", "upper", "carried" })
                        {
                            var deepest = (float)drawn[name]["deepest"]; float before;
                            if (!watch.MeshDeepest.TryGetValue(name, out before) || deepest > before) { watch.MeshDeepest[name] = deepest; watch.MeshWorst[name] = where; }
                            int over; watch.MeshOver5.TryGetValue(name, out over); watch.MeshOver5[name] = Math.Max(over, (int)drawn[name]["over5cm"]);
                        }
                    }
                }
                // One more render of each step at the first sampled moment the back stands steeply: a rearing claw swing is over in a third of a
                // second and falls between the timed ones.
                if (rearing && !watch.StepReared && !planSeatCaptureActive)
                {
                    watch.StepReared = true;
                    PlanSeatShot(step + "-reared", mount, rider, mount, 90f, 1.8f, 9f, 26f, 1.2f, false);
                }
                // Up to four of the animal's own strikes, in different moments of the stroke.
                if (striking && !planSeatCaptureActive && watch.Strikes < 4 && elapsedSeconds - watch.Struck >= 0.35)
                {
                    watch.Strikes++; watch.Struck = elapsedSeconds;
                    PlanSeatShot(step + "-strike" + watch.Strikes, mount, rider, mount, watch.Strikes % 2 == 0 ? 45f : 90f, 1.6f, 9f, 26f, 1.0f, false);
                }
                // Two more once the animal has gone a tenth of a second and again a quarter later: a charge waits for combat longer than the timed
                // renders last, and its whole run takes under a second.
                if (moving && watch.StepRan == 0) watch.StepRan = elapsedSeconds;
                if (moving && !planSeatCaptureActive && watch.StepRuns < 2 && elapsedSeconds - watch.StepRan >= 0.1 + 0.25 * watch.StepRuns)
                {
                    watch.StepRuns++;
                    PlanSeatShot(step + "-moving" + watch.StepRuns, mount, rider, mount, watch.StepRuns == 2 ? 45f : 90f, 1.6f, 9f, 26f, 1.0f, false);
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

        private static string PlanNearestBone(UnitEntityData rider, UnitEntityData mount, JObject at)
        {
            if (at == null) return null;
            var place = mount.View.transform.TransformPoint(new Vector3((float)at["x"], (float)at["y"], (float)at["z"]));
            var bone = rider.View.GetComponentsInChildren<SkinnedMeshRenderer>(false).Where(value => value.enabled && value.bones != null).SelectMany(value => value.bones).Where(value => value != null).OrderBy(value => (value.position - place).sqrMagnitude).FirstOrDefault();
            return bone == null ? null : bone.name + " " + Math.Round((bone.position - place).magnitude, 3).ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        // The clip that weighs most in the unit's drawn pose now, and how far it has run. Read only.
        private static string PlanLeadingClip(UnitEntityData unit, out float time)
        {
            time = 0f; string name = null; var most = 0f;
            var playing = unit.View?.AnimationManager?.ActiveAnimations;
            if (playing == null) return null;
            foreach (var animation in playing)
            {
                var clip = animation?.GetActiveClip(); var weight = animation?.GetWeight() ?? 0f;
                if (clip == null || !(weight > most)) continue;
                most = weight; name = clip.name; time = animation.GetTime();
            }
            return name;
        }

        private void PlanSeatShot(string name, UnitEntityData focus, UnitEntityData rider, UnitEntityData mount, float yaw, float height, float distance, float fieldOfView,
            float look, bool frameRider, bool ordinaryCamera = false)
        {
            var runner = UnityModManager.UI.Instance;
            if (runner == null) throw new InvalidOperationException("No end-of-frame runner for a seat render");
            planSeatCaptureActive = true;
            // The camera the fixture moves close is the game's own, and its depth of field blurs a seat at arm's length. The picture a player sees keeps it.
            var restore = ordinaryCamera ? null : PlanSharpCamera();
            runner.StartCoroutine(Sprint5Fixture.Capture(request.EvidenceRoot, planSeatShots, "bareback-" + name, focus, rider, mount, yaw, height, distance, fieldOfView,
                () => { restore?.Invoke(); planSeatCaptureActive = false; }, look, frameRider ? 0.03f : 0.004f, frameRider, true, ordinaryCamera));
        }

        // Diagnostic renders only. Returns what puts the setting back, or null when there was nothing to switch off. Read by name so that the mod
        // gains no reference to the game's post-processing assembly.
        private Action PlanSharpCamera()
        {
            try
            {
                var camera = Game.GetCamera();
                var behaviour = camera == null ? null : camera.GetComponent("PostProcessingBehaviour");
                var profile = behaviour?.GetType().GetField("profile")?.GetValue(behaviour);
                var model = profile?.GetType().GetField("depthOfField")?.GetValue(profile);
                var enabled = model?.GetType().GetProperty("enabled");
                if (enabled == null || !(bool)enabled.GetValue(model, null)) return null;
                enabled.SetValue(model, false, null);
                planSeatSharpRenders++;
                return () => enabled.SetValue(model, true, null);
            }
            catch (Exception)
            {
                return null;
            }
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
            foreach (var rider in units.Where(unit => unit.Descriptor.Pet != null || PlanMounted(unit)).Where(unit => PlanMountOf(unit) == null || ReferenceEquals(relationship.World.Registry.FindActive(unit).Rider, unit)))
            {
                // The saddle service looks at its animals twice a second. A step right after a change of size gives it one second, no more, and says so.
                var due = rider.Descriptor.Pet; var asked = Time.unscaledTime;
                // In the plans that look at a rider throughout, these frames are looked at too.
                var through = PlanSeatSampling.OncePerFrame((string)planDocument?["name"]); var waited = elapsedSeconds;
                while (MountSaddleService.WearsSaddles(due) && due.View != null && !MountSaddleService.IsSettled(due) && Time.unscaledTime - asked < 1f) { if (through) PlanTick(waited, 20, "the saddle"); yield return null; }
                var saddleWait = Time.unscaledTime - asked;
                // The game takes a new part into its view's list in LateUpdate, after this step runs: a saddle put on in this frame gets that one frame and no more.
                var fresh = due?.View == null ? null : MountSaddleService.On(due.View);
                var freshFrame = fresh != null && due.View.Renderers?.Contains(fresh.Renderer) != true;
                if (freshFrame) { if (through) PlanTick(waited, 20, "the saddle"); yield return null; }
                // A forced case for the checks: "-aside-left" or "-aside-right" measures the rider moved 8 cm to that side of the animal, for the time of the measure.
                // Nothing is rendered: by the end of the frame the seat has put the rider back.
                var side = label.EndsWith("-aside-left", StringComparison.Ordinal) ? -1f : label.EndsWith("-aside-right", StringComparison.Ordinal) ? 1f : 0f;
                if (side != 0f)
                {
                    if (!PlanMounted(rider)) throw new InvalidOperationException("Only a mounted rider can be moved aside");
                    var root = PlanMountOf(rider).View.transform; var body = rider.View.transform; var home = body.localPosition;
                    JObject moved;
                    try { body.position += root.TransformVector(new Vector3(.08f * side, 0f, 0f)); moved = PlanSeatRow(rider, false); }
                    finally { body.localPosition = home; }
                    moved["movedAside"] = .08 * side; rows.Add(moved);
                    continue;
                }
                var row = PlanSeatRow(rider, label.EndsWith("-rig", StringComparison.Ordinal));
                row["saddleWaitSeconds"] = Math.Round(saddleWait, 3); row["saddleFrameWaited"] = freshFrame;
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
                if (mounted && label.EndsWith("-tune", StringComparison.Ordinal))
                {
                    var tuned = new JArray(); row["tune"] = tuned;
                    yield return PlanSeatTune(rider, mount, name, tuned);
                }
            }
            yield return PlanWait(() => !planSeatCaptureActive, 20, "the last seat render");
            // A dwarf on its own Horse: no companion was injected here, so the first look at its seat starts the sampling between steps.
            planSeats.Observed(units.Where(PlanMounted).Select(unit => PlanSeatedBack(unit, PlanMountOf(unit)) != null));
            // The frame this look ends in is its own, not the next step's: the step's last tick comes after the watch has closed.
            if (PlanSeatSampling.OncePerFrame((string)planDocument?["name"])) PlanSeatTick();
            result["sinceLast"] = planSeatWatch?.Report();
            if (planSeatWatch?.ComparesHands == true)
                result["sinceLast"]["hands"] = new JObject { ["rows"] = planSeatWatch.Hands, ["dropped"] = planSeatWatch.HandsDropped, ["broken"] = planSeatWatch.HandsBroken,
                    ["poses"] = planSeatWatch.Poses, ["posesLost"] = planSeatWatch.PosesLost };
            result["sharpRenders"] = planSeatSharpRenders;
            planSeatWatch = null;
            var first = planSeatShotsReported;
            planSeatShotsReported = planSeatShots.Count;
            result["shots"] = new JArray(planSeatShots.Skip(first).Select(shot => new JObject { ["name"] = shot["name"], ["file"] = shot["file"], ["sha256"] = shot["sha256"],
                ["frame"] = shot["frame"], ["clear"] = shot["clear"], ["silhouette"] = shot["silhouette"], ["error"] = shot["error"], ["seat"] = shot["seat"] }));
        }
    }
}
