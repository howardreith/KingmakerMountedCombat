using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 02A: the Challenge blueprints, built as Celestial Smite is (HorseCompanionBlueprintService.CreateDivineAbility)
    // without any Smite rule: a daily resource derived natively from the Cavalier class level, a swift enemies-only ability that
    // spends one use, the caster-keyed mark buff and the level 1 feature that grants them.
    internal static class CavalierChallengeBlueprints
    {
        private const int ResourceMaxAmountFieldToken = 0x04005FA3;

        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.Charge.Name", "Cavalier's Charge" },
            { "KMC.Cavalier.Charge.Description", "At 3rd level, when the cavalier charges while mounted, he gains a +4 bonus on his first melee attack roll against the target of the charge instead of the normal +2. He takes no penalty to Armor Class from the charge. His mount still has the normal +2 bonus and -2 penalty." },
            { "KMC.Cavalier.Challenge.Name", "Challenge" },
            { "KMC.Cavalier.Challenge.Description", "At 1st level, once per day as a swift action, the cavalier can challenge a foe he can see within 50 feet. He deals extra damage equal to his cavalier level on melee attacks against the target. This damage is multiplied on a critical hit. He takes a -2 penalty to Armor Class against attacks made by anyone other than the target.\nThe challenge lasts until the target is dead or unconscious, combat ends or the cavalier leaves the area. He cannot issue another challenge while one is active.\nHe can use this ability one additional time per day at 4th level and every three levels thereafter." },
            { "KMC.Cavalier.Challenge.Duration", "Until the target is dead or unconscious or combat ends" },
            { "KMC.Cavalier.Challenge.SavingThrow", "None" },
            { "KMC.Cavalier.DemandingChallenge.Name", "Demanding Challenge" },
            { "KMC.Cavalier.DemandingChallenge.Description", "At 12th level, while the cavalier threatens the target of his challenge, the target takes a -2 penalty to Armor Class against attacks made by anyone other than him. Penalties from several cavaliers do not stack." },
        };

        // Native Smite Evil.
        internal const string IconGuid = "7bb9eb2042e67bf489ccd1374423cdec";
        // The Slayer's Studied Target flashes on its target; the effect ends within two seconds. The Smite Evil mark stays while its buff does.
        internal const string FlashFxGuid = "45548967b714e254aa83f23354f174b0";
        internal const string MarkFxGuid = "b6570b8cbb32eaf4ca8255d0ec3310b0";

        internal static void Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            var icon = CavalierClassBlueprints.BorrowedIcon(graph, byId, IconGuid, "Challenge");

            var resource = DailyResource(host, "CavalierChallengeResource", "Challenge.Resource", CavalierChallengeRules.ResourceBaseValue, graph.Class,
                CavalierChallengeRules.ResourceStartingLevel, CavalierChallengeRules.ResourceStartingIncrease, CavalierChallengeRules.ResourceLevelStep, CavalierChallengeRules.ResourcePerStepIncrease);

            var mark = host.Create<BlueprintBuff>("CavalierChallengeBuff");
            mark.AssetGuid = CavalierBlueprintIds.Guid("Challenge.Buff");
            // One buff per source: two cavaliers mark one target independently, and one never replaces the other's.
            mark.Stacking = StackingType.Stack;
            mark.IsClassFeature = true;
            CavalierClassBlueprints.ShowOn(mark, CavalierClassBlueprints.BorrowedFx(graph, byId, MarkFxGuid, "the Challenge mark"));
            mark.FxOnRemove = new PrefabLink();
            graph.Charge = host.Create<BlueprintFeature>("CavalierChargeFeature");
            CavalierClassBlueprints.InitializeFeature(graph.Charge, "Charge.Feature", "KMC.Cavalier.Charge", CavalierClassBlueprints.BorrowedIcon(graph, byId, CavalierMightyBlueprints.ChargeIconGuid, "Cavalier's Charge"), host);
            graph.Charge.ComponentsArray = new BlueprintComponent[0];
            graph.Registered.Add(graph.Charge);
            var demanding = host.Create<BlueprintFeature>("CavalierDemandingChallengeFeature");
            CavalierClassBlueprints.InitializeFeature(demanding, "DemandingChallenge.Feature", "KMC.Cavalier.DemandingChallenge", icon, host);
            demanding.ComponentsArray = new BlueprintComponent[0];
            var markHandler = host.Create<CavalierChallengeMark>("$KMC_Cavalier_Challenge_Mark");
            markHandler.DemandingFeature = demanding;
            markHandler.CavalierClass = graph.Class;
            mark.ComponentsArray = new BlueprintComponent[] { markHandler };
            CavalierClassBlueprints.Present(mark, "KMC.Cavalier.Challenge", icon, host);

            var ability = MarkAbility(host, "CavalierChallengeAbility", "Challenge.Ability", "KMC.Cavalier.Challenge", icon, mark, resource);
            Look(graph, byId, ability, mark, "Challenge", host);

            var feature = host.Create<BlueprintFeature>("CavalierChallengeFeature");
            CavalierClassBlueprints.InitializeFeature(feature, "Challenge.Feature", "KMC.Cavalier.Challenge", icon, host);
            var facts = host.Create<AddFacts>("$KMC_Cavalier_Challenge_Facts");
            facts.Facts = new BlueprintUnitFact[] { ability };
            var restore = host.Create<AddAbilityResources>("$KMC_Cavalier_Challenge_Resource");
            restore.Resource = resource;
            restore.RestoreAmount = true;
            var bonus = host.Create<CavalierChallengeBonus>("$KMC_Cavalier_Challenge_Bonus");
            bonus.Mark = mark;
            bonus.CavalierClass = graph.Class;
            feature.ComponentsArray = new BlueprintComponent[] { facts, restore, bonus };

            graph.ChallengeResource = resource;
            graph.ChallengeMark = mark;
            graph.ChallengeAbility = ability;
            graph.Challenge = feature;
            graph.DemandingChallenge = demanding;
            graph.Registered.Add(demanding);
            graph.Registered.Add(feature);
            graph.Registered.Add(ability);
            graph.Registered.Add(resource);
            graph.Registered.Add(mark);
        }

        // A pool that rest restores: a fixed number of uses, or one that also grows with the levels of one class.
        internal static BlueprintAbilityResource DailyResource(CavalierBlueprintHost host, string name, string key, int uses, BlueprintCharacterClass scaling = null,
            int startingLevel = 0, int startingIncrease = 0, int levelStep = 0, int perStepIncrease = 0)
        {
            var resource = host.Create<BlueprintAbilityResource>(name);
            resource.AssetGuid = CavalierBlueprintIds.Guid(key);
            resource.ComponentsArray = new BlueprintComponent[0];
            var maxAmount = CavalierClassBlueprints.ResolveField(typeof(BlueprintAbilityResource), "m_MaxAmount", ResourceMaxAmountFieldToken,
                typeof(BlueprintAbilityResource).GetNestedType("Amount", BindingFlags.NonPublic));
            var boxed = maxAmount.GetValue(resource);
            void Set(string field, object value) => boxed.GetType().GetField(field).SetValue(boxed, value);
            Set("BaseValue", uses);
            Set("IncreasedByLevel", false);
            Set("Class", new BlueprintCharacterClass[0]);
            Set("Archetypes", new BlueprintArchetype[0]);
            Set("IncreasedByLevelStartPlusDivStep", !ReferenceEquals(scaling, null));
            Set("StartingLevel", startingLevel);
            Set("StartingIncrease", startingIncrease);
            Set("LevelStep", levelStep);
            Set("PerStepIncrease", perStepIncrease);
            Set("MinClassLevelIncrease", 0);
            Set("OtherClassesModifier", 0f);
            Set("ClassDiv", ReferenceEquals(scaling, null) ? new BlueprintCharacterClass[0] : new[] { scaling });
            Set("ArchetypesDiv", new BlueprintArchetype[0]);
            Set("IncreasedByStat", false);
            maxAmount.SetValue(resource, boxed);
            return resource;
        }

        // A swift, enemies-only ability that makes the caster's one Challenge mark and spends one use of the given pool.
        internal static BlueprintAbility MarkAbility(CavalierBlueprintHost host, string name, string key, string textKey, UnityEngine.Sprite icon, BlueprintBuff mark, BlueprintAbilityResource resource)
        {
            var ability = host.Create<BlueprintAbility>(name);
            ability.AssetGuid = CavalierBlueprintIds.Guid(key);
            ability.Type = AbilityType.Extraordinary;
            ability.Range = AbilityRange.Long;
            ability.CanTargetPoint = false;
            ability.CanTargetEnemies = true;
            ability.CanTargetFriends = false;
            ability.CanTargetSelf = false;
            ability.SpellResistance = false;
            ability.LocalizedDuration = host.Text("KMC.Cavalier.Challenge.Duration");
            ability.LocalizedSavingThrow = host.Text("KMC.Cavalier.Challenge.SavingThrow");
            ability.ActionType = UnitCommand.CommandType.Swift;
            CavalierClassBlueprints.Present(ability, textKey, icon, host);
            var logic = host.Create<CavalierChallengeLogic>("$KMC_Cavalier_Challenge_Logic");
            logic.Mark = mark;
            var uses = host.Create<AbilityResourceLogic>("$KMC_Cavalier_Challenge_Uses");
            uses.RequiredResource = resource;
            uses.IsSpendResource = true;
            uses.Amount = 1;
            uses.CostIsCustom = false;
            uses.ResourceCostIncreasingFacts = new List<BlueprintUnitFact>();
            ability.ComponentsArray = new BlueprintComponent[] { logic, uses };
            return ability;
        }

        // Every challenge reads like the Slayer's Studied Target: the cavalier points and the target flashes, then the mark stays on it.
        // The fast gesture plays beside a swift action, which still acts at once.
        internal static void Look(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, BlueprintAbility ability, BlueprintBuff mark, string what, CavalierBlueprintHost host)
        {
            var flash = CavalierClassBlueprints.BorrowedFx(graph, byId, FlashFxGuid, what);
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Point;
            ability.HasFastAnimation = true;
            ability.ResourceAssetIds = CavalierClassBlueprints.FxIds(flash, mark.FxOnStart);
            CavalierClassBlueprints.ShowOnUse(ability, "$KMC_Cavalier_Challenge_Flash", flash, AbilitySpawnFxAnchor.ClickedTarget, host);
        }
    }

    // The native command reads its gesture from the blueprint only when it takes time: every swift and free ability shows the same touch.
    // The Cavalier's own show the gesture of their blueprint. Only the clip changes; the command still acts in its first frame.
    internal static class CavalierGesture
    {
        private static FieldInfo style = Find();
        private static bool reported;

        private static FieldInfo Find()
        {
            var field = typeof(UnitUseAbility).GetField("m_CastAnimStyle", BindingFlags.Instance | BindingFlags.NonPublic);
            return field?.FieldType == typeof(UnitAnimationActionCastSpell.CastAnimationStyle) ? field : null;
        }

        internal static void Choose(UnitUseAbility command)
        {
            var ability = command?.Spell?.Blueprint;
            if (ReferenceEquals(ability, null) || !ability.HasFastAnimation || !command.IsOneFrameCommand ||
                CavalierChallengeService.ActiveGraph?.Registered.Any(own => ReferenceEquals(own, ability)) != true) return;
            if (style != null) { style.SetValue(command, ability.Animation); return; }
            if (reported) return;
            reported = true;
            CavalierChallengeService.Report("The native gesture of a swift ability was not found; the Cavalier's swift and free abilities show the game's own.");
        }
    }
}
