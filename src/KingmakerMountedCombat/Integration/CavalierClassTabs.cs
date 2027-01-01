using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UI.Common;
using Kingmaker.UnitLogic;

namespace KingmakerMountedCombat.Integration
{
    // The class tabs of the character sheet. The game files the second step of a feat (the armor type of Armor Focus) under the feat's own shared list and
    // the class level, not under the class. A fighter and Cavalier who takes the same feat at the same level of both classes has two entries there, and each
    // tab shows the first. Which of them belongs to the tab is known: the feat itself names the progression that gave it, and the game goes by exactly that for
    // the weapon of a Weapon Focus (UIUtilityUnit.TryGetFeatureParam). Nothing is stored or changed, and characters without a Cavalier level are left alone.
    internal static class CavalierClassTabs
    {
        // Postfix of the native UIUtilityUnit.TryGetSelected, which also calls itself for the second step.
        internal static BlueprintFeature Own(BlueprintFeature shown, BlueprintFeatureSelection list, UnitDescriptor unit, int level, BlueprintProgression tab, List<UIUtilityUnit.FeatureSelectionInfo> processed)
        {
            var graph = CavalierTacticianService.Graph;
            if (graph == null || ReferenceEquals(shown, null) || ReferenceEquals(tab, null) || unit == null || processed == null || unit.Progression.GetClassLevel(graph.Class) == 0) return shown;
            var picks = unit.Progression.GetSelections(list, level);
            if (picks.Count < 2 || !picks.Any(pick => ReferenceEquals(pick, shown)) || Given(unit, shown, tab)) return shown;
            var own = picks.FirstOrDefault(pick => Given(unit, pick, tab) && !processed.Any(seen => ReferenceEquals(seen.Feature, pick) && seen.Level == level));
            if (ReferenceEquals(own, null)) return shown;
            // The native note of what this tab has shown already names what it shows now.
            var last = processed.Count - 1;
            if (last >= 0 && ReferenceEquals(processed[last].Feature, shown) && processed[last].Level == level) processed.RemoveAt(last);
            processed.Add(new UIUtilityUnit.FeatureSelectionInfo(level, own, UIUtilityUnit.TryGetFeatureParam(unit, tab, level, own, processed), 0));
            return own;
        }

        private static bool Given(UnitDescriptor unit, BlueprintFeature feat, BlueprintProgression by) =>
            unit.Progression.Features.Enumerable.Any(fact => ReferenceEquals(fact.Blueprint, feat) && ReferenceEquals(fact.SourceProgression, by));
    }
}
