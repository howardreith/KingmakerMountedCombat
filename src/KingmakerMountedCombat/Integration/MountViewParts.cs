using Kingmaker.View;

namespace KingmakerMountedCombat.Integration
{
    // A view keeps lists of its renderers and colliders, and makes them anew from everything below it when it is told that its parts have changed (EntityViewBase.UpdateCachedRenderersAndColliders).
    // A rider's whole view hangs below the mount's, so a mount that gets another armor or saddle while it is ridden takes its rider's parts for its own, and would go on hiding and showing them
    // after they have parted: the rider would vanish with an animal that fell into a pit. So the lists are made anew when the two part.
    internal static class MountViewParts
    {
        // Parts in the lists of this view that do not hang below it: another unit's, once the two have parted.
        internal static int Strays(UnitEntityView view)
        {
            var count = 0; if (view == null) return count;
            if (view.Renderers != null) foreach (var part in view.Renderers) if (part != null && !part.transform.IsChildOf(view.transform)) count++;
            if (view.Colliders != null) foreach (var part in view.Colliders) if (part != null && !part.transform.IsChildOf(view.transform)) count++;
            return count;
        }

        // Called when the rider's view no longer hangs below the mount's.
        internal static void Parted(UnitEntityView mount, UnitEntityView rider)
        {
            if (mount == null || rider != null && rider.transform.IsChildOf(mount.transform) || Strays(mount) == 0) return;
            mount.MarkRenderersAndCollidersAreUpdated();
            // A mount that nobody sees has hidden its rider's parts along with its own: the rider is shown or hidden again as the rider's own view has it.
            if (rider != null && !mount.IsVisible && rider.EntityData != null) rider.SetVisible(rider.IsVisible, true);
        }
    }
}
