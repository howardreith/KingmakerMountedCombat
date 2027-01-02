using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers;
using Kingmaker.Designers.EventConditionActionSystem.Actions;
using Kingmaker.Designers.Mechanics.Buffs;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.Localization;
using Kingmaker.PubSubSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UI.SettingsUI;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Mechanics.Conditions;
using Kingmaker.UnitLogic.Parts;
using Kingmaker.Utility;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 05B, Order of the Lion: a dodge bonus against the mark, Lion's Call at 2, For the King at 8 and Shield of the
    // Liege at 15. The engine owns both actions, the buffs' durations, the combat use and every typed bonus.
    internal static class CavalierLionBlueprints
    {
        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.Lion.Challenge.Name", "Challenge: Order of the Lion" },
            { "KMC.Cavalier.Lion.Challenge.Description", "The cavalier gains a +1 dodge bonus to Armor Class against attacks made by the target of his challenge. This bonus increases by 1 at 4th level and every four levels thereafter." },
            { "KMC.Cavalier.Lion.Call.Name", "Lion's Call" },
            { "KMC.Cavalier.Lion.Call.Description", "At 2nd level, as a standard action, the cavalier can rally his allies for 1 round per cavalier level. He and all allies within 60 feet gain a +1 competence bonus on attack rolls and a competence bonus equal to his Charisma modifier (minimum 0) on saving throws against fear. On saving throws against effects that would make them frightened or panicked, they roll twice and take the better result. A new call replaces the previous one." },
            { "KMC.Cavalier.Lion.Call.Duration", "1 round per cavalier level" },
            { "KMC.Cavalier.Lion.King.Name", "For the King" },
            { "KMC.Cavalier.Lion.King.Description", "At 8th level, once per combat as a swift action, the cavalier can inspire his allies for 1 round. He and all allies within 30 feet gain a competence bonus equal to his Charisma modifier (minimum 0) on attack and damage rolls." },
            { "KMC.Cavalier.Lion.King.Duration", "1 round" },
            { "KMC.Cavalier.Lion.Liege.Name", "Shield of the Liege" },
            { "KMC.Cavalier.Lion.Liege.Description", "At 15th level, while the cavalier is conscious, allies adjacent to him gain a +2 shield bonus to Armor Class. While he is riding, allies adjacent to his mount also gain it. This does not stack with other shield bonuses. The cavalier does not gain this bonus himself.\nWhile Redirect Attack is on, he uses an immediate action to redirect to himself a weapon attack made by an enemy within his reach against another creature adjacent to him." },
            { "KMC.Cavalier.Lion.Redirect.Name", "Redirect Attack" },
            { "KMC.Cavalier.Lion.Redirect.Description", "While this is on, the cavalier uses an immediate action to redirect to himself the next weapon attack that an enemy within his reach makes against another creature adjacent to him, his mount included. This happens before the attack roll. The attack is made against the cavalier's Armor Class and defenses, without his cover or concealment. Spells, combat maneuvers and attacks made as part of an ability are not redirected. It is off until you turn it on." },
            { "KMC.Cavalier.Lion.Redirect.Taken", "{0} uses Shield of the Liege and redirects the attack of {1} on {2} to himself." },
            { "KMC.Cavalier.Lion.SavingThrow", "None" },
        };

        // Native facts whose icons are borrowed: Dodge, Blessing of Courage and Life, Inspire Greatness and Shield Wall.
        internal const string ChallengeIconGuid = "97e216dbb46ae3c4faef90cf6bbe6fd5";
        internal const string CallIconGuid = "87fda237f2f0efa4db9d9c0cf0c2779f";
        internal const string KingIconGuid = "9ae0f32c72f8df84dab023d1b34641dc";
        internal const string LiegeIconGuid = "8976de442862f82488a4b138a0a89907";

        // The effects are those of Good Hope (Lion's Call) and the Glory domain's Heroism aura (For the King).
        internal const string CallFxGuid = "a5e23522eda32dc45801e32c05dc9f96";
        internal const string KingFxGuid = "ad66d8c8e4d6e314c8f2f1f41efeee64";

        private const int ResourceMaxAmountFieldToken = 0x04005FA3;

        internal static CavalierOrderContent Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            var challenge = Feature(graph, byId, host, "Challenge", "Order.Lion.Challenge", ChallengeIconGuid);
            var dodge = host.Create<CavalierLionDodge>("$KMC_Cavalier_Lion_Dodge");
            dodge.Mark = graph.ChallengeMark;
            dodge.CavalierClass = graph.Class;
            challenge.ComponentsArray = new BlueprintComponent[] { dodge };

            var call = Feature(graph, byId, host, "Call", "Order.Lion.Ability2", CallIconGuid);
            var rally = Buff(graph, host, "Call", "Order.Lion.Call.Buff", call.Icon);
            var attack = host.Create<AddStatBonus>("$KMC_Cavalier_Lion_Call_Attack");
            attack.Stat = StatType.AdditionalAttackBonus;
            attack.Descriptor = ModifierDescriptor.Competence;
            attack.Value = CavalierLionRules.CallAttackBonus;
            rally.ComponentsArray = new BlueprintComponent[] { attack, host.Create<CavalierLionCourage>("$KMC_Cavalier_Lion_Call_Courage") };
            var callAbility = Ability(graph, host, "Call", "Order.Lion.Call.Ability", call.Icon, UnitCommand.CommandType.Standard, rally, CavalierLionRules.CallRangeFeet, graph.Class);
            var roar = CavalierClassBlueprints.BorrowedFx(graph, byId, CallFxGuid, "Lion's Call");
            CavalierClassBlueprints.ShowOn(rally, CavalierClassBlueprints.BorrowedFx(graph, byId, CallFxGuid, "Lion's Call on an ally", true));
            CavalierClassBlueprints.ShowOnUse(callAbility, "$KMC_Cavalier_Lion_Call_Fx", roar, AbilitySpawnFxAnchor.Caster, host);
            callAbility.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Omni;
            callAbility.ResourceAssetIds = CavalierClassBlueprints.FxIds(roar, rally.FxOnStart);
            call.ComponentsArray = new BlueprintComponent[] { Grant(host, "Call", callAbility) };

            var king = Feature(graph, byId, host, "King", "Order.Lion.Ability8", KingIconGuid);
            var cry = Buff(graph, host, "King", "Order.Lion.King.Buff", king.Icon);
            cry.ComponentsArray = new BlueprintComponent[] { CharismaBonus(host, StatType.AdditionalAttackBonus), CharismaBonus(host, StatType.AdditionalDamage) };
            var resource = host.Create<BlueprintAbilityResource>("CavalierLionKingResource");
            resource.AssetGuid = CavalierBlueprintIds.Guid("Order.Lion.King.Resource");
            resource.ComponentsArray = new BlueprintComponent[0];
            SingleUse(resource);
            graph.Registered.Add(resource);
            var kingAbility = Ability(graph, host, "King", "Order.Lion.King.Ability", king.Icon, UnitCommand.CommandType.Swift, cry, CavalierLionRules.KingRangeFeet, null);
            CavalierClassBlueprints.ShowOn(cry, CavalierClassBlueprints.BorrowedFx(graph, byId, KingFxGuid, "For the King"));
            kingAbility.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Self;
            // The gesture plays beside the swift action, which still acts at once.
            kingAbility.HasFastAnimation = true;
            kingAbility.ResourceAssetIds = CavalierClassBlueprints.FxIds(cry.FxOnStart);
            var uses = host.Create<AbilityResourceLogic>("$KMC_Cavalier_Lion_King_Uses");
            uses.RequiredResource = resource;
            uses.IsSpendResource = true;
            uses.Amount = CavalierLionRules.KingUsesPerCombat;
            uses.ResourceCostIncreasingFacts = new List<BlueprintUnitFact>();
            kingAbility.ComponentsArray = kingAbility.ComponentsArray.Concat(new BlueprintComponent[] { uses, host.Create<AbilityCasterInCombat>("$KMC_Cavalier_Lion_King_InCombat") }).ToArray();
            var hold = host.Create<AddAbilityResources>("$KMC_Cavalier_Lion_King_Resource");
            hold.Resource = resource;
            hold.RestoreAmount = true;
            var renew = host.Create<CavalierCombatUse>("$KMC_Cavalier_Lion_King_Renew");
            renew.Resource = resource;
            king.ComponentsArray = new BlueprintComponent[] { Grant(host, "King", kingAbility), hold, renew };

            var liege = Feature(graph, byId, host, "Liege", "Order.Lion.Ability15", LiegeIconGuid);
            var shield = host.Create<CavalierLionLiege>(CavalierLionLiege.ComponentName);
            shield.Toggle = Redirect(graph, host, liege.Icon);
            shield.Taken = host.Text("KMC.Cavalier.Lion.Redirect.Taken");
            liege.ComponentsArray = new BlueprintComponent[] { shield, Grant(host, "Liege", shield.Toggle) };

            return new CavalierOrderContent(challenge, new BlueprintFeatureBase[] { call }, new BlueprintFeatureBase[] { king }, new BlueprintFeatureBase[] { liege });
        }

        // Free, immediate and off until the player turns it on, as the Danger Ward reaction; its hidden buff does nothing.
        private static BlueprintActivatableAbility Redirect(CavalierClassGraph graph, CavalierBlueprintHost host, UnityEngine.Sprite icon)
        {
            var toggle = host.Create<BlueprintActivatableAbility>("CavalierLionLiegeRedirectToggle");
            toggle.AssetGuid = CavalierBlueprintIds.Guid("Order.Lion.Liege.Toggle");
            toggle.Buff = Buff(graph, host, "Redirect", "Order.Lion.Liege.ToggleBuff", icon);
            toggle.Buff.Stacking = StackingType.Replace;
            toggle.Buff.FxOnStart = new PrefabLink();
            toggle.Buff.ResourceAssetIds = new string[0];
            toggle.Buff.ComponentsArray = new BlueprintComponent[0];
            if (!CavalierClassBlueprints.Hide(toggle.Buff)) graph.Warnings.Add("the Shield of the Liege redirect buff could not be hidden; it shows beside its toggle");
            toggle.Group = ActivatableAbilityGroup.None;
            toggle.IsOnByDefault = false;
            toggle.DeactivateImmediately = true;
            toggle.ActivationType = AbilityActivationType.Immediately;
            toggle.ResourceAssetIds = new string[0];
            toggle.ComponentsArray = new BlueprintComponent[0];
            CavalierClassBlueprints.Present(toggle, "KMC.Cavalier.Lion.Redirect", icon, host);
            graph.Registered.Add(toggle);
            return toggle;
        }

        private static BlueprintFeature Feature(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host, string kind, string key, string iconGuid)
        {
            var feature = host.Create<BlueprintFeature>("CavalierLion" + kind + "Feature");
            var text = "KMC.Cavalier.Lion." + kind;
            CavalierClassBlueprints.InitializeFeature(feature, key, text, CavalierClassBlueprints.BorrowedIcon(graph, byId, iconGuid, EnglishText[text + ".Name"]), host);
            graph.Registered.Add(feature);
            return feature;
        }

        // One buff per source: two Lions stay separate and native stacking applies the higher value.
        private static BlueprintBuff Buff(CavalierClassGraph graph, CavalierBlueprintHost host, string kind, string key, UnityEngine.Sprite icon)
        {
            var buff = host.Create<BlueprintBuff>("CavalierLion" + kind + "Buff");
            buff.AssetGuid = CavalierBlueprintIds.Guid(key);
            buff.Stacking = StackingType.Stack;
            buff.IsClassFeature = true;
            buff.FxOnRemove = new PrefabLink();
            CavalierClassBlueprints.Present(buff, "KMC.Cavalier.Lion." + kind, icon, host);
            graph.Registered.Add(buff);
            return buff;
        }

        private static BlueprintAbility Ability(CavalierClassGraph graph, CavalierBlueprintHost host, string kind, string key, UnityEngine.Sprite icon, UnitCommand.CommandType action,
            BlueprintBuff buff, int rangeFeet, BlueprintCharacterClass roundsFrom)
        {
            var ability = host.Create<BlueprintAbility>("CavalierLion" + kind + "Ability");
            ability.AssetGuid = CavalierBlueprintIds.Guid(key);
            ability.Type = AbilityType.Extraordinary;
            ability.Range = AbilityRange.Personal;
            ability.CanTargetSelf = true;
            ability.EffectOnAlly = AbilityEffectOnUnit.Helpful;
            ability.EffectOnEnemy = AbilityEffectOnUnit.None;
            ability.LocalizedDuration = host.Text("KMC.Cavalier.Lion." + kind + ".Duration");
            ability.LocalizedSavingThrow = host.Text("KMC.Cavalier.Lion.SavingThrow");
            ability.ActionType = action;
            CavalierClassBlueprints.Present(ability, "KMC.Cavalier.Lion." + kind, icon, host);
            var rally = host.Create<CavalierLionRally>("$KMC_Cavalier_Lion_" + kind + "_Rally");
            rally.Buff = buff;
            rally.RangeFeet = rangeFeet;
            rally.RoundsFrom = roundsFrom;
            ability.ComponentsArray = new BlueprintComponent[] { rally };
            graph.Registered.Add(ability);
            return ability;
        }

        private static AddFacts Grant(CavalierBlueprintHost host, string kind, BlueprintUnitFact fact)
        {
            var facts = host.Create<AddFacts>("$KMC_Cavalier_Lion_" + kind + "_Facts");
            facts.Facts = new[] { fact };
            return facts;
        }

        private static AddContextStatBonus CharismaBonus(CavalierBlueprintHost host, StatType stat)
        {
            var bonus = host.Create<AddContextStatBonus>("$KMC_Cavalier_Lion_King_" + stat);
            bonus.Stat = stat;
            bonus.Descriptor = ModifierDescriptor.Competence;
            bonus.Multiplier = 1;
            bonus.Value = new ContextValue { ValueType = ContextValueType.Shared, ValueShared = CavalierLionRally.CharismaValue };
            return bonus;
        }

        internal static void SingleUse(BlueprintAbilityResource resource)
        {
            var field = CavalierClassBlueprints.ResolveField(typeof(BlueprintAbilityResource), "m_MaxAmount", ResourceMaxAmountFieldToken,
                typeof(BlueprintAbilityResource).GetNestedType("Amount", BindingFlags.NonPublic));
            var amount = field.GetValue(resource);
            void Set(string name, object value) => amount.GetType().GetField(name).SetValue(amount, value);
            Set("BaseValue", CavalierLionRules.KingUsesPerCombat);
            foreach (var name in new[] { "Class", "ClassDiv" }) Set(name, new BlueprintCharacterClass[0]);
            foreach (var name in new[] { "Archetypes", "ArchetypesDiv" }) Set(name, new BlueprintArchetype[0]);
            field.SetValue(resource, amount);
        }

        // The Lion's contract: each level grants its one feature; both calls are personal, resource-free except For the King's single
        // combat use, and give one buff per source; every bonus has its own native type.
        internal static bool Shape(CavalierClassGraph graph, CavalierOrderContent content)
        {
            if (content.Level2.Length != 1 || content.Level8.Length != 1 || content.Level15.Length != 1) return false;
            T Only<T>(BlueprintScriptableObject blueprint, int components) where T : BlueprintComponent =>
                blueprint.ComponentsArray.Length == components ? blueprint.ComponentsArray.OfType<T>().SingleOrDefault() : null;
            BlueprintAbility Granted(BlueprintScriptableObject feature, int components)
            {
                var facts = Only<AddFacts>(feature, components);
                return facts?.Facts != null && facts.Facts.Length == 1 ? facts.Facts[0] as BlueprintAbility : null;
            }
            bool Rally(BlueprintAbility ability, int components, UnitCommand.CommandType action, int range, BlueprintCharacterClass rounds, out BlueprintBuff buff)
            {
                var rally = ReferenceEquals(ability, null) ? null : Only<CavalierLionRally>(ability, components);
                buff = rally?.Buff;
                return !ReferenceEquals(buff, null) && ability.ActionType == action && ability.Range == AbilityRange.Personal && ability.CanTargetSelf && rally.RangeFeet == range &&
                    ReferenceEquals(rally.RoundsFrom, rounds) && buff.Stacking == StackingType.Stack && !buff.StayOnDeath && buff.ComponentsArray.Length == 2;
            }
            var king = content.Level8[0]; var kingAbility = Granted(king, 3);
            var dodge = Only<CavalierLionDodge>(content.Challenge, 1);
            var liege = Only<CavalierLionLiege>(content.Level15[0], 2);
            var redirect = ReferenceEquals(liege, null) ? null : liege.Toggle;
            if (ReferenceEquals(redirect, null) || redirect.IsOnByDefault || ReferenceEquals(redirect.Buff, null) || ReferenceEquals(liege.Taken, null) ||
                Only<AddFacts>(content.Level15[0], 2)?.Facts?.Length != 1 || !ReferenceEquals(Only<AddFacts>(content.Level15[0], 2).Facts[0], redirect)) return false;
            if (ReferenceEquals(dodge, null) || !ReferenceEquals(dodge.Mark, graph.ChallengeMark) || !ReferenceEquals(dodge.CavalierClass, graph.Class) ||
                !Rally(Granted(content.Level2[0], 1), 2, UnitCommand.CommandType.Standard, CavalierLionRules.CallRangeFeet, graph.Class, out var call) ||
                !Granted(content.Level2[0], 1).ComponentsArray.OfType<AbilitySpawnFx>().Any() ||
                !Rally(kingAbility, 3, UnitCommand.CommandType.Swift, CavalierLionRules.KingRangeFeet, null, out var cry)) return false;
            var attack = Only<AddStatBonus>(call, 2);
            var bonuses = cry.ComponentsArray.OfType<AddContextStatBonus>().ToArray();
            var uses = Only<AbilityResourceLogic>(kingAbility, 3); var resource = Only<AddAbilityResources>(king, 3); var renew = Only<CavalierCombatUse>(king, 3);
            return !ReferenceEquals(attack, null) && attack.Stat == StatType.AdditionalAttackBonus && attack.Descriptor == ModifierDescriptor.Competence && attack.Value == CavalierLionRules.CallAttackBonus &&
                !ReferenceEquals(Only<CavalierLionCourage>(call, 2), null) &&
                bonuses.Select(bonus => bonus.Stat).SequenceEqual(new[] { StatType.AdditionalAttackBonus, StatType.AdditionalDamage }) &&
                bonuses.All(bonus => bonus.Descriptor == ModifierDescriptor.Competence && bonus.Multiplier == 1 && bonus.Value.ValueType == ContextValueType.Shared && bonus.Value.ValueShared == CavalierLionRally.CharismaValue) &&
                !ReferenceEquals(Only<AbilityCasterInCombat>(kingAbility, 3), null) && !ReferenceEquals(uses, null) && uses.IsSpendResource && !uses.CostIsCustom && uses.Amount == CavalierLionRules.KingUsesPerCombat &&
                !ReferenceEquals(resource, null) && resource.RestoreAmount && !resource.RestoreOnLevelUp && !ReferenceEquals(renew, null) && !ReferenceEquals(resource.Resource, null) &&
                ReferenceEquals(resource.Resource, uses.RequiredResource) && ReferenceEquals(resource.Resource, renew.Resource);
        }
    }

    // C05B-1, on the Challenge modifier: a dodge bonus against the live mark's own attacks only, for that armor class calculation.
    internal sealed class CavalierLionDodge : RuleTargetLogicComponent<RuleCalculateAC>
    {
        public BlueprintBuff Mark;
        public BlueprintCharacterClass CavalierClass;

        public override void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            if (evt.Initiator == null || !ReferenceEquals(evt.Target, Owner.Unit)) return;
            var mark = CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark);
            var value = CavalierLionRules.ChallengeDodge(Owner.Progression.GetClassLevel(CavalierClass), ReferenceEquals(mark, evt.Initiator));
            if (value > 0) evt.AddTemporaryModifier(evt.Target.Stats.AC.AddModifier(value, this, ModifierDescriptor.Dodge));
        }

        // The calculation is done and its temporary modifiers are about to go: the attack log, which lists the stat's modifiers later,
        // is given this one by name. BonusSources is only that list; the armor class is not changed.
        public override void OnEventDidTrigger(RuleCalculateAC evt)
        {
            if (evt.IsTargetFlatFooted || !ReferenceEquals(evt.Target, Owner.Unit)) return;
            foreach (var modifier in evt.Target.Stats.AC.Modifiers)
                if (ReferenceEquals(modifier.Source, Fact)) { evt.BonusSources.Add(new BonusSource(modifier.ModValue, Fact)); return; }
        }
    }

    // Both calls, after the engine committed the cast and spent its action (and For the King's use). Recipients and the caster's
    // Charisma are read once: the value travels in the cast's shared values, which each buff's own saved context copies.
    internal sealed class CavalierLionRally : AbilityCustomLogic, IAbilityAoERadiusProvider
    {
        internal const AbilitySharedValue CharismaValue = AbilitySharedValue.StatBonus;

        public BlueprintBuff Buff;
        public int RangeFeet;
        // Lion's Call lasts one round per level of this class; without a class the call lasts For the King's one round.
        public BlueprintCharacterClass RoundsFrom;

        public Feet AoERadius => RangeFeet.Feet();
        public TargetType Targets => TargetType.Ally;

        public override IEnumerator<AbilityDeliveryTarget> Deliver(AbilityExecutionContext context, TargetWrapper target)
        {
            var caster = context?.MaybeCaster;
            if (caster == null) yield break;
            context[CharismaValue] = CavalierLionRules.Charisma(caster.Stats.Charisma.Bonus);
            var rounds = ReferenceEquals(RoundsFrom, null) ? CavalierLionRules.KingRounds : CavalierLionRules.CallRounds(caster.Descriptor.Progression.GetClassLevel(RoundsFrom));
            foreach (var unit in Game.Instance.State.Units.ToArray())
            {
                try { if (Receives(caster, unit)) Renew(caster, unit, context, new Rounds(rounds).Seconds); }
                catch (Exception error) { CavalierChallengeService.Report("Order of the Lion call on " + unit?.UniqueId + " failed: " + error); }
            }
            yield return new AbilityDeliveryTarget(target);
        }

        public override void Cleanup(AbilityExecutionContext context) { }

        // The caster and its native allies (companions and summons included), as native area abilities find them: footprint to center,
        // inclusive, in line of sight. They hear the call, so sight of the caster is not required.
        private bool Receives(UnitEntityData caster, UnitEntityData unit)
        {
            if (unit?.Descriptor == null || unit.View == null || !unit.IsInGame || unit.Descriptor.State.IsUntargetable) return false;
            return CavalierLionRules.Receives(ReferenceEquals(unit, caster) || caster.IsAlly(unit), unit.Descriptor.State.IsConscious,
                ReferenceEquals(unit, caster) || unit.IsUnitInRange(caster.Position, AoERadius.Meters, true));
        }

        // A new call replaces this caster's earlier one on that unit; another Lion's stays. A refused buff leaves the earlier one.
        private void Renew(UnitEntityData caster, UnitEntityData unit, MechanicsContext context, TimeSpan duration)
        {
            var added = unit.Descriptor.AddBuff(Buff, context, duration);
            if (added == null) return;
            foreach (var earlier in unit.Descriptor.Buffs.Enumerable.Where(buff => !ReferenceEquals(buff, added) && ReferenceEquals(buff.Blueprint, Buff) &&
                ReferenceEquals(buff.Context.MaybeCaster, caster)).ToArray()) earlier.Remove();
        }
    }

    // C05B-1, on Lion's Call: the Charisma bonus on saves against fear, and the better of two d20s on a save whose failure could
    // frighten this recipient now. The second die belongs to the save's own native d20 (RuleRollD20.SetReroll, as native ModifyD20 does): no save runs twice.
    internal sealed class CavalierLionCourage : BuffLogic, IInitiatorRulebookHandler<RuleSavingThrow>, IInitiatorRulebookHandler<RuleRollD20>
    {
        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            var descriptor = evt.Reason?.Context?.SpellDescriptor ?? SpellDescriptor.None;
            var value = CavalierLionRules.FearSaveBonus(Context[CavalierLionRally.CharismaValue], (descriptor & SpellDescriptor.Fear) != 0, CavalierFright.Threatens(evt));
            var stat = value > 0 ? evt.Initiator.Stats.GetStat(evt.StatType) : null;
            if (stat != null) evt.AddTemporaryModifier(stat.AddModifier(value, this, ModifierDescriptor.Competence));
        }

        public void OnEventDidTrigger(RuleSavingThrow evt) { }

        public void OnEventAboutToTrigger(RuleRollD20 evt)
        {
            // Only the save's own die. The native rule stores it as soon as it is rolled, so a save that already shows one is asking for a
            // replacement (Slinger's Luck, Persistent Spell): that die is another effect's, and stays a single one.
            var save = Rulebook.CurrentContext.PreviousEvent as RuleSavingThrow;
            if (save != null && CavalierLionRules.MayRollTwice((int)save.D20 == 0, evt.RerollsAmount) && CavalierFright.Threatens(save)) evt.SetReroll(1, true, Fact.Name);
        }

        public void OnEventDidTrigger(RuleRollD20 evt) { }
    }

    // Whether failing this save could leave this recipient frightened or panicked, now. Kingmaker has one condition for both
    // (UnitCondition.Frightened; the flight it causes is UnitState.IsPanicked). The descriptors cannot answer: the general fear one is
    // also on Bane and Doom, and what a failure does can depend on the recipient (Eyebite's Hit Dice, a croak's already shaken target).
    // So what this very save's failure does is read from its own action list. Nothing in the native save names that list (an effect can
    // hold several saves, and a feature several triggers), so the two native places that roll a save for a list hand it over as they
    // make the save (SaveActionsTranspiler); no component handler can see it. The list's native conditions are asked about this
    // recipient, as the effect itself will ask them; no action runs. Whatever cannot be read for certain gives no second die: a save
    // made anywhere else, a foreign condition or action, a condition that throws or is more than a read, and anything past the bounds.
    internal static class CavalierFright
    {
        private static readonly ConditionalWeakTable<RuleSavingThrow, ActionList> origins = new ConditionalWeakTable<RuleSavingThrow, ActionList>();

        // Called in the native method right after it made the save; returns it unchanged.
        internal static RuleSavingThrow From(RuleSavingThrow save, object source)
        {
            var list = source is ContextActionSavingThrow action ? action.Actions : (source as AbilityEffectRunAction)?.Actions;
            if (save != null && list != null && !origins.TryGetValue(save, out _)) origins.Add(save, list);
            return save;
        }

        internal static bool Threatens(RuleSavingThrow save)
        {
            var context = save?.Reason?.Context;
            if (context == null || save.Initiator?.Descriptor == null || !origins.TryGetValue(save, out var list)) return false;
            try { using (context.GetDataScope(save.Initiator)) return new Reading(context, save.Initiator).Frightens(list); }
            catch (Exception error) { CavalierChallengeService.Report("Lion's Call could not read a save of " + context.AssociatedBlueprint?.AssetGuid + ": " + error); return false; }
        }

        private sealed class Reading
        {
            // A native effect nests about ten actions and holds a few dozen.
            private const int MaximumDepth = 64, MaximumActions = 1024;
            private static readonly FieldInfo randomChoices = typeof(ContextActionRandomize).GetField("m_Actions", BindingFlags.Instance | BindingFlags.NonPublic);
            private static readonly FieldInfo randomChoice = randomChoices?.FieldType.GetElementType()?.GetField("Action");

            private static readonly FieldInfo suppressedKinds = Suppression("m_SpellDescriptors"), suppressedSchools = Suppression("m_SpellSchools"), suppressedBuffs = Suppression("m_Buffs");
            private static FieldInfo Suppression(string list) => typeof(UnitPartBuffSuppress).GetField(list, BindingFlags.Instance | BindingFlags.NonPublic);

            // Call of the Wild gives effects that hold others down (Intellect Fortress) a part of its own, with the same three lists, and asks it before the
            // game's. Its Unbreakable Heart is none of them: it clears fears once, when it is cast, and holds nothing down. The part is
            // looked for by its name among the recipient's parts: no dependency on that mod.
            private const string WildSuppression = "CallOfTheWild.BuffMechanics.UnitPartBuffSuppressSaved";
            private static readonly FieldInfo partsOfUnit = typeof(UnitDescriptor).GetField("m_Parts", BindingFlags.Instance | BindingFlags.NonPublic),
                partsByType = typeof(UnitPartsManager).GetField("m_Parts", BindingFlags.Instance | BindingFlags.NonPublic);

            private readonly MechanicsContext context;
            private readonly UnitEntityData recipient;
            // The easiest difficulty lets a fighting party member suffer each kind of negative effect once (RuleApplyBuff). These are the
            // kinds already suffered, with those that earlier buffs of this same failure add before a later one is tried.
            private readonly bool spared;
            private SpellDescriptor suffered;
            // Each action once: one met again, in a cycle or through a shared list, gives its known answer, which is no while it is read.
            private readonly Dictionary<object, bool> known = new Dictionary<object, bool>(new ByReference());

            internal Reading(MechanicsContext context, UnitEntityData recipient)
            {
                this.context = context; this.recipient = recipient;
                spared = recipient.IsPlayerFaction && recipient.IsInCombat && Game.Instance.Player.Difficulty.StatsAdjustmentsType == StatsAdjustmentsType.ExtraDecline;
                suffered = spared ? recipient.CombatState.StoryModeBuffImmunity : SpellDescriptor.None;
            }

            internal bool Frightens(ActionList failed) => Any(failed, new Kinds { Descriptor = context.SpellDescriptor, School = context.SpellSchool }, 0);

            private bool Any(ActionList list, Kinds kinds, int depth)
            {
                if (list?.Actions == null || depth >= MaximumDepth) return false;
                foreach (var action in list.Actions) if (Reads(action, kinds, depth + 1)) return true;
                return false;
            }

            // One of several outcomes: what it applies is not suffered before the others, but may be before what follows them all.
            private bool Option(ActionList list, Kinds kinds, int depth, ref SpellDescriptor after)
            {
                var entry = suffered;
                var frightens = Any(list, kinds, depth);
                after |= suffered; suffered = entry;
                return frightens;
            }

            private bool Reads(GameAction action, Kinds kinds, int depth)
            {
                if (ReferenceEquals(action, null)) return false;
                if (known.TryGetValue(action, out var answer)) return answer;
                if (known.Count >= MaximumActions) return false;
                known[action] = false;
                return known[action] = Read(action, kinds, depth);
            }

            private bool Read(GameAction action, Kinds kinds, int depth)
            {
                var after = suffered;
                var found = false;
                switch (action)
                {
                    case Conditional choice:
                        var holds = Holds(choice.ConditionsChecker);
                        if (holds != null) return Any(holds.Value ? choice.IfTrue : choice.IfFalse, kinds, depth);
                        found = Option(choice.IfTrue, kinds, depth, ref after) & Option(choice.IfFalse, kinds, depth, ref after);
                        break;
                    case ContextActionConditionalSaved saved: return Any(saved.Failed, kinds, depth);
                    case ContextActionApplyBuff apply:
                        return (!apply.ToCaster || ReferenceEquals(context.MaybeCaster, recipient)) && Gains(apply.Buff, kinds, depth);
                    case RandomAction random:
                        foreach (var option in random.Actions ?? new ActionAndWeight[0])
                            if (option.Weight > 0 && Holds(option.Conditions) == true) found |= Option(option.Action, kinds, depth, ref after);
                        break;
                    case ContextActionRandomize random:
                        foreach (var option in randomChoices?.GetValue(random) as Array ?? new object[0])
                            if (option != null) found |= Option(randomChoice?.GetValue(option) as ActionList, kinds, depth, ref after);
                        break;
                    // A further save is its own roll with its own list; any other action is not read.
                    default: return false;
                }
                suffered = after;
                return found;
            }

            // Whether applying this buff would leave the recipient frightened: by its own condition, or by a buff it applies at once
            // (Frightening Tune), through what the game does to it: substitution, immunity, the easiest difficulty and suppression
            // (a suppressed buff stays on the unit and does nothing).
            private bool Gains(BlueprintBuff buff, Kinds kinds, int depth)
            {
                if (ReferenceEquals(buff, null) || depth >= MaximumDepth) return false;
                kinds = kinds.Of(buff);
                bool refused = Suppressed(buff, kinds), instead = false;
                foreach (var component in Worn())
                    if (component is BuffSubstitutionOnApply swap && ReferenceEquals(swap.GainedFact, buff)) { refused = true; instead |= Gains(swap.SubstituteBuff, default(Kinds), depth + 1); }
                    else refused |= Refuses(component, buff, kinds.Descriptor);
                if (spared)
                {
                    var negative = kinds.Descriptor.GetNegativeEffects();
                    refused |= (negative & suffered) != 0;
                    suffered |= negative;
                }
                if (refused) return instead;
                if (Imposes(buff)) return !recipient.Descriptor.State.HasConditionImmunity(UnitCondition.Frightened);
                foreach (var component in buff.ComponentsArray) if (component is AddFactContextActions follows && Any(follows.Activated, kinds, depth)) return true;
                return false;
            }

            private static bool Imposes(BlueprintBuff buff) => buff.ComponentsArray.Any(component =>
                (component as AddCondition)?.Condition == UnitCondition.Frightened || (component as BuffStatusCondition)?.Condition == UnitCondition.Frightened);

            private bool Refuses(GameLogicComponent component, BlueprintBuff buff, SpellDescriptor kinds)
            {
                if (component is SpecificBuffImmunity specific) return ReferenceEquals(specific.Buff, buff);
                if (!(component is BuffDescriptorImmunity immunity) || ((SpellDescriptor)immunity.Descriptor & kinds) == 0) return false;
                var caster = context.MaybeCaster?.Descriptor;
                bool CasterHas(BlueprintUnitFact fact) => caster != null && caster.HasFact(fact);
                return (ReferenceEquals(immunity.IgnoreFeature, null) || !CasterHas(immunity.IgnoreFeature)) && (!immunity.CheckFact || CasterHas(immunity.FactToCheck));
            }

            // What native Buff.Activate will ask UnitPartBuffSuppress.IsSuppressed about the new buff, which cannot be asked without one. Its
            // live lists decide, not the effects that filled them: they are not saved, and a loaded effect does not fill them again.
            private bool Suppressed(BlueprintBuff buff, Kinds kinds) => SuppressedByGame(buff, kinds) || SuppressedByWild(buff, kinds);

            // That mod's lists are saved with the unit, so they decide after a load as before it. Lists that cannot be read count as holding the buff down.
            private bool SuppressedByWild(BlueprintBuff buff, Kinds kinds)
            {
                if (!(partsByType?.GetValue(partsOfUnit?.GetValue(recipient.Descriptor)) is Dictionary<Type, UnitPart> parts)) return false;
                foreach (var part in parts)
                {
                    if (part.Key.FullName != WildSuppression) continue;
                    T List<T>(string name) where T : class => part.Key.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(part.Value) as T;
                    var descriptors = List<IEnumerable<SpellDescriptor>>("m_SpellDescriptors"); var schools = List<IEnumerable<SpellSchool>>("m_SpellSchools");
                    var buffs = List<IEnumerable<BlueprintBuff>>("m_Buffs");
                    return descriptors == null || schools == null || buffs == null ||
                        descriptors.Any(one => (one & kinds.Descriptor) != 0) || schools.Contains(kinds.School) || buffs.Contains(buff);
                }
                return false;
            }

            private bool SuppressedByGame(BlueprintBuff buff, Kinds kinds)
            {
                var part = recipient.Descriptor.Get<UnitPartBuffSuppress>();
                if (part == null) return false;
                if (!(suppressedKinds?.GetValue(part) is MultiSet<SpellDescriptor> descriptors) || !(suppressedSchools?.GetValue(part) is MultiSet<SpellSchool> schools) ||
                    !(suppressedBuffs?.GetValue(part) is MultiSet<BlueprintBuff> buffs)) return true;
                return descriptors.Values.Any(one => (one & kinds.Descriptor) != 0) || schools.Contains(kinds.School) || buffs.Contains(buff);
            }

            private IEnumerable<GameLogicComponent> Worn()
            {
                var descriptor = recipient.Descriptor;
                return new FactCollection[] { descriptor.Progression.Features, descriptor.Buffs, descriptor.Logic }.SelectMany(facts => facts.RawFacts).Where(fact => fact.IsTurnedOn).SelectMany(fact => fact.Components);
            }

            // Native ConditionsChecker.Check, with null for "cannot tell".
            private static bool? Holds(ConditionsChecker checker)
            {
                if (checker == null) return null;
                if (!checker.HasConditions) return true;
                var any = checker.Operation == Operation.Or;
                var unknown = false;
                foreach (var condition in checker.Conditions)
                {
                    if (ReferenceEquals(condition, null)) continue;
                    var holds = Holds(condition);
                    if (holds == any) return any;
                    unknown |= holds == null;
                }
                return unknown ? (bool?)null : !any;
            }

            // Only the game's own context conditions, which read the context and the units. Those that can do more are not asked: one runs
            // a rule, one adds a unit part, and a custom property can run any getter (a weapon damage rule among the native ones).
            private static bool? Holds(Condition condition)
            {
                if (!(condition is ContextCondition) || condition.GetType().Assembly != typeof(ContextCondition).Assembly ||
                    condition is ContextConditionIsFlatFooted || condition is ContextConditionFavoredEnemy ||
                    condition is ContextConditionCompare compare && (Custom(compare.CheckValue) || Custom(compare.TargetValue)) ||
                    condition is ContextConditionCompareTargetHP health && Custom(health.Value)) return null;
                try { return condition.Check(); }
                catch (Exception) { return null; }
            }

            private static bool Custom(ContextValue value) => value != null && value.IsValueCustomProperty;

            // The descriptors and school of an effect, and of a buff it applies, as a native MechanicsContext takes them from its parent.
            private struct Kinds
            {
                internal SpellDescriptor Descriptor;
                internal SpellSchool School;

                internal Kinds Of(BlueprintBuff buff)
                {
                    var own = this;
                    foreach (var component in buff.ComponentsArray)
                        if (component is SpellDescriptorComponent described) own.Descriptor |= described.Descriptor;
                        else if (component is SpellComponent spell) own.School = spell.School;
                    if (own.School == SpellSchool.None)
                        foreach (var component in buff.ComponentsArray) if (component is AddSpellSchool added) { own.School = added.School; break; }
                    return own;
                }
            }

            private sealed class ByReference : IEqualityComparer<object>
            {
                bool IEqualityComparer<object>.Equals(object first, object second) => ReferenceEquals(first, second);
                int IEqualityComparer<object>.GetHashCode(object value) => RuntimeHelpers.GetHashCode(value);
            }
        }
    }

    // C05B-2: one use per combat, held as a native saved resource. It returns when the party's combat ends, and when the owner joins a
    // combat the party is not in yet (a fight that began unseen by this fact). A load into a saved fight restores the combatants
    // without a native join (NativeCombatActorPersistence.RestoreActor), and a late or repeated join finds the party fighting: neither renews.
    internal sealed class CavalierCombatUse : OwnedGameLogicComponent<UnitDescriptor>, IPartyCombatHandler, IUnitCombatHandler
    {
        public BlueprintAbilityResource Resource;

        public void HandlePartyCombatStateChanged(bool inCombat)
        {
            if (!inCombat) Owner.Resources.Restore(Resource);
        }

        public void HandleUnitJoinCombat(UnitEntityData unit)
        {
            if (CavalierLionRules.RenewsOnJoin(ReferenceEquals(unit, Owner.Unit), Game.Instance.Player.IsInCombat)) Owner.Resources.Restore(Resource);
        }

        public void HandleUnitLeaveCombat(UnitEntityData unit) { }
    }

    // C05B-3, on the source's level 15 feature: each armor class calculation of an adjacent ally reads the adjacency at that moment, so
    // nothing is left on anyone when the source moves, falls, leaves or retrains. An attack he redirected to himself (CavalierLiegeRedirect)
    // meets no concealment of his.
    internal sealed class CavalierLionLiege : OwnedGameLogicComponent<UnitDescriptor>, IGlobalRulebookHandler<RuleCalculateAC>,
        ITargetRulebookHandler<RuleAttackWithWeapon>, ITargetRulebookHandler<RuleAttackRoll>
    {
        public BlueprintActivatableAbility Toggle;
        public LocalizedString Taken;

        internal bool Chosen => Owner.ActivatableAbilities.Enumerable.Any(ability => ReferenceEquals(ability.Blueprint, Toggle) && ability.IsOn);

        // Rending needs both claws on one creature. The claw that follows a redirected one: PatchMethods.LiegeRendPostfix.
        public void OnEventAboutToTrigger(RuleAttackWithWeapon evt) { if (CavalierLiegeRedirect.Redirected(evt)) evt.IsRend = false; }
        public void OnEventDidTrigger(RuleAttackWithWeapon evt) { }
        public void OnEventAboutToTrigger(RuleAttackRoll evt) { if (CavalierLiegeRedirect.Redirected(evt.RuleAttackWithWeapon)) evt.IgnoreConcealment = true; }
        public void OnEventDidTrigger(RuleAttackRoll evt) { }

        // The mount a unit is riding now, or null; replaced only by the detached gate, which has no pairs.
        internal static Func<UnitEntityData, UnitEntityData> MountOf = MountedPatchController.MountOf;

        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            var source = Owner?.Unit;
            var ally = evt?.Target;
            // A touch attack passes every shield.
            if (source == null || ally == null || !source.IsInGame || AttackTypeExtension.IsTouch(evt.AttackType)) return;
            var conscious = Owner.State.IsConscious && !Owner.State.HasCondition(UnitCondition.Sleeping) && !Owner.State.HasCondition(UnitCondition.Unconscious);
            var self = ReferenceEquals(source, ally);
            var friend = conscious && !self && source.IsAlly(ally);
            var value = CavalierLionRules.LiegeBonus(conscious, self, friend, friend && Adjacent(source, ally));
            if (value > 0) Give(evt, ally, value);
        }

        // Only what the bonus adds beyond the ally's best other shield is put on the stat, and it adds to it: shield bonuses do not stack,
        // so the armor class is the same as with the whole bonus, and whatever takes the target's shield away by adding its shield
        // modifiers up (native Brilliant Energy, and effects of other mods that run before it is known) takes exactly what was given.
        // A second Lion finds the first one's and gives nothing. The one other KMC shield that can change in this same event phase, the
        // rider's on its mount, is settled first, whichever handler the bus calls first.
        private void Give(RuleCalculateAC evt, UnitEntityData ally, int bonus)
        {
            MountedShieldService.Current?.SettleMount(ally);
            var ac = ally.Stats.AC;
            foreach (var modifier in ac.Modifiers) if (Owns(modifier)) return;
            // Nothing to add is put there too, as 0: it marks the ally as covered for the settlement.
            var given = ac.AddModifier(CavalierLionRules.LiegeAdds(bonus, BestOther(ac)), this, ModifierDescriptor.Shield);
            evt.AddTemporaryModifier(given);
            given.StackMode = ModifiableValue.StackMode.ForceStack;
            ac.UpdateValue();
        }

        // The ally's best shield that does not stack, without the Lion's.
        private static int BestOther(ModifiableValue ac)
        {
            var best = 0;
            foreach (var modifier in ac.Modifiers)
                if (modifier.ModDescriptor == ModifierDescriptor.Shield && !modifier.Stacks && !Owns(modifier)) best = Math.Max(best, modifier.ModValue);
            return best;
        }

        // Call of the Wild's two effects that take a shield away before it is known whether the weapon passes shields (Irresistible Dance, shielded
        // spell combat). They tell of it as a bonus source; a shield taken by anything else is not guessed at.
        private const string WildShieldless = "CallOfTheWild.NewMechanics.RemoveShieldACBonus";
        private const string WildSkirnir = "CallOfTheWild.Archetypes.Skirnir+RemoveShieldACIfHasShield";
        private static bool TakesShield(BonusSource source)
        {
            if (source.Bonus >= 0 || source.Source?.Blueprint?.ComponentsArray == null) return false;
            foreach (var component in source.Source.Blueprint.ComponentsArray)
            {
                var name = component?.GetType().FullName;
                if (name == WildShieldless || name == WildSkirnir) return true;
            }
            return false;
        }

        // Settled once the calculation is done. Where nothing took the shield, what the bonus adds beyond the best other one of this attack counts and is
        // the attack log's entry. Where the shield is gone, the bonus counted for nothing: it has no entry, and the loss is listed without it. A
        // covered ally loses its shield once: where several of these effects meet, one loss stays, and it is no more than what the shields had given
        // (they take the plain sum, also of shields that do not stack). One effect alone is left as the game has it.
        public void OnEventDidTrigger(RuleCalculateAC evt)
        {
            if (evt?.Target?.Stats?.AC == null) return;
            var ac = evt.Target.Stats.AC;
            var given = ac.Modifiers.FirstOrDefault(modifier => Owns(modifier) && ReferenceEquals(modifier.Source, Fact));
            if (given == null) return;
            var energy = evt.BrilliantEnergy != null;
            var sources = evt.BonusSources;
            var taken = sources.Where(TakesShield).Select(source => -source.Bonus).ToArray();
            if (taken.Length == 0 && !energy)
            {
                var adds = CavalierLionRules.LiegeAdds(CavalierLionRules.LiegeShieldBonus, BestOther(ac));
                MountedShieldService.Adjust(evt, adds - given.ModValue, 0);
                if (adds != 0) sources.Add(new BonusSource(adds, Fact));
                return;
            }
            var idle = taken.Length + (energy ? 1 : 0) > 1 ? IdleShields(ac, energy) : 0;
            var most = taken.DefaultIfEmpty(0).Max();
            var stays = CavalierLionRules.ShieldLossKept(taken, energy, Shields(ac).Sum(modifier => modifier.ModValue) - idle);
            MountedShieldService.Adjust(evt, taken.Sum() - stays + (energy ? idle : 0), energy ? given.ModValue + idle : 0);
            for (var index = sources.Count - 1; index >= 0; index--)
            {
                if (!TakesShield(sources[index])) continue;
                if (energy || most == 0 || most != -sources[index].Bonus) { sources.RemoveAt(index); continue; }
                sources[index] = new BonusSource(given.ModValue - stays, sources[index].Source);
                most = 0;
            }
        }

        // What those effects and native Brilliant Energy add up as the shield.
        private static IEnumerable<ModifiableValue.Modifier> Shields(ModifiableValue ac) => ac.Modifiers.Where(modifier =>
            modifier.ModDescriptor == ModifierDescriptor.Shield || modifier.ModDescriptor == ModifierDescriptor.ShieldEnhancement || modifier.ModDescriptor == ModifierDescriptor.ShieldFocus);

        // The part of it that never raised the armor class. Against Brilliant Energy the Mounted Shield's own part is given back by CorrectBrilliantEnergy.
        private static int IdleShields(ModifiableValue ac, bool energy)
        {
            var apart = energy ? MountedShieldService.IdentityModifiers(ac, HorseCompanionBlueprintService.MountedShieldFeatureGuid) : new ModifiableValue.Modifier[0];
            return Shields(ac).Where(modifier => !modifier.Stacks && !apart.Contains(modifier)).GroupBy(modifier => modifier.ModDescriptor)
                .Sum(kind => CavalierLionRules.ShieldIdle(kind.Select(modifier => modifier.ModValue).ToArray()));
        }

        internal const string ComponentName = "$KMC_Cavalier_Lion_Liege";
        internal static bool Owns(ModifiableValue.Modifier modifier) =>
            modifier.ModDescriptor == ModifierDescriptor.Shield && string.Equals(modifier.SourceComponent, ComponentName, StringComparison.Ordinal);

        // The pair's adjacency rule (both native footprints plus the native melee reach), with a rider standing where its mount stands.
        internal static bool Adjacent(UnitEntityData source, UnitEntityData ally)
        {
            var from = MountOf(source) ?? source;
            var to = MountOf(ally) ?? ally;
            return ReferenceEquals(from, to) || CombatMountDismountPolicy.IsAdjacent(from.DistanceTo(to), from.Corpulence, to.Corpulence) && from.HasLOS(to);
        }
    }
}
