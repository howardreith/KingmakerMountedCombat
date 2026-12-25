using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ElementsSystem;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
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
            { "KMC.Cavalier.Flame.Glorious.Description", "When the cavalier's own attack, including its splash damage, reduces the target of his challenge to 0 or fewer hit points, he can challenge another foe within 15 feet as a swift action without expending a daily use. The foe must have been in sight and within 15 feet when the first target fell. He must issue the challenge before the end of his next turn.\nFor each such challenge in a row, he gains a cumulative +2 morale bonus on melee damage rolls against the new target and takes a cumulative -2 penalty to Armor Class, in addition to the normal penalty of Challenge. The bonus and penalty end when the challenge ends without another glorious challenge, or when he issues an ordinary challenge.\nIn real-time play, he has 6 seconds to issue the next challenge." },
            { "KMC.Cavalier.Flame.Offer.Name", "Glorious Challenge Offered" },
            { "KMC.Cavalier.Flame.Offer.Description", "The cavalier can use Glorious Challenge on another foe that was within 15 feet when the target of his challenge fell. This lasts until the end of his next turn, or for 6 seconds in real-time play." },
            { "KMC.Cavalier.Flame.Spree.Name", "Glorious Challenge" },
            { "KMC.Cavalier.Flame.Spree.Description", "For each glorious challenge in a row, the cavalier gains a +2 morale bonus on melee damage rolls against the target of his challenge and takes a -2 penalty to Armor Class." },
            { "KMC.Cavalier.Flame.Continue.Duration", "Until the target is dead or unconscious or combat ends" },
            { "KMC.Cavalier.Flame.Rush.Name", "Foolhardy Rush" },
            { "KMC.Cavalier.Flame.Rush.Description", "At 2nd level, when the cavalier rolls a natural 11 or higher on an initiative check, he is not flat-footed before his first action. His speed, or his mount's speed while he is riding, increases by 10 feet for the first move of his first turn. Other effects can still make him flat-footed. In real-time play, the first move must be within the first 6 seconds of combat." },
            { "KMC.Cavalier.Flame.Daunting.Name", "Daunting Success" },
            { "KMC.Cavalier.Flame.Daunting.Description", "At 8th level, once per combat when the cavalier confirms a critical hit with a melee attack, he can attempt to demoralize each enemy within 15 feet that can see him as an immediate action. He does so at the first opportunity while the Daunting Success toggle, which is off at first, is on." },
            { "KMC.Cavalier.Flame.DauntingToggle.Name", "Daunting Success" },
            { "KMC.Cavalier.Flame.DauntingToggle.Description", "While this is on, when the cavalier confirms a critical hit with a melee attack, he uses an immediate action to attempt to demoralize each enemy within 15 feet that can see him. He does so once per combat, at the first opportunity." },
            { "KMC.Cavalier.Flame.Blaze.Name", "Blaze of Glory" },
            { "KMC.Cavalier.Flame.Blaze.Description", "At 15th level, once per combat as a standard action, the cavalier can enter a blaze of glory for a number of rounds equal to his Charisma modifier (minimum 1). His speed, or his mount's speed while he is riding, increases by 10 feet. His mount is not slowed by difficult terrain when it charges. Mounted or on foot, he gains a +4 bonus on the first melee attack roll of a charge instead of the normal +2. This does not stack with Cavalier's Charge. He still cannot begin a charge on foot in difficult terrain." },
            { "KMC.Cavalier.Flame.Blaze.Duration", "1 round per point of Charisma modifier (minimum 1)" },
        };

        // Native abilities whose icons are borrowed (each has one in 2.1.7b): Challenge Evil, Expeditious Retreat and Fire Storm. The
        // native Demoralize (Persuasion) ability supplies both the icon and the action of Daunting Success.
        internal const string GloriousIconGuid = "57aae1aa36b8022479e1cd39f3a85ef9";
        internal const string RushIconGuid = "4f8181e7a7f1d904fbaea64220e83379";
        internal const string BlazeIconGuid = "e3d0dfe1c8527934294f241e0ae96a8d";
        internal const string DemoralizeGuid = "7d2233c3b7a0b984ba058a83b736e6ac";
        // The fire of the Rage spell, on the raging unit.
        internal const string BlazeFxGuid = "6928adfa56f0dcc468162efde545786b";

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
            CavalierChallengeBlueprints.Look(graph, byId, next, graph.ChallengeMark, "Glorious Challenge", host);

            var chain = host.Create<CavalierGloriousChain>("$KMC_Cavalier_Flame_Chain");
            chain.Mark = graph.ChallengeMark; chain.Offer = offer; chain.Spree = spree;
            return new CavalierOrderContent(Feature(graph, "Glorious", "Order.Flame.Challenge", glorious, host, Grant(host, "Glorious", next), chain),
                new BlueprintFeatureBase[] { Rush(graph, byId, host) }, new BlueprintFeatureBase[] { Daunting(graph, byId, host) },
                new BlueprintFeatureBase[] { Blaze(graph, byId, host) });
        }

        private static BlueprintFeature Rush(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            var icon = CavalierClassBlueprints.BorrowedIcon(graph, byId, RushIconGuid, "Foolhardy Rush");
            var buff = NewBuff(graph, "Rush", "Order.Flame.RushBuff", "Rush", icon, host);
            buff.ComponentsArray = new BlueprintComponent[] { host.Create<CavalierRush>("$KMC_Cavalier_Flame_Rush") };
            var start = host.Create<CavalierFoolhardyRush>("$KMC_Cavalier_Flame_Initiative");
            start.Rush = buff; start.Use = Use(graph, "Rush", host);
            return Feature(graph, "Rush", "Order.Flame.Ability2", icon, host, Hold(start.Use, host), Renew(start.Use, host), start);
        }

        private static BlueprintFeature Daunting(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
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
            react.Preference = preference; react.Use = Use(graph, "Daunting", host); react.Demoralize = action;
            return Feature(graph, "Daunting", "Order.Flame.Ability8", icon, host, Hold(react.Use, host), Renew(react.Use, host), react, Grant(host, "Daunting", toggle));
        }

        private static BlueprintFeature Blaze(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            var icon = CavalierClassBlueprints.BorrowedIcon(graph, byId, BlazeIconGuid, "Blaze of Glory");
            var buff = NewBuff(graph, "Blaze", "Order.Flame.BlazeBuff", "Blaze", icon, host);
            buff.ComponentsArray = new BlueprintComponent[] { host.Create<CavalierBlaze>("$KMC_Cavalier_Flame_Blaze") };
            CavalierClassBlueprints.ShowOn(buff, CavalierClassBlueprints.BorrowedFx(graph, byId, BlazeFxGuid, "Blaze of Glory"));
            var ability = NewAbility(graph, "Blaze", "Order.Flame.BlazeAbility", "Blaze", icon, UnitCommand.CommandType.Standard, host);
            ability.Range = AbilityRange.Personal;
            ability.CanTargetSelf = true;
            ability.LocalizedDuration = host.Text("KMC.Cavalier.Flame.Blaze.Duration");
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Omni;
            ability.ResourceAssetIds = CavalierClassBlueprints.FxIds(buff.FxOnStart);
            var logic = host.Create<CavalierBlazeLogic>("$KMC_Cavalier_Flame_BlazeLogic");
            logic.Blaze = buff;
            var spend = host.Create<AbilityResourceLogic>("$KMC_Cavalier_Flame_BlazeUse");
            spend.RequiredResource = Use(graph, "Blaze", host);
            spend.IsSpendResource = true;
            spend.Amount = 1;
            spend.ResourceCostIncreasingFacts = new List<BlueprintUnitFact>();
            ability.ComponentsArray = new BlueprintComponent[] { logic, spend, host.Create<Kingmaker.UnitLogic.Abilities.Components.CasterCheckers.AbilityCasterInCombat>("$KMC_Cavalier_Flame_InCombat") };
            return Feature(graph, "Blaze", "Order.Flame.Ability15", icon, host, Hold(spend.RequiredResource, host), Renew(spend.RequiredResource, host), Grant(host, "Blaze", ability));
        }

        // One use in each fight, held and renewed as Order of the Lion's For the King.
        private static BlueprintAbilityResource Use(CavalierClassGraph graph, string name, CavalierBlueprintHost host)
        {
            var use = host.Create<BlueprintAbilityResource>("CavalierFlame" + name + "Use");
            use.AssetGuid = CavalierBlueprintIds.Guid("Order.Flame." + name + "Use");
            use.ComponentsArray = new BlueprintComponent[0];
            CavalierLionBlueprints.SingleUse(use);
            graph.Registered.Add(use);
            return use;
        }

        private static AddAbilityResources Hold(BlueprintAbilityResource use, CavalierBlueprintHost host)
        {
            var hold = host.Create<AddAbilityResources>("$KMC_Cavalier_Flame_Use");
            hold.Resource = use;
            hold.RestoreAmount = true;
            return hold;
        }

        private static CavalierCombatUse Renew(BlueprintAbilityResource use, CavalierBlueprintHost host)
        {
            var renew = host.Create<CavalierCombatUse>("$KMC_Cavalier_Flame_Renew");
            renew.Resource = use;
            return renew;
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
            CavalierClassBlueprints.Present(ability, "KMC.Cavalier.Flame." + text, icon, host);
            graph.Registered.Add(ability);
            return ability;
        }

        // A level's one feature: it holds and renews one use, and the part at index 2 is the one that spends it.
        private static T Once<T>(BlueprintFeatureBase[] features, int parts, Func<T, BlueprintAbilityResource> use) where T : BlueprintComponent
        {
            var held = features.Length == 1 ? features[0].ComponentsArray : new BlueprintComponent[0];
            return held.Length == parts && held[0] is AddAbilityResources hold && hold.RestoreAmount && held[1] is CavalierCombatUse renew && held[2] is T part &&
                ReferenceEquals(hold.Resource, renew.Resource) && ReferenceEquals(use(part), hold.Resource) ? part : null;
        }

        internal static bool Shape(CavalierClassGraph graph, CavalierOrderContent content)
        {
            var parts = content.Challenge.ComponentsArray;
            var next = parts.Length == 2 ? (parts[0] as AddFacts)?.Facts.Single() as BlueprintAbility : null;
            var logic = next?.ComponentsArray.Length == 2 && next.ComponentsArray[1] is AbilitySpawnFx ? next.ComponentsArray[0] as CavalierGloriousLogic : null;
            var rush = Once<CavalierFoolhardyRush>(content.Level2, 3, part => part.Use);
            var react = Once<CavalierDauntingSuccess>(content.Level8, 4, part => part.Use);
            var toggle = react == null ? null : (content.Level8[0].ComponentsArray[3] as AddFacts)?.Facts.Single() as BlueprintActivatableAbility;
            var blaze = Once<AddFacts>(content.Level15, 3, part => ((part.Facts.Single() as BlueprintAbility)?.ComponentsArray[1] as AbilityResourceLogic)?.RequiredResource)?.Facts.Single() as BlueprintAbility;
            if (rush == null || toggle == null || blaze == null || !(blaze.ComponentsArray[0] is CavalierBlazeLogic burn) || !(blaze.ComponentsArray[1] is AbilityResourceLogic spend)) return false;
            return rush.Rush.ComponentsArray.Single() is CavalierRush && ReferenceEquals(toggle.Buff, react.Preference) && !toggle.IsOnByDefault && !toggle.OnlyInCombat &&
                toggle.Group == ActivatableAbilityGroup.None && react.Demoralize.Actions.Single() is Demoralize && spend.IsSpendResource && spend.Amount == 1 && blaze.ComponentsArray.Length == 3 &&
                blaze.ActionType == UnitCommand.CommandType.Standard && blaze.CanTargetSelf && !blaze.CanTargetEnemies && burn.Blaze.ComponentsArray.Single() is CavalierBlaze &&
                logic != null && next.ActionType == UnitCommand.CommandType.Swift && next.CanTargetEnemies && !next.CanTargetFriends && !next.CanTargetSelf &&
                parts[1] is CavalierGloriousChain chain && ReferenceEquals(logic.Mark, graph.ChallengeMark) && ReferenceEquals(chain.Mark, graph.ChallengeMark) &&
                ReferenceEquals(chain.Offer, logic.Offer) && ReferenceEquals(chain.Spree, logic.Spree) && logic.Offer.Stacking == StackingType.Replace &&
                logic.Offer.ComponentsArray.Single() is CavalierGloriousOffer && logic.Spree.Stacking == StackingType.Replace &&
                logic.Spree.ComponentsArray.Single() is CavalierGloriousSpree spree && ReferenceEquals(spree.Mark, graph.ChallengeMark);
        }
    }
}
