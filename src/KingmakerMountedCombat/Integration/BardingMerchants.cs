using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Loot;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // Whether suits are offered to the player at all. They stay registered either way: a save may hold one.
    internal static class BardingOffer
    {
        internal static bool Open { get; set; }
    }

    // The suits on the merchants' shared tables, as rows of the game's own kind. Each table gets a new list of its rows with ours at the end; a row of the
    // game or of another mod is neither moved nor changed, and only our own rows are ever taken out again.
    internal sealed class BardingMerchants
    {
        private static readonly FieldInfo RowItem = Field(typeof(LootItemsPackFixed), "m_Item", 0x0400686E, typeof(LootItem)), RowCount = Field(typeof(LootItemsPackFixed), "m_Count", 0x0400686F, typeof(int)),
            LootKind = Field(typeof(LootItem), "m_Type", 0x0400686B, typeof(LootItemType)), LootBlueprint = Field(typeof(LootItem), "m_Item", 0x0400686C, typeof(BlueprintItem));
        private readonly Dictionary<BlueprintSharedVendorTable, BlueprintComponent[]> own = new Dictionary<BlueprintSharedVendorTable, BlueprintComponent[]>();
        private readonly HashSet<string> reported = new HashSet<string>(StringComparer.Ordinal);
        private readonly IModLogger logger;

        internal BardingMerchants(IModLogger logger) { this.logger = logger; }

        internal int Rows => own.Sum(table => table.Value.Length);

        // Again and again is the same as once. A table that is missing keeps nobody else from their stock.
        // While the mod is switched off only where the campaign has met its rows before: elsewhere nothing, so that a campaign played without the mod does not come to need it, and there they
        // stay, because the game would take them for new ones when the mod is on again, and fill up what was bought out.
        internal void Publish(BardingGraph graph, IDictionary<string, BlueprintScriptableObject> byId, bool on = true)
        {
            foreach (var rows in BardingStock.Rows.GroupBy(row => row.Table))
            {
                try
                {
                    if (!byId.TryGetValue(rows.Key, out var held) || !(held is BlueprintSharedVendorTable table) || table.ComponentsArray == null) throw new InvalidOperationException("the merchant's table " + rows.Key + " is missing or has another type");
                    if (!own.TryGetValue(table, out var mine))
                    {
                        mine = rows.Select(row => Row(graph.Items[row.Suit], row.Count)).ToArray();
                        own.Add(table, mine);
                    }
                    if (!on && !BardingMerchantMemory.Met(Game.Instance?.Player?.SharedVendorTables, table))
                    {
                        if (mine.Any(row => table.ComponentsArray.Contains(row))) table.ComponentsArray = table.ComponentsArray.Where(row => !mine.Contains(row)).ToArray();
                        continue;
                    }
                    if (mine.All(row => table.ComponentsArray.Contains(row))) continue;
                    table.ComponentsArray = table.ComponentsArray.Where(row => !mine.Contains(row)).Concat(mine).ToArray();
                }
                catch (Exception exception)
                {
                    var message = "Barding is not offered at one merchant: " + exception.GetBaseException().Message + ".";
                    if (reported.Add(message)) logger?.Error(message);
                }
            }
        }

        // The game throws away a plain thing that was sold a week ago when its merchant is asked again, but only if no load lies in between: a save keeps no word of when it was sold.
        // A suit stays, as after a load. While he trades, because that is when something is sold.
        internal static void Keep()
        {
            var vendor = Game.Instance?.Vendor;
            if (vendor == null || !vendor.IsTrading) return;
            foreach (var item in vendor.StoreItems) if (item.SellTime.HasValue && BardingEquipment.IsSuit(item)) item.SellTime = null;
        }

        internal void Withdraw()
        {
            foreach (var table in own)
                if (table.Key != null && table.Key.ComponentsArray != null) table.Key.ComponentsArray = table.Key.ComponentsArray.Where(row => !table.Value.Contains(row)).ToArray();
            own.Clear();
        }

        private static BlueprintComponent Row(BlueprintItem item, int count)
        {
            var row = UnityEngine.ScriptableObject.CreateInstance<LootItemsPackFixed>();
            row.name = "$KMC_Barding_" + item.name; row.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
            var loot = new LootItem();
            LootKind.SetValue(loot, LootItemType.Item);
            LootBlueprint.SetValue(loot, item);
            RowItem.SetValue(row, loot);
            RowCount.SetValue(row, count);
            return row;
        }

        private static FieldInfo Field(Type type, string name, int token, Type fieldType)
        {
            var field = type.GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (field == null || field.MetadataToken != token || field.FieldType != fieldType) throw new MissingFieldException(type.FullName, name + " exact token " + token.ToString("X8"));
            return field;
        }
    }
}
