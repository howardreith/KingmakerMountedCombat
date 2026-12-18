using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Controllers.Combat;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 06A: Order of the Shroud. Four passive features that read the rider's own live Challenge mark when a rule runs;
    // nothing is added to the mark, its target or any buff, so each effect ends with the mark.
    internal static class CavalierShroudBlueprints
    {
        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.Shroud.Challenge.Name", "Challenge: Order of the Shroud" },
            { "KMC.Cavalier.Shroud.Challenge.Description", "Whenever an order of the shroud cavalier issues a challenge against an undead creature, he receives a +1 morale bonus on attack rolls against the target of his challenge for up to 1 minute, as long as the challenge lasts. This bonus increases by +1 for every four levels the cavalier possesses." },
            { "KMC.Cavalier.Shroud.Shield.Name", "Spiritual Shield" },
            { "KMC.Cavalier.Shroud.Shield.Description", "At 2nd level, the cavalier adds his Charisma bonus as a deflection bonus to his Armor Class against attacks made by an undead target of his challenge." },
            { "KMC.Cavalier.Shroud.Destroyer.Name", "Destroyer of the Undead" },
            { "KMC.Cavalier.Shroud.Destroyer.Description", "At 8th level, the cavalier's weapon attacks count as his own alignment for the purpose of overcoming the damage reduction of undead creatures. His weapon attacks against an undead target of his challenge ignore its damage reduction entirely. This does not affect energy resistance, immunities or the protection of incorporeal creatures." },
            { "KMC.Cavalier.Shroud.Stand.Name", "Stand Against Darkness" },
            { "KMC.Cavalier.Shroud.Stand.Description", "At 15th level, whenever an undead target of the cavalier's challenge hits him or an ally adjacent to him with a melee attack, the cavalier can make an attack of opportunity against that creature if he threatens it, with a +2 morale bonus on the attack roll. He also adds his Charisma bonus as a deflection bonus to his Armor Class against that creature's rolls to confirm critical hits against him. This does not stack with Spiritual Shield." }
        };

        // Native facts whose icons are borrowed: Favored Enemy (Undead), Shield of Faith, Disrupt Undead and Turn Undead.
        internal const string ChallengeIconGuid = "5941963eae3e9864d91044ba771f2cc2";
        internal const string ShieldIconGuid = "183d5bb91dea3a1489a6db6c9cb64445";
        internal const string DestroyerIconGuid = "652739779aa05504a9ad5db1db6d02ae";
        internal const string StandIconGuid = "50ad9a315d3e187478513e498b072513";

        internal static CavalierOrderContent Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            var morale = host.Create<CavalierShroudChallenge>("$KMC_Cavalier_Shroud_Morale");
            morale.Mark = graph.ChallengeMark;
            morale.CavalierClass = graph.Class;
            var destroyer = host.Create<CavalierShroudDestroyer>("$KMC_Cavalier_Shroud_Destroyer");
            destroyer.Mark = graph.ChallengeMark;
            var stand = host.Create<CavalierShroudStand>("$KMC_Cavalier_Shroud_Stand");
            stand.Mark = graph.ChallengeMark;

            BlueprintFeature Feature(string name, string key, string icon, params BlueprintComponent[] components)
            {
                var feature = host.Create<BlueprintFeature>("CavalierShroud" + name + "Feature");
                CavalierClassBlueprints.InitializeFeature(feature, key, "KMC.Cavalier.Shroud." + name, CavalierClassBlueprints.BorrowedIcon(graph, byId, icon, "Order of the Shroud: " + name), host);
                feature.ComponentsArray = components;
                graph.Registered.Add(feature);
                return feature;
            }
            return new CavalierOrderContent(Feature("Challenge", "Order.Shroud.Challenge", ChallengeIconGuid, morale),
                new BlueprintFeatureBase[] { Feature("Shield", "Order.Shroud.Ability2", ShieldIconGuid, Deflection(graph, host, false)) },
                new BlueprintFeatureBase[] { Feature("Destroyer", "Order.Shroud.Ability8", DestroyerIconGuid, destroyer) },
                new BlueprintFeatureBase[] { Feature("Stand", "Order.Shroud.Ability15", StandIconGuid, stand, Deflection(graph, host, true)) });
        }

        private static CavalierShroudDeflection Deflection(CavalierClassGraph graph, CavalierBlueprintHost host, bool confirmationOnly)
        {
            var deflection = host.Create<CavalierShroudDeflection>("$KMC_Cavalier_Shroud_Deflection");
            deflection.Mark = graph.ChallengeMark;
            deflection.ConfirmationOnly = confirmationOnly;
            return deflection;
        }

        internal static bool Shape(CavalierClassGraph graph, CavalierOrderContent content)
        {
            T[] Parts<T>(BlueprintFeatureBase[] features, int count) where T : BlueprintComponent =>
                features.Length == 1 && features[0].ComponentsArray.Length == count ? features[0].ComponentsArray.OfType<T>().ToArray() : new T[0];
            var morale = Parts<CavalierShroudChallenge>(new BlueprintFeatureBase[] { content.Challenge }, 1);
            var shield = Parts<CavalierShroudDeflection>(content.Level2, 1);
            var destroyer = Parts<CavalierShroudDestroyer>(content.Level8, 1);
            var stand = Parts<CavalierShroudStand>(content.Level15, 2);
            var confirmation = Parts<CavalierShroudDeflection>(content.Level15, 2);
            return morale.Length == 1 && shield.Length == 1 && destroyer.Length == 1 && stand.Length == 1 && confirmation.Length == 1 &&
                ReferenceEquals(morale[0].CavalierClass, graph.Class) && !shield[0].ConfirmationOnly && confirmation[0].ConfirmationOnly &&
                new[] { morale[0].Mark, shield[0].Mark, destroyer[0].Mark, stand[0].Mark, confirmation[0].Mark }.All(mark => ReferenceEquals(mark, graph.ChallengeMark));
        }
    }

    internal static class CavalierShroud
    {
        // This caster's live mark while it has the native undead type now, otherwise null.
        internal static UnitEntityData MarkedUndead(UnitDescriptor caster, BlueprintBuff mark)
        {
            var target = CavalierChallengeService.LiveMarkOf(caster.Unit, mark);
            return target != null && target.Descriptor.IsUndead ? target : null;
        }

        // The adjacency Mounted Combat uses everywhere: the native distance within both footprints plus 5 feet, inclusive. A mounted
        // rider also occupies his mount's space, so what is adjacent to the mount, and the mount itself, is adjacent to him.
        internal static bool Adjacent(UnitEntityData rider, UnitEntityData other) =>
            FromSpaceOf(rider, body => ReferenceEquals(other, body) || CombatMountDismountPolicy.IsAdjacent(body.DistanceTo(other), body.Corpulence, other.Corpulence));

        // Whether a distance test holds from the unit itself or, while it rides, from its mount.
        internal static bool FromSpaceOf(UnitEntityData rider, Func<UnitEntityData, bool> near)
        {
            var mount = MountedPatchController.MountOf(rider);
            return near(rider) || mount != null && near(mount);
        }
    }

    // Level 1: the Challenge modifier. The minute is game time from the application of the exact mark buff. A restored mark ends at
    // PostLoad and its start is not saved, so a load can never renew the minute.
    internal sealed class CavalierShroudChallenge : OwnedGameLogicComponent<UnitDescriptor>, IInitiatorRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleApplyBuff>
    {
        public BlueprintBuff Mark;
        public BlueprintCharacterClass CavalierClass;

        [NonSerialized] private Buff timed;
        [NonSerialized] private TimeSpan started;

        public void OnEventAboutToTrigger(RuleApplyBuff evt) { }

        public void OnEventDidTrigger(RuleApplyBuff evt)
        {
            if (!ReferenceEquals(evt.Blueprint, Mark) || evt.AppliedBuff == null || !ReferenceEquals(evt.Context?.MaybeCaster, Owner.Unit)) return;
            timed = evt.AppliedBuff;
            started = Game.Instance.TimeController.GameTime;
        }

        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (timed == null || !ReferenceEquals(CavalierShroud.MarkedUndead(Owner, Mark), evt.Target) ||
                !ReferenceEquals(CavalierChallengeService.Current.SourceOf(CavalierChallengeService.Id(Owner.Unit)), timed)) return;
            var bonus = CavalierShroudRules.AttackBonus(Owner.Progression.GetClassLevel(CavalierClass), true, (Game.Instance.TimeController.GameTime - started).TotalSeconds);
            if (bonus > 0) evt.AddTemporaryModifier(Owner.Stats.AdditionalAttackBonus.AddModifier(bonus, this, ModifierDescriptor.Morale));
        }

        public void OnEventDidTrigger(RuleAttackRoll evt) { }
    }

    // Level 2 against every attack of the marked undead, and level 15 against its confirmation rolls only. Both are deflection
    // modifiers on the rider's own AC for that one rule, so the engine counts the highest deflection once, whatever else gives it.
    internal sealed class CavalierShroudDeflection : RuleTargetLogicComponent<RuleCalculateAC>
    {
        public BlueprintBuff Mark;
        public bool ConfirmationOnly;

        public override void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            var bonus = CavalierShroudRules.Deflection(Owner.Stats.Charisma.Bonus, ReferenceEquals(CavalierShroud.MarkedUndead(Owner, Mark), evt.Initiator),
                ConfirmationOnly, evt.IsCritical);
            if (bonus > 0) evt.AddTemporaryModifier(Owner.Stats.AC.AddModifier(bonus, this, ModifierDescriptor.Deflection));
        }

        public override void OnEventDidTrigger(RuleCalculateAC evt) { }
    }

    // Level 8, on the physical packets of the rider's own weapon attack, after native preparation added every packet and before the
    // target's reduction is read. Energy packets keep their resistance; immunity and incorporeal halving are other packet properties.
    internal sealed class CavalierShroudDestroyer : RuleInitiatorLogicComponent<RuleCalculateDamage>
    {
        public BlueprintBuff Mark;

        public override void OnEventAboutToTrigger(RuleCalculateDamage evt)
        {
            var attack = evt.ParentRule.AttackRoll?.RuleAttackWithWeapon;
            if (attack == null || evt.DamageBundle.Weapon == null || !ReferenceEquals(attack.Weapon, evt.DamageBundle.Weapon) ||
                !ReferenceEquals(attack.Initiator, Owner.Unit) || !evt.Target.Descriptor.IsUndead) return;
            var marked = ReferenceEquals(CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark), evt.Target);
            var alignment = OwnAlignment(Owner.Alignment.Value);
            foreach (var damage in evt.DamageBundle.OfType<PhysicalDamage>())
            {
                damage.AddAlignment(alignment);
                if (marked) damage.IgnoreReduction = true;
            }
        }

        public override void OnEventDidTrigger(RuleCalculateDamage evt) { }

        // Each non-neutral part of the rider's alignment. True neutral has none, and no native reduction is overcome by neutrality.
        internal static DamageAlignment OwnAlignment(Alignment value) =>
            (value.HasComponent(AlignmentComponent.Good) ? DamageAlignment.Good : 0) | (value.HasComponent(AlignmentComponent.Evil) ? DamageAlignment.Evil : 0) |
            (value.HasComponent(AlignmentComponent.Lawful) ? DamageAlignment.Lawful : 0) | (value.HasComponent(AlignmentComponent.Chaotic) ? DamageAlignment.Chaotic : 0);
    }

    // Level 15: one native attack of opportunity per qualifying hit. UnitCombatState.AttackOfOpportunity decides legality and spends
    // the allowance, as it does for the native forced queue. It is called here, with that queue's own engagement condition, because a
    // queued pair cannot be told from another source's, and the +2 belongs to this reaction's roll only. It only starts a command.
    internal sealed class CavalierShroudStand : OwnedGameLogicComponent<UnitDescriptor>, IGlobalRulebookHandler<RuleAttackRoll>, IGlobalRulebookHandler<RuleAttackWithWeapon>
    {
        public BlueprintBuff Mark;

        private static readonly ConditionalWeakTable<UnitCommand, object> granted = new ConditionalWeakTable<UnitCommand, object>();

        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (!ReferenceEquals(evt.Initiator, Owner.Unit) || evt.RuleAttackWithWeapon?.IsAttackOfOpportunity != true) return;
            var command = Owner.Unit.Commands.Free as UnitAttackOfOpportunity;
            if (command == null || !ReferenceEquals(command.Target, evt.Target) || !granted.Remove(command)) return;
            evt.AddTemporaryModifier(Owner.Stats.AdditionalAttackBonus.AddModifier(CavalierShroudRules.StandMorale, this, ModifierDescriptor.Morale));
        }

        // A touch attack that delivers a spell has no weapon rule; a weapon attack is answered once its damage is dealt.
        public void OnEventDidTrigger(RuleAttackRoll evt)
        {
            if (evt.RuleAttackWithWeapon == null) Answer(evt);
        }

        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { }

        public void OnEventDidTrigger(RuleAttackWithWeapon evt)
        {
            if (evt.AttackRoll != null) Answer(evt.AttackRoll);
        }

        private void Answer(RuleAttackRoll roll)
        {
            var rider = Owner.Unit;
            var victim = roll.Target;
            if (!roll.IsHit || !ReferenceEquals(CavalierShroud.MarkedUndead(Owner, Mark), roll.Initiator)) return;
            var own = ReferenceEquals(victim, rider);
            if (!CavalierShroudRules.MayStand(true, true, roll.AttackType.IsMelee(), own, !own && rider.IsAlly(victim), own || CavalierShroud.Adjacent(rider, victim)) ||
                !rider.CombatState.IsEngage(roll.Initiator) || !rider.IsEngage(roll.Initiator) || !rider.CombatState.AttackOfOpportunity(roll.Initiator)) return;
            // Native Run put the command in its slot, or in the queue it had just emptied while another action cannot be interrupted.
            var command = rider.Commands.Queue.OfType<UnitAttackOfOpportunity>().LastOrDefault() ?? rider.Commands.Free as UnitAttackOfOpportunity;
            if (command != null && ReferenceEquals(command.Target, roll.Initiator)) granted.GetOrCreateValue(command);
        }
    }
}
