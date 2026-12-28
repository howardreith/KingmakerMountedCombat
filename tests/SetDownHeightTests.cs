using System;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // Where a rider is set down after a ride: the floor of the mount, not the roof over it, and otherwise the game's own place to the millimetre.
    internal static class SetDownHeightTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Run("the place the game finds in the open stands, on level ground and on slopes", () =>
            {
                Stands(8.0f, 8.1f, 8.0f, 2.5f, "level ground");
                // The steepest of 743 recorded dismounts: 2.19 m higher, 3.71 m away.
                Stands(13.13f, 12.9f, 10.94f, 3.71f, "a steep slope up");
                Stands(1.38f, 1.6f, 3.19f, 3.14f, "a slope down");
                Stands(9.0f, 7.8f, 8.0f, 2.5f, "ground that lies more than a metre over the coarse net");
                Stands(8.6f, null, 8.0f, 2.5f, "a place without a net under it");
            });
            runner.Run("under a roof a unit is set down on the floor of the other one", () =>
            {
                Lands(-3.5f, 13.79f, -3.5f, -3.6f, 1.2f, "the hall of the stored runs");
                Lands(0f, 3.2f, 0f, 0f, 2f, "a low stable roof");
                Lands(0f, 9f, null, 0f, 2f, "no net at the place: the other one's own height");
            });
            runner.Run("on two floors over each other the other one's floor decides, whichever the net names", () =>
            {
                // On the bridge, with the river bed below: the game's topmost ground is the bridge, and right.
                Stands(6f, 0f, 6f, 1.5f, "on a bridge while the net names the ground below");
                // Under the bridge, while the net names the bridge.
                Lands(0f, 6f, 6f, 0f, 1.5f, "under a bridge while the net names the bridge");
                Lands(4f, 8f, 4f, 4f, 2f, "on the middle one of three floors");
            });
        }

        private static void Stands(float found, float? surface, float beside, float away, string what) =>
            TestRunner.True(SetDownHeightPolicy.Correction(found, surface, beside, away) == null, "The game's own place was changed: " + what + ".");

        private static void Lands(float expected, float found, float? surface, float beside, float away, string what)
        {
            var height = SetDownHeightPolicy.Correction(found, surface, beside, away);
            TestRunner.True(height.HasValue && Math.Abs(height.Value - expected) < 0.001f, "Looked for near " + (height.HasValue ? height.Value.ToString() : "the found place") + ", not at " + expected + ": " + what + ".");
        }
    }
}
