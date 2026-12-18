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
            { "KMC.Cavalier.Lion.Challenge.Name", "Lion's Challenge" },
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
            liege.ComponentsArray = new BlueprintComponent[] { host.Create<CavalierLionLiege>("$KMC_Cavalier_Lion_Liege") };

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
                var rally = ability == null ? null : Only<CavalierLionRally>(ability, components);
                buff = rally?.Buff;
                return buff != null && ability.ActionType == action && ability.Range == AbilityRange.Personal && ability.CanTargetSelf && rally.RangeFeet == range &&
                    ReferenceEquals(rally.RoundsFrom, rounds) && buff.Stacking == StackingType.Stack && !buff.StayOnDeath && buff.ComponentsArray.Length == 2;
            }
            var king = content.Level8[0]; var kingAbility = Granted(king, 3);
            var dodge = Only<CavalierLionDodge>(content.Challenge, 1);
            if (dodge == null || !ReferenceEquals(dodge.Mark, graph.ChallengeMark) || !ReferenceEquals(dodge.CavalierClass, graph.Class) ||
                !Rally(Granted(content.Level2[0], 1), 1, UnitCommand.CommandType.Standard, CavalierLionRules.CallRangeFeet, graph.Class, out var call) ||
                !Rally(kingAbility, 3, UnitCommand.CommandType.Swift, CavalierLionRules.KingRangeFeet, null, out var cry) ||
                Only<CavalierLionLiege>(content.Level15[0], 1) == null) return false;
            var attack = Only<AddStatBonus>(call, 2);
            var bonuses = cry.ComponentsArray.OfType<AddContextStatBonus>().ToArray();
            var uses = Only<AbilityResourceLogic>(kingAbility, 3); var resource = Only<AddAbilityResources>(king, 3); var renew = Only<CavalierCombatUse>(king, 3);
            return attack != null && attack.Stat == StatType.AdditionalAttackBonus && attack.Descriptor == ModifierDescriptor.Competence && attack.Value == CavalierLionRules.CallAttackBonus &&
                Only<CavalierLionCourage>(call, 2) != null &&
                bonuses.Select(bonus => bonus.Stat).SequenceEqual(new[] { StatType.AdditionalAttackBonus, StatType.AdditionalDamage }) &&
                bonuses.All(bonus => bonus.Descriptor == ModifierDescriptor.Competence && bonus.Multiplier == 1 && bonus.Value.ValueType == ContextValueType.Shared && bonus.Value.ValueShared == CavalierLionRally.CharismaValue) &&
                Only<AbilityCasterInCombat>(kingAbility, 3) != null && uses != null && uses.IsSpendResource && !uses.CostIsCustom && uses.Amount == CavalierLionRules.KingUsesPerCombat &&
                resource != null && resource.RestoreAmount && !resource.RestoreOnLevelUp && renew != null && !ReferenceEquals(resource.Resource, null) &&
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

        public override void OnEventDidTrigger(RuleCalculateAC evt) { }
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

    // C05B-1, on Lion's Call: the Charisma bonus on saves against fear, and the better of two d20s on a save against a frightening
    // effect. The second die belongs to the save's own native d20 (RuleRollD20.SetReroll, as native ModifyD20 does): no save runs twice.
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

    // Whether a save is against a frightened or panicked effect. Kingmaker has one condition for both (UnitCondition.Frightened; the
    // flight it causes is UnitState.IsPanicked), and native abilities that inflict it carry at most the general fear descriptor, as
    // Bane and Doom do. So the effect's own blueprint is read: does a save of this type decide a buff that imposes the condition?
    internal static class CavalierFright
    {
        private static readonly Dictionary<BlueprintScriptableObject, int> saves = new Dictionary<BlueprintScriptableObject, int>();

        internal static bool Threatens(RuleSavingThrow save)
        {
            var context = save?.Reason?.Context;
            return context != null && ((context.SpellDescriptor & SpellDescriptor.Frightened) != 0 || Decides(context.AssociatedBlueprint, save.Type));
        }

        internal static bool Decides(BlueprintScriptableObject effect, SavingThrowType type) => !ReferenceEquals(effect, null) && (Saves(effect) & 1 << (int)type) != 0;

        // One bit per native save type that decides such a buff; the Unknown bit is a buff applied without a save.
        private static int Saves(BlueprintScriptableObject effect)
        {
            if (saves.TryGetValue(effect, out var known)) return known;
            saves[effect] = 0;
            var found = 0;
            foreach (var component in effect.ComponentsArray) Read(component, SavingThrowType.Unknown, ref found);
            return saves[effect] = found;
        }

        private static bool Frightens(BlueprintBuff buff) => !ReferenceEquals(buff, null) &&
            (buff.ComponentsArray.Any(component => (component as AddCondition)?.Condition == UnitCondition.Frightened || (component as BuffStatusCondition)?.Condition == UnitCondition.Frightened) ||
             Decides(buff, SavingThrowType.Unknown));

        private static void Read(object node, SavingThrowType save, ref int found)
        {
            if (ReferenceEquals(node, null)) return;
            if (node is Array items) { foreach (var item in items) Read(item, save, ref found); return; }
            if (node is ContextActionApplyBuff apply && Frightens(apply.Buff)) found |= 1 << (int)save;
            if (node is ContextActionSavingThrow own) save = own.Type;
            else if (node is AbilityEffectRunAction run && run.HasSavingThrow) save = run.SavingThrowType;
            for (var type = node.GetType(); type != null && type.Assembly == typeof(GameAction).Assembly; type = type.BaseType)
                foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    if (Holds(field.FieldType)) Read(field.GetValue(node), save, ref found);
        }

        // Where native blueprints keep nested actions: an action, an action list or a serializable wrapper, alone or in an array.
        private static bool Holds(Type type)
        {
            while (type.IsArray) type = type.GetElementType();
            return typeof(GameAction).IsAssignableFrom(type) || type.Assembly == typeof(GameAction).Assembly && type.IsSerializable && !type.IsEnum;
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
            var value = CavalierLionRules.LiegeBonus(conscious, self, conscious && !self && source.IsAlly(ally), conscious && !self && Adjacent(source, ally));
            if (value > 0) evt.AddTemporaryModifier(ally.Stats.AC.AddModifier(value, this, ModifierDescriptor.Shield));
        }

        public void OnEventDidTrigger(RuleCalculateAC evt) { }

        // The pair's adjacency rule (both native footprints plus the native melee reach), with a rider standing where its mount stands.
        internal static bool Adjacent(UnitEntityData source, UnitEntityData ally)
        {
            var from = MountOf(source) ?? source;
            var to = MountOf(ally) ?? ally;
            return ReferenceEquals(from, to) || CombatMountDismountPolicy.IsAdjacent(from.DistanceTo(to), from.Corpulence, to.Corpulence) && from.HasLOS(to);
        }
    }
}
