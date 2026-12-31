using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // The numbers of one kind of suit. The native item of the same kind (NativeItemGuid, with its NativeTypeGuid) lends its picture and sounds.
    internal sealed class BardingSuit
    {
        internal string Key, NativeTypeGuid, NativeItemGuid, Name, Description;
        // 1 light, 2 medium, 3 heavy: the values of the native ArmorProficiencyGroup.
        internal int Group, ArmorBonus, MaxDexterity, CheckPenalty, Cost;
        internal float Weight;
    }

    internal static class BardingSuits
    {
        internal static readonly IReadOnlyList<BardingSuit> All = new[]
        {
            new BardingSuit { Key = "Leather", NativeTypeGuid = "c850ba40ed3a61b489b438a5ffa71de9", NativeItemGuid = "9f76e9a3353e914479c5ddb4b4a82fb4",
                Group = 1, ArmorBonus = 2, MaxDexterity = 6, CheckPenalty = 0, Cost = 40, Weight = 30f, Name = "Leather Barding",
                Description = "Hardened leather cut for an animal companion. It adjusts to the animal that wears it. Only your own animal companion can wear barding, and only the wearer is protected." },
            new BardingSuit { Key = "Breastplate", NativeTypeGuid = "d326c3c61a84c6f40977c84fab41503d", NativeItemGuid = "9809987cc12d94545a64ff20e6fdb216",
                Group = 2, ArmorBonus = 6, MaxDexterity = 3, CheckPenalty = -4, Cost = 800, Weight = 60f, Name = "Breastplate Barding",
                Description = "A steel breastplate shaped for an animal companion. It adjusts to the animal that wears it. Only your own animal companion can wear barding, and only the wearer is protected." }
        };
    }
}
