using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // Who left whom, when a seated rider is one of the two (owner decision 2026-12-24, on the opportunity attack a rider got
    // when its own mount turned or rode away). The tabletop rule: a creature provokes by moving out of a square its enemy
    // threatens. Native asks only whether the two are still in reach, and refuses the attack to an attacker that moved
    // (UnitCombatState.ShouldAttackOnDisengage 060093A2, HasMotionThisTick). A seated rider never has native motion, and
    // its place on the saddle swings when the mount turns on the spot, so native gave the rider a free attack on a foe
    // that stood still, and gave a foe a free attack on a rider that had only been turned.
    // A seated rider moves when, and only when, its mount moves, and what does not provoke for the mount (a five-foot step, a push that
    // does not provoke) does not for the rider either. The policy only refuses; it never grants an attack.
    public static class MountedLeavingPolicy
    {
        // attackerCarried: the mount of a seated attacker moved. targetCarried: the mount of a seated target moved in a way that
        // provokes. Both are false for anyone not seated.
        // targetMoved: a target that is not seated moved.
        public static bool Refuses(bool attackerSeated, bool attackerCarried, bool targetSeated, bool targetCarried, bool targetMoved)
        {
            if (!attackerSeated && !targetSeated) return false;
            // As native refuses it to any attacker that moved.
            if (attackerSeated && attackerCarried) return true;
            // Nobody walked out of anybody's reach.
            return targetSeated ? !targetCarried : !targetMoved;
        }

        // The mount stands and turns, and the target moves in the same moment. reachedFromOldSeat: from where the seat was at the last
        // check the target would still be in reach, so its own step did not take it out. Then it left only if it is walking away.
        public static bool OnlyTheSeatLeft(bool attackerSeated, bool reachedFromOldSeat, bool walksAway) => attackerSeated && reachedFromOldSeat && !walksAway;

        // Whether a step leads away from a place that stands still: at least a quarter of it is outward, seen from its middle. A circle
        // around the place has no outward part, and walking past has one only once the nearest point is behind.
        public static bool WalksAway(float placeX, float placeZ, float fromX, float fromZ, float toX, float toZ)
        {
            float stepX = toX - fromX, stepZ = toZ - fromZ, outX = (fromX + toX) / 2f - placeX, outZ = (fromZ + toZ) / 2f - placeZ;
            double step = System.Math.Sqrt(stepX * stepX + stepZ * stepZ), way = System.Math.Sqrt(outX * outX + outZ * outZ);
            return step > 0d && (stepX * outX + stepZ * outZ) >= 0.25d * step * way;
        }
    }

    // Where each unit stood at the last engagement check. HasMotionThisTick cannot answer this: UnitMoveController stamps
    // the previous position at the start of its tick, after UnitForceMoveController has already pushed a unit.
    public sealed class MountedMotionRecord<TUnit> where TUnit : class
    {
        private struct Place
        {
            internal float X, Y, Z;
            internal bool Moved, Provoked, Pushed;
        }

        private Dictionary<TUnit, Place> last = new Dictionary<TUnit, Place>();
        private Dictionary<TUnit, Place> next = new Dictionary<TUnit, Place>();

        public int Count => last.Count;

        // One check's places: Begin, Note for every unit, End. A unit not noted is forgotten.
        public void Begin() => next.Clear();

        // stepping: it is taking its five-foot step. pushed: a push that does not provoke is moving it.
        public void Note(TUnit unit, float x, float y, float z, bool stepping = false, bool pushed = false)
        {
            if (unit == null) return;
            Place before;
            var moved = last.TryGetValue(unit, out before) && Differs(before, x, y, z);
            next[unit] = new Place { X = x, Y = y, Z = z, Moved = moved, Pushed = pushed, Provoked = moved && !stepping && !pushed && !before.Pushed };
        }

        public void End()
        {
            var old = last;
            last = next;
            next = old;
            next.Clear();
        }

        public void Forget()
        {
            last.Clear();
            next.Clear();
        }

        // Where the unit stood at the last check; false when it was not there.
        public bool Was(TUnit unit, out float x, out float y, out float z)
        {
            var before = default(Place);
            var known = unit != null && last.TryGetValue(unit, out before);
            x = before.X; y = before.Y; z = before.Z;
            return known;
        }

        // Whether the unit moved since the last check; null when it was not there.
        public bool? Moved(TUnit unit, float x, float y, float z)
        {
            Place before;
            if (unit == null || !last.TryGetValue(unit, out before)) return null;
            return Differs(before, x, y, z);
        }

        // The same for a mount that carries a rider: the seat follows the mount one tick later, so the mount's motion up to
        // the last check still counts.
        public bool? Carried(TUnit mount, float x, float y, float z)
        {
            Place before;
            if (mount == null || !last.TryGetValue(mount, out before)) return null;
            return before.Moved || Differs(before, x, y, z);
        }

        // The same, counting only motion that provokes. Native drops a push in the tick that ends it, so a push seen at the last
        // check still covers the motion since.
        public bool? CarriedProvoking(TUnit mount, float x, float y, float z, bool stepping, bool pushed)
        {
            Place before;
            if (mount == null || !last.TryGetValue(mount, out before)) return null;
            return before.Provoked || !stepping && !pushed && !before.Pushed && Differs(before, x, y, z);
        }

        private static bool Differs(Place before, float x, float y, float z) =>
            MountedScriptZonePolicy.PositionChanged(x - before.X, y - before.Y, z - before.Z);
    }
}
