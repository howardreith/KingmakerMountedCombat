using System;
using System.Collections.Generic;
using System.Linq;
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
            { "KMC.Cavalier.BonusMountedFeat.Description", "The cavalier gains a mounted combat feat as a bonus feat. He must meet its prerequisites. If there is no mounted combat feat that he can take now, because he already has them all or does not meet their prerequisites, he chooses any combat feat he qualifies for instead. While he can take a mounted combat feat, no other feat can be chosen here." },
        };

        // Native Basic Feat selection.
        internal const string IconGuid = "247a4068296e8be42890143f451b4b45";

        // The bond inputs carry the companion service's own feat objects: another mod's feature under the same identity is never one of them.
        // A feat that did not register is reported and not offered; without any, the selection is the ordinary combat pick.
        internal static CavalierMountedFeatSelection Ensure(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            if (!ReferenceEquals(graph.BonusMountedFeat, null)) return graph.BonusMountedFeat;
            var mounted = new[] { graph.Bond.MountedCombat, graph.Bond.MountedArchery, graph.Bond.MountedShield };
            var names = new[] { "Mounted Combat", "Mounted Archery", "Mounted Shield" };
            for (var i = 0; i < mounted.Length; i++)
                if (ReferenceEquals(mounted[i], null)) graph.Warnings.Add(names[i] + " is not registered; the level 8 bonus feat does not offer it");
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
            selection.Mounted = mounted.Where(feat => !ReferenceEquals(feat, null)).ToArray();
            selection.AllFeatures = graph.CombatPick.AllFeatures;
            selection.ComponentsArray = new BlueprintComponent[0];
            graph.BonusMountedFeat = selection;
            graph.Registered.Add(selection);
            return selection;
        }

        // Prerequisites honored and nothing obligatory, so a slot with nothing left to take never blocks the level-up.
        internal static bool Shape(CavalierClassGraph graph)
        {
            var selection = graph.BonusMountedFeat;
            return !ReferenceEquals(selection, null) && ReferenceEquals(selection.CombatPick, graph.CombatPick) && !selection.IgnorePrerequisites && !selection.Obligatory &&
                selection.Mode == SelectionMode.Default && selection.ComponentsArray.Length == 0 && selection.Mounted.All(feat => !ReferenceEquals(feat, null));
        }
    }

    // The fighter's own live combat feat list, in which the mounted feats come first: while one of them can be taken, nothing else can. The
    // feats are offered in this slot itself, not through the native selection nested in it, for two reasons. The feat is then chosen in one
    // step, judged with everything chosen before it and again whenever the preview is rebuilt. And the level-up window shows two nested
    // lists at most, so a nested combat pick would leave no list for the weapon of a Weapon Focus.
    // The engine asks every selection through IFeatureSelection.
    internal sealed class CavalierMountedFeatSelection : BlueprintFeatureSelection, IFeatureSelection
    {
        public BlueprintFeatureSelection CombatPick;
        public BlueprintFeature[] Mounted;

        IEnumerable<IFeatureSelectionItem> IFeatureSelection.Items => CombatPick.Items;

        IEnumerable<IFeatureSelectionItem> IFeatureSelection.ExtractSelectionItems(UnitDescriptor beforeLevelUpUnit, UnitDescriptor previewUnit) =>
            CombatPick.ExtractSelectionItems(beforeLevelUpUnit, previewUnit);

        bool IFeatureSelection.CanSelect(UnitDescriptor unit, LevelUpState state, FeatureSelectionState selectionState, IFeatureSelectionItem item) =>
            CombatPick.CanSelect(unit, state, selectionState, item) && (Mounted.Any(feat => ReferenceEquals(feat, item.Feature)) || !CanTakeMounted(unit, state, selectionState)) &&
            CanFinish(unit, state, selectionState, item);

        private bool CanTakeMounted(UnitDescriptor unit, LevelUpState state, FeatureSelectionState selectionState) =>
            Mounted.Any(feat => CombatPick.CanSelect(unit, state, selectionState, feat));

        // The native check admits a feat with its own list (Fencing Grace) without asking whether anything in that list can still be taken, and
        // would then end the level-up with no feat. The second step is asked here as the engine asks it once the feat is chosen.
        private static bool CanFinish(UnitDescriptor unit, LevelUpState state, FeatureSelectionState selectionState, IFeatureSelectionItem item)
        {
            if (item.Param != null || !(item.Feature is IFeatureSelection second)) return true;
            var step = new FeatureSelectionState(selectionState, selectionState.Source, second, 0, selectionState.Level);
            return second.Items.Any(option => second.CanSelect(unit, state, step, option));
        }

        // Another choice of the same level can take the last option of a second step that is already open. Postfix of the native
        // FeatureSelectionState.CanSelectAnything: such a step still counts as unfinished, so the player goes back on it instead of losing the feat.
        internal static bool Unfinished(FeatureSelectionState step) => !step.Selected && step.Parent?.Selection is CavalierMountedFeatSelection;

        // A feat with its own list (Weapon Focus and its weapon) is taken only when that second choice is made, and other feats can be
        // learned in between. Postfix of the native SelectFeature.Check, which every choice passes when it is made, replayed and committed.
        // A refused second choice stays open, so the level-up cannot end without a feat: the player changes the first choice or the other feat.
        internal static bool Permits(SelectFeature choice, LevelUpState state, UnitDescriptor unit)
        {
            var slot = state.Selections.FirstOrDefault(value => ReferenceEquals(value.Selection, choice.Selection) && value.Index == choice.SelectionIndex);
            while (slot != null)
            {
                slot = slot.Parent;
                if (slot?.Selection is CavalierMountedFeatSelection own && own.CanTakeMounted(unit, state, slot)) return false;
            }
            return true;
        }
    }
}
