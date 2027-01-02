using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Call of the Wild's feat Animal Ally offers a companion of its own list. Mounted Combat adds its Riding Dog and its Horse there, under one
    // lease: the general scan for lists with the stock Dog never touches this list, whether it was taken here or refused. Only AllFeatures is
    // written; the feat's prerequisites, rank, Share Spells and text stay that mod's. Without the feat nothing is added and nothing else changes.
    internal sealed partial class HorseCompanionBlueprintService
    {
        internal const string AnimalAllySelectionGuid = "cdf20424f0ed4e70bc80fd35bfc8a65e";

        private BlueprintFeatureSelection animalAllySelection;
        private ExactAppendOnlyArrayLease<BlueprintFeature> animalAllyLease;
        private string animalAllyFailure;

        private static bool SameIdentity(string first, string second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);

        // What the library holds under the feat's id and what its list of all blueprints names so: either one keeps the general scan away.
        private static bool ClaimsAnimalAlly(LibraryScriptableObject library, BlueprintScriptableObject value)
        {
            BlueprintScriptableObject held;
            return SameIdentity(value.AssetGuid, AnimalAllySelectionGuid) ||
                library.BlueprintsByAssetId.TryGetValue(AnimalAllySelectionGuid, out held) && ReferenceEquals(held, value);
        }

        // May be asked again: a list that is already leased keeps its lease, whatever became of the list since.
        private void LeaseAnimalAllySelection(LibraryScriptableObject library, BlueprintFeature dogFeature)
        {
            if (animalAllyLease != null) return;
            animalAllySelection = null;
            animalAllyFailure = null;
            BlueprintScriptableObject held;
            library.BlueprintsByAssetId.TryGetValue(AnimalAllySelectionGuid, out held);
            var listed = blueprintList.Where(value => !ReferenceEquals(value, null) && SameIdentity(value.AssetGuid, AnimalAllySelectionGuid)).Take(2).ToArray();
            if (ReferenceEquals(held, null) && listed.Length == 0)
            {
                logger.Info("Animal Ally: the feat is not in this game, so nothing is added.");
                return;
            }
            animalAllyFailure = AnimalAllyFault(held, listed, dogFeature);
            if (animalAllyFailure != null)
            {
                logger.Warning("Animal Ally is left as it was found, without the Horse and the Riding Dog from this mod: " + animalAllyFailure + ".");
                return;
            }
            var selection = (BlueprintFeatureSelection)held;
            var original = selection.AllFeatures;
            var missing = new[] { ridingDogFeature, horseFeature }.Where(own => !ReferenceEquals(own, null) && Array.IndexOf(original, own) < 0).ToArray();
            animalAllySelection = selection;
            if (missing.Length > 0) animalAllyLease = new ExactAppendOnlyArrayLease<BlueprintFeature>(original, missing);
            logger.Info("Animal Ally options: found=" + ShownIds(original) + "; added by this mod=" + ShownIds(missing) + ".");
        }

        // Why the feat's list cannot be taken, null when it can. Nothing is written.
        private string AnimalAllyFault(BlueprintScriptableObject held, BlueprintScriptableObject[] listed, BlueprintFeature dogFeature)
        {
            if (listed.Length != 1 || !ReferenceEquals(listed[0], held)) return "its id does not name one and the same blueprint in both registries of the game";
            if (held == null || held.GetType() != typeof(BlueprintFeatureSelection)) return "its id names something that is not a feature list";
            var options = ((BlueprintFeatureSelection)held).AllFeatures;
            if (options == null) return "it has no list of options";
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (var index = 0; index < options.Length; index++)
            {
                var option = options[index];
                // Unity's own comparison: a destroyed blueprint counts as missing.
                if (option == null) return "option " + index + " is missing";
                if (string.IsNullOrWhiteSpace(option.AssetGuid)) return "option " + index + " has no id";
                if (!seen.Add(option.AssetGuid)) return "option " + index + " repeats an earlier one, " + RangerCompanionOptions.Shown(option.AssetGuid);
                if (SameIdentity(option.AssetGuid, FeatureGuid) && !ReferenceEquals(option, horseFeature) ||
                    SameIdentity(option.AssetGuid, RidingDogFeatureGuid) && !ReferenceEquals(option, ridingDogFeature))
                    return "option " + index + " has the id of this mod's own companion " + option.AssetGuid + " but is another object";
            }
            return Array.IndexOf(options, dogFeature) < 0 ? "it does not offer the game's own Dog, so it is not the list this mod knows" : null;
        }

        private static string ShownIds(IEnumerable<BlueprintFeature> features) =>
            string.Join(",", features.Take(32).Select(feature => RangerCompanionOptions.Shown(feature.AssetGuid)));

        // As for the Riding Dog's lists: another mod's later edit is reported and never overwritten, and it never decides whether this mod is on.
        private void ApplyAnimalAllySelectionReported(bool desired)
        {
            if (animalAllyLease == null || animalAllySelection == null) return;
            var current = animalAllySelection.AllFeatures;
            if (desired ? animalAllyLease.MatchesAppended(current) : animalAllyLease.MatchesOriginal(current)) { animalAllyFailure = null; return; }
            if (desired ? animalAllyLease.MatchesOriginal(current) : animalAllyLease.MatchesAppended(current))
            {
                animalAllySelection.AllFeatures = desired ? animalAllyLease.CreateAppendedValue() : animalAllyLease.CreateOriginalValue();
                animalAllyFailure = null;
                return;
            }
            var left = (current ?? new BlueprintFeature[0]).Where(option => !ReferenceEquals(option, null) &&
                (ReferenceEquals(option, horseFeature) || ReferenceEquals(option, ridingDogFeature)));
            animalAllyFailure = "Animal Ally's list changed outside KMC; no overwrite was attempted. Of this mod's companions it offers now: " + ShownIds(left) + ".";
            logger.Error(animalAllyFailure);
        }

        private void ForgetAnimalAllySelection()
        {
            animalAllySelection = null;
            animalAllyLease = null;
            animalAllyFailure = null;
        }
    }
}
