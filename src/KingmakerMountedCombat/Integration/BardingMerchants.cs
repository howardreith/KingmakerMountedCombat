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
            foreach (var rows in BardingStock.Rows.Where(row => graph.Items.ContainsKey(row.Suit)).GroupBy(row => row.Table))
            {
                try
                {
                    if (!byId.TryGetValue(rows.Key, out var held) || !(held is BlueprintSharedVendorTable table) || table.ComponentsArray == null) throw new InvalidOperationException("the merchant's table " + rows.Key + " is missing or has another type");
                    if (!own.TryGetValue(table, out var mine))
                    {
                        mine = rows.Select(row => Row(graph.Items[row.Suit], row.Count, Create)).ToArray();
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
        // A suit stays, as after a load. The game writes the time on it and then puts it on the merchant's table, which is when this is asked; also while the mod is switched off.
        internal static void Keep(Kingmaker.Items.ItemEntity item)
        {
            if (item != null && item.SellTime.HasValue && BardingEquipment.IsSuit(item)) item.SellTime = null;
        }

        internal void Withdraw()
        {
            foreach (var table in own)
                if (table.Key != null && table.Key.ComponentsArray != null) table.Key.ComponentsArray = table.Key.ComponentsArray.Where(row => !table.Value.Contains(row)).ToArray();
            own.Clear();
        }

        // What is due at a merchant by now and has not come yet. In the capital only, where he is, and never while he trades or the game loads or writes a save.
        internal void Deliver(BardingGraph graph, IDictionary<string, BlueprintScriptableObject> byId)
        {
            var game = Game.Instance; var shared = game?.Player?.SharedVendorTables;
            if (shared == null || game.CurrentlyLoadedArea?.IsCapital != true || game.CurrentMode != GameModeType.Default || LoadingProcess.Instance.IsLoadingInProcess || BardingMerchantMemory.Withholding) return;
            foreach (var delivery in BardingStock.Deliveries.Where(delivery => graph.Deliveries.ContainsKey(delivery.Key)))
            {
                try
                {
                    if (!byId.TryGetValue(delivery.Quest, out var due) || !(due is BlueprintQuest quest)) throw new InvalidOperationException("the quest " + delivery.Quest + " is missing");
                    if (!byId.TryGetValue(delivery.Table, out var held) || !(held is BlueprintSharedVendorTable table)) continue; // Publish has said so
                    if (delivery.Won == null ? game.Player.QuestBook.GetQuestState(quest) == QuestState.None : !Won(game, byId, delivery)) continue;
                    if (BardingMerchantMemory.Given(shared, table, graph.Deliveries[delivery.Key])) continue;
                    // The game writes down all rows as received with a delivery: those that have not come yet would never come. After the next load both do.
                    if (BardingMerchantMemory.Behind(shared, table)) continue;
                    shared.AddLoot(table, graph.Deliveries[delivery.Key]);
                    logger?.Info("Barding: " + delivery.Suits.Count + " suits were delivered to " + table.name + " (" + delivery.Key + ").");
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
