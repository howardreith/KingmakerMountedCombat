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
    // here, after that mod's own for the fighter: a progression whose every level offers the general rewards. Without that mod, or with one of
    // another shape, there is no entry and nothing else changes. Both blueprints are registered with the class, offered or not, so a save that
    // names them loads; they stand in the lists a player can choose from only while the class is offered.
    internal static class CavalierFavoredClass
    {
        private const string FighterEntryGuid = "28822bba616fa53cf8859f5f2969e11c";
        // One hit point; half a skill rank, and the whole one that follows it.
        private static readonly string[] GeneralRewards = { "c16eded5cc1948faab43177135fc7845", "e2aa9c64c4a20ac03e39e52e2c4897d3", "c89e40e58ef24c59af77c50eff6dbc1b" };
        private const string TextKey = "KMC.Cavalier.FavoredClass.Name";

        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { TextKey, "Favored Class - Cavalier" }
        };

        internal static void Build(CavalierClassGraph graph, IDictionary<string, BlueprintScriptableObject> byId, CavalierBlueprintHost host)
        {
            if (!byId.TryGetValue(FighterEntryGuid, out var held)) return;
            var entry = held as BlueprintProgression;
            var levels = entry?.LevelEntries;
            var rewards = levels != null && levels.Length > 0 && levels[0].Features.Count == 1 ? levels[0].Features[0] as BlueprintFeatureSelection : null;
            var general = rewards?.AllFeatures?.Where(reward => !ReferenceEquals(reward, null) && Array.IndexOf(GeneralRewards, reward.AssetGuid) >= 0).ToArray();
            if (general == null || general.Length != GeneralRewards.Length || entry.Classes?.Length != 1 || !ReferenceEquals(entry.Classes[0], graph.Fighter) ||
                !levels.Select(level => level.Level).SequenceEqual(Enumerable.Range(1, CavalierProgressionTable.MaximumLevel)) ||
                !levels.All(level => level.Features.Count == 1 && ReferenceEquals(level.Features[0], rewards)))
            {
                graph.Warnings.Add("the favored class entry of the fighter (" + FighterEntryGuid + ") has an unknown shape, so the Cavalier cannot be a favored class");
                return;
            }

            var selection = host.Create<BlueprintFeatureSelection>("CavalierFavoredClassSelection");
            Present(selection, rewards, "FavoredClass.Selection", host);
            selection.IgnorePrerequisites = rewards.IgnorePrerequisites;
            selection.Obligatory = rewards.Obligatory;
            selection.Mode = rewards.Mode;
            selection.Group = rewards.Group;
            selection.Group2 = rewards.Group2;
            selection.Features = new BlueprintFeature[0];
            selection.AllFeatures = general;

            var progression = host.Create<BlueprintProgression>("CavalierFavoredClassProgression");
            Present(progression, entry, "FavoredClass.Progression", host);
            progression.Classes = new[] { graph.Class };
            progression.Archetypes = new BlueprintArchetype[0];
            progression.UIDeterminatorsGroup = new BlueprintFeatureBase[0];
            progression.UIGroups = new UIGroup[0];
            progression.ExclusiveProgression = null;
            progression.LevelEntries = levels.Select(level => new LevelEntry { Level = level.Level, Features = new List<BlueprintFeatureBase> { selection } }).ToArray();
            graph.FavoredClass = progression;
            graph.FavoredClassDonor = entry;
            graph.Registered.Add(progression);
            graph.Registered.Add(selection);
        }

        // As the fighter's own: its description, flags, groups and components, under the Cavalier's name.
        private static void Present(BlueprintFeature feature, BlueprintFeature donor, string key, CavalierBlueprintHost host)
        {
            CavalierClassBlueprints.PresentAs(feature, donor);
            CavalierClassBlueprints.Rename(feature, host.Text(TextKey));
            feature.AssetGuid = CavalierBlueprintIds.Guid(key);
            feature.Groups = donor.Groups?.ToArray() ?? new FeatureGroup[0];
            feature.Ranks = donor.Ranks;
            feature.ReapplyOnLevelUp = donor.ReapplyOnLevelUp;
            feature.IsClassFeature = donor.IsClassFeature;
            feature.HideInUI = donor.HideInUI;
            feature.HideInCharacterSheetAndLevelUp = donor.HideInCharacterSheetAndLevelUp;
            feature.HideNotAvailibleInUI = donor.HideNotAvailibleInUI;
            feature.DlcType = Kingmaker.Blueprints.Root.DlcType.None;
            feature.ComponentsArray = donor.ComponentsArray;
        }

        // Every list that offers the fighter as a favored class offers the Cavalier too, in the same order by name, or no longer does. Only this
        // one entry is ever added or taken out.
        internal static void Offer(CavalierClassGraph graph, IEnumerable<BlueprintScriptableObject> library, bool offered)
        {
            var own = graph?.FavoredClass;
            if (ReferenceEquals(own, null) || library == null) return;
            foreach (var list in library.OfType<BlueprintFeatureSelection>())
            {
                var entries = list.AllFeatures;
                if (entries == null) continue;
                if (offered && entries.Any(item => ReferenceEquals(item, graph.FavoredClassDonor)) && !entries.Any(item => ReferenceEquals(item, own)))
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
