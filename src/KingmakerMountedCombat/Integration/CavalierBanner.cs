using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Spells;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Enums;
using Kingmaker.PubSubSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components.AreaEffects;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Buffs.Components;
using Kingmaker.UnitLogic.Mechanics;
using Kingmaker.Utility;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    internal static class CavalierBannerBlueprints
    {
        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.Banner.Name", "Banner" },
            { "KMC.Cavalier.Banner.Description", "At 5th level, while the cavalier is conscious, he and all allies within 60 feet who can see him gain a +2 morale bonus on saving throws against fear and a +1 morale bonus on attack rolls made as part of a charge. These bonuses increase by 1 at 10th level and every five levels thereafter. The cavalier does not need to be mounted or carry a banner. A mount's attack at the end of its rider's charge does not gain the bonus on attack rolls." },
            { "KMC.Cavalier.GreaterBanner.Name", "Greater Banner" },
            { "KMC.Cavalier.GreaterBanner.Description", "At 14th level, the cavalier and all allies who gain the bonuses of his banner also gain a +2 morale bonus on saving throws against charm and compulsion effects." },
            { "KMC.Cavalier.BannerEffect.Name", "Banner" },
            { "KMC.Cavalier.BannerEffect.Description", "This character gains a morale bonus on saving throws against fear and on attack rolls made as part of a charge while the cavalier is conscious, in sight and within 60 feet. A mount's attack at the end of its rider's charge does not gain the bonus on attack rolls. If the cavalier has Greater Banner, the character also gains a +2 morale bonus on saving throws against charm and compulsion effects." },
        };

        // The native Aura of Courage effect (a permanent ally aura against fear): its icon is shown for the Banner and its members. No
        // native class has an icon, so the Fighter's, which the first live run showed to be empty, cannot be borrowed.
        internal const string IconDonorGuid = "1044ac71f6200f84bbfbcfa2bcb3bd66";

        // A missing donor leaves the Banner without an icon and is reported; never a registration refusal.
        private static UnityEngine.Sprite BorrowedIcon(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId)
        {
            byId.TryGetValue(IconDonorGuid, out var donor);
            var icon = (donor as BlueprintUnitFact)?.Icon;
            if (ReferenceEquals(icon, null)) graph.Warnings.Add("the native aura " + IconDonorGuid + " has no icon to borrow; the Banner shows none");
            return icon;
        }

        internal static void Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            var icon = BorrowedIcon(graph, byId);
            var effect = host.Create<BlueprintBuff>("CavalierBannerEffectBuff");
            effect.AssetGuid = CavalierBlueprintIds.Guid("Banner.EffectBuff");
            effect.Stacking = StackingType.Stack;
            effect.IsClassFeature = true;
            effect.FxOnStart = new PrefabLink();
            effect.FxOnRemove = new PrefabLink();
            effect.ResourceAssetIds = new string[0];
            var bonus = host.Create<CavalierBannerBonus>("$KMC_Cavalier_Banner_Bonus");
            bonus.CavalierClass = graph.Class;
            effect.ComponentsArray = new BlueprintComponent[] { bonus };
            CavalierClassBlueprints.Present(effect, "KMC.Cavalier.BannerEffect", icon, host);

            var area = host.Create<BlueprintAbilityAreaEffect>("CavalierBannerArea");
            area.AssetGuid = CavalierBlueprintIds.Guid("Banner.Area");
            area.Shape = AreaEffectShape.Cylinder;
            area.Size = CavalierBannerRules.RangeFeet.Feet();
            area.AffectEnemies = false;
            area.AggroEnemies = false;
            area.SpellResistance = false;
            // No ring is drawn: Kingmaker 2.1.7b has no native 60-foot area ring (its Aura of Greater Courage area has none, and the
            // native aura rings are 20 or 30 feet, which would misstate the range). Members show the Banner effect's own icon.
            area.Fx = new PrefabLink();
            var member = host.Create<AbilityAreaEffectBuff>("$KMC_Cavalier_Banner_Member");
            member.Buff = effect;
            // Only the source's allies (the source included) receive the member buff; the bonus re-checks per rule.
            var ally = host.Create<Kingmaker.UnitLogic.Mechanics.Conditions.ContextConditionIsAlly>("$KMC_Cavalier_Banner_Ally");
            member.Condition = new Kingmaker.ElementsSystem.ConditionsChecker { Conditions = new Kingmaker.ElementsSystem.Condition[] { ally } };
            area.ComponentsArray = new BlueprintComponent[] { member };
            bonus.BannerArea = area;

            var aura = host.Create<BlueprintBuff>("CavalierBannerAuraBuff");
            aura.AssetGuid = CavalierBlueprintIds.Guid("Banner.AuraBuff");
            aura.Stacking = StackingType.Replace;
            aura.IsClassFeature = true;
            aura.FxOnStart = new PrefabLink();
            aura.FxOnRemove = new PrefabLink();
            aura.ResourceAssetIds = new string[0];
            var spawn = host.Create<AddAreaEffect>("$KMC_Cavalier_Banner_Area");
            spawn.AreaEffect = area;
            aura.ComponentsArray = new BlueprintComponent[] { spawn };
            CavalierClassBlueprints.Present(aura, "KMC.Cavalier.Banner", icon, host);
            // Hidden as the native Aura of Courage's own buff is: the source shows only its member effect, one Banner icon.
            var flags = typeof(BlueprintBuff).GetField("m_Flags", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (flags != null && flags.FieldType.IsEnum) flags.SetValue(aura, Enum.Parse(flags.FieldType, "HiddenInUi"));
            if (!aura.IsHiddenInUI) graph.Warnings.Add("the Banner aura's own buff could not be hidden; its source shows two Banner icons");

            var feature = host.Create<BlueprintFeature>("CavalierBannerFeature");
            CavalierClassBlueprints.InitializeFeature(feature, "Banner.Feature", "KMC.Cavalier.Banner", icon, host);
            var conscious = host.Create<AuraFeatureComponent>("$KMC_Cavalier_Banner_Aura");
            conscious.Buff = aura;
            feature.ComponentsArray = new BlueprintComponent[] { conscious };
            var greater = host.Create<BlueprintFeature>("CavalierGreaterBannerFeature");
            CavalierClassBlueprints.InitializeFeature(greater, "GreaterBanner.Feature", "KMC.Cavalier.GreaterBanner", icon, host);
            greater.ComponentsArray = new BlueprintComponent[0];
            bonus.GreaterBanner = greater;

            graph.Banner = feature; graph.GreaterBanner = greater; graph.BannerAura = aura; graph.BannerArea = area; graph.BannerEffect = effect;
            graph.Registered.Add(feature); graph.Registered.Add(greater); graph.Registered.Add(aura); graph.Registered.Add(area); graph.Registered.Add(effect);
        }

        // The Banner contract: the level 5 feature keeps the aura on its conscious owner (native AuraFeatureComponent); the aura spawns the
        // 60-foot area; the area gives each member one effect buff per source; Greater Banner at 14 carries no logic of its own (the
        // effect reads the source's level).
        internal static bool Shape(CavalierClassGraph graph)
        {
            var feature = graph.Banner; var greater = graph.GreaterBanner; var aura = graph.BannerAura; var area = graph.BannerArea; var effect = graph.BannerEffect;
            if (feature == null || greater == null || aura == null || area == null || effect == null) return false;
            var keep = feature.ComponentsArray.OfType<AuraFeatureComponent>().ToArray();
            var spawn = aura.ComponentsArray.OfType<AddAreaEffect>().ToArray();
            var member = area.ComponentsArray.OfType<AbilityAreaEffectBuff>().ToArray();
            var bonus = effect.ComponentsArray.OfType<CavalierBannerBonus>().ToArray();
            var levels = graph.Progression.LevelEntries;
            return feature.ComponentsArray.Length == 1 && keep.Length == 1 && ReferenceEquals(keep[0].Buff, aura) &&
                aura.ComponentsArray.Length == 1 && spawn.Length == 1 && ReferenceEquals(spawn[0].AreaEffect, area) &&
                area.Shape == AreaEffectShape.Cylinder && Math.Abs(area.Size.Value - CavalierBannerRules.RangeFeet) < 0.001f && !area.AffectEnemies && !area.AggroEnemies &&
                area.ComponentsArray.Length == 1 && member.Length == 1 && ReferenceEquals(member[0].Buff, effect) &&
                member[0].Condition?.Conditions?.Length == 1 && member[0].Condition.Conditions[0] is Kingmaker.UnitLogic.Mechanics.Conditions.ContextConditionIsAlly &&
                effect.Stacking == StackingType.Stack && effect.ComponentsArray.Length == 1 && bonus.Length == 1 && ReferenceEquals(bonus[0].CavalierClass, graph.Class) &&
                ReferenceEquals(bonus[0].GreaterBanner, greater) && ReferenceEquals(bonus[0].BannerArea, area) &&
                greater.ComponentsArray.Length == 0 &&
                levels.Sum(e => e.Features.Count(f => ReferenceEquals(f, feature))) == 1 && levels[CavalierBannerRules.BannerLevel - 1].Features.Contains(feature) &&
                levels.Sum(e => e.Features.Count(f => ReferenceEquals(f, greater))) == 1 && levels[CavalierBannerRules.GreaterBannerLevel - 1].Features.Contains(greater);
        }

    }

    // Banner membership is the native 60-foot area around a conscious source (AuraFeatureComponent removes the aura while the source is
    // unconscious or dead). On each rule the member must still be the source's ally and able to see it (not blinded, the source itself
    // included; an invisible source only with See Invisibility, except by itself), and the area that gave the effect must still be live:
    // a dismissed source's ended area leaves its effects on the units that left with it, and they return until the engine next removes
    // the buffs of missing areas (UnitBuffsController.Activate). Morale stacking is native: this
    // adds one morale modifier per rule; the engine applies the highest morale value among all sources once.
    internal sealed class CavalierBannerBonus : BuffLogic, IInitiatorRulebookHandler<RuleSavingThrow>, IInitiatorRulebookHandler<RuleAttackRoll>
    {
        public BlueprintCharacterClass CavalierClass;
        public BlueprintFeature GreaterBanner;
        public BlueprintAbilityAreaEffect BannerArea;

        // The native area this effect came from (saved with the effect and the area): present, not ended, the Banner's and its source's.
        private bool AreaLive(UnitEntityData source)
        {
            var id = Buff.SourceAreaEffectId;
            var area = string.IsNullOrEmpty(id) ? null : Kingmaker.Game.Instance.State.AreaEffects[id];
            return area != null && !area.IsEnded && ReferenceEquals(area.Blueprint, BannerArea) && ReferenceEquals(area.Context?.MaybeCaster, source);
        }

        private int SourceLevel(out UnitEntityData source)
        {
            source = Context?.MaybeCaster;
            if (source?.Descriptor == null || !AreaLive(source)) return 0;
            var state = source.Descriptor.State;
            var conscious = state.IsConscious && !state.HasCondition(UnitCondition.Sleeping) && !state.HasCondition(UnitCondition.Unconscious);
            var self = ReferenceEquals(Owner.Unit, source);
            // The charter's "allies who can see it" applies to every recipient, the source included: a blinded source gains nothing
            // from its own Banner, while its sighted allies still do (the source's own blindness never decides an ally's benefit).
            var sees = CavalierBannerRules.CanSee(Owner.State.HasCondition(UnitCondition.Blindness), self, state.HasCondition(UnitCondition.Invisible),
                Owner.State.HasCondition(UnitCondition.SeeInvisibility));
            if (!CavalierBannerRules.Benefits(conscious, self || Owner.Unit.IsAlly(source), !sees)) return 0;
            return source.Descriptor.Progression.GetClassLevel(CavalierClass);
        }

        public void OnEventAboutToTrigger(RuleSavingThrow evt)
        {
            var level = SourceLevel(out _);
            var descriptor = evt.Reason?.Context?.SpellDescriptor ?? SpellDescriptor.None;
            var greater = level > 0 && Context.MaybeCaster.Descriptor.Progression.Features.HasFact(GreaterBanner);
            var value = CavalierBannerRules.SaveBonus(level, (descriptor & SpellDescriptor.Fear) != 0,
                (descriptor & (SpellDescriptor.Charm | SpellDescriptor.Compulsion)) != 0, greater);
            if (value <= 0) return;
            evt.AddTemporaryModifier(evt.Initiator.Stats.SaveWill.AddModifier(value, this, ModifierDescriptor.Morale));
            evt.AddTemporaryModifier(evt.Initiator.Stats.SaveReflex.AddModifier(value, this, ModifierDescriptor.Morale));
            evt.AddTemporaryModifier(evt.Initiator.Stats.SaveFortitude.AddModifier(value, this, ModifierDescriptor.Morale));
        }

        public void OnEventDidTrigger(RuleSavingThrow evt) { }

        // Scoped to the attack roll itself (its temporary modifier ends with the roll), so an on-hit maneuver of the same attack never
        // sees it; the charge identity is the native weapon rule's.
        public void OnEventAboutToTrigger(RuleAttackRoll evt)
        {
            var attack = evt.RuleAttackWithWeapon;
            if (attack == null) return;
            var level = SourceLevel(out _);
            var value = CavalierBannerRules.ChargeAttackBonus(level, attack.IsCharge, attack.IsAttackOfOpportunity, level > 0, true);
            if (value <= 0) return;
            evt.AddTemporaryModifier(evt.Initiator.Stats.AdditionalAttackBonus.AddModifier(value, this, ModifierDescriptor.Morale));
        }

        public void OnEventDidTrigger(RuleAttackRoll evt) { }
    }
}
