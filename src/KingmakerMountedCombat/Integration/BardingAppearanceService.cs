using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.ServiceWindow;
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
        private const float CheckSeconds = 0.5f, SoonSeconds = 0.05f;
        internal static BardingAppearanceService Current { get; private set; }
        // For a comparison with and without it (docs/missions/barding): the drawn armor comes off at the next look. Never saved.
        internal static bool Hidden { get; set; }
        // For the same comparison where no armor can be fitted: every model counts as unreadable. Set only by a test run, and never saved.
        internal static bool Unreadable { get; set; }
        // One animal whose view counts as another skeleton's, for the same purpose: its armor is refused as that of any odd view. Set only by a test run, and never saved.
        internal static UnitEntityData Misfit { get; set; }

        private readonly IModLogger logger;
        private readonly List<BardingBinding> live = new List<BardingBinding>();
        private readonly Dictionary<FitKey, Fitted> fits = new Dictionary<FitKey, Fitted>();
        // The stored pose of a model and where the armor of one kind of animal hangs on it, read once for all kinds of armor. Two kinds may share a body, not the place: the two dogs do.
        private readonly Dictionary<KeyValuePair<Mesh, BardingBodyFit>, Model> models = new Dictionary<KeyValuePair<Mesh, BardingBodyFit>, Model>();
        private readonly Dictionary<BardingPattern, Texture2D> pictures = new Dictionary<BardingPattern, Texture2D>();
        // Views on which it failed, never a whole kind for one odd view: every view has its own few tries, further and further apart, and the first that gets through makes what all of its kind share.
        // Then the kinds of armor that did not fit a model: a shape is plain arithmetic and comes out the same each time.
        private readonly Dictionary<int, Trouble> troubles = new Dictionary<int, Trouble>();
        private static readonly float[] Waits = { 1f, 4f, 16f, 60f };
        private readonly HashSet<FitKey> unfit = new HashSet<FitKey>();
        // A surface and a shape are computed beside the game, once each: that takes longer than a frame may. Both are plain numbers; what touches the game stays with the game.
        private readonly Dictionary<BardingPattern, Task<byte[]>> painting = new Dictionary<BardingPattern, Task<byte[]>>();
        private readonly Dictionary<FitKey, Task<Shaped>> shaping = new Dictionary<FitKey, Task<Shaped>>();
        // The game makes a copy of the material for every part of a view (Renderer.material) and never throws one away. Those of a part that came off go as soon as the view has forgotten them.
        private readonly List<Spent> spent = new List<Spent>();
        private Texture2D flat;
        private float nextCheck;
        private bool disposed, waiting, fitted;
        // What failed at which place, said once.
        private readonly HashSet<string> said = new HashSet<string>(StringComparer.Ordinal);
        // The figure the game copies from an animal for the equipment page (DollRoom.SetupInfo): a copy of the view, armor and all, which nobody but this service keeps up with the suit.
        private static readonly FieldInfo FigureField = typeof(DollRoom).GetField("m_SimpleAvatar", BindingFlags.Instance | BindingFlags.NonPublic);

        internal BardingAppearanceService(IModLogger logger) { this.logger = logger; Current = this; }

        internal int Attachments { get; private set; }
        internal int MeshBuilds { get; private set; }
        internal int Refusals { get; private set; }
        internal int FitCount => fits.Count;
        internal int PictureCount => pictures.Count;
        internal double LastFitMilliseconds { get; private set; }
        // The longest that one look has held up the game.
        internal double LongestLookMilliseconds { get; private set; }
        // How often the game's memory was cleared within that longest look: such a stop is the whole game's and falls wherever it is due.
        internal int LongestLookCollections { get; private set; }
        // Switched off with the mod: nothing is drawn until it is switched on again.
        internal bool Stopped { get; private set; }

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
            if (disposed || Stopped) return;
            for (var i = spent.Count - 1; i >= 0; i--) if (spent[i].Forgotten) { if (spent[i].Copy != null) Object.Destroy(spent[i].Copy); spent.RemoveAt(i); }
            if (Time.unscaledTime < nextCheck) return;
            nextCheck = Time.unscaledTime + CheckSeconds;
            var clock = System.Diagnostics.Stopwatch.StartNew(); var cleared = GC.CollectionCount(0);
            // Nothing that goes wrong with a drawing may reach the services after this one.
            try { Look(); }
            catch (Exception exception) { Say("the look at the animals", exception); }
            if (waiting) nextCheck = Time.unscaledTime + SoonSeconds;
            if (clock.Elapsed.TotalMilliseconds <= LongestLookMilliseconds) return;
            LongestLookMilliseconds = clock.Elapsed.TotalMilliseconds; LongestLookCollections = GC.CollectionCount(0) - cleared;
        }

        // With the mod switched off UMM calls no update any more, so what is drawn comes off at once, and nothing is drawn again before it is switched on.
        internal void Show(bool on)
        {
            Stopped = !on; nextCheck = 0f; if (on || disposed) return;
            foreach (var item in live.ToList()) TakeOff(item, "switching off");
            try { Mirror(); } catch (Exception exception) { Say("the figure on the equipment page", exception); }
        }

        private void Look()
        {
            waiting = fitted = false; var player = Game.Instance?.Player;
            if (ResourcesLibrary.Preloading || player == null || Game.Instance.CurrentlyLoadedArea == null) return;
            // Drawn armor whose wearer has taken it off, has another shape or is gone. A view that is gone has taken its armor along.
            for (var i = live.Count - 1; i >= 0; i--)
            {
                var item = live[i]; if (item == null) { live.RemoveAt(i); continue; }
                bool stays; try { stays = item.Unit != null && item.Unit.View == item.View && LookOf(item.Unit) != null; } catch (Exception exception) { Say("a look at " + item.Unit?.UniqueId, exception); stays = false; }
                if (!stays) TakeOff(item, "taking it off");
            }
            // Only the player's own companions can wear a suit, so nobody else is asked.
            Look(player.PartyCharacters); Look(player.RemoteCompanions);
            Mirror();
        }

        private void Look(List<UnitReference> owners)
        {
            foreach (var owner in owners)
            {
                UnitEntityData animal = null;
                try
                {
                    animal = owner.Value?.Descriptor?.Pet; if (animal == null || animal.View == null) continue;
                    var look = LookOf(animal); if (look != null) Reconcile(animal, look, On(animal.View));
                }
                catch (Exception exception)
                {
                    if (animal == null || animal.View == null) { Say("a look at a companion", exception); continue; }
                    Refuse(animal, exception.GetType().Name + ": " + exception.Message);
                    var left = On(animal.View); if (left != null) TakeOff(left, "an armor that failed");
                }
            }
        }

        private void TakeOff(BardingBinding item, string when)
        {
            if (item == null) { live.Remove(item); return; }
            try { Remove(item); } catch (Exception exception) { Say(when, exception); }
        }

        private void Say(string where, Exception exception) { if (said.Add(where + exception.GetType().Name)) logger?.Warning("The drawn barding failed at " + where + ": " + exception.GetType().Name + ": " + exception.Message + ". The suits work all the same."); }

        // The figure on the equipment page wears what the animal wears. It is a copy of the view, so its own coat and bones take the same armor.
        private void Mirror()
        {
            var room = Game.Instance?.UI?.Common?.DollRoom; if (room == null || !room.IsVisible) return;
            var figure = FigureField?.GetValue(room) as UnitEntityView; if (figure == null) return;
            BardingBinding on = null; foreach (var item in live) if (item != null && item.View != null && item.Renderer != null && item.View.UniqueId == figure.UniqueId) on = item;
            var copies = figure.GetComponentsInChildren<BardingBinding>(true); var due = on == null ? null : on.Renderer.sharedMesh;
            if (due == null ? copies.Length == 0 : copies.Length == 1 && copies[0].Part != null && copies[0].Part.sharedMesh == due) return;
            foreach (var copy in copies) { copy.transform.SetParent(null, false); Object.Destroy(copy.gameObject); }
            var coat = due == null ? null : RidingDogTackService.BodyRenderer(figure, true); if (coat == null || !fits.TryGetValue(on.Key, out var fit) || fit.Material == null) return;
            // A material of the figure's own, as the game gives its parts there: without the light from behind that belongs to the world. It goes with the part.
            var material = new Material(fit.Material); material.DisableKeyword("RIM_LIGHTING_GLOBAL_ON");
            SkinnedMeshRenderer part = null;
            try { part = Hang(coat); part.gameObject.AddComponent<BardingBinding>(); Dress(part, coat, due, material); }
            catch
            {
                // Nothing half made stays on the page.
                if (part != null) { part.transform.SetParent(null, false); Object.Destroy(part.gameObject); }
                Object.Destroy(material); throw;
            }
        }

        private void Reconcile(UnitEntityData animal, BardingLook look, BardingBinding shown)
        {
            var place = troubles.TryGetValue(animal.View.GetInstanceID(), out var trouble) && Time.unscaledTime < trouble.Until ? null : BardingFits.Of(animal.Blueprint.AssetGuid);
            var source = place == null || Unreadable ? null : RidingDogTackService.BodyRenderer(animal.View, true);
            if (source == null || source.sharedMaterial == null) { if (shown != null) Remove(shown); if (source != null) Refuse(animal, "its coat has no surface"); return; }
            var key = new FitKey(source.sharedMesh, place, look.Style, look.Pattern, place.Opening(Saddled(animal), MountedPatchController.RiderOf(animal) != null));
            if (shown != null && !ReferenceEquals(Misfit, animal) && shown.Key.Equals(key) && shown.Renderer != null && shown.Renderer.rootBone == source.rootBone && Same(shown.Bones, source.bones)) return;
            // Still being computed: at the next look, which is soon. The armor it has stays until then, unless a rider needs room in it (MakeRoom).
            var fit = Fit(animal, source, place, key, out var later); if (later) { waiting = true; return; }
            if (shown != null) Remove(shown);
            if (fit != null) Attach(animal, source, fit, key);
        }

        // Whoever gets on, or a saddle that has become large enough, needs the open armor at once, and that may not be made yet: until then the closed one would lie across the rider's legs. Asked for
        // every drawn armor at the end of every frame, before it is seen. Nothing but the drawing goes, and nobody else's.
        internal void MakeRoom(BardingBinding shown)
        {
            if (disposed || Stopped || shown.Released || shown.Unit?.Descriptor == null || shown.Unit.View != shown.View) return;
            try { if (shown.Key.Place.Opening(Saddled(shown.Unit), MountedPatchController.RiderOf(shown.Unit) != null) <= shown.Key.Saddle) return; }
            catch (Exception exception) { Say("a look at who rides", exception); return; }
            if (shown.Renderer != null) shown.Renderer.enabled = false;
            TakeOff(shown, "making room for a rider"); nextCheck = 0f;
        }

        // The Horse and the Riding Dog have tack of their own at any time; the others a saddle when they are large enough for their owner's own size, and the Mammoth none (BardingBodyFit.Bareback). A rider can sit there without one.
        private static bool Saddled(UnitEntityData animal) =>
            animal.Blueprint.AssetGuid == HorseCompanionBlueprintService.UnitGuid || RidingDogTackService.IsRidingDog(animal) || MountSaddleService.WearsSaddles(animal) && MountSaddleService.IsDue(animal);

        private Fitted Fit(UnitEntityData animal, SkinnedMeshRenderer source, BardingBodyFit place, FitKey key, out bool later)
        {
            later = false; Purge();
            var model = ModelOf(animal, source, place);
            if (model.Failure != null) { Refuse(animal, model.Failure); return null; }
            // The view's bones must be the stored model's, one by one, for the weights to mean the same. Asked of every view, also of one whose armor is there already.
            if (ReferenceEquals(Misfit, animal) || !SameBones(source.bones, model.Bones)) { Refuse(animal, "its bones differ from the stored model's", true); return null; }
            if (fits.TryGetValue(key, out var known) && known.Mesh != null && known.Material != null) return known;
            if (unfit.Contains(key)) return null;
            if (!shaping.TryGetValue(key, out var work))
                shaping[key] = work = Task.Run(() =>
                {
                    var shape = BardingShape.Build(model.Body, model.Head, model.Origin, model.Up, model.Forward, place.Cut, key.Style, key.Saddle, model.Bones.Length, out var failure); return new Shaped { Data = shape, Failure = failure };
                });
            // One new armor a look, so several animals that come into sight together do not add up.
            if (!Painted(key.Pattern) || !work.IsCompleted || fitted) { later = true; return null; }
            fitted = true; shaping.Remove(key); var clock = System.Diagnostics.Stopwatch.StartNew(); var shaped = work.GetAwaiter().GetResult(); var data = shaped.Data;
            if (data == null) { unfit.Add(key); Refusals++; logger?.Warning("No drawn barding for " + animal.Blueprint.name + ": " + shaped.Failure + ". The suit works all the same."); return null; }
            var fit = new Fitted { Source = source.sharedMesh, Back = model.Origin };
            try
            {
                fit.Mesh = RidingDogTackService.ToMesh(data, model.Skin, model.Bindposes); fit.Mesh.name = ObjectName;
                fit.Material = Dye(model.Surface, source.sharedMaterial.shader, key.Pattern);
            }
            catch { Discard(fit); throw; }
            // One fit for this key: a spent one goes before it is replaced.
            if (known != null) Discard(known);
            fits[key] = fit; MeshBuilds++; LastFitMilliseconds = clock.Elapsed.TotalMilliseconds;
            logger?.Info("Barding fitted for " + animal.Blueprint.name + ": " + key.Style + ", " + key.Pattern + ", " + data.VertexCount + " vertices, " + LastFitMilliseconds.ToString("F0") + " ms.");
            return fit;
        }

        // Read from the blueprint's own prefab, never from the pose of the moment, so every view of one animal gets the same armor. Only what was read whole is kept, and only while the game keeps
        // its surface: what is not there now may be there for the next view that asks.
        private Model ModelOf(UnitEntityData animal, SkinnedMeshRenderer source, BardingBodyFit place)
        {
            var at = new KeyValuePair<Mesh, BardingBodyFit>(source.sharedMesh, place); if (models.TryGetValue(at, out var known) && known.Surface != null) return known;
            var model = new Model(); models.Remove(at);
            try
            {
                var prefab = animal.Blueprint.Prefab?.Load();
                var stored = prefab == null ? null : prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true).FirstOrDefault(item => item.sharedMesh == source.sharedMesh);
                if (stored == null) model.Failure = "its stored model was not found";
                else if (stored.sharedMaterial == null) model.Failure = "its stored model has no surface";
                else
                {
                    string failure; model.Surface = stored.sharedMaterial; model.Bindposes = stored.sharedMesh.isReadable ? stored.sharedMesh.bindposes : null;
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
            if (model.Failure == null) models[at] = model;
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

        private static bool Same(Transform[] ours, Transform[] theirs)
        {
            if (ours == null || theirs == null || ours.Length != theirs.Length) return false;
            for (var i = 0; i < ours.Length; i++) if (ours[i] != theirs[i]) return false;
            return true;
        }

        // A part of our own beside a coat, and what it shows.
        private static SkinnedMeshRenderer Hang(SkinnedMeshRenderer source)
        {
            var gameObject = new GameObject(ObjectName) { layer = source.gameObject.layer };
            gameObject.transform.SetParent(source.transform.parent, false);
            gameObject.transform.localPosition = source.transform.localPosition;
            gameObject.transform.localRotation = source.transform.localRotation;
            gameObject.transform.localScale = source.transform.localScale;
            return gameObject.AddComponent<SkinnedMeshRenderer>();
        }

        private static void Dress(SkinnedMeshRenderer renderer, SkinnedMeshRenderer source, Mesh mesh, Material material)
        {
            renderer.sharedMesh = mesh;
            renderer.bones = source.bones;
            renderer.rootBone = source.rootBone;
            renderer.sharedMaterial = material;
            renderer.quality = source.quality;
            renderer.updateWhenOffscreen = source.updateWhenOffscreen;
            renderer.shadowCastingMode = source.shadowCastingMode;
            renderer.receiveShadows = source.receiveShadows;
            renderer.localBounds = source.localBounds;
        }

        private void Attach(UnitEntityData animal, SkinnedMeshRenderer source, Fitted fit, FitKey key)
        {
            // Known to the service before anything else can fail, so a half-made one is taken off again.
            var renderer = Hang(source); var binding = renderer.gameObject.AddComponent<BardingBinding>();
            binding.Bind(animal, renderer, key, source.bones); live.Add(binding);
            Dress(renderer, source, fit.Mesh, fit.Material);
            Attachments++;
            // The view's own list of renderers takes it in, so fog, fading, outline and visibility treat it as part of the animal. Whoever rides stays out of that list (MountViewParts).
            animal.View.MarkRenderersAndCollidersAreUpdated();
            // Only now has nothing failed.
            troubles.Remove(animal.View.GetInstanceID());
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

        // The stored model's material and the shader its views have, so light, fog and effects match, with pictures of our own. Never the material of a view: that carries what the animal has on it at
        // the moment, its blood above all, and every armor of this kind would have it from then on. What a view goes through, the game puts on that view's own copy.
        private Material Dye(Material coat, Shader shader, BardingPattern pattern)
        {
            var picture = Picture(pattern); if (flat == null) flat = RidingDogTackTexture.CreateFlatNormal();
            var material = new Material(coat) { name = ObjectName + "_" + pattern };
            try
            {
                if (material.shader != shader) material.shader = shader;
                foreach (var property in material.GetTexturePropertyNames())
                {
                    if (property != "_MainTex" && property != "_BumpMap") continue;
                    material.SetTexture(property, property == "_MainTex" ? picture : flat);
                    material.SetTextureScale(property, Vector2.one); material.SetTextureOffset(property, Vector2.zero);
                }
                if (material.HasProperty("_Color")) material.SetColor("_Color", Color.white);
                return material;
            }
            catch { Object.Destroy(material); throw; }
        }

        // Whether the surface is there, or can be made without a wait. What fails to compute is thrown when it is asked for, and refused there.
        private bool Painted(BardingPattern pattern)
        {
            if (pictures.TryGetValue(pattern, out var known) && known != null) return true;
            if (!painting.TryGetValue(pattern, out var work)) painting[pattern] = work = Task.Run(() => Whole(BardingPaint.Draw(pattern)));
            return work.IsCompleted;
        }

        // The material a fit was made with, as against the game's copies of it.
        internal bool Owns(Material material) { foreach (var fit in fits.Values) if (ReferenceEquals(fit.Material, material)) return true; return false; }

        // Whether this view gets no armor any more, and where the fit of a drawn one puts the animal's back, in the stored model.
        internal bool Refuses(UnitEntityView view) => view != null && troubles.TryGetValue(view.GetInstanceID(), out var trouble) && float.IsPositiveInfinity(trouble.Until);
        internal PoseVector3? BackOf(BardingBinding shown) => fits.TryGetValue(shown.Key, out var fit) ? fit.Back : (PoseVector3?)null;

        // How many kept materials carry blood or stone, which is none.
        internal int StainedCount => fits.Values.Count(fit => fit.Material != null && fit.Material.IsKeywordEnabled("PETRIFICATION_ON"));

        // Whether a drawn part other than this one shows that very material: the figure on the equipment page begins with the animal's own.
        internal bool Shown(Material material, BardingBinding but) { foreach (var item in live) if (item != null && !ReferenceEquals(item, but) && item.Renderer != null && item.Renderer.sharedMaterial == material) return true; return false; }

        private Texture2D Picture(BardingPattern pattern)
        {
            if (pictures.TryGetValue(pattern, out var known) && known != null) return known;
            // A picture that could not be computed is computed again for the next view that asks.
            byte[] pixels; try { pixels = painting.TryGetValue(pattern, out var work) ? work.GetAwaiter().GetResult() : Whole(BardingPaint.Draw(pattern)); } finally { painting.Remove(pattern); }
            var picture = new Texture2D(BardingPaint.Size, BardingPaint.Size, TextureFormat.RGBA32, true, false) { name = ObjectName + "_" + pattern, wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear, anisoLevel = 4 };
            try { picture.LoadRawTextureData(pixels); picture.Apply(true, true); }
            catch { Object.Destroy(picture); throw; }
            return pictures[pattern] = picture;
        }

        // The raw data of a picture with room for its smaller copies, which Apply makes.
        private static byte[] Whole(byte[] pixels)
        {
            var size = 0; for (var side = BardingPaint.Size; ; side /= 2) { size += side * side * 4; if (side == 1) break; }
            var data = new byte[size]; Buffer.BlockCopy(pixels, 0, data, 0, pixels.Length); return data;
        }

        // Said when it fails for the first time and when it is given up, for each view.
        private void Refuse(UnitEntityData animal, string reason, bool forGood = false)
        {
            var id = animal.View.GetInstanceID(); if (!troubles.TryGetValue(id, out var trouble)) troubles[id] = trouble = new Trouble(animal.View);
            if (float.IsPositiveInfinity(trouble.Until)) return;
            var last = forGood || trouble.Tries >= Waits.Length; trouble.Until = last ? float.PositiveInfinity : Time.unscaledTime + Waits[trouble.Tries];
            if (trouble.Tries++ > 0 && !last) return;
            Refusals++; logger?.Warning("No drawn barding on " + animal.UniqueId + " (" + animal.Blueprint.name + ")" + (last ? "" : " for now") + ": " + reason + ". The suit works all the same.");
        }

        // The game unloads an animal's model with its bundle and loads it as another one: what was fitted to unloaded ones goes.
        private void Purge()
        {
            foreach (var gone in fits.Where(item => item.Value.Source == null).ToList()) { Discard(gone.Value); fits.Remove(gone.Key); }
            unfit.RemoveWhere(key => key.Body == null);
            foreach (var gone in shaping.Keys.Where(key => key.Body == null).ToList()) shaping.Remove(gone);
            foreach (var gone in models.Keys.Where(at => at.Key == null).ToList()) models.Remove(gone);
            foreach (var gone in troubles.Where(item => item.Value.Gone).Select(item => item.Key).ToList()) troubles.Remove(gone);
        }

        private static void Discard(Fitted fit) { if (fit.Mesh != null) Object.Destroy(fit.Mesh); if (fit.Material != null) Object.Destroy(fit.Material); }
        private static Vector3 In(PoseVector3 value) => new Vector3(value.X, value.Y, value.Z);
        private static PoseVector3 Out(Vector3 value) => new PoseVector3(value.x, value.y, value.z);

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            foreach (var item in live.ToList()) TakeOff(item, "the end");
            live.Clear();
            foreach (var item in spent) if (item.Copy != null) Object.Destroy(item.Copy);
            foreach (var fit in fits.Values) Discard(fit);
            fits.Clear(); models.Clear(); troubles.Clear();
            foreach (var picture in pictures.Values) if (picture != null) Object.Destroy(picture);
            pictures.Clear(); painting.Clear(); shaping.Clear(); spent.Clear();
            if (flat != null) Object.Destroy(flat);
            if (ReferenceEquals(Current, this)) Current = null;
        }

        internal struct FitKey : IEquatable<FitKey>
        {
            internal FitKey(Mesh body, BardingBodyFit place, BardingStyle style, BardingPattern pattern, float saddle) { Body = body; Place = place; Style = style; Pattern = pattern; Saddle = saddle; id = body.GetInstanceID(); }
            internal readonly Mesh Body; internal readonly BardingBodyFit Place; internal readonly BardingStyle Style; internal readonly BardingPattern Pattern; internal readonly float Saddle;
            private readonly int id;
            public bool Equals(FitKey other) => id == other.id && ReferenceEquals(Place, other.Place) && Style == other.Style && Pattern == other.Pattern && Saddle == other.Saddle;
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

        private sealed class Trouble
        {
            internal Trouble(UnitEntityView view) { this.view = view; }
            private readonly UnitEntityView view;
            internal int Tries; internal float Until;
            internal bool Gone => view == null;
        }

        private sealed class Fitted { internal Mesh Mesh, Source; internal Material Material; internal PoseVector3 Back; }
        private sealed class Shaped { internal TackMeshData Data; internal string Failure; }
        private sealed class Model { internal TackSourceMesh Body; internal Matrix4x4[] Skin, Bindposes; internal string[] Bones; internal bool[] Head; internal Material Surface; internal PoseVector3 Origin, Up, Forward; internal string Failure; }
    }

    // Marks the one drawn armor of a view; Unity destroys it with the view.
    internal sealed class BardingBinding : MonoBehaviour
    {
        internal UnitEntityData Unit { get; private set; }
        internal UnitEntityView View { get; private set; }
        internal SkinnedMeshRenderer Renderer { get; private set; }
        internal BardingAppearanceService.FitKey Key { get; private set; }
        // The coat's own bones when it was put on.
        internal Transform[] Bones { get; private set; }
        // Also on a copy of the view, which knows nothing of the unit.
        internal SkinnedMeshRenderer Part => GetComponent<SkinnedMeshRenderer>();
        // The service took it off and sees to its material.
        internal bool Released;
        internal bool AdoptedByView => View != null && View.Renderers != null && View.Renderers.Contains(Renderer);

        private void LateUpdate()
        {
            var service = BardingAppearanceService.Current; if (service == null || Unit == null || Released) return;
            service.MakeRoom(this);
        }

        // Gone with its view, or with a copy of the view such as the figure on the equipment page: the game's copy of the material goes too.
        private void OnDestroy()
        {
            var service = BardingAppearanceService.Current; var part = Part; if (Released || service == null || part == null) return;
            foreach (var copy in part.sharedMaterials) if (copy != null && !service.Owns(copy) && !service.Shown(copy, this)) Destroy(copy);
        }

        internal void Bind(UnitEntityData unit, SkinnedMeshRenderer renderer, BardingAppearanceService.FitKey key, Transform[] bones) { Unit = unit; View = unit.View; Renderer = renderer; Key = key; Bones = bones; }
    }
}
