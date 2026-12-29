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

    internal static class BardingStock
    {
        // C11_OlegVendorTable: Oleg at the first visit and at every later one.
        internal const string Oleg = "f720440559fc00949900bfa1575196ac";

        internal static readonly IReadOnlyList<BardingStockRow> Rows = new[]
        {
            new BardingStockRow(Oleg, "Leather", 2),
            new BardingStockRow(Oleg, "StuddedLeather", 2)
        };
    }
}
