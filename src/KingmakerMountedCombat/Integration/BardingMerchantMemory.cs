using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Loot;
using Kingmaker.Items;
using Kingmaker.UnitLogic.Parts;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // The merchants' shared tables as a campaign holds them: those opened in this session, and the saved rows of all of them. The game's own GetTable is
    // not asked: it would write a table that is not there yet.
    // A suit nobody bought belongs to nobody, so it is no reason to keep the mod: while the cleanup save is written the tables are without the mod's suits
    // and without the game's memory of them, and afterwards everything is back where it was.
    internal sealed class BardingMerchantMemory
    {
        private const BindingFlags Fields = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static readonly Type Saved = typeof(SharedVendorTables).GetNestedType("TableData", BindingFlags.NonPublic);
        private static readonly FieldInfo Opened = Field(typeof(SharedVendorTables), "m_Dictionary", 0x040016D4), Tables = Field(typeof(SharedVendorTables), "m_PersistentTables", 0x040016D5),
            Table = Field(Saved, "Table", 0x04007794), Entries = Field(Saved, "Entries", 0x04007795), Loot = Field(Saved, "Loot", 0x04007796), Known = Field(Saved, "KnownItems", 0x04007797);
        private readonly List<Action> back = new List<Action>();

        // True where everything about every table can be read: unknown is not clean.
        internal static bool Readable(SharedVendorTables shared) => shared != null && OpenedOf(shared) != null && RowsOf(shared) != null && RowsOf(shared).All(data => data != null && EntriesOf(data) != null && LootOf(data) != null);

        // Whether this delivery is on the merchant's table of this campaign, sold or not. A table that cannot be read counts as "yes": nothing is given twice.
        internal static bool Given(SharedVendorTables shared, BlueprintSharedVendorTable table, BlueprintUnitLoot delivery) =>
            !Readable(shared) || RowsOf(shared).Where(data => ReferenceEquals(Table?.GetValue(data), table)).Any(data => LootOf(data).Contains(delivery));

        // While a cleanup save is written the tables lack what they had; nobody may take that for a delivery that never came.
        internal static bool Withholding { get; private set; }

        // The mod's suits this merchant has had in this campaign, sold or not, or null if that cannot be read.
        internal static HashSet<string> Had(SharedVendorTables shared, BlueprintSharedVendorTable table) => shared == null ? new HashSet<string>() : !Readable(shared) ? null :
            new HashSet<string>(RowsOf(shared).Where(data => ReferenceEquals(Table?.GetValue(data), table)).SelectMany(data => KnownOf(data)?.Keys.Where(Own).Select(item => item.AssetGuid).ToArray() ?? new string[0]), StringComparer.Ordinal);

        // Opened since the last load: the game looks for new rows when it opens a table, and not again before the next load.
        internal static bool IsOpen(SharedVendorTables shared, BlueprintSharedVendorTable table) => shared != null && OpenedOf(shared)?.ContainsKey(table) == true;

        // Whether this very thing was sold to a merchant of this campaign, on the open tables and in the saved rows. What cannot be read is no answer.
        internal static bool Has(SharedVendorTables shared, string guid)
        {
            if (shared == null) return false; if (!Readable(shared)) throw new InvalidOperationException("the merchants' tables could not be read");
            return OpenedOf(shared).Any(table => table.Value.Items.Any(item => BardingBlueprintIds.Is(item?.Blueprint?.AssetGuid, guid))) || RowsOf(shared).Any(data => EntriesOf(data).Any(entry => entry?.Item != null && entry.Count > 0 && BardingBlueprintIds.Is(entry.Item.AssetGuid, guid)));
        }

        // What the mod has on the tables, for the log and the tests.
        internal static IEnumerable<string> Held(SharedVendorTables shared)
        {
            if (!Readable(shared)) yield break;
            foreach (var table in OpenedOf(shared)) foreach (var item in table.Value.Items.Where(item => Own(item.Blueprint))) yield return table.Key.name + " offers " + item.Blueprint.name + " x" + item.Count;
            foreach (var data in RowsOf(shared))
            {
                var name = (Table?.GetValue(data) as BlueprintSharedVendorTable)?.name;
                foreach (var entry in EntriesOf(data).Where(entry => Own(entry.Item))) yield return name + " keeps " + entry.Item.name + " x" + entry.Count;
                foreach (var known in KnownOf(data)?.Keys.Where(Own) ?? new BlueprintItem[0]) yield return name + " remembers " + known.name;
                foreach (var loot in LootOf(data).Where(Own)) yield return name + " was given " + loot.name;
            }
        }

        // The same by identity, for the test host: which deliveries each table has had, and how many of each suit the game remembers as given, sold or not.
        internal static IEnumerable<string> Record(SharedVendorTables shared)
        {
            if (!Readable(shared)) { yield return "unreadable"; yield break; }
            foreach (var data in RowsOf(shared))
            {
                var table = (Table?.GetValue(data) as BlueprintSharedVendorTable)?.AssetGuid;
                foreach (var loot in LootOf(data).Where(Own)) yield return table + " had " + loot.AssetGuid;
                foreach (var known in KnownOf(data)?.Where(pair => Own(pair.Key)).ToArray() ?? new KeyValuePair<BlueprintItem, int>[0]) yield return table + " knows " + known.Key.AssetGuid + "x" + known.Value;
            }
        }

        internal void Withhold(SharedVendorTables shared)
        {
            if (shared == null) return;
            if (!Readable(shared)) throw new InvalidOperationException("The merchants' tables could not be read.");
            Withholding = true;
            foreach (var table in OpenedOf(shared)) Take(table.Value.Items, item => Own(item.Blueprint));
            foreach (var data in RowsOf(shared))
            {
                Take(EntriesOf(data), entry => Own(entry.Item)); Take(LootOf(data), Own);
                var known = KnownOf(data); if (known == null) continue;
                foreach (var item in known.Where(pair => Own(pair.Key)).ToArray()) { known.Remove(item.Key); back.Add(() => { if (!known.ContainsKey(item.Key)) known.Add(item.Key, item.Value); }); }
            }
        }

        internal void Restore()
        {
            for (var index = back.Count - 1; index >= 0; index--) back[index]();
            back.Clear();
            Withholding = false;
        }

        // Out of the list without a word to anybody: nothing was bought, sold or lost. Written back from the last to the first, each to its own place.
        private void Take<T>(List<T> list, Func<T, bool> own) where T : class
        {
            for (var index = 0; index < list.Count;)
            {
                if (!own(list[index])) { index++; continue; }
                var item = list[index]; var place = index;
                list.RemoveAt(index);
                back.Add(() => { if (!list.Contains(item)) list.Insert(Math.Min(place, list.Count), item); });
            }
        }

        private static bool Own(BlueprintScriptableObject blueprint) => MountedRemovalPreparation.IsRegistered(blueprint);
        private static Dictionary<BlueprintSharedVendorTable, ItemsCollection> OpenedOf(SharedVendorTables shared) => Opened?.GetValue(shared) as Dictionary<BlueprintSharedVendorTable, ItemsCollection>;
        private static object[] RowsOf(SharedVendorTables shared) => (Tables?.GetValue(shared) as System.Collections.IEnumerable)?.Cast<object>().ToArray();
        private static List<LootEntry> EntriesOf(object data) => Entries?.GetValue(data) as List<LootEntry>;
        private static List<BlueprintUnitLoot> LootOf(object data) => Loot?.GetValue(data) as List<BlueprintUnitLoot>;
        private static Dictionary<BlueprintItem, int> KnownOf(object data) => Known?.GetValue(data) as Dictionary<BlueprintItem, int>;
        private static FieldInfo Field(Type type, string name, int token) { var field = type?.GetField(name, Fields); return field != null && field.MetadataToken == token ? field : null; }
    }
}
