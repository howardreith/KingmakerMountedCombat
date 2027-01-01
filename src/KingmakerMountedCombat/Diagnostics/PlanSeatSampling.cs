using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // When a plan looks at a seat between two observations, and from where it judges whether both legs hang on one side. No engine type, so that
    // Test-ResizedRiderPlans.ps1 runs this very code: a control ride once waited 25 seconds without one look (found by Codex, walk-fix round 9).
    internal sealed class PlanSeatSampling
    {
        // Set when a plan's injected companion has a measured back: only then is a mounted pair measured between observations.
        internal bool Armed;
        // Set by a seat observation whose mounted riders all keep an older fixed seat: such a pair is then measured in between as well.
        internal bool Fixed { get; private set; }

        // A seat observation has ended. One value for each rider it found mounted: does that seat lie on a measured back? The first look at
        // a pair starts the sampling between steps, and one that finds nobody mounted ends that of the fixed seats.
        internal void Observed(IEnumerable<bool> measuredBacks)
        {
            var seated = measuredBacks.ToArray();
            if (seated.Any(measured => measured)) Armed = true;
            Fixed = seated.Length != 0 && seated.All(measured => !measured);
            if (Fixed) Armed = true;
        }

        internal bool Samples(bool measuredBack) { return Armed && (Fixed || measuredBack); }

        // The plans that ask in every look whether coat or leather covers a boot.
        internal static bool WatchesBoots(string plan) { return plan == "small-enlarged" || plan == "dog-alert"; }

        // The Riding Dog looks about in its clip _alert and twists its back up to 26 degrees; half a second of that hid a boot (run 52913095104), and every sixth frame saw it twice.
        internal static bool EveryFrameOfAClip(string plan, string clip) { return plan == "dog-alert" && clip == "_alert"; }

        // The seat plans of the riders nobody had seated (KI11B3): a plan may ask twice within one drawn frame, as one step ends and the next begins, and such a look is no second look.
        internal static bool OncePerFrame(string plan)
        {
            return plan == "bearboar-wolf-tall" || plan == "bearboar-leopard-tall" || plan != null && plan.StartsWith("bearboar-", StringComparison.Ordinal) && plan.EndsWith("-halforc", StringComparison.Ordinal);
        }

        // The steps of those plans between a Mount order and the dismount, each of them: a rider must be there to look at from the settling on, standing, moving and fighting. A look
        // that was due there and found nobody is a fault of the watch. How deep a limb lies while the rider settles is the reader's question, not this one's.
        private static readonly string[] Mounted = { "settle", "rest", "run", "ran", "turn", "turned", "stand", "stood", "spawn-pair", "hit-pair", "own-pair", "on-pair", "stop-pair", "fought", "clear-pair" };
        internal static bool LookedAtThroughout(string plan, string step)
        {
            if (!OncePerFrame(plan) || step == null) return false;
            return plan.EndsWith("-tall", StringComparison.Ordinal) ? Array.IndexOf(Mounted, step) >= 0
                : step.StartsWith("settle-", StringComparison.Ordinal) || step.StartsWith("still-", StringComparison.Ordinal) || step.StartsWith("seat-", StringComparison.Ordinal);
        }

        // Whether the drawn rider of one look was measured whole, by the rules a single observation is held to (Assert-BarebackMesh): the merged body on its own bones, every mesh told apart by
        // its bones, no skin of either unread, and both legs drawn below the knee, a shin and a boot on each side: without points of its own a part is zero deep, which is no finding.
        // Shins and boots: the points on the left and on the right. Null if the rider was whole, else what was missing.
        internal static string Unmeasured(bool skinned, double? farthest, int byNearest, int unweighted, int unread, int lost, int[] shins, int[] boots)
        {
            if (!skinned || farthest == null || farthest > 0.02) return "the drawn body was not the merged one";
            if (byNearest != 0) return byNearest + " drawn meshes had no bone weights";
            if (unweighted + unread + lost != 0) return unweighted + " covers of a leg without bone weights, " + unread + " unread skins of the rider and " + lost + " of the mount";
            if (shins[0] < 1 || shins[1] < 1 || boots[0] < 1 || boots[1] < 1) return shins[0] + " and " + shins[1] + " points were drawn on the shins, " + boots[0] + " and " + boots[1] + " on the boots";
            int left = shins[0] + boots[0], right = shins[1] + boots[1];
            return left < 60 || right < 60 || Math.Abs(left - right) > 0.25 * Math.Max(left, right) ? left + " and " + right + " points were drawn below the knees" : null;
        }

        internal const string Measured = "measured back", Standing = "standing place", Dog = "saddle of the Riding Dog", Horse = "saddle of the Horse";

        // A measured back has always been asked itself. The older fixed seats are judged from the animal's standing place in every plan but these two,
        // whose Dog carries its saddle 8 cm aside in its idle animation (run 52587019042): there the live saddle is asked, the Horse's as well.
        internal static string LegsFrom(string plan, bool measuredBack, bool ridingDog, bool horse)
        {
            if (measuredBack) return Measured;
            if (!WatchesBoots(plan)) return Standing;
            if (ridingDog == horse) throw new InvalidOperationException("No live saddle is known for this seat");
            return ridingDog ? Dog : Horse;
        }

        // The game nears a new size ever more slowly: a hundredth is left after some seventy frames, and nothing to be seen is left of it.
        internal static bool EveryFrameOfAChange(string plan, float riderLeft, float mountLeft) { return WatchesBoots(plan) && (riderLeft > 0.01f || mountLeft > 0.01f); }

        // How far a point lies to the right of a back: its middle, its own up and forward, all in one frame (the engine's, left-handed).
        internal static float Beside(float[] point, float[] middle, float[] up, float[] forward)
        {
            var across = new[] { up[1] * forward[2] - up[2] * forward[1], up[2] * forward[0] - up[0] * forward[2], up[0] * forward[1] - up[1] * forward[0] };
            var length = (float)Math.Sqrt(across[0] * across[0] + across[1] * across[1] + across[2] * across[2]);
            if (!(length > 0.0001f)) throw new InvalidOperationException("The back has no direction");
            return ((point[0] - middle[0]) * across[0] + (point[1] - middle[1]) * across[1] + (point[2] - middle[2]) * across[2]) / length;
        }

        internal static bool OneSide(float leftKnee, float rightKnee, float leftFoot, float rightFoot) { return leftFoot * rightFoot >= 0f || leftKnee * rightKnee >= 0f; }
    }
}
