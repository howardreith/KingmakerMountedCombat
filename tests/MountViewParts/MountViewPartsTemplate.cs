// Offline. MountViewParts.cs as it is, against small stand-ins that follow the game's own rules for a view's lists and materials (read from 2.1.7b):
//   StandardMaterialController.ReinitMaterials writes back what it has saved, then gathers every material below the view and saves the look each has at that moment;
//   a dissolve writes to all materials it holds while it lasts, and writes the saved looks back once when it ends.
// Nothing here is native evidence: that is the plans drawn-smilodon and drawn-horse.
using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.View;
using Kingmaker.Visual;
using Kingmaker.Visual.MaterialEffects;
using KingmakerMountedCombat.Integration;
using UnityEngine;

namespace UnityEngine
{
    public class Object { }
    public class GameObject : Object { public readonly List<Component> Parts = new List<Component>(); public Transform transform; public GameObject() { transform = new Transform { gameObject = this }; } }
    public class Component : Object
    {
        public GameObject gameObject; public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.Parts.OfType<T>().FirstOrDefault();
        public Component[] GetComponentsInChildren(Type type, bool inactive) => transform.Below().SelectMany(at => at.gameObject.Parts).Where(type.IsInstanceOfType).ToArray();
        public T[] GetComponentsInChildren<T>(bool inactive) where T : class => transform.Below().SelectMany(at => at.gameObject.Parts).OfType<T>().ToArray();
    }
    public class Transform : Component
    {
        public Transform Parent; public readonly List<Transform> Children = new List<Transform>();
        public new Transform transform => this;
        public void SetParent(Transform parent) { Parent?.Children.Remove(this); Parent = parent; parent?.Children.Add(this); }
        public bool IsChildOf(Transform other) { for (var at = this; at != null; at = at.Parent) if (at == other) return true; return false; }
        public IEnumerable<Transform> Below() => new[] { this }.Concat(Children.SelectMany(child => child.Below()));
    }
    public class Material : Object { public bool DissolveOn; public float Dissolve; }
    public class Renderer : Component { public bool enabled = true; private readonly Material[] own = { new Material() }; public bool Broken;
        public Material[] sharedMaterials { get { if (Broken) throw new InvalidOperationException("broken part"); return own; } } }
    public class Collider : Component { public bool enabled { get; set; } = true; }
}
namespace Kingmaker.View
{
    public class EntityViewBase : Component
    {
        private readonly List<Collider> m_Colliders = new List<Collider>();
        public List<Renderer> Renderers = new List<Renderer>(); public object EntityData = new object(); public bool IsVisible = true; public int Shown;
        public int Clicks => m_Colliders.Count;
        public void UpdateCachedRenderersAndColliders(bool updateVisibility = true)
        {
            if (Trial.Repaired) MountViewParts.Listing(this, updateVisibility);
            Renderers.Clear(); Renderers.AddRange(GetComponentsInChildren<Renderer>(true)); m_Colliders.Clear(); m_Colliders.AddRange(GetComponentsInChildren<Collider>(true));
            if (updateVisibility && !IsVisible) { foreach (var part in Renderers) part.enabled = false; foreach (var part in m_Colliders) part.enabled = false; }
            if (Trial.Repaired) MountViewParts.Listed(this);
        }
        public void SetVisible(bool visible, bool force) { Shown++; IsVisible = visible; foreach (var part in Renderers) part.enabled = visible; foreach (var part in m_Colliders) part.enabled = visible; }
    }
    public class UnitEntityView : EntityViewBase { public bool Due; public void MarkRenderersAndCollidersAreUpdated() { Due = true; } }
}
namespace Kingmaker.Visual { public class BloodyFaceController : Component { public Renderer[] MyRenderers; } }
namespace Kingmaker.Visual.MaterialEffects
{
    public class StandardMaterialController : Component
    {
        internal class MaterialSettings { public bool IsDissolveEnabled; public float Dissolve; }
        private readonly List<Material> m_Materials = new List<Material>();
        private readonly Dictionary<Material, MaterialSettings> m_MaterialSettings = new Dictionary<Material, MaterialSettings>();
        private float? fading; private bool settled = true;
        public int Held => m_Materials.Count;
        public void ReinitMaterials()
        {
            Revert(); m_Materials.Clear(); m_MaterialSettings.Clear();
            foreach (var part in GetComponentsInChildren<Renderer>(true)) foreach (var material in part.sharedMaterials)
                { m_Materials.Add(material); m_MaterialSettings[material] = new MaterialSettings { IsDissolveEnabled = material.DissolveOn, Dissolve = material.Dissolve }; }
            if (Trial.Repaired) MountViewParts.Gathered(this);
        }
        private void Revert() { foreach (var kept in m_MaterialSettings) { kept.Key.DissolveOn = kept.Value.IsDissolveEnabled; kept.Key.Dissolve = kept.Value.Dissolve; } }
        public void Fade(float? value) { fading = value; }
        public void Update()
        {
            if (fading.HasValue) { foreach (var material in m_Materials) { material.DissolveOn = true; material.Dissolve = fading.Value; } settled = false; }
            else if (!settled) { settled = true; Revert(); }
        }
    }
}
namespace KingmakerMountedCombat.Integration
{
    internal static class Trial
    {
        internal static bool Repaired; private static int passed, failed;
        private static void Check(bool good, string name) { if (good) passed++; else failed++; Console.WriteLine((good ? "    PASS " : "    FAIL ") + name); }

