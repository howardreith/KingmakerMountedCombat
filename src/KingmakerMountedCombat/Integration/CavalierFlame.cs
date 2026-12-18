using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.ActivatableAbilities;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.UnitLogic.Mechanics.Actions;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 07: Order of the Flame. Glorious Challenge (level 1) is the order's Challenge modifier (CavalierGlorious.cs);
    // Foolhardy Rush, Daunting Success and Blaze of Glory follow at 2, 8 and 15 (CavalierBlaze.cs).
    internal static class CavalierFlameBlueprints
    {
        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.Flame.Glorious.Name", "Glorious Challenge" },
            { "KMC.Cavalier.Flame.Glorious.Description", "When the cavalier himself brings down the target of his challenge with an attack, he can challenge another foe within 15 feet as a swift action without spending a daily use. He must choose a foe that was already within 15 feet and in sight when the first one fell, and must do so before the end of his next turn (within 6 seconds in real time). Each such challenge in a row adds a cumulative +2 morale bonus on melee damage rolls against the new target and a cumulative -2 penalty to Armor Class. The chain ends when the offer lapses, the challenge ends in any other way, or the cavalier issues an ordinary challenge." },
            { "KMC.Cavalier.Flame.Offer.Name", "Glorious Challenge Offered" },
            { "KMC.Cavalier.Flame.Offer.Description", "The cavalier has brought down the target of his challenge. Until the end of his next turn (6 seconds in real time) he can use Glorious Challenge on another foe that was within 15 feet." },
            { "KMC.Cavalier.Flame.Spree.Name", "Glorious Challenge" },
            { "KMC.Cavalier.Flame.Spree.Description", "The cavalier deals +2 damage on melee attacks against the target of his challenge (morale bonus) and takes a -2 penalty to Armor Class for each glorious challenge in a row." },
            { "KMC.Cavalier.Flame.Continue.Duration", "Until the target falls or the combat ends" },
            { "KMC.Cavalier.Flame.Rush.Name", "Foolhardy Rush" },
            { "KMC.Cavalier.Flame.Rush.Description", "At 2nd level, whenever the cavalier rolls a natural 11 or higher on an initiative check, he is not flat-footed merely because he has not acted yet, and his speed (or that of his mount while he rides) increases by 10 feet for the first move of his first turn (within the first 6 seconds in real time). He can still be caught flat-footed for any other reason." },
            { "KMC.Cavalier.Flame.Daunting.Name", "Daunting Success" },
            { "KMC.Cavalier.Flame.Daunting.Description", "At 8th level, once per combat when the cavalier confirms a critical hit with a melee attack, he can attempt to demoralize each enemy within 15 feet that can see him as an immediate action. Turn on the Daunting Success toggle to do this automatically at the first opportunity." },
            { "KMC.Cavalier.Flame.DauntingToggle.Name", "Daunting Success" },
            { "KMC.Cavalier.Flame.DauntingToggle.Description", "When the cavalier confirms a critical hit with a melee attack, he spends an immediate action to attempt to demoralize each enemy within 15 feet that can see him, once per combat." },
            { "KMC.Cavalier.Flame.Blaze.Name", "Blaze of Glory" },
            { "KMC.Cavalier.Flame.Blaze.Description", "At 15th level, once per combat as a standard action, the cavalier throws himself into the fight for a number of rounds equal to his Charisma modifier (minimum 1). His speed, or that of his mount while he rides, increases by 10 feet, his mount is not slowed by difficult terrain when it charges, and he gains a +4 bonus instead of +2 on the first melee attack roll of a charge, even on foot. This does not stack with Cavalier's Charge. A charge on foot still cannot begin in difficult terrain." },
            { "KMC.Cavalier.Flame.Blaze.Duration", "1 round per point of Charisma modifier (minimum 1)" },
        };

        // Native abilities whose icons are borrowed (each has one in 2.1.7b): Challenge Evil, Expeditious Retreat and Fire Storm. The
        // native Demoralize (Persuasion) ability supplies both the icon and the action of Daunting Success.
        internal const string GloriousIconGuid = "57aae1aa36b8022479e1cd39f3a85ef9";
        internal const string RushIconGuid = "4f8181e7a7f1d904fbaea64220e83379";
        internal const string BlazeIconGuid = "e3d0dfe1c8527934294f241e0ae96a8d";
        internal const string DemoralizeGuid = "7d2233c3b7a0b984ba058a83b736e6ac";

        internal static CavalierOrderContent Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            var glorious = CavalierClassBlueprints.BorrowedIcon(graph, byId, GloriousIconGuid, "Glorious Challenge");
            var offer = NewBuff(graph, "Offer", "Order.Flame.OfferBuff", "Offer", glorious, host);
            offer.ComponentsArray = new BlueprintComponent[] { host.Create<CavalierGloriousOffer>("$KMC_Cavalier_Flame_Offer") };
            var spree = NewBuff(graph, "Spree", "Order.Flame.GloriousBuff", "Spree", glorious, host);
            var adjust = host.Create<CavalierGloriousSpree>("$KMC_Cavalier_Flame_Spree");
            adjust.Mark = graph.ChallengeMark;
            spree.ComponentsArray = new BlueprintComponent[] { adjust };

            var next = NewAbility(graph, "Continue", "Order.Flame.ContinueAbility", "Glorious", glorious, UnitCommand.CommandType.Swift, host);
            next.Range = AbilityRange.Long;
            next.CanTargetEnemies = true;
            next.LocalizedDuration = host.Text("KMC.Cavalier.Flame.Continue.Duration");
            var logic = host.Create<CavalierGloriousLogic>("$KMC_Cavalier_Flame_Continue");
            logic.Mark = graph.ChallengeMark; logic.Offer = offer; logic.Spree = spree;
            next.ComponentsArray = new BlueprintComponent[] { logic };

            // The fight's used-up marker, shared by the three later abilities: hidden, and kept through death.
            var combat = NewBuff(graph, "Combat", "Order.Flame.CombatBuff", "Glorious", glorious, host);
            var flags = typeof(BlueprintBuff).GetField("m_Flags", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            flags?.SetValue(combat, Enum.Parse(flags.FieldType, "HiddenInUi, StayOnDeath"));
            if (!combat.IsHiddenInUI || !combat.StayOnDeath) graph.Warnings.Add("the Order of the Flame's combat marker could not be hidden and kept through death");
            combat.ComponentsArray = new BlueprintComponent[] { host.Create<CavalierFlameCombat>("$KMC_Cavalier_Flame_Combat") };

            var chain = host.Create<CavalierGloriousChain>("$KMC_Cavalier_Flame_Chain");
            chain.Mark = graph.ChallengeMark; chain.Offer = offer; chain.Spree = spree;
            return new CavalierOrderContent(Feature(graph, "Glorious", "Order.Flame.Challenge", glorious, host, Grant(host, "Glorious", next), chain),
                new BlueprintFeatureBase[] { Rush(graph, byId, combat, host) }, new BlueprintFeatureBase[] { Daunting(graph, byId, combat, host) },
                new BlueprintFeatureBase[] { Blaze(graph, byId, combat, host) });
        }

        private static BlueprintFeature Rush(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, BlueprintBuff combat, CavalierBlueprintHost host)
        {
            var icon = CavalierClassBlueprints.BorrowedIcon(graph, byId, RushIconGuid, "Foolhardy Rush");
            var buff = NewBuff(graph, "Rush", "Order.Flame.RushBuff", "Rush", icon, host);
            buff.ComponentsArray = new BlueprintComponent[] { host.Create<CavalierRush>("$KMC_Cavalier_Flame_Rush") };
            var start = host.Create<CavalierFoolhardyRush>("$KMC_Cavalier_Flame_Initiative");
            start.Rush = buff; start.Combat = combat;
            return Feature(graph, "Rush", "Order.Flame.Ability2", icon, host, start);
        }

        private static BlueprintFeature Daunting(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, BlueprintBuff combat, CavalierBlueprintHost host)
        {
            var donor = CavalierClassBlueprints.Require<BlueprintAbility>(byId, DemoralizeGuid, "Demoralize ability (Order of the Flame)", host, graph);
            var action = donor.ComponentsArray.OfType<AbilityEffectRunAction>().FirstOrDefault()?.Actions;
            if (action?.Actions?.Length != 1 || !(action.Actions[0] is Demoralize))
                throw new InvalidOperationException("Cavalier was not registered: the native Demoralize ability " + DemoralizeGuid + " does not hold its one demoralize action; nothing was changed.");
            var icon = CavalierClassBlueprints.BorrowedIcon(graph, byId, DemoralizeGuid, "Daunting Success");
            var preference = NewBuff(graph, "Daunting", "Order.Flame.DauntingBuff", "DauntingToggle", icon, host);
            if (!CavalierClassBlueprints.Hide(preference)) graph.Warnings.Add("the Daunting Success preference buff could not be hidden; it shows beside its toggle");
            var toggle = host.Create<BlueprintActivatableAbility>("CavalierFlameDauntingToggle");
            toggle.AssetGuid = CavalierBlueprintIds.Guid("Order.Flame.DauntingToggle");
            toggle.Buff = preference;
            toggle.Group = ActivatableAbilityGroup.None;
            toggle.IsOnByDefault = false;
            toggle.DeactivateImmediately = true;
            toggle.ActivationType = AbilityActivationType.Immediately;
            toggle.ResourceAssetIds = new string[0];
            toggle.ComponentsArray = new BlueprintComponent[0];
            CavalierClassBlueprints.Present(toggle, "KMC.Cavalier.Flame.DauntingToggle", icon, host);
            graph.Registered.Add(toggle);
            var react = host.Create<CavalierDauntingSuccess>("$KMC_Cavalier_Flame_Daunting");
            react.Preference = preference; react.Combat = combat; react.Demoralize = action;
            return Feature(graph, "Daunting", "Order.Flame.Ability8", icon, host, Grant(host, "Daunting", toggle), react);
        }

        private static BlueprintFeature Blaze(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, BlueprintBuff combat, CavalierBlueprintHost host)
        {
            var icon = CavalierClassBlueprints.BorrowedIcon(graph, byId, BlazeIconGuid, "Blaze of Glory");
            var buff = NewBuff(graph, "Blaze", "Order.Flame.BlazeBuff", "Blaze", icon, host);
            buff.ComponentsArray = new BlueprintComponent[] { host.Create<CavalierBlaze>("$KMC_Cavalier_Flame_Blaze") };
            var ability = NewAbility(graph, "Blaze", "Order.Flame.BlazeAbility", "Blaze", icon, UnitCommand.CommandType.Standard, host);
            ability.Range = AbilityRange.Personal;
            ability.CanTargetSelf = true;
            ability.LocalizedDuration = host.Text("KMC.Cavalier.Flame.Blaze.Duration");
            var logic = host.Create<CavalierBlazeLogic>("$KMC_Cavalier_Flame_BlazeLogic");
            logic.Blaze = buff; logic.Combat = combat;
            ability.ComponentsArray = new BlueprintComponent[] { logic };
            return Feature(graph, "Blaze", "Order.Flame.Ability15", icon, host, Grant(host, "Blaze", ability));
        }

        private static BlueprintFeature Feature(CavalierClassGraph graph, string name, string key, UnityEngine.Sprite icon, CavalierBlueprintHost host, params BlueprintComponent[] components)
        {
            var feature = host.Create<BlueprintFeature>("CavalierFlame" + name + "Feature");
            CavalierClassBlueprints.InitializeFeature(feature, key, "KMC.Cavalier.Flame." + name, icon, host);
            feature.ComponentsArray = components;
            graph.Registered.Add(feature);
            return feature;
        }

        private static AddFacts Grant(CavalierBlueprintHost host, string name, BlueprintUnitFact fact)
        {
            var grant = host.Create<AddFacts>("$KMC_Cavalier_Flame_" + name + "_Facts");
            grant.Facts = new[] { fact };
            return grant;
        }

        private static BlueprintBuff NewBuff(CavalierClassGraph graph, string name, string key, string text, UnityEngine.Sprite icon, CavalierBlueprintHost host)
        {
            var buff = host.Create<BlueprintBuff>("CavalierFlame" + name + "Buff");
            buff.AssetGuid = CavalierBlueprintIds.Guid(key);
            buff.Stacking = StackingType.Replace;
            buff.IsClassFeature = true;
            buff.FxOnStart = new PrefabLink();
            buff.FxOnRemove = new PrefabLink();
            buff.ResourceAssetIds = new string[0];
            CavalierClassBlueprints.Present(buff, "KMC.Cavalier.Flame." + text, icon, host);
            graph.Registered.Add(buff);
            return buff;
        }

        private static BlueprintAbility NewAbility(CavalierClassGraph graph, string name, string key, string text, UnityEngine.Sprite icon, UnitCommand.CommandType action, CavalierBlueprintHost host)
        {
            var ability = host.Create<BlueprintAbility>("CavalierFlame" + name + "Ability");
            ability.AssetGuid = CavalierBlueprintIds.Guid(key);
            ability.Type = AbilityType.Extraordinary;
            ability.CanTargetPoint = ability.CanTargetEnemies = ability.CanTargetFriends = ability.CanTargetSelf = ability.SpellResistance = false;
            ability.LocalizedSavingThrow = host.Text("KMC.Cavalier.Challenge.SavingThrow");
            ability.ActionType = action;
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Immediate;
            ability.HasFastAnimation = true;
            ability.ResourceAssetIds = new string[0];
            CavalierClassBlueprints.Present(ability, "KMC.Cavalier.Flame." + text, icon, host);
            graph.Registered.Add(ability);
            return ability;
        }

        private static BlueprintFeature Only(BlueprintFeatureBase[] features) => features.Length == 1 ? features[0] as BlueprintFeature : null;

        internal static bool Shape(CavalierClassGraph graph, CavalierOrderContent content)
        {
            var parts = content.Challenge.ComponentsArray;
            var next = parts.Length == 2 ? (parts[0] as AddFacts)?.Facts.Single() as BlueprintAbility : null;
            var logic = next?.ComponentsArray.Single() as CavalierGloriousLogic;
            var rush = Only(content.Level2)?.ComponentsArray.Single() as CavalierFoolhardyRush;
            var reaction = Only(content.Level8)?.ComponentsArray;
            var react = reaction?.Length == 2 ? reaction[1] as CavalierDauntingSuccess : null;
            var toggle = react == null ? null : (reaction[0] as AddFacts)?.Facts.Single() as BlueprintActivatableAbility;
            var blaze = (Only(content.Level15)?.ComponentsArray.Single() as AddFacts)?.Facts.Single() as BlueprintAbility;
            var burn = blaze?.ComponentsArray.Single() as CavalierBlazeLogic;
            if (rush == null || toggle == null || burn == null) return false;
            var combat = rush.Combat;
            return combat.StayOnDeath && combat.ComponentsArray.Single() is CavalierFlameCombat && ReferenceEquals(react.Combat, combat) && ReferenceEquals(burn.Combat, combat) &&
                rush.Rush.ComponentsArray.Single() is CavalierRush && ReferenceEquals(toggle.Buff, react.Preference) && !toggle.IsOnByDefault && !toggle.OnlyInCombat &&
                toggle.Group == ActivatableAbilityGroup.None && react.Demoralize.Actions.Single() is Demoralize &&
                blaze.ActionType == UnitCommand.CommandType.Standard && blaze.CanTargetSelf && !blaze.CanTargetEnemies && burn.Blaze.ComponentsArray.Single() is CavalierBlaze &&
                logic != null && next.ActionType == UnitCommand.CommandType.Swift && next.CanTargetEnemies && !next.CanTargetFriends && !next.CanTargetSelf &&
                parts[1] is CavalierGloriousChain chain && ReferenceEquals(logic.Mark, graph.ChallengeMark) && ReferenceEquals(chain.Mark, graph.ChallengeMark) &&
                ReferenceEquals(chain.Offer, logic.Offer) && ReferenceEquals(chain.Spree, logic.Spree) && logic.Offer.Stacking == StackingType.Replace &&
                logic.Offer.ComponentsArray.Single() is CavalierGloriousOffer && logic.Spree.Stacking == StackingType.Replace &&
                logic.Spree.ComponentsArray.Single() is CavalierGloriousSpree spree && ReferenceEquals(spree.Mark, graph.ChallengeMark);
        }
    }
}
