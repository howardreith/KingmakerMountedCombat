using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Kingmaker.View;
using Kingmaker.Visual;
using Kingmaker.Visual.MaterialEffects;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // A view keeps lists of its renderers, colliders and materials, and makes them anew from everything below it when it is told that its parts have changed.
    // A rider's whole view hangs below the mount's, so a mount that gets another armor or saddle while it is ridden would take its rider's parts for its own: it would hide and fade the rider with
    // itself (an animal swallowed whole, or fallen into a pit after they have parted) and bleed on them. So each time those lists are made, the rider's parts are taken out again.
    // With a material the game also saves the look it has at that moment, and writes it back later. Gathered while the rider was fading in, as after the automatic save of an arrival,
    // that look was a faded one, and the rider stayed invisible in the saddle.
    internal static class MountViewParts
    {
        private sealed class Ride { internal UnitEntityView Mount, Rider; internal bool Renewed; internal Dictionary<Component, bool> Were; }
        private static readonly List<Ride> Rides = new List<Ride>();
        private const BindingFlags Own = BindingFlags.Instance | BindingFlags.NonPublic;
        // By name and as plain lists: the mod does not refer to the engine's part for bodies.
        private static readonly FieldInfo Clicks = typeof(EntityViewBase).GetField("m_Colliders", Own);
        private static readonly Type Body = Clicks != null && Clicks.FieldType.IsGenericType ? Clicks.FieldType.GetGenericArguments()[0] : null;
        private static readonly PropertyInfo BodyOn = Body?.GetProperty("enabled");
        private static readonly FieldInfo Materials = typeof(StandardMaterialController).GetField("m_Materials", Own);
        private static readonly FieldInfo Settings = typeof(StandardMaterialController).GetField("m_MaterialSettings", Own);

        // Told once of a fault. These run inside the game's own work on a view, which must go on.
        internal static Action<string> Report;
        private static bool reported;

        private static void Fault(Exception exception)
        {
            if (reported) return;
            reported = true;
            try { Report?.Invoke("A ridden mount's view kept parts of its rider: " + exception.GetType().Name + ": " + exception.Message); } catch { }
        }

        // The rider's view hangs below the mount's from here on. A look of the rider that the mount has already saved would be written back before the next gathering, so it goes now.
        internal static void Joined(UnitEntityView mount, UnitEntityView rider)
        {
            try
            {
                Forget(mount); if (mount == null || rider == null) return;
                Rides.Add(new Ride { Mount = mount, Rider = rider });
                var look = mount.GetComponent<StandardMaterialController>(); if (look != null) Without(look, rider);
            }
            catch (Exception exception) { Fault(exception); }
        }

        private static void Forget(UnitEntityView mount) => Rides.RemoveAll(ride => ride.Mount == null || ride.Rider == null || ride.Mount == mount);

        // Whose rider still hangs below this view. Nobody rides at most moments, and then this is one look at an empty list.
        private static Ride Of(Component view)
        {
            if (Rides.Count == 0 || view == null) return null;
            foreach (var ride in Rides) if (ride.Mount != null && ride.Rider != null && ride.Mount.gameObject == view.gameObject && ride.Rider.transform.IsChildOf(ride.Mount.transform)) return ride;
            return null;
        }

        // The game is about to make those lists anew. A mount that nobody sees then hides all it has listed, its rider's parts too, so what each of them was is kept until after that.
        internal static void Listing(EntityViewBase view, bool updateVisibility)
        {
            try { var ride = Of(view); if (ride != null) Keep(view, ride, updateVisibility); } catch (Exception exception) { Fault(exception); }
        }

        private static void Keep(EntityViewBase view, Ride ride, bool updateVisibility)
        {
            ride.Were = null; if (!updateVisibility || view.IsVisible) return;
            var were = new Dictionary<Component, bool>();
            foreach (var part in ride.Rider.GetComponentsInChildren<Renderer>(true)) if (part != null) were[part] = part.enabled;
            if (BodyOn != null) foreach (var part in ride.Rider.GetComponentsInChildren(Body, true)) if (part != null) were[part] = (bool)BodyOn.GetValue(part, null);
            ride.Were = were;
        }

        // The game has made a view's lists of renderers and colliders (EntityViewBase.UpdateCachedRenderersAndColliders).
        internal static void Listed(EntityViewBase view)
        {
            try { var ride = Of(view); if (ride != null) Unlist(view, ride); } catch (Exception exception) { Fault(exception); }
        }

        // Apart from the hook, which runs for every view of the game: what follows takes memory, and is for a ridden mount only.
        private static void Unlist(EntityViewBase view, Ride ride)
        {
            ride.Renewed = true; var theirs = ride.Rider.transform;
            view.Renderers?.RemoveAll(part => part != null && part.transform.IsChildOf(theirs));
            if (Clicks?.GetValue(view) is IList clicks) for (var i = clicks.Count - 1; i >= 0; i--) if (clicks[i] is Component part && part != null && part.transform.IsChildOf(theirs)) clicks.RemoveAt(i);
            // Each part of the rider is again what it was, and nothing is shown that was not.
            var were = ride.Were; ride.Were = null;
            if (were != null) foreach (var was in were) { if (was.Key == null) continue; if (was.Key is Renderer drawn) drawn.enabled = was.Value; else BodyOn.SetValue(was.Key, was.Value, null); }
        }

        // The game has gathered the materials that fade, glow and turn to stone with a view (StandardMaterialController.ReinitMaterials).
        internal static void Gathered(StandardMaterialController view)
        {
            try { var ride = Of(view); if (ride != null) { ride.Renewed = true; Without(view, ride.Rider); } } catch (Exception exception) { Fault(exception); }
        }

        // The game gives every renderer it gathers its own copies of its materials (Renderer.materials), so none of these is the mount's as well.
        private static void Without(StandardMaterialController view, UnitEntityView rider)
        {
            var materials = Materials?.GetValue(view) as List<Material>; var settings = Settings?.GetValue(view) as IDictionary; if (materials == null) return;
            foreach (var part in rider.GetComponentsInChildren<Renderer>(true)) if (part != null) foreach (var material in part.sharedMaterials) if (material != null) { materials.Remove(material); settings?.Remove(material); }
        }

        // The game has listed what bleeds with a view (BloodyFaceController.UpdateRenderers).
        internal static void Bleeds(BloodyFaceController view)
        {
            try { var ride = Of(view); if (ride != null && view.MyRenderers != null) view.MyRenderers = Without(view.MyRenderers, ride.Rider.transform); } catch (Exception exception) { Fault(exception); }
        }

        private static Renderer[] Without(Renderer[] parts, Transform theirs) => System.Array.FindAll(parts, part => part != null && !part.transform.IsChildOf(theirs));

        // Drawn parts in the lists of this view that do not hang below it: another unit's, once the two have parted.
        internal static int Strays(UnitEntityView view)
        {
            var count = 0; if (view == null) return count;
            if (view.Renderers != null) foreach (var part in view.Renderers) if (part != null && !part.transform.IsChildOf(view.transform)) count++;
            return count;
        }

        // Called when the rider's view no longer hangs below the mount's. What the mount gathered during the ride is made anew once more, its outline too.
        internal static void Parted(UnitEntityView mount, UnitEntityView rider)
        {
            if (mount == null) { Forget(null); return; }
            if (rider != null && rider.transform.IsChildOf(mount.transform)) return;
            var renewed = Rides.Exists(ride => ride.Mount == mount && ride.Renewed); Forget(mount); var strays = Strays(mount);
            if (renewed || strays > 0) mount.MarkRenderersAndCollidersAreUpdated();
        }
    }
}
