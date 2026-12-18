using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 04B and 04C: the level 20 capstones. Both act on the one qualifying mounted charge strike only.
    internal static class CavalierCapstoneBlueprints
    {
        internal const string StunnedGuid = "09d39b38bb7c6014394b6daced9bacd3";
        internal const string StaggeredGuid = "df3950af5a783bd4d91ab73eb8fa0fd3";

        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.SupremeCharge.Name", "Supreme Charge" },
            { "KMC.Cavalier.SupremeCharge.Description", "At 20th level, when charging while mounted, the cavalier deals double weapon damage with the first melee attack against the charge target, or triple damage with a longspear. Additional dice and precision damage are not multiplied. On a critical hit, this multiplier is combined with that of the weapon. If he confirms a critical hit with this attack, the target is stunned for 1d4 rounds. A Will save reduces this to staggered for 1d4 rounds. The DC is equal to 10 + the cavalier's base attack bonus." },
            { "KMC.Cavalier.SupremeCharge.Log", "Supreme Charge: weapon damage x{0}" },
            { "KMC.Cavalier.TransfixingCharge.Name", "Transfixing Charge" },
            { "KMC.Cavalier.TransfixingCharge.Description", "At 20th level, when charging while mounted, the gendarme deals triple weapon damage with the first melee attack against the charge target, or quadruple damage with a longspear. Additional dice and precision damage are not multiplied. On a critical hit, this multiplier is combined with that of the weapon, and the gendarme rolls the weapon's damage dice one more time. This extra roll adds no bonuses and is not multiplied." },
            { "KMC.Cavalier.TransfixingCharge.Log", "Transfixing Charge: weapon damage x{0}" },
            { "KMC.Cavalier.SupremeCharge.Stunned", "Supreme Charge: {0} is stunned for {1} round(s)" },
            { "KMC.Cavalier.SupremeCharge.Staggered", "Supreme Charge: {0} is staggered for {1} round(s)" },
            { "KMC.Cavalier.SupremeCharge.Resisted", "Supreme Charge: {0} is not affected" },
        };

        internal static void Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            graph.Stunned = CavalierClassBlueprints.Require<BlueprintBuff>(byId, StunnedGuid, "stunned condition", host, graph);
            graph.Staggered = CavalierClassBlueprints.Require<BlueprintBuff>(byId, StaggeredGuid, "staggered condition", host, graph);
            graph.SupremeCharge = Capstone(graph, byId, "SupremeCharge", false, host);
            graph.TransfixingCharge = Capstone(graph, byId, "TransfixingCharge", true, host);
        }

        private static BlueprintFeature Capstone(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, string key, bool transfixing, CavalierBlueprintHost host)
        {
            var feature = host.Create<BlueprintFeature>("Cavalier" + key + "Feature");
            CavalierClassBlueprints.InitializeFeature(feature, key + ".Feature", "KMC.Cavalier." + key,
                CavalierClassBlueprints.BorrowedIcon(graph, byId, CavalierMightyBlueprints.ChargeIconGuid, key), host);
            var damage = host.Create<CavalierCapstoneCharge>("$KMC_Cavalier_" + key + "_Damage");
            damage.CavalierClass = graph.Class;
            damage.Transfixing = transfixing;
            damage.Log = host.Text("KMC.Cavalier." + key + ".Log");
            damage.Stunned = host.Text("KMC.Cavalier.SupremeCharge.Stunned");
            damage.Staggered = host.Text("KMC.Cavalier.SupremeCharge.Staggered");
            damage.Resisted = host.Text("KMC.Cavalier.SupremeCharge.Resisted");
            feature.ComponentsArray = new BlueprintComponent[] { damage };
            graph.Registered.Add(feature);
            return feature;
        }

        internal static bool Shape(CavalierClassGraph graph) =>
            graph.Stunned != null && graph.Staggered != null && Shape(graph, graph.SupremeCharge, false) && Shape(graph, graph.TransfixingCharge, true) &&
            graph.Progression.LevelEntries.All(entry => entry.Features.Count(item => ReferenceEquals(item, graph.SupremeCharge)) == (entry.Level == CavalierChargeRules.CapstoneLevel ? 1 : 0));

        private static bool Shape(CavalierClassGraph graph, BlueprintFeature feature, bool transfixing) =>
            feature != null && feature.ComponentsArray.Length == 1 && feature.ComponentsArray[0] is CavalierCapstoneCharge damage && ReferenceEquals(damage.CavalierClass, graph.Class) && damage.Transfixing == transfixing;
    }

    // Multiplies the qualifying strike's own weapon damage by M + K - 1 before any defense. The engine multiplies exactly that chunk's
    // dice and flat bonuses by its critical modifier, so Challenge and Strength join once and precision, energy and bonus dice do not.
    // Native rule order is target, then initiator: critical immunity has already cleared K when this reads it.
    internal sealed class CavalierCapstoneCharge : RuleInitiatorLogicComponent<RuleCalculateDamage>, IInitiatorRulebookHandler<RulePrepareDamage>
    {
        public BlueprintCharacterClass CavalierClass;
        public bool Transfixing;
        public LocalizedString Log, Stunned, Staggered, Resisted;

        // The qualifying strike's own weapon damage, or null for any other damage.
        private CavalierQualifyingStrike Strike(RuleDealDamage deal)
        {
            var attack = deal.AttackRoll?.RuleAttackWithWeapon;
            var strike = CavalierChargeEffects.Qualifying(attack, Owner.Unit);
            return strike != null && deal.DamageBundle.WeaponDamage != null && ReferenceEquals(attack.MeleeDamage, deal) && ReferenceEquals(deal.Target, attack.Target) &&
                CavalierChargeRules.HasCapstone(Owner.Progression.GetClassLevel(CavalierClass), true) ? strike : null;
        }

        // Transfixing Charge's extra dice join while the damage is prepared, so every defense of the target meets them as weapon damage.
        public void OnEventAboutToTrigger(RulePrepareDamage evt)
        {
            var deal = evt.ParentRule;
            var strike = Transfixing && deal.AttackRoll?.IsCriticalConfirmed == true ? Strike(deal) : null;
            if (strike == null || strike.ExtraDice != null) return;
            var dice = deal.DamageBundle.WeaponDamage.CreateDescription();
            dice.Bonus = 0;
            strike.ExtraDice = dice.CreateDamage();
            deal.DamageBundle.Add(strike.ExtraDice);
        }

        // Once every handler has prepared the weapon chunk (magic, material, alignment, ghost touch, in whatever order they were added) and
        // before any defense reads the bundle, the extra dice take what it became.
        public void OnEventDidTrigger(RulePrepareDamage evt)
        {
            var extra = Strike(evt.ParentRule)?.ExtraDice;
            if (extra == null) return;
            var weapon = evt.DamageBundle.WeaponDamage;
            extra.AddAlignment(weapon.AlignmentsMask);
            extra.Reality = weapon.Reality;
            extra.Maximized = weapon.Maximized;
            extra.IgnoreReduction = weapon.IgnoreReduction;
            if (!(extra is PhysicalDamage dice) || !(weapon is PhysicalDamage struck)) return;
            dice.AddMaterial(struck.MaterialsMask);
            dice.Form = struck.Form;
            dice.Enchantment = struck.Enchantment;
            dice.EnchantmentTotal = struck.EnchantmentTotal;
        }

        public override void OnEventAboutToTrigger(RuleCalculateDamage evt)
        {
            var strike = Strike(evt.ParentRule);
            if (strike == null || strike.Calculation != null) return;
            var attack = evt.ParentRule.AttackRoll.RuleAttackWithWeapon;
            var weapon = evt.DamageBundle.WeaponDamage;
            // K is the native one: the weapon's own multiplier on a confirmed critical, unless the target's immunity cleared it.
            var confirmed = attack.AttackRoll.IsCriticalConfirmed ? attack.WeaponStats.CriticalMultiplier : 1;
            var written = weapon.CriticalModifier;
            strike.Critical = written.HasValue ? confirmed : 1;
            // A critical the target's immunity cancelled takes its extra dice with it.
            if (strike.ExtraDice != null && strike.Critical == 1) evt.DamageBundle.Remove(chunk => ReferenceEquals(chunk, strike.ExtraDice));
            if (written.HasValue && written.Value != confirmed)
            {
                // Another effect multiplies this weapon damage itself. Its result stands; the two are never folded together.
                CavalierChallengeService.Report("The charge multiplier was not applied: another effect set this strike's weapon damage to x" + written.Value + " (native x" + confirmed + ").");
                return;
            }
            strike.Calculation = evt;
            weapon.CriticalModifier = CavalierChargeRules.CombinedMultiplier(
                CavalierChargeRules.ChargeMultiplier(Transfixing, attack.Weapon.Blueprint.Category == WeaponCategory.Longspear), strike.Critical);
        }

        public override void OnEventDidTrigger(RuleCalculateDamage evt)
        {
            var strike = CavalierChargeEffects.Qualifying(evt.ParentRule.AttackRoll?.RuleAttackWithWeapon, Owner.Unit);
            if (strike == null || !ReferenceEquals(strike.Calculation, evt)) return;
            var weapon = evt.DamageBundle.WeaponDamage;
            var multiplier = weapon.CriticalModifier ?? 1;
            // The game announces any hit that still carries a critical modifier as a critical hit.
            if (strike.Critical == 1) weapon.CriticalModifier = null;
            CavalierCombatLog.Post(Log, multiplier);
        }

        // The rider's own active Supreme Charge, or null.
        internal static Fact Source(UnitEntityData rider)
        {
            var graph = CavalierChallengeService.ActiveGraph;
            var feature = graph == null || ReferenceEquals(graph.SupremeCharge, null) ? null : rider?.Descriptor?.GetFact(graph.SupremeCharge);
            return feature != null && CavalierChargeRules.HasCapstone(rider.Descriptor.Progression.GetClassLevel(graph.Class), feature.Active) ? feature : null;
        }

        // Supreme Charge on a critical hit the target was not immune to: one Will save and one duration. The save carries the stun
        // descriptor, so bonuses against stunning apply; the staggered result does not, so immunity to stunning never prevents it.
        internal static void ResolveCritical(UnitEntityData rider, CavalierQualifyingStrike strike, UnitEntityData target)
        {
            var graph = CavalierChallengeService.ActiveGraph;
            if (strike.Critical <= 1 || Source(rider) == null) return;
            MechanicsContext Context() => new MechanicsContext(rider, rider.Descriptor, graph.SupremeCharge);
            var resisting = Context();
            resisting.AddSpellDescriptor(SpellDescriptor.Stun);
            var save = Rulebook.Trigger(new RuleSavingThrow(target, SavingThrowType.Will, CavalierChargeRules.SupremeDifficultyClass(rider.Stats.BaseAttackBonus.ModifiedValue)) { Reason = resisting });
            int rounds = Rulebook.Trigger(new RuleRollDice(rider, new DiceFormula(1, DiceType.D4)) { Reason = Context() }).Result;
            var buff = target.Descriptor.AddBuff(save.IsPassed ? graph.Staggered : graph.Stunned, Context(), rounds.Rounds().Seconds);
            // The game reports the save and an immunity, not a condition that took hold; a target can also be immune to the condition alone.
            var text = graph.SupremeCharge.ComponentsArray.OfType<CavalierCapstoneCharge>().Single();
            if (buff != null && target.Descriptor.State.HasCondition(save.IsPassed ? UnitCondition.Staggered : UnitCondition.Stunned))
                CavalierCombatLog.Post(save.IsPassed ? text.Staggered : text.Stunned, target.CharacterName, rounds);
            else CavalierCombatLog.Post(text.Resisted, target.CharacterName);
        }
    }
}
