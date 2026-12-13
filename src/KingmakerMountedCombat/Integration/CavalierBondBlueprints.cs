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
            if (!ambiguous && sources.Length > 0)
            {
                var masterId = unit.Pet?.Descriptor?.Master.UniqueId;
                if (!string.IsNullOrEmpty(masterId) && !string.Equals(masterId, unit.Unit?.UniqueId, StringComparison.Ordinal) &&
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
    // The stock companion benefits the bond gives the pet (copied from the Ranger selection, as the Divine Mount does). Unlike the
    // native AddFeatureToCompanion, it takes a benefit away only when no other fact of the owner grants the same one, so a
    // Ranger's or Druid's benefit is never removed by the Cavalier bond.
    internal sealed class CavalierPetBenefit : OwnedGameLogicComponent<UnitDescriptor>
    {
        public BlueprintFeature Feature;

        // The Horse service's world write gate (closed while loading or while a save worker serializes the units); the
        // synchronization applies a deferred benefit once it opens.
        internal static Func<bool> WriteAllowed;

        // Owners whose activation was skipped at a closed gate: the synchronization drops their settled entry and applies.
        internal static readonly HashSet<string> SkippedOwners = new HashSet<string>(StringComparer.Ordinal);

        internal static bool MayWrite(UnitDescriptor owner)
        {
            if (WriteAllowed == null || WriteAllowed()) return true;
            var id = owner?.Unit?.UniqueId;
            if (!string.IsNullOrEmpty(id)) SkippedOwners.Add(id);
            return false;
        }

        internal static bool Refuse() => false;

        public override void OnFactActivate() { if (MayWrite(Owner)) ApplyOrMark(); }

        public override void OnTurnOn()
        {
            base.OnTurnOn();
            if (MayWrite(Owner)) ApplyOrMark();
        }

        // A callback whose apply could not settle (the pet's master link not yet resolved) marks the owner, so the
        // synchronization does not take its settled entry for the same pet at the same Hit Dice as done.
        private void ApplyOrMark()
        {
            if (TryApply()) return;
            var id = Owner?.Unit?.UniqueId;
            if (!string.IsNullOrEmpty(id)) SkippedOwners.Add(id);
        }


        // Whether this bond added the benefit (saved with the fact): a benefit the pet already had is never taken away by the bond.
        // The pet (by unique id) the bond added the benefit to; a replacement pet's own fact is not the bond's to take away.
        [Newtonsoft.Json.JsonProperty]
        private string addedTo;

        public override void OnFactDeactivate()
        {
            var features = PetFeatures();
            var petId = Owner.Pet?.UniqueId;
            if (features == null || ReferenceEquals(Feature, null) ||
                !ShouldRemove(petId != null && string.Equals(addedTo, petId, StringComparison.Ordinal), features.HasFact(Feature), OtherSourceGrants(Owner, Fact, Feature))) return;
            features.RemoveFact(Feature);
            addedTo = null;
        }

        // False while the pet is linked but not yet settled (its master link not resolved), so the synchronization tries again.
        internal bool TryApply()
        {
            if (ReferenceEquals(Feature, null) || Owner.Unit?.HoldingState == null || Owner.Pet == null) return true;
            var features = PetFeatures();
            if (features == null) return false;
            // A benefit already on the pet (its own, or another source's) is never claimed: the bond takes away only what it added.
            if (features.HasFact(Feature)) return true;
            features.AddFeature(Feature);
            addedTo = Owner.Pet?.UniqueId;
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
