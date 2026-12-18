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
            { "KMC.Cavalier.SupremeCharge.Description", "At 20th level, when charging while mounted, the cavalier deals double weapon damage with the first melee attack against the charge target, or triple damage with a longspear. Additional dice and precision damage are not multiplied. On a critical hit, this multiplier is combined with that of the weapon. If he confirms a critical hit with this attack, the target is stunned for 1d4 rounds. A Will save reduces this to staggered for 1d4 rounds. The DC is equal to 10 + the cavalier's base attack bonus." },
            { "KMC.Cavalier.SupremeCharge.Log", "Supreme Charge: weapon damage x{0}" },
            { "KMC.Cavalier.SupremeCharge.Stunned", "Supreme Charge: {0} is stunned for {1} round(s)" },
            { "KMC.Cavalier.SupremeCharge.Staggered", "Supreme Charge: {0} is staggered for {1} round(s)" },
            { "KMC.Cavalier.SupremeCharge.Resisted", "Supreme Charge: {0} is not affected" },
        };

        internal static void Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            graph.Stunned = CavalierClassBlueprints.Require<BlueprintBuff>(byId, StunnedGuid, "stunned condition", host, graph);
            graph.Staggered = CavalierClassBlueprints.Require<BlueprintBuff>(byId, StaggeredGuid, "staggered condition", host, graph);
            graph.SupremeCharge = Capstone(graph, byId, "SupremeCharge", host);
        }

        private static BlueprintFeature Capstone(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, string key, CavalierBlueprintHost host)
        {
            var feature = host.Create<BlueprintFeature>("Cavalier" + key + "Feature");
            CavalierClassBlueprints.InitializeFeature(feature, key + ".Feature", "KMC.Cavalier." + key,
                CavalierClassBlueprints.BorrowedIcon(graph, byId, CavalierMightyBlueprints.ChargeIconGuid, key), host);
            var damage = host.Create<CavalierCapstoneCharge>("$KMC_Cavalier_" + key + "_Damage");
            damage.Log = host.Text("KMC.Cavalier." + key + ".Log");
            damage.Stunned = host.Text("KMC.Cavalier.SupremeCharge.Stunned");
            damage.Staggered = host.Text("KMC.Cavalier.SupremeCharge.Staggered");
            damage.Resisted = host.Text("KMC.Cavalier.SupremeCharge.Resisted");
            feature.ComponentsArray = new BlueprintComponent[] { damage };
            graph.Registered.Add(feature);
            return feature;
        }

        internal static bool Shape(CavalierClassGraph graph) =>
            graph.Stunned != null && graph.Staggered != null && Shape(graph, graph.SupremeCharge) &&
            graph.Progression.LevelEntries.All(entry => entry.Features.Count(item => ReferenceEquals(item, graph.SupremeCharge)) == (entry.Level == CavalierChargeRules.CapstoneLevel ? 1 : 0));

        private static bool Shape(CavalierClassGraph graph, BlueprintFeature feature) =>
            feature != null && feature.ComponentsArray.Length == 1 && feature.ComponentsArray[0] is CavalierCapstoneCharge;
    }

    // Multiplies the qualifying strike's own weapon damage by M + K - 1 before any defense. The engine multiplies exactly that chunk's
    // dice and flat bonuses by its critical modifier, so Challenge and Strength join once and precision, energy and bonus dice do not.
    // The multiplier stands only while the native rule computes: every handler of the rule, target or attacker, of the game or another
    // mod, has had its say before it, and none sees it afterwards on a hit that was not a critical.
    internal sealed class CavalierCapstoneCharge : BlueprintComponent
    {
        public LocalizedString Log, Stunned, Staggered, Resisted;

        // The rider's own active capstone, or null.
        internal static CavalierCapstoneCharge Of(UnitEntityData rider)
        {
            var graph = CavalierChallengeService.ActiveGraph;
            if (graph == null || rider?.Descriptor == null) return null;
            foreach (var feature in new[] { graph.SupremeCharge })
            {
                var fact = ReferenceEquals(feature, null) ? null : rider.Descriptor.GetFact(feature);
                if (fact != null && CavalierChargeRules.HasCapstone(rider.Descriptor.Progression.GetClassLevel(graph.Class), fact.Active))
                    return feature.ComponentsArray.OfType<CavalierCapstoneCharge>().Single();
            }
            return null;
        }

        // Prefix of RuleCalculateDamage.OnTrigger, after its about-to-trigger handlers. No event comes after all of them.
        internal static void Calculating(RuleCalculateDamage rule)
        {
            var deal = rule.ParentRule;
            var attack = deal.AttackRoll?.RuleAttackWithWeapon;
            var strike = CavalierChargeEffects.Qualifying(attack, rule.Initiator);
            var weapon = deal.DamageBundle.WeaponDamage;
            if (strike == null || strike.Calculation != null || weapon == null || !ReferenceEquals(attack.MeleeDamage, deal) || !ReferenceEquals(rule.Target, attack.Target)) return;
            var capstone = Of(rule.Initiator);
            if (ReferenceEquals(capstone, null)) return;
            strike.Calculation = rule;
            // K is the native one: the weapon's own multiplier on a confirmed critical. A target whose immunity cancels it leaves the weapon
            // without a multiplier; its immunity is also read directly, since another effect may have written one of its own since.
            var written = weapon.CriticalModifier;
            strike.Critical = written.HasValue && attack.AttackRoll.IsCriticalConfirmed && !Cancels(rule.Target, weapon) ? attack.WeaponStats.CriticalMultiplier : 1;
            if (written.HasValue && written.Value != strike.Critical)
            {
                // Another effect multiplies this weapon damage itself. Its result stands; the two are never folded together.
                CavalierChallengeService.Report("The charge multiplier was not applied: another effect set this strike's weapon damage to x" + written.Value + " (native x" + strike.Critical + ").");
                return;
            }
            strike.Multiplier = CavalierChargeRules.CombinedMultiplier(
                CavalierChargeRules.ChargeMultiplier(false, attack.Weapon.Blueprint.Category == WeaponCategory.Longspear), strike.Critical);
            weapon.CriticalModifier = strike.Multiplier;
        }

        // Postfix of the same method, before its did-trigger handlers. The game announces any hit that carries a critical modifier as a
        // critical hit, so an ordinary hit gives back the one applied here.
        internal static void Calculated(RuleCalculateDamage rule)
        {
            var strike = CavalierChargeEffects.Qualifying(rule.ParentRule.AttackRoll?.RuleAttackWithWeapon, rule.Initiator);
            if (strike == null || !ReferenceEquals(strike.Calculation, rule) || strike.Multiplier == 0) return;
            var weapon = rule.DamageBundle.WeaponDamage;
            if (weapon.CriticalModifier != strike.Multiplier)
            {
                // Another patch of the same method replaced it at the last moment: that result, and its modifier, are the other's.
                CavalierChallengeService.Report("The charge multiplier x" + strike.Multiplier + " was replaced by x" + (weapon.CriticalModifier ?? 1) + " of another effect.");
                return;
            }
            if (strike.Critical == 1) weapon.CriticalModifier = null;
            CavalierCombatLog.Post(Of(rule.Initiator).Log, strike.Multiplier);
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
            if (ReferenceEquals(text, null)) return;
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
}
