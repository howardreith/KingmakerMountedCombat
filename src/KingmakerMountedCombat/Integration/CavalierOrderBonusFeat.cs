using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier charter "Level 8 bonus selection", shared by Order of the Sword and Order of the Paw: one selection, built once.
    internal static class CavalierOrderBonusFeat
    {
        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.BonusMountedFeat.Name", "Bonus Mounted Feat" },
            { "KMC.Cavalier.BonusMountedFeat.Description", "The cavalier gains a mounted combat feat as a bonus feat. He must meet its prerequisites. If there is no mounted combat feat that he can take now, because he already has them all or does not meet their prerequisites, he can select Bonus Combat Feat instead and choose any combat feat he qualifies for. Bonus Combat Feat cannot be selected while he can take a mounted combat feat." },
        };

        // Native Basic Feat selection.
        internal const string IconGuid = "247a4068296e8be42890143f451b4b45";

        internal static readonly KeyValuePair<string, string>[] Feats =
        {
            new KeyValuePair<string, string>(HorseCompanionBlueprintService.MountedCombatFeatureGuid, "Mounted Combat"),
            new KeyValuePair<string, string>(HorseCompanionBlueprintService.MountedArcheryFeatureGuid, "Mounted Archery"),
            new KeyValuePair<string, string>(HorseCompanionBlueprintService.MountedShieldFeatureGuid, "Mounted Shield"),
        };

        // The feats registered before the Cavalier (CavalierClassService waits for the companion service, which registers them). One that
        // did not register is reported and not offered; without any, the selection is the ordinary combat pick.
        internal static CavalierMountedFeatSelection Ensure(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            if (!ReferenceEquals(graph.BonusMountedFeat, null)) return graph.BonusMountedFeat;
            var offered = new List<BlueprintFeature>();
            foreach (var feat in Feats)
            {
                byId.TryGetValue(feat.Key, out var found);
                if (found is BlueprintFeature feature) offered.Add(feature);
                else graph.Warnings.Add(feat.Value + " is not registered; the level 8 bonus feat does not offer it");
            }
            var selection = host.Create<CavalierMountedFeatSelection>("CavalierBonusMountedFeatSelection");
            CavalierClassBlueprints.InitializeFeature(selection, "Order.BonusMountedFeatSelection", "KMC.Cavalier.BonusMountedFeat",
                CavalierClassBlueprints.BorrowedIcon(graph, byId, IconGuid, "the bonus mounted feat"), host);
            selection.IgnorePrerequisites = false;
            selection.Obligatory = false;
            selection.Mode = SelectionMode.Default;
            selection.Group = FeatureGroup.CombatFeat;
            selection.Group2 = FeatureGroup.None;
            selection.Features = new BlueprintFeature[0];
            selection.CombatPick = graph.CombatPick;
            selection.AllFeatures = offered.Concat(new BlueprintFeature[] { graph.CombatPick }).ToArray();
            selection.ComponentsArray = new BlueprintComponent[0];
            graph.BonusMountedFeat = selection;
            graph.Registered.Add(selection);
            return selection;
        }

        // Mounted feats in their fixed order, then the native combat pick; prerequisites honored; nothing obligatory, so no dead end.
        internal static bool Shape(CavalierClassGraph graph)
        {
            var selection = graph.BonusMountedFeat;
            return !ReferenceEquals(selection, null) && ReferenceEquals(selection.CombatPick, graph.CombatPick) && !selection.IgnorePrerequisites && !selection.Obligatory &&
                selection.Mode == SelectionMode.Default && selection.ComponentsArray.Length == 0 && ReferenceEquals(selection.AllFeatures.Last(), graph.CombatPick) &&
                selection.AllFeatures.Take(selection.AllFeatures.Length - 1).Select(feat => feat.AssetGuid)
                    .SequenceEqual(Feats.Select(feat => feat.Key).Where(guid => selection.AllFeatures.Any(feat => feat.AssetGuid == guid)));
        }
    }

    // The native selection with one more rule. The engine asks every selection through IFeatureSelection, and asks again for each saved
    // choice when the level-up preview is rebuilt, so a combat pick that a later change makes unavailable is dropped and chosen again.
    internal sealed class CavalierMountedFeatSelection : BlueprintFeatureSelection, IFeatureSelection
    {
        public BlueprintFeatureSelection CombatPick;

        bool IFeatureSelection.CanSelect(UnitDescriptor unit, LevelUpState state, FeatureSelectionState selectionState, IFeatureSelectionItem item)
        {
            // A mounted feat only while the fighter's list offers it: a feat withdrawn from there has no rule in effect.
            bool Mounted(BlueprintFeature feat) => !ReferenceEquals(feat, CombatPick) && CombatPick.AllFeatures.Contains(feat) && CanSelect(unit, state, selectionState, feat);
            return ReferenceEquals(item?.Feature, CombatPick) ? CanSelect(unit, state, selectionState, item) && !AllFeatures.Any(Mounted) : item != null && Mounted(item.Feature);
        }
    }
}
