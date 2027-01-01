using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.AreaLogic.QuestSystem;
using Kingmaker.Blueprints;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Loot;
using Kingmaker.Blueprints.Quests;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic.Parts;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // Whether suits are offered to the player at all: they are, but for a test that brings its own. They stay registered either way: a save may hold one.
    internal static class BardingOffer
    {
        internal static bool Open { get; set; } = true;
    }

    // The suits on the merchants' shared tables, as rows of the game's own kind. Each table gets a new list of its rows with ours at the end; a row of the
    // game or of another mod is neither moved nor changed, and only our own rows are ever taken out again.
    internal sealed class BardingMerchants
    {
        private static readonly FieldInfo RowItem = Field(typeof(LootItemsPackFixed), "m_Item", 0x0400686E, typeof(LootItem)), RowCount = Field(typeof(LootItemsPackFixed), "m_Count", 0x0400686F, typeof(int)),
            LootKind = Field(typeof(LootItem), "m_Type", 0x0400686B, typeof(LootItemType)), LootBlueprint = Field(typeof(LootItem), "m_Item", 0x0400686C, typeof(BlueprintItem));
        // The mod's rows of one table, suit by suit, for the catalog of the moment.
        private sealed class Shelf { internal BardingGraph Graph; internal Dictionary<string, BlueprintComponent> Rows; internal int Shown; }
        private readonly Dictionary<BlueprintSharedVendorTable, Shelf> own = new Dictionary<BlueprintSharedVendorTable, Shelf>();
        private readonly HashSet<string> reported = new HashSet<string>(StringComparer.Ordinal);
        private readonly IModLogger logger;

        internal BardingMerchants(IModLogger logger) { this.logger = logger; }

        internal int Rows => own.Sum(table => table.Value.Shown);

        // Again and again is the same as once. A table that is missing keeps nobody else from their stock.
        // While the mod is switched off a campaign has just those rows it has had before, and the same goes for suits that cannot be offered: no new ones, so that a campaign played without the mod does not
        // come to need it, and none fewer, because the game would take them for new ones later and fill up what was bought out. The game compares both the table and every delivery with what it remembers.
        // And no new ones on a table that is open already: the game puts none of them there before the next load, but with any delivery of its own it writes down every row it sees as received.
        // "Shared" are the tables of a campaign that is only being loaded, if it is not the one that is played, and "only" the one that is asked for.
        internal void Publish(BardingGraph graph, IDictionary<string, BlueprintScriptableObject> byId, bool on = true, SharedVendorTables shared = null, BlueprintSharedVendorTable only = null)
        {
            // While a cleanup save is written the tables lack what they had: nobody may take that for a campaign that never had it.
            if (BardingMerchantMemory.Withholding) return;
            shared = shared ?? Game.Instance?.Player?.SharedVendorTables;
            foreach (var rows in BardingStock.Rows.Where(row => only == null || row.Table == only.AssetGuid).GroupBy(row => row.Table))
            {
                try
                {
                    if (!byId.TryGetValue(rows.Key, out var held) || !(held is BlueprintSharedVendorTable table) || table.ComponentsArray == null) throw new InvalidOperationException("the merchant's table " + rows.Key + " is missing or has another type");
                    var had = BardingMerchantMemory.Had(shared, table); var open = BardingMerchantMemory.IsOpen(shared, table);
                    Func<bool, Func<string, bool>> due = late => suit => had == null || on && !late && graph.Items.ContainsKey(suit) || had.Contains(BardingBlueprintIds.Guid(suit));
                    if (!own.TryGetValue(table, out var shelf) || !ReferenceEquals(shelf.Graph, graph))
                    {
                        // Of an earlier catalog nothing is left: its rows hold the suits of before.
                        if (shelf != null) Show(table, shelf.Rows, suit => false);
                        own[table] = shelf = new Shelf { Graph = graph, Rows = rows.Where(row => graph.Suit(row.Suit) != null).ToDictionary(row => row.Suit, row => Row(graph.Suit(row.Suit), row.Count, Create)) };
                    }
                    shelf.Shown = Show(table, shelf.Rows, due(open));
                    foreach (var delivery in BardingStock.Deliveries.Where(delivery => delivery.Table == rows.Key && graph.Deliveries.ContainsKey(delivery.Key)))
                        Show(graph.Deliveries[delivery.Key], graph.Rows[graph.Deliveries[delivery.Key]], due(open && BardingMerchantMemory.Given(shared, table, graph.Deliveries[delivery.Key])));
                }
                catch (Exception exception)
                {
                    var message = "Barding is not offered at one merchant: " + exception.GetBaseException().Message + ".";
                    if (reported.Add(message)) logger?.Error(message);
                }
            }
        }

        // The rows that are due stand at the end, in their order; whatever else is there stays as it is.
        private static int Show(BlueprintUnitLoot table, Dictionary<string, BlueprintComponent> rows, Func<string, bool> due)
        {
            var wanted = rows.Where(row => due(row.Key)).Select(row => row.Value).ToArray();
            if (!table.ComponentsArray.Where(rows.ContainsValue).SequenceEqual(wanted)) table.ComponentsArray = table.ComponentsArray.Where(row => !rows.ContainsValue(row)).Concat(wanted).ToArray();
            return wanted.Length;
        }

        // The game throws away a plain thing that was sold a week ago when its merchant is asked again, but only if no load lies in between: a save keeps no word of when it was sold.
        // A suit stays, as after a load. The game writes the time on it and then puts it on the merchant's table, which is when this is asked; also while the mod is switched off.
        internal static void Keep(Kingmaker.Items.ItemEntity item)
        {
            if (item != null && item.SellTime.HasValue && BardingEquipment.IsSuit(item)) item.SellTime = null;
        }

        internal void Withdraw()
        {
            foreach (var table in own)
                if (table.Key != null && table.Key.ComponentsArray != null) table.Key.ComponentsArray = table.Key.ComponentsArray.Where(row => !table.Value.Rows.Values.Contains(row)).ToArray();
            own.Clear();
        }

        // What is due at a merchant by now and has not come yet. In the capital only, where he is, and never while he trades or the game loads or writes a save.
        internal void Deliver(BardingGraph graph, IDictionary<string, BlueprintScriptableObject> byId)
        {
            var game = Game.Instance; var shared = game?.Player?.SharedVendorTables;
            if (shared == null || game.CurrentlyLoadedArea?.IsCapital != true || game.CurrentMode != GameModeType.Default || LoadingProcess.Instance.IsLoadingInProcess || BardingMerchantMemory.Withholding) return;
            foreach (var delivery in BardingStock.Deliveries.Where(delivery => graph.Deliveries.ContainsKey(delivery.Key) && delivery.Suits.Any(graph.Items.ContainsKey)))
            {
                try
                {
                    if (!byId.TryGetValue(delivery.Quest, out var due) || !(due is BlueprintQuest quest)) throw new InvalidOperationException("the quest " + delivery.Quest + " is missing");
                    if (!byId.TryGetValue(delivery.Table, out var held) || !(held is BlueprintSharedVendorTable table)) continue; // Publish has said so
                    if (delivery.Won == null ? game.Player.QuestBook.GetQuestState(quest) == QuestState.None : !Won(game, byId, delivery)) continue;
                    if (BardingMerchantMemory.Given(shared, table, graph.Deliveries[delivery.Key])) continue;
                    shared.AddLoot(table, graph.Deliveries[delivery.Key]);
                    logger?.Info("Barding: " + delivery.Suits.Count(graph.Items.ContainsKey) + " suits were delivered to " + table.name + " (" + delivery.Key + ").");
                }
                catch (Exception exception)
                {
                    var message = "A delivery of barding stays away: " + exception.GetBaseException().Message + ".";
                    if (reported.Add(message)) logger?.Error(message);
                }
            }
        }

        // A victory has to be one: the quest alone may be running, failed or over by another way.
        private static bool Won(Game game, IDictionary<string, BlueprintScriptableObject> byId, BardingDelivery delivery)
        {
            if (!byId.TryGetValue(delivery.Won, out var held) || !(held is BlueprintQuestObjective task) || task.Quest?.AssetGuid != delivery.Quest) throw new InvalidOperationException("the task " + delivery.Won + " is missing");
            return game.Player.QuestBook.GetObjectiveState(task) == QuestObjectiveState.Completed;
        }

        internal static BlueprintComponent Row(BlueprintItem item, int count, Func<string, LootItemsPackFixed> create)
        {
            var row = create("$KMC_Barding_" + item.name);
            var loot = new LootItem();
            LootKind.SetValue(loot, LootItemType.Item);
            LootBlueprint.SetValue(loot, item);
            RowItem.SetValue(row, loot);
            RowCount.SetValue(row, count);
            return row;
        }

        private static LootItemsPackFixed Create(string name)
        {
            var row = UnityEngine.ScriptableObject.CreateInstance<LootItemsPackFixed>();
            row.name = name; row.hideFlags = UnityEngine.HideFlags.HideAndDontSave;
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
