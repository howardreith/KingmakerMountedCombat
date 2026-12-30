using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // What a merchant offers of the suits: a shared table of the game, a suit and how many of it. The game puts each row into a campaign once and remembers
    // that (SharedVendorTables.KnownItems), so a row that was published is never changed or moved: a sold suit would come back.
    internal sealed class BardingStockRow
    {
        internal BardingStockRow(string table, string suit, int count) { Table = table; Suit = suit; Count = count; }
        internal readonly string Table, Suit;
        internal readonly int Count;
    }

    // What a merchant gets once, when a chapter of the campaign has begun: the game keeps on his table which deliveries he had (SharedVendorTables.AddLoot, as its own
    // capital does for the third chapter), so none comes twice, and a campaign that is further on gets all that are due. Each suit is one of its own there.
    internal sealed class BardingDelivery
    {
        internal BardingDelivery(string key, string table, string quest, params string[] suits) { Key = key; Table = table; Quest = quest; Suits = suits; }
        internal readonly string Key, Table, Quest;
        internal readonly IReadOnlyList<string> Suits;
    }

    internal static class BardingStock
    {
        // C11_OlegVendorTable: Oleg at the first visit and at every later one.
        internal const string Oleg = "f720440559fc00949900bfa1575196ac";

        // SmithVendorTable: Verdel, who stands in every state of the capital's square.
        internal const string Smith = "7de959347266092448d8a72089ef9778";

        internal static readonly IReadOnlyList<BardingStockRow> Rows = new[]
        {
            new BardingStockRow(Oleg, "Leather", 2),
            new BardingStockRow(Oleg, "StuddedLeather", 2),
            new BardingStockRow(Smith, "Leather", 2),
            new BardingStockRow(Smith, "StuddedLeather", 2),
            new BardingStockRow(Smith, "ChainShirt", 2),
            new BardingStockRow(Smith, "Breastplate", 2),
            new BardingStockRow(Smith, "FullPlate", 2),
            new BardingStockRow(Smith, "StuddedLeather.1", 1),
            new BardingStockRow(Smith, "Breastplate.1", 1),
            new BardingStockRow(Smith, "FullPlate.1", 1)
        };

        // The quests are those of the chapters: Varnhold Vanished (3) and The Twice-Born Warlord (4). Begun counts, and so does over.
        internal static readonly IReadOnlyList<BardingDelivery> Deliveries = new[]
        {
            new BardingDelivery("Stock.2", Smith, "d17bf30b5c2e33544be4524d3b43c4ff", "StuddedLeather.2", "Breastplate.2", "FullPlate.2"),
            new BardingDelivery("Stock.3", Smith, "d0b158c96db81964f91208edc540cd6b", "StuddedLeather.3", "Breastplate.3", "FullPlate.3")
        };
    }
}
