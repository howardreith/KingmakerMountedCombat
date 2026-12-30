using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // The numbers of one kind of suit. The native item of the same kind (NativeItemGuid, with its NativeTypeGuid) lends its picture and sounds.
    internal sealed class BardingSuit
    {
        internal string Key, NativeTypeGuid, NativeItemGuid, Name, Description;
        // The training it takes: 0 none, 1 light, 2 medium, 3 heavy (the values of the native ArmorProficiencyGroup; every unit of the game has "none").
        internal int Group, ArmorBonus, MaxDexterity, CheckPenalty, Cost;
        internal float Weight;

        // The item's text: what it is, and what it costs its wearer.
        internal string Text => Description + " At most +" + MaxDexterity + " of the wearer's Dexterity bonus counts toward its Armor Class." +
            (CheckPenalty == 0 ? "" : " Its armor check penalty of " + CheckPenalty + " applies to the wearer's Mobility, Athletics and Stealth.") +
            (Group < 2 ? "" : " It slows the wearer: 30 feet to 20, 40 to 30, 50 to 35, 60 to 40.");
    }

    internal static class BardingSuits
    {
        internal static readonly IReadOnlyList<BardingSuit> All = new[]
        {
            new BardingSuit { Key = "Leather", NativeTypeGuid = "c850ba40ed3a61b489b438a5ffa71de9", NativeItemGuid = "9f76e9a3353e914479c5ddb4b4a82fb4",
                // Light armor without a check penalty: by the rules an animal without training wears it at no cost.
                Group = 0, ArmorBonus = 2, MaxDexterity = 6, CheckPenalty = 0, Cost = 40, Weight = 30f, Name = "Leather Barding",
                Description = "Hardened leather cut for an animal companion. It adjusts to the animal that wears it and needs no training. Only your own animal companion can wear barding, and only the wearer is protected." },
            new BardingSuit { Key = "Breastplate", NativeTypeGuid = "d326c3c61a84c6f40977c84fab41503d", NativeItemGuid = "9809987cc12d94545a64ff20e6fdb216",
                Group = 2, ArmorBonus = 6, MaxDexterity = 3, CheckPenalty = -4, Cost = 800, Weight = 60f, Name = "Breastplate Barding",
                Description = "A steel breastplate shaped for an animal companion. It adjusts to the animal that wears it. It is medium armor: the feat Barding Training teaches an animal to wear it. Without that training the animal cannot wear it, or it attacks worse in it where another mod permits it. Only your own animal companion can wear barding, and only the wearer is protected." },
            new BardingSuit { Key = "FullPlate", NativeTypeGuid = "afd9065539b3ac5499eddca923654c4b", NativeItemGuid = "559b0b6f194656c428c403a000ceee78",
                Group = 3, ArmorBonus = 9, MaxDexterity = 1, CheckPenalty = -6, Cost = 6000, Weight = 100f, Name = "Full Plate Barding",
                Description = "Plate that covers an animal companion from head to tail. It adjusts to the animal that wears it. It is heavy armor: the feat Barding Training teaches an animal to wear it. Without that training the animal cannot wear it, or it attacks worse in it where another mod permits it. Only your own animal companion can wear barding, and only the wearer is protected." }
        };
    }
}
