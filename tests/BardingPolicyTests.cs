using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    internal static class BardingPolicyTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Run("every barding identity is the hash of its key and used once", () =>
            {
                foreach (var identity in BardingBlueprintIds.All)
                    using (var md5 = MD5.Create())
                        TestRunner.True(string.Concat(md5.ComputeHash(Encoding.UTF8.GetBytes(BardingBlueprintIds.Namespace + identity.Key)).Select(b => b.ToString("x2"))) == identity.Guid,
                            identity.Key + " has another identity.");
                TestRunner.True(BardingBlueprintIds.All.Select(i => i.Guid).Distinct(StringComparer.Ordinal).Count() == BardingBlueprintIds.All.Length, "An identity is used twice.");
                TestRunner.True(!BardingBlueprintIds.All.Select(i => i.Guid).Intersect(CavalierBlueprintIds.All.Select(i => i.Guid)).Any(), "A Cavalier identity is used again.");
            });
            runner.Run("barding fits the eleven companions and Ekundayo's wolf, whatever their size", () =>
            {
                TestRunner.True(BardingWearerPolicy.UnitGuids.Count == 12 && BardingWearerPolicy.UnitGuids.Distinct(StringComparer.Ordinal).Count() == 12, "The roster is not twelve distinct animals.");
                foreach (var mount in CavalierMounts.All) TestRunner.True(Refusal(mount.UnitGuid) == null, mount.Name + " was refused.");
                TestRunner.True(Refusal(StockCompanionMounts.EkundayoWolfBlueprintGuid) == null, "Ekundayo's wolf was refused.");
                TestRunner.True(StockCompanionMounts.DogBlueprintGuid != CavalierMounts.RidingDog.UnitGuid, "The two dogs are one animal.");
            });
            runner.Run("barding training teaches the next unknown kind for each rank and never sells an empty one", () =>
            {
                for (var known = 0; known < 8; known++)
                    for (var ranks = 0; ranks <= 3; ranks++)
                    {
                        var otherwise = Enumerable.Range(0, 3).Select(kind => (known & 1 << kind) != 0).ToArray();
                        var taught = BardingTrainingPolicy.Taught(otherwise, ranks); var open = otherwise.Count(kind => !kind);
                        TestRunner.True(taught.Count(kind => kind) == Math.Min(ranks, open) && !Enumerable.Range(0, 3).Any(kind => taught[kind] && otherwise[kind]), "Known " + known + ", ranks " + ranks + ": a rank is lost or spent twice.");
                        TestRunner.True(!Enumerable.Range(1, 2).Any(kind => taught[kind] && !taught[kind - 1] && !otherwise[kind - 1]), "Known " + known + ", ranks " + ranks + ": a kind is skipped.");
                        TestRunner.True(BardingTrainingPolicy.HasMore(otherwise, ranks) == open > ranks, "Known " + known + ", ranks " + ranks + ": the offer is wrong.");
                    }
            });
            runner.Run("the catalog has five kinds and nine enhanced suits with the prices and weights of the rules", () =>
            {
                var wanted = new[] { "Leather Light0 +2 6 0 40 30 0", "StuddedLeather Light1 +3 5 -1 100 40 0", "StuddedLeather.1 Light1 +3 5 -1 1250 40 1", "StuddedLeather.2 Light1 +3 5 -1 4250 40 2", "StuddedLeather.3 Light1 +3 5 -1 9250 40 3",
                    "ChainShirt Light1 +4 4 -2 400 50 0", "Breastplate Light2 +6 3 -4 800 60 0", "Breastplate.1 Light2 +6 3 -4 1950 60 1", "Breastplate.2 Light2 +6 3 -4 4950 60 2", "Breastplate.3 Light2 +6 3 -4 9950 60 3",
                    "FullPlate Light3 +9 1 -6 6000 100 0", "FullPlate.1 Light3 +9 1 -6 7150 100 1", "FullPlate.2 Light3 +9 1 -6 10150 100 2", "FullPlate.3 Light3 +9 1 -6 15150 100 3" };
                var found = BardingSuits.Ordinary.Select(s => s.Key + " Light" + s.Group + " +" + s.ArmorBonus + " " + s.MaxDexterity + " " + s.CheckPenalty + " " + s.Cost + " " + s.Weight + " " + s.Enhancement).ToArray();
                TestRunner.True(found.SequenceEqual(wanted), "The catalog is " + string.Join("; ", found.Except(wanted)) + ".");
                TestRunner.True(BardingSuits.All.Select(s => s.Name).Distinct().Count() == 17 && BardingSuits.All.Select(s => s.Text).Distinct().Count() == 17, "Two suits read the same.");
                TestRunner.True(BardingSuits.Ordinary.All(s => BardingBlueprintIds.All.Count(i => i.Key == s.Key) == 1 && BardingBlueprintIds.All.Count(i => i.Key == "Type." + s.Kind) == 1), "A suit has no identity.");
                TestRunner.True(BardingBlueprintIds.Suits.Count() == 14 + 3 + 5 + BardingStock.Deliveries.Count, "An identity belongs to no suit and no delivery.");
                TestRunner.True(BardingSuits.Ordinary.Where(s => s.Enhancement > 0).All(s => s.EffectiveCheckPenalty == s.CheckPenalty + 1 && s.Name.EndsWith(" +" + s.Enhancement)), "A magic suit is not told from the plain one.");
            });
            runner.Run("Oleg sells the two starter suits and nothing else", () =>
            {
                TestRunner.True(string.Join(",", BardingStock.Rows.Where(r => r.Table == BardingStock.Oleg).Select(r => r.Suit + "x" + r.Count)) == "Leatherx2,StuddedLeatherx2", "Oleg's rows changed.");
                TestRunner.True(string.Join(",", BardingStock.Rows.Where(r => r.Table == BardingStock.Smith).Select(r => r.Suit + "x" + r.Count)) == "Leatherx2,StuddedLeatherx2,ChainShirtx2,Breastplatex2,FullPlatex2,StuddedLeather.1x1,Breastplate.1x1,FullPlate.1x1", "The smith's rows changed.");
                TestRunner.True(BardingStock.Rows.All(r => r.Table == BardingStock.Oleg || r.Table == BardingStock.Smith) && BardingStock.Deliveries.All(d => d.Table == BardingStock.Smith && BardingBlueprintIds.Guid(d.Key) != null), "Suits are sold somewhere else.");
                TestRunner.True(BardingStock.Rows.Where(r => r.Table == BardingStock.Smith).Select(r => r.Suit).Concat(BardingStock.Deliveries.SelectMany(d => d.Suits)).OrderBy(s => s, StringComparer.Ordinal)
                    .SequenceEqual(BardingSuits.Ordinary.Select(s => s.Key).OrderBy(s => s, StringComparer.Ordinal)), "The smith does not get each of the fourteen by one way only.");
                TestRunner.True(BardingStock.Deliveries.All(d => BardingSuits.Ordinary.Where(s => d.Suits.Contains(s.Key)).All(s => s.Enhancement == int.Parse(d.Key.Substring(6)))), "A delivery holds another enhancement than its name says.");
                TestRunner.True(BardingStock.Rows.All(r => r.Count > 0 && BardingSuits.Ordinary.Any(s => s.Key == r.Suit)) && BardingStock.Rows.GroupBy(r => r.Table + r.Suit).All(g => g.Count() == 1), "A row names no suit, or one twice.");
            });
            runner.Run("the three named suits are of their kind, have one gift of the game's own armor each, and nobody sells them", () =>
            {
                var named = BardingSuits.Named.Select(s => s.Key + "/" + s.Name + " " + s.Kind + " +" + s.Enhancement + " " + s.Cost + " " + s.GiftGuid).ToArray();
                TestRunner.True(named.SequenceEqual(new[] { "Stagrunner/Stagrunner StuddedLeather +1 2250 d64d7aa52626bc24da3906dce17dbc7d", "Cartguard/Cartguard Breastplate +1 2950 35c2191e8fb0e1749b79fdb5a4b5e5ed",
                    "LastOutrider/The Last Outrider FullPlate +3 18150 c872314ecfab32949ad2e0eebd834919" }), "The named suits are " + string.Join("; ", named) + ".");
                TestRunner.True(BardingSuits.All.Count == 17 && BardingSuits.Named.All(s => BardingBlueprintIds.Guid(s.Key) != null && s.Text.Contains(s.Gift) && s.Text.Contains("animal companion") && s.Text.Contains("Barding Training")), "A named suit does not say what it is.");
                foreach (var suit in BardingSuits.Named)
                {
                    var like = BardingSuits.Ordinary.Single(s => s.Kind == suit.Kind && s.Enhancement == suit.Enhancement);
                    TestRunner.True(like.Group == suit.Group && like.ArmorBonus == suit.ArmorBonus && like.MaxDexterity == suit.MaxDexterity && like.CheckPenalty == suit.CheckPenalty && like.Weight == suit.Weight && like.GiftGuid == null && like.Cost < suit.Cost, suit.Name + " is not a " + like.Name + " with a gift.");
                    TestRunner.True(BardingStock.Rows.All(r => r.Suit != suit.Key) && BardingStock.Deliveries.All(d => !d.Suits.Contains(suit.Key)), suit.Name + " is for sale.");
                }
            });
            runner.Run("medium and heavy barding slow by the tabletop table", () =>
            {
                foreach (var pair in new[] { new[] { 20, 15 }, new[] { 30, 20 }, new[] { 40, 30 }, new[] { 50, 35 }, new[] { 60, 40 }, new[] { 70, 50 }, new[] { 80, 55 } })
                    TestRunner.True(pair[0] + BardingComparison.SpeedPenalty(pair[0]) == pair[1], pair[0] + " feet became " + (pair[0] + BardingComparison.SpeedPenalty(pair[0])) + ".");
                TestRunner.True(BardingComparison.SpeedPenalty(0) == 0, "A unit without a speed was slowed.");
            });
            runner.Run("the comparison adds up as the game does", () =>
            {
                BardingModifier Of(string name, int value, bool stacks = false) => new BardingModifier { Descriptor = name, Value = value, Stacks = stacks,
                    Kind = name == "Armor" ? BardingModifier.Kinds.Armor : name == "Encumbrance" ? BardingModifier.Kinds.Load : BardingModifier.Kinds.Other };
                TestRunner.True(BardingComparison.Sum(10, new[] { Of("Armor", 6), Of("Armor", 4), Of("NaturalArmor", 4, true), Of("NaturalArmor", 2, true) }) == 22, "Two armor bonuses added up, or natural armor did not.");
                TestRunner.True(BardingComparison.Sum(50, new[] { Of("Armor", -15), Of("Encumbrance", -10), Of("Enhancement", 30), Of("Enhancement", 10) }) == 65, "Armor and load slowed twice, or two speed bonuses added up.");
                TestRunner.True(BardingComparison.Sum(10, new[] { Of("Size", 1), Of("Size", -1) }) == 10, "A bonus and a penalty of one kind did not both count.");
                TestRunner.True(BardingComparison.Text(4, -15, 0) == "AC +4, speed -15" && BardingComparison.Text(0, -10, 0) == "no AC gain, speed -10" && BardingComparison.Text(0, 0, 0) == "no change" &&
                    BardingComparison.Text(-2, 10, -4) == "AC -2, speed +10, attack -4", "The text says something else.");
                string Gifts(string worn, string offered) => BardingComparison.Gifts(worn.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries), offered.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries));
                TestRunner.True(Gifts("", "") == "" && Gifts("a", "a") == "" && Gifts("", "a") == "gains a" && Gifts("a", "") == "loses a" && Gifts("a,b", "b,c,d") == "gains c and d, loses a", "The gifts of two suits are told wrong.");
                TestRunner.True(BardingComparison.Text(0, 0, 0, "loses a") == "no AC gain, loses a" && BardingComparison.Text(1, 0, 0, "gains a") == "AC +1, gains a" && BardingComparison.Text(0, 0, 0, "") == "no change", "A lost gift is no change.");
            });
            runner.Run("barding is refused to everyone else", () =>
            {
                var horse = CavalierMounts.Horse.UnitGuid;
                TestRunner.True(Refusal("4a4a4a4a4a4a4a4a4a4a4a4a4a4a4a4a") != null, "An unknown unit was admitted.");
                TestRunner.True(Refusal(null) != null, "A unit without a blueprint was admitted.");
                TestRunner.True(BardingWearerPolicy.Refusal(null, horse, false) != null, "No unit was admitted.");
                TestRunner.True(Refusal(horse, s => s.IsPet = false) != null, "A wild or former companion was admitted.");
                TestRunner.True(Refusal(horse, s => s.IsSummoned = true) != null, "A summon was admitted.");
                TestRunner.True(Refusal(horse, s => s.MasterOwnsThisPet = false) != null, "A pet that its master no longer owns was admitted.");
                TestRunner.True(Refusal(horse, s => s.MasterIsPlayerCharacter = false) != null, "Another's companion was admitted.");
                TestRunner.True(Refusal(horse, s => s.IsPlayerFaction = false) != null, "A hostile companion was admitted.");
                TestRunner.True(BardingWearerPolicy.Refusal(Owned(), horse, true) != null, "The companion of someone who left was admitted.");
            });
            runner.Run("an order of the barding list counts only for the list, page, animal and owner it was given for", () =>
            {
                object window = new object(), animal = new object(), owner = new object();
                var asked = new BardingTicket(7, window, animal, owner, true);
                TestRunner.True(asked.Refusal(new BardingTicket(7, window, animal, owner, true)) == null, "A standing order was refused.");
                TestRunner.True(asked.Refusal(null) != null, "A closed page was accepted.");
                TestRunner.True(asked.Of(7) && !asked.Of(9), "A list does not know its own order.");
                TestRunner.True(asked.Refusal(new BardingTicket(9, window, animal, owner, true)) != null, "Away to another portrait and back: the old question still counted.");
                TestRunner.True(asked.Refusal(new BardingTicket(7, new object(), animal, owner, true)) != null, "Another window was accepted.");
                TestRunner.True(asked.Refusal(new BardingTicket(7, window, new object(), owner, true)) != null, "Another animal was accepted.");
                TestRunner.True(asked.Refusal(new BardingTicket(7, window, animal, new object(), true)) != null, "Another owner was accepted.");
                TestRunner.True(asked.Refusal(new BardingTicket(7, window, animal, null, true)) != null, "An animal without an owner was accepted.");
                TestRunner.True(asked.Refusal(new BardingTicket(7, window, animal, owner, false)) != null, "A page that was covered since was accepted.");
                TestRunner.True(new BardingTicket(7, null, null, null, false).Refusal(new BardingTicket(7, null, null, null, false)) != null, "An order without a page was accepted.");
            });
        }

        private static CompanionRenameSubject Owned() => new CompanionRenameSubject
            { UnitId = "pet", MasterId = "master", IsPet = true, MasterOwnsThisPet = true, MasterIsPlayerCharacter = true, IsPlayerFaction = true };

        private static string Refusal(string guid, Action<CompanionRenameSubject> change = null)
        {
            var subject = Owned();
            change?.Invoke(subject);
            return BardingWearerPolicy.Refusal(subject, guid, false);
        }
    }
}