        private sealed class Unit
        {
            internal readonly UnitEntityView View; internal readonly StandardMaterialController Look; internal readonly Renderer Body; internal readonly BloodyFaceController Blood;
            internal Unit()
            {
                var root = new GameObject(); View = new UnitEntityView { gameObject = root }; Look = new StandardMaterialController { gameObject = root }; Blood = new BloodyFaceController { gameObject = root };
                root.Parts.AddRange(new Component[] { View, Look, Blood });
                var body = new GameObject(); Body = new Renderer { gameObject = body }; body.Parts.Add(Body); body.Parts.Add(new Collider { gameObject = body }); body.transform.SetParent(root.transform); Refresh();
            }
            internal bool Painted => !Body.sharedMaterials[0].DissolveOn;
            // UnitEntityView.LateUpdate for a view that was told its parts have changed.
            internal void Refresh() { View.UpdateCachedRenderersAndColliders(); Look.ReinitMaterials(); Look.Update(); View.Due = false; }
            internal void Mount(Unit mount) { View.transform.SetParent(mount.View.transform); MountViewParts.Joined(mount.View, View); }
            internal void Leave(Unit mount) { View.transform.SetParent(null); MountViewParts.Parted(mount.View, View); if (mount.View.Due) mount.Refresh(); }
        }

        // The pair is put back before the fade after an automatic save begins; in its first frame both views are refreshed (their ground marks come back), the rider's first.
        private static Unit[] Arrive(bool riderEndsLast)
        {
            var rider = new Unit(); var mount = new Unit(); rider.Mount(mount);
            rider.Look.Fade(1f); mount.Look.Fade(1f); rider.Look.Update(); mount.Look.Update(); rider.Refresh(); mount.Refresh();
            foreach (var value in new[] { .6f, .2f }) { rider.Look.Fade(value); mount.Look.Fade(value); rider.Look.Update(); mount.Look.Update(); }
            rider.Look.Fade(null); mount.Look.Fade(null);
            if (riderEndsLast) { mount.Look.Update(); rider.Look.Update(); } else { rider.Look.Update(); mount.Look.Update(); }
            return new[] { rider, mount };
        }

