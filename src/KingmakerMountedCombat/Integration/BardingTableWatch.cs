using System;
using System.Linq;
using System.Reflection;
using Harmony12;
using Kingmaker.Blueprints.Items;
using Kingmaker.Blueprints.Loot;
using Kingmaker.UnitLogic.Parts;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // The moment before a merchant's table is opened or gets a delivery. The game has no word for it, so this is a hook of its own, apart from those of the mounted rules: those go when the mod is switched
    // off or unloaded, and what a campaign has had must hold then as well (BardingService.Dispose).
    internal static class BardingTableWatch
    {
        private static BardingService service;
        private static HarmonyInstance harmony;
        private static IModLogger log;

        internal static void Begin(BardingService barding, IModLogger logger)
        {
            service = barding; log = logger;
            if (harmony != null) return;
            // Another copy of this mod has a hook of its own, and takes away none but that.
            var own = HarmonyInstance.Create("KingmakerMountedCombat.BardingTables." + Guid.NewGuid().ToString("N"));
            try
            {
                own.Patch(Native("GetTable", 0x06002174, typeof(BlueprintSharedVendorTable)), new HarmonyMethod(typeof(BardingTableWatch).GetMethod(nameof(Opening), BindingFlags.Static | BindingFlags.NonPublic)));
                own.Patch(Native("AddLoot", 0x06002173, typeof(BlueprintSharedVendorTable), typeof(BlueprintUnitLoot)), new HarmonyMethod(typeof(BardingTableWatch).GetMethod(nameof(Delivering), BindingFlags.Static | BindingFlags.NonPublic)));
                harmony = own;
            }
            catch (Exception exception)
            {
                own.UnpatchAll(own.Id);
                logger.Error("The merchants' tables are not watched; barding is offered as the last place had it: " + exception.GetBaseException().Message);
            }
        }

        // The one that stays behind when the mod is unloaded keeps the watch until the next one has taken it over.
        internal static void End(BardingService barding)
        {
            if (!ReferenceEquals(service, barding)) return;
            service = null; var own = harmony; harmony = null; own?.UnpatchAll(own.Id);
        }

        private static MethodInfo Native(string name, int token, params Type[] parameters)
        {
            var method = typeof(SharedVendorTables).GetMethod(name, BindingFlags.Instance | BindingFlags.Public, null, parameters, null);
            return method != null && method.MetadataToken == token ? method : throw new MissingMethodException(typeof(SharedVendorTables).FullName, name + " exact token " + token.ToString("X8"));
        }

        // Asked for with every look at a merchant's goods; only the first one after a load counts.
        private static void Opening(SharedVendorTables __instance, BlueprintSharedVendorTable blueprint)
        {
            if (Concerns(blueprint) && !BardingMerchantMemory.IsOpen(__instance, blueprint)) Ask(__instance, blueprint);
        }

        private static void Delivering(SharedVendorTables __instance, BlueprintSharedVendorTable blueprint) { if (Concerns(blueprint)) Ask(__instance, blueprint); }

        private static bool Concerns(BlueprintSharedVendorTable table) => service != null && !ReferenceEquals(table, null) && Tables.Contains(table.AssetGuid);
        private static readonly string[] Tables = BardingStock.Rows.Select(row => row.Table).Distinct().ToArray();

        // Whatever happens here, the merchant opens.
        private static void Ask(SharedVendorTables shared, BlueprintSharedVendorTable table)
        {
            try { service.Asked(shared, table); }
            catch (Exception exception) { log?.Error("What a merchant offers of barding could not be decided: " + exception.GetBaseException().Message); }
        }
    }
}
