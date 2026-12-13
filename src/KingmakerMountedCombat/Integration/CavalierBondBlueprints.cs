using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Prerequisites;
using Kingmaker.Blueprints.Classes.Selection;
using Kingmaker.Blueprints.Facts;
using Kingmaker.Designers.Mechanics.Facts;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Kingmaker.UnitLogic.FactLogic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // The registered Mounted Combat companions the bond binds to (HorseCompanionBlueprintService). The Cavalier registers only
    // when every one exists: no order may be published without its companion.
    internal sealed class CavalierBondInputs
    {
        internal BlueprintUnit HorseUnit;
        internal BlueprintFeature HorseUpgrade;
        internal BlueprintUnit RidingDogUnit;
        internal BlueprintFeature RidingDogUpgrade;
        // The native AnimalCompanionRank feature every companion source adds to (Druid, Ranger, the Paladin's Divine Mount).
        internal BlueprintFeature LevelRank;
        // The stock Ranger companion selection: its group, mode and the benefits it gives an owner and pet.
        internal BlueprintFeatureSelection StockSelection;
        internal UnityEngine.Sprite HorseIcon;
        internal UnityEngine.Sprite RidingDogIcon;
        // The KMC companion features' native level-up refresh (Feature.Reapply then AddPet.TryUpdatePet), kept on the bond's
        // own pet-granting choices.
        internal bool HorseReapplyOnLevelUp, RidingDogReapplyOnLevelUp;
    }

    // Cavalier charter 01B. Each order's own level 1 entry holds its bond choice, so the order is resolved before the companion
    // in the same native level-up: changing the order in the preview takes its child choice with it. Sword, Lion, Cockatrice,
    // Shroud and Flame offer the KMC Horse to a character without a companion; Paw offers the KMC Riding Dog. A character with a
    // companion continues it (Paw: only the KMC Riding Dog); nothing is replaced or duplicated. The choice adds one rank of the
    // native companion rank, and the bond progression adds one per later Cavalier level, so other sources add and the native
    // mapping and cap hold.
    internal static class CavalierBondBlueprints
    {
        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.Bond.Name", "Mount" },
            { "KMC.Cavalier.Bond.Description", "A cavalier gains the service of a loyal mount: an animal companion using the cavalier level as the effective druid level. A cavalier who already has an animal companion keeps it, and the cavalier's levels advance it; no second companion is gained. Without one, the cavalier gains a horse." },
            { "KMC.Cavalier.PawBond.Name", "Mount (Order of the Paw)" },
            { "KMC.Cavalier.PawBond.Description", "A cavalier of the paw rides a riding dog: an animal companion using the cavalier level as the effective druid level. A cavalier who already has the riding dog keeps it, and the cavalier's levels advance it." },
            { "KMC.Cavalier.Bond.Horse.Name", "Mount: Horse" },
            { "KMC.Cavalier.Bond.Horse.Description", "Your mount is a Large horse. Medium riders, and halfling or gnome Small riders, can ride it." },
            { "KMC.Cavalier.Bond.RidingDog.Name", "Mount: Riding Dog" },
            { "KMC.Cavalier.Bond.RidingDog.Description", "Your mount is a Medium riding dog. It can carry a Small rider such as a halfling." },
            { "KMC.Cavalier.Bond.Continue.Name", "Mount: Your Current Companion" },
            { "KMC.Cavalier.Bond.Continue.Description", "Your existing animal companion becomes your mount, and your cavalier levels advance it. Mounted Combat can seat a rider only on its horse (Medium riders, or halfling and gnome Small riders), on its riding dog (halfling and gnome Small riders) or on a supported mammoth (Medium riders, once it has grown larger than its rider): any other companion still advances, but you cannot ride it." },
            { "KMC.Cavalier.Bond.ContinueDog.Name", "Mount: Your Riding Dog" },
            { "KMC.Cavalier.Bond.ContinueDog.Description", "Your existing riding dog becomes your mount, and your cavalier levels advance it." },
            { "KMC.Cavalier.Bond.Progression.Name", "Mount Advancement" },
            { "KMC.Cavalier.Bond.Progression.Description", "Each cavalier level advances your mount as one druid level would." },
            { "KMC.Cavalier.PawCompanion", "No animal companion, or the riding dog" },
            { "KMC.Cavalier.ExistingRidingDog", "Has the riding dog as animal companion" },
            { "KMC.Cavalier.ExistingCompanion", "Has an animal companion that cavalier levels can advance" },
            { "KMC.Cavalier.NoCompanion", "No animal companion" },
            { "KMC.Cavalier.OrderCompanion", "No animal companion, or one cavalier levels can advance" }
        };

        internal static void Build(CavalierClassGraph graph, CavalierBondInputs bond, CavalierBlueprintHost host)
        {
            RequireInputs(bond);
            graph.Bond = bond;
            var progression = host.Create<BlueprintProgression>("CavalierMountProgression");
            Initialize(progression, "Bond.Progression", "KMC.Cavalier.Bond.Progression", bond.HorseIcon, host, shown: false);
            progression.Classes = new[] { graph.Class };
            progression.Archetypes = new BlueprintArchetype[0];
            progression.UIDeterminatorsGroup = new BlueprintFeatureBase[0];
            progression.UIGroups = new UIGroup[0];
            progression.ExclusiveProgression = null;
            progression.ComponentsArray = new BlueprintComponent[0];
            progression.LevelEntries = Enumerable.Range(2, CavalierProgressionTable.MaximumLevel - 1).Where(CavalierBondPolicy.ProgressionGrantsRank)
                .Select(level => new LevelEntry { Level = level, Features = new List<BlueprintFeatureBase> { bond.LevelRank } }).ToArray();
            graph.BondProgression = progression;

            // Without the KMC Horse (the Horse service faulted) the graph still registers, so a Cavalier who continued a stock
            // companion still loads; no new Horse is offered and the class is not offered (Problems).
            graph.BondHorse = ReferenceEquals(bond.HorseUnit, null) || ReferenceEquals(bond.HorseUpgrade, null) ? null :
                NewCompanion("CavalierMountHorse", "Bond.Horse", "KMC.Cavalier.Bond.Horse", bond.HorseIcon, bond.HorseUnit, bond.HorseUpgrade, bond, host);
            // Without the KMC Riding Dog the graph still registers (a saved Cavalier must load), Paw offers no new dog and the class
            // is not offered (BondProblems).
            graph.BondRidingDog = ReferenceEquals(bond.RidingDogUnit, null) || ReferenceEquals(bond.RidingDogUpgrade, null) ? null :
                NewCompanion("CavalierMountRidingDog", "Bond.RidingDog", "KMC.Cavalier.Bond.RidingDog", bond.RidingDogIcon, bond.RidingDogUnit, bond.RidingDogUpgrade, bond, host);

            graph.BondContinue = host.Create<BlueprintFeature>("CavalierMountContinue");
            Initialize(graph.BondContinue, "Bond.Continue", "KMC.Cavalier.Bond.Continue", bond.HorseIcon, host, shown: true);
            // Any companion, provided Cavalier ranks can advance it: its source reads the native companion rank the bond adds.
            var hasPet = host.Create<CavalierExistingPetPrerequisite>("$KMC_Cavalier_Bond_Continue_HasPet");
            hasPet.AllowNone = false;
            hasPet.AnyPet = true;
            hasPet.RequiredRank = bond.LevelRank;
            hasPet.Text = host.Text("KMC.Cavalier.ExistingCompanion");
            hasPet.Group = Prerequisite.GroupType.All;
            graph.BondContinue.ComponentsArray = new BlueprintComponent[] { hasPet };

            graph.BondContinueDog = host.Create<BlueprintFeature>("CavalierMountContinueRidingDog");
            Initialize(graph.BondContinueDog, "Bond.ContinueDog", "KMC.Cavalier.Bond.ContinueDog", bond.RidingDogIcon, host, shown: true);
            var hasDog = host.Create<CavalierExistingPetPrerequisite>("$KMC_Cavalier_Bond_ContinueDog_HasDog");
            hasDog.AllowNone = false;
            hasDog.Pets = ReferenceEquals(bond.RidingDogUnit, null) ? new BlueprintUnit[0] : new[] { bond.RidingDogUnit };
            hasDog.RequiredRank = bond.LevelRank;
            hasDog.Text = host.Text("KMC.Cavalier.ExistingRidingDog");
            hasDog.Group = Prerequisite.GroupType.All;
            graph.BondContinueDog.ComponentsArray = new BlueprintComponent[] { hasDog };

            graph.BondSelection = NewSelection("CavalierMountSelection", "Bond.Selection", "KMC.Cavalier.Bond", bond.HorseIcon,
                new[] { graph.BondContinue, graph.BondHorse }.Where(item => !ReferenceEquals(item, null)).ToArray(), graph, bond, host);
            graph.BondPawSelection = NewSelection("CavalierPawMountSelection", "Bond.PawSelection", "KMC.Cavalier.PawBond", bond.RidingDogIcon,
                new[] { graph.BondContinueDog, graph.BondRidingDog }.Where(item => !ReferenceEquals(item, null)).ToArray(), graph, bond, host);

            // The class carries the union of the six order rules (Paw's is narrower than the others' "advanceable companion"), so a
            // first-level candidate every order would refuse (a companion Cavalier ranks cannot advance) is refused at the class
            // with the same reason; a character who already has Cavalier levels passes.
            var orderPath = host.Create<CavalierExistingPetPrerequisite>("$KMC_Cavalier_Class_Companion");
            orderPath.AllowNone = true;
            orderPath.AnyPet = true;
            orderPath.RequiredRank = bond.LevelRank;
            orderPath.IgnoredSources = new[] { graph.BondHorse, graph.BondRidingDog }.Where(item => !ReferenceEquals(item, null)).ToArray();
            orderPath.PassesWithLevelsIn = graph.Class;
            orderPath.Text = host.Text("KMC.Cavalier.OrderCompanion");
            orderPath.Group = Prerequisite.GroupType.All;
            orderPath.HideInUI = false;
            graph.Class.ComponentsArray = graph.Class.ComponentsArray.Concat(new BlueprintComponent[] { orderPath }).ToArray();

            foreach (var order in CavalierProgressionTable.Orders)
            {
                var orderProgression = graph.Orders[order];
                orderProgression.LevelEntries = new[]
                {
                    new LevelEntry { Level = CavalierProgressionTable.OrderSelectionLevel, Features = new List<BlueprintFeatureBase> { order == CavalierOrder.Paw ? graph.BondPawSelection : graph.BondSelection } }
                };
                if (order != CavalierOrder.Paw)
                {
                    // An order whose bond could only fail (a companion Cavalier ranks cannot advance) is refused before commit.
                    var advanceable = host.Create<CavalierExistingPetPrerequisite>("$KMC_Cavalier_" + order + "_Companion");
                    advanceable.AllowNone = true;
                    advanceable.AnyPet = true;
                    advanceable.RequiredRank = bond.LevelRank;
                    advanceable.IgnoredSources = new[] { graph.BondHorse, graph.BondRidingDog }.Where(item => !ReferenceEquals(item, null)).ToArray();
                    advanceable.Text = host.Text("KMC.Cavalier.OrderCompanion");
                    advanceable.Group = Prerequisite.GroupType.All;
                    advanceable.HideInUI = false;
                    orderProgression.ComponentsArray = orderProgression.ComponentsArray.Concat(new BlueprintComponent[] { advanceable }).ToArray();
                    continue;
                }
                // Paw is refused before commit to a character whose companion is not the KMC Riding Dog.
                var pawCompanion = host.Create<CavalierExistingPetPrerequisite>("$KMC_Cavalier_Paw_Companion");
                pawCompanion.AllowNone = true;
                pawCompanion.RequiredRank = bond.LevelRank;
                pawCompanion.IgnoredSources = new[] { graph.BondHorse, graph.BondRidingDog }.Where(item => !ReferenceEquals(item, null)).ToArray();
                pawCompanion.Pets = ReferenceEquals(bond.RidingDogUnit, null) ? new BlueprintUnit[0] : new[] { bond.RidingDogUnit };
                pawCompanion.Text = host.Text("KMC.Cavalier.PawCompanion");
                pawCompanion.Group = Prerequisite.GroupType.All;
                pawCompanion.HideInUI = false;
                orderProgression.ComponentsArray = orderProgression.ComponentsArray.Concat(new BlueprintComponent[] { pawCompanion }).ToArray();
            }

            foreach (var blueprint in new BlueprintScriptableObject[] { progression, graph.BondHorse, graph.BondRidingDog, graph.BondContinue, graph.BondContinueDog, graph.BondSelection, graph.BondPawSelection }
                .Where(item => !ReferenceEquals(item, null)))
                graph.Registered.Add(blueprint);
        }

        // What keeps the class from being offered on the bond's side (it stays registered so saves load).
        internal static IEnumerable<string> Problems(CavalierClassGraph graph)
        {
            if (graph?.Bond == null) yield break;
            if (ReferenceEquals(graph.BondRidingDog, null)) yield return "the KMC Riding Dog is not registered, so Order of the Paw has no mount";
            if (ReferenceEquals(graph.BondHorse, null)) yield return "the KMC Horse is not registered, so a cavalier without a companion has no mount";
        }

        internal static void Validate(CavalierClassGraph graph, List<string> problems)
        {
            void Need(bool ok, string text) { if (!ok) problems.Add(text); }
            var bond = graph.Bond;
            Need(bond != null && graph.BondSelection != null && graph.BondPawSelection != null && graph.BondProgression != null, "bond incomplete");
            if (problems.Count > 0) return;
            var choices = new[] { graph.BondContinue, graph.BondHorse }.Where(item => !ReferenceEquals(item, null)).ToArray();
            Need(graph.BondSelection.AllFeatures.Length == choices.Length && graph.BondSelection.AllFeatures.Zip(choices, ReferenceEquals).All(same => same) &&
                graph.BondSelection.Obligatory && !graph.BondSelection.IgnorePrerequisites && (ReferenceEquals(graph.BondHorse, null) == ReferenceEquals(bond.HorseUnit, null)),
                "bond choice: continue or the Horse");
            var pawChoices = new[] { graph.BondContinueDog, graph.BondRidingDog }.Where(item => !ReferenceEquals(item, null)).ToArray();
            Need(graph.BondPawSelection.AllFeatures.Length == pawChoices.Length && graph.BondPawSelection.AllFeatures.Zip(pawChoices, ReferenceEquals).All(same => same) &&
                graph.BondPawSelection.Obligatory && !graph.BondPawSelection.IgnorePrerequisites &&
                (ReferenceEquals(graph.BondRidingDog, null) == ReferenceEquals(bond.RidingDogUnit, null)), "Paw bond choice: the dog continued or the Riding Dog");
            foreach (var selection in new[] { graph.BondSelection, graph.BondPawSelection })
            {
                var apply = selection.ComponentsArray.OfType<AddFeatureOnApply>().ToArray();
                Need(apply.Count(value => ReferenceEquals(value.Feature, bond.LevelRank)) == 1 && apply.Count(value => ReferenceEquals(value.Feature, graph.BondProgression)) == 1,
                    selection.AssetGuid + " adds one rank and the bond progression");
            }
            Need(graph.BondProgression.Classes.Length == 1 && ReferenceEquals(graph.BondProgression.Classes[0], graph.Class) && graph.BondProgression.LevelEntries.Length == 19 &&
                graph.BondProgression.LevelEntries.Select(entry => entry.Level).SequenceEqual(Enumerable.Range(2, 19)) &&
                graph.BondProgression.LevelEntries.All(entry => entry.Features.Count == 1 && ReferenceEquals(entry.Features[0], bond.LevelRank)), "one rank per Cavalier level 2-20");
            foreach (var pair in new[] { new { feature = graph.BondHorse, unit = bond.HorseUnit, upgrade = bond.HorseUpgrade, reapply = bond.HorseReapplyOnLevelUp },
                new { feature = graph.BondRidingDog, unit = bond.RidingDogUnit, upgrade = bond.RidingDogUpgrade, reapply = bond.RidingDogReapplyOnLevelUp } }
                .Where(item => !ReferenceEquals(item.feature, null)))
            {
                var addPet = pair.feature.ComponentsArray.OfType<HorseCompanionAddPet>().SingleOrDefault();
                var noPet = pair.feature.ComponentsArray.OfType<CavalierExistingPetPrerequisite>().SingleOrDefault();
                Need(addPet != null && ReferenceEquals(addPet.Pet, pair.unit) && ReferenceEquals(addPet.LevelRank, bond.LevelRank) && ReferenceEquals(addPet.UpgradeFeature, pair.upgrade) &&
                    addPet.UpgradeLevel == 4 && noPet != null && noPet.AllowNone && !noPet.AnyPet && noPet.Pets.Length == 0 && pair.feature.ReapplyOnLevelUp == pair.reapply,
                    pair.feature.AssetGuid + " grants its companion only to a character without one, refreshed at level-up like the KMC companions");
            }
            foreach (var order in CavalierProgressionTable.Orders)
            {
                var entries = graph.Orders[order].LevelEntries;
                Need(entries.Length == 1 && entries[0].Level == 1 && entries[0].Features.Count == 1 &&
                    ReferenceEquals(entries[0].Features[0], order == CavalierOrder.Paw ? graph.BondPawSelection : graph.BondSelection), order + " resolves its own bond choice at level 1");
                var companion = graph.Orders[order].ComponentsArray.OfType<CavalierExistingPetPrerequisite>().ToArray();
                Need(order == CavalierOrder.Paw ? companion.Length == 1 && companion[0].AllowNone && companion[0].Pets.SequenceEqual(ReferenceEquals(bond.RidingDogUnit, null) ? new BlueprintUnit[0] : new[] { bond.RidingDogUnit })
                    : companion.Length == 1 && companion[0].AllowNone && companion[0].AnyPet && ReferenceEquals(companion[0].RequiredRank, bond.LevelRank), order + " companion rule");
            }
        }

        private static void RequireInputs(CavalierBondInputs bond)
        {
            var missing = new List<string>();
            if (bond == null) missing.Add("all companion inputs");
            else
            {
                if (ReferenceEquals(bond.LevelRank, null)) missing.Add("the native companion rank");
                if (ReferenceEquals(bond.StockSelection, null)) missing.Add("the stock companion selection");
            }
            if (missing.Count > 0)
                throw new InvalidOperationException("Cavalier was not registered: its mount bond needs " + string.Join(", ", missing) + ", which Mounted Combat did not register; nothing was changed.");
        }

        private static BlueprintFeature NewCompanion(string objectName, string key, string textKey, UnityEngine.Sprite icon, BlueprintUnit unit, BlueprintFeature upgrade,
            CavalierBondInputs bond, CavalierBlueprintHost host)
        {
            var feature = host.Create<BlueprintFeature>(objectName);
            Initialize(feature, key, textKey, icon, host, shown: true);
            // No companion at all: neither a companion fact nor a pet linked by another provider (the bond's own rule, which
            // also reads the linked pet; the native PrerequisitePet reads only the facts).
            var noPet = host.Create<CavalierExistingPetPrerequisite>("$KMC_" + objectName + "_NoPet");
            noPet.AllowNone = true;
            noPet.AnyPet = false;
            noPet.Pets = new BlueprintUnit[0];
            noPet.Text = host.Text("KMC.Cavalier.NoCompanion");
            noPet.Group = Prerequisite.GroupType.All;
            var addPet = host.Create<HorseCompanionAddPet>("$KMC_" + objectName + "_AddPet");
            addPet.Pet = unit;
            addPet.LevelRank = bond.LevelRank;
            addPet.UpgradeFeature = upgrade;
            addPet.UpgradeLevel = 4;
            feature.ComponentsArray = new BlueprintComponent[] { noPet, addPet };
            feature.ReapplyOnLevelUp = ReferenceEquals(unit, bond.RidingDogUnit) ? bond.RidingDogReapplyOnLevelUp : bond.HorseReapplyOnLevelUp;
            return feature;
        }

        private static BlueprintFeatureSelection NewSelection(string objectName, string key, string textKey, UnityEngine.Sprite icon, BlueprintFeature[] choices,
            CavalierClassGraph graph, CavalierBondInputs bond, CavalierBlueprintHost host)
        {
            var selection = host.Create<BlueprintFeatureSelection>(objectName);
            Initialize(selection, key, textKey, icon, host, shown: true);
            selection.IgnorePrerequisites = false;
            selection.Obligatory = true;
            selection.Mode = bond.StockSelection.Mode;
            selection.Group = bond.StockSelection.Group;
            selection.Group2 = bond.StockSelection.Group2;
            selection.AllFeatures = choices.ToArray();
            selection.Features = choices.ToArray();
            var components = new List<BlueprintComponent>();
            var rank = host.Create<AddFeatureOnApply>("$KMC_" + objectName + "_Rank");
            rank.Feature = bond.LevelRank;
            components.Add(rank);
            var progression = host.Create<AddFeatureOnApply>("$KMC_" + objectName + "_Progression");
            progression.Feature = graph.BondProgression;
            components.Add(progression);
            // Whatever the stock companion selection gives its owner and its pet, the bond gives too (as the Divine Mount does).
            var index = 0;
            foreach (var component in bond.StockSelection.ComponentsArray)
            {
                index++;
                if (component is AddFeatureToCompanion toCompanion)
                {
                    var copy = host.Create<CavalierPetBenefit>("$KMC_" + objectName + "_Stock_" + index);
                    copy.Feature = toCompanion.Feature;
                    components.Add(copy);
                }
                else if (component is AddFacts facts)
                {
                    var copy = host.Create<AddFacts>("$KMC_" + objectName + "_StockFacts_" + index);
                    copy.Facts = facts.Facts == null ? new BlueprintUnitFact[0] : (BlueprintUnitFact[])facts.Facts.Clone();
                    components.Add(copy);
                }
            }
            selection.ComponentsArray = components.ToArray();
            return selection;
        }

        private static void Initialize(BlueprintFeature feature, string key, string textKey, UnityEngine.Sprite icon, CavalierBlueprintHost host, bool shown)
        {
            CavalierClassBlueprints.InitializeFeature(feature, key, textKey, icon, host);
            feature.HideInUI = !shown;
            feature.HideInCharacterSheetAndLevelUp = !shown;
        }
    }

    // A companion rule decided by the companion feature the character owns (its AddPet's unit), as the native PrerequisitePet
    // decides "has a companion". AllowNone admits a character without one.
    internal sealed class CavalierExistingPetPrerequisite : Prerequisite
    {
        public bool AllowNone;
        // Any companion (Pets ignored); otherwise one of Pets.
        public bool AnyPet;
        public BlueprintUnit[] Pets = new BlueprintUnit[0];
        // When set, the companion's source must advance it by this native rank (so Cavalier ranks advance it).
        public BlueprintFeature RequiredRank;
        // Companion sources ignored (the bond's own provisional choices in the same level-up preview, for the order rules).
        public BlueprintFeature[] IgnoredSources = new BlueprintFeature[0];
        public Kingmaker.Localization.LocalizedString Text;
        // When set, a character who already has levels in this class passes (the class-level rule decides the first level only).
        public BlueprintCharacterClass PassesWithLevelsIn;

        // The companion sources the character owns (other than the one being selected). Null when they disagree with each
        // other or with the linked pet: an ambiguous companion admits nothing.
        internal static AddPet CurrentSource(UnitDescriptor unit, FeatureSelectionState selectionState, out bool ambiguous, BlueprintFeature[] ignored = null)
        {
            var selected = selectionState?.SelectedItem?.Feature;
            var sources = unit.Progression.Features.Enumerable.Where(fact => fact.Get<AddPet>() != null && !ReferenceEquals(fact.Blueprint, selected) &&
                    (ignored == null || Array.IndexOf(ignored, fact.Blueprint) < 0))
                .Select(fact => fact.Get<AddPet>()).ToArray();
            // More than one companion source is not an ordinary state (a second class takes the empty companion): ambiguous.
            ambiguous = sources.Length > 1;
            var linked = unit.Pet?.Blueprint;
            // A linked pet with no companion source the bond can read (another provider's link, even one not resolved right now),
            // or one that differs from the source, is a companion the bond cannot classify: it admits nothing.
            if (!ambiguous && sources.Length == 0 && (!ReferenceEquals(linked, null) || !string.IsNullOrEmpty(unit.PetUniqueId))) ambiguous = true;
            // A saved link that does not resolve right now cannot be compared with the source's animal: ambiguous too.
            if (!ambiguous && sources.Length > 0 && ReferenceEquals(linked, null) && !string.IsNullOrEmpty(unit.PetUniqueId)) ambiguous = true;
            if (!ambiguous && sources.Length > 0 && !ReferenceEquals(linked, null) && !ReferenceEquals(linked, sources[0].Pet)) ambiguous = true;
            // The same blueprint is not enough: the linked animal must be the one this source spawned (the deferred updater
            // advances only that one).
            if (!ambiguous && sources.Length > 0)
            {
                // Compared by the saved unit ids (no unit lookup): a source that spawned another animal than the linked one.
                var spawnedId = SpawnedPetId(sources[0]);
                var linkedId = unit.PetUniqueId;
                // A linked animal the source never spawned (no spawned id at all) is not the source's either; nor is a spawned
                // animal the owner is no longer linked to (it may belong to another master). A companion not yet spawned has
                // neither id and stays legal.
                if (!string.Equals(spawnedId ?? "", linkedId ?? "", StringComparison.Ordinal)) ambiguous = true;
            }
            // A linked animal whose own saved master is another character is not advanced for this owner either. The owner is
            // known by its own unit id or, during a level-up preview, by the native builder's leveling unit.
            // A resolved linked animal with no saved master at all cannot be shown to be this owner's either (advancement and the
            // pet benefits both need the animal to point back to its owner): refused until the ownership is established.
            if (!ambiguous && sources.Length > 0 && unit.Pet != null)
            {
                var masterId = unit.Pet.Descriptor?.Master.UniqueId;
                if (string.IsNullOrEmpty(masterId) || !string.Equals(masterId, unit.Unit?.UniqueId, StringComparison.Ordinal) &&
                    !string.Equals(masterId, SafeLevelingUnitId(unit), StringComparison.Ordinal)) ambiguous = true;
            }
            return ambiguous || sources.Length == 0 ? null : sources[0];
        }

        // The native builder's leveling unit, its preview and the leveling unit's id (null when no builder is open); only this
        // external lookup is replaceable for detached tests.
        internal static Func<Tuple<UnitDescriptor, UnitDescriptor, string>> BuilderLookup = NativeBuilder;

        private static string SafeLevelingUnitId(UnitDescriptor unit)
        {
            try { return LevelingUnitId(unit, BuilderLookup?.Invoke()); } catch (Exception) { return null; }
        }

        // The leveling unit's id, only when the descriptor evaluated is that builder's own unit or preview (null otherwise).
        internal static string LevelingUnitId(UnitDescriptor unit, Tuple<UnitDescriptor, UnitDescriptor, string> builder)
        {
            if (builder == null || unit == null || !(ReferenceEquals(builder.Item1, unit) || ReferenceEquals(builder.Item2, unit))) return null;
            return builder.Item3;
        }

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static Tuple<UnitDescriptor, UnitDescriptor, string> NativeBuilder()
        {
            var controller = Kingmaker.Game.Instance?.UI?.CharacterBuildController?.LevelUpController;
            return controller == null ? null : Tuple.Create(controller.Unit, controller.Preview, controller.Unit?.Unit?.UniqueId);
        }

        internal static BlueprintUnit CurrentPet(UnitDescriptor unit, FeatureSelectionState selectionState) => CurrentSource(unit, selectionState, out _)?.Pet;

        private static readonly System.Reflection.FieldInfo SpawnedPetRefField =
            typeof(AddPet).GetField("m_SpawnedPetRef", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);

        internal static string SpawnedPetId(AddPet source) =>
            SpawnedPetRefField == null || source == null ? null : ((Kingmaker.EntitySystem.Entities.UnitReference)SpawnedPetRefField.GetValue(source)).UniqueId;

        public override bool Check(FeatureSelectionState selectionState, UnitDescriptor unit, LevelUpState state)
        {
            if (!ReferenceEquals(PassesWithLevelsIn, null) && unit.Progression.GetClassLevel(PassesWithLevelsIn) > 0) return true;
            var source = CurrentSource(unit, selectionState, out var ambiguous, IgnoredSources);
            if (ambiguous) return false;
            if (source == null) return AllowNone;
            if (!ReferenceEquals(RequiredRank, null) && !ReferenceEquals(source.LevelRank, RequiredRank)) return false;
            return AnyPet || Pets != null && Pets.Any(value => ReferenceEquals(value, source.Pet));
        }

        public override string GetUIText() => Text == null ? "Companion rule" : (string)Text;
    }
    // Shared by the two bonds that give a pet the stock companion benefits (the Paladin's Divine Mount and the Cavalier's bond).
    // A bond holds a claim on a pet benefit (saved with the owner's fact, by pet unique id) when it added it, or when it found it
    // already held by the other bond's claim (a shared hold). A benefit is taken away only by a claiming bond that is the last
    // grantor: while another bond grants it the claim is handed over, and while a native AddFeatureToCompanion (a Ranger's or
    // Druid's own selection) grants it, it stays. A benefit the pet holds with no bond claim (independently) is never removed by
    // a bond. The native fact model keeps one fact per blueprint (FeatureCollection.AddFact adds a rank, capped at the
    // blueprint's Ranks, so ranks cannot count grantors), so the claims are kept on the bonds' own components.
    internal static class BondPetBenefits
    {
        // The two writes to the pet's facts; replaceable only for detached tests (a native Feature cannot be built offline).
        internal static Action<FeatureCollection, BlueprintFeature> AddToPet = (features, feature) => features.AddFeature(feature);
        internal static Action<FeatureCollection, BlueprintFeature> RemoveFromPet = (features, feature) => features.RemoveFact(feature);

        // Whether another bond component of this owner (not on the fact self) claims this feature on this pet.
        internal static bool OtherBondClaims(UnitDescriptor owner, Fact self, BlueprintFeature feature, string petId)
        {
            if (owner?.Progression?.Features == null || string.IsNullOrEmpty(petId)) return false;
            foreach (var fact in owner.Progression.Features.RawFacts)
            {
                if (ReferenceEquals(fact, self)) continue;
                foreach (var component in fact.Components)
                {
                    if (component is CavalierPetBenefit cavalier && ReferenceEquals(cavalier.Feature, feature) && cavalier.Claims(petId)) return true;
                    if (component is DivineMountPetBenefit divine && divine.ClaimsShared(feature, petId)) return true;
                }
            }
            return false;
        }

        // Hands this claim to every other bond component of the owner that grants the same feature (they now hold it).
        internal static bool HandOver(UnitDescriptor owner, Fact self, BlueprintFeature feature, string petId)
        {
            var handed = false;
            if (owner?.Progression?.Features == null || string.IsNullOrEmpty(petId)) return false;
            foreach (var fact in owner.Progression.Features.RawFacts)
            {
                if (ReferenceEquals(fact, self)) continue;
                foreach (var component in fact.Components)
                {
                    if (component is CavalierPetBenefit cavalier && ReferenceEquals(cavalier.Feature, feature)) { cavalier.TakeClaim(petId); handed = true; }
                    else if (component is DivineMountPetBenefit divine && divine.TakesShared(feature, petId)) handed = true;
                }
            }
            return handed;
        }

        // Whether the pet earns this feature on its own: a progression it holds grants it at a level the pet has reached (or at
        // level 0). The native collection keeps one fact per blueprint, so a later independent grant of a feature the bond already
        // added leaves no separate fact; this is the record that survives, and a bond never takes such a feature away.
        internal static bool PetEarns(UnitDescriptor pet, BlueprintFeature feature)
        {
            if (pet?.Progression?.Features == null || ReferenceEquals(feature, null)) return false;
            // A fact the pet holds (a selected feat, a level feature) that adds the feature.
            foreach (var fact in pet.Progression.Features.RawFacts)
                if (!ReferenceEquals(fact.Blueprint, feature) && Grants(fact.Blueprint as BlueprintUnitFact, feature, 0)) return true;
            foreach (var fact in pet.Progression.Features.RawFacts)
            {
                if (!(fact.Blueprint is BlueprintProgression progression) || progression.LevelEntries == null) continue;
                var level = progression.Classes != null && progression.Classes.Length > 0
                    ? progression.Classes.Max(characterClass => pet.Progression.GetClassLevel(characterClass)) : pet.Progression.CharacterLevel;
                if (progression.LevelEntries.Any(entry => entry.Level <= level && entry.Features != null && entry.Features.Any(item => Grants(item as BlueprintUnitFact, feature, 0)))) return true;
            }
            return false;
        }

        // A fact grants the feature itself, or through the facts it adds (AddFacts, nested a few levels).
        private static bool Grants(BlueprintUnitFact fact, BlueprintFeature feature, int depth)
        {
            if (ReferenceEquals(fact, null) || depth > 3) return false;
            if (ReferenceEquals(fact, feature)) return true;
            return fact.ComponentsArray != null && fact.ComponentsArray.OfType<AddFacts>()
                .Any(add => add.Facts != null && add.Facts.Any(item => Grants(item, feature, depth + 1)));
        }

        // The bond's write: claimed before it (so a write that throws after adding the fact stays the bond's), and released (the
        // claim cleared: a claim is only ever on a fact the bond added) if the write throws before adding anything, so a copy
        // another effect supplies later is never taken for the bond's.
        internal static void ClaimedAdd(FeatureCollection features, BlueprintFeature feature, Action claim, Action release)
        {
            claim();
            try { AddToPet(features, feature); }
            catch
            {
                if (!features.HasFact(feature)) release();
                throw;
            }
        }

        // A write that threw before adding the fact proves every bond claim on this pet for this feature stale (a claim names only
        // a fact a bond added, and the fact is absent): all of them are cleared. A claim on another pet is untouched.
        internal static void ClearStaleClaims(UnitDescriptor owner, BlueprintFeature feature, string petId)
        {
            if (owner?.Progression?.Features == null || string.IsNullOrEmpty(petId)) return;
            foreach (var fact in owner.Progression.Features.RawFacts)
                foreach (var component in fact.Components)
                {
                    if (component is CavalierPetBenefit cavalier && ReferenceEquals(cavalier.Feature, feature)) cavalier.ReleaseClaim(petId);
                    else if (component is DivineMountPetBenefit divine) divine.ClearShared(feature, petId);
                }
        }

        // A bond's saved claim is a set of pet unique ids ('|'-separated; a single id, as older saves hold, is a one-element set),
        // so a grant to a temporary replacement pet never erases the claim on the original pet.
        internal static bool ClaimHas(string set, string petId) =>
            !string.IsNullOrEmpty(set) && !string.IsNullOrEmpty(petId) && set.Split('|').Contains(petId, StringComparer.Ordinal);

        internal static string ClaimAdd(string set, string petId) =>
            string.IsNullOrEmpty(petId) || ClaimHas(set, petId) ? set : string.IsNullOrEmpty(set) ? petId : set + "|" + petId;

        internal static string ClaimRemove(string set, string petId)
        {
            if (!ClaimHas(set, petId)) return set;
            var rest = set.Split('|').Where(item => !string.Equals(item, petId, StringComparison.Ordinal)).ToArray();
            return rest.Length == 0 ? null : string.Join("|", rest);
        }

        // The live unit with this unique id (the game's own unit pool); replaceable only for detached tests.
        internal static Func<string, UnitDescriptor> PetById = NativePetById;

        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static UnitDescriptor NativePetById(string id)
        {
            try { return Kingmaker.Game.Instance?.State?.Units?[id]?.Descriptor; } catch (Exception) { return null; }
        }

        // At withdrawal, a bond's claims on pets other than the current one (an original pet replaced by a temporary one, then
        // recovered): each such pet that is loaded and still names this owner as its master loses the bond's copy, under the same
        // rules (another bond that grants it takes the claim; a native grant or the pet's own earning keeps it).
        internal static void WithdrawFromOtherPets(UnitDescriptor owner, Fact self, BlueprintFeature feature, string claims, string currentPetId)
        {
            if (string.IsNullOrEmpty(claims) || ReferenceEquals(feature, null)) return;
            foreach (var id in claims.Split('|'))
            {
                if (string.IsNullOrEmpty(id) || string.Equals(id, currentPetId, StringComparison.Ordinal)) continue;
                UnitDescriptor pet;
                try { pet = PetById?.Invoke(id); } catch (Exception) { continue; }
                var features = pet?.Progression?.Features;
                if (features == null || !string.Equals(pet.Master.UniqueId, owner?.Unit?.UniqueId, StringComparison.Ordinal) || !features.HasFact(feature)) continue;
                if (HandOver(owner, self, feature, id) || NativeGrants(owner, self, feature) || PetEarns(pet, feature)) continue;
                RemoveFromPet(features, feature);
            }
        }

        // Whether a native AddFeatureToCompanion on another fact of the owner grants this feature.
        internal static bool NativeGrants(UnitDescriptor owner, Fact self, BlueprintFeature feature) =>
            owner?.Progression?.Features != null && owner.Progression.Features.RawFacts.Any(fact => !ReferenceEquals(fact, self) && !ReferenceEquals(fact.Blueprint, null) &&
                fact.Blueprint.ComponentsArray.Any(component => component is AddFeatureToCompanion native && ReferenceEquals(native.Feature, feature)));

        // Every activation marks the owner (whatever its outcome: false, an exception, which still propagates as the original
        // diagnostic, or nothing to do while the pet link is away), so the next synchronization runs the owner's benefits once
        // instead of trusting its settled entry.
        internal static void Attempt(UnitDescriptor owner, Func<bool> apply)
        {
            if (!CavalierPetBenefit.MayWrite(owner)) return;
            try { apply(); }
            finally { CavalierPetBenefit.Mark(owner); }
        }
    }

    // The stock companion benefits the bond gives the pet (copied from the Ranger selection, as the Divine Mount does), with the
    // claim rules of BondPetBenefits.
    internal sealed class CavalierPetBenefit : OwnedGameLogicComponent<UnitDescriptor>
    {
        public BlueprintFeature Feature;

        // The Horse service's world write gate (closed while loading or while a save worker serializes the units); the
        // synchronization applies a deferred benefit once it opens.
        internal static Func<bool> WriteAllowed;

        // Owners whose apply was skipped at a closed gate or did not settle: the synchronization drops their settled entry and
        // applies, and keeps the mark until every benefit of the owner settles.
        internal static readonly HashSet<string> SkippedOwners = new HashSet<string>(StringComparer.Ordinal);

        // An unbound gate refuses writes (the composition root binds it; the synchronization treats a missing gate the same way).
        internal static bool MayWrite(UnitDescriptor owner)
        {
            if (WriteAllowed != null && WriteAllowed()) return true;
            Mark(owner);
            return false;
        }

        internal static void Mark(UnitDescriptor owner)
        {
            var id = owner?.Unit?.UniqueId;
            if (!string.IsNullOrEmpty(id)) SkippedOwners.Add(id);
        }

        internal static bool Refuse() => false;

        public override void OnFactActivate() => BondPetBenefits.Attempt(Owner, TryApply);

        public override void OnTurnOn()
        {
            base.OnTurnOn();
            BondPetBenefits.Attempt(Owner, TryApply);
        }

        // The pet (by unique id) this bond holds a claim on the benefit for (saved with the fact). A replacement pet's own fact
        // is not the bond's to take away.
        [Newtonsoft.Json.JsonProperty]
        private string addedTo;

        internal bool Claims(string petId) => BondPetBenefits.ClaimHas(addedTo, petId);

        internal void TakeClaim(string petId) => addedTo = BondPetBenefits.ClaimAdd(addedTo, petId);

        internal void ReleaseClaim(string petId) => addedTo = BondPetBenefits.ClaimRemove(addedTo, petId);

        // Withdrawal follows the native fact lifecycle (ungated, as the native AddFeatureToCompanion): a withdrawal that overlaps a
        // save worker is an observation still to verify in the game.
        public override void OnFactDeactivate()
        {
            var petId = Owner.Pet?.UniqueId;
            BondPetBenefits.WithdrawFromOtherPets(Owner, Fact, Feature, addedTo, petId);
            var features = PetFeatures();
            if (features == null || ReferenceEquals(Feature, null) || !Claims(petId)) return;
            var has = features.HasFact(Feature);
            // Another bond that grants it now holds it; a native grantor keeps it; a benefit the pet earns on its own stays;
            // otherwise the last claim takes it away.
            var handed = has && BondPetBenefits.HandOver(Owner, Fact, Feature, petId);
            if (ShouldRemove(true, has, handed || BondPetBenefits.NativeGrants(Owner, Fact, Feature) || BondPetBenefits.PetEarns(Owner.Pet.Descriptor, Feature)))
                BondPetBenefits.RemoveFromPet(features, Feature);
            addedTo = BondPetBenefits.ClaimRemove(addedTo, petId);
        }

        // False while the pet is linked but not yet settled (its master link not resolved), so the synchronization tries again.
        internal bool TryApply()
        {
            if (ReferenceEquals(Feature, null) || Owner.Unit?.HoldingState == null || Owner.Pet == null) return true;
            var features = PetFeatures();
            if (features == null) return false;
            var petId = Owner.Pet.UniqueId;
            if (features.HasFact(Feature))
            {
                // Present already: the bond's own earlier write (claimed before writing), or a hold another bond claims (shared). A
                // benefit held with no bond claim (independently) is never claimed.
                if (!Claims(petId) && BondPetBenefits.OtherBondClaims(Owner, Fact, Feature, petId)) TakeClaim(petId);
                return true;
            }
            // Claimed before the write (and saved with the fact), so a write that throws after adding the fact is still the
            // bond's, whether the next apply or a withdrawal comes first; released if it throws before adding it.
            BondPetBenefits.ClaimedAdd(features, Feature, () => TakeClaim(petId),
                () => { ReleaseClaim(petId); BondPetBenefits.ClearStaleClaims(Owner, Feature, petId); });
            return true;
        }

        internal static bool ShouldRemove(bool addedByBond, bool petHasIt, bool otherSourceGrants) => addedByBond && petHasIt && !otherSourceGrants;

        internal static bool OtherSourceGrants(UnitDescriptor owner, Kingmaker.Blueprints.Facts.Fact self, BlueprintFeature feature) =>
            owner.Progression.Features.Enumerable.Any(fact => !ReferenceEquals(fact, self) && !ReferenceEquals(fact.Blueprint, null) &&
                fact.Blueprint.ComponentsArray.Any(component => component is AddFeatureToCompanion native && ReferenceEquals(native.Feature, feature) ||
                    component is DivineMountPetBenefit divine && ReferenceEquals(divine.Feature, feature) ||
                    component is CavalierPetBenefit cavalier && ReferenceEquals(cavalier.Feature, feature)));

        // Only the owner's own pet: an animal whose master is another character is never touched.
        private FeatureCollection PetFeatures()
        {
            if (Owner.Unit?.HoldingState == null) return null;
            var pet = Owner.Pet;
            if (pet?.Descriptor == null || !ReferenceEquals(pet.Descriptor.Master.Value, Owner.Unit)) return null;
            return pet.Descriptor.Progression?.Features;
        }
    }
}
