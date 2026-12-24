using System.Collections.Generic;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // The attack of opportunity for leaving reach, when a seated rider is one of the two (MountedLeavingPolicy). Read at
    // native's own question (ShouldAttackOnDisengage 060093A2) and only ever turned from yes to no; native keeps the
    // engagement, every other condition, the reaction's cost and the attack.
    internal static class MountedLeavingAdapter
    {
        private static readonly MountedMotionRecord<UnitEntityData> places = new MountedMotionRecord<UnitEntityData>();
        private static readonly List<UnitEntityData> riders = new List<UnitEntityData>();

        internal static long RefusedCount { get; private set; }

        // After each native engagement tick, while a mounted rider is in combat: where every unit in combat stands.
        internal static void TickCompleted()
        {
            riders.Clear();
            MountedPatchController.CollectMountedRiders(riders);
            var needed = false;
            foreach (var rider in riders) needed |= rider.IsInCombat;
            riders.Clear();
            var units = needed ? Kingmaker.Game.Instance?.State?.Units : null;
            if (units == null)
            {
                if (places.Count != 0) places.Forget();
                return;
            }
            places.Begin();
            foreach (var unit in units)
            {
                if (!unit.IsInCombat) continue;
                var at = unit.Position;
                places.Note(unit, at.x, at.y, at.z);
            }
            places.End();
        }

        internal static bool Refuses(UnitEntityData attacker, UnitEntityData target, IModLogger logger)
        {
            if (attacker == null || target == null) return false;
            var attackerMount = MountedPatchController.MountOf(attacker);
            var targetMount = MountedPatchController.MountOf(target);
            if (attackerMount == null && targetMount == null) return false;
            var attackerCarried = attackerMount != null && Carried(attackerMount);
            var targetCarried = targetMount != null && Carried(targetMount);
            var targetMoved = targetMount == null && Moved(target);
            if (!MountedLeavingPolicy.Refuses(attackerMount != null, attackerCarried, targetMount != null, targetCarried, targetMoved)) return false;
            RefusedCount++;
            logger?.Info("No attack of opportunity for leaving reach: attacker=" + attacker.UniqueId + (attackerMount == null ? "" : " (seated, mount moved=" + attackerCarried + ")") +
                "; target=" + target.UniqueId + (targetMount == null ? " (moved=" + targetMoved + ")" : " (seated, mount moved=" + targetCarried + ")") + ".");
            return true;
        }

        private static bool Moved(UnitEntityData unit)
        {
            var at = unit.Position;
            return places.Moved(unit, at.x, at.y, at.z) ?? unit.HasMotionThisTick;
        }

        private static bool Carried(UnitEntityData mount)
        {
            var at = mount.Position;
            return places.Carried(mount, at.x, at.y, at.z) ?? mount.HasMotionThisTick;
        }
    }
}
