using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // Where a named suit lies: one container of the game, by the list of loot that this container alone is filled from (all 1,421 scenes of the game were searched). The game puts a new row of such
    // a list into a container once, looted or not, and remembers it there (LootComponent.LootPersistentData), so a row that was published is not taken back where the party has been: the suit would come again.
    // The container is in a scene the place always has, whatever the story did there: its main one, or that of a part that is always loaded with it.
    // A former place is where a review build of this mod laid the suit. A campaign that has it from there, or where it still lies there, keeps that; nobody else gets anything there.
    internal sealed class BardingFind
    {
        internal BardingFind(string suit, string loot, string lootName, string area, string container, string place, bool former = false) { Former = former; Suit = suit; Loot = loot; LootName = lootName; Area = area; Container = container; Place = place; }
        internal readonly string Suit, Loot, LootName, Area, Container, Place;
        internal readonly bool Former;
    }

    internal static class BardingFinds
    {
        internal static readonly IReadOnlyList<BardingFind> All = new[]
        {
            // The open chest beside the loaded wagon in the yard, where the bandits talk of their new stolen goods: a potion of shield of faith, two daggers and some coins.
            new BardingFind("Stagrunner", "ba2429d0f5b0f7043af90e00ee9d34a1", "Forest_Chest1_244#2", "083fa331576e43047b3159d32c3474e5", "8c4b6427-8cbf-489e-89a2-ff7b018cd71b", "the Stag Lord's Fort"),
            // The cart with the healing potions.
            new BardingFind("Cartguard", "da9b19f85f722ea41bf67489b01c35ed", "Forest_LootPoor", "b73e04776eac5e7499b1dbfd1690f4cd", "9dc89475-b413-4bde-8811-651e7fe8e32c", "the Hodag's lair"),
            // The open chest that fell from the broken supply wagon, beside the dead driver, on the way to the barbarians' camp: rations and a curved blade.
            new BardingFind("LastOutrider", "9e0182371c1285c4a92bd82505a52bdb", "RichHuman_BB_ChestFromCart", "609170613556500419cc6e051db1dc0a", "a623aa52-91d8-4017-9219-da489fc832c3", "the Flintrock Grassland"),
            // The open goods in the harbor, beside the covered wagons and the trader's carts: two heavy shields and some coins.
            new BardingFind("KingsCourier", "1b319e91ea2c9a343920fe60291bcb55", "PoorHuman_PoorLoot_02", "87eb9e17e4d796741960c48b0226e124", "31696a9e-937e-4ef6-bf4f-c9f27de8c424", "the harbor of Pitax"),
            new BardingFind("Stagrunner", "666567493e164a441abe48a38f06957b", "Forest_BarrikadedChest2#2", "083fa331576e43047b3159d32c3474e5", "ef1ca02a-1fc3-4a2c-a3c6-b5197e038469", "the Stag Lord's Fort", true),
            new BardingFind("LastOutrider", "2d63e87d70f79884ab344b2487ff511a", "Barbarians_PoorLootLockedRoot", "f0e41714d8f2bc14bb604bc0d4cfe40d", "904f4210-574a-44b1-8dbf-4e62b13c886f", "Armag's Tomb", true)
        };
    }
}
