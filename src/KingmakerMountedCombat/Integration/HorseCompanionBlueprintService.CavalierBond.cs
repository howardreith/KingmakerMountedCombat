using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes.Prerequisites;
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
        // The bond choice every owner of each companion holds (the Horse through the ordinary choice, the Riding Dog through
        // Paw's), parallel to cavalierCompanionFeatures.
        private BlueprintFeature[] cavalierCompanionCredits = new BlueprintFeature[0];
        // The bond progression and the native companion rank both bond choices grant (credited to every owner in the mixed-class
        // filter check). The rank is the bond's own (the graph's), so the check holds when this service's registration faulted.
        private BlueprintFeature cavalierBondProgression, cavalierBondRank;
        private BlueprintFeature cavalierHorseChoice, cavalierDogChoice;
        // Set when the Cavalier, not the Divine Mount, holds the mixed-class list's lease; it is withdrawn at teardown.
        private bool cavalierOwnsEmptyLease;

        // The Cavalier's own lease follows the services like the other KMC selection surfaces: appended while enabled, withdrawn
        // to the exact original when disabled. Drift by another mod is reported and left as found.
        private void ApplyCavalierEmptyLease(bool desired)
        {
            if (!cavalierOwnsEmptyLease || ReferenceEquals(emptyCompanionList, null) || emptyCompanionLease == null) return;
            var current = emptyCompanionList.Features;
            if (desired ? emptyCompanionLease.MatchesAppended(current) : emptyCompanionLease.MatchesOriginal(current)) { CavalierBondFailure = null; return; }
            if (desired ? emptyCompanionLease.MatchesOriginal(current) : emptyCompanionLease.MatchesAppended(current))
            {
                emptyCompanionList.Features = desired ? emptyCompanionLease.CreateAppendedValue() : emptyCompanionLease.CreateOriginalValue();
                CavalierBondFailure = null;
                return;
            }
            CavalierBondFailure = "Call of the Wild's mixed-class companion list changed outside KMC; the Cavalier lease left it as found.";
            logger.Error(CavalierBondFailure);
        }

        // Whether an owner holding one Cavalier companion (either one) and the facts every such owner has (the native companion
        // rank and the bond progression, and the bond choice that leads to that companion only) meets the empty companion's list filters as the native prerequisites combine them: every
        // All-group filter, and one Any-group filter when there are any; each filter needs Amount matches from its list.
        internal static bool FiltersAdmitEachCompanion(PrerequisiteFeaturesFromList[] filters, BlueprintFeature[] companions, BlueprintFeature[] alsoOwned = null,
            BlueprintFeature[] credits = null)
        {
            for (var index = 0; index < companions.Length; index++)
            {
                var credit = credits != null && index < credits.Length ? credits[index] : null;
                bool any = false, met = false;
                foreach (var filter in filters)
                {
                    var meets = Holds(filter, companions[index], credit, alsoOwned);
                    if (filter.Group == Prerequisite.GroupType.All && !meets) return false;
                    if (filter.Group != Prerequisite.GroupType.Any) continue;
                    any = true;
                    met |= meets;
                }
                if (any && !met) return false;
            }
            return true;
        }

        // Whether the filter lists enough different features of the companion, its credit and the rest. Allocation-free: asked every frame.
        private static bool Holds(PrerequisiteFeaturesFromList filter, BlueprintFeature companion, BlueprintFeature credit, BlueprintFeature[] rest)
        {
            if (filter.Features == null) return false;
            var held = Lists(filter, companion) ? 1 : 0;
            if (!ReferenceEquals(credit, companion) && Lists(filter, credit)) held++;
            for (var index = 0; rest != null && index < rest.Length; index++)
                if (!ReferenceEquals(rest[index], companion) && !ReferenceEquals(rest[index], credit) && Array.IndexOf(rest, rest[index]) == index && Lists(filter, rest[index])) held++;
            return held >= Math.Max(1, filter.Amount);
        }
        private static bool Lists(PrerequisiteFeaturesFromList filter, BlueprintFeature item) => !ReferenceEquals(item, null) && Array.IndexOf(filter.Features, item) >= 0;

        // The external lookup of the empty companion's live list filters (the blueprint library); only this lookup is replaceable,
        // for detached tests of the offer decision.
        internal Func<PrerequisiteFeaturesFromList[]> LiveEmptyCompanionListsLookup = LiveEmptyCompanionLists;

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static PrerequisiteFeaturesFromList[] LiveEmptyCompanionLists()
        {
            var byId = ResourcesLibrary.LibraryObject?.BlueprintsByAssetId;
            if (byId == null || !byId.TryGetValue(EmptyCompanionGuid, out var empty) || !(empty is BlueprintFeature feature)) return null;
            var same = 0;
            foreach (var component in feature.ComponentsArray)
                if (component is PrerequisiteFeaturesFromList list)
                {
                    if (same >= emptyCompanionLists.Length || !ReferenceEquals(emptyCompanionLists[same], list)) { same = -1; break; }
                    same++;
                }
            return same == emptyCompanionLists.Length ? emptyCompanionLists : emptyCompanionLists = feature.ComponentsArray.OfType<PrerequisiteFeaturesFromList>().ToArray();
        }
        private static PrerequisiteFeaturesFromList[] emptyCompanionLists = new PrerequisiteFeaturesFromList[0];
        private readonly BlueprintFeature[] cavalierAlsoOwned = new BlueprintFeature[2];

        // Allocation-free: runs every update for every party member.
        private bool HasAnyCavalierBond(Kingmaker.UnitLogic.FeatureCollection features)
        {
            for (var index = 0; index < cavalierBondSelections.Length; index++) if (features.HasFact(cavalierBondSelections[index])) return true;
            return false;
        }

        // Retried at each enable after a refused attachment (the list had drifted): once the list is again exactly as KMC left
        // it, the Cavalier companions join the lease and the failure clears.
        private bool cavalierAttachPending;

        private void RetryCavalierAttach()
        {
            if (!cavalierAttachPending || cavalierCompanionFeatures.Length == 0) return;
            if (AttachCavalierBond(cavalierCompanionFeatures.FirstOrDefault(feature => ReferenceEquals(feature, cavalierHorseChoice)),
                cavalierCompanionFeatures.FirstOrDefault(feature => ReferenceEquals(feature, cavalierDogChoice)), cavalierBondSelections, null, cavalierBondProgression, cavalierBondRank))
                CavalierBondFailure = null;
        }

        internal void ReleaseCavalierEmptyLease()
        {
            if (!cavalierOwnsEmptyLease || emptyCompanionList == null || emptyCompanionLease == null) return;
            if (emptyCompanionLease.TryRestore(emptyCompanionList.Features, out var restored, out var error))
            {
                emptyCompanionList.Features = restored;
                cavalierOwnsEmptyLease = false;
            }
            // Refused: the lease stays owned (a later teardown or disable retries) and the drift is reported.
            else logger.Error("Call of the Wild's mixed-class companion list changed after the Cavalier lease; it was left as found: " + error);
        }

        internal BlueprintFeatureSelection CompanionSelection => rangerSelection;
        internal string CavalierBondFailure { get; private set; }

        // What the Cavalier bond needs from this service, or null without the Horse. A missing Riding Dog is passed as null: the
        // Cavalier then registers (saves load) but is not offered.
        internal CavalierBondInputs CavalierBondInputs() => state != HorseCompanionBlueprintState.Registered || horseUnit == null ? null : new CavalierBondInputs
        {
            HorseUnit = horseUnit, HorseUpgrade = horseUpgrade, RidingDogUnit = ridingDogUnit, RidingDogUpgrade = ridingDogUpgrade,
            MountedCombat = mountedCombatFeature, MountedArchery = mountedArcheryFeature, MountedShield = mountedShieldFeature,
            LevelRank = levelRank, StockSelection = rangerSelection, HorseIcon = horseIcon, RidingDogIcon = ridingDogFeature?.Icon,
            HorseReapplyOnLevelUp = horseFeature != null && horseFeature.ReapplyOnLevelUp,
            RidingDogReapplyOnLevelUp = ridingDogFeature != null && ridingDogFeature.ReapplyOnLevelUp
        };

        // Called once the Cavalier graph is registered. The mixed-class list keeps one exact lease: it is rebuilt with the
        // Cavalier companions appended, from the same original, and left applied or withdrawn as it was found. Drift by
        // another mod is reported and nothing is overwritten.
        internal bool AttachCavalierBond(BlueprintFeature horseChoice, BlueprintFeature ridingDogChoice, BlueprintFeatureSelection[] bondSelections,
            IDictionary<string, BlueprintScriptableObject> byId = null, BlueprintFeature bondProgression = null, BlueprintFeature bondRank = null)
        {
            if (bondSelections == null || bondSelections.Any(item => ReferenceEquals(item, null)))
                throw new ArgumentNullException(nameof(bondSelections));
            cavalierCompanionFeatures = new[] { horseChoice, ridingDogChoice }.Where(item => !ReferenceEquals(item, null)).ToArray();
            var horseCredit = bondSelections.Length > 0 ? bondSelections[0] : null; var dogCredit = bondSelections.Length > 1 ? bondSelections[1] : null;
            cavalierCompanionCredits = new[] { ReferenceEquals(horseChoice, null) ? null : new[] { (BlueprintFeature)horseCredit },
                ReferenceEquals(ridingDogChoice, null) ? null : new[] { (BlueprintFeature)dogCredit } }.Where(item => item != null).Select(item => item[0]).ToArray();
            cavalierHorseChoice = horseChoice; cavalierDogChoice = ridingDogChoice;
            cavalierBondSelections = bondSelections.ToArray();
            cavalierBondProgression = bondProgression;
            cavalierBondRank = bondRank;
            cavalierAttachPending = false;
            if (ReferenceEquals(emptyCompanionList, null) || emptyCompanionLease == null)
            {
                // The Divine Mount (which normally leases Call of the Wild's mixed-class list) did not register: the Cavalier
                // takes its own exact lease of that list, so a Cavalier's companion can still be advanced by a later class.
                if (byId == null || !byId.TryGetValue(EmptyCompanionGuid, out var empty) || !(empty is BlueprintFeature emptyFeature)) return true;
                var list = emptyFeature.GetComponent<PrerequisiteFeaturesFromList>();
                if (ReferenceEquals(list, null) || list.Features == null || list.Features.Any(item => ReferenceEquals(item, null))) return true;
                var items = new[] { horseFeature, ridingDogFeature }.Concat(cavalierCompanionFeatures).Where(item => !ReferenceEquals(item, null) && Array.IndexOf(list.Features, item) < 0).ToArray();
                if (items.Length == 0) return true;
                emptyCompanionList = list;
                emptyCompanionItems = items;
                emptyCompanionLease = new ExactAppendOnlyArrayLease<BlueprintFeature>(list.Features, items);
                cavalierOwnsEmptyLease = true;
                ApplyCavalierEmptyLease(selectionDesired);
                return true;
            }
            var current = emptyCompanionList.Features;
            var applied = emptyCompanionLease.MatchesAppended(current);
            if (!applied && !emptyCompanionLease.MatchesOriginal(current))
            {
                CavalierBondFailure = "The mixed-class companion list changed outside KMC; the Cavalier companions were not added to it.";
                logger.Error(CavalierBondFailure);
                cavalierAttachPending = true;
                return false;
            }
            // A readoption attaches again: only companions not already leased are added.
            emptyCompanionItems = emptyCompanionItems.Concat(cavalierCompanionFeatures.Where(feature => Array.IndexOf(emptyCompanionItems, feature) < 0)).ToArray();
            emptyCompanionLease = new ExactAppendOnlyArrayLease<BlueprintFeature>(emptyCompanionLease.CreateOriginalValue(), emptyCompanionItems);
            if (applied) emptyCompanionList.Features = emptyCompanionLease.CreateAppendedValue();
            CavalierBondFailure = null;
            return true;
        }

        private Kingmaker.Blueprints.Facts.Fact CavalierCompanionFact(UnitEntityData owner) => FindCompanionFact(owner?.Descriptor, cavalierCompanionFeatures);

        // Runs every update for every party member: a plain loop over the owner's facts against the (at most two) Cavalier
        // companion features, with no allocation.
        internal static Kingmaker.Blueprints.Facts.Fact FindCompanionFact(UnitDescriptor descriptor, BlueprintFeature[] features)
        {
            if (descriptor?.Progression == null || features == null || features.Length == 0) return null;
            var facts = descriptor.Progression.Features.RawFacts;
            for (var index = 0; index < facts.Count; index++)
            {
                var blueprint = facts[index]?.Blueprint;
                for (var candidate = 0; candidate < features.Length; candidate++)
                    if (ReferenceEquals(blueprint, features[candidate])) return facts[index];
            }
            return null;
        }

        // While the services are on and a mixed-class list exists, it must still hold the Cavalier companions (a Divine Bond
        // rollback or another mod can take them out): otherwise a later class could not advance a Cavalier's companion.
        internal string CavalierListProblem()
        {
            if (!selectionDesired || cavalierCompanionFeatures.Length == 0) return null;
            // The live filter: the empty companion's current list component (another mod may have added or replaced it after
            // registration).
            // Every live list filter on the empty companion must admit the Cavalier companions (the cached one only counts while it
            // is still among them).
            var live = LiveEmptyCompanionListsLookup == null ? null : LiveEmptyCompanionListsLookup();
            cavalierAlsoOwned[0] = cavalierBondRank ?? levelRank;
            cavalierAlsoOwned[1] = cavalierBondProgression;
            if (live != null) return FiltersAdmitEachCompanion(live, cavalierCompanionFeatures, cavalierAlsoOwned, cavalierCompanionCredits) ? null
                    : "Call of the Wild's mixed-class companion filter does not admit the Cavalier companions";
            if (ReferenceEquals(emptyCompanionList, null)) return null;
            foreach (var feature in cavalierCompanionFeatures)
                if (emptyCompanionList.Features == null || !Lists(emptyCompanionList, feature)) return "Call of the Wild's mixed-class companion list does not hold the Cavalier companions";
            return null;
        }
    }
}
