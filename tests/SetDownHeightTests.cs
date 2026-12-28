using System;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // Where a rider is set down after a ride: on the floor of the mount and not on the roof over it, and otherwise at the game's own place. The ground here is a
    // list of level or sloping floors; like the game's step, a look for it starts 2 m above the height reached so far and takes the first floor below.
    internal static class SetDownHeightTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Run("the place the game finds in the open stands, on level ground, slopes and stairs", () =>
            {
                Stands(8f, 8f, 2.5f, new[] { 8f }, part => 8f);
                // The steepest of 743 recorded dismounts: 2.19 m higher, 3.71 m away.
                Stands(13.13f, 10.94f, 3.71f, new[] { 12.9f }, part => 10.94f + 2.19f * part);
                Stands(1.38f, 3.19f, 3.14f, new[] { 1.6f }, part => 3.19f - 1.81f * part);
                Stands(9.8f, 8f, 2.5f, new[] { 9.8f }, part => 8f + 0.3f * (float)Math.Floor(part * 6f));
            });
            runner.Run("under a roof a unit is set down on the floor that leads there from the other one", () =>
            {
                Lands(-3.5f, 13.79f, -3.6f, 3.7f, new[] { -3.5f }, part => -3.6f + 0.1f * part, part => 13.79f);
                Lands(0f, 2.3f, 0f, 2f, new[] { 0.4f }, part => 0f, part => 2.3f);
                Lands(0f, 6f, 0f, 1.5f, new[] { 6f, 0f }, part => 0f, part => 6f);
            });
            runner.Run("floors over each other: a right landing is never moved to the lower one", () =>
            {
                // On a bridge; the river bed under it has a walking surface too.
                Stands(6f, 6f, 1.5f, new[] { 0f, 6f }, part => 6f, part => 0f);
                // The broken road of the last dungeon (review of 28 December 2026): the upper floor is right, a lower one lies 5.5 m under it.
                Stands(-18.78f, -20.28f, 3.71f, new[] { -23.9f, -18.41f }, part => -20.28f + 1.5f * part, part => -24.95f);
                // The same with a gap in the road: the way falls through it and says nothing.
                Stands(-18.78f, -20.28f, 3.71f, new[] { -23.9f, -18.41f }, part => part > 0.4f && part < 0.6f ? (float?)null : -20.28f + 1.5f * part, part => -24.95f);
            });
            runner.Run("without a sure floor the game's own place stands", () =>
            {
                // The ground goes on under a platform or a hill, but nobody walks there.
                Stands(3f, 0f, 2.5f, new[] { 3f }, part => 0f, part => part > 0.5f ? 3f : (float?)null);
                Stands(3f, 0f, 2.5f, new float[0], part => 0f, part => 3f);
                // A low platform entered from the side: only its top is walked on, though that lies near the ground under it.
                Stands(2.1f, 0f, 2.5f, new[] { 2.1f }, part => part > 0.95f ? 0.7f : 0f, part => part > 0.95f ? 2.1f : (float?)null);
                // No ground at all on the way.
                Stands(9f, 0f, 2.5f, new[] { 0f }, part => part > 0.5f ? (float?)null : 0f);
                // A ceiling so low that the game's own step lands on it.
                Stands(1.8f, 0f, 2.5f, new[] { 0f }, part => 0f, part => part > 0.5f ? 1.8f : (float?)null);
            });
        }

        private static float Set(float found, float beside, float away, float[] surfaces, Func<float, float?>[] floors)
        {
            var floor = SetDownHeightPolicy.Follow(beside, away, (part, height) =>
            {
                float? best = null;
                foreach (var each in floors) { var at = each(part); if (at.HasValue && at.Value <= height + 2f && (!best.HasValue || at.Value > best.Value)) best = at; }
                return best;
            });
            return SetDownHeightPolicy.IsRoof(found, floor) && SetDownHeightPolicy.IsWalkedOn(floor.Value, found, surfaces) ? floor.Value : found;
        }

        private static void Stands(float found, float beside, float away, float[] surfaces, params Func<float, float?>[] floors) =>
            TestRunner.True(Set(found, beside, away, surfaces, floors) == found, "The game's own place at " + found + " was changed.");

        private static void Lands(float expected, float found, float beside, float away, float[] surfaces, params Func<float, float?>[] floors)
        {
            var at = Set(found, beside, away, surfaces, floors);
            TestRunner.True(Math.Abs(at - expected) < 0.01f, "Set down at " + at + ", not at " + expected + ".");
        }
    }
}
