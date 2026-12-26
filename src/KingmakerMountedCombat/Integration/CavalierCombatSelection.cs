using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;

namespace KingmakerMountedCombat.Integration
{
    // The fighter's combat feat choice under a Cavalier identity. The native character sheet files a pick under its selection and its class
    // level, so two classes that share one selection each show the other's picks. Every question is answered by the fighter's own selection
    // as it is now, so the same feats stay legal, those another mod adds later included. The engine asks every selection through
    // IFeatureSelection.
    internal class CavalierCombatSelection : BlueprintFeatureSelection, IFeatureSelection
    {
        // Native Basic Feat selection.
        internal const string IconGuid = "247a4068296e8be42890143f451b4b45";

        public BlueprintFeatureSelection CombatPick;

        IEnumerable<IFeatureSelectionItem> IFeatureSelection.Items => CombatPick.Items;

        IEnumerable<IFeatureSelectionItem> IFeatureSelection.ExtractSelectionItems(UnitDescriptor beforeLevelUpUnit, UnitDescriptor previewUnit) =>
            CombatPick.ExtractSelectionItems(beforeLevelUpUnit, previewUnit);

        bool IFeatureSelection.CanSelect(UnitDescriptor unit, LevelUpState state, FeatureSelectionState selectionState, IFeatureSelectionItem item) => Admits(unit, state, selectionState, item);

        protected virtual bool Admits(UnitDescriptor unit, LevelUpState state, FeatureSelectionState selectionState, IFeatureSelectionItem item) =>
            CombatPick.CanSelect(unit, state, selectionState, item) && CanFinish(unit, state, selectionState, item);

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
        internal static bool Unfinished(FeatureSelectionState step) => !step.Selected && step.Parent?.Selection is CavalierCombatSelection;

        internal static CavalierCombatSelection Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host) =>
            Create<CavalierCombatSelection>(graph, byId, host, "CavalierCombatFeatSelection", "Gendarme.CombatSelection", "KMC.Cavalier.CombatSelection");

        internal static T Create<T>(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host, string name, string key, string textKey) where T : CavalierCombatSelection
        {
            var selection = host.Create<T>(name);
            CavalierClassBlueprints.InitializeFeature(selection, key, textKey, CavalierClassBlueprints.BorrowedIcon(graph, byId, IconGuid, name), host);
            selection.IgnorePrerequisites = false;
            selection.Obligatory = false;
            selection.Mode = SelectionMode.Default;
            selection.Group = FeatureGroup.CombatFeat;
            selection.Group2 = FeatureGroup.None;
            selection.Features = new BlueprintFeature[0];
            selection.AllFeatures = graph.CombatPick.AllFeatures;
            selection.CombatPick = graph.CombatPick;
            selection.ComponentsArray = new BlueprintComponent[0];
            graph.Registered.Add(selection);
            return selection;
        }

        internal static bool Shape(CavalierClassGraph graph) => graph.CombatSelection?.GetType() == typeof(CavalierCombatSelection) && Follows(graph.CombatSelection, graph);

        // Prerequisites honored and nothing obligatory, so a slot with nothing left to take never blocks the level-up.
        internal static bool Follows(CavalierCombatSelection selection, CavalierClassGraph graph) =>
            !ReferenceEquals(selection, null) && ReferenceEquals(selection.CombatPick, graph.CombatPick) && !selection.IgnorePrerequisites && !selection.Obligatory &&
            selection.Mode == SelectionMode.Default && selection.Group == FeatureGroup.CombatFeat && selection.ComponentsArray.Length == 0;
    }
}
