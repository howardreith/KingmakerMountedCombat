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
            runner.Run("Cavalier binds only the implemented grants: L1 proficiencies, order, Challenge and Tactician, combat picks at 6/12/18, Demanding Challenge at 12, Greater and Master Tactician at 9 and 17", BoundGrantsAreTheImplementedOnes);
            runner.Run("Cavalier Tactician rules: picks 1/2/3, pool 1 + L/5, 3 + L/2 rounds, standard to swift at 9, recipients and ownership steps", TacticianRules);
            runner.Run("Cavalier Tactician recast is a transaction: prior shares retire only after every new grant is valid; an invalid grant, a stray or an exception unwinds only the new grants", TacticianDeliveryTransaction);
            runner.Run("Cavalier Tactician skips a recipient the native buff rules cleanly refuse, as native ContextActionApplyBuff does; all refused is NoRecipients", TacticianNativeRefusalSkipsRecipient);
            runner.Run("Cavalier Tactician reconciles a native add-if-absent grant only while its own source conditions hold", TacticianIndependentEntitlement);
            runner.Run("Cavalier Tactician reconciliation: the first valid source grants while the feat is absent, only for a present recipient", TacticianReconciliationLoop);
            runner.Run("Cavalier Banner rules: none at 4, +2/+3/+4/+5 fear and +1/+2/+3/+4 charge at 5/10/15/20, +2 charm or compulsion from 14, one morale value per save, charge rolls only", BannerRules);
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
            for (var level = 1; level <= 20; level++)
                TestRunner.True(CavalierProgressionTable.BoundGrants(CavalierPath.Gendarme, level).All(grant => grant != CavalierGrant.SupremeCharge && grant != CavalierGrant.TacticianSelection &&
                    grant != CavalierGrant.GreaterTactician && grant != CavalierGrant.MasterTactician && grant != CavalierGrant.BaseCombatPick) &&
                    CavalierProgressionTable.BoundGrants(CavalierPath.Base, level).SequenceEqual(CavalierProgressionTable.BoundGrants(level)) &&
                    CavalierProgressionTable.BoundGrants(level).All(grant => grant != CavalierGrant.TransfixingCharge && grant != CavalierGrant.GendarmeCombatPick), "level " + level + " keeps each path's own grants apart");
        }

        private static void BoundGrantsAreTheImplementedOnes()
        {
            for (var level = 1; level <= 20; level++)
            {
                var bound = CavalierProgressionTable.BoundGrants(level);
                var expected = new List<CavalierGrant>();
                if (level == 1) { expected.Add(CavalierGrant.Proficiencies); expected.Add(CavalierGrant.OrderSelection); expected.Add(CavalierGrant.MountBond); expected.Add(CavalierGrant.Challenge); expected.Add(CavalierGrant.TacticianSelection); }
                if (level == 3) expected.Add(CavalierGrant.CavaliersCharge);
                if (level == 5) expected.Add(CavalierGrant.Banner);
                if (level == 9) expected.Add(CavalierGrant.GreaterTactician);
                if (level == 12) expected.Add(CavalierGrant.DemandingChallenge);
                if (level == 11) expected.Add(CavalierGrant.MightyCharge);
                if (level == 14) expected.Add(CavalierGrant.GreaterBanner);
                if (level == 20) expected.Add(CavalierGrant.SupremeCharge);
                if (level == 17) expected.Add(CavalierGrant.MasterTactician);
                if (level == 6 || level == 12 || level == 18) expected.Add(CavalierGrant.BaseCombatPick);
                TestRunner.True(bound.SequenceEqual(expected), "bound grants at " + level + ": " + string.Join(",", bound));
            }
            TestRunner.True(Enumerable.Range(1, 20).SelectMany(level => CavalierProgressionTable.BoundGrants(level)).Count(grant => grant == CavalierGrant.MountBond) == 1, "the class shows its mount once, at level 1");
            TestRunner.True(CavalierProgressionTable.IsImplemented(CavalierGrant.Challenge) && CavalierProgressionTable.IsImplemented(CavalierGrant.DemandingChallenge), "Sprint 02A binds both Challenge features");
            foreach (var level in new[] { 1, 4, 7, 10, 13, 16, 19 })
                TestRunner.True(CavalierProgressionTable.BoundGrants(level).Count(grant => grant == CavalierGrant.Challenge) == (level == 1 ? 1 : 0), "the Challenge feature binds at level 1 only; level " + level + " is a resource increase");
        }

        private static void TacticianRules()
        {
            var picks = new[] { 0, 1, 1, 1, 1, 1, 1, 1, 1, 2, 2, 2, 2, 2, 2, 2, 2, 3, 3, 3, 3 };
            for (var level = 0; level <= 20; level++) TestRunner.Equal(picks[level], CavalierTacticianRules.EarnedChoices(level), "earned picks at " + level);
            for (var level = 1; level <= 20; level++)
            {
                TestRunner.Equal(1 + level / 5, CavalierTacticianRules.DailyUses(level), "uses at " + level);
                TestRunner.Equal(CavalierTacticianRules.DailyUses(level), CavalierTacticianRules.NativeResourceAmount(level), "native resource formula at " + level);
                TestRunner.Equal(3 + level / 2, CavalierTacticianRules.DurationRounds(level), "rounds at " + level);
                TestRunner.Equal(level >= 9, CavalierTacticianRules.IsSwift(level), "swift at " + level);
            }
            TestRunner.True(new[] { 1, 9, 17, 20 }.Select(CavalierTacticianRules.DurationRounds).SequenceEqual(new[] { 3, 7, 11, 13 }), "durations 3/7/11/13 at 1/9/17/20");
            TestRunner.True(new[] { 1, 9, 17, 20 }.Select(CavalierTacticianRules.DailyUses).SequenceEqual(new[] { 1, 2, 4, 5 }), "uses 1/2/4/5 at 1/9/17/20");
            TestRunner.True(new[] { 4, 5, 9, 10, 14, 15, 19, 20 }.Select(CavalierTacticianRules.DailyUses).SequenceEqual(new[] { 1, 2, 2, 3, 3, 4, 4, 5 }), "pool transitions 4-5, 9-10, 14-15, 19-20");
            TestRunner.True(!CavalierTacticianRules.IsSwift(8) && CavalierTacticianRules.IsSwift(9), "standard at 8, swift at 9");
            TestRunner.Equal(0, CavalierTacticianRules.DailyUses(0), "no pool below level 1");
            var none = CavalierTacticianRules.RecipientRefusal.None;
            TestRunner.Equal(none, CavalierTacticianRules.Recipient(false, false, true, true, false, false, true), "a conscious ally in range who sees the caster");
            TestRunner.Equal(CavalierTacticianRules.RecipientRefusal.Caster, CavalierTacticianRules.Recipient(true, false, true, true, false, false, true), "never the caster");
            TestRunner.Equal(CavalierTacticianRules.RecipientRefusal.Hostile, CavalierTacticianRules.Recipient(false, true, true, true, false, false, true), "never a hostile");
            TestRunner.Equal(CavalierTacticianRules.RecipientRefusal.Unconscious, CavalierTacticianRules.Recipient(false, false, false, true, false, false, true), "never an unconscious ally");
            TestRunner.Equal(CavalierTacticianRules.RecipientRefusal.OutOfRange, CavalierTacticianRules.Recipient(false, false, true, false, false, false, true), "never beyond 30 feet");
            TestRunner.Equal(CavalierTacticianRules.RecipientRefusal.CannotSee, CavalierTacticianRules.Recipient(false, false, true, true, true, false, true), "a blinded ally cannot see");
            TestRunner.Equal(CavalierTacticianRules.RecipientRefusal.CannotSee, CavalierTacticianRules.Recipient(false, false, true, true, false, true, true), "an invisible caster is not seen");
            TestRunner.Equal(CavalierTacticianRules.RecipientRefusal.CannotSee, CavalierTacticianRules.Recipient(false, false, true, true, false, false, false), "no line of sight");
            TestRunner.True(CavalierTacticianRules.MayShare(true, true) && !CavalierTacticianRules.MayShare(false, true) && !CavalierTacticianRules.MayShare(true, false), "only an earned feat still held may be shared");
            TestRunner.True(CavalierTacticianOwnership.CreateOnAcquire(false) && !CavalierTacticianOwnership.CreateOnAcquire(true), "create only when no source holds the feat");
            TestRunner.Equal(CavalierTacticianOwnership.Release.Nothing, CavalierTacticianOwnership.OnRelease(false, false, false), "a non-carrier removes nothing (independent owner kept)");
            TestRunner.Equal(CavalierTacticianOwnership.Release.Transfer, CavalierTacticianOwnership.OnRelease(true, true, true), "a carrier hands its fact to another active holder");
            TestRunner.Equal(CavalierTacticianOwnership.Release.Remove, CavalierTacticianOwnership.OnRelease(true, true, false), "the last carrier removes its own fact");
            TestRunner.Equal(CavalierTacticianOwnership.Release.Nothing, CavalierTacticianOwnership.OnRelease(true, false, false), "a fact already gone is not removed twice");
            TestRunner.True(CavalierTacticianOwnership.RecreateWhenMissing(true, false, false) && !CavalierTacticianOwnership.RecreateWhenMissing(true, true, false) &&
                !CavalierTacticianOwnership.RecreateWhenMissing(true, false, true) && !CavalierTacticianOwnership.RecreateWhenMissing(false, false, false), "recreate only for an active, unsuspended holder whose recipient lacks the feat");
            TestRunner.Equal(11, CavalierTacticianFeats.Keys.Length, "eleven native teamwork feats");
            TestRunner.Equal(11, CavalierTacticianFeats.Keys.Distinct().Count(), "eleven distinct native teamwork feats");
            TestRunner.True(!CavalierTacticianFeats.Keys.Contains("VolleyFire"), "Volley Fire is not a native teamwork feat (no feature group, in no TeamworkFeat selection)");
            TestRunner.True(CavalierTacticianFeats.AllShareKeys().All(key => CavalierBlueprintIds.Active.Any(identity => identity.Key == key)), "every share key has an active identity");
        }

        private static void BannerRules()
        {
            TestRunner.True(!CavalierBannerRules.HasBanner(4) && CavalierBannerRules.HasBanner(5), "no Banner at 4, Banner at 5");
            TestRunner.True(new[] { 4, 5, 9, 10, 14, 15, 19, 20 }.Select(CavalierBannerRules.FearBonus).SequenceEqual(new[] { 0, 2, 2, 3, 3, 4, 4, 5 }), "fear +2/+3/+4/+5 at 5/10/15/20");
            TestRunner.True(new[] { 4, 5, 9, 10, 14, 15, 19, 20 }.Select(CavalierBannerRules.ChargeBonus).SequenceEqual(new[] { 0, 1, 1, 2, 2, 3, 3, 4 }), "charge +1/+2/+3/+4 at 5/10/15/20");
            TestRunner.True(CavalierBannerRules.CharmCompulsionBonus(13) == 0 && CavalierBannerRules.CharmCompulsionBonus(14) == 2 && CavalierBannerRules.CharmCompulsionBonus(20) == 2, "charm or compulsion +2 from 14, not 13");
            TestRunner.Equal(3, CavalierBannerRules.SaveBonus(14, true, true), "a fear and compulsion save at 14 takes one morale value (+3), never +5");
            TestRunner.Equal(2, CavalierBannerRules.SaveBonus(14, false, true), "a compulsion save at 14: +2");
            TestRunner.Equal(0, CavalierBannerRules.SaveBonus(13, false, true), "a compulsion save at 13: nothing");
            TestRunner.Equal(0, CavalierBannerRules.SaveBonus(20, false, false), "an unrelated save: nothing");
            TestRunner.Equal(5, CavalierBannerRules.SaveBonus(20, true, true), "at 20 fear +5 dominates the charm +2");
            TestRunner.Equal(1, CavalierBannerRules.ChargeAttackBonus(5, true, false, true, true), "a level 5 charge roll: +1");
            TestRunner.Equal(0, CavalierBannerRules.ChargeAttackBonus(5, false, false, true, true), "an ordinary attack: nothing");
            TestRunner.Equal(0, CavalierBannerRules.ChargeAttackBonus(5, true, true, true, true), "an attack of opportunity: nothing");
            TestRunner.Equal(0, CavalierBannerRules.ChargeAttackBonus(5, true, false, false, true), "a non-member: nothing");
            TestRunner.Equal(0, CavalierBannerRules.ChargeAttackBonus(4, true, false, true, true), "below 5: nothing");
            TestRunner.Equal(0, CavalierBannerRules.SaveBonus(16, false, true, false), "an archetype without Greater Banner at 16: no charm bonus");
            TestRunner.Equal(4, CavalierBannerRules.SaveBonus(16, true, true, false), "an archetype without Greater Banner at 16: fear still +4");
            TestRunner.True(!CavalierBannerRules.Benefits(true, true, false, true) && CavalierBannerRules.Benefits(true, true, false, false), "an unseen invisible source gives nothing");
            TestRunner.True(CavalierBannerRules.Benefits(true, true, false) && !CavalierBannerRules.Benefits(false, true, false) &&
                !CavalierBannerRules.Benefits(true, false, false) && !CavalierBannerRules.Benefits(true, true, true), "a conscious source, an ally, not blinded");
            TestRunner.True(!CavalierBannerRules.CanSee(true, true, false, false) && !CavalierBannerRules.CanSee(true, false, false, false), "a blinded recipient sees no banner, its own included");
            TestRunner.True(CavalierBannerRules.CanSee(false, false, false, false) && CavalierBannerRules.CanSee(false, true, true, false) &&
                !CavalierBannerRules.CanSee(false, false, true, false) && CavalierBannerRules.CanSee(false, false, true, true), "a sighted ally sees a visible source; an invisible source only by itself or with See Invisibility");
        }

        // A recording port: the failure injection exists only here (per call index: "null", "null-insert", "throw", "insert-throw", "inert", "prior").
        private sealed class RecordingPort : ITacticianDeliveryPort<string, object>
        {
            internal readonly List<object> Present = new List<object>();
            internal readonly List<string> Log = new List<string>();
            internal readonly Dictionary<int, string> Inject = new Dictionary<int, string>();
            private int calls;
            public IList<object> Existing() => Present.ToList();
            public object Grant(string recipient)
            {
                var index = calls++;
                Inject.TryGetValue(index, out var mode);
                if (mode == "null") { Log.Add("refuse " + recipient); return null; }
                if (mode == "null-insert") { Present.Add(new object()); Log.Add("refuse " + recipient + " after insertion"); return null; }
                if (mode == "throw") throw new InvalidOperationException("injected");
                if (mode == "prior") return Present[0];
                var grant = new object();
                Present.Add(grant);
                Log.Add("grant " + recipient);
                if (mode == "insert-throw") throw new InvalidOperationException("injected after insertion");
                if (mode == "inert") inert.Add(grant);
                return grant;
            }
            private readonly List<object> inert = new List<object>();
            public bool Valid(string recipient, object grant) => !inert.Contains(grant);
            public void Retire(object grant) { Log.Add("retire " + (Present.IndexOf(grant))); Present.Remove(grant); }
        }

        private static void TacticianDeliveryTransaction()
        {
            var priorA = new object();
            var priorB = new object();
            var port = new RecordingPort();
            port.Present.Add(priorA); port.Present.Add(priorB);
            var done = CavalierTacticianDelivery.Deliver(new[] { "r1", "r2" }, port);
            TestRunner.Equal(TacticianDeliveryOutcome.Delivered, done.Outcome, "a full delivery");
            TestRunner.True(port.Log.SequenceEqual(new[] { "grant r1", "grant r2", "retire 0", "retire 0" }), "every grant is staged before any prior share retires: " + string.Join(";", port.Log));
            TestRunner.True(done.Prior == 2 && done.Staged == 2 && done.Retired == 2 && done.Unwound == 0 && done.FailedAt == -1 && !port.Present.Contains(priorA) && !port.Present.Contains(priorB), "both prior shares replaced: " + done.Describe());

            foreach (var mode in new[] { "null-insert", "throw", "insert-throw", "inert", "prior" })
                for (var at = 0; at < 3; at++)
                {
                    port = new RecordingPort();
                    port.Present.Add(priorA); port.Present.Add(priorB);
                    port.Inject[at] = mode;
                    var failed = CavalierTacticianDelivery.Deliver(new[] { "r1", "r2", "r3" }, port);
                    TestRunner.Equal(TacticianDeliveryOutcome.Failed, failed.Outcome, mode + " at " + at + " fails the cast");
                    TestRunner.True(failed.FailedAt == at && failed.Retired == 0 && failed.Faults.Count == 0, mode + " at " + at + ": no prior share retired: " + failed.Describe());
                    TestRunner.True(port.Present.Count == 2 && ReferenceEquals(port.Present[0], priorA) && ReferenceEquals(port.Present[1], priorB), mode + " at " + at + ": exactly the prior shares remain");
                }

            port = new RecordingPort();
            port.Present.Add(priorA);
            var none = CavalierTacticianDelivery.Deliver(new string[0], port);
            TestRunner.True(none.Outcome == TacticianDeliveryOutcome.NoRecipients && none.Retired == 1 && none.Failure == null && port.Present.Count == 0, "no eligible recipient is a valid cast that replaces the previous share, not a failure: " + none.Describe());
        }

        private static void TacticianNativeRefusalSkipsRecipient()
        {
            var prior = new object();
            for (var at = 0; at < 3; at++)
            {
                var port = new RecordingPort();
                port.Present.Add(prior);
                port.Inject[at] = "null";
                var result = CavalierTacticianDelivery.Deliver(new[] { "r1", "r2", "r3" }, port);
                TestRunner.True(result.Outcome == TacticianDeliveryOutcome.Delivered && result.NativeRefused.SequenceEqual(new[] { at }) && result.Staged == 2 && result.Retired == 1 &&
                    result.Unwound == 0 && result.Failure == null && port.Present.Count == 2 && !port.Present.Contains(prior), "a clean refusal at " + at + " skips only that recipient: " + result.Describe());
            }
            var none = new RecordingPort();
            none.Present.Add(prior);
            for (var at = 0; at < 3; at++) none.Inject[at] = "null";
            var all = CavalierTacticianDelivery.Deliver(new[] { "r1", "r2", "r3" }, none);
            TestRunner.True(all.Outcome == TacticianDeliveryOutcome.NoRecipients && all.NativeRefused.Count == 3 && all.Staged == 0 && all.Retired == 1 && none.Present.Count == 0,
                "every recipient refused natively is NoRecipients and replaces the previous share: " + all.Describe());
        }

        private static void TacticianIndependentEntitlement()
        {
            var kinds = new[] { TacticianIndependentSource.TemporaryFeat, TacticianIndependentSource.FeatureToCompanion, TacticianIndependentSource.FeaturesSharedWithCompanion };
            foreach (var kind in kinds)
            {
                TestRunner.True(CavalierTacticianEntitlement.Entitles(kind, true, false, true, true, true, true, false), kind + " valid");
                TestRunner.True(!CavalierTacticianEntitlement.Entitles(kind, false, false, true, true, true, true, false), kind + " inactive");
                TestRunner.True(!CavalierTacticianEntitlement.Entitles(kind, true, true, true, true, true, true, false), kind + " deactivating");
                TestRunner.True(!CavalierTacticianEntitlement.Entitles(kind, true, false, true, false, true, true, false), kind + " another feat");
                TestRunner.True(!CavalierTacticianEntitlement.Entitles(kind, true, false, true, true, false, true, false), kind + " another target");
                TestRunner.True(!CavalierTacticianEntitlement.Entitles(kind, true, false, true, true, true, true, true), kind + " already holding its own grant");
            }
            TestRunner.True(CavalierTacticianEntitlement.Entitles(TacticianIndependentSource.TemporaryFeat, true, false, false, true, true, false, false) &&
                CavalierTacticianEntitlement.Entitles(TacticianIndependentSource.FeatureToCompanion, true, false, false, true, true, false, false), "AddTemporaryFeat and AddFeatureToCompanion grant on activation (turn-on and the master's feat are not their conditions)");
            TestRunner.True(!CavalierTacticianEntitlement.Entitles(TacticianIndependentSource.FeaturesSharedWithCompanion, true, false, false, true, true, true, false) &&
                !CavalierTacticianEntitlement.Entitles(TacticianIndependentSource.FeaturesSharedWithCompanion, true, false, true, true, true, false, false), "ShareFeaturesWithCompanion grants only while turned on and while the master holds the feat");
        }

        private sealed class ReconcileRecorder : ITacticianReconcilePort<string>
        {
            internal bool Present = true, Held;
            internal readonly List<string> Sources = new List<string>();
            internal readonly List<string> Granted = new List<string>();
            public bool RecipientPresent() => Present;
            public IList<string> Entitled() => Sources;
            public bool HasFeat() => Held;
            public void Grant(string source) { if (source == "throws") throw new InvalidOperationException("grant"); Granted.Add(source); Held = true; }
            public void Fault(string source, Exception error) { Granted.Add("fault:" + source); }
        }

        private static void TacticianReconciliationLoop()
        {
            var port = new ReconcileRecorder();
            port.Sources.AddRange(new[] { "first", "second" });
            TestRunner.True(CavalierTacticianReconciliation.Reconcile(port) == 1 && port.Granted.SequenceEqual(new[] { "first" }), "the first valid source grants; the second skips");
            port = new ReconcileRecorder(); port.Sources.AddRange(new[] { "throws", "second" });
            TestRunner.True(CavalierTacticianReconciliation.Reconcile(port) == 1 && port.Granted.SequenceEqual(new[] { "fault:throws", "second" }), "a failing source grant is reported and the next valid source still grants");
            port = new ReconcileRecorder { Present = false }; port.Sources.Add("first");
            TestRunner.True(CavalierTacticianReconciliation.Reconcile(port) == 0 && port.Granted.Count == 0, "nothing for a recipient no longer present");
            port = new ReconcileRecorder { Held = true }; port.Sources.Add("first");
            TestRunner.True(CavalierTacticianReconciliation.Reconcile(port) == 0, "nothing while the recipient holds the feat");
        }

        private static void OrderRules()
        {
            TestRunner.Equal(6, CavalierProgressionTable.Orders.Distinct().Count(), "six orders");
            TestRunner.True(CavalierProgressionTable.OrderClassSkills(CavalierOrder.Sword).SequenceEqual(new[] { CavalierSkill.KnowledgeWorld, CavalierSkill.LoreReligion }), "Sword skills");
            TestRunner.True(CavalierProgressionTable.OrderClassSkills(CavalierOrder.Lion).SequenceEqual(new[] { CavalierSkill.KnowledgeWorld }), "Lion skills");
            TestRunner.Equal(0, CavalierProgressionTable.OrderClassSkills(CavalierOrder.Cockatrice).Count, "Cockatrice has none");
            TestRunner.True(CavalierProgressionTable.OrderClassSkills(CavalierOrder.Shroud).SequenceEqual(new[] { CavalierSkill.KnowledgeWorld, CavalierSkill.LoreReligion }), "Shroud skills");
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

        private static readonly string[] MightyChargeKeys = { "MightyCharge.Feature", "MightyCharge.TripToggle", "MightyCharge.TripBuff", "MightyCharge.BullRushToggle", "MightyCharge.BullRushBuff", "SupremeCharge.Feature", "TransfixingCharge.Feature", "Archetype.Gendarme" };
        // Each implemented order's own identities, one array per order.
        private static readonly string[] SwordKeys = new[] { "Order.BonusMountedFeatSelection", "Order.Sword.Ability2", "Order.Sword.Ability8", "Order.Sword.Ability15", "Order.Sword.Challenge",
            "Order.Sword.HonorAlignmentSelection", "Order.Sword.HonorSaveSelection", "Order.Sword.KnightsAbility", "Order.Sword.KnightsResource" }
            .Concat(new[] { "LawfulGood", "NeutralGood", "ChaoticGood", "LawfulNeutral", "TrueNeutral", "ChaoticNeutral", "LawfulEvil", "NeutralEvil", "ChaoticEvil", "Fortitude", "Reflex", "Will" }
                .Select(choice => "Order.Sword.Honor." + choice)).ToArray();
        private static readonly string[] LionKeys = { "Order.Lion.Challenge", "Order.Lion.Ability2", "Order.Lion.Call.Ability", "Order.Lion.Call.Buff", "Order.Lion.Ability8", "Order.Lion.King.Ability", "Order.Lion.King.Buff", "Order.Lion.King.Resource", "Order.Lion.Ability15", "Order.Lion.Liege.Toggle", "Order.Lion.Liege.ToggleBuff" };
        private static readonly string[] CockatriceKeys = { "Order.Cockatrice.Ability2", "Order.Cockatrice.Ability8", "Order.Cockatrice.Ability15", "Order.Cockatrice.Challenge", "Order.Cockatrice.DisplayAbility", "Order.Cockatrice.DemoralizedBuff", "Order.Cockatrice.TriumphAbility", "Order.Cockatrice.TriumphResource", "Order.Cockatrice.TriumphBuff" };
        private static readonly string[] ShroudKeys = { "Order.Shroud.Challenge", "Order.Shroud.Ability2", "Order.Shroud.Ability8", "Order.Shroud.Ability15" };
        private static readonly string[] FlameKeys = { "Order.Flame.Challenge", "Order.Flame.ContinueAbility", "Order.Flame.OfferBuff", "Order.Flame.GloriousBuff", "Order.Flame.RushUse", "Order.Flame.DauntingUse", "Order.Flame.BlazeUse", "Order.Flame.RushBuff", "Order.Flame.DauntingToggle", "Order.Flame.DauntingBuff", "Order.Flame.BlazeAbility", "Order.Flame.BlazeBuff", "Order.Flame.Ability2", "Order.Flame.Ability8", "Order.Flame.Ability15" };
        private static readonly string[] PawKeys = { "Order.Paw.Ability2", "Order.Paw.Ability8", "Order.Paw.Ability15", "Order.Paw.Challenge", "Order.Paw.Ward.Ability", "Order.Paw.Ward.Fortitude.Ability", "Order.Paw.Ward.Fortitude.Resource", "Order.Paw.Ward.Fortitude.Buff", "Order.Paw.Ward.Reflex.Ability", "Order.Paw.Ward.Reflex.Resource", "Order.Paw.Ward.Reflex.Buff", "Order.Paw.Ward.Will.Ability", "Order.Paw.Ward.Will.Resource", "Order.Paw.Ward.Will.Buff", "Order.Paw.Ward.Toggle", "Order.Paw.Ward.ToggleBuff" };
        private static readonly string[][] OrderKeys = { SwordKeys, LionKeys, CockatriceKeys, ShroudKeys, FlameKeys, PawKeys };
        private static int Position(string key) => Array.FindIndex(CavalierBlueprintIds.All, identity => identity.Key == key);

        private static void IdentitiesAreDerivedAndUnique()
        {
            foreach (var identity in CavalierBlueprintIds.All)
                TestRunner.Equal(CavalierBlueprintIds.Derive(identity.Key), identity.Guid, "derived identity of " + identity.Key);
            TestRunner.Equal(CavalierBlueprintIds.All.Length, CavalierBlueprintIds.All.Select(i => i.Guid).Distinct().Count(), "unique GUIDs");
            TestRunner.Equal(CavalierBlueprintIds.All.Length, CavalierBlueprintIds.All.Select(i => i.Key).Distinct().Count(), "unique keys");
            var active = CavalierBlueprintIds.Active.Select(i => i.Key).ToArray();
            TestRunner.True(active.SequenceEqual(new[] { "Class", "Progression", "Proficiencies", "OrderSelection", "Order.Sword", "Order.Lion", "Order.Cockatrice", "Order.Shroud", "Order.Paw", "Order.Flame", "FavoredClass.Progression", "FavoredClass.Selection", "Bond.Feature", "Bond.PawSelection", "Bond.Continue", "Bond.ContinueDog", "Bond.Progression", "Bond.Selection", "Bond.Horse", "Bond.RidingDog", "Bond.Bear", "Bond.Boar", "Bond.Mammoth", "Bond.Dog", "Bond.Wolf", "Bond.Elk", "Bond.Smilodon", "Bond.Leopard", "Bond.MonitorLizard", "Challenge.Feature", "Challenge.Ability", "Challenge.Resource", "Challenge.Buff", "DemandingChallenge.Feature", "Charge.Feature", "Tactician.Feature", "Tactician.Selection", "Tactician.Ability", "Tactician.Resource", "GreaterTactician.Feature", "MasterTactician.Feature", "Tactician.SwiftAbility", "Tactician.Outflank.Standard", "Tactician.Outflank.Swift", "Tactician.Outflank.Buff", "Tactician.TandemTrip.Standard", "Tactician.TandemTrip.Swift", "Tactician.TandemTrip.Buff", "Tactician.CoordinatedDefense.Standard", "Tactician.CoordinatedDefense.Swift", "Tactician.CoordinatedDefense.Buff", "Tactician.ShieldedCaster.Standard", "Tactician.ShieldedCaster.Swift", "Tactician.ShieldedCaster.Buff", "Tactician.CoordinatedManeuvers.Standard", "Tactician.CoordinatedManeuvers.Swift", "Tactician.CoordinatedManeuvers.Buff", "Tactician.ShakeItOff.Standard", "Tactician.ShakeItOff.Swift", "Tactician.ShakeItOff.Buff", "Tactician.SiezeTheMoment.Standard", "Tactician.SiezeTheMoment.Swift", "Tactician.SiezeTheMoment.Buff", "Tactician.PreciseStrike.Standard", "Tactician.PreciseStrike.Swift", "Tactician.PreciseStrike.Buff", "Tactician.ShieldWall.Standard", "Tactician.ShieldWall.Swift", "Tactician.ShieldWall.Buff", "Tactician.BackToBack.Standard", "Tactician.BackToBack.Swift", "Tactician.BackToBack.Buff", "Tactician.AlliedSpellcaster.Standard", "Tactician.AlliedSpellcaster.Swift", "Tactician.AlliedSpellcaster.Buff", "Banner.Feature", "GreaterBanner.Feature", "Banner.AuraBuff", "Banner.Area", "Banner.EffectBuff", "Gendarme.CombatSelection" }.Concat(MightyChargeKeys).Concat(OrderKeys.SelectMany(keys => keys)).OrderBy(Position)), "active set: " + string.Join(",", active));
            TestRunner.True(active.Contains("Archetype.Gendarme") && active.Contains("TransfixingCharge.Feature") && active.Contains("Gendarme.CombatSelection") && !CavalierBlueprintIds.Reserved.Any(i => i.Key == "Charge.Feature") && !CavalierBlueprintIds.Reserved.Any(i => i.Key.StartsWith("Challenge.", StringComparison.Ordinal)) &&
                CavalierBlueprintIds.Reserved.Count(i => i.Key.StartsWith("Order.", StringComparison.Ordinal) && i.Key.Contains(".Ability")) == 18 - 3 * OrderKeys.Count(keys => keys.Any(key => key.Contains(".Ability"))), "later grants reserved");
            TestRunner.True(new[] { "Tactician.VolleyFire.Standard", "Tactician.VolleyFire.Swift", "Tactician.VolleyFire.Buff" }.All(key => CavalierBlueprintIds.Reserved.Count(i => i.Key == key) == 1 && !active.Contains(key)) &&
                CavalierBlueprintIds.Reserved.Count(i => i.Key.StartsWith("Tactician.", StringComparison.Ordinal)) == 3, "the retired Volley Fire share identities stay listed, reserved and never reused");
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

        // The review's table, written out here: choice, donor feature, pet unit, granting feature, then for the game alone and beside Call of
        // the Wild: size at first, growth rank, size then, and when a Small and a Medium rider can ride.
        private static readonly string[][] Companions =
        {
            new[] { "Horse", null, "4016c7db400ab721ff125aef9e65e202", "b9cfcda10883b8e6a33f85f7ba829127", "L4L now now", "L4L now now" },
            new[] { "RidingDog", null, "b7a14f25d3c94e0d8e6f1a2c5d90e431", "ddc68d9a8dd9645929f41037a8efdb9d", "M4M now never", "M4M now never" },
            new[] { "Bear", "f6f1cdcc404f10c4493dc1e51208fd6f", "a207eff7953731b44acf1a3fa4354c2d", "9f772604f5d5fc5ac5bd052b28afaadb", "M7L now 7", "M7L now 7" },
            new[] { "Boar", "afb817d80b843cc4fa7b12289e6ebe3d", "3eb6ad60c8b9fe34fafa32e1f429ff5b", "17e365de9078c473392d059f50a0baa2", "M7L now 7", "S4M 4 effect4" },
            new[] { "Mammoth", "6adc3aab7cde56b40aa189a797254271", "e7aa96d15a45238438ae4cfb476f6bb9", "f9de2a269c46d5f29903dc6149ac7c2d", "M7L never 7", "M7L never 7" },
            new[] { "Dog", "f894e003d31461f48a02f5caec4e3359", "918939943bf32ba4a95470ea696c2ba5", "b094085febe29674a35cfcbe383cda93", "M7L now 7", "S4M 4 effect4" },
            new[] { "Wolf", "67a9dc42b15d0954ca4689b13e8dedea", "eab864d9ca3415644a792792fd81bf87", "0c3c515e4886f2d570d2586595f5e702", "M7L now 7", "M7L now 7" },
            new[] { "Elk", "aa92fea676be33d4dafd176d699d7996", "8e43d402ca1a2ad44ac9d2c9fe99f32c", "9e37cc7b3780d082d251f28f5aa6e6fe", "M7L now 7", "M7L now 7" },
            new[] { "Smilodon", "126712ef923ab204983d6f107629c895", "8a6986e17799d7d4b90f0c158b31c5b9", "3fb4702cf3c22f2284c87c2a00cb171c", "M7L now 7", "M7L now 7" },
            new[] { "Leopard", "2ee2ba60850dd064e8b98bf5c2c946ba", "54cf380dee486ff42b803174d1b9da1b", "d79b344b21cc4ad545ec6ded6a3f290b", "S4M 4 noway", "S4M 4 effect4" },
            new[] { "MonitorLizard", "ece6bde3dfc76ba4791376428e70621a", "57381165c3f4b4740a872e54f62c3a14", "ac3ac1ec160a7f74b9e647e541d2a345", "M7L now 7", "M7M now effect1" }
        };

        private static string Rides(CavalierMount mount, CavalierMountSizes sizes, int rider)
        {
            var time = CavalierMounts.Riding(mount, sizes, rider, out var rank);
            return time == CavalierRidingTime.Never ? "never" : time == CavalierRidingTime.AtOnce ? "now" : time == CavalierRidingTime.AtRank ? rank.ToString() : time == CavalierRidingTime.UnderEffect ? "effect" + rank : "noway";
        }

        private static void BondChoices()
        {
            TestRunner.True(CavalierMounts.All.Select(mount => mount.Key).SequenceEqual(Companions.Select(row => row[0])), "exactly the eleven animals, the Horse first");
            TestRunner.True(new Func<CavalierMount, string>[] { mount => mount.Key, mount => mount.Name, mount => mount.UnitGuid, mount => mount.DonorGuid ?? mount.Key }.All(part => CavalierMounts.All.Select(part).Distinct().Count() == 11), "eleven different animals");
            const string letters = "---SML";
            foreach (var row in Companions)
            {
                var mount = CavalierMounts.ByKey(row[0]);
                TestRunner.True(mount.DonorGuid == row[1] && mount.UnitGuid == row[2] && CavalierBlueprintIds.Guid(mount.IdentityKey) == row[3] && mount.Stock == (row[1] != null), row[0] + " identities");
                foreach (var beside in new[] { false, true })
                {
                    var sizes = CavalierMounts.Expected(mount, beside);
                    TestRunner.Equal(row[beside ? 5 : 4], "" + letters[sizes.First] + sizes.GrowthRank + letters[sizes.Grown] + " " + Rides(mount, sizes, 3) + " " + Rides(mount, sizes, 4), row[0] + (beside ? " beside Call of the Wild" : " in the game alone"));
                    var text = CavalierMounts.Description(mount, sizes);
                    TestRunner.True(text.Contains("can never ride it") == (row[beside ? 5 : 4].Contains("never")) && text.Contains("companion rank " + sizes.GrowthRank) == sizes.Grows && !text.Contains("cavalier level"), row[0] + " text: " + text);
                }
                // The catalog's word on seats is the rider profiles' own.
                TestRunner.Equal(MountedRiderProfileCatalog.Small.Any(profile => profile.Body.MountBlueprintGuid == mount.UnitGuid), mount.SmallSeat, row[0] + " Small seat");
                var companion = StockCompanionMounts.ByUnit(mount.UnitGuid);
                if (companion != null) TestRunner.True(companion.CarriesSmallRiders == mount.SmallSeat && mount.MediumSeat && companion.DisplayName == mount.Name, row[0] + " is the supported companion");
            }
            TestRunner.True(StockCompanionMounts.All.Where(mount => mount.UnitBlueprintGuid != StockCompanionMounts.EkundayoWolfBlueprintGuid).All(mount => CavalierMounts.All.Any(choice => choice.UnitGuid == mount.UnitBlueprintGuid)) &&
                CavalierMounts.All.All(choice => choice.UnitGuid != StockCompanionMounts.EkundayoWolfBlueprintGuid), "every supported companion but Ekundayo's own wolf");
            TestRunner.True(CavalierMounts.ByKey("Centipede") == null && CavalierMounts.ByKey("dog") == null && CavalierMounts.ByKey(null) == null, "an unknown name is no animal");
            var leopard = CavalierMounts.ByKey("Leopard"); var alone = CavalierMounts.Expected(leopard, false); var cotw = CavalierMounts.Expected(leopard, true);
            TestRunner.True(alone.UnderEffect(1) == 4 && alone.UnderEffect(4) == 4 && cotw.UnderEffect(1) == 4 && cotw.UnderEffect(4) == 5, "a growth spell and the Leopard's own growth add up only beside Call of the Wild");
            TestRunner.True(CavalierMounts.Description(leopard, alone).Contains("An ordinary growth spell is not enough to make it Large") && CavalierMounts.Description(leopard, cotw).Contains("makes it Large, from companion rank 4"), "and its text says so");
            TestRunner.True(CavalierMounts.Description(CavalierMounts.ByKey("Dog"), CavalierMounts.Expected(CavalierMounts.ByKey("Dog"), false)).Contains("not the riding dog"), "the two dogs are told apart");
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
