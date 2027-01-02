using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp.Actions;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier charter "Level 8 bonus selection", shared by Order of the Sword and Order of the Paw: one selection, built once.
    internal static class CavalierOrderBonusFeat
    {
        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.BonusMountedFeat.Name", "Bonus Mounted Feat" },
            { "KMC.Cavalier.BonusMountedFeat.Description", "At 8th level, the cavalier gains Mounted Combat, Mounted Archery or Mounted Shield as a bonus feat. He must meet its prerequisites. If he can take none of these feats, he selects any combat feat whose prerequisites he meets. If another choice of this level makes one of the three available before the second step of a combat feat is made (the weapon of Weapon Focus, for example), that second step is blocked: change one of the two choices." },
        };

        // The bond inputs carry the companion service's own feat objects: another mod's feature under the same identity is never one of them.
        // A feat that did not register is reported and not offered; without any, the selection is the ordinary combat pick.
        internal static CavalierMountedFeatSelection Ensure(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            if (!ReferenceEquals(graph.BonusMountedFeat, null)) return graph.BonusMountedFeat;
            var mounted = new[] { graph.Bond.MountedCombat, graph.Bond.MountedArchery, graph.Bond.MountedShield };
            var names = new[] { "Mounted Combat", "Mounted Archery", "Mounted Shield" };
            for (var i = 0; i < mounted.Length; i++)
                if (ReferenceEquals(mounted[i], null)) graph.Warnings.Add(names[i] + " is not registered; the level 8 bonus feat does not offer it");
            var selection = CavalierCombatSelection.Create<CavalierMountedFeatSelection>(graph, byId, host, "CavalierBonusMountedFeatSelection", "Order.BonusMountedFeatSelection", "KMC.Cavalier.BonusMountedFeat");
            selection.Mounted = mounted.Where(feat => !ReferenceEquals(feat, null)).ToArray();
            graph.BonusMountedFeat = selection;
            return selection;
        }

        // Prerequisites honored and nothing obligatory, so a slot with nothing left to take never blocks the level-up.
        internal static bool Shape(CavalierClassGraph graph)
        {
            var selection = graph.BonusMountedFeat;
            return CavalierCombatSelection.Follows(selection, graph) && selection.Mounted.All(feat => !ReferenceEquals(feat, null));
        }
    }

    // The fighter's own live combat feat list, in which the mounted feats come first: while one of them can be taken, nothing else can. The
    // feats are offered in this slot itself, not through the native selection nested in it, for two reasons. The feat is then chosen in one
    // step, judged with everything chosen before it and again whenever the preview is rebuilt. And the level-up window shows two nested
    // lists at most, so a nested combat pick would leave no list for the weapon of a Weapon Focus.
    internal sealed class CavalierMountedFeatSelection : CavalierCombatSelection
    {
        public BlueprintFeature[] Mounted;

        protected override bool Admits(UnitDescriptor unit, LevelUpState state, FeatureSelectionState selectionState, IFeatureSelectionItem item) =>
            base.Admits(unit, state, selectionState, item) && (Mounted.Any(feat => ReferenceEquals(feat, item.Feature)) || !CanTakeMounted(unit, state, selectionState));

        private bool CanTakeMounted(UnitDescriptor unit, LevelUpState state, FeatureSelectionState selectionState) =>
            Mounted.Any(feat => CombatPick.CanSelect(unit, state, selectionState, feat));

        // A feat with its own list (Weapon Focus and its weapon) is taken only when that second choice is made, and other feats can be
        // learned in between. Postfix of the native SelectFeature.Check, which every choice passes when it is made, replayed and committed.
        // A refused second choice stays open, so the level-up cannot end without a feat: the player changes the first choice or the other feat.
        internal static bool Permits(SelectFeature choice, LevelUpState state, UnitDescriptor unit)
        {
            return !Blocked(state.Selections.FirstOrDefault(value => ReferenceEquals(value.Selection, choice.Selection) && value.Index == choice.SelectionIndex), state, unit);
        }

        // The same answer for the level-up window, which asks the second list alone and would show its entries as free. Postfix of the native
        // FeatureSelectionViewState.RefreshCanSelectState: a blocked entry is forbidden there like any other that cannot be taken.
        internal static void Show(FeatureSelectionViewState row, FeatureSelectionState step, LevelUpController controller)
        {
            if (row.CanSelect && step?.Parent != null && controller?.Preview != null && Blocked(step, controller.State, controller.Preview)) SetSelectState.Invoke(row, new object[] { FeatureSelectionViewState.SelectState.Forbidden });
        }
        private static readonly MethodInfo SetSelectState = typeof(FeatureSelectionViewState).GetProperty("CanSelectState").GetSetMethod(true);

        private static bool Blocked(FeatureSelectionState slot, LevelUpState state, UnitDescriptor unit)
        {
            for (slot = slot?.Parent; slot != null; slot = slot.Parent)
                if (slot.Selection is CavalierMountedFeatSelection own && own.CanTakeMounted(unit, state, slot)) return true;
            return false;
        }
    }
}
