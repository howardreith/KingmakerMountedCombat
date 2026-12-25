using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Classes;
using Kingmaker.Blueprints.Items;
using Kingmaker.EntitySystem.Stats;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // Cavalier Sprint 04C: the one archetype. It removes exactly what the base path alone grants and adds what only it grants, level by
    // level from the charter table, so both paths keep the same order, mount, Challenge, Banner and charge features.
    internal static class CavalierGendarmeBlueprints
    {
        private const int ParentClassFieldToken = 0x040069F8;

        internal static readonly IReadOnlyDictionary<string, string> EnglishText = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            { "KMC.Cavalier.Gendarme.Name", "Gendarme" },
            { "KMC.Cavalier.Gendarme.Description", "Gendarmes are heavy cavalry who train for the charge. A gendarme gains a bonus combat feat at 1st, 3rd, 6th, 9th, 12th, 15th, 18th and 20th level, and Transfixing Charge at 20th level. He must meet the prerequisites of each feat.\nThese replace Tactician, Greater Tactician, Master Tactician, Supreme Charge and the bonus combat feats of other cavaliers." },
        };

        internal static void Build(CavalierClassGraph graph, CavalierBlueprintHost host)
        {
            var archetype = host.Create<BlueprintArchetype>("CavalierGendarmeArchetype");
            archetype.AssetGuid = CavalierBlueprintIds.Guid("Archetype.Gendarme");
            archetype.ComponentsArray = new BlueprintComponent[0];
            archetype.LocalizedName = host.Text("KMC.Cavalier.Gendarme.Name");
            archetype.LocalizedDescription = host.Text("KMC.Cavalier.Gendarme.Description");
            IconField.SetValue(archetype, graph.Charge.Icon);
            archetype.StartingItems = new BlueprintItem[0];
            archetype.ClassSkills = new StatType[0];
            archetype.RecommendedAttributes = new StatType[0];
            archetype.NotRecommendedAttributes = new StatType[0];
            archetype.RemoveFeatures = Entries(graph, CavalierPath.Base, CavalierPath.Gendarme);
            archetype.AddFeatures = Entries(graph, CavalierPath.Gendarme, CavalierPath.Base);
            // The native lookup finds an archetype's class only among the classes the root offers; a saved gendarme must resolve while the
            // class is withdrawn.
            ParentClass.SetValue(archetype, graph.Class);
            graph.Gendarme = archetype;
            graph.Class.Archetypes = new[] { archetype };
            graph.Registered.Add(archetype);
        }

        private static FieldInfo IconField => typeof(BlueprintArchetype).GetField("m_Icon", BindingFlags.Instance | BindingFlags.NonPublic);
        private static FieldInfo ParentClass => CavalierClassBlueprints.ResolveField(typeof(BlueprintArchetype), "m_ParentClass", ParentClassFieldToken, typeof(BlueprintCharacterClass));

        // What one path binds at each level beyond the other, counting repeats.
        private static LevelEntry[] Entries(CavalierClassGraph graph, CavalierPath path, CavalierPath other) =>
            Enumerable.Range(1, CavalierProgressionTable.MaximumLevel).Select(level =>
            {
                var features = CavalierClassBlueprints.Bound(graph, path, level).ToList();
                foreach (var shared in CavalierClassBlueprints.Bound(graph, other, level)) features.Remove(shared);
                return new LevelEntry { Level = level, Features = features };
            }).Where(entry => entry.Features.Count > 0).ToArray();

        // Applied as the native progression applies an archetype, the base entries become exactly the charter's gendarme path.
        internal static bool Shape(CavalierClassGraph graph)
        {
            var archetype = graph.Gendarme;
            if (archetype == null || graph.Class.Archetypes.Length != 1 || !ReferenceEquals(graph.Class.Archetypes[0], archetype) || !ReferenceEquals(ParentClass.GetValue(archetype), graph.Class) ||
                archetype.ReplaceStartingEquipment || archetype.ReplaceClassSkills || archetype.RemoveSpellbook || archetype.AddSkillPoints != 0) return false;
            return Enumerable.Range(1, CavalierProgressionTable.MaximumLevel).All(level =>
            {
                var features = new List<BlueprintFeatureBase>(graph.Progression.LevelEntries[level - 1].Features);
                if (!archetype.GetRemoveEntry(level).Features.All(features.Remove)) return false;
                features.AddRange(archetype.GetAddEntry(level).Features);
                var expected = CavalierClassBlueprints.Bound(graph, CavalierPath.Gendarme, level).ToList();
                return features.Count == expected.Count && features.All(expected.Remove);
            });
        }
    }
}
