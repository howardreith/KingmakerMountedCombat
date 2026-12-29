namespace KingmakerMountedCombat.Domain
{
    // Where an order of the barding list was given: which making of the list, in which window, for which animal of which owner, and whether the game's
    // own slot was at hand. An answer counts only while all of that still stands.
    public sealed class BardingTicket
    {
        private readonly int list;
        private readonly object window, animal, owner;
        private readonly bool open;

        public BardingTicket(int list, object window, object animal, object owner, bool open)
        {
            this.list = list; this.window = window; this.animal = animal; this.owner = owner; this.open = open;
        }

        public bool Of(int making) => list == making;

        // Null where the order still stands. "Now" is null once the page or the services are gone.
        public string Refusal(BardingTicket now)
        {
            if (now == null || window == null || !ReferenceEquals(window, now.window) || animal == null || !ReferenceEquals(animal, now.animal)) return "the page is gone";
            if (owner == null || !ReferenceEquals(owner, now.owner)) return "it has another owner now";
            return list == now.list && open == now.open ? null : "the list has changed";
        }
    }
}
