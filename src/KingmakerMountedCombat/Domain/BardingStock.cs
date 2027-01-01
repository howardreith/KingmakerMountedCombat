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
        internal BardingDelivery(string key, string table, string quest, string won, params string[] suits) { Key = key; Table = table; Quest = quest; Won = won; Suits = suits; }
        // Won: a task of that quest that has to be done, not only begun, or null.
        internal readonly string Key, Table, Quest, Won;
        internal readonly IReadOnlyList<string> Suits;
    }

    internal static class BardingStock
    {
        // C11_OlegVendorTable: Oleg at the first visit and at every later one.
        internal const string Oleg = "f720440559fc00949900bfa1575196ac";

        // SmithVendorTable: Verdel, who stands in every state of the capital's square.
        internal const string Smith = "7de959347266092448d8a72089ef9778";

        private const string War = "a78ca15e92890294081d042743e8b34a";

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
            new BardingStockRow(Smith, "FullPlate.1", 1),
            new BardingStockRow(Smith, "ChainShirt.1", 1)
        };

        // The quests are those of the chapters: Varnhold Vanished (3), The Twice-Born Warlord (4) and War of the River Kings (5). Begun counts, and so does over, however it ended.
        // The last one waits for the task "Fight Irovetti in the palace", which the game marks as done when he falls and by nothing else.
        // The chain shirts came later than the first two deliveries. The game compares what a table had with what its deliveries hold now whenever it is first opened after a load, and adds the
        // difference once: so a campaign that had the delivery gets its chain shirt with the next visit, and nothing that was bought comes back. Nothing is ever taken out of a delivery.
        internal static readonly IReadOnlyList<BardingDelivery> Deliveries = new[]
        {
            new BardingDelivery("Stock.2", Smith, "d17bf30b5c2e33544be4524d3b43c4ff", null, "StuddedLeather.2", "Breastplate.2", "FullPlate.2", "ChainShirt.2"),
            new BardingDelivery("Stock.3", Smith, "d0b158c96db81964f91208edc540cd6b", null, "StuddedLeather.3", "Breastplate.3", "FullPlate.3", "ChainShirt.3"),
            new BardingDelivery("Stock.4", Smith, War, null, "StuddedLeather.4", "ChainShirt.4", "Breastplate.4", "FullPlate.4"),
            new BardingDelivery("Stock.5", Smith, War, "d9f498d3d6a34c446ae5676f4bb4afa9", "StuddedLeather.5", "ChainShirt.5", "Breastplate.5", "FullPlate.5")
        };
    }
}
