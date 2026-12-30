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
