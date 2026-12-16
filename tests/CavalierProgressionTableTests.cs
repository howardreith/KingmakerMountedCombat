using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // Cavalier charter revision 1, "Level contract" and "Shared rules for all six orders" (C01A-1, C01A-2 domain half).
    internal static class CavalierProgressionTableTests
    {
        internal static void Register(TestRunner runner)
        {
            runner.Run("Cavalier BAB and saves follow the charter at every level, +20/+12/+6/+6 at 20", BabAndSavesAtEveryLevel);
            runner.Run("Cavalier B and Challenge uses follow the charter at every boundary", OrderBonusAndChallengeUses);
            runner.Run("Cavalier level table matches the charter rows for both paths", LevelTableRows);
            runner.Run("Cavalier binds only the implemented grants: L1 proficiencies, order and Challenge, combat picks at 6/12/18 and Demanding Challenge at 12", BoundGrantsAreTheImplementedOnes);
            runner.Run("Cavalier orders: six, each with its own class skills, Paw halfling only, no pet, one order", OrderRules);
            runner.Run("Cavalier identities are derived, unique and split into active and reserved", IdentitiesAreDerivedAndUnique);
            runner.Run("Cavalier rejects a level outside 1-20", RejectsLevelsOutsideTheTable);
            runner.Run("Cavalier bond: one rank per level, Paladin adds in either order, native cap", BondRanks);
            runner.Run("Cavalier bond: Paw admits only no companion or the KMC Riding Dog; one choice per case", BondChoices);
        }

        private static void BabAndSavesAtEveryLevel()
        {
            var bab = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13, 14, 15, 16, 17, 18, 19, 20 };
            var good = new[] { 0, 2, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 9, 9, 10, 10, 11, 11, 12 };
            var poor = new[] { 0, 0, 0, 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4, 4, 5, 5, 5, 6, 6, 6 };
            for (var level = 1; level <= 20; level++)
            {
                TestRunner.Equal(bab[level], CavalierProgressionTable.BaseAttackBonus(level), "BAB at " + level);
                TestRunner.Equal(good[level], CavalierProgressionTable.Save(CavalierProgressionTable.Fortitude, level), "Fortitude at " + level);
                TestRunner.Equal(poor[level], CavalierProgressionTable.Save(CavalierProgressionTable.Reflex, level), "Reflex at " + level);
                TestRunner.Equal(poor[level], CavalierProgressionTable.Save(CavalierProgressionTable.Will, level), "Will at " + level);
            }
            TestRunner.Equal(10, CavalierProgressionTable.HitDie, "d10 hit die");
            TestRunner.Equal(4, CavalierProgressionTable.SkillRanksPerLevel, "4 + Int skill ranks");
            TestRunner.True(CavalierProgressionTable.BaseClassSkills.SequenceEqual(new[] { CavalierSkill.Athletics, CavalierSkill.Mobility, CavalierSkill.Persuasion }), "Athletics, Mobility, Persuasion");
        }

        private static void OrderBonusAndChallengeUses()
        {
            var expectedB = new Dictionary<int, int> { { 1, 1 }, { 3, 1 }, { 4, 2 }, { 7, 2 }, { 8, 3 }, { 11, 3 }, { 12, 4 }, { 15, 4 }, { 16, 5 }, { 19, 5 }, { 20, 6 } };
            foreach (var pair in expectedB) TestRunner.Equal(pair.Value, CavalierProgressionTable.OrderBonus(pair.Key), "B at " + pair.Key);
            var expectedUses = new Dictionary<int, int> { { 1, 1 }, { 3, 1 }, { 4, 2 }, { 6, 2 }, { 7, 3 }, { 10, 4 }, { 13, 5 }, { 16, 6 }, { 18, 6 }, { 19, 7 }, { 20, 7 } };
            foreach (var pair in expectedUses) TestRunner.Equal(pair.Value, CavalierProgressionTable.ChallengeUsesPerDay(pair.Key), "Challenge uses at " + pair.Key);
        }

        private static void LevelTableRows()
        {
            void Row(CavalierPath path, int level, params CavalierGrant[] expected)
            {
                var actual = CavalierProgressionTable.Grants(path, level);
                TestRunner.True(actual.OrderBy(g => g).SequenceEqual(expected.OrderBy(g => g)), path + " level " + level + ": expected " + string.Join(",", expected) + " observed " + string.Join(",", actual));
            }
            Row(CavalierPath.Base, 1, CavalierGrant.Proficiencies, CavalierGrant.OrderSelection, CavalierGrant.MountBond, CavalierGrant.Challenge, CavalierGrant.TacticianSelection);
            Row(CavalierPath.Gendarme, 1, CavalierGrant.Proficiencies, CavalierGrant.OrderSelection, CavalierGrant.MountBond, CavalierGrant.Challenge, CavalierGrant.GendarmeCombatPick);
            Row(CavalierPath.Base, 2, CavalierGrant.OrderAbility);
            Row(CavalierPath.Base, 3, CavalierGrant.CavaliersCharge);
            Row(CavalierPath.Gendarme, 3, CavalierGrant.CavaliersCharge, CavalierGrant.GendarmeCombatPick);
            Row(CavalierPath.Base, 4, CavalierGrant.Challenge);
            Row(CavalierPath.Base, 5, CavalierGrant.Banner);
            Row(CavalierPath.Base, 6, CavalierGrant.BaseCombatPick);
            Row(CavalierPath.Gendarme, 6, CavalierGrant.GendarmeCombatPick);
            Row(CavalierPath.Base, 7, CavalierGrant.Challenge);
            Row(CavalierPath.Base, 8, CavalierGrant.OrderAbility);
            Row(CavalierPath.Base, 9, CavalierGrant.GreaterTactician);
            Row(CavalierPath.Gendarme, 9, CavalierGrant.GendarmeCombatPick);
            Row(CavalierPath.Base, 10, CavalierGrant.Challenge, CavalierGrant.Banner);
            Row(CavalierPath.Base, 11, CavalierGrant.MightyCharge);
            Row(CavalierPath.Base, 12, CavalierGrant.DemandingChallenge, CavalierGrant.BaseCombatPick);
            Row(CavalierPath.Gendarme, 12, CavalierGrant.DemandingChallenge, CavalierGrant.GendarmeCombatPick);
            Row(CavalierPath.Base, 13, CavalierGrant.Challenge);
            Row(CavalierPath.Base, 14, CavalierGrant.GreaterBanner);
            Row(CavalierPath.Base, 15, CavalierGrant.OrderAbility, CavalierGrant.Banner);
            Row(CavalierPath.Gendarme, 15, CavalierGrant.OrderAbility, CavalierGrant.Banner, CavalierGrant.GendarmeCombatPick);
            Row(CavalierPath.Base, 16, CavalierGrant.Challenge);
            Row(CavalierPath.Base, 17, CavalierGrant.MasterTactician);
            Row(CavalierPath.Gendarme, 17);
            Row(CavalierPath.Base, 18, CavalierGrant.BaseCombatPick);
            Row(CavalierPath.Base, 19, CavalierGrant.Challenge);
            Row(CavalierPath.Base, 20, CavalierGrant.Banner, CavalierGrant.SupremeCharge);
            Row(CavalierPath.Gendarme, 20, CavalierGrant.Banner, CavalierGrant.GendarmeCombatPick, CavalierGrant.TransfixingCharge);
            TestRunner.Equal(3, Enumerable.Range(1, 20).Count(level => CavalierProgressionTable.Grants(CavalierPath.Base, level).Contains(CavalierGrant.BaseCombatPick)), "three base combat picks");
            TestRunner.Equal(8, Enumerable.Range(1, 20).Count(level => CavalierProgressionTable.Grants(CavalierPath.Gendarme, level).Contains(CavalierGrant.GendarmeCombatPick)), "eight Gendarme combat picks");
            TestRunner.Equal(0, Enumerable.Range(1, 20).Count(level => CavalierProgressionTable.Grants(CavalierPath.Gendarme, level).Contains(CavalierGrant.BaseCombatPick)), "no base pick on Gendarme");
        }

        private static void BoundGrantsAreTheImplementedOnes()
        {
            for (var level = 1; level <= 20; level++)
            {
                var bound = CavalierProgressionTable.BoundGrants(level);
                var expected = new List<CavalierGrant>();
                if (level == 1) { expected.Add(CavalierGrant.Proficiencies); expected.Add(CavalierGrant.OrderSelection); expected.Add(CavalierGrant.Challenge); }
                if (level == 3) expected.Add(CavalierGrant.CavaliersCharge);
                if (level == 12) expected.Add(CavalierGrant.DemandingChallenge);
                if (level == 6 || level == 12 || level == 18) expected.Add(CavalierGrant.BaseCombatPick);
                TestRunner.True(bound.SequenceEqual(expected), "bound grants at " + level + ": " + string.Join(",", bound));
            }
            TestRunner.True(CavalierProgressionTable.IsImplemented(CavalierGrant.MountBond) && CavalierProgressionTable.RealizedThroughOrder(CavalierGrant.MountBond), "the bond is implemented through each order, not bound to the class");
            TestRunner.True(CavalierProgressionTable.IsImplemented(CavalierGrant.Challenge) && CavalierProgressionTable.IsImplemented(CavalierGrant.DemandingChallenge), "Sprint 02A binds both Challenge features");
            foreach (var level in new[] { 1, 4, 7, 10, 13, 16, 19 })
                TestRunner.True(CavalierProgressionTable.BoundGrants(level).Count(grant => grant == CavalierGrant.Challenge) == (level == 1 ? 1 : 0), "the Challenge feature binds at level 1 only; level " + level + " is a resource increase");
        }

        private static void OrderRules()
        {
            TestRunner.Equal(6, CavalierProgressionTable.Orders.Distinct().Count(), "six orders");
            TestRunner.True(CavalierProgressionTable.OrderClassSkills(CavalierOrder.Sword).SequenceEqual(new[] { CavalierSkill.LoreReligion }), "Sword skills");
            TestRunner.True(CavalierProgressionTable.OrderClassSkills(CavalierOrder.Lion).SequenceEqual(new[] { CavalierSkill.KnowledgeWorld }), "Lion skills");
            TestRunner.Equal(0, CavalierProgressionTable.OrderClassSkills(CavalierOrder.Cockatrice).Count, "Cockatrice has none");
            TestRunner.True(CavalierProgressionTable.OrderClassSkills(CavalierOrder.Shroud).SequenceEqual(new[] { CavalierSkill.LoreReligion }), "Shroud skills");
            TestRunner.True(CavalierProgressionTable.OrderClassSkills(CavalierOrder.Paw).SequenceEqual(new[] { CavalierSkill.LoreNature }), "Paw skills");
            TestRunner.True(CavalierProgressionTable.OrderClassSkills(CavalierOrder.Flame).SequenceEqual(new[] { CavalierSkill.KnowledgeWorld, CavalierSkill.LoreNature }), "Flame skills");
            foreach (var order in CavalierProgressionTable.Orders)
            {
                TestRunner.Equal(order == CavalierOrder.Paw, CavalierOrderPolicy.RequiresHalfling(order), order + " race rule");
                TestRunner.True(CavalierOrderPolicy.MaySelect(order, true, false, false), order + " open to a halfling");
                TestRunner.Equal(order != CavalierOrder.Paw, CavalierOrderPolicy.MaySelect(order, false, false, false), order + " for a non-halfling (human, gnome or a reduced human)");
                TestRunner.True(!CavalierOrderPolicy.MaySelect(order, true, true, false), order + " closed to a pet");
                TestRunner.True(!CavalierOrderPolicy.MaySelect(order, true, false, true), order + " closed to a cavalier who has an order");
            }
            TestRunner.True(!CavalierClassEligibility.MayTakeLevel(true), "a pet takes no Cavalier level");
            TestRunner.True(CavalierClassEligibility.MayTakeLevel(false), "a character may");
        }

        private static void IdentitiesAreDerivedAndUnique()
        {
            foreach (var identity in CavalierBlueprintIds.All)
                TestRunner.Equal(CavalierBlueprintIds.Derive(identity.Key), identity.Guid, "derived identity of " + identity.Key);
            TestRunner.Equal(CavalierBlueprintIds.All.Length, CavalierBlueprintIds.All.Select(i => i.Guid).Distinct().Count(), "unique GUIDs");
            TestRunner.Equal(CavalierBlueprintIds.All.Length, CavalierBlueprintIds.All.Select(i => i.Key).Distinct().Count(), "unique keys");
            var active = CavalierBlueprintIds.Active.Select(i => i.Key).ToArray();
            TestRunner.True(active.SequenceEqual(new[] { "Class", "Progression", "Proficiencies", "OrderSelection", "Order.Sword", "Order.Lion", "Order.Cockatrice", "Order.Shroud", "Order.Paw", "Order.Flame", "Bond.PawSelection", "Bond.Continue", "Bond.ContinueDog", "Bond.Progression", "Bond.Selection", "Bond.Horse", "Bond.RidingDog", "Challenge.Feature", "Challenge.Ability", "Challenge.Resource", "Challenge.Buff", "DemandingChallenge.Feature", "Charge.Feature" }), "active set: " + string.Join(",", active));
            TestRunner.True(CavalierBlueprintIds.Reserved.Any(i => i.Key == "Archetype.Gendarme") && !CavalierBlueprintIds.Reserved.Any(i => i.Key == "Charge.Feature") && !CavalierBlueprintIds.Reserved.Any(i => i.Key.StartsWith("Challenge.", StringComparison.Ordinal)) &&
                CavalierBlueprintIds.Reserved.Count(i => i.Key.StartsWith("Order.", StringComparison.Ordinal) && i.Key.Contains(".Ability")) == 18, "later grants reserved");
            foreach (var order in CavalierProgressionTable.Orders) TestRunner.True(active.Contains(CavalierBlueprintIds.OrderKey(order)), order + " active");
        }

        private static void BondRanks()
        {
            TestRunner.Equal(2, CavalierBondPolicy.ExpectedPetHitDice(1, 0, 0), "L1: 2 HD");
            TestRunner.Equal(4, CavalierBondPolicy.ExpectedPetHitDice(4, 0, 0), "L4: 4 HD");
            TestRunner.Equal(16, CavalierBondPolicy.ExpectedPetHitDice(20, 0, 0), "L20: 16 HD");
            for (var level = 1; level <= 20; level++) TestRunner.Equal(level, CavalierBondPolicy.EffectiveRank(level, 0, 0), "one rank per level at " + level);
            TestRunner.True(!CavalierBondPolicy.ProgressionGrantsRank(1) && CavalierBondPolicy.ProgressionGrantsRank(2) && CavalierBondPolicy.ProgressionGrantsRank(20), "the choice gives L1, the progression 2-20");
            TestRunner.Equal(0, CavalierBondPolicy.RanksFromPaladin(4), "Paladin 4 contributes nothing");
            TestRunner.Equal(5, CavalierBondPolicy.RanksFromPaladin(5), "Paladin 5 contributes five");
            TestRunner.Equal(6, CavalierBondPolicy.EffectiveRank(1, 5, 0), "Paladin 5 then Cavalier 1, or the reverse: rank 6");
            TestRunner.Equal(9, CavalierBondPolicy.EffectiveRank(2, 0, 7), "another contributor (a druid's 7) is kept");
            TestRunner.Equal(20, CavalierBondPolicy.EffectiveRank(15, 10, 3), "the native cap");
            TestRunner.Equal(16, CavalierBondPolicy.ExpectedPetHitDice(15, 10, 3), "16 Hit Dice at the cap");
        }

        private static void BondChoices()
        {
            foreach (var order in CavalierProgressionTable.Orders)
                foreach (CavalierExistingPet pet in Enum.GetValues(typeof(CavalierExistingPet)))
                {
                    var choices = CavalierBondPolicy.Choices(order, pet);
                    var allowed = CavalierBondPolicy.OrderAllowed(order, pet);
                    TestRunner.Equal(order != CavalierOrder.Paw || pet == CavalierExistingPet.None || pet == CavalierExistingPet.KmcRidingDog, allowed, order + " with " + pet);
                    TestRunner.Equal(allowed ? 1 : 0, choices.Count, order + " with " + pet + " has exactly one legal choice when allowed");
                    if (!allowed) continue;
                    var expected = pet != CavalierExistingPet.None ? CavalierBondChoice.ContinueExisting : order == CavalierOrder.Paw ? CavalierBondChoice.NewRidingDog : CavalierBondChoice.NewHorse;
                    TestRunner.Equal(expected, choices[0], order + " with " + pet);
                }
            TestRunner.True(CavalierBondPolicy.CanRide(CavalierExistingPet.KmcHorse, false) && CavalierBondPolicy.CanRide(CavalierExistingPet.KmcHorse, true), "the Horse carries Medium and Small riders");
            TestRunner.True(CavalierBondPolicy.CanRide(CavalierExistingPet.KmcRidingDog, true) && !CavalierBondPolicy.CanRide(CavalierExistingPet.KmcRidingDog, false), "the Riding Dog carries only a Small rider");
            TestRunner.True(!CavalierBondPolicy.CanRide(CavalierExistingPet.StockDog, true) && !CavalierBondPolicy.CanRide(CavalierExistingPet.Other, true), "other companions are not ridden");
        }

        private static void RejectsLevelsOutsideTheTable()
        {
            foreach (var level in new[] { 0, 21, -1 })
            {
                var threw = false;
                try { CavalierProgressionTable.Grants(CavalierPath.Base, level); } catch (ArgumentOutOfRangeException) { threw = true; }
                TestRunner.True(threw, "level " + level + " refused");
            }
        }
    }
}
