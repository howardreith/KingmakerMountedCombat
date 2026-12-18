using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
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
using Kingmaker.PubSubSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Abilities.Components.CasterCheckers;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.UnitLogic.Mechanics.Components;
using Kingmaker.UnitLogic.Mechanics.Conditions;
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
            { "KMC.Cavalier.Lion.Challenge.Description", "The cavalier gains a +1 dodge bonus to Armor Class against attacks made by the target of his challenge. This bonus increases by 1 for every four cavalier levels." },
            { "KMC.Cavalier.Lion.Call.Name", "Lion's Call" },
            { "KMC.Cavalier.Lion.Call.Description", "At 2nd level, the cavalier can rally his allies as a standard action. He and all allies within 60 feet receive a +1 competence bonus on attack rolls and a competence bonus equal to his Charisma modifier (minimum 0) on saving throws against fear for a number of rounds equal to his cavalier level. While the call lasts, when they attempt a saving throw against an effect that would make them frightened or panicked, they roll twice and take the better result. Using the ability again renews the call." },
            { "KMC.Cavalier.Lion.Call.Duration", "1 round/cavalier level" },
            { "KMC.Cavalier.Lion.King.Name", "For the King" },
            { "KMC.Cavalier.Lion.King.Description", "At 8th level, once per combat as a swift action, the cavalier can call out to his allies. He and all allies within 30 feet receive a competence bonus equal to his Charisma modifier (minimum 0) on attack rolls and damage rolls for 1 round." },
            { "KMC.Cavalier.Lion.King.Duration", "1 round" },
            { "KMC.Cavalier.Lion.Liege.Name", "Shield of the Liege" },
            { "KMC.Cavalier.Lion.Liege.Description", "At 15th level, while the cavalier is conscious, allies adjacent to him (or to his mount, while he is riding) receive a +3 shield bonus to Armor Class. This bonus does not stack with a shield or another shield bonus, and the cavalier does not receive it himself." },
            { "KMC.Cavalier.Lion.SavingThrow", "None" },
        };

        // Native facts whose icons are borrowed: Dodge, Blessing of Courage and Life, Inspire Greatness and Shield Wall.
        internal const string ChallengeIconGuid = "97e216dbb46ae3c4faef90cf6bbe6fd5";
        internal const string CallIconGuid = "87fda237f2f0efa4db9d9c0cf0c2779f";
        internal const string KingIconGuid = "9ae0f32c72f8df84dab023d1b34641dc";
        internal const string LiegeIconGuid = "8976de442862f82488a4b138a0a89907";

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
            liege.ComponentsArray = new BlueprintComponent[] { host.Create<CavalierLionLiege>(CavalierLionLiege.ComponentName) };

            return new CavalierOrderContent(challenge, new BlueprintFeatureBase[] { call }, new BlueprintFeatureBase[] { king }, new BlueprintFeatureBase[] { liege });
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
            buff.FxOnStart = new PrefabLink();
            buff.FxOnRemove = new PrefabLink();
            buff.ResourceAssetIds = new string[0];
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
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
            ability.HasFastAnimation = true;
            ability.ResourceAssetIds = new string[0];
            CavalierClassBlueprints.Present(ability, "KMC.Cavalier.Lion." + kind, icon, host);
            var rally = host.Create<CavalierLionRally>("$KMC_Cavalier_Lion_" + kind + "_Rally");
            rally.Buff = buff;
            rally.RangeFeet = rangeFeet;
            rally.RoundsFrom = roundsFrom;
            ability.ComponentsArray = new BlueprintComponent[] { rally };
            graph.Registered.Add(ability);
            return ability;
        }

        private static AddFacts Grant(CavalierBlueprintHost host, string kind, BlueprintAbility ability)
        {
            var facts = host.Create<AddFacts>("$KMC_Cavalier_Lion_" + kind + "_Facts");
            facts.Facts = new BlueprintUnitFact[] { ability };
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

        private static void SingleUse(BlueprintAbilityResource resource)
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
            if (ReferenceEquals(dodge, null) || !ReferenceEquals(dodge.Mark, graph.ChallengeMark) || !ReferenceEquals(dodge.CavalierClass, graph.Class) ||
                !Rally(Granted(content.Level2[0], 1), 1, UnitCommand.CommandType.Standard, CavalierLionRules.CallRangeFeet, graph.Class, out var call) ||
                !Rally(kingAbility, 3, UnitCommand.CommandType.Swift, CavalierLionRules.KingRangeFeet, null, out var cry) ||
                ReferenceEquals(Only<CavalierLionLiege>(content.Level15[0], 1), null)) return false;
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
            var save = Rulebook.CurrentContext.PreviousEvent as RuleSavingThrow;
            if (save != null && CavalierLionRules.RollsTwice(CavalierFright.Threatens(save), evt.RerollsAmount)) evt.SetReroll(1, true, Fact.Name);
        }

        public void OnEventDidTrigger(RuleRollD20 evt) { }
    }

    // Whether failing this save could leave this recipient frightened or panicked, now. Kingmaker has one condition for both
    // (UnitCondition.Frightened; the flight it causes is UnitState.IsPanicked). The descriptors cannot answer: the general fear one is
    // also on Bane and Doom, and what a failure does can depend on the recipient (Eyebite's Hit Dice, a croak's already shaken target).
    // So the effect's own blueprint is read for this save: its native conditions are asked about this recipient, as the effect itself
    // will ask them; no action runs. Whatever cannot be read for certain gives no second die: a foreign condition or action, a
    // condition that throws, one whose check is more than a read, and anything past the bounds below.
    internal static class CavalierFright
    {
        internal static bool Threatens(RuleSavingThrow save)
        {
            var context = save?.Reason?.Context;
            if (ReferenceEquals(context?.AssociatedBlueprint, null) || save.Initiator?.Descriptor == null) return false;
            try { using (context.GetDataScope(save.Initiator)) return new Reading(context, save.Initiator, save.Type).Effect(context.AssociatedBlueprint); }
            catch (Exception error) { CavalierChallengeService.Report("Lion's Call could not read " + context.AssociatedBlueprint.AssetGuid + ": " + error); return false; }
        }

        private sealed class Reading
        {
            // A native effect nests about ten actions and holds a few dozen.
            private const int MaximumDepth = 64, MaximumActions = 1024;
            private static readonly Dictionary<Type, FieldInfo[]> lists = new Dictionary<Type, FieldInfo[]>();
            private static readonly FieldInfo randomChoices = typeof(ContextActionRandomize).GetField("m_Actions", BindingFlags.Instance | BindingFlags.NonPublic);

            private readonly MechanicsContext context;
            private readonly UnitEntityData recipient;
            private readonly SavingThrowType type;
            // Each action once per scope (before the save, after its failure): an action met again, in a cycle or through a shared
            // list, gives its known answer, which is no while it is still being read.
            private readonly Dictionary<object, bool> before = new Dictionary<object, bool>(new ByReference()), after = new Dictionary<object, bool>(new ByReference());

            internal Reading(MechanicsContext context, UnitEntityData recipient, SavingThrowType type) { this.context = context; this.recipient = recipient; this.type = type; }

            internal bool Effect(BlueprintScriptableObject effect)
            {
                // A new save that the frightened condition itself asks for.
                if (effect is BlueprintBuff own && Imposes(own) && !Immune(own)) return true;
                foreach (var component in effect.ComponentsArray)
                {
                    if (ReferenceEquals(component, null)) continue;
                    if (component is AbilityEffectRunAction run && run.HasSavingThrow && run.SavingThrowType == type && Any(run.Actions, true, 0)) return true;
                    foreach (var field in ListsOf(component.GetType())) if (Any((ActionList)field.GetValue(component), false, 0)) return true;
                }
                return false;
            }

            private bool Any(ActionList list, bool failed, int depth)
            {
                if (list?.Actions == null || depth >= MaximumDepth) return false;
                foreach (var action in list.Actions) if (Reads(action, failed, depth + 1)) return true;
                return false;
            }

            private bool Reads(GameAction action, bool failed, int depth)
            {
                if (ReferenceEquals(action, null)) return false;
                var known = failed ? after : before;
                if (known.TryGetValue(action, out var answer)) return answer;
                if (before.Count + after.Count >= MaximumActions) return false;
                known[action] = false;
                return known[action] = Read(action, failed, depth);
            }

            private bool Read(GameAction action, bool failed, int depth)
            {
                switch (action)
                {
                    case Conditional choice:
                        var holds = Holds(choice.ConditionsChecker);
                        return holds == null ? Any(choice.IfTrue, failed, depth) && Any(choice.IfFalse, failed, depth) : Any(holds.Value ? choice.IfTrue : choice.IfFalse, failed, depth);
                    // Before the save it may belong to an earlier one, whose result is not asked; after it, only the failure matters.
                    case ContextActionConditionalSaved saved:
                        return Any(saved.Failed, failed, depth) || !failed && Any(saved.Succeed, false, depth);
                    // A further save after a failure is its own roll.
                    case ContextActionSavingThrow further:
                        return !failed && (further.Type == type && Any(further.Actions, true, depth) || Any(further.Actions, false, depth));
                    case ContextActionApplyBuff apply:
                        return failed && (!apply.ToCaster || ReferenceEquals(context.MaybeCaster, recipient)) && Frightens(apply.Buff, depth);
                    case RandomAction random:
                        return random.Actions != null && random.Actions.Any(option => option.Weight > 0 && Holds(option.Conditions) == true && Any(option.Action, failed, depth));
                    case ContextActionRandomize random:
                        if (!(randomChoices?.GetValue(random) is Array options)) return false;
                        foreach (var option in options)
                            if (option != null) foreach (var field in ListsOf(option.GetType())) if (Any((ActionList)field.GetValue(option), failed, depth)) return true;
                        return false;
                    default: return false;
                }
            }

            // The buff's own condition, or one it applies at once (Frightening Tune).
            private bool Frightens(BlueprintBuff buff, int depth)
            {
                if (ReferenceEquals(buff, null) || Immune(buff)) return false;
                if (Imposes(buff)) return true;
                foreach (var component in buff.ComponentsArray) if (component is AddFactContextActions follows && Any(follows.Activated, true, depth)) return true;
                return false;
            }

            private static bool Imposes(BlueprintBuff buff) => buff.ComponentsArray.Any(component =>
                (component as AddCondition)?.Condition == UnitCondition.Frightened || (component as BuffStatusCondition)?.Condition == UnitCondition.Frightened);

            // The native immunities a buff meets (RuleApplyBuff's two handlers, read here) and the condition's own.
            private bool Immune(BlueprintBuff buff)
            {
                var descriptor = recipient.Descriptor;
                if (descriptor.State.HasConditionImmunity(UnitCondition.Frightened) && Imposes(buff)) return true;
                var kinds = context.SpellDescriptor;
                foreach (var component in buff.ComponentsArray) if (component is SpellDescriptorComponent described) kinds |= described.Descriptor;
                var caster = context.MaybeCaster?.Descriptor;
                bool CasterHas(BlueprintUnitFact fact) => caster != null && caster.HasFact(fact);
                foreach (var facts in new FactCollection[] { descriptor.Progression.Features, descriptor.Buffs, descriptor.Logic })
                    foreach (var fact in facts.RawFacts)
                    {
                        if (!fact.IsTurnedOn) continue;
                        foreach (var component in fact.Components)
                            if (component is SpecificBuffImmunity specific && ReferenceEquals(specific.Buff, buff) ||
                                component is BuffDescriptorImmunity immunity && ((SpellDescriptor)immunity.Descriptor & kinds) != 0 &&
                                (ReferenceEquals(immunity.IgnoreFeature, null) || !CasterHas(immunity.IgnoreFeature)) && (!immunity.CheckFact || CasterHas(immunity.FactToCheck))) return true;
                    }
                return false;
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

            // Only the game's own context conditions, which read the context and the units. Two do more: one runs a rule, one adds a part.
            private static bool? Holds(Condition condition)
            {
                if (!(condition is ContextCondition) || condition.GetType().Assembly != typeof(ContextCondition).Assembly ||
                    condition is ContextConditionIsFlatFooted || condition is ContextConditionFavoredEnemy) return null;
                try { return condition.Check(); }
                catch (Exception) { return null; }
            }

            private static FieldInfo[] ListsOf(Type type)
            {
                if (lists.TryGetValue(type, out var known)) return known;
                var found = new List<FieldInfo>();
                for (var level = type; level != null && level != typeof(BlueprintComponent); level = level.BaseType)
                    found.AddRange(level.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Where(field => field.FieldType == typeof(ActionList)));
                return lists[type] = found.ToArray();
            }

            private sealed class ByReference : IEqualityComparer<object>
            {
                bool IEqualityComparer<object>.Equals(object first, object second) => ReferenceEquals(first, second);
                int IEqualityComparer<object>.GetHashCode(object value) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(value);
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
    // nothing is left on anyone when the source moves, falls, leaves or retrains. Native stacking applies the highest shield bonus once.
    internal sealed class CavalierLionLiege : OwnedGameLogicComponent<UnitDescriptor>, IGlobalRulebookHandler<RuleCalculateAC>
    {
        // The mount a unit is riding now, or null; replaced only by the detached gate, which has no pairs.
        internal static Func<UnitEntityData, UnitEntityData> MountOf = MountedPatchController.MountOf;

        public void OnEventAboutToTrigger(RuleCalculateAC evt)
        {
            var source = Owner?.Unit;
            var ally = evt?.Target;
            if (source == null || ally == null || !source.IsInGame) return;
            var conscious = Owner.State.IsConscious && !Owner.State.HasCondition(UnitCondition.Sleeping) && !Owner.State.HasCondition(UnitCondition.Unconscious);
            var self = ReferenceEquals(source, ally);
            var friend = conscious && !self && source.IsAlly(ally);
            var value = CavalierLionRules.LiegeBonus(conscious, self, friend, friend && Adjacent(source, ally));
            if (value > 0) evt.AddTemporaryModifier(ally.Stats.AC.AddModifier(value, this, ModifierDescriptor.Shield));
        }

        // The attack log's own entry, as for the dodge bonus: what the Lions' shield added to this armor class beyond the target's other
        // shields, named once, by the first of the Lions that gave it. (Against Brilliant Energy see MountedShieldService.)
        public void OnEventDidTrigger(RuleCalculateAC evt)
        {
            var ac = evt?.Target?.Stats?.AC;
            if (ac == null) return;
            var given = ac.Modifiers.Where(Owns).ToArray();
            if (given.Length == 0 || !ReferenceEquals(given[0].Source, Fact)) return;
            var added = MountedShieldService.EffectiveShieldDelta(ac.Modifiers, given, AttackTypeExtension.IsTouch(evt.AttackType), false);
            if (added > 0) evt.BonusSources.Add(new BonusSource(added, Fact));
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
