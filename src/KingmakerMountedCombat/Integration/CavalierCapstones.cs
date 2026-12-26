using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Enums.Damage;
using Kingmaker.Localization;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.FactLogic;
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
            { "KMC.Cavalier.SupremeCharge.Description", "At 20th level, when the cavalier charges while mounted, his first melee attack against the target of the charge deals double weapon damage, or triple weapon damage with a longspear. Extra damage dice and precision damage are not multiplied. On a critical hit, the weapon's critical multiplier increases by 1 instead, or by 2 with a longspear.\nIf this attack is a confirmed critical hit, the target is stunned for 1d4 rounds. A successful Will save (DC 10 + the cavalier's base attack bonus) reduces this to staggered for 1d4 rounds.\nThe longspear takes the place of the lance, which this game does not have." },
            { "KMC.Cavalier.SupremeCharge.Log", "Supreme Charge: weapon damage x{0}" },
            { "KMC.Cavalier.TransfixingCharge.Name", "Transfixing Charge" },
            { "KMC.Cavalier.TransfixingCharge.Description", "At 20th level, when the gendarme charges while mounted, his first melee attack against the target of the charge deals triple weapon damage, or quadruple weapon damage with a longspear. Extra damage dice and precision damage are not multiplied. On a critical hit, the weapon's critical multiplier increases by 2 instead, or by 3 with a longspear, and he rolls the weapon's damage dice one additional time. Nothing is added to this roll, and it is not multiplied.\nThe longspear takes the place of the lance, which this game does not have." },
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
            damage.Transfixing = transfixing;
            damage.Log = host.Text("KMC.Cavalier." + key + ".Log");
            damage.Stunned = host.Text("KMC.Cavalier.SupremeCharge.Stunned");
            damage.Staggered = host.Text("KMC.Cavalier.SupremeCharge.Staggered");
            damage.Resisted = host.Text("KMC.Cavalier.SupremeCharge.Resisted");
            feature.ComponentsArray = transfixing ? new BlueprintComponent[] { damage, host.Create<CavalierTransfixingDice>("$KMC_Cavalier_" + key + "_Dice") } : new BlueprintComponent[] { damage };
            graph.Registered.Add(feature);
            return feature;
        }

        internal static bool Shape(CavalierClassGraph graph) =>
            graph.Stunned != null && graph.Staggered != null && Shape(graph.SupremeCharge, false) && Shape(graph.TransfixingCharge, true) &&
            graph.Progression.LevelEntries.All(entry => entry.Features.Count(item => ReferenceEquals(item, graph.SupremeCharge)) == (entry.Level == CavalierChargeRules.CapstoneLevel ? 1 : 0));

        private static bool Shape(BlueprintFeature feature, bool transfixing) =>
            feature != null && feature.ComponentsArray.Length == (transfixing ? 2 : 1) && feature.ComponentsArray[0] is CavalierCapstoneCharge damage && damage.Transfixing == transfixing &&
            (!transfixing || feature.ComponentsArray[1] is CavalierTransfixingDice);
    }

    // Multiplies the qualifying strike's own weapon damage by M + K - 1 before any defense. The engine multiplies exactly that chunk's
    // dice and flat bonuses by its critical modifier, so Challenge and Strength join once and precision, energy and bonus dice do not.
    // The multiplier stands only while the native rule computes: every handler of the rule, target or attacker, of the game or another
    // mod, has had its say before it, and none sees it afterwards on a hit that was not a critical.
    internal sealed class CavalierCapstoneCharge : BlueprintComponent
    {
        public bool Transfixing;
        public LocalizedString Log, Stunned, Staggered, Resisted;

        // The rider's own active capstone, or null.
        internal static CavalierCapstoneCharge Of(UnitEntityData rider)
        {
            var graph = CavalierChallengeService.ActiveGraph;
            if (graph == null || rider?.Descriptor == null) return null;
            foreach (var feature in new[] { graph.SupremeCharge, graph.TransfixingCharge })
            {
                var fact = ReferenceEquals(feature, null) ? null : rider.Descriptor.GetFact(feature);
                if (fact != null && CavalierChargeRules.HasCapstone(rider.Descriptor.Progression.GetClassLevel(graph.Class), fact.Active))
                    return feature.ComponentsArray.OfType<CavalierCapstoneCharge>().Single();
            }
            return null;
        }

        // Immediately before the native rule computes its values. Returns the strike whose multiplier now stands, if any.
        internal static CavalierQualifyingStrike Calculating(RuleCalculateDamage rule)
        {
            var deal = rule.ParentRule;
            var attack = deal.AttackRoll?.RuleAttackWithWeapon;
            var strike = CavalierChargeEffects.Qualifying(attack, rule.Initiator);
            var weapon = deal.DamageBundle.WeaponDamage;
            if (strike == null || strike.Calculation != null || weapon == null || !ReferenceEquals(attack.MeleeDamage, deal) || !ReferenceEquals(rule.Target, attack.Target)) return null;
            var capstone = Of(rule.Initiator);
            if (ReferenceEquals(capstone, null)) return null;
            strike.Calculation = rule;
            // K is the native one: the weapon's own multiplier on a confirmed critical. A target whose immunity cancels it leaves the weapon
            // without a multiplier; its immunity is also read directly, since another effect may have written one of its own since.
            var written = weapon.CriticalModifier;
            // A critical the target's immunity cancelled takes its extra dice with it, below.
            strike.Critical = written.HasValue && attack.AttackRoll.IsCriticalConfirmed && !Cancels(rule.Target, weapon) ? attack.WeaponStats.CriticalMultiplier : 1;
            if (strike.ExtraDice != null)
            {
                if (strike.Critical == 1) CavalierTransfixingDice.Withdraw(deal.DamageBundle, strike.ExtraDice);
                // Equipment may still enhance the weapon damage while the rule's own handlers run (an Amulet of Mighty Fists does).
                else CavalierTransfixingDice.Match(strike.ExtraDice, weapon);
            }
            if (written.HasValue && written.Value != strike.Critical)
            {
                // Another effect multiplies this weapon damage itself. Its result stands; the two are never folded together.
                CavalierChallengeService.Report("The charge multiplier was not applied: another effect set this strike's weapon damage to x" + written.Value + " (native x" + strike.Critical + ").");
                return null;
            }
            strike.Multiplier = CavalierChargeRules.CombinedMultiplier(
                CavalierChargeRules.ChargeMultiplier(capstone.Transfixing, attack.Weapon.Blueprint.Category == WeaponCategory.Longspear), strike.Critical);
            weapon.CriticalModifier = strike.Multiplier;
            return strike;
        }

        // Immediately after it, also when it failed. The game announces any hit that carries a critical modifier as a critical hit, so an
        // ordinary hit gives back the one applied here; a critical keeps it, since the game's log prints it beside the total.
        internal static void Calculated(RuleCalculateDamage rule, CavalierQualifyingStrike strike, bool done)
        {
            var weapon = rule.DamageBundle.WeaponDamage;
            if (weapon.CriticalModifier != strike.Multiplier)
            {
                CavalierChallengeService.Report("The charge multiplier x" + strike.Multiplier + " was replaced by x" + (weapon.CriticalModifier ?? 1) + " of another effect.");
                return;
            }
            if (strike.Critical == 1) weapon.CriticalModifier = null;
            else if (!done) weapon.CriticalModifier = strike.Critical;
            if (done) CavalierCombatLog.Post(Of(rule.Initiator).Log, strike.Multiplier);
        }

        private static bool Cancels(UnitEntityData target, BaseDamage weapon) =>
            CavalierChargeEffects.Active<AddImmunityToCriticalHits>(target).Any() ||
            (weapon.Reality & DamageRealityType.Ghost) == 0 && CavalierChargeEffects.Active<GhostCriticalAndPrecisionImmunity>(target).Any();

        // Supreme Charge on a critical hit the target was not immune to: one Will save and one duration. The save carries the stun
        // descriptor, so bonuses against stunning apply; the staggered result does not, so immunity to stunning never prevents it.
        internal static void ResolveCritical(UnitEntityData rider, CavalierQualifyingStrike strike, UnitEntityData target)
        {
            var graph = CavalierChallengeService.ActiveGraph;
            var text = strike.Critical > 1 ? Of(rider) : null;
            if (ReferenceEquals(text, null) || text.Transfixing) return;
            MechanicsContext Context() => new MechanicsContext(rider, rider.Descriptor, graph.SupremeCharge);
            var resisting = Context();
            resisting.AddSpellDescriptor(SpellDescriptor.Stun);
            var save = Rulebook.Trigger(new RuleSavingThrow(target, SavingThrowType.Will, CavalierChargeRules.SupremeDifficultyClass(rider.Stats.BaseAttackBonus.ModifiedValue)) { Reason = resisting });
            int rounds = Rulebook.Trigger(new RuleRollDice(rider, new DiceFormula(1, DiceType.D4)) { Reason = Context() }).Result;
            var buff = target.Descriptor.AddBuff(save.IsPassed ? graph.Staggered : graph.Stunned, Context(), rounds.Rounds().Seconds);
            // The game reports the save and an immunity, not a condition that took hold; a target can also be immune to the condition alone.
            if (buff != null && target.Descriptor.State.HasCondition(save.IsPassed ? UnitCondition.Staggered : UnitCondition.Stunned))
                CavalierCombatLog.Post(save.IsPassed ? text.Staggered : text.Stunned, target.CharacterName, rounds);
            else CavalierCombatLog.Post(text.Resisted, target.CharacterName);
        }
    }

    // Transfixing Charge's one extra roll of the weapon's own dice on a confirmed critical. A global handler of the calculation runs after
    // everything that prepared the damage, in whatever order, and before the target's own handlers: the copy takes what the weapon damage
    // has become (magic, material, alignment, ghost touch) and then meets every defense with it.
    internal sealed class CavalierTransfixingDice : OwnedGameLogicComponent<UnitDescriptor>, IGlobalRulebookHandler<RuleCalculateDamage>
    {
        public void OnEventAboutToTrigger(RuleCalculateDamage evt)
        {
            if (!ReferenceEquals(evt.Initiator, Owner.Unit) || CavalierPatchPolicy.Lost(CavalierPatchPolicy.ChargeDamage)) return;
            var deal = evt.ParentRule;
            var attack = deal.AttackRoll?.RuleAttackWithWeapon;
            var strike = CavalierChargeEffects.Qualifying(attack, Owner.Unit);
            var weapon = deal.DamageBundle.WeaponDamage;
            if (strike == null || strike.ExtraDice != null || weapon == null || !deal.AttackRoll.IsCriticalConfirmed || !ReferenceEquals(attack.MeleeDamage, deal) ||
                !ReferenceEquals(evt.Target, attack.Target) || !(CavalierCapstoneCharge.Of(Owner.Unit) is CavalierCapstoneCharge capstone) || !capstone.Transfixing) return;
            var dice = weapon.CreateDescription();
            dice.Bonus = 0;
            var extra = dice.CreateDamage();
            extra.Maximized = weapon.Maximized;
            Match(extra, weapon);
            strike.ExtraDice = extra;
            deal.DamageBundle.Add(extra);
        }

        // What decides which reductions the weapon damage overcomes. The target's own marks on the copy (immune, halved) stay.
        internal static void Match(BaseDamage extra, BaseDamage weapon)
        {
            extra.AddAlignment(weapon.AlignmentsMask);
            extra.Reality |= weapon.Reality;
            extra.IgnoreReduction = weapon.IgnoreReduction;
            if (!(extra is PhysicalDamage copy) || !(weapon is PhysicalDamage struck)) return;
            copy.AddMaterial(struck.MaterialsMask);
            copy.Form = struck.Form;
            copy.Enchantment = struck.Enchantment;
            copy.EnchantmentTotal = struck.EnchantmentTotal;
        }

        internal static void Withdraw(DamageBundle bundle, BaseDamage extra) => bundle.Remove(chunk => ReferenceEquals(chunk, extra));

        public void OnEventDidTrigger(RuleCalculateDamage evt) { }
    }
}
