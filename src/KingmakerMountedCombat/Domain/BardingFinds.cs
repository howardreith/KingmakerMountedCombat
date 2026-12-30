using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // Where a named suit lies: one container of the game, by the list of loot that this container alone is filled from (all 1,421 scenes of the game were searched). The game puts a new row of such
    // a list into a container once, looted or not, and remembers it there (LootComponent.LootPersistentData), so a row that was published is never taken back: the suit would come again.
    internal sealed class BardingFind
    {
        internal BardingFind(string suit, string loot, string lootName, string area, string place) { Suit = suit; Loot = loot; LootName = lootName; Area = area; Place = place; }
        internal readonly string Suit, Loot, LootName, Area, Place;
    }

    internal static class BardingFinds
    {
        internal static readonly IReadOnlyList<BardingFind> All = new[]
        {
            // The locked chest with the Cloak of Resistance +1.
            new BardingFind("Stagrunner", "666567493e164a441abe48a38f06957b", "Forest_BarrikadedChest2#2", "083fa331576e43047b3159d32c3474e5", "the Stag Lord's Fort"),
            // The cart with the healing potions.
            new BardingFind("Cartguard", "da9b19f85f722ea41bf67489b01c35ed", "Forest_LootPoor", "b73e04776eac5e7499b1dbfd1690f4cd", "the Hodag's lair"),
            // The locked chest outside, with the gold.
            new BardingFind("LastOutrider", "2d63e87d70f79884ab344b2487ff511a", "Barbarians_PoorLootLockedRoot", "f0e41714d8f2bc14bb604bc0d4cfe40d", "Armag's Tomb")
        };
    }
}
