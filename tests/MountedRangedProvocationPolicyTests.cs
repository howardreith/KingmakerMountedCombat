using System.Collections.Generic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // Mounted ranged provocation (owner report 2026-12-09). Native asks only the shooter's own EngagedBy set for the attacks of
    // opportunity a ranged roll provokes; an enemy that closed on a mounted pair threatens the mount's body and is missing from the
    // rider's set. The policy names exactly those missing units. The connected behavior (native's queue, tick, eligibility, reaction
    // spend and attack) is in the attack-path harness.
    internal static class MountedRangedProvocationPolicyTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Run("ranged provocation: only native's own ranged weapon queueing of the exact rider of a mounted pair is bridged", AppliesOnlyToTheMountedRider);
            runner.Run("ranged provocation: a unit that threatens only the mount is added once, after native's own units", AddsTheMountOnlyThreatener);
            runner.Run("ranged provocation: a unit native already asks for the rider is never added again", NeverDuplicatesANativeThreatener);
            runner.Run("ranged provocation: several mount threateners keep the mount collection's order", KeepsTheMountCollectionOrder);
            runner.Run("ranged provocation: the rider's own engagement terms filter each mount threatener", RiderTermsFilter);
            runner.Run("ranged provocation: the pair's own actors, nulls and repeats are never candidates", ExcludesPairActorsNullsAndRepeats);
            runner.Run("ranged provocation: nothing threatening the mount adds nothing", EmptyMountCollectionAddsNothing);
        }

        private sealed class Unit
        {
            internal Unit(string id) { Id = id; }

            internal string Id { get; }

            // Value-equal units must still be told apart: native collections are keyed by the unit object.
            public override bool Equals(object other) => other is Unit;

            public override int GetHashCode() => 1;
        }

        private static List<Unit> Add(IEnumerable<Unit> rider, IEnumerable<Unit> mount, Unit riderUnit, Unit mountUnit, System.Func<Unit, bool> terms = null) =>
            MountedRangedProvocationPolicy.MountOnlyThreateners(rider, mount, riderUnit, mountUnit, terms);

        private static void AppliesOnlyToTheMountedRider()
        {
            TestRunner.True(MountedRangedProvocationPolicy.Applies(true, true, true, true), "The mounted rider's native ranged queueing was not bridged.");
            TestRunner.True(!MountedRangedProvocationPolicy.Applies(false, true, true, true),
                "A unit native did not queue from a ranged weapon roll (melee, an exempt roll, a spell) was bridged.");
            TestRunner.True(!MountedRangedProvocationPolicy.Applies(true, false, true, true), "An unmounted or dismounting relationship was bridged.");
            TestRunner.True(!MountedRangedProvocationPolicy.Applies(true, true, false, true), "A unit that is not the pair's exact rider (the mount, another unit) was bridged.");
            TestRunner.True(!MountedRangedProvocationPolicy.Applies(true, true, true, false), "A pair whose mount has no combat state was bridged.");
        }

        private static void AddsTheMountOnlyThreatener()
        {
            Unit rider = new Unit("rider"), mount = new Unit("mount"), near = new Unit("near"), atBody = new Unit("at-body");
            var added = Add(new[] { near }, new[] { near, atBody }, rider, mount);
            TestRunner.Equal(1, added.Count, "The mount-only threatener count is wrong.");
            TestRunner.True(ReferenceEquals(added[0], atBody), "The unit that threatens only the mount's body was not the one added.");
        }

        private static void NeverDuplicatesANativeThreatener()
        {
            Unit rider = new Unit("rider"), mount = new Unit("mount"), both = new Unit("both");
            TestRunner.Equal(0, Add(new[] { both }, new[] { both }, rider, mount).Count,
                "A unit already in the rider's native collection was added a second time.");
        }

        private static void KeepsTheMountCollectionOrder()
        {
            Unit rider = new Unit("rider"), mount = new Unit("mount"), a = new Unit("a"), b = new Unit("b"), c = new Unit("c");
            var added = Add(new[] { b }, new[] { c, b, a }, rider, mount);
            TestRunner.True(added.Count == 2 && ReferenceEquals(added[0], c) && ReferenceEquals(added[1], a),
                "Mount-only threateners were reordered or a native threatener was kept.");
        }

        private static void RiderTermsFilter()
        {
            Unit rider = new Unit("rider"), mount = new Unit("mount"), sees = new Unit("sees"), blind = new Unit("blind");
            var asked = new List<Unit>();
            var added = Add(new Unit[0], new[] { sees, blind }, rider, mount, unit => { asked.Add(unit); return ReferenceEquals(unit, sees); });
            TestRunner.True(added.Count == 1 && ReferenceEquals(added[0], sees), "A unit that fails the rider's own engagement terms was added.");
            TestRunner.Equal(2, asked.Count, "The rider's terms were not asked once per mount-only unit.");
            var native = new Unit("native");
            asked.Clear();
            Add(new[] { native }, new[] { native }, rider, mount, unit => { asked.Add(unit); return true; });
            TestRunner.Equal(0, asked.Count, "The rider's terms were evaluated for a unit native already asks.");
        }

        private static void ExcludesPairActorsNullsAndRepeats()
        {
            Unit rider = new Unit("rider"), mount = new Unit("mount"), enemy = new Unit("enemy");
            var added = Add(null, new[] { rider, mount, null, enemy, enemy }, rider, mount);
            TestRunner.True(added.Count == 1 && ReferenceEquals(added[0], enemy), "A pair actor, a null or a repeated unit became a candidate.");
            TestRunner.Equal(0, Add(null, new[] { enemy }, null, mount).Count, "Candidates were produced without a rider.");
        }

        private static void EmptyMountCollectionAddsNothing()
        {
            Unit rider = new Unit("rider"), mount = new Unit("mount"), near = new Unit("near");
            TestRunner.Equal(0, Add(new[] { near }, new Unit[0], rider, mount).Count, "An empty mount collection added a unit.");
            TestRunner.Equal(0, Add(new[] { near }, null, rider, mount).Count, "A missing mount collection added a unit.");
        }
    }
}
