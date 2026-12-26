using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.Localization;
using Kingmaker.ResourceLinks;
using Kingmaker.UnitLogic.Abilities.Blueprints;
using Kingmaker.UnitLogic.Abilities.Components;
using Kingmaker.UnitLogic.Abilities.Components.Base;
using Kingmaker.UnitLogic.Buffs.Blueprints;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.UnitLogic.FactLogic;
using Kingmaker.Visual.Animation.Kingmaker.Actions;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 03A: Tactician, Greater Tactician and Master Tactician (base path only; the Gendarme removes the three tier
    // features and their selections as one chain). The eleven native teamwork feats are read from the native Vanguard Tactician's
    // variants, whose visibility component names each feat; nothing else of the Vanguard is used (its AddFactsFromCaster buff adds a second, Logic fact and lasts its own duration; native AddFacts adopts
    // and later removes an ally's own rank-1 feat, and its visibility accepts a feat from any source). The native Vanguard also lists
    // a twelfth variant, Volley Fire (53f4d8597163db24f8309462aadc4348), whose VolleyFireFeature has no feature group, carries an aura
    // and is in no feat selection: it is not a teamwork feat, so it is neither read nor offered nor shared.
    internal static class CavalierTacticianBlueprints
    {
        internal const string VanguardBaseGuid = "00af3b5f43aa7ae4c87bcfe4e129f6e8";
        // The native ability that shares a teamwork feat with allies in the same way, Tactical Leader's; its effects are Bless's.
        internal const string ShareFxGuid = "f1c8ec6179505714083ed9bd47599268";

        // Native Vanguard Tactician variant -> the Cavalier key of the feat it names (from the owner's native catalog of 2.1.7b), for
        // the eleven variants whose feats the native TeamworkFeat selections list. The base's Volley Fire variant is deliberately absent.
        internal static readonly KeyValuePair<string, string>[] VanguardVariants =
        {
            new KeyValuePair<string, string>("0adf41991ab5e48488ec808eca3a96bf", "Outflank"),
            new KeyValuePair<string, string>("0fe872fa76156364d84054aa1d4b8c34", "TandemTrip"),
            new KeyValuePair<string, string>("172dae0b4a3ed0a47b0d97578c14c4fc", "CoordinatedDefense"),
            new KeyValuePair<string, string>("32f38862505cc7146b78a7f46df184e5", "ShieldedCaster"),
            new KeyValuePair<string, string>("4cf63310e98bb734685d18576af7cfcd", "CoordinatedManeuvers"),
            new KeyValuePair<string, string>("58d6f54a2b910534eaa58758c8366a63", "ShakeItOff"),
            new KeyValuePair<string, string>("5b572bc6665623b4eb3ac20298aaae26", "SiezeTheMoment"),
            new KeyValuePair<string, string>("a7cb74b3aad7ba04eaba832518009724", "PreciseStrike"),
            new KeyValuePair<string, string>("ecb67554277f0074889f6e788ac55598", "ShieldWall"),
            new KeyValuePair<string, string>("f73ea42475247e7498ac8fd135232ea2", "BackToBack"),
            new KeyValuePair<string, string>("fb76a3f37809611498bfb825b1e9b619", "AlliedSpellcaster"),
        };

        private const int ResourceMaxAmountFieldToken = 0x04005FA3;

        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.Tactician.Name", "Tactician" },
            { "KMC.Cavalier.Tactician.Description", "At 1st level, the cavalier gains a teamwork feat as a bonus feat. He must meet its prerequisites.\nAs a standard action, he can grant one teamwork feat selected with this ability to all allies within 30 feet who can see him. They keep the feat for 3 rounds plus 1 round for every 2 cavalier levels and do not need to meet its prerequisites. A new use replaces the previous one.\nHe can use this ability once per day at 1st level, plus one additional time per day at 5th level and every 5 levels thereafter." },
            { "KMC.Cavalier.TacticianSelection.Name", "Tactician Teamwork Feat" },
            { "KMC.Cavalier.TacticianSelection.Description", "The cavalier selects a teamwork feat as a bonus feat. He must meet its prerequisites. Tactician can grant only the feats selected here." },
            { "KMC.Cavalier.GreaterTactician.Name", "Greater Tactician" },
            { "KMC.Cavalier.GreaterTactician.Description", "At 9th level, the cavalier gains an additional teamwork feat as a bonus feat. He must meet its prerequisites. He can use Tactician as a swift action." },
            { "KMC.Cavalier.MasterTactician.Name", "Master Tactician" },
            { "KMC.Cavalier.MasterTactician.Description", "At 17th level, the cavalier gains an additional teamwork feat as a bonus feat. He must meet its prerequisites. Each use of Tactician still grants only one teamwork feat." },
            { "KMC.Cavalier.TacticianAbility.Name", "Tactician" },
            { "KMC.Cavalier.TacticianAbility.Description", "As a standard action, the cavalier grants one teamwork feat selected with Tactician to all allies within 30 feet who can see him. They keep it for 3 rounds plus 1 round for every 2 cavalier levels and do not need to meet its prerequisites. This replaces his previous use." },
            { "KMC.Cavalier.TacticianSwiftAbility.Name", "Tactician (swift)" },
            { "KMC.Cavalier.TacticianSwiftAbility.Description", "As a swift action, the cavalier grants one teamwork feat selected with Tactician to all allies within 30 feet who can see him. They keep it for 3 rounds plus 1 round for every 2 cavalier levels and do not need to meet its prerequisites. This replaces his previous use." },
            { "KMC.Cavalier.Tactician.Duration", "3 rounds + 1 round per 2 cavalier levels" },
            { "KMC.Cavalier.Tactician.SavingThrow", "None" },
        };

        internal static void Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            var icon = CavalierClassBlueprints.BorrowedIcon(graph, byId, VanguardBaseGuid, "Tactician");
            var feats = Derive(byId, graph.TacticianProblems);
            for (var i = 0; i < feats.Length; i++)
                if (!ReferenceEquals(feats[i], null)) graph.NativeInputs.Add("teamwork " + CavalierTacticianFeats.Keys[i] + "=" + feats[i].AssetGuid + "/" + host.NameOf(feats[i]));

            var resource = host.Create<BlueprintAbilityResource>("CavalierTacticianResource");
            resource.AssetGuid = CavalierBlueprintIds.Guid("Tactician.Resource");
            resource.ComponentsArray = new BlueprintComponent[0];
            var maxAmount = CavalierClassBlueprints.ResolveField(typeof(BlueprintAbilityResource), "m_MaxAmount", ResourceMaxAmountFieldToken,
                typeof(BlueprintAbilityResource).GetNestedType("Amount", BindingFlags.NonPublic));
            var boxed = maxAmount.GetValue(resource);
            void Set(string name, object value) => boxed.GetType().GetField(name).SetValue(boxed, value);
            Set("BaseValue", CavalierTacticianRules.ResourceBaseValue);
            Set("IncreasedByLevel", false);
            Set("Class", new BlueprintCharacterClass[0]);
            Set("Archetypes", new BlueprintArchetype[0]);
            Set("IncreasedByLevelStartPlusDivStep", true);
            Set("StartingLevel", CavalierTacticianRules.ResourceStartingLevel);
            Set("StartingIncrease", CavalierTacticianRules.ResourceStartingIncrease);
            Set("LevelStep", CavalierTacticianRules.ResourceLevelStep);
            Set("PerStepIncrease", CavalierTacticianRules.ResourcePerStepIncrease);
            Set("MinClassLevelIncrease", 0);
            Set("OtherClassesModifier", 0f);
            Set("ClassDiv", new[] { graph.Class });
            Set("ArchetypesDiv", new BlueprintArchetype[0]);
            Set("IncreasedByStat", false);
            maxAmount.SetValue(resource, boxed);

            var tactician = host.Create<BlueprintFeature>("CavalierTacticianFeature");
            CavalierClassBlueprints.InitializeFeature(tactician, "Tactician.Feature", "KMC.Cavalier.Tactician", icon, host);
            var greater = host.Create<BlueprintFeature>("CavalierGreaterTacticianFeature");
            CavalierClassBlueprints.InitializeFeature(greater, "GreaterTactician.Feature", "KMC.Cavalier.GreaterTactician", icon, host);
            var master = host.Create<BlueprintFeature>("CavalierMasterTacticianFeature");
            CavalierClassBlueprints.InitializeFeature(master, "MasterTactician.Feature", "KMC.Cavalier.MasterTactician", icon, host);
            master.ComponentsArray = new BlueprintComponent[0];

            var selection = host.Create<BlueprintFeatureSelection>("CavalierTacticianSelection");
            CavalierClassBlueprints.InitializeFeature(selection, "Tactician.Selection", "KMC.Cavalier.TacticianSelection", icon, host);
            selection.IgnorePrerequisites = false;
            selection.Obligatory = true;
            selection.Mode = SelectionMode.Default;
            selection.Group = FeatureGroup.TeamworkFeat;
            selection.Group2 = FeatureGroup.None;
            selection.AllFeatures = feats.Where(f => !ReferenceEquals(f, null)).ToArray();
            selection.Features = selection.AllFeatures.ToArray();
            selection.ComponentsArray = new BlueprintComponent[0];

            var call = CavalierClassBlueprints.BorrowedFx(graph, byId, ShareFxGuid, "Tactician");
            var blessing = CavalierClassBlueprints.BorrowedFx(graph, byId, ShareFxGuid, "the shared Tactician feat", true);
            var standardParent = Parent(host, "CavalierTacticianAbility", "Tactician.Ability", "KMC.Cavalier.TacticianAbility", UnitCommand.CommandType.Standard, false, resource, icon, greater);
            var swiftParent = Parent(host, "CavalierTacticianSwiftAbility", "Tactician.SwiftAbility", "KMC.Cavalier.TacticianSwiftAbility", UnitCommand.CommandType.Swift, true, resource, icon, greater);
            var standardVariants = new BlueprintAbility[feats.Length];
            var swiftVariants = new BlueprintAbility[feats.Length];
            var shares = new BlueprintBuff[feats.Length];
            for (var i = 0; i < feats.Length; i++)
            {
                var key = CavalierTacticianFeats.Keys[i];
                var share = host.Create<BlueprintBuff>("CavalierTacticianShare" + key);
                share.AssetGuid = CavalierBlueprintIds.Guid(CavalierTacticianFeats.BuffKey(key));
                share.Stacking = StackingType.Stack;
                share.IsClassFeature = true;
                CavalierClassBlueprints.ShowOn(share, blessing);
                share.FxOnRemove = new PrefabLink();
                var grant = host.Create<CavalierTacticianShare>("$KMC_Cavalier_Tactician_Share_" + key);
                grant.Feat = feats[i];
                share.ComponentsArray = new BlueprintComponent[] { grant };
                if (!ReferenceEquals(feats[i], null)) CavalierClassBlueprints.PresentAs(share, feats[i]); else CavalierClassBlueprints.Present(share, "KMC.Cavalier.TacticianAbility", icon, host);
                shares[i] = share;
                standardVariants[i] = Variant(host, key, false, standardParent, feats[i], share, resource, greater);
                swiftVariants[i] = Variant(host, key, true, swiftParent, feats[i], share, resource, greater);
            }
            foreach (var variant in standardVariants.Concat(swiftVariants)) CavalierClassBlueprints.ShowOnUse(variant, "$KMC_Cavalier_Tactician_Call", call, AbilitySpawnFxAnchor.Caster, host);
            // The engine loads the effects of the abilities a unit has: the two forms, not their variants.
            standardParent.ResourceAssetIds = swiftParent.ResourceAssetIds = CavalierClassBlueprints.FxIds(call, blessing);
            standardParent.ComponentsArray = standardParent.ComponentsArray.Concat(new BlueprintComponent[] { Variants(host, "Standard", standardVariants) }).ToArray();
            swiftParent.ComponentsArray = swiftParent.ComponentsArray.Concat(new BlueprintComponent[] { Variants(host, "Swift", swiftVariants) }).ToArray();

            var facts = host.Create<AddFacts>("$KMC_Cavalier_Tactician_Facts");
            facts.Facts = new BlueprintUnitFact[] { standardParent };
            var restore = host.Create<AddAbilityResources>("$KMC_Cavalier_Tactician_Resource");
            restore.Resource = resource;
            restore.RestoreAmount = true;
            tactician.ComponentsArray = new BlueprintComponent[] { facts, restore };
            var swiftFacts = host.Create<AddFacts>("$KMC_Cavalier_GreaterTactician_Facts");
            swiftFacts.Facts = new BlueprintUnitFact[] { swiftParent };
            greater.ComponentsArray = new BlueprintComponent[] { swiftFacts };

            graph.Tactician = tactician;
            graph.GreaterTactician = greater;
            graph.MasterTactician = master;
            graph.TacticianSelection = selection;
            graph.TacticianResource = resource;
            graph.TacticianAbility = standardParent;
            graph.TacticianSwiftAbility = swiftParent;
            graph.TeamworkFeats = feats;
            graph.TacticianShares = shares;
            graph.TacticianVariants = standardVariants.Concat(swiftVariants).ToArray();
            graph.Registered.Add(tactician);
            graph.Registered.Add(greater);
            graph.Registered.Add(master);
            graph.Registered.Add(selection);
            graph.Registered.Add(resource);
            graph.Registered.Add(standardParent);
            graph.Registered.Add(swiftParent);
            for (var i = 0; i < feats.Length; i++)
            {
                graph.Registered.Add(standardVariants[i]);
                graph.Registered.Add(swiftVariants[i]);
                graph.Registered.Add(shares[i]);
            }
        }

        // The eleven native teamwork feats, each read from its native Vanguard Tactician variant's visibility component. A variant that
        // is missing, unlisted or malformed leaves its feat null and records a problem: the class still registers (saves that name it
        // load), that feat is not offered, and publication is refused while any problem holds. The native base may list further
        // variants (natively one, Volley Fire, whose feat is not a teamwork feat); they are ignored, never read.
        internal static BlueprintFeature[] Derive(IDictionary<string, BlueprintScriptableObject> byId, List<string> problems)
        {
            var feats = new BlueprintFeature[CavalierTacticianFeats.Keys.Length];
            byId.TryGetValue(VanguardBaseGuid, out var held);
            var vanguard = held as BlueprintAbility;
            var listed = ReferenceEquals(vanguard, null) ? new BlueprintAbility[0] :
                (vanguard.GetComponent<AbilityVariants>()?.Variants ?? new BlueprintAbility[0]).Where(v => !ReferenceEquals(v, null)).ToArray();
            if (ReferenceEquals(vanguard, null)) problems.Add("the native Vanguard Tactician " + VanguardBaseGuid + " is missing");
            foreach (var entry in VanguardVariants)
            {
                byId.TryGetValue(entry.Key, out var found);
                var variant = found as BlueprintAbility;
                var shows = ReferenceEquals(variant, null) ? new AbilityShowIfCasterHasFact[0] : variant.GetComponents<AbilityShowIfCasterHasFact>().ToArray();
                var feat = shows.Length == 1 ? shows[0].UnitFact as BlueprintFeature : null;
                if (ReferenceEquals(variant, null) || variant.AssetGuid != entry.Key || !listed.Any(v => ReferenceEquals(v, variant)))
                    problems.Add("the native Vanguard Tactician no longer lists its " + entry.Value + " variant " + entry.Key);
                else if (ReferenceEquals(feat, null) || feat.GetType() != typeof(BlueprintFeature) || feat.Groups == null || !feat.Groups.Contains(FeatureGroup.TeamworkFeat) ||
                    feat.Ranks != 1 || !byId.TryGetValue(feat.AssetGuid ?? "", out var own) || !ReferenceEquals(own, feat))
                    problems.Add("the native Vanguard Tactician " + entry.Value + " variant does not name one rank-1 native teamwork feat");
                else if (feats.Any(f => ReferenceEquals(f, feat)))
                    problems.Add("the native Vanguard Tactician " + entry.Value + " variant names the same teamwork feat as another variant");
                else feats[Array.IndexOf(CavalierTacticianFeats.Keys, entry.Value)] = feat;
            }
            return feats;
        }

        // Recomputed against the live library for the offer gate (and on adoption by a reloaded mod).
        internal static IEnumerable<string> Problems(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId)
        {
            var problems = new List<string>();
            var now = Derive(byId, problems);
            if (graph.TeamworkFeats != null && !now.SequenceEqual(graph.TeamworkFeats))
                problems.Add("the native teamwork feats changed since the Tactician selection was built");
            return problems;
        }

        private static BlueprintAbility Parent(CavalierBlueprintHost host, string name, string key, string textKey, UnitCommand.CommandType action, bool swift,
            BlueprintAbilityResource resource, UnityEngine.Sprite icon, BlueprintFeature greater)
        {
            var ability = host.Create<BlueprintAbility>(name);
            ability.AssetGuid = CavalierBlueprintIds.Guid(key);
            Shape(ability, action, host);
            CavalierClassBlueprints.Present(ability, textKey, icon, host);
            var form = host.Create<CavalierTacticianForm>("$KMC_Cavalier_Tactician_Form_" + (swift ? "Swift" : "Standard"));
            form.Swift = swift;
            form.Greater = greater;
            var uses = host.Create<AbilityResourceLogic>("$KMC_Cavalier_Tactician_Uses_" + (swift ? "Swift" : "Standard"));
            uses.RequiredResource = resource;
            uses.IsSpendResource = false;
            uses.Amount = 1;
            uses.CostIsCustom = false;
            uses.ResourceCostIncreasingFacts = new List<BlueprintUnitFact>();
            ability.ComponentsArray = new BlueprintComponent[] { form, uses };
            return ability;
        }

        private static BlueprintAbility Variant(CavalierBlueprintHost host, string key, bool swift, BlueprintAbility parent, BlueprintFeature feat,
            BlueprintBuff share, BlueprintAbilityResource resource, BlueprintFeature greater)
        {
            var form = swift ? "Swift" : "Standard";
            var ability = host.Create<BlueprintAbility>("CavalierTactician" + form + key);
            ability.AssetGuid = CavalierBlueprintIds.Guid(swift ? CavalierTacticianFeats.SwiftKey(key) : CavalierTacticianFeats.StandardKey(key));
            Shape(ability, swift ? UnitCommand.CommandType.Swift : UnitCommand.CommandType.Standard, host);
            if (!ReferenceEquals(feat, null)) CavalierClassBlueprints.PresentAs(ability, feat); else CavalierClassBlueprints.Present(ability, "KMC.Cavalier.TacticianAbility", parent.Icon, host);
            ability.Parent = parent;
            var earned = host.Create<CavalierTacticianEarned>("$KMC_Cavalier_Tactician_Earned_" + form + "_" + key);
            earned.Feat = feat;
            earned.Swift = swift;
            earned.Greater = greater;
            var logic = host.Create<CavalierTacticianShareLogic>("$KMC_Cavalier_Tactician_Logic_" + form + "_" + key);
            logic.Feat = feat;
            logic.Share = share;
            var uses = host.Create<AbilityResourceLogic>("$KMC_Cavalier_Tactician_Spend_" + form + "_" + key);
            uses.RequiredResource = resource;
            uses.IsSpendResource = true;
            uses.Amount = 1;
            uses.CostIsCustom = false;
            uses.ResourceCostIncreasingFacts = new List<BlueprintUnitFact>();
            ability.ComponentsArray = new BlueprintComponent[] { earned, logic, uses };
            return ability;
        }

        private static AbilityVariants Variants(CavalierBlueprintHost host, string form, BlueprintAbility[] variants)
        {
            var component = host.Create<AbilityVariants>("$KMC_Cavalier_Tactician_Variants_" + form);
            component.Variants = variants;
            return component;
        }

        private static void Shape(BlueprintAbility ability, UnitCommand.CommandType action, CavalierBlueprintHost host)
        {
            ability.Type = AbilityType.Extraordinary;
            ability.Range = AbilityRange.Personal;
            ability.CanTargetPoint = false;
            ability.CanTargetEnemies = false;
            ability.CanTargetFriends = false;
            ability.CanTargetSelf = true;
            ability.SpellResistance = false;
            ability.EffectOnAlly = AbilityEffectOnUnit.Helpful;
            ability.EffectOnEnemy = AbilityEffectOnUnit.None;
            ability.LocalizedDuration = host.Text("KMC.Cavalier.Tactician.Duration");
            ability.LocalizedSavingThrow = host.Text("KMC.Cavalier.Tactician.SavingThrow");
            ability.ActionType = action;
            ability.Animation = UnitAnimationActionCastSpell.CastAnimationStyle.Omni;
            ability.HasFastAnimation = true;
            ability.ResourceAssetIds = new string[0];
        }

        // The Tactician contract: the level 1 feature grants the standard form and restores the pool; Greater Tactician grants the swift
        // form; each form lists one variant per native teamwork feat (eleven each, 22 in all, with 11 share buffs), each carrying its
        // own active identity (never a reserved one such as the retired Volley Fire); each variant spends one use, shares its own feat
        // through its own per-source buff, and is visible only for a feat the caster earned through the Tactician selection.
        internal static bool Shape(CavalierClassGraph graph)
        {
            var feats = graph.TeamworkFeats;
            if (graph.Tactician == null || graph.GreaterTactician == null || graph.MasterTactician == null || graph.TacticianSelection == null ||
                graph.TacticianResource == null || graph.TacticianAbility == null || graph.TacticianSwiftAbility == null || feats == null ||
                feats.Length != CavalierTacticianFeats.Keys.Length || graph.TacticianShares == null || graph.TacticianShares.Length != feats.Length ||
                graph.TacticianVariants == null || graph.TacticianVariants.Length != 2 * feats.Length) return false;
            var tierFacts = graph.Tactician.ComponentsArray.OfType<AddFacts>().ToArray();
            var restores = graph.Tactician.ComponentsArray.OfType<AddAbilityResources>().ToArray();
            var swiftFacts = graph.GreaterTactician.ComponentsArray.OfType<AddFacts>().ToArray();
            if (graph.Tactician.ComponentsArray.Length != 2 || tierFacts.Length != 1 || tierFacts[0].Facts.Length != 1 || !ReferenceEquals(tierFacts[0].Facts[0], graph.TacticianAbility) ||
                restores.Length != 1 || !ReferenceEquals(restores[0].Resource, graph.TacticianResource) || !restores[0].RestoreAmount ||
                graph.GreaterTactician.ComponentsArray.Length != 1 || swiftFacts.Length != 1 || swiftFacts[0].Facts.Length != 1 || !ReferenceEquals(swiftFacts[0].Facts[0], graph.TacticianSwiftAbility) ||
                graph.MasterTactician.ComponentsArray.Length != 0) return false;
            var offered = feats.Where(f => !ReferenceEquals(f, null)).ToArray();
            if (!graph.TacticianSelection.Obligatory || graph.TacticianSelection.IgnorePrerequisites || graph.TacticianSelection.Mode != SelectionMode.Default ||
                !graph.TacticianSelection.AllFeatures.SequenceEqual(offered) || !graph.TacticianSelection.Features.SequenceEqual(offered)) return false;
            for (var form = 0; form < 2; form++)
            {
                var parent = form == 0 ? graph.TacticianAbility : graph.TacticianSwiftAbility;
                var action = form == 0 ? UnitCommand.CommandType.Standard : UnitCommand.CommandType.Swift;
                var variants = parent.GetComponent<AbilityVariants>()?.Variants;
                var parentForm = parent.ComponentsArray.OfType<CavalierTacticianForm>().ToArray();
                if (parent.ActionType != action || variants == null || variants.Length != feats.Length || parentForm.Length != 1 || parentForm[0].Swift != (form == 1) ||
                    !ReferenceEquals(parentForm[0].Greater, graph.GreaterTactician) ||
                    parent.ComponentsArray.OfType<AbilityResourceLogic>().Count(u => ReferenceEquals(u.RequiredResource, graph.TacticianResource) && !u.IsSpendResource) != 1) return false;
                for (var i = 0; i < feats.Length; i++)
                {
                    var v = variants[i];
                    var earned = v.ComponentsArray.OfType<CavalierTacticianEarned>().ToArray();
                    var logic = v.ComponentsArray.OfType<CavalierTacticianShareLogic>().ToArray();
                    var spend = v.ComponentsArray.OfType<AbilityResourceLogic>().ToArray();
                    var grant = graph.TacticianShares[i].ComponentsArray.OfType<CavalierTacticianShare>().ToArray();
                    var key = CavalierTacticianFeats.Keys[i];
                    if (!ReferenceEquals(graph.TacticianVariants[form * feats.Length + i], v) || !ReferenceEquals(v.Parent, parent) || v.ActionType != action ||
                        v.AssetGuid != CavalierBlueprintIds.Guid(form == 0 ? CavalierTacticianFeats.StandardKey(key) : CavalierTacticianFeats.SwiftKey(key)) ||
                        graph.TacticianShares[i].AssetGuid != CavalierBlueprintIds.Guid(CavalierTacticianFeats.BuffKey(key)) ||
                        v.ComponentsArray.Length != 4 || v.ComponentsArray.OfType<AbilitySpawnFx>().Count() != 1 || earned.Length != 1 || !ReferenceEquals(earned[0].Feat, feats[i]) || earned[0].Swift != (form == 1) ||
                        logic.Length != 1 || !ReferenceEquals(logic[0].Feat, feats[i]) || !ReferenceEquals(logic[0].Share, graph.TacticianShares[i]) ||
                        spend.Length != 1 || !ReferenceEquals(spend[0].RequiredResource, graph.TacticianResource) || !spend[0].IsSpendResource || spend[0].Amount != 1 || spend[0].CostIsCustom ||
                        graph.TacticianShares[i].Stacking != StackingType.Stack || graph.TacticianShares[i].ComponentsArray.Length != 1 || grant.Length != 1 ||
                        !ReferenceEquals(grant[0].Feat, feats[i])) return false;
                }
            }
            var levels = graph.Progression.LevelEntries;
            return CavalierTacticianRules.SelectionLevels.All(level => levels[level - 1].Features.Count(f => ReferenceEquals(f, graph.TacticianSelection)) == 1) &&
                levels.Sum(entry => entry.Features.Count(f => ReferenceEquals(f, graph.TacticianSelection))) == 3 &&
                levels.Sum(entry => entry.Features.Count(f => ReferenceEquals(f, graph.Tactician))) == 1 && levels[0].Features.Contains(graph.Tactician) &&
                levels.Sum(entry => entry.Features.Count(f => ReferenceEquals(f, graph.GreaterTactician))) == 1 && levels[CavalierTacticianRules.GreaterTacticianLevel - 1].Features.Contains(graph.GreaterTactician) &&
                levels.Sum(entry => entry.Features.Count(f => ReferenceEquals(f, graph.MasterTactician))) == 1 && levels[CavalierTacticianRules.MasterTacticianLevel - 1].Features.Contains(graph.MasterTactician);
        }
    }
}
