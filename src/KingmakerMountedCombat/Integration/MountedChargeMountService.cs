using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic.Buffs;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // The mount's own part in a Mounted Charge (MountedChargeMountRules). Both numbers are read while the game calculates and are named by the
    // rider's charge effect, so the combat log shows them as it shows the rider's. Nothing is put on the mount: there is nothing to undo, to
    // save or to clean. The game's Powerful Charge asks for that effect on the striker itself, so the mount's own is counted here.
    //
    // - The strike is known by its command (MountedPairAttackCommand.OnAction). Its attack rule becomes a charge attack here, when the rule is under
    //   way and before any roll of it, so the charge's readers in the rolls see it. What decides about an attack before its rule begins, as whether a
    //   maneuver takes its place, sees an ordinary one. This applies to each blow of a Pounce.
    // - The penalty lasts as long as the rider's effect. It is applied where the game reads Armor Class for an attack and, because that
    //   penalty also counts there, in the combat maneuver defense. The character sheet's Armor Class, a plain statistic, does not show it.
    internal sealed class MountedChargeMountService : IGlobalRulebookHandler<RuleAttackWithWeapon>, IGlobalRulebookHandler<RuleCalculateAttackBonus>,
        IGlobalRulebookHandler<RuleCalculateAC>, IGlobalRulebookHandler<RuleCalculateBaseCMD>, IGlobalRulebookHandler<RuleCalculateWeaponStats>, IDisposable
    {
        private sealed class Origin { internal UnitEntityData Mount; }

        // Weak keys: neither keeps a unit or an effect alive, and neither is saved.
        private static readonly ConditionalWeakTable<Buff, Origin> origins = new ConditionalWeakTable<Buff, Origin>();
        private static readonly ConditionalWeakTable<UnitEntityData, Buff> carried = new ConditionalWeakTable<UnitEntityData, Buff>();

        private readonly IModLogger logger;
        private readonly HashSet<string> reportedFailures = new HashSet<string>(StringComparer.Ordinal);
        private bool disposed;

        internal MountedChargeMountService(IModLogger logger)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            EventBus.Subscribe(this);
        }

        internal bool Enabled { get; set; }

        // Every charge effect the game makes: the mount that carries this charge, or null for a charge without one.
        internal static void Observe(Buff buff, UnitEntityData mount)
        {
            if (!IsCharge(buff) || origins.TryGetValue(buff, out _)) return;
            origins.Add(buff, new Origin { Mount = mount });
            if (mount == null) return;
            carried.Remove(mount);
            carried.Add(mount, buff);
        }

        // The rider's effect whose charge this unit carries now, or null: no charge, over, or the unit has the game's own effect.
        internal static Buff PenaltyOf(UnitEntityData unit)
        {
            if (unit?.Descriptor == null) return null;
            if (!carried.TryGetValue(unit, out var buff) || !Lasts(buff))
            {
                var rider = MountedPatchController.RiderOf(unit);
                buff = rider == null ? null : CarriedBy(rider, unit);
                if (buff == null) return null;
                Observe(buff, unit);   // one from a save keeps its mount from now on, ridden or not, as one made here does
            }
            return MountedChargeMountRules.Armor(true, true, Own(unit) != null) == 0 ? null : buff;
        }

        private static bool IsCharge(Buff buff) => buff?.Blueprint?.AssetGuid == MountedChargeBuffSurface.RootGuid;
        private static bool Lasts(Buff buff) => buff.Active && !buff.IsDisposed;
        private static Buff Own(UnitEntityData unit) => unit.Buffs?.Enumerable.FirstOrDefault(buff => IsCharge(buff) && Lasts(buff));

        // The effect of this rider whose charge this mount carries: another one beside it, as of a charge on foot, hides it in no order.
        private static Buff CarriedBy(UnitEntityData rider, UnitEntityData mount) => rider.Buffs?.Enumerable.FirstOrDefault(buff =>
        {
            if (!IsCharge(buff) || !Lasts(buff)) return false;
            var here = origins.TryGetValue(buff, out var origin);
            return MountedChargeMountRules.Carried(here, here && ReferenceEquals(origin.Mount, mount), !here && SavedByMountedCharge(buff), true);
        });

        // MountedChargeLease gives the effect an origin of its own, which the game saves with it: the effect itself, or the Cavalier's charge.
        private static bool SavedByMountedCharge(Buff buff)
        {
            var origin = buff.Context?.ParentContext?.AssociatedBlueprint;
            return !ReferenceEquals(origin, null) &&
                (ReferenceEquals(origin, buff.Blueprint) || ReferenceEquals(origin, CavalierChallengeService.ActiveGraph?.Charge));
        }

        // A saved pair rides again: an effect of its charge belongs to this mount from now on, whether or not anything reads its defense before
        // a dismount.
        internal static void Adopt(UnitEntityData rider, UnitEntityData mount)
        {
            if (rider?.Descriptor == null || mount == null) return;
            var buff = CarriedBy(rider, mount);
            if (buff != null) Observe(buff, mount);   // one made since the load keeps the mount it has
        }

        // Native makes the rule, keeps it as the command's last one and then triggers it (UnitAttack.TriggerAttackRule). A strike that something
        // turned on another creature than the one the pair charged is an ordinary attack.
        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt)
        {
            var command = MountedPairAttackCommand.DeliveringMountCharge;
            if (command != null && Enabled && !disposed && ReferenceEquals(evt, command.LastAttackRule) && ReferenceEquals(evt.Initiator, command.Executor) &&
                ReferenceEquals(evt.Target, command.MountChargeTarget) && !evt.IsAttackOfOpportunity) evt.IsCharge = true;
        }

        public void OnEventAboutToTrigger(RuleCalculateAttackBonus evt)
        {
            var command = MountedPairAttackCommand.DeliveringMountCharge;
            if (command == null || !Enabled || disposed) return;
            try
            {
                // A roll that already holds a bonus is no reason to stop: another mod may work it out once before the roll's own body, which then does so
                // again and keeps its own. Both calculations are this roll's, each is a rule of its own, and a confirmation uses the total of the last.
                var roll = Rulebook.CurrentContext?.PreviousEvent as RuleAttackRoll;
                var attack = roll?.RuleAttackWithWeapon;
                if (attack == null || !ReferenceEquals(attack, command.LastAttackRule) || !ReferenceEquals(evt.Initiator, command.Executor) ||
                    !ReferenceEquals(evt.Target, command.MountChargeTarget) || !ReferenceEquals(attack.Target, evt.Target) || !ReferenceEquals(attack.Weapon, evt.Weapon) ||
                    !ReferenceEquals(roll.Initiator, evt.Initiator) || !ReferenceEquals(roll.Target, evt.Target) || !ReferenceEquals(roll.Weapon, evt.Weapon)) return;
                carried.TryGetValue(evt.Initiator, out var source);
                var bonus = MountedChargeMountRules.Attack(attack.IsCharge, attack.IsAttackOfOpportunity, Own(evt.Initiator) != null,
                    evt.BonusSources != null && evt.BonusSources.Any(entry => IsCharge(entry.Source as Buff)));
                if (bonus != 0) evt.AddBonus(bonus, source);
            }
            catch (Exception exception) { Report("the mount's charge attack bonus", exception); }
        }

        // PowerfulCharge.OnEventAboutToTrigger, for the mount that has the feature itself (the grown Elk): the same dice and the same share of
        // Strength at the first blow of its charge. A mount that holds the game's own effect already has them.
        public void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            var command = MountedPairAttackCommand.DeliveringMountCharge;
            if (command == null || !Enabled || disposed) return;
            try
            {
                var attack = evt.AttackWithWeapon;
                if (attack == null || !ReferenceEquals(attack, command.LastAttackRule) || !ReferenceEquals(evt.Initiator, command.Executor) ||
                    !ReferenceEquals(attack.Target, command.MountChargeTarget) ||
                    !MountedChargeMountRules.UsesPowerfulCharge(attack.IsCharge, attack.IsFirstAttack, attack.IsAttackOfOpportunity, Own(evt.Initiator) != null)) return;
                foreach (var own in PowerfulCharges(evt.Initiator))
                {
                    var before = evt.WeaponDamageDiceOverride;
                    evt.WeaponDamageDiceOverride = new DiceFormula((before ?? evt.Weapon.Damage).Rolls + own.AdditionalDiceRolls, evt.Weapon.Damage.Dice);
                    evt.AdditionalDamageBonusStatMultiplier += MountedChargeMountRules.PowerfulStrength;
                }
            }
            catch (Exception exception) { Report("the mount's Powerful Charge", exception); }
        }

        private static IEnumerable<PowerfulCharge> PowerfulCharges(UnitEntityData unit) =>
            unit.Descriptor.Progression.Features.RawFacts.Concat(unit.Buffs.RawFacts).Where(fact => fact.Active).SelectMany(fact => fact.Components).OfType<PowerfulCharge>();

        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            if (!Enabled || disposed) return;
            try { var source = PenaltyOf(evt.Target); if (source != null) evt.AddBonus(-MountedChargeMountRules.ArmorPenalty, source); }
            catch (Exception exception) { Report("the mount's charge Armor Class", exception); }
        }

        public void OnEventAboutToTrigger(RuleCalculateBaseCMD evt)
        {
            if (!Enabled || disposed) return;
            try { var source = PenaltyOf(evt.Initiator); if (source != null) evt.AddBonus(-MountedChargeMountRules.ArmorPenalty, source); }
            catch (Exception exception) { Report("the mount's charge maneuver defense", exception); }
        }

        public void OnEventDidTrigger(RuleAttackWithWeapon evt) { }
        public void OnEventDidTrigger(RuleCalculateAttackBonus evt) { }
        public void OnEventDidTrigger(RuleCalculateAC evt) { }
        public void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
        public void OnEventDidTrigger(RuleCalculateBaseCMD evt) { }

        // The rulebook would swallow it: each distinct fault once, and the roll stays the game's own.
        private void Report(string what, Exception exception)
        {
            if (reportedFailures.Add(what + ":" + exception.GetType().FullName + ":" + exception.Message)) logger.Exception("Mounted charge: " + what, exception);
        }

        public void Dispose()
        {
            if (disposed) return;
            Enabled = false;
            disposed = true;
            EventBus.Unsubscribe(this);
        }
    }
}
