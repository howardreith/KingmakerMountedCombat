using System.Collections.Generic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // The attack of opportunity for leaving reach when a seated rider is one of the two (owner decision 2026-12-24).
    // Production code executed here: MountedLeavingPolicy and MountedMotionRecord. The adapter's few lines (who is seated,
    // where the unit or its mount stands) are restated in World.Refuses. The world is a model of one line of ground, in the
    // native order: a push (UnitForceMoveController), the movement tick, the engagement check; the seat follows its mount
    // before the next movement tick. A rider's reach is measured from the seat.
    internal static class MountedLeavingTests
    {
        public static void Register(TestRunner runner)
        {
            runner.Run("leaving reach: nobody seated is never refused, and the whole truth table of a seated attacker and target", TruthTable);
            runner.Run("leaving reach (modelled ticks): a mount that turns on the spot gives neither its rider nor a standing foe an attack", TurningOnTheSpot);
            runner.Run("leaving reach (modelled ticks): a pair that rides away from a standing foe gives its rider none and the foe its own", RidingAway);
            runner.Run("leaving reach (modelled ticks): a foe that walks away from a standing pair, or while its mount turns, still provokes the rider", FoeWalksAway);
            runner.Run("leaving reach (modelled ticks): a pushed foe counts as moved though it has no native motion", PushedFoe);
            runner.Run("leaving reach (modelled ticks): the seat's last step after the mount stopped is still the ride; one check later it is not", SeatArrivesLater);
            runner.Run("leaving reach (modelled ticks): a five-foot step and a push that does not provoke expose the rider no more than the mount, up to the seat's last step; the next ordinary step does", StepsAndPushes);
            runner.Run("leaving reach: a foe in reach of where the seat was leaves only by walking away from the animal; no other step, no circle and nobody on foot", OnlyTheSeat);
            runner.Run("leaving reach: a unit not seen at the last check is unknown, and Forget and a missed check make it so", UnknownUnits);
        }

        private sealed class Unit { internal float At; internal Unit Mount; internal float Seat; internal bool Stepping, Pushed; }

        private sealed class World
        {
            private readonly MountedMotionRecord<Unit> places = new MountedMotionRecord<Unit>();
            private readonly List<Unit> units;
            internal World(params Unit[] all) { units = new List<Unit>(all); Check(); Check(); }

            internal void Sit() { foreach (var unit in units) if (unit.Mount != null) unit.At = unit.Mount.At + unit.Seat; }
            internal void Check() { places.Begin(); foreach (var unit in units) places.Note(unit, unit.At, 0f, 0f, unit.Stepping, unit.Pushed); places.End(); }
            internal bool Refuses(Unit attacker, Unit target) => MountedLeavingPolicy.Refuses(
                attacker.Mount != null, attacker.Mount != null && places.Carried(attacker.Mount, attacker.Mount.At, 0f, 0f) == true,
                target.Mount != null, target.Mount != null && places.CarriedProvoking(target.Mount, target.Mount.At, 0f, 0f, target.Mount.Stepping, target.Mount.Pushed) == true,
                target.Mount == null && places.Moved(target, target.At, 0f, 0f) == true);
        }

        private static void Pair(out Unit mount, out Unit rider, out Unit foe, out World world)
        {
            mount = new Unit(); rider = new Unit { Mount = mount, Seat = 0.4f }; foe = new Unit { At = 1.8f };
            world = new World(rider, mount, foe); world.Sit(); world.Check(); world.Check();
        }

        private static void Refused(World world, Unit attacker, Unit target, string label) => TestRunner.True(world.Refuses(attacker, target), label + " is not refused");
        private static void Native(World world, Unit attacker, Unit target, string label) => TestRunner.True(!world.Refuses(attacker, target), label + " is refused");

        private static void TruthTable()
        {
            for (var bits = 0; bits < 32; bits++)
            {
                bool attackerSeated = (bits & 1) != 0, attackerCarried = (bits & 2) != 0, targetSeated = (bits & 4) != 0, targetCarried = (bits & 8) != 0, targetMoved = (bits & 16) != 0;
                var left = targetSeated ? targetCarried : targetMoved;
                var expected = (attackerSeated || targetSeated) && (attackerSeated && attackerCarried || !left);
                TestRunner.Equal(expected, MountedLeavingPolicy.Refuses(attackerSeated, attackerCarried, targetSeated, targetCarried, targetMoved), "facts " + bits);
            }
        }

        private static void TurningOnTheSpot()
        {
            Unit mount, rider, foe; World world; Pair(out mount, out rider, out foe, out world);
            rider.Seat = 0.05f; world.Sit();
            Refused(world, rider, foe, "rider's attack on the foe"); Refused(world, foe, rider, "foe's attack on the rider");
            world.Check();
            Refused(world, rider, foe, "rider's attack on the foe"); Refused(world, foe, rider, "foe's attack on the rider");
        }

        private static void RidingAway()
        {
            Unit mount, rider, foe; World world; Pair(out mount, out rider, out foe, out world);
            mount.At = -0.1f;
            Refused(world, rider, foe, "rider's attack on the foe"); Native(world, foe, rider, "foe's attack on the rider");
            world.Check(); world.Sit(); mount.At = -0.2f;
            Refused(world, rider, foe, "rider's attack on the foe"); Native(world, foe, rider, "foe's attack on the rider");
            // Both move at once: as native refuses it to anyone who moved.
            foe.At = 1.9f;
            Refused(world, rider, foe, "rider's attack on the foe");
        }

        private static void FoeWalksAway()
        {
            Unit mount, rider, foe; World world; Pair(out mount, out rider, out foe, out world);
            foe.At = 1.9f;
            Native(world, rider, foe, "rider's attack on the foe");
            rider.Seat = 0.05f; world.Sit();
            Native(world, rider, foe, "rider's attack on the foe");
            world.Check();
            Refused(world, rider, foe, "rider's attack on the foe");
        }

        private static void PushedFoe()
        {
            Unit mount, rider, foe; World world; Pair(out mount, out rider, out foe, out world);
            // The push is before the movement tick's stamp, so HasMotionThisTick is false at the check that follows.
            foe.At = 2.5f;
            Native(world, rider, foe, "rider's attack on the foe");
        }

        private static void SeatArrivesLater()
        {
            Unit mount, rider, foe; World world; Pair(out mount, out rider, out foe, out world);
            mount.At = -0.1f; world.Check(); world.Sit();
            Native(world, foe, rider, "foe's attack on the rider"); Refused(world, rider, foe, "rider's attack on the foe");
            world.Check();
            Refused(world, foe, rider, "foe's attack on the rider"); Refused(world, rider, foe, "rider's attack on the foe");
        }

        private static void StepsAndPushes()
        {
            foreach (var push in new[] { false, true })
            {
                Unit mount, rider, foe; World world; Pair(out mount, out rider, out foe, out world);
                var label = push ? "in a push, the foe's attack on the rider" : "in a step, the foe's attack on the rider";
                mount.Stepping = !push; mount.Pushed = push; mount.At = -0.1f;
                Refused(world, foe, rider, label);
                world.Check(); world.Sit();
                // The command or the push is over; the seat arrives now. A push's last motion is also in this tick.
                mount.Stepping = mount.Pushed = false; if (push) mount.At = -0.2f;
                Refused(world, foe, rider, label + " as the seat arrives");
                world.Check(); world.Sit();
                Refused(world, foe, rider, label + " at rest");
                mount.At -= 0.1f;
                Native(world, foe, rider, label + " in ordinary motion after it");
            }
        }

        private static void OnlyTheSeat()
        {
            for (var bits = 0; bits < 8; bits++)
                TestRunner.Equal(bits == 7, MountedLeavingPolicy.OnlyTheSeatLeft((bits & 1) != 0, (bits & 2) != 0, (bits & 4) != 0), "facts " + bits);
            // The seat of a Horse, 0.468 m ahead of its middle, and a reach of 2.829 m. The foe starts ahead and steps while the animal turns.
            // turned by 60 degrees, 15 cm within reach, 3 cm outwards: the turn had lost it already, and from the old seat it is still in reach.
            TestRunner.True(SeatOnly(60, 3.147f, 0f, 0.03f, 0f), "a small step outwards during a wide turn");
            TestRunner.True(SeatOnly(60, 3.147f, 0f, 0f, 0f), "a foe that stands");
            TestRunner.True(SeatOnly(60, 3.147f, 0f, -0.03f, 0f), "a foe that comes nearer");
            // turned by 20 degrees, 9 mm within the new seat's reach, past the animal more than away from it: it crosses that edge itself.
            TestRunner.True(!SeatOnly(20, 3.255f, 0f, 0.02f, 0.1f), "a flat step over the edge the turn had left");
            // A step that leaves the old reach too is the foe's own, however far the animal turned.
            TestRunner.True(!SeatOnly(60, 3.147f, 0f, 0.2f, 0f), "a long step outwards during a wide turn");
            TestRunner.True(!SeatOnly(0, 3.247f, 0f, 0.1f, 0f), "no turn at all");
        }

        private static bool SeatOnly(double turned, float x, float z, float stepX, float stepZ)
        {
            const float ahead = 0.468f, reach = 2.829f;
            float seatX = ahead * (float)System.Math.Cos(turned * System.Math.PI / 180), seatZ = -ahead * (float)System.Math.Sin(turned * System.Math.PI / 180);
            System.Func<float, float, float, float, bool> within = (sx, sz, px, pz) => System.Math.Sqrt((px - sx) * (px - sx) + (pz - sz) * (pz - sz)) < reach;
            TestRunner.True(within(ahead, 0f, x, z) && !within(seatX, seatZ, x + stepX, z + stepZ), "the case begins in reach and ends out of it");
            return MountedLeavingPolicy.OnlyTheSeatLeft(true, within(ahead, 0f, x + stepX, z + stepZ), !within(seatX, seatZ, x, z));
        }

        private static void UnknownUnits()
        {
            float x, y, z; var seen = new MountedMotionRecord<Unit>(); var somebody = new Unit();
            TestRunner.True(!seen.Was(somebody, out x, out y, out z) && !seen.Was(null, out x, out y, out z), "nobody seen yet");
            seen.Begin(); seen.Note(somebody, 1f, 2f, 3f); seen.End();
            TestRunner.True(seen.Was(somebody, out x, out y, out z) && x == 1f && y == 2f && z == 3f, "where it was seen");
            var places = new MountedMotionRecord<Unit>(); var one = new Unit(); var two = new Unit();
            TestRunner.True(places.Moved(one, 0f, 0f, 0f) == null, "unknown units, check 1"); TestRunner.True(places.Carried(null, 0f, 0f, 0f) == null, "unknown units, check 2");
            places.Begin(); places.Note(one, 0f, 0f, 0f); places.Note(two, 0f, 0f, 0f); places.Note(null, 0f, 0f, 0f); places.End();
            TestRunner.Equal(2, places.Count, "units kept"); TestRunner.True(places.Moved(one, 0f, 0f, 0f) == false, "unknown units, check 3"); TestRunner.True(places.Moved(one, 0f, 0f, 0.01f) == true, "unknown units, check 4");
            places.Begin(); places.Note(one, 0f, 0f, 0f); places.End();
            TestRunner.Equal(1, places.Count, "units kept"); TestRunner.True(places.Moved(two, 0f, 0f, 0f) == null, "unknown units, check 5");
            places.Forget(); TestRunner.Equal(0, places.Count, "units kept"); TestRunner.True(places.Carried(one, 0f, 0f, 0f) == null, "unknown units, check 6");
        }
    }
}
