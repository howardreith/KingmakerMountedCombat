using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Domain
{
    // The numbers of one suit. The native item of the same kind (NativeItemGuid, with its NativeTypeGuid) lends its picture and sounds.
    internal sealed class BardingSuit
    {
        // Kind is the basic suit it is made from; a basic suit is its own.
        internal string Key, Kind, NativeTypeGuid, NativeItemGuid, Name, Description;
        // The training it takes: 0 none, 1 light, 2 medium, 3 heavy (the values of the native ArmorProficiencyGroup; every unit of the game has "none").
        internal int Group, ArmorBonus, MaxDexterity, CheckPenalty, Cost;
        internal float Weight;
        // The game's own +1 to +5 for armor, or 0. It also eases the check penalty by one.
        internal int Enhancement;
        // A named suit: one more enchantment of the game's own armor, what the item's text says of it, and the suit's own picture.
        internal string GiftGuid, Gift, GiftInShort, Picture;
        // Whether the gift is the mod's own enchantment around an effect of the game (GiftGuid is the effect then), and not one the game itself puts on armor.
        internal bool OwnGift;
        internal string GiftEnchantmentGuid => OwnGift ? BardingBlueprintIds.Guid("Gift.Freedom") : GiftGuid;
        // The first catalog had seventeen suits, and saves hold them. What came later stands or falls together, and never takes the first ones along.
        internal bool IsLater => Enhancement > 3 || OwnGift || Kind == "ChainShirt" && Enhancement > 0;
        internal string EnchantmentGuid => Enhancement == 0 ? null : BardingSuits.EnhancementGuids[Enhancement - 1];
        // The second line of a merchant's list, in the words of the game's own armor: "Light Armor - Studded".
        internal string TypeName => new[] { "Light", "Light", "Medium", "Heavy" }[Group] + " Barding \u2014 " + BardingSuits.All.First(suit => suit.Key == Kind).Name.Replace(" Barding", "");
        internal int EffectiveCheckPenalty => Enhancement == 0 ? CheckPenalty : Math.Min(0, CheckPenalty + 1);

        // The item's text: what it is, and what it costs its wearer.
        internal string Text => Description + (Enhancement == 0 ? "" : " Its magic adds " + Enhancement + " to the armor bonus and eases the armor check penalty by 1.") +
            " At most +" + MaxDexterity + " of the wearer's Dexterity bonus counts toward its Armor Class." +
            (Gift == null ? "" : " " + Gift) +
            (EffectiveCheckPenalty == 0 ? "" : " Its armor check penalty of " + EffectiveCheckPenalty + " applies to the wearer's Mobility, Athletics and Stealth.") +
            (Group < 2 ? "" : " It slows the wearer: 30 feet to 20, 40 to 30, 50 to 35, 60 to 40.");
    }

    // The suits. Twenty-five ordinary ones: five kinds, four of them also with +1 to +5. Prices and weights are those of a large animal's barding by the rules;
    // magic adds 150 gold for the work and 1,000 times the square of the bonus.
    internal static class BardingSuits
    {
        internal static readonly string[] EnhancementGuids = { "a9ea95c5e02f9b7468447bc1010fe152", "758b77a97640fd747abf149f5bf538d0", "9448d3026111d6d49b31fc85e7f3745a", "eaeb89df5be2b784c96181552414ae5a", "6628f9d77fd07b54c911cd8930c0d531" };

        internal static readonly IReadOnlyList<BardingSuit> Basic = new[]
        {
            // Light armor without a check penalty: by the rules an animal without training wears it at no cost.
            Kind("Leather", "Leather Barding", "c850ba40ed3a61b489b438a5ffa71de9", "9f76e9a3353e914479c5ddb4b4a82fb4", 0, 2, 6, 0, 40, 30f, "Hardened leather cut for an animal companion."),
            Kind("StuddedLeather", "Studded Leather Barding", "aae2cb63162d6334b9a9150398124d46", "afbe88d27a0eb544583e00fa78ffb2c7", 1, 3, 5, -1, 100, 40f, "Leather set with close rows of rivets, cut for an animal companion."),
            Kind("ChainShirt", "Chain Shirt Barding", "7467b0ab8641d8f43af7fc46f2108a1a", "c65f6fc979d5556489b20e478189cbdd", 1, 4, 4, -2, 400, 50f, "A coat of steel rings that hangs over the back and chest of an animal companion."),
            Kind("Breastplate", "Breastplate Barding", "d326c3c61a84c6f40977c84fab41503d", "9809987cc12d94545a64ff20e6fdb216", 2, 6, 3, -4, 800, 60f, "A steel breastplate shaped for an animal companion."),
            Kind("FullPlate", "Full Plate Barding", "afd9065539b3ac5499eddca923654c4b", "559b0b6f194656c428c403a000ceee78", 3, 9, 1, -6, 6000, 100f, "Plate that covers an animal companion from head to tail.")
        };

        internal static readonly IReadOnlyList<BardingSuit> Ordinary = Basic.SelectMany(suit => suit.Key == "Leather" ? new[] { suit } : new[] { suit, Magic(suit, 1), Magic(suit, 2), Magic(suit, 3), Magic(suit, 4), Magic(suit, 5) }).ToArray();

        // The named suits. Nobody sells them, and each lies in one place of the campaign. Three of the gifts are enchantments the game puts on armor for people, priced as there.
        internal static readonly IReadOnlyList<BardingSuit> Named = new[]
        {
            // ShadowArmor. An animal sneaks with its own Stealth, and the party is found by its worst.
            Find("Stagrunner", "Stagrunner", "StuddedLeather", 1, 2250, "d64d7aa52626bc24da3906dce17dbc7d", "Stealth +5", "The wearer has a +5 competence bonus to Stealth.",
                "Dark leather with close rows of rivets, worked for a rider who hunted along the Stag Lord's woods and did not wish to be heard."),
            // KingsHeartEnchant: a morale bonus, as that of the spell Remove Fear, so the two do not add up.
            Find("Cartguard", "Cartguard", "Breastplate", 1, 2950, "35c2191e8fb0e1749b79fdb5a4b5e5ed", "+4 on saves against fear", "The wearer has a +4 morale bonus on saving throws against fear.",
                "A breastplate with a cartwheel on the shoulder. The animal that wore it was trained to stand by its wagon whatever came out of the trees."),
            // ColdResistance10Enchant.
            Find("LastOutrider", "The Last Outrider", "FullPlate", 3, 18150, "c872314ecfab32949ad2e0eebd834919", "cold resistance 10", "The wearer has cold resistance 10.",
                "Blackened plate that is never quite free of frost. It belonged to the last of the outriders who followed Armag's people into the north."),
            // FreedomOfMovementBuffPermanent: what the game itself lays on its own golems and, by this very kind of enchantment, on whoever holds its Scepter. No spell, so nobody can dispel it; the immunities
            // count once, beside the spell of the same name. It is the animal's alone: whoever is held or entangled in the saddle stays so, and the mount does not charge with an entangled rider.
            Courier(Find("KingsCourier", "The King's Courier", "ChainShirt", 5, 37550, "235533b62159790499ced35860636bb2", "freedom of movement", "The wearer alone moves as under Freedom of Movement: paralysis, slowing, entangling, webs and difficult ground do not hinder it, and it cannot be grappled.",
                "Fine rings of pale steel under a king's ribbon. The rider who carried Irovetti's sealed orders needed an animal that no ambush could hold."))
        };

        internal static readonly IReadOnlyList<BardingSuit> All = Ordinary.Concat(Named).ToArray();

        private static BardingSuit Courier(BardingSuit suit) { suit.OwnGift = true; return suit; }

        private static BardingSuit Find(string key, string name, string kind, int bonus, int cost, string gift, string brief, string what, string tale)
        {
            var suit = Magic(Basic.First(basic => basic.Key == kind), bonus);
            suit.Key = suit.Picture = key; suit.Name = name; suit.Cost = cost; suit.GiftGuid = gift; suit.GiftInShort = brief; suit.Gift = what; suit.Description = tale + " " + suit.Description.Substring(suit.Description.IndexOf("It adjusts", StringComparison.Ordinal));
            return suit;
        }

        private static BardingSuit Kind(string key, string name, string type, string item, int group, int armor, int dexterity, int check, int cost, float weight, string what) => new BardingSuit
        {
            Key = key, Kind = key, Name = name, NativeTypeGuid = type, NativeItemGuid = item, Group = group, ArmorBonus = armor, MaxDexterity = dexterity, CheckPenalty = check, Cost = cost, Weight = weight,
            Description = what + " It adjusts to the animal that wears it" + (group == 0 ? " and needs no training." : ". It is " + new[] { "light", "medium", "heavy" }[group - 1] + " armor: the feat Barding Training teaches an animal to wear it. Without that training the animal cannot wear it, or it attacks worse in it where another mod permits it.") +
                " Only your own animal companion can wear barding, and only the wearer is protected."
        };

        private static BardingSuit Magic(BardingSuit suit, int bonus) => new BardingSuit
        {
            Key = suit.Key + "." + bonus, Kind = suit.Kind, Name = suit.Name + " +" + bonus, NativeTypeGuid = suit.NativeTypeGuid, NativeItemGuid = suit.NativeItemGuid, Group = suit.Group, ArmorBonus = suit.ArmorBonus,
            MaxDexterity = suit.MaxDexterity, CheckPenalty = suit.CheckPenalty, Cost = suit.Cost + 150 + 1000 * bonus * bonus, Weight = suit.Weight, Description = suit.Description, Enhancement = bonus
        };
    }
}
