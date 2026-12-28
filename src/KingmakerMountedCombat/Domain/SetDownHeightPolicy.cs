using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Domain
{
    // The height at which a unit is set down beside another. The game's own helper (FreePlaceSelector.GetRelaxedPosition) finds the free place on the walking
    // surface, then looks for its height from 5 km above: under a roof it finds the roof. What it found stands, unless two things agree that a lower floor is
    // the right one: the ground leads there from the other unit without a break, and the walking surface has a floor at that height.
    public static class SetDownHeightPolicy
    {
        // The ground is followed in steps of this length.
        public const float Step = 0.25f;
        // More than this from one step to the next is a break: a drop, a wall or a low ceiling. As much must the found place lie over the floor to be a roof.
        public const float Ledge = 0.75f;
        // The walking surface is a coarse net over the ground: so far may the ground itself lie from it.
        public const float SurfaceTolerance = 1.5f;

        // The height of the ground at the place, followed from the other unit's height. ground(part, height): the ground at that part of the way (0 to 1) as
        // seen from the height reached so far, or null where there is none. Null: the way has a break and says nothing.
        public static float? Follow(float beside, float away, Func<float, float, float?> ground)
        {
            var steps = Math.Max(1, (int)Math.Ceiling(away / Step)); var height = beside;
            for (var step = 0; step <= steps; step++)
            {
                var next = ground((float)step / steps, height);
                if (!next.HasValue || !(Math.Abs(next.Value - height) <= Ledge)) return null;
                height = next.Value;
            }
            return height;
        }

        public static bool IsRoof(float found, float? floor) => floor.HasValue && found - floor.Value > Ledge;

        // A walking surface that lies nearer to the found place is the top of a platform and says nothing about the ground under it.
        public static bool IsWalkedOn(float floor, float found, IEnumerable<float> surfaces) =>
            surfaces.Any(surface => Math.Abs(surface - floor) <= SurfaceTolerance && Math.Abs(surface - floor) < Math.Abs(surface - found));
    }
}