        private static int Main()
        {
            Repaired = false; var old = Arrive(false); Check(!old[0].Painted && old[1].Painted, "without the repair the rider stays dissolved after an arrival, and the mount does not");
            old = Arrive(true); var first = old[0].Painted; old[1].Refresh(); Check(first && !old[0].Painted, "without the repair a rider who came back vanishes at the mount's next refresh");
            Repaired = true; var now = Arrive(false); Check(now[0].Painted && now[1].Painted, "with the repair both are painted after an arrival");
            now = Arrive(true); now[1].Refresh(); now[1].Refresh(); Check(now[0].Painted, "with the repair a mount's later refreshes leave the rider painted");
            Check(now[1].Look.Held == 1 && now[0].Look.Held == 1, "each view holds its own one material");

            // The mount alone fades: a rider on it is not faded with it.
            now[1].Look.Fade(.8f); now[1].Look.Update(); Check(now[0].Painted && !now[1].Painted, "the mount's own fade leaves the rider alone"); now[1].Look.Fade(null); now[1].Look.Update();
            // The rider's own fade is the rider's: nothing of the repair forces a rider to be seen.
            now[0].Look.Fade(.8f); now[0].Look.Update(); now[1].Refresh(); Check(!now[0].Painted, "a rider who really fades is not made visible"); now[0].Look.Fade(null); now[0].Look.Update(); Check(now[0].Painted, "and is painted when that ends");
            Check(now[1].View.Renderers.Count == 1 && now[1].View.Clicks == 1 && MountViewParts.Strays(now[1].View) == 0, "the mount lists its own renderer and collider only");
            now[1].Blood.MyRenderers = now[1].View.GetComponentsInChildren<Renderer>(true); MountViewParts.Bleeds(now[1].Blood); Check(now[1].Blood.MyRenderers.Length == 1, "the mount's blood stays off the rider");

            // A hidden mount hides what it lists; the rider is set back to their own state, shown or hidden.
            foreach (var seen in new[] { true, false }) { now[0].View.SetVisible(seen, true); now[1].View.IsVisible = false; now[1].Refresh(); Check(now[0].Body.enabled == seen && !now[1].Body.enabled, "a hidden mount leaves the rider " + (seen ? "shown" : "hidden, as the rider's own view says")); now[1].View.IsVisible = true; }
            // Parts of the rider that are off for a reason of their own stay off, and those that are on stay on; also when the game leaves visibility alone.
            var off = new GameObject(); var spare = new Renderer { gameObject = off, enabled = false }; off.Parts.Add(spare); off.transform.SetParent(now[0].View.transform); var click = now[0].View.GetComponentsInChildren<Collider>(true)[0];
            now[0].Refresh(); now[0].View.SetVisible(true, true); spare.enabled = false; now[1].View.IsVisible = false; now[0].View.Shown = 0; now[1].Refresh();
            Check(now[0].Body.enabled && !spare.enabled && click.enabled && now[0].View.Shown == 0, "a hidden mount leaves every single part of the rider as it was");
            now[1].View.UpdateCachedRenderersAndColliders(false); Check(now[0].Body.enabled && !spare.enabled, "and so does a listing that leaves visibility alone");
            now[1].View.IsVisible = true; now[0].Leave(now[1]);
            Check(now[1].Look.Held == 1 && MountViewParts.Strays(now[1].View) == 0 && now[0].Painted, "after the parting nothing of the rider is left with the mount");
            var other = new Unit(); var passenger = new Unit(); passenger.View.transform.SetParent(other.View.transform); other.Refresh(); Check(other.Look.Held == 2, "a view nobody rides keeps the game's own lists");

            // A look of the rider saved before the pair was known to have joined: it goes at the joining, before the mount's next refresh can write it back.
            foreach (var joined in new[] { false, true })
            {
                var late = new Unit(); var carrier = new Unit(); late.View.transform.SetParent(carrier.View.transform);
                late.Look.Fade(1f); late.Look.Update(); carrier.Look.ReinitMaterials(); late.Look.Fade(null); late.Look.Update();
                if (joined) MountViewParts.Joined(carrier.View, late.View);
                carrier.Refresh(); Check(late.Painted == joined, joined ? "a faded look saved before the joining is dropped" : "and would otherwise come back at the mount's next refresh");
            }
            // A fault stays out of the game's own work and is told once.
            var told = 0; MountViewParts.Report = text => { told++; throw new InvalidOperationException("the log is broken too"); };
            var ill = new Unit(); var bearer = new Unit(); ill.Mount(bearer); ill.Body.Broken = true; var thrown = false;
            try { MountViewParts.Gathered(bearer.Look); MountViewParts.Gathered(bearer.Look); MountViewParts.Joined(bearer.View, ill.View); } catch { thrown = true; }
            Check(!thrown && told == 1, "a fault never reaches the game and is told once");
            Console.WriteLine("MOUNT VIEW PARTS PASS=" + passed + " FAIL=" + failed); return failed == 0 && passed == 19 ? 0 : 1;
        }
    }
}
