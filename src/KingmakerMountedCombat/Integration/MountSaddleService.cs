using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KingmakerMountedCombat.Integration
{
    // A Bear, Boar or other stock companion (Domain/StockCompanionMounts) that is its owner's own and large enough to ride wears a saddle; any other does not. Cosmetic only:
    // nothing is saved, no fact or stat is written, and it goes with the view. The saddle is cut at run time out of the horse tack of
    // the player's own installation (Domain/SaddleFit), into a mesh, texture and material of our own, because the game unloads a model's
    // bundle, with everything in it, when an area no longer asks for it.
    internal sealed class MountSaddleService : IDisposable
    {
        internal const string ObjectName = "KMC_MountSaddle", HorseBodyName = "horse_riding", HorseTackName = "horse_riding_equip";
        private const float CheckSeconds = 0.5f;
        internal static MountSaddleService Current { get; private set; }
        private readonly IModLogger logger;
        private readonly List<MountSaddleBinding> live = new List<MountSaddleBinding>();
        private readonly Dictionary<string, WornSaddle> fits = new Dictionary<string, WornSaddle>();
        // Models no saddle fits, and single animals on which one failed; never a whole species for one odd view.
        private readonly HashSet<string> refused = new HashSet<string>();
        private SaddlePattern pattern;
        private Material material;
        private readonly List<Texture> textures = new List<Texture>();
        private bool sourceFailed, disposed;
        private float nextCheck;

        internal MountSaddleService(IModLogger logger) { this.logger = logger; Current = this; MountedRiderPoseAdapter.SaddleWorn = SizeWornBy; }

        internal int Attachments { get; private set; }
        internal int MeshBuilds { get; private set; }
        // Of the copied leather, 0 to 255.
        internal float Brightness { get; private set; }

        internal static MountSaddleBinding On(UnitEntityView view) =>
            Current?.live.FirstOrDefault(item => item != null && item.View == view && item.gameObject.activeSelf);

        // Leather, not animal: a measurement of an animal's own coat leaves it out.
        internal static bool IsSaddle(SkinnedMeshRenderer renderer) =>
            renderer.GetComponent<MountSaddleBinding>() != null || renderer.GetComponent<RidingDogTackBinding>()?.WearsHorseSaddle == true;

        // Nothing is due for this companion: it wears the saddle of its present size, or rightly none.
        internal static bool IsSettled(UnitEntityData pet)
        {
            var worn = On(pet.View);
            return IsDue(pet) ? worn != null && worn.Key == KeyOf(pet, out _, out _) : worn == null;
        }

        private static string KeyOf(UnitEntityData pet, out bool small, out float viewScale)
        {
            small = pet.Descriptor.Master.Value.Descriptor.OriginalSize == Size.Small;
            viewScale = pet.View.OriginalScale.y * pet.View.GetSizeScale();
            return pet.Blueprint.AssetGuid + "|" + small + "|" + viewScale.ToString("F3", System.Globalization.CultureInfo.InvariantCulture);
        }

        // As it is drawn in this moment: an animal grows over about a second, and its saddle with it until the next one is fitted.
        private float SizeWornBy(Transform root)
        {
            foreach (var item in live) if (item != null && item.View != null && item.View.transform == root && item.gameObject.activeSelf) return item.FitScale * root.lossyScale.y;
            return 0f;
        }

        internal static bool WearsSaddles(UnitEntityData unit) =>
            MountedRiderProfileCatalog.BarebackSeat(unit?.Blueprint?.AssetGuid) != null;

        // The owner's own companion now, and large enough for it (CompanionSaddlePolicy). An animal that was exchanged for another, or whose owner is not
        // one of the player's characters, wears none.
        internal static bool IsDue(UnitEntityData pet)
        {
            var owner = pet?.Descriptor?.Master.Value;
            var player = Game.Instance?.Player;
            if (owner?.Descriptor == null || pet.Descriptor.State == null || player == null) return false;
            return CompanionSaddlePolicy.Refusal(CompanionNameService.Subject(pet), player.ExCompanions.Exists(reference => ReferenceEquals(reference.Value, owner)),
                pet.Descriptor.Body.IsPolymorphed, (int)owner.Descriptor.OriginalSize, (int)pet.Descriptor.State.Size) == null;
        }

        internal void Update()
        {
            if (disposed || Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            if (ResourcesLibrary.Preloading || Game.Instance?.State?.Units == null || Game.Instance.CurrentlyLoadedArea == null) return;
            live.RemoveAll(item => item == null);
            List<UnitEntityData> pets = null;
            foreach (var unit in Game.Instance.State.Units) if ((WearsSaddles(unit) || RidingDogTackService.IsRidingDog(unit)) && unit.View != null) (pets ?? (pets = new List<UnitEntityData>())).Add(unit);
            if (pets == null) return;
            foreach (var pet in pets)
            {
                try { Reconcile(pet); }
                catch (Exception exception)
                {
                    if (refused.Add(pet.UniqueId)) logger?.Warning("Saddle failed on " + pet.UniqueId + ": " + exception.GetType().Name + ": " + exception.Message);
                    // An older saddle goes at once, as after any refusal: it would give the rider's height at a size the animal no longer has.
                    var worn = live.FirstOrDefault(item => item != null && item.View == pet.View);
                    if (worn != null) try { Remove(worn); } catch (Exception second) { logger?.Warning("The older saddle of " + pet.UniqueId + " could not be taken off: " + second.Message); }
                }
            }
        }

        private void Reconcile(UnitEntityData pet)
        {
            if (RidingDogTackService.IsRidingDog(pet)) { ImproveRidingDog(pet); return; }
            var view = pet.View;
            var worn = live.FirstOrDefault(item => item.View == view);
            var source = RidingDogTackService.BodyRenderer(view, true);
            // After a refusal an older saddle would stay at the wrong size, so it goes too and the rider sits bareback; so on a view that shows no body now.
            if (!IsDue(pet) || source == null || refused.Contains(pet.UniqueId)) { if (worn != null) Remove(worn); return; }
            // The saddle fits the rider, so an animal of another size needs another one, and so does another owner's size.
            var key = KeyOf(pet, out var small, out var viewScale);
            if (!(viewScale > 0.0001f)) return;
            if (worn != null && worn.Key == key && worn.Body == source.sharedMesh && worn.Renderer.rootBone == source.rootBone) return;
            if (!EnsurePattern()) return;
            var fit = Fit(pet, source, key, SaddleSeat.WorldScale(small), viewScale);
            if (fit == null) { if (worn != null) Remove(worn); return; }
            if (worn != null) Remove(worn);
            Attach(pet, view, source, fit, key, SaddleSeat.WorldScale(small) / viewScale);
        }

        // The Riding Dog already wears tack from the moment its view appears (RidingDogTackService). Once the Horse's saddle can be read, that
        // renderer shows the saddle instead; when it cannot, the older pad stays. One saddle for every size of dog: it grows with the dog.
        private void ImproveRidingDog(UnitEntityData dog)
        {
            if (refused.Contains(dog.UniqueId)) return;
            foreach (var tack in RidingDogTackService.Bindings(dog.View))
            {
                if (tack.WearsHorseSaddle || tack.Renderer == null || tack.Source == null || tack.Source.sharedMesh == null || !EnsurePattern()) continue;
                var fit = Fit(dog, tack.Source, dog.Blueprint.AssetGuid, SaddleSeat.RidingDogScale, 1f);
                if (fit == null) return;
                tack.Wear(fit.Mesh, material, fit.Data.PadVertexEnd);
                dog.View.MarkRenderersAndCollidersAreUpdated();
            }
        }

        private void Attach(UnitEntityData pet, UnitEntityView view, SkinnedMeshRenderer source, WornSaddle fit, string key, float fitScale)
        {
            var gameObject = new GameObject(ObjectName) { layer = source.gameObject.layer };
            gameObject.transform.SetParent(source.transform.parent, false);
            gameObject.transform.localPosition = source.transform.localPosition;
            gameObject.transform.localRotation = source.transform.localRotation;
            gameObject.transform.localScale = source.transform.localScale;
            var renderer = gameObject.AddComponent<SkinnedMeshRenderer>();
            // Known to the service before anything else can fail, so a half-made one is taken off again.
            var binding = gameObject.AddComponent<MountSaddleBinding>();
            binding.Bind(pet.UniqueId, view, renderer, source.sharedMesh, key, fitScale, fit.Data);
            live.Add(binding);
            renderer.sharedMesh = fit.Mesh;
            renderer.bones = source.bones;
            renderer.rootBone = source.rootBone;
            renderer.sharedMaterial = material;
            renderer.quality = source.quality;
            renderer.updateWhenOffscreen = source.updateWhenOffscreen;
            renderer.shadowCastingMode = source.shadowCastingMode;
            renderer.receiveShadows = source.receiveShadows;
            renderer.localBounds = source.localBounds;
            Attachments++;
            view.MarkRenderersAndCollidersAreUpdated();
        }

        private void Remove(MountSaddleBinding worn)
        {
            live.Remove(worn);
            var view = worn.View;
            // Out of the view first, so a renderer cache rebuilt before the deferred destroy cannot keep it.
            worn.transform.SetParent(null, false);
            Object.Destroy(worn.gameObject);
            if (view != null) view.MarkRenderersAndCollidersAreUpdated();
        }

        // Fitted on the animal's stored pose, never on the pose of the moment, so every view of one animal gets the same saddle.
        private WornSaddle Fit(UnitEntityData pet, SkinnedMeshRenderer source, string key, float worldScale, float viewScale)
        {
            // The weights of a fitted saddle mean the bones of the model it was fitted to, one by one, so another model, or the same with other bones, is another fit.
            var model = pet.Blueprint.AssetGuid + "|" + source.sharedMesh.GetInstanceID() + "|" + string.Join(",", source.bones.Select(b => b == null ? "" : b.name).ToArray());
            if (refused.Contains(model)) return null;
            key += "|" + model;
            if (fits.TryGetValue(key, out var known) && known.Mesh != null) return known;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var back = MountedRiderProfileCatalog.BarebackSeat(pet.Blueprint.AssetGuid); var dog = RidingDogTackService.IsRidingDog(pet);
            var prefab = pet.Blueprint.Prefab?.Load();
            var stored = prefab == null ? null : prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(item => item.sharedMesh == source.sharedMesh);
            if (back == null && !dog || stored == null) return Refuse(pet, model, "its stored model was not found");
            Matrix4x4[] skin; string failure; var bindposes = stored.sharedMesh.isReadable ? stored.sharedMesh.bindposes : null;
            var body = bindposes != null ? Read(stored, prefab.transform, out skin, out failure) : ReadBaked(stored, prefab.transform, out skin, out bindposes, out failure);
            var anchorName = dog ? SaddleSeat.RidingDogAnchor : back.AnchorBoneName;
            var seatBone = Array.FindIndex(stored.bones, bone => bone != null && bone.name == anchorName);
            if (body == null || seatBone < 0) return Refuse(pet, model, failure ?? "its model has no " + anchorName + " bone");
            // The view's bones must be the stored model's, one by one, for the weights to mean the same.
            if (source.bones.Length != stored.bones.Length || !source.bones.Select(b => b?.name).SequenceEqual(stored.bones.Select(b => b?.name))) return Refuse(pet, model, "its bones differ from the stored model's");
            var local = dog ? SaddleSeat.RidingDogSeatTop : back.SeatTopInAnchorBone;
            var place = prefab.transform.InverseTransformPoint(stored.bones[seatBone].TransformPoint(new Vector3(local.X, local.Y, local.Z)));
            var scale = worldScale / viewScale;
            Func<PoseVector3, PoseVector3> direction = value =>
            {
                var turned = prefab.transform.InverseTransformDirection(stored.bones[seatBone].TransformDirection(new Vector3(value.X, value.Y, value.Z)));
                return new PoseVector3(turned.x, turned.y, turned.z);
            };
            var data = pattern.Fit(body, new PoseVector3(place.x, place.y, place.z), direction(dog ? SaddleSeat.RidingDogUp : back.UpInAnchorBone), direction(dog ? SaddleSeat.RidingDogForward : back.ForwardInAnchorBone), seatBone, scale, (dog ? SaddleSeat.RidingDogLiftPerScale : SaddleSeat.LiftPerScale) * scale, out failure);
            if (data == null) return Refuse(pet, model, failure);
            var mesh = RidingDogTackService.ToMesh(data, skin, bindposes);
            mesh.name = ObjectName;
            MeshBuilds++;
            var fit = new WornSaddle { Mesh = mesh, Data = data, Body = source.sharedMesh };
            // The game unloads an animal's model with its bundle and loads it as another one: the fits to unloaded ones go.
            foreach (var gone in fits.Where(item => item.Value.Body == null).ToList()) { if (gone.Value.Mesh != null) Object.Destroy(gone.Value.Mesh); fits.Remove(gone.Key); }
            fits[key] = fit;
            logger?.Info("Saddle fitted for " + pet.Blueprint.name + ": " + data.VertexCount + " vertices, size " + scale.ToString("F3") + " in the animal's units, seat " +
                data.SeatTopAtSeat.ToString("F3") + " over a back at " + data.BackHeightAtSeat.ToString("F3") + ", " + clock.Elapsed.TotalMilliseconds.ToString("F0") + " ms.");
            return fit;
        }

        private WornSaddle Refuse(UnitEntityData pet, string model, string reason)
        {
            if (refused.Add(model)) logger?.Warning("No saddle for " + pet.Blueprint.name + ": " + reason + ". Its rider keeps the bareback seat.");
            return null;
        }

        private bool EnsurePattern()
        {
            if (pattern != null && material != null) return true;
            if (sourceFailed) return false;
            try
            {
                var prefab = ResourcesLibrary.TryGetBlueprint<BlueprintUnit>(HorseCompanionBlueprintService.UnitGuid)?.Prefab?.Load();
                var parts = prefab == null ? new SkinnedMeshRenderer[0] : prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
                var bodyPart = parts.FirstOrDefault(item => item.name == HorseBodyName); var tackPart = parts.FirstOrDefault(item => item.name == HorseTackName);
                if (bodyPart == null || tackPart == null || tackPart.sharedMaterial == null) return SourceFailed("the Horse's model has no separate tack");
                var body = Read(bodyPart, prefab.transform, out _, out var failure);
                var tack = body == null ? null : Read(tackPart, prefab.transform, out _, out failure);
                if (tack == null) return SourceFailed(failure);
                var seat = MountedRiderPoseProfiles.HorseSaddle; var local = seat.SeatTopInAnchorBone;
                var bone = bodyPart.bones.FirstOrDefault(item => item != null && item.name == seat.AnchorBoneName);
                if (bone == null) return SourceFailed("the Horse's model has no " + seat.AnchorBoneName + " bone");
                var place = prefab.transform.InverseTransformPoint(bone.TransformPoint(new Vector3(local.X, local.Y, local.Z)));
                var uv = tackPart.sharedMesh.uv; var uvs = new float[uv.Length * 2];
                for (var i = 0; i < uv.Length; i++) { uvs[i * 2] = uv[i].x; uvs[i * 2 + 1] = uv[i].y; }
                pattern = SaddlePattern.Cut(body, new SaddleSourceMesh { Positions = tack.Positions, Uvs = uvs, Triangles = tack.Triangles }, new PoseVector3(place.x, place.y, place.z), out failure);
                if (pattern == null) return SourceFailed(failure);
                // Known to the service before its textures are copied, so a failure there takes it away again.
                material = new Material(tackPart.sharedMaterial) { name = ObjectName };
                OwnTextures(material);
                logger?.Info("Saddle cut from the installed Horse's tack: " + pattern.TriangleCount + " triangles, " + textures.Count + " textures.");
                return true;
            }
            catch (Exception exception) { return SourceFailed(exception.GetType().Name + ": " + exception.Message); }
        }

        private bool SourceFailed(string reason)
        {
            sourceFailed = true; pattern = null;
            DestroyMaterial();
            logger?.Warning("No saddles this session: " + reason + ". Riders of every animal but the Horse and the Mammoth keep the bareback seat.");
            return false;
        }

        // A skinned part as its stored bones hold it, in the model's root space.
        internal static TackSourceMesh Read(SkinnedMeshRenderer part, Transform root, out Matrix4x4[] skin, out string failure)
        {
            skin = null; failure = null;
            var mesh = part.sharedMesh;
            if (mesh == null || !mesh.isReadable) { failure = part.name + " cannot be read"; return null; }
            var vertices = mesh.vertices; var weights = mesh.boneWeights; var bindposes = mesh.bindposes; var bones = part.bones;
            if (weights.Length != vertices.Length || bindposes.Length != bones.Length || bones.Any(bone => bone == null) ||
                weights.Any(w => w.boneIndex0 >= bones.Length || w.boneIndex1 >= bones.Length || w.boneIndex2 >= bones.Length || w.boneIndex3 >= bones.Length))
            { failure = part.name + " has incomplete bones or weights"; return null; }
            var toRoot = root.worldToLocalMatrix;
            skin = new Matrix4x4[bones.Length];
            for (var b = 0; b < bones.Length; b++) skin[b] = toRoot * bones[b].localToWorldMatrix * bindposes[b];
            var result = new TackSourceMesh { Positions = new float[vertices.Length * 3], Triangles = mesh.triangles, BoneIndices = new int[vertices.Length * 4], BoneWeights = new float[vertices.Length * 4] };
            for (var i = 0; i < vertices.Length; i++)
            {
                var w = weights[i];
                var p = RidingDogTackService.Blend(skin, w.boneIndex0, w.weight0, w.boneIndex1, w.weight1, w.boneIndex2, w.weight2, w.boneIndex3, w.weight3).MultiplyPoint3x4(vertices[i]);
                result.Positions[i * 3] = p.x; result.Positions[i * 3 + 1] = p.y; result.Positions[i * 3 + 2] = p.z;
                result.BoneIndices[i * 4] = w.boneIndex0; result.BoneIndices[i * 4 + 1] = w.boneIndex1; result.BoneIndices[i * 4 + 2] = w.boneIndex2; result.BoneIndices[i * 4 + 3] = w.boneIndex3;
                result.BoneWeights[i * 4] = w.weight0; result.BoneWeights[i * 4 + 1] = w.weight1; result.BoneWeights[i * 4 + 2] = w.weight2; result.BoneWeights[i * 4 + 3] = w.weight3;
            }
            return result;
        }

        // The game keeps one stock model's points to the graphics card alone (the Monitor Lizard's); Unity still hands out the skinned shape. The stored
        // pose is rebuilt on bones of our own and drawn into a mesh once, then again with three bones at a time moved one unit along x, y and z: how far
        // a point follows a bone is that bone's weight. The saddle gets its own bind poses, those of this pose.
        internal static TackSourceMesh ReadBaked(SkinnedMeshRenderer part, Transform root, out Matrix4x4[] skin, out Matrix4x4[] bindposes, out string failure)
        {
            skin = null; bindposes = null; failure = null;
            var bones = part.bones; var count = part.sharedMesh.vertexCount;
            if (bones.Any(bone => bone == null)) { failure = part.name + " has incomplete bones"; return null; }
            var holder = new GameObject(ObjectName); var baked = new Mesh();
            try
            {
                var toRoot = root.worldToLocalMatrix; var turn = Quaternion.Inverse(root.rotation);
                var own = new Transform[bones.Length]; skin = new Matrix4x4[bones.Length]; bindposes = new Matrix4x4[bones.Length];
                for (var b = 0; b < bones.Length; b++)
                {
                    var wanted = toRoot * bones[b].localToWorldMatrix; var size = bones[b].lossyScale; var whole = root.lossyScale;
                    own[b] = new GameObject("bone").transform; own[b].SetParent(holder.transform, false);
                    own[b].localPosition = wanted.GetColumn(3); own[b].localRotation = turn * bones[b].rotation;
                    own[b].localScale = new Vector3(size.x / whole.x, size.y / whole.y, size.z / whole.z);
                    var made = own[b].localToWorldMatrix;
                    for (var e = 0; e < 16; e++) if (!(Math.Abs(made[e] - wanted[e]) <= 0.001f * Math.Max(1f, Math.Abs(wanted[e])))) { failure = part.name + " has a skewed bone"; return null; }
                    // A bone squeezed flat has no way back: Unity then hands out a matrix that is no inverse, and the saddle would hang on it.
                    skin[b] = Matrix4x4.identity; bindposes[b] = made.inverse; var both = bindposes[b] * made;
                    for (var e = 0; e < 16; e++) if (!(Math.Abs(both[e] - Matrix4x4.identity[e]) <= 0.001f)) { failure = part.name + " has a flattened bone"; return null; }
                }
                var renderer = holder.AddComponent<SkinnedMeshRenderer>();
                renderer.sharedMesh = part.sharedMesh; renderer.bones = own; renderer.quality = SkinQuality.Bone4;
                Func<float[]> bake = () =>
                {
                    renderer.BakeMesh(baked); var points = baked.vertices; var flat = new float[points.Length * 3];
                    for (var i = 0; i < points.Length; i++) { flat[i * 3] = points[i].x; flat[i * 3 + 1] = points[i].y; flat[i * 3 + 2] = points[i].z; }
                    return flat;
                };
                var result = new TackSourceMesh { Positions = bake(), Triangles = baked.triangles };
                if (result.Positions.Length != count * 3 || result.Triangles.Length == 0) { failure = part.name + " cannot be read, nor drawn into a mesh"; return null; }
                var moved = new float[(bones.Length + 2) / 3][];
                for (var g = 0; g < moved.Length; g++)
                {
                    for (var a = 0; a < 3 && g * 3 + a < own.Length; a++) { var step = Vector3.zero; step[a] = 1f; own[g * 3 + a].localPosition += step; }
                    moved[g] = bake();
                    for (var a = 0; a < 3 && g * 3 + a < own.Length; a++) own[g * 3 + a].localPosition = (toRoot * bones[g * 3 + a].localToWorldMatrix).GetColumn(3);
                }
                failure = SkinWeights.Solve(result.Positions, moved, bones.Length, out var indices, out var weights);
                if (failure != null) { failure = part.name + ": " + failure; return null; }
                result.BoneIndices = indices; result.BoneWeights = weights;
                return result;
            }
            finally
            {
                // Out of the picture at once; Unity takes it away at the end of the frame.
                holder.SetActive(false); Object.Destroy(holder); Object.Destroy(baked);
            }
        }

        // The tack's own material and shader, with textures of our own that stay when the game unloads the Horse's bundle. The game's cannot be read
        // directly, so each is drawn once into a target and read back. That also holds under a reduced texture quality, where a copy inside the
        // graphics card would miss the finest levels, and Unity can load it again when the player changes the quality.
        private void OwnTextures(Material own)
        {
            foreach (var property in own.GetTexturePropertyNames())
            {
                var texture = own.GetTexture(property) as Texture2D;
                if (texture == null) continue;
                var linear = property != "_MainTex";
                var copy = new Texture2D(texture.width, texture.height, TextureFormat.ARGB32, true, linear)
                    { name = ObjectName + property, wrapMode = texture.wrapMode, filterMode = texture.filterMode, anisoLevel = texture.anisoLevel };
                textures.Add(copy);
                var target = RenderTexture.GetTemporary(texture.width, texture.height, 0, RenderTextureFormat.ARGB32, linear ? RenderTextureReadWrite.Linear : RenderTextureReadWrite.sRGB);
                var before = RenderTexture.active;
                try
                {
                    Graphics.Blit(texture, target);
                    RenderTexture.active = target;
                    copy.ReadPixels(new Rect(0f, 0f, texture.width, texture.height), 0, 0, false);
                }
                finally { RenderTexture.active = before; RenderTexture.ReleaseTemporary(target); }
                if (!linear)
                {
                    var pixels = copy.GetPixels32(); var sum = 0L;
                    for (var i = 0; i < pixels.Length; i += 97) sum += pixels[i].r + pixels[i].g + pixels[i].b;
                    Brightness = sum / (3f * ((pixels.Length + 96) / 97));
                    if (Brightness < 4f) throw new InvalidOperationException("the tack's texture came back black");
                }
                copy.Apply(true, false);
                copy.Compress(false);
                own.SetTexture(property, copy);
            }
        }

        private void DestroyMaterial()
        {
            if (material != null) Object.Destroy(material);
            material = null;
            foreach (var texture in textures) if (texture != null) Object.Destroy(texture);
            textures.Clear();
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var item in live.Where(item => item != null).ToList()) Remove(item);
            live.Clear();
            foreach (var fit in fits.Values) if (fit.Mesh != null) Object.Destroy(fit.Mesh);
            fits.Clear();
            DestroyMaterial();
            if (ReferenceEquals(Current, this)) { Current = null; MountedRiderPoseAdapter.SaddleWorn = null; }
        }

        private sealed class WornSaddle { internal Mesh Mesh, Body; internal TackMeshData Data; }
    }

    // Marks the one saddle object of a view; Unity destroys it with the view.
    internal sealed class MountSaddleBinding : MonoBehaviour
    {
        internal string UnitId { get; private set; }
        internal UnitEntityView View { get; private set; }
        internal SkinnedMeshRenderer Renderer { get; private set; }
        // The animal's mesh it was fitted to.
        internal Mesh Body { get; private set; }
        internal string Key { get; private set; }
        // Of the horse's saddle, in the animal's own units.
        internal float FitScale { get; private set; }
        internal TackMeshData Data { get; private set; }

        internal void Bind(string unitId, UnitEntityView view, SkinnedMeshRenderer renderer, Mesh body, string key, float fitScale, TackMeshData data)
        { UnitId = unitId; View = view; Renderer = renderer; Body = body; Key = key; FitScale = fitScale; Data = data; }
    }
}
