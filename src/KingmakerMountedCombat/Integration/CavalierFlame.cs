using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 07: Order of the Flame. Glorious Challenge (level 1) is the order's Challenge modifier.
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
        };

        // Native abilities whose icons are borrowed (both have one in 2.1.7b): Challenge Evil.
        internal const string GloriousIconGuid = "57aae1aa36b8022479e1cd39f3a85ef9";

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

            var chain = host.Create<CavalierGloriousChain>("$KMC_Cavalier_Flame_Chain");
            chain.Mark = graph.ChallengeMark; chain.Offer = offer; chain.Spree = spree;
            return new CavalierOrderContent(Feature(graph, "Glorious", "Order.Flame.Challenge", glorious, host, Grant(host, "Glorious", next), chain),
                new BlueprintFeatureBase[0], new BlueprintFeatureBase[0], new BlueprintFeatureBase[0]);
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

        internal static bool Shape(CavalierClassGraph graph, CavalierOrderContent content)
        {
            var parts = content.Challenge.ComponentsArray;
            var next = parts.Length == 2 ? (parts[0] as AddFacts)?.Facts.Single() as BlueprintAbility : null;
            var logic = next?.ComponentsArray.Single() as CavalierGloriousLogic;
            return logic != null && next.ActionType == UnitCommand.CommandType.Swift && next.CanTargetEnemies && !next.CanTargetFriends && !next.CanTargetSelf &&
                parts[1] is CavalierGloriousChain chain && ReferenceEquals(logic.Mark, graph.ChallengeMark) && ReferenceEquals(chain.Mark, graph.ChallengeMark) &&
                ReferenceEquals(chain.Offer, logic.Offer) && ReferenceEquals(chain.Spree, logic.Spree) && logic.Offer.Stacking == StackingType.Replace &&
                logic.Offer.ComponentsArray.Single() is CavalierGloriousOffer && logic.Spree.Stacking == StackingType.Replace &&
                logic.Spree.ComponentsArray.Single() is CavalierGloriousSpree spree && ReferenceEquals(spree.Mark, graph.ChallengeMark);
        }
    }
}
