using System.Collections.Generic;
using Kingmaker;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // The attack of opportunity for leaving reach, when a seated rider is one of the two (MountedLeavingPolicy). Read at
    // native's own question (ShouldAttackOnDisengage 060093A2) and only ever turned from yes to no; native keeps the
    // engagement, every other condition, the reaction's cost and the attack.
    internal static class MountedLeavingAdapter
    {
        private static readonly MountedMotionRecord<UnitEntityData> places = new MountedMotionRecord<UnitEntityData>();
        private static readonly List<UnitEntityData> riders = new List<UnitEntityData>();

        private static bool ticking;

        internal static long RefusedCount { get; private set; }

        internal static void Forget()
        {
            places.Forget();
            riders.Clear();
        }

        // Before each native engagement tick. A tick that threw never completed, and what was kept before it is too old to answer.
        internal static void TickStarting()
        {
            if (ticking) Forget();
            ticking = true;
        }

        // After each native engagement tick, while a mounted rider is in combat: where every unit in combat stands.
        internal static void TickCompleted()
        {
            ticking = false;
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
                var mount = MountedPatchController.RiderOf(unit) != null;
                places.Note(unit, at.x, at.y, at.z, mount && MountedPatchController.StepsWithoutProvoking(unit),
                    mount && MountedPatchController.PushedWithoutProvoking(unit));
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
            var targetCarried = targetMount != null && CarriedProvoking(targetMount);
            var targetMoved = targetMount == null && Moved(target);
            var seatOnly = false;
            if (!MountedLeavingPolicy.Refuses(attackerMount != null, attackerCarried, targetMount != null, targetCarried, targetMoved) &&
                !(seatOnly = attackerMount != null && OnlyTheSeatLeft(attacker, target))) return false;
            RefusedCount++;
            logger?.Info("No attack of opportunity for leaving reach: attacker=" + attacker.UniqueId + (attackerMount == null ? "" : " (seated, mount moved=" + attackerCarried + ")") +
                "; target=" + target.UniqueId + (targetMount == null ? " (moved=" + targetMoved + ")" : " (seated, mount left=" + targetCarried + ")") + (seatOnly ? "; only the attacker's seat turned away from it" : "") + "; reactions left=" + attacker.CombatState.AttackOfOpportunityCount + ".");
            return true;
        }

        // The mount stands. Native's own question of reach (UnitEngagementExtension.IsReach), asked once as if the seat had not swung
        // since the last check, and once as if the target had not stepped. Where either was not seen then, native's answer stays.
        private static bool OnlyTheSeatLeft(UnitEntityData attacker, UnitEntityData target)
        {
            float x, y, z, fromX, fromY, fromZ;
            var hand = attacker.GetThreatHand();
            if (hand == null || !places.Was(attacker, out x, out y, out z) || !places.Was(target, out fromX, out fromY, out fromZ)) return false;
            Vector3 seat = attacker.Position, at = target.Position;
            return MountedLeavingPolicy.OnlyTheSeatLeft(true, attacker.IsReach(target, hand, new Vector3(at.x + seat.x - x, at.y + seat.y - y, at.z + seat.z - z)),
                !attacker.IsReach(target, hand, new Vector3(fromX, fromY, fromZ)));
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

        private static bool CarriedProvoking(UnitEntityData mount)
        {
            var at = mount.Position;
            bool stepping = MountedPatchController.StepsWithoutProvoking(mount), pushed = MountedPatchController.PushedWithoutProvoking(mount);
            return places.CarriedProvoking(mount, at.x, at.y, at.z, stepping, pushed) ?? mount.HasMotionThisTick && !stepping && !pushed;
        }
    }
}
