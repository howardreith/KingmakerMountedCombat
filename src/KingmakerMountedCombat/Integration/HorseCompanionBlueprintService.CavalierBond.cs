using System;
using System.Linq;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 01 bond: the Cavalier's companion features join the sources this service keeps in step (deferred
    // AddPet progression, stock pet benefits) and Call of the Wild's mixed-class companion list, exactly as the Paladin's do.
    internal sealed partial class HorseCompanionBlueprintService
    {
        private BlueprintFeature[] cavalierCompanionFeatures = new BlueprintFeature[0];
        private BlueprintFeatureSelection[] cavalierBondSelections = new BlueprintFeatureSelection[0];

        internal BlueprintFeatureSelection CompanionSelection => rangerSelection;
        internal string CavalierBondFailure { get; private set; }

        // What the Cavalier bond needs from this service, or null while any of it is missing.
        internal CavalierBondInputs CavalierBondInputs() => state != HorseCompanionBlueprintState.Registered || horseUnit == null || ridingDogUnit == null ? null : new CavalierBondInputs
        {
            HorseUnit = horseUnit, HorseUpgrade = horseUpgrade, RidingDogUnit = ridingDogUnit, RidingDogUpgrade = ridingDogUpgrade,
            LevelRank = levelRank, StockSelection = rangerSelection, HorseIcon = horseIcon, RidingDogIcon = ridingDogFeature?.Icon
        };

        // Called once the Cavalier graph is registered. The mixed-class list keeps one exact lease: it is rebuilt with the
        // Cavalier companions appended, from the same original, and left applied or withdrawn as it was found. Drift by
        // another mod is reported and nothing is overwritten.
        internal bool AttachCavalierBond(BlueprintFeature horseChoice, BlueprintFeature ridingDogChoice, BlueprintFeatureSelection[] bondSelections)
        {
            if (horseChoice == null || ridingDogChoice == null || bondSelections == null || bondSelections.Any(item => item == null))
                throw new ArgumentNullException(nameof(bondSelections));
            cavalierCompanionFeatures = new[] { horseChoice, ridingDogChoice };
            cavalierBondSelections = bondSelections.ToArray();
            if (emptyCompanionList == null || emptyCompanionLease == null) return true;
            var current = emptyCompanionList.Features;
            var applied = emptyCompanionLease.MatchesAppended(current);
            if (!applied && !emptyCompanionLease.MatchesOriginal(current))
            {
                CavalierBondFailure = "The mixed-class companion list changed outside KMC; the Cavalier companions were not added to it.";
                logger.Error(CavalierBondFailure);
                return false;
            }
            emptyCompanionItems = emptyCompanionItems.Concat(cavalierCompanionFeatures).ToArray();
            emptyCompanionLease = new ExactAppendOnlyArrayLease<BlueprintFeature>(emptyCompanionLease.CreateOriginalValue(), emptyCompanionItems);
            if (applied) emptyCompanionList.Features = emptyCompanionLease.CreateAppendedValue();
            return true;
        }

        private Kingmaker.Blueprints.Facts.Fact CavalierCompanionFact(UnitEntityData owner)
        {
            if (owner?.Descriptor == null) return null;
            foreach (var feature in cavalierCompanionFeatures)
            {
                var fact = owner.Descriptor.GetFact(feature);
                if (fact != null) return fact;
            }
            return null;
        }
    }
}
