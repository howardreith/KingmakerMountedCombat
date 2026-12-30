using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KingmakerMountedCombat.Integration
{
    // Draws the suit an animal wears. Cosmetic only: what the animal wears is asked of its own armor slot, nothing is saved, no fact or stat is written, and every
    // armor and rider rule works without it. One renderer of our own for each view, with a mesh fitted to that animal's stored pose (Domain/BardingShape), hung on the
    // view's own bones, and pictures of our own; it goes with the view. Where no armor can be fitted the animal is drawn as it was.
    internal sealed class BardingAppearanceService : IDisposable
    {
        internal const string ObjectName = "KMC_Barding";
        private const float CheckSeconds = 0.5f;
        internal static BardingAppearanceService Current { get; private set; }
        // For a comparison with and without it (docs/missions/barding): the drawn armor comes off at the next look. Never saved.
        internal static bool Hidden { get; set; }
        // For the same comparison where no armor can be fitted: every model counts as unreadable. Set only by a test run, and never saved.
        internal static bool Unreadable { get; set; }

        private readonly IModLogger logger;
        private readonly List<BardingBinding> live = new List<BardingBinding>();
        private readonly Dictionary<FitKey, Fitted> fits = new Dictionary<FitKey, Fitted>();
        // The stored pose of a model, read once for all kinds of armor.
        private readonly Dictionary<Mesh, Model> models = new Dictionary<Mesh, Model>();
        private readonly Dictionary<BardingPattern, Texture2D> pictures = new Dictionary<BardingPattern, Texture2D>();
        // Views on which it failed, never a whole kind for one odd view: the next view of the same animal is tried again. And the kinds of armor that did not fit a model.
        // A model that cannot be read is known as such in "models".
        private readonly HashSet<int> refused = new HashSet<int>();
        private readonly HashSet<FitKey> unfit = new HashSet<FitKey>();
        // A surface is computed beside the game, once: that takes longer than a frame may.
        private readonly Dictionary<BardingPattern, Task<byte[]>> painting = new Dictionary<BardingPattern, Task<byte[]>>();
        // The game makes a copy of the material for every part of a view (Renderer.material) and never throws one away. Those of a part that came off go as soon as the view has forgotten them.
        private readonly List<Spent> spent = new List<Spent>();
        private Texture2D flat;
        private float nextCheck;
        private bool disposed;

        internal BardingAppearanceService(IModLogger logger) { this.logger = logger; Current = this; }

        internal int Attachments { get; private set; }
        internal int MeshBuilds { get; private set; }
        internal int Refusals { get; private set; }
        internal int FitCount => fits.Count;
        internal int PictureCount => pictures.Count;
        internal double LastFitMilliseconds { get; private set; }

        internal static BardingBinding On(UnitEntityView view)
        {
            if (Current == null || view == null) return null;
            foreach (var item in Current.live) if (item != null && item.View == view) return item;
            return null;
        }

        // Armor, not animal: whatever measures or picks an animal's own coat leaves it out.
        internal static bool IsBarding(Component renderer) => renderer != null && renderer.GetComponent<BardingBinding>() != null;

        // The look of what this animal wears now, or null: no suit of this mod, or a shape that has its armor switched off.
        internal static BardingLook LookOf(UnitEntityData animal)
        {
            var body = animal?.Descriptor?.Body; if (Hidden || body == null || body.IsPolymorphed) return null;
            var worn = body.Armor?.MaybeArmor;
            return worn == null || !ReferenceEquals(worn.Wielder, animal.Descriptor) || !BardingEquipment.IsSuit(worn) ? null : BardingLook.Of(BardingBlueprints.Origin(worn.Blueprint)?.AssetGuid);
        }

        internal void Update()
        {
            if (disposed) return;
            for (var i = spent.Count - 1; i >= 0; i--) if (spent[i].Forgotten) { if (spent[i].Copy != null) Object.Destroy(spent[i].Copy); spent.RemoveAt(i); }
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            var player = Game.Instance?.Player;
            if (ResourcesLibrary.Preloading || player == null || Game.Instance.CurrentlyLoadedArea == null) return;
            // Drawn armor whose wearer has taken it off, has another shape or is gone. A view that is gone has taken its armor along.
            for (var i = live.Count - 1; i >= 0; i--)
                if (live[i] == null) live.RemoveAt(i); else if (live[i].Unit == null || live[i].Unit.View != live[i].View || LookOf(live[i].Unit) == null) Remove(live[i]);
            // Only the player's own companions can wear a suit, so nobody else is asked.
            Look(player.PartyCharacters); Look(player.RemoteCompanions);
        }

        private void Look(List<UnitReference> owners)
        {
            foreach (var owner in owners)
            {
                var animal = owner.Value?.Descriptor?.Pet; if (animal == null || animal.View == null) continue;
                var look = LookOf(animal); if (look == null) continue;
                try { Reconcile(animal, look, On(animal.View)); }
                catch (Exception exception)
                {
                    Refuse(animal, exception.GetType().Name + ": " + exception.Message);
                    var left = On(animal.View);
                    if (left != null) try { Remove(left); } catch (Exception second) { logger?.Warning("The drawn barding of " + animal.UniqueId + " could not be taken off: " + second.Message); }
                }
            }
        }

        private void Reconcile(UnitEntityData animal, BardingLook look, BardingBinding shown)
        {
            var place = refused.Contains(animal.View.GetInstanceID()) ? null : BardingFits.Of(animal.Blueprint.AssetGuid);
            var source = place == null ? null : RidingDogTackService.BodyRenderer(animal.View, true);
            if (source == null || source.sharedMaterial == null) { if (shown != null) Remove(shown); return; }
            var key = new FitKey(source.sharedMesh, look.Style, look.Pattern, Saddled(animal) ? place.Saddle : 0f);
            if (shown != null && !Unreadable && shown.Key.Equals(key) && shown.Renderer != null && shown.Renderer.rootBone == source.rootBone) return;
            // Its surface is still being computed: at the next look.
            if (!Unreadable && !Painted(look.Pattern)) return;
            var fit = Fit(animal, source, place, key);
            if (shown != null) Remove(shown);
            if (fit != null) Attach(animal, source, fit, key);
        }

        // The Horse, the Riding Dog and the Mammoth have tack of their own at any time; the others a saddle when they are large enough for their owner.
        private static bool Saddled(UnitEntityData animal) =>
            animal.Blueprint.AssetGuid == HorseCompanionBlueprintService.UnitGuid || RidingDogTackService.IsRidingDog(animal) || !MountSaddleService.WearsSaddles(animal) && !IsSmallDog(animal) || MountSaddleService.IsDue(animal);
        private static bool IsSmallDog(UnitEntityData animal) => animal.Blueprint.AssetGuid == "918939943bf32ba4a95470ea696c2ba5";

        private Fitted Fit(UnitEntityData animal, SkinnedMeshRenderer source, BardingBodyFit place, FitKey key)
        {
            if (Unreadable) return null;
            if (fits.TryGetValue(key, out var known) && known.Mesh != null && known.Material != null) return known;
            if (unfit.Contains(key)) return null;
            Purge();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var model = ModelOf(animal, source, place);
            if (model.Failure != null) return null;
            // The view's bones must be the stored model's, one by one, for the weights to mean the same.
            if (!SameBones(source.bones, model.Bones)) { Refuse(animal, "its bones differ from the stored model's"); return null; }
            var data = BardingShape.Build(model.Body, model.Head, model.Origin, model.Up, model.Forward, place.Cut, key.Style, key.Saddle, model.Bones.Length, out var failure);
            if (data == null) { unfit.Add(key); Refusals++; logger?.Warning("No drawn barding for " + animal.Blueprint.name + ": " + failure + ". The suit works all the same."); return null; }
            var fit = new Fitted { Source = source.sharedMesh, Points = data.VertexCount, Data = data };
            try
            {
                fit.Mesh = RidingDogTackService.ToMesh(data, model.Skin, model.Bindposes); fit.Mesh.name = ObjectName;
                fit.Material = Dye(source.sharedMaterial, key.Pattern);
            }
            catch { Discard(fit); throw; }
            // One fit for this key: a spent one goes before it is replaced.
            if (known != null) Discard(known);
            fits[key] = fit; MeshBuilds++; LastFitMilliseconds = clock.Elapsed.TotalMilliseconds;
            logger?.Info("Barding fitted for " + animal.Blueprint.name + ": " + key.Style + ", " + key.Pattern + ", " + data.VertexCount + " vertices, " + LastFitMilliseconds.ToString("F0") + " ms.");
            return fit;
        }

        // Read from the blueprint's own prefab, never from the pose of the moment, so every view of one animal gets the same armor.
        private Model ModelOf(UnitEntityData animal, SkinnedMeshRenderer source, BardingBodyFit place)
        {
            if (models.TryGetValue(source.sharedMesh, out var known)) return known;
            var model = new Model(); models[source.sharedMesh] = model;
            try
            {
                var prefab = animal.Blueprint.Prefab?.Load();
                var stored = prefab == null ? null : prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(item => item.sharedMesh == source.sharedMesh);
                if (stored == null) model.Failure = "its stored model was not found";
                else
                {
                    string failure; model.Bindposes = stored.sharedMesh.isReadable ? stored.sharedMesh.bindposes : null;
                    model.Body = model.Bindposes != null ? MountSaddleService.Read(stored, prefab.transform, out model.Skin, out failure) : MountSaddleService.ReadBaked(stored, prefab.transform, out model.Skin, out model.Bindposes, out failure);
                    var anchor = Array.FindIndex(stored.bones, bone => bone != null && bone.name == place.Anchor);
                    if (model.Body == null || anchor < 0) model.Failure = failure ?? "its model has no " + place.Anchor + " bone";
                    else
                    {
                        var bone = stored.bones[anchor]; var root = prefab.transform;
                        model.Bones = stored.bones.Select(item => item.name).ToArray(); model.Head = stored.bones.Select(item => InHead(item, root)).ToArray();
                        model.Origin = Out(root.InverseTransformPoint(bone.TransformPoint(In(place.Origin))));
                        model.Up = Out(root.InverseTransformDirection(bone.TransformDirection(In(place.Up)))); model.Forward = Out(root.InverseTransformDirection(bone.TransformDirection(In(place.Forward))));
                    }
                }
            }
            catch (Exception exception) { model.Failure = exception.GetType().Name + ": " + exception.Message; }
            if (model.Failure != null) { Refusals++; logger?.Warning("No drawn barding for " + animal.Blueprint.name + ": " + model.Failure + ". The suit works all the same."); }
            return model;
        }

        private static bool InHead(Transform bone, Transform root)
        {
            for (var item = bone; item != null && item != root; item = item.parent) if (string.Equals(item.name, "head", StringComparison.OrdinalIgnoreCase) || string.Equals(item.name, "cent_head1_jnt", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static bool SameBones(Transform[] bones, string[] names)
        {
            if (bones == null || bones.Length != names.Length) return false;
            for (var i = 0; i < bones.Length; i++) if (bones[i] == null || bones[i].name != names[i]) return false;
            return true;
        }

        private void Attach(UnitEntityData animal, SkinnedMeshRenderer source, Fitted fit, FitKey key)
        {
            var gameObject = new GameObject(ObjectName) { layer = source.gameObject.layer };
            gameObject.transform.SetParent(source.transform.parent, false);
            gameObject.transform.localPosition = source.transform.localPosition;
            gameObject.transform.localRotation = source.transform.localRotation;
            gameObject.transform.localScale = source.transform.localScale;
            // Known to the service before anything else can fail, so a half-made one is taken off again.
            var renderer = gameObject.AddComponent<SkinnedMeshRenderer>(); var binding = gameObject.AddComponent<BardingBinding>();
            binding.Bind(animal, renderer, key); live.Add(binding);
            renderer.sharedMesh = fit.Mesh;
            renderer.bones = source.bones;
            renderer.rootBone = source.rootBone;
            renderer.sharedMaterial = fit.Material;
            renderer.quality = source.quality;
            renderer.updateWhenOffscreen = source.updateWhenOffscreen;
            renderer.shadowCastingMode = source.shadowCastingMode;
            renderer.receiveShadows = source.receiveShadows;
            renderer.localBounds = source.localBounds;
            Attachments++;
            // The view's own list of renderers takes it in, so fog, fading, outline and visibility treat it as part of the animal.
            animal.View.MarkRenderersAndCollidersAreUpdated();
        }

        private void Remove(BardingBinding shown)
        {
            live.Remove(shown);
            var view = shown.View; shown.Released = true;
            if (shown.Renderer != null) foreach (var copy in shown.Renderer.sharedMaterials) if (copy != null && !Owns(copy)) spent.Add(new Spent(copy, view));
            // Out of the view first, so a renderer cache rebuilt before the deferred destroy cannot keep it.
            shown.transform.SetParent(null, false);
            Object.Destroy(shown.gameObject);
            if (view != null) view.MarkRenderersAndCollidersAreUpdated();
        }

        // The animal's own material and shader, so light, fog and effects match, with pictures of our own.
        private Material Dye(Material coat, BardingPattern pattern)
        {
            var material = new Material(coat) { name = ObjectName + "_" + pattern };
            foreach (var property in material.GetTexturePropertyNames())
            {
                if (property != "_MainTex" && property != "_BumpMap") continue;
                material.SetTexture(property, property == "_MainTex" ? Picture(pattern) : flat ?? (flat = RidingDogTackTexture.CreateFlatNormal()));
                material.SetTextureScale(property, Vector2.one); material.SetTextureOffset(property, Vector2.zero);
            }
            if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
            return material;
        }

        // Whether the surface is there, or can be made without a wait. What fails to compute is thrown when it is asked for, and refused there.
        private bool Painted(BardingPattern pattern)
        {
            if (pictures.TryGetValue(pattern, out var known) && known != null) return true;
            if (!painting.TryGetValue(pattern, out var work)) painting[pattern] = work = Task.Run(() => BardingPaint.Draw(pattern));
            return work.IsCompleted;
        }

        // The material a fit was made with, as against the game's copies of it.
        internal bool Owns(Material material) { foreach (var fit in fits.Values) if (ReferenceEquals(fit.Material, material)) return true; return false; }

        private Texture2D Picture(BardingPattern pattern)
        {
            if (pictures.TryGetValue(pattern, out var known) && known != null) return known;
            var picture = new Texture2D(BardingPaint.Size, BardingPaint.Size, TextureFormat.RGBA32, true, false) { name = ObjectName + "_" + pattern, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            picture.LoadRawTextureData(Whole(painting.TryGetValue(pattern, out var work) ? work.GetAwaiter().GetResult() : BardingPaint.Draw(pattern), picture)); painting.Remove(pattern); picture.Apply(true, false); picture.Compress(false);
            return pictures[pattern] = picture;
        }

        // The raw data of a picture with its smaller copies: those are made by Apply, so only their room is needed.
        private static byte[] Whole(byte[] pixels, Texture2D picture)
        {
            var size = 0; for (int side = picture.width, level = 0; level < picture.mipmapCount; level++, side = Math.Max(1, side / 2)) size += side * side * 4;
            var data = new byte[size]; Buffer.BlockCopy(pixels, 0, data, 0, pixels.Length); return data;
        }

        private void Refuse(UnitEntityData animal, string reason)
        {
            if (!refused.Add(animal.View.GetInstanceID())) return;
            Refusals++; logger?.Warning("No drawn barding on " + animal.UniqueId + ": " + reason + ". The suit works all the same.");
        }

        // The game unloads an animal's model with its bundle and loads it as another one: what was fitted to unloaded ones goes.
        private void Purge()
        {
            foreach (var gone in fits.Where(item => item.Value.Source == null).ToList()) { Discard(gone.Value); fits.Remove(gone.Key); }
            unfit.RemoveWhere(key => key.Body == null);
            foreach (var gone in models.Keys.Where(mesh => mesh == null).ToList()) models.Remove(gone);
        }

        private static void Discard(Fitted fit) { if (fit.Mesh != null) Object.Destroy(fit.Mesh); if (fit.Material != null) Object.Destroy(fit.Material); }
        private static Vector3 In(PoseVector3 value) => new Vector3(value.X, value.Y, value.Z);
        private static PoseVector3 Out(Vector3 value) => new PoseVector3(value.x, value.y, value.z);

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var item in live.Where(item => item != null).ToList()) Remove(item);
            live.Clear();
            foreach (var fit in fits.Values) Discard(fit);
            fits.Clear(); models.Clear();
            foreach (var picture in pictures.Values) if (picture != null) Object.Destroy(picture);
            pictures.Clear(); painting.Clear(); spent.Clear();
            if (flat != null) Object.Destroy(flat);
            if (ReferenceEquals(Current, this)) Current = null;
        }

        internal struct FitKey : IEquatable<FitKey>
        {
            internal FitKey(Mesh body, BardingStyle style, BardingPattern pattern, float saddle) { Body = body; Style = style; Pattern = pattern; Saddle = saddle; id = body.GetInstanceID(); }
            internal readonly Mesh Body; internal readonly BardingStyle Style; internal readonly BardingPattern Pattern; internal readonly float Saddle;
            private readonly int id;
            public bool Equals(FitKey other) => id == other.id && Style == other.Style && Pattern == other.Pattern && Saddle == other.Saddle;
            public override bool Equals(object other) => other is FitKey key && Equals(key);
            public override int GetHashCode() => unchecked(((id * 31 + (int)Style) * 31 + (int)Pattern) * 31 + Saddle.GetHashCode());
        }

        private sealed class Spent
        {
            internal Spent(Material copy, UnitEntityView view) { Copy = copy; this.view = view; frame = Time.frameCount; }
            internal readonly Material Copy;
            private readonly UnitEntityView view; private readonly int frame;
            // A view lists its parts and their materials again at the end of a frame in which it is active.
            internal bool Forgotten => view == null || view.isActiveAndEnabled && Time.frameCount > frame + 1;
        }

        private sealed class Fitted { internal Mesh Mesh, Source; internal Material Material; internal int Points; internal TackMeshData Data; }
        private sealed class Model { internal TackSourceMesh Body; internal Matrix4x4[] Skin, Bindposes; internal string[] Bones; internal bool[] Head; internal PoseVector3 Origin, Up, Forward; internal string Failure; }
    }

    // Marks the one drawn armor of a view; Unity destroys it with the view.
    internal sealed class BardingBinding : MonoBehaviour
    {
        internal UnitEntityData Unit { get; private set; }
        internal UnitEntityView View { get; private set; }
        internal SkinnedMeshRenderer Renderer { get; private set; }
        internal BardingAppearanceService.FitKey Key { get; private set; }
        // The service took it off and sees to its material.
        internal bool Released;
        internal bool AdoptedByView => View != null && View.Renderers != null && View.Renderers.Contains(Renderer);

        // Gone with its view, or with a copy of the view such as the figure on the equipment page: the game's copy of the material goes too.
        private void OnDestroy()
        {
            var service = BardingAppearanceService.Current; var part = GetComponent<SkinnedMeshRenderer>(); if (Released || service == null || part == null) return;
            foreach (var copy in part.sharedMaterials) if (copy != null && !service.Owns(copy)) Destroy(copy);
        }

        internal void Bind(UnitEntityData unit, SkinnedMeshRenderer renderer, BardingAppearanceService.FitKey key) { Unit = unit; View = unit.View; Renderer = renderer; Key = key; }
    }
}
