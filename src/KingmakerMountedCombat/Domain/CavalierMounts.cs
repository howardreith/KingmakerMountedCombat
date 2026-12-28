using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Domain
{
    // One animal a new Cavalier can choose: the feature of the stock companion list it is read from, the pet unit that feature must name, and
    // the identity of the Cavalier's own granting feature. The Horse and the Riding Dog are Mounted Combat's own companions.
    internal sealed class CavalierMount
    {
        internal CavalierMount(string key, string name, string article, string donorGuid, string unitGuid, bool mediumSeat, bool smallSeat)
        { Key = key; Name = name; Article = article; DonorGuid = donorGuid; UnitGuid = unitGuid; MediumSeat = mediumSeat; SmallSeat = smallSeat; }
        internal readonly string Key, Name, Article, DonorGuid, UnitGuid;
        // Whether a seat was ever made for this body. A missing seat is never made good by growth.
        internal readonly bool MediumSeat, SmallSeat;
        internal string IdentityKey => "Bond." + Key;
        internal string TextKey => "KMC.Cavalier.Bond." + Key;
        internal bool Stock => DonorGuid != null;
    }

    // An animal's size as the library holds it: at first, and after the lasting growth its companion feature gives at a companion rank. Size
    // ordinals are the game's own (Small 3, Medium 4, Large 5). An ordinary growth effect makes it one step larger than its natural size. In the
    // game itself the lasting growth is an effect too and the two do not add up; Call of the Wild makes the lasting growth the natural size.
    internal struct CavalierMountSizes
    {
        internal const int Small = 3, Medium = 4, Large = 5;
        internal CavalierMountSizes(int first, int growthRank, int grown, bool effectsAddUp) { First = first; GrowthRank = growthRank; Grown = grown; EffectsAddUp = effectsAddUp; }
        internal readonly int First, GrowthRank, Grown;
        internal readonly bool EffectsAddUp;
        internal bool Grows => Grown != First;
        internal int At(int rank) => rank >= GrowthRank ? Grown : First;
        internal int UnderEffect(int rank) => (EffectsAddUp ? At(rank) : First) + 1;
        internal string Key => First + "-" + (Grows ? GrowthRank + "-" + Grown : "0") + (EffectsAddUp ? "-a" : "");
    }

    internal enum CavalierRidingTime { Never, AtOnce, AtRank, UnderEffect, NoOrdinaryWay }

    // The eleven animals and what is said about each before the choice is made. The live Mount action still decides each ride.
    internal static class CavalierMounts
    {
        internal static readonly CavalierMount Horse = new CavalierMount("Horse", "Horse", "a", null, DeclaredSmallRiderBody.HorseBlueprintGuid, true, true);
        internal static readonly CavalierMount RidingDog = new CavalierMount("RidingDog", "Riding Dog", "a", null, MountedRiderProfileCatalog.RidingDogBlueprintGuid, false, true);

        // The game's own companions, in the order offered.
        internal static readonly IReadOnlyList<CavalierMount> Stock = Array.AsReadOnly(new[]
        {
            new CavalierMount("Bear", "Bear", "a", "f6f1cdcc404f10c4493dc1e51208fd6f", "a207eff7953731b44acf1a3fa4354c2d", true, true),
            new CavalierMount("Boar", "Boar", "a", "afb817d80b843cc4fa7b12289e6ebe3d", "3eb6ad60c8b9fe34fafa32e1f429ff5b", true, true),
            new CavalierMount("Mammoth", "Mammoth", "a", "6adc3aab7cde56b40aa189a797254271", "e7aa96d15a45238438ae4cfb476f6bb9", true, false),
            new CavalierMount("Dog", "Dog", "a", "f894e003d31461f48a02f5caec4e3359", StockCompanionMounts.DogBlueprintGuid, true, true),
            new CavalierMount("Wolf", "Wolf", "a", "67a9dc42b15d0954ca4689b13e8dedea", StockCompanionMounts.WolfBlueprintGuid, true, true),
            new CavalierMount("Elk", "Elk", "an", "aa92fea676be33d4dafd176d699d7996", StockCompanionMounts.ElkBlueprintGuid, true, true),
            new CavalierMount("Smilodon", "Smilodon", "a", "126712ef923ab204983d6f107629c895", StockCompanionMounts.SmilodonBlueprintGuid, true, true),
            new CavalierMount("Leopard", "Leopard", "a", "2ee2ba60850dd064e8b98bf5c2c946ba", StockCompanionMounts.LeopardBlueprintGuid, true, true),
            new CavalierMount("MonitorLizard", "Monitor Lizard", "a", "ece6bde3dfc76ba4791376428e70621a", StockCompanionMounts.MonitorLizardBlueprintGuid, true, true)
        });

        internal static readonly IReadOnlyList<CavalierMount> All = Array.AsReadOnly(new[] { Horse, RidingDog }.Concat(Stock).ToArray());

        internal static CavalierMount ByKey(string key) => All.FirstOrDefault(mount => string.Equals(mount.Key, key, StringComparison.Ordinal));

        // When a rider of this size can sit on it. For UnderEffect the rank is the first at which one ordinary growth effect is enough.
        internal static CavalierRidingTime Riding(CavalierMount mount, CavalierMountSizes sizes, int riderSize, out int rank)
        {
            rank = 1;
            if (!(riderSize == CavalierMountSizes.Small ? mount.SmallSeat : riderSize == CavalierMountSizes.Medium && mount.MediumSeat)) return CavalierRidingTime.Never;
            if (sizes.At(1) > riderSize) return CavalierRidingTime.AtOnce;
            rank = Math.Max(1, sizes.GrowthRank);
            if (sizes.Grown > riderSize) return CavalierRidingTime.AtRank;
            if (sizes.UnderEffect(1) > riderSize) { rank = 1; return CavalierRidingTime.UnderEffect; }
            return sizes.UnderEffect(rank) > riderSize ? CavalierRidingTime.UnderEffect : CavalierRidingTime.NoOrdinaryWay;
        }

        internal static string DescriptionKey(CavalierMount mount, CavalierMountSizes sizes) => mount.TextKey + ".Description." + sizes.Key;

        internal static string Description(CavalierMount mount, CavalierMountSizes sizes)
        {
            var text = "The cavalier gains " + mount.Article + " " + mount.Name.ToLowerInvariant() + " as his mount and animal companion.";
            if (mount.Key == "Dog") text += " This is the ordinary companion dog, not the riding dog.";
            text += " It is " + SizeName(sizes.First) + (sizes.Grows ? " at first and becomes " + SizeName(sizes.Grown) + " at companion rank " + sizes.GrowthRank + "." : " and does not grow by itself.");
            var small = Riding(mount, sizes, CavalierMountSizes.Small, out var smallRank);
            var medium = Riding(mount, sizes, CavalierMountSizes.Medium, out var mediumRank);
            text += "\n" + (small == CavalierRidingTime.AtOnce && medium == CavalierRidingTime.AtOnce ? "Medium and Small riders (halflings and gnomes) can ride it at once." :
                Sentence("Small riders (halflings and gnomes)", CavalierMountSizes.Small, small, smallRank) + "\n" + Sentence("Medium riders", CavalierMountSizes.Medium, medium, mediumRank));
            if (small != CavalierRidingTime.AtOnce || medium != CavalierRidingTime.AtOnce) text += "\nIt follows and fights for the cavalier even while he cannot ride it.";
            return text;
        }

        private static string Sentence(string riders, int riderSize, CavalierRidingTime time, int rank)
        {
            var needed = SizeName(riderSize + 1);
            switch (time)
            {
                case CavalierRidingTime.AtOnce: return riders + " can ride it at once.";
                case CavalierRidingTime.AtRank: return riders + " normally cannot ride it before companion rank " + rank + ".";
                case CavalierRidingTime.UnderEffect: return riders + " can ride it only while a spell or another effect makes it " + needed + (rank > 1 ? ", from companion rank " + rank : "") + ".";
                case CavalierRidingTime.NoOrdinaryWay: return riders + " normally cannot ride it at any rank. An ordinary growth spell is not enough to make it " + needed + "; only a stronger effect could.";
                default: return riders + " can never ride it.";
            }
        }

        private static string SizeName(int ordinal) => new[] { "Fine", "Diminutive", "Tiny", "Small", "Medium", "Large", "Huge", "Gargantuan", "Colossal" }[Math.Max(0, Math.Min(8, ordinal))];

        // The shapes the reviewed game has, alone and beside Call of the Wild 1.14.4c-2.1: what the text table lists and the tests compare with.
        internal static CavalierMountSizes Expected(CavalierMount mount, bool callOfTheWild)
        {
            const int small = CavalierMountSizes.Small, medium = CavalierMountSizes.Medium, large = CavalierMountSizes.Large;
            switch (mount.Key)
            {
                case "Horse": return new CavalierMountSizes(large, 4, large, false);
                case "RidingDog": return new CavalierMountSizes(medium, 4, medium, false);
                case "Leopard": return new CavalierMountSizes(small, 4, medium, callOfTheWild);
                case "Boar": case "Dog": return callOfTheWild ? new CavalierMountSizes(small, 4, medium, true) : new CavalierMountSizes(medium, 7, large, false);
                case "MonitorLizard": return new CavalierMountSizes(medium, 7, callOfTheWild ? medium : large, callOfTheWild);
                default: return new CavalierMountSizes(medium, 7, large, callOfTheWild);
            }
        }
    }
}
