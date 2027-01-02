using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Controllers.Combat;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Stats;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.RuleSystem.Rules.Damage;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Utility;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 05C: Order of the Cockatrice.
    internal static class CavalierCockatriceBlueprints
    {
        private const string Text = "KMC.Cavalier.Cockatrice.";
        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { Text + "Challenge.Name", "Challenge: Order of the Cockatrice" },
            { Text + "Challenge.Description", "The cavalier gains a +1 morale bonus on melee damage rolls against the target of his challenge while he threatens it and no other creature except his mount threatens it. This bonus increases by 1 at 4th level and every four levels thereafter." },
            { Text + "Braggart.Name", "Braggart" },
            { Text + "Braggart.Description", "At 2nd level, the cavalier gains Dazzling Display as a bonus feat, even if he does not meet the prerequisites. He can use it as a standard action without a weapon in hand. He gains a +2 morale bonus on melee attack rolls against demoralized creatures." },
            { Text + "Display.Name", "Braggart: Dazzling Display" },
            { Text + "Display.Description", "As a standard action, the cavalier makes a Persuasion (intimidate) check to demoralize each foe within 30 feet in line of sight. The DC is 10 + the foe's Hit Dice + its Wisdom modifier. A demoralized foe is shaken for 1 round, plus 1 round for every 5 by which the check exceeds the DC. The cavalier does not need a weapon." },
            { Text + "Display.Duration", "1 round + 1 round for every 5 by which you beat the DC" },
            { Text + "Demoralized.Name", "Demoralized" },
            { Text + "Demoralized.Description", "This creature has been demoralized." },
            { Text + "StealGlory.Name", "Steal Glory" },
            { Text + "StealGlory.Description", "At 8th level, when another creature confirms a critical hit against a foe the cavalier threatens, he can make an attack of opportunity against that foe. A critical hit made by his mount also allows this." },
            { Text + "Triumph.Name", "Moment of Triumph" },
            { Text + "Triumph.Description", "At 15th level, once per day as a free action, the cavalier can declare a moment of triumph. For 1 round, he gains a competence bonus equal to his Charisma modifier on ability checks, skill checks, attack rolls, damage rolls and saving throws and to Armor Class. His critical threats are automatically confirmed during this round." },
            { Text + "Triumph.Duration", "1 round" },
            { Text + "NoSave", "None" },
        };

        internal const string DazzlingDisplayGuid = "bcbd674ec70ff6f4894bb5f07b6f4095";
        internal const string DazzlingDisplayActionGuid = "5f3126d4120b2b244a95cb2ec23d69fb";
        internal const string ShakenGuid = "25ec6cb6ab1845c48a95f9c20b034220";
        // Native facts whose icons are borrowed: Challenge Evil, Cornugon Smash, Seize the Moment and Inspire Greatness.
        internal const string ChallengeIconGuid = "57aae1aa36b8022479e1cd39f3a85ef9";
        internal const string DemoralizedIconGuid = "ceea53555d83f2547ae5fc47e0399e14";
        internal const string StealGloryIconGuid = "1191ef3065e6f8e4f9fbe1b7e3c0f760";
        internal const string TriumphIconGuid = "9ae0f32c72f8df84dab023d1b34641dc";
        // Inspire Greatness, on its hearers.
        internal const string TriumphFxGuid = "ec38c2e60d738584983415cb8a4f508d";

        internal static CavalierOrderContent Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            var dazzlingDisplay = CavalierClassBlueprints.Require<BlueprintFeature>(byId, DazzlingDisplayGuid, "Dazzling Display feat", host, graph);
            var nativeDisplay = CavalierClassBlueprints.Require<BlueprintAbility>(byId, DazzlingDisplayActionGuid, "Dazzling Display ability", host, graph);
            var shaken = CavalierClassBlueprints.Require<BlueprintBuff>(byId, ShakenGuid, "Shaken buff", host, graph);

            var challenge = Feature(graph, "Challenge", "Challenge", ChallengeIconGuid, byId, host);
            var alone = host.Create<CavalierSoleThreatDamage>("$KMC_Cavalier_Cockatrice_SoleThreat");
            alone.Mark = graph.ChallengeMark;
            alone.CavalierClass = graph.Class;
            challenge.ComponentsArray = new BlueprintComponent[] { alone };

            var demoralized = Buff(graph, "Demoralized", CavalierClassBlueprints.BorrowedIcon(graph, byId, DemoralizedIconGuid, "Demoralized"), host);
            // A repeated demoralization extends the native Shaken by its own rounds (Summ); this record follows it.
            demoralized.Stacking = StackingType.Summ;
            demoralized.ComponentsArray = new BlueprintComponent[0];
            if (!CavalierClassBlueprints.Hide(demoralized)) graph.Warnings.Add("the Demoralized record could not be hidden; it shows beside Shaken");

            var braggart = Feature(graph, "Ability2", "Braggart", DazzlingDisplayGuid, byId, host);
            var display = Ability(graph, "Display", braggart.Icon, host);
            display.ActionType = UnitCommand.CommandType.Standard;
            display.EffectOnEnemy = AbilityEffectOnUnit.Harmful;
            display.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Directional;
            display.ResourceAssetIds = nativeDisplay.ResourceAssetIds ?? new string[0];
            // The native display's own demoralization, 30-foot area and effect, and nothing another mod added to it: a weapon
            // requirement put on the native ability is not one of this form's.
            display.ComponentsArray = NativeDisplayParts(nativeDisplay);
            var feat = host.Create<CavalierSuppliedFeat>("$KMC_Cavalier_Braggart_Feat");
            feat.Feat = dazzlingDisplay;
            var facts = host.Create<AddFacts>("$KMC_Cavalier_Braggart_Display");
            facts.Facts = new BlueprintUnitFact[] { display };
            var bonus = host.Create<CavalierBraggartBonus>("$KMC_Cavalier_Braggart_Bonus");
            bonus.Shaken = shaken;
            bonus.Demoralized = demoralized;
            braggart.ComponentsArray = new BlueprintComponent[] { feat, facts, bonus };

            var glory = Feature(graph, "Ability8", "StealGlory", StealGloryIconGuid, byId, host);
            glory.ComponentsArray = new BlueprintComponent[] { host.Create<CavalierStealGlory>("$KMC_Cavalier_StealGlory") };

            var triumph = Feature(graph, "Ability15", "Triumph", TriumphIconGuid, byId, host);
            var burst = Buff(graph, "Triumph", triumph.Icon, host);
            burst.Stacking = StackingType.Replace;
            CavalierClassBlueprints.ShowOn(burst, CavalierClassBlueprints.BorrowedFx(graph, byId, TriumphFxGuid, "Moment of Triumph"));
            burst.ComponentsArray = new BlueprintComponent[] { host.Create<CavalierTriumphBonus>("$KMC_Cavalier_Triumph_Bonus") };
            var resource = DailyUse(graph, host);
            var declare = Ability(graph, "Triumph", triumph.Icon, host);
            declare.ActionType = UnitCommand.CommandType.Free;
            // The gesture plays beside the free action, which still acts at once.
            declare.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Omni;
            declare.HasFastAnimation = true;
            declare.ResourceAssetIds = CavalierClassBlueprints.FxIds(burst.FxOnStart);
            var apply = host.Create<ContextActionApplyBuff>("$KMC_Cavalier_Triumph_Apply");
            apply.Buff = burst;
            apply.DurationValue = new ContextDurationValue { Rate = DurationRate.Rounds, DiceType = DiceType.Zero, DiceCountValue = 0, BonusValue = CavalierCockatriceRules.TriumphRounds };
            var run = host.Create<AbilityEffectRunAction>("$KMC_Cavalier_Triumph_Run");
            run.Actions = new ActionList { Actions = new GameAction[] { apply } };
            var uses = host.Create<AbilityResourceLogic>("$KMC_Cavalier_Triumph_Uses");
            uses.RequiredResource = resource;
            uses.IsSpendResource = true;
            uses.Amount = 1;
            uses.ResourceCostIncreasingFacts = new List<BlueprintUnitFact>();
            declare.ComponentsArray = new BlueprintComponent[] { run, uses, host.Create<CavalierCostlessAction>("$KMC_Cavalier_Triumph_Costless") };
            var grant = host.Create<AddFacts>("$KMC_Cavalier_Triumph_Ability");
            grant.Facts = new BlueprintUnitFact[] { declare };
            var restore = host.Create<AddAbilityResources>("$KMC_Cavalier_Triumph_Resource");
            restore.Resource = resource;
            restore.RestoreAmount = true;
            triumph.ComponentsArray = new BlueprintComponent[] { grant, restore };

            return new CavalierOrderContent(challenge, new BlueprintFeatureBase[] { braggart }, new BlueprintFeatureBase[] { glory }, new BlueprintFeatureBase[] { triumph });
        }

        private static BlueprintComponent[] NativeDisplayParts(BlueprintAbility ability) => (ability.ComponentsArray ?? new BlueprintComponent[0]).Where(part =>
            !ReferenceEquals(part, null) && (part.GetType() == typeof(AbilitySpawnFx) || part.GetType() == typeof(AbilityEffectRunAction) || part.GetType() == typeof(AbilityTargetsAround))).ToArray();

        private static BlueprintFeature Feature(CavalierClassGraph graph, string key, string text, string iconGuid, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            var feature = host.Create<BlueprintFeature>("CavalierCockatrice" + text + "Feature");
            CavalierClassBlueprints.InitializeFeature(feature, "Order.Cockatrice." + key, Text + text, CavalierClassBlueprints.BorrowedIcon(graph, byId, iconGuid, text), host);
            graph.Registered.Add(feature);
            return feature;
        }

        private static BlueprintBuff Buff(CavalierClassGraph graph, string kind, UnityEngine.Sprite icon, CavalierBlueprintHost host)
        {
            var buff = host.Create<BlueprintBuff>("CavalierCockatrice" + kind + "Buff");
            buff.AssetGuid = CavalierBlueprintIds.Guid("Order.Cockatrice." + kind + "Buff");
            buff.IsClassFeature = true;
            buff.FxOnStart = new PrefabLink();
            buff.FxOnRemove = new PrefabLink();
            buff.ResourceAssetIds = new string[0];
            CavalierClassBlueprints.Present(buff, Text + kind, icon, host);
            graph.Registered.Add(buff);
            return buff;
        }

        private static BlueprintAbility Ability(CavalierClassGraph graph, string kind, UnityEngine.Sprite icon, CavalierBlueprintHost host)
        {
            var ability = host.Create<BlueprintAbility>("CavalierCockatrice" + kind + "Ability");
            ability.AssetGuid = CavalierBlueprintIds.Guid("Order.Cockatrice." + kind + "Ability");
            ability.Type = AbilityType.Extraordinary;
            ability.Range = AbilityRange.Personal;
            ability.CanTargetSelf = true;
            ability.LocalizedDuration = host.Text(Text + kind + ".Duration");
            ability.LocalizedSavingThrow = host.Text(Text + "NoSave");
            CavalierClassBlueprints.Present(ability, Text + kind, icon, host);
            graph.Registered.Add(ability);
            return ability;
        }

        private static readonly FieldInfo MaxAmount = typeof(BlueprintAbilityResource).GetField("m_MaxAmount", BindingFlags.Instance | BindingFlags.NonPublic);

        private static BlueprintAbilityResource DailyUse(CavalierClassGraph graph, CavalierBlueprintHost host)
        {
            var resource = host.Create<BlueprintAbilityResource>("CavalierCockatriceTriumphResource");
            resource.AssetGuid = CavalierBlueprintIds.Guid("Order.Cockatrice.TriumphResource");
            resource.ComponentsArray = new BlueprintComponent[0];
            var amount = MaxAmount.GetValue(resource);
            void Set(string name, object value) => amount.GetType().GetField(name).SetValue(amount, value);
            Set("BaseValue", CavalierCockatriceRules.TriumphUsesPerDay);
            Set("Class", new BlueprintCharacterClass[0]);
            Set("Archetypes", new BlueprintArchetype[0]);
            Set("ClassDiv", new BlueprintCharacterClass[0]);
            Set("ArchetypesDiv", new BlueprintArchetype[0]);
            MaxAmount.SetValue(resource, amount);
            graph.Registered.Add(resource);
            return resource;
        }

        internal static bool Shape(CavalierClassGraph graph, CavalierOrderContent content)
        {
            T One<T>(BlueprintScriptableObject owner, int index) where T : BlueprintComponent => owner.ComponentsArray.Length > index ? owner.ComponentsArray[index] as T : null;
            if (content.Level2.Length != 1 || content.Level8.Length != 1 || content.Level15.Length != 1) return false;
            var alone = One<CavalierSoleThreatDamage>(content.Challenge, 0);
            if (content.Challenge.ComponentsArray.Length != 1 || ReferenceEquals(alone, null) || !ReferenceEquals(alone.Mark, graph.ChallengeMark) || !ReferenceEquals(alone.CavalierClass, graph.Class)) return false;

            var braggart = content.Level2[0];
            var feat = One<CavalierSuppliedFeat>(braggart, 0);
            var display = One<AddFacts>(braggart, 1)?.Facts.SingleOrDefault() as BlueprintAbility;
            var bonus = One<CavalierBraggartBonus>(braggart, 2);
            if (braggart.ComponentsArray.Length != 3 || ReferenceEquals(feat?.Feat, null) || ReferenceEquals(display, null) || ReferenceEquals(bonus?.Shaken, null) ||
                ReferenceEquals(bonus.Demoralized, null) || bonus.Demoralized.Stacking != StackingType.Summ ||
                display.ActionType != UnitCommand.CommandType.Standard || display.NeedEquipWeapons || display.ComponentsArray.Length != 3 ||
                !display.ComponentsArray.OfType<AbilityTargetsAround>().Any() ||
                !display.ComponentsArray.OfType<AbilityEffectRunAction>().Any(item => item.Actions.Actions.Length == 1 && item.Actions.Actions[0] is Demoralize act && ReferenceEquals(act.Buff, bonus.Shaken))) return false;

            if (content.Level8[0].ComponentsArray.Length != 1 || ReferenceEquals(One<CavalierStealGlory>(content.Level8[0], 0), null)) return false;

            var triumph = content.Level15[0];
            var declare = One<AddFacts>(triumph, 0)?.Facts.SingleOrDefault() as BlueprintAbility;
            var restore = One<AddAbilityResources>(triumph, 1);
            if (triumph.ComponentsArray.Length != 2 || ReferenceEquals(declare, null) || ReferenceEquals(restore, null)) return false;
            var apply = One<AbilityEffectRunAction>(declare, 0)?.Actions.Actions.SingleOrDefault() as ContextActionApplyBuff;
            var uses = One<AbilityResourceLogic>(declare, 1);
            return declare.ComponentsArray.Length == 3 && !ReferenceEquals(One<CavalierCostlessAction>(declare, 2), null) && declare.ActionType == UnitCommand.CommandType.Free && declare.Range == AbilityRange.Personal && restore.RestoreAmount &&
                !ReferenceEquals(uses, null) && uses.IsSpendResource && uses.Amount == 1 && ReferenceEquals(uses.RequiredResource, restore.Resource) &&
                !ReferenceEquals(apply, null) && !apply.Permanent && !apply.ToCaster && apply.DurationValue.Rate == DurationRate.Rounds &&
                apply.DurationValue.BonusValue.Value == CavalierCockatriceRules.TriumphRounds && apply.Buff.ComponentsArray.Length == 1 && apply.Buff.ComponentsArray[0] is CavalierTriumphBonus;
        }
    }

    internal static class CavalierCockatrice
    {
        // The mount this unit is riding now, or null; replaced only by the detached gate, which has no pairs.
        internal static Func<UnitEntityData, UnitEntityData> MountOf = MountedPatchController.MountOf;

        // Threat as Demanding Challenge reads it: hostile, conscious, able to attack and natively engaging the target from where it stands
        // (its own threatening weapon, reach, body, line of sight and the target's concealment). The native test is physical only, and the
        // native registration outlives a change of sides (Dominate Person), so hostility is read here.
        internal static bool Threatens(UnitEntityData unit, UnitEntityData target) =>
            unit.IsInGame && !unit.Destroyed && !unit.ShouldBeDestroyed && !ReferenceEquals(unit.View, null) && unit.Descriptor.State.IsConscious &&
            unit.IsEnemy(target) && !NativeActorCapability.Read(unit).CanNotAttack && unit.IsEngage(target);

        // The rider threatens the target and nobody else in the combat does; only his own current mount is ignored. A pet he is not
        // riding and another rider's mount count, the target's own companions do not threaten it.
        internal static bool IsSoleThreat(UnitEntityData rider, UnitEntityData target)
        {
            if (ReferenceEquals(target.View, null) || !Threatens(rider, target)) return false;
            var mount = MountOf(rider);
            return !CavalierChallengeService.Units.Any(unit => !ReferenceEquals(unit, null) && !ReferenceEquals(unit, rider) && !ReferenceEquals(unit, target) &&
                !ReferenceEquals(unit, mount) && unit.IsInCombat && Threatens(unit, target));
        }
    }

    // Level 1: the Challenge modifier, inside the weapon statistics of the one attack on the mark, so no attack nested in it has the bonus.
    // Weapon damage, so a critical hit multiplies it; the native stat applies the highest morale bonus.
    internal sealed class CavalierSoleThreatDamage : RuleInitiatorLogicComponent<RuleCalculateWeaponStats>
    {
        public BlueprintBuff Mark;
        public BlueprintCharacterClass CavalierClass;

        public override void OnEventAboutToTrigger(RuleCalculateWeaponStats evt)
        {
            var target = evt.AttackWithWeapon?.Target;
            if (target == null || !evt.Weapon.Blueprint.IsMelee || !ReferenceEquals(CavalierChallengeService.LiveMarkOf(Owner.Unit, Mark), target)) return;
            var value = CavalierCockatriceRules.ChallengeDamage(Owner.Progression.GetClassLevel(CavalierClass), true, CavalierCockatrice.IsSoleThreat(Owner.Unit, target));
            if (value > 0) evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalDamage.AddModifier(value, this, ModifierDescriptor.Morale));
        }

        public override void OnEventDidTrigger(RuleCalculateWeaponStats evt) { }
    }

    // Supplies a rank 1 feat while the unit has it from nowhere else. Native AddFacts cannot: on a unit that already has the feat it
    // takes the owner's own copy and removes it with itself. The copy supplied here carries this feature as its native, saved
    // Feature.Source; a later level-up pick or class feature writes its own source over it, and the copy is then that one's.
    internal sealed class CavalierSuppliedFeat : OwnedGameLogicComponent<UnitDescriptor>, IUnitLostFactHandler
    {
        public BlueprintFeature Feat;

        // Runs on activation, after a load and after a respec.
        public override void OnTurnOn() => Supply();

        // Another source that shared this copy took it with itself.
        public void HandleUnitLostFact(Fact fact)
        {
            if (fact != null && ReferenceEquals(fact.Blueprint, Feat) && !Fact.Deactivating) Supply();
        }

        private void Supply()
        {
            var features = Owner.Progression.Features;
            if (!features.HasFact(Feat)) features.AddFeature(Feat).Source = Fact.Blueprint;
        }

        public override void OnFactDeactivate()
        {
            var features = Owner.Progression.Features;
            var copy = IsReapplying ? null : features.GetFact(Feat) as Feature;
            if (copy == null || !ReferenceEquals(copy.Source, Fact.Blueprint)) return;
            if (GrantedElsewhere()) copy.Source = null;
            else features.RemoveFact(copy);
        }

        private bool GrantedElsewhere() => Owner.Progression.Features.RawFacts.Concat(Owner.Buffs.RawFacts).Any(fact => !ReferenceEquals(fact, Fact) &&
            fact.Active && !fact.Deactivating && fact.SelectComponents<AddFacts>().Any(grant => Array.IndexOf(grant.Facts, Feat) >= 0));
    }

    // Level 2: +2 morale on melee attack rolls against a demoralized foe. The native Shaken buff cannot tell a demoralization from
    // a spell or aura that applies the same buff, and one only lengthens the other, so each successful native Demoralize action leaves
    // a record on its target for its own rounds; the native Shaken buff owns the record and takes it along when it ends.
    internal sealed class CavalierBraggartBonus : RuleInitiatorLogicComponent<RuleAttackRoll>, IGlobalRulebookHandler<RuleSkillCheck>, IGlobalRulebookHandler<RuleApplyBuff>
    {
        public BlueprintBuff Shaken, Demoralized;

        private static RuleApplyBuff applied;
        private static BlueprintBuff record;

        public override void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (evt.Target == null || !Owner.Unit.IsEnemy(evt.Target)) return;
            var target = evt.Target.Descriptor;
            var value = CavalierCockatriceRules.BraggartAttack(evt.Weapon.Blueprint.IsMelee, target.Buffs.HasFact(Demoralized), target.State.HasCondition(UnitCondition.Shaken));
            if (value > 0) evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalAttackBonus.AddModifier(value, this, ModifierDescriptor.Morale));
        }

        public override void OnEventDidTrigger(RuleAttackRoll evt) { }

        // The action's own order: its Intimidate check, then, only on a success, Shaken. Whatever was applied before the check is not its.
        public void OnEventAboutToTrigger(RuleSkillCheck evt) { if (evt.StatType == StatType.CheckIntimidate) applied = null; }
        public void OnEventDidTrigger(RuleSkillCheck evt) { }
        public void OnEventAboutToTrigger(RuleApplyBuff evt) { }
        public void OnEventDidTrigger(RuleApplyBuff evt)
        {
            if (!ReferenceEquals(evt.Blueprint, Shaken)) return;
            applied = evt;
            record = Demoralized;
        }

        // Harmony postfix of the native Demoralize.RunAction, the one place that tells its Shaken from any other; no rulebook event
        // names the action. A postfix also runs when another mod replaced the action's body.
        internal static void DemoralizeRan(Demoralize action)
        {
            var evt = applied;
            applied = null;
            if (evt?.AppliedBuff == null || !ReferenceEquals(evt.Blueprint, action.Buff) ||
                !ReferenceEquals(evt.Context.ParentContext, ElementsContext.GetData<MechanicsContext.Data>()?.Context)) return;
            var mark = evt.Initiator.Descriptor.AddBuff(record, evt.Context.MaybeCaster ?? evt.Initiator, evt.Duration);
            if (mark != null) evt.AppliedBuff.StoreFact(mark);
        }
    }

    // Level 8. The response is native's own attack of opportunity, delivered through CavalierOpportunity.
    internal sealed class CavalierStealGlory : OwnedGameLogicComponent<UnitDescriptor>, IGlobalRulebookHandler<RuleAttackRoll>
    {
        // The source of an opportunity that a teamwork feat alone earned. CavalierOpportunity delivers it, but it does not go back to Steal Glory.
        private static readonly object Teamwork = new object();
        // Weak, unsaved: for whom a strike was judged, whether it is settled for him, whether a native trigger has asked for it too, and whether native
        // has answered such a trigger itself because the patches were missing.
        private sealed class Judgement { internal bool Settled, Asked, Native; }
        private static readonly ConditionalWeakTable<RuleAttackRoll, Dictionary<UnitEntityData, Judgement>> judged = new ConditionalWeakTable<RuleAttackRoll, Dictionary<UnitEntityData, Judgement>>();

        public void OnEventAboutToTrigger(RuleAttackRoll evt) { }

        public void OnEventDidTrigger(RuleAttackRoll evt) => Answers(evt, false);

        // Whether this strike is settled for this unit: its one guarded response is asked for, or it has none. asked: a native trigger asks,
        // not Steal Glory. Another unit's confirmed critical hit is settled once, by what holds at that moment. Without an opportunity
        // left it stays without one, whatever native restores before its next tick; otherwise Steal Glory, or the first native trigger
        // where Steal Glory has no say (a foe out of reach, a critical hit that goes back to Steal Glory itself), makes the one request.
        // Who delivers it and what it goes back to are two things: to Steal Glory only if Steal Glory earned it or the hit itself does.
        // Whether it earned it is judged once, while the roll is made: a foe who is an enemy or in reach only by the time of the damage
        // was neither at the hit.
        private bool Answers(RuleAttackRoll evt, bool asked)
        {
            var self = Owner.Unit;
            var target = evt.Target;
            var origin = CavalierOpportunity.OriginOf(evt);
            Judgement judgement = null;
            var known = judged.TryGetValue(evt, out var units) && units.TryGetValue(self, out judgement);
            // First: a strike that is settled stays so when the patches go in between. Its answer waits, and native's would be a second one.
            if (known && judgement.Settled)
            {
                judgement.Asked |= asked;
                return true;
            }
            if (!evt.IsCriticalConfirmed || !evt.IsHit || ReferenceEquals(evt.Initiator, self) || ReferenceEquals(target?.View, null)) return false;
            // Without both patches, never there or changed or taken off by name since, native's answer and this one would both come: a strike that is
            // judged now is native's. Asked here, for a confirmed critical hit only.
            if (!CavalierPatchPolicy.Stands(CavalierPatchPolicy.StealGlory))
            {
                if (asked) judged.GetOrCreateValue(evt)[self] = new Judgement { Native = true };
                return false;
            }
            if (known && judgement.Native) return true;
            var available = self.CombatState.CanAttackOfOpportunity;
            var earned = !known && !evt.IsTriggererd && CavalierCockatriceRules.StealsGlory(true, true, false, origin is CavalierStealGlory, !target.Descriptor.State.IsDead && self.IsEnemy(target), available, CavalierCockatrice.Threatens(self, target));
            judgement = new Judgement { Settled = !available || asked || earned, Asked = asked };
            judged.GetOrCreateValue(evt)[self] = judgement;
            // Before native is asked, the feature and the patches are looked at again: one taken off since lets a later native trigger of the same
            // strike through. An answer that also stands for a native trigger refused here is that one's and comes without them. One that native holds
            // for the same two all the same ends it (instead).
            if (judgement.Settled && available) CavalierOpportunity.Offer(earned ? this : origin as CavalierStealGlory ?? Teamwork, self, target, evt,
                () => (CavalierPatchPolicy.Stands(CavalierPatchPolicy.StealGlory) && Fact != null && Fact.Active || judgement.Asked) && CavalierCockatrice.Threatens(self, target), instead: true);
            return judgement.Settled;
        }

        // Harmony prefix of the native ForceAttackOfOpportunity: native triggers for the same strike (Outflank, Seize the Moment,
        // Opportunist on its damage) call it one after another, before or after this feature, and no event lets a handler see or stop them.
        // Another unit's critical hit is settled once for a unit with Steal Glory and only through CavalierOpportunity: whichever of them
        // comes first makes that one request, and none is worked off from the native queue, which can spend two opportunities and deliver
        // one. Everything else stays native: any other strike, another target, a combat maneuver, no strike at all, every other unit.
        // What native then gives because of an attack that goes back to Steal Glory is only noted (CavalierOpportunity.Follow).
        internal static bool Admits(UnitEntityData attacker, UnitEntityData target)
        {
            if (!Passes(attacker, target)) return false;
            CavalierOpportunity.Listing(attacker, target);
            return true;
        }

        private static bool Passes(UnitEntityData attacker, UnitEntityData target)
        {
            var strike = Strike(Rulebook.CurrentContext);
            if (strike == null || !ReferenceEquals(strike.Target, target)) return true;
            var glory = attacker?.Descriptor?.Progression.Features.RawFacts.Where(fact => fact.Active).Select(fact => fact.Get<CavalierStealGlory>()).FirstOrDefault(part => part != null);
            if (glory?.Answers(strike, true) == true)
            {
                CavalierOpportunity.Stand(attacker, target);
                return false;
            }
            if (CavalierOpportunity.OriginOf(strike) is CavalierStealGlory origin) CavalierOpportunity.Follow(origin, attacker, target);
            return true;
        }

        // The innermost strike under way; none inside a maneuver. The stack is native's list: read from its top, it is rarely read far.
        private static RuleAttackRoll Strike(RulebookEventContext context)
        {
            var stack = context.EventStack as IList<RulebookEvent> ?? context.EventStack.ToList();
            for (var i = stack.Count - 1; i >= 0 && !(stack[i] is RuleCombatManeuver); i--)
                if (CavalierOpportunity.IsStrike(stack[i], out var strike)) return strike;
            return null;
        }
    }

    // On a free action ability: in real time native charges the Free slot the same three seconds of movement as a move action. The native
    // exemption is set once the command has acted, before native charges it, so its start keeps every native condition and nothing
    // already spent changes.
    internal sealed class CavalierCostlessAction : BlueprintComponent
    {
        internal static void Acted(UnitUseAbility command)
        {
            if (command.Type == UnitCommand.CommandType.Free && !ReferenceEquals(command.Spell?.Blueprint?.GetComponent<CavalierCostlessAction>(), null)) command.IgnoreCooldown();
        }
    }

    // Level 15: one round of +C competence, C taken once when the moment begins, and confirmed threats for the Cavalier himself.
    internal sealed class CavalierTriumphBonus : BuffLogic, IInitiatorRulebookHandler<RuleSkillCheck>, IInitiatorRulebookHandler<RuleAttackRoll>
    {
        private static readonly StatType[] Stats = StatTypeHelper.Skills.Concat(StatTypeHelper.Saves)
            .Concat(new[] { StatType.AC, StatType.AdditionalAttackBonus, StatType.AdditionalDamage }).ToArray();

        [JsonProperty] private bool m_Taken;
        [JsonProperty] private int m_Bonus;
        private readonly List<ModifiableValue.Modifier> modifiers = new List<ModifiableValue.Modifier>();

        public override void OnFactActivate()
        {
            if (m_Taken) return;
            m_Taken = true;
            m_Bonus = CavalierCockatriceRules.TriumphBonus(Owner.Stats.Charisma.Bonus);
        }

        public override void OnTurnOn()
        {
            if (m_Bonus > 0) modifiers.AddRange(Stats.Select(stat => Owner.Stats.GetStat(stat).AddModifier(m_Bonus, this, ModifierDescriptor.Competence)));
        }

        public override void OnTurnOff()
        {
            modifiers.ForEach(modifier => modifier.Remove());
            modifiers.Clear();
        }

        // A skill check reads its skill; an ability check has no modifiable bonus of its own, so the check itself carries it.
        public void OnEventAboutToTrigger(RuleSkillCheck evt)
        {
            if (m_Bonus > 0 && evt.StatType.IsAttribute()) evt.Bonus.AddModifier(m_Bonus, this, ModifierDescriptor.Competence);
        }

        public void OnEventDidTrigger(RuleSkillCheck evt) { }

        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            if (CavalierCockatriceRules.ConfirmsThreat(evt.AutoHit)) evt.AutoCriticalConfirmation = true;
        }

        public void OnEventDidTrigger(RuleAttackRoll evt) { }
    }
}
