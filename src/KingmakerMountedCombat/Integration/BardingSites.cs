using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Loot;
using Kingmaker.View.MapObjects;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // The three named suits as rows of the game's own fixed loot. The game alone fills its containers from there; the mod opens, empties and refills none.
    internal sealed class BardingSites
    {
        private static readonly FieldInfo Known = Memory();
        private static readonly PropertyInfo Stash = typeof(Kingmaker.EntitySystem.Persistence.SaveManager).Assembly.GetType("Kingmaker.EntitySystem.Persistence.AreaDataStash")?.GetProperty("Folder", BindingFlags.Static | BindingFlags.Public);
        private readonly HashSet<string> reported = new HashSet<string>(StringComparer.Ordinal);
        private readonly IModLogger logger;

        internal BardingSites(IModLogger logger) { this.logger = logger; }

        internal int Rows { get; private set; }

        // Again and again is the same as once. A list that is not the expected one stays as it is, and the other two get theirs.
        internal void Publish(BardingGraph graph, IDictionary<string, BlueprintScriptableObject> byId)
        {
            var rows = 0;
            foreach (var find in BardingFinds.All)
            {
                try
                {
                    if (!byId.TryGetValue(find.Loot, out var held) || !(held is BlueprintLoot loot) || loot.name != find.LootName || loot.Area?.AssetGuid != find.Area || loot.Items == null)
                        throw new InvalidOperationException("the loot " + find.Loot + " is missing or another one");
                    var suit = graph.Items[find.Suit];
                    if (loot.Items.Count(entry => IsSuit(entry, suit)) != 1 || !loot.Items.Any(entry => ReferenceEquals(entry?.Item, suit) && entry.Count == 1))
                        loot.Items = loot.Items.Where(entry => !IsSuit(entry, suit)).Concat(new[] { new LootEntry { Item = suit, Count = 1 } }).ToArray();
                    rows++;
                }
                catch (Exception exception)
                {
                    var message = BardingSuits.All.Single(suit => suit.Key == find.Suit).Name + " lies nowhere: " + exception.GetBaseException().Message + ".";
                    if (reported.Add(message)) logger?.Error(message);
                }
            }
            Rows = rows;
        }

        // By identity, not by object: after the game's library was replaced the row of before holds the suit of before.
        private static bool IsSuit(LootEntry entry, BlueprintItem suit) => entry?.Item != null && (ReferenceEquals(entry.Item, suit) || entry.Item.AssetGuid == suit.AssetGuid);

        // ---- the check before the mod is removed
        // A container that had a suit keeps its name for good, and a place that names something unknown cannot be loaded. First the place the party is in, then those it left: the game keeps
        // them as files. What cannot be read counts as a reference. The scan of the written save stays the last word.
        internal static IEnumerable<string> References(Game game)
        {
            foreach (var thing in game.State.MapObjects)
                if (thing?.View?.InteractionComponent is LootComponent container && container.Data is LootComponent.LootPersistentData data)
                    foreach (var name in Names(data)) yield return "a container here [" + thing.UniqueId + "] " + name;
            var here = game.CurrentlyLoadedArea?.AssetGuid;
            foreach (var reference in Left(Stash?.GetValue(null, null) as string, here)) yield return reference;
        }

        internal static IEnumerable<string> Names(LootComponent.LootPersistentData data)
        {
            foreach (var item in data.Loot ?? Enumerable.Empty<Kingmaker.Items.ItemEntity>()) if (IsBarding(item?.Blueprint?.AssetGuid)) yield return "holds " + item.Name;
            if (Known == null) { yield return "could not be read"; yield break; }
            foreach (var known in (Known.GetValue(data) as Dictionary<BlueprintItem, int>)?.Keys.ToArray() ?? new BlueprintItem[0]) if (IsBarding(known?.AssetGuid)) yield return "remembers " + known.Name;
        }

        internal static IEnumerable<string> Left(string folder, string here)
        {
            if (folder == null) { yield return "the places the party left [places] could not be read"; yield break; }
            if (!Directory.Exists(folder)) yield break;
            foreach (var find in BardingFinds.All.Where(find => find.Area != here))
                foreach (var file in Directory.GetFiles(folder, find.Area + "*.json"))
                {
                    var text = File.ReadAllText(file);
                    foreach (var suit in BardingSuits.All) if (text.IndexOf(BardingBlueprintIds.Guid(suit.Key), StringComparison.Ordinal) >= 0) yield return find.Place + " [" + find.Area + "] remembers " + suit.Name;
                }
        }

        private static bool IsBarding(string guid) => guid != null && BardingBlueprintIds.All.Any(identity => string.Equals(identity.Guid, guid, StringComparison.Ordinal));

        private static FieldInfo Memory()
        {
            var field = typeof(LootComponent.LootPersistentData).GetField("m_KnownItems", BindingFlags.Instance | BindingFlags.NonPublic);
            return field != null && field.FieldType == typeof(Dictionary<BlueprintItem, int>) ? field : null;
        }
    }
}
