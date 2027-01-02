using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Classes.Selection;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Another mod can add a favored class choice. It reads the class list once, while the library loads, when the Cavalier cannot exist yet
    // (it needs the companions, the texts and other mods' feats, and a hidden class is in no list at all). So the Cavalier's entry is made
    // here, after that mod's own for the fighter: a progression whose every level offers the general rewards. Without that mod there is no
    // entry and nothing else changes. Beside it both blueprints are registered with the class, offered or not and whatever shape its data
    // have, so a save that names them loads and levels on; they stand in the lists a player can choose from only while the class is offered
    // and the shape is the known one.
    internal static class CavalierFavoredClass
    {
        private const string FighterEntryGuid = "28822bba616fa53cf8859f5f2969e11c";
        // One hit point; half a skill rank, and the whole one that follows it.
        private static readonly string[] GeneralRewards = { "c16eded5cc1948faab43177135fc7845", "e2aa9c64c4a20ac03e39e52e2c4897d3", "c89e40e58ef24c59af77c50eff6dbc1b" };

        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.FavoredClass.Name", "Favored Class - Cavalier" }
        };

        internal static void Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            if (!byId.TryGetValue(FighterEntryGuid, out var held) || ReferenceEquals(held, null)) return;
            var general = GeneralRewards.Select(guid => byId.TryGetValue(guid, out var reward) ? reward as BlueprintFeature : null).Where(reward => !ReferenceEquals(reward, null)).ToArray();
            var entry = held as BlueprintProgression;
            var rewards = entry?.LevelEntries?.FirstOrDefault()?.Features?.FirstOrDefault() as BlueprintFeatureSelection;
            if (ReferenceEquals(rewards, null) || general.Length != GeneralRewards.Length || !general.All(reward => rewards.AllFeatures?.Contains(reward) == true) ||
                entry.Classes?.Length != 1 || !ReferenceEquals(entry.Classes[0], graph.Fighter) || entry.LevelEntries.Length != CavalierProgressionTable.MaximumLevel ||
                !entry.LevelEntries.Select((level, index) => level?.Level == index + 1 && level.Features?.Count == 1 && ReferenceEquals(level.Features[0], rewards)).All(known => known))
            {
                graph.Warnings.Add("the favored class entry of the fighter (" + FighterEntryGuid + ") has an unknown shape, so the Cavalier is not offered as a favored class");
                entry = null;
                rewards = null;
            }

            var selection = host.Create<BlueprintFeatureSelection>("CavalierFavoredClassSelection");
            Present(selection, rewards, "FavoredClass.Selection", host);
            if (!ReferenceEquals(rewards, null))
            {
                selection.IgnorePrerequisites = rewards.IgnorePrerequisites;
                selection.Obligatory = rewards.Obligatory;
                selection.Mode = rewards.Mode;
                selection.Group = rewards.Group;
                selection.Group2 = rewards.Group2;
            }
            selection.Features = new BlueprintFeature[0];
            selection.AllFeatures = general;

            var progression = host.Create<BlueprintProgression>("CavalierFavoredClassProgression");
            Present(progression, entry, "FavoredClass.Progression", host);
            progression.Classes = new[] { graph.Class };
            progression.Archetypes = new BlueprintArchetype[0];
            progression.UIDeterminatorsGroup = new BlueprintFeatureBase[0];
            progression.UIGroups = new UIGroup[0];
            progression.ExclusiveProgression = null;
            progression.LevelEntries = Enumerable.Range(1, CavalierProgressionTable.MaximumLevel).Select(level => new LevelEntry { Level = level, Features = new List<BlueprintFeatureBase> { selection } }).ToArray();
            graph.FavoredClass = progression;
            graph.FavoredClassDonor = entry;
            graph.Registered.Add(progression);
            graph.Registered.Add(selection);
        }

        // As the fighter's own: its description, flags, groups and components, under the Cavalier's name. Without a known one: plain, the
        // rewards' selection hidden as that mod hides its own.
        private static void Present(BlueprintFeature feature, BlueprintFeature donor, string key, CavalierBlueprintHost host)
        {
            var name = host.Text("KMC.Cavalier.FavoredClass.Name");
            if (!ReferenceEquals(donor, null)) CavalierClassBlueprints.PresentAs(feature, donor);
            else CavalierClassBlueprints.Describe(feature, name);
            CavalierClassBlueprints.Rename(feature, name);
            feature.AssetGuid = CavalierBlueprintIds.Guid(key);
            feature.Groups = donor?.Groups?.ToArray() ?? new FeatureGroup[0];
            feature.Ranks = donor?.Ranks ?? 1;
            feature.ReapplyOnLevelUp = donor?.ReapplyOnLevelUp ?? false;
            feature.IsClassFeature = donor?.IsClassFeature ?? true;
            feature.HideInUI = donor?.HideInUI ?? feature is BlueprintFeatureSelection;
            feature.HideInCharacterSheetAndLevelUp = donor?.HideInCharacterSheetAndLevelUp ?? feature is BlueprintFeatureSelection;
            feature.HideNotAvailibleInUI = donor?.HideNotAvailibleInUI ?? false;
            feature.DlcType = Kingmaker.Blueprints.Root.DlcType.None;
            feature.ComponentsArray = donor?.ComponentsArray ?? new BlueprintComponent[0];
        }

        // Every list that offers the fighter as a favored class offers the Cavalier too, in the same order by name, or no longer does. Only this
        // one entry is ever added or taken out. The Ranger's companion list belongs to the companions alone and is never written from here.
        internal static void Offer(CavalierClassGraph graph, IEnumerable<BlueprintScriptableObject> library, bool offered)
        {
            var own = graph?.FavoredClass;
            if (ReferenceEquals(own, null) || library == null) return;
            foreach (var list in library.OfType<BlueprintFeatureSelection>())
            {
                var entries = list.AllFeatures;
                if (entries == null || ReferenceEquals(list, graph.Bond?.StockSelection)) continue;
                if (offered && !ReferenceEquals(graph.FavoredClassDonor, null) && entries.Any(item => ReferenceEquals(item, graph.FavoredClassDonor)) && !entries.Any(item => ReferenceEquals(item, own)))
                {
                    var all = entries.ToList();
                    all.Insert(CavalierClassList.PlaceByName(entries, own.Name, item => ReferenceEquals(item, null) ? null : item.Name), own);
                    list.AllFeatures = all.ToArray();
                }
                else if (!offered && entries.Any(item => ReferenceEquals(item, own))) list.AllFeatures = entries.Where(item => !ReferenceEquals(item, own)).ToArray();
            }
        }
    }
}
