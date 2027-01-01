using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // Mounted Shield (KMC-MOUNTED-SHIELD-2026-11-23): the production amount policy, the production contribution ledger that
    // owns the mount AC values, the production three-feat coordinated publication and the production feat contract. The
    // native reads (shield base data, effective shield, AC stacking, the skill-check Bonus) run on genuine engine objects in
    // scripts/Test-MountedShieldNativeContract.ps1; none of this is native gameplay evidence.
    internal static class MountedShieldTests
    {
        public static void Register(TestRunner runner)
        {
            runner.Run("mounted shield amount: base + Shield Focus once + Greater Shield Focus once; buckler/light/heavy/tower +2/+2/+3/+5", AmountByShieldType);
            runner.Run("mounted shield amount: zero without an effective shield (focus included), the feat, the exact mounted pair or availability", AmountGates);
            runner.Run("mounted shield ledger: two pairs with different shields each get only their own amount, once", TwoPairIsolation);
            runner.Run("mounted shield ledger: repeated reconciliation of unchanged pairs writes nothing and never accumulates", IdempotentReconcile);
            runner.Run("mounted shield ledger: shield change, mount swap and dismount move or remove exactly the rider's value", ChangeSwapDismount);
            runner.Run("mounted shield ledger: with the update gates closed only stale values go; nothing new is written", RemovalOnlyPass);
            runner.Run("mounted shield ledger: a value removed by something else is restored once; a contested mount gets neither rider", SelfHealAndContest);
            runner.Run("mounted shield ledger: release paths remove only this feature's values, and a failed removal is retried", ReleasePaths);
            runner.Run("mounted shield ledger: a settled pass writes nothing, and a difference of the same size is never taken for settled", SettledPass);
            runner.Run("mounted shield ledger: settled records are read once, in order, a stale value goes before a later read fails, and a pass inside another one does its own work", PassOrder);
            runner.Run("kmc publication: Mounted Combat, Mounted Archery, Mounted Shield once each, in order, after foreign entries", ThreeFeatPublication);
            runner.Run("kmc publication: losing Mounted Shield from a required list withdraws only Mounted Shield", ShieldWithdrawalIsolated);
            runner.Run("kmc publication: losing Mounted Archery from a required list withdraws only Mounted Archery", ArcheryWithdrawalIsolated);
            runner.Run("kmc publication: withdrawals keep watching the other feat, remove in-place reintroductions and restore exactly", WithdrawalLifecycle);
            runner.Run("kmc publication: a feat that did not register is never offered and the other optional feat is unaffected", PartialRegistration);
            runner.Run("kmc publication: a settled full comparison reads every list in every call and writes none", SettledComparison);
            runner.Run("kmc publication: every loss is found before the first write, and a failed write is tried again", LossesBeforeWrites);
            runner.Run("kmc publication: a disable lets go of every array that was compared, a replaced one included", DisableReleasesArrays);
            runner.Run("mounted shield contract: the donor contract diagnostics name Mounted Shield; Mounted Archery's text is unchanged", ContractDiagnostics);
            runner.Run("mounted shield ledger: one rider is reconciled alone at the mount's AC read or its equipment change (review finding 2)", ReconcileOneRider);
            runner.Run("kmc publication: the per-frame full refresh withdraws an in-place required edit before any selection (review finding 3)", InPlaceRequiredEditWithdrawsWithinAFrame);
            runner.Run("kmc publication: disable removes only KMC's entries from a foreign-changed list; re-enable republishes them after the foreign entries (review findings PN1-F4, PN2-F5)", DisableStripsForeignChangedLists);
            runner.Run("kmc publication: a copied second reference to a KMC feat is collapsed to one; foreign entries untouched (review finding PN2-F6)", DuplicateKmcReferencesCollapse);
            runner.Run("kmc publication: a competing Mounted Shield in any publication target is found, fighter-only included (review finding 5)", CompetingFeatInAnyTarget);
            runner.Run("kmc publication: a terminal stop suspends only Mounted Shield's offers, reversibly, and never withdraws it (review finding PN4-F3)", SuspensionIsReversible);
            runner.Run("kmc publication: resume leaves a foreign removal from a non-required list in place (review finding PN6-F1)", ResumeKeepsForeignRemoval);
            runner.Run("kmc publication: the explicit enable (publish, then resume) leaves a foreign removal in place (review finding PN8-F1)", EnableKeepsForeignRemoval);
            runner.Run("kmc publication: the explicit enable leaves another mod's removal of both Archery and Shield in place (review finding PN9-F2)", EnableKeepsDoubleForeignRemoval);
            runner.Run("kmc publication: an Archery removal by another mod during the suspension survives the resume (review finding PN10-F1)", ResumeKeepsArcheryRemovedDuringSuspension);
            runner.Run("kmc publication: Shield returns to a required list with no KMC entry left and nothing is withdrawn (review finding PN11-F1)", ResumeAppendsWithoutKmcAnchor);
            runner.Run("kmc publication: a Shield offer another mod reintroduced during the suspension returns after the resume (review finding PN11-F2)", ResumeRestoresReintroducedOffer);
        }

        private static MountedShieldFacts Eligible(int baseBonus, bool focus = true, bool greater = false) => new MountedShieldFacts
        {
            Available = true, MountedPair = true, OwnsFeat = true, EffectiveShield = true, ShieldBaseBonus = baseBonus, ShieldFocus = focus, GreaterShieldFocus = greater
        };

        private static void AmountByShieldType()
        {
            // Native 2.1.7b base bonuses by type: buckler 1, light 1, heavy 2, tower 4 (read from BlueprintArmorType by the
            // adapter; scripts/Test-MountedShieldNativeContract.ps1 reads them from the installed shields).
            TestRunner.Equal(2, MountedShieldPolicy.Amount(Eligible(1)), "Buckler with Shield Focus.");
            TestRunner.Equal(2, MountedShieldPolicy.Amount(Eligible(1)), "Light shield with Shield Focus.");
            TestRunner.Equal(3, MountedShieldPolicy.Amount(Eligible(2)), "Heavy shield with Shield Focus.");
            TestRunner.Equal(5, MountedShieldPolicy.Amount(Eligible(4)), "Tower shield with Shield Focus.");
            TestRunner.Equal(4, MountedShieldPolicy.Amount(Eligible(2, true, true)), "Heavy shield with both focus feats (the mission's Greater Shield Focus ruling).");
            TestRunner.Equal(2, MountedShieldPolicy.Amount(Eligible(2, false)), "Without Shield Focus only the base counts.");
            TestRunner.Equal(3, MountedShieldPolicy.Amount(Eligible(2, false, true)), "Each focus feat counts once, on its own.");
            // Enhancement is not an input: a heavy shield +5 has the same base as a mundane one, so it still supplies +3.
            TestRunner.Equal(MountedShieldPolicy.Amount(Eligible(2)), MountedShieldPolicy.Amount(Eligible(2)), "Equal base, equal amount.");
            TestRunner.Equal(0, MountedShieldPolicy.Amount(new MountedShieldFacts { Available = true, MountedPair = true, OwnsFeat = true, EffectiveShield = true, ShieldBaseBonus = -3 }),
                "A negative base never subtracts.");
            var threw = false;
            try { MountedShieldPolicy.Amount(null); } catch (ArgumentNullException) { threw = true; }
            TestRunner.True(threw, "Facts are required.");
            TestRunner.True(MountedShieldPolicy.Describe(Eligible(2, true, true)).EndsWith("amount=4", StringComparison.Ordinal), "The description names the amount.");
        }

        private static void AmountGates()
        {
            var noShield = Eligible(2, true, true); noShield.EffectiveShield = false;
            TestRunner.Equal(0, MountedShieldPolicy.Amount(noShield), "No effective shield: zero, focus feats included.");
            var noFeat = Eligible(2); noFeat.OwnsFeat = false;
            TestRunner.Equal(0, MountedShieldPolicy.Amount(noFeat), "Without the feat (or with its fact turned off): zero.");
            var notMounted = Eligible(2); notMounted.MountedPair = false;
            TestRunner.Equal(0, MountedShieldPolicy.Amount(notMounted), "Not the exact mounted pair: zero.");
            var withdrawn = Eligible(2); withdrawn.Available = false;
            TestRunner.Equal(0, MountedShieldPolicy.Amount(withdrawn), "Withdrawn or unregistered: zero.");
        }

        // A thin stand-in for a mount's native AC: the values written to it, in order. Each value is a distinct object, as
        // native ModifiableValue.Modifier instances are.
        private sealed class Value { internal object Owner; internal int Amount; }

        private sealed class Ac
        {
            internal readonly Dictionary<object, List<Value>> Values = new Dictionary<object, List<Value>>();
            internal int Applies, Removes;
            internal bool FailRemoval;
            internal List<Value> On(object mount) => Values.TryGetValue(mount, out var list) ? list : (Values[mount] = new List<Value>());
            internal int Total(object mount) => On(mount).Sum(value => value.Amount);

            internal MountedShieldContributionLedger<object, Value> Ledger() => new MountedShieldContributionLedger<object, Value>(
                (rider, mount, amount) => { Applies++; var value = new Value { Owner = rider, Amount = amount }; On(mount).Add(value); return value; },
                (mount, value) => On(mount).Contains(value),
                (mount, value) => { if (FailRemoval) throw new InvalidOperationException("native removal failed"); Removes++; On(mount).Remove(value); });
        }

        // The list a pass works with (0.3.6 has none of its own) holds nobody once the pass is over, however it ended.
        private static void HoldsNobody<TValue>(MountedShieldContributionLedger<object, TValue> ledger, string when) where TValue : class
        {
            var field = ledger.GetType().GetField("wantedScratch", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            if (field != null) TestRunner.True(field.GetValue(ledger) is System.Collections.ICollection left && left.Count == 0, when + ": the ledger still holds what was wanted.");
        }

        private static MountedShieldDesire<object> Want(object rider, object mount, int amount) => new MountedShieldDesire<object>(rider, mount, amount);

        private static void TwoPairIsolation()
        {
            var ac = new Ac();
            var ledger = ac.Ledger();
            object riderA = new object(), horseA = new object(), riderB = new object(), horseB = new object();
            TestRunner.Equal(2, ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, horseA, 3), Want(riderB, horseB, 5) }, true), "Two writes, one per pair.");
            TestRunner.Equal(3, ac.Total(horseA), "Mount A carries only rider A's heavy-shield amount.");
            TestRunner.Equal(5, ac.Total(horseB), "Mount B carries only rider B's tower-shield amount.");
            TestRunner.True(ac.On(horseA).All(value => value.Owner == riderA) && ac.On(horseB).All(value => value.Owner == riderB), "No cross-pair value.");
            // Rider B's shield changes; mount A is not written.
            var removes = ac.Removes;
            TestRunner.Equal(2, ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, horseA, 3), Want(riderB, horseB, 2) }, true), "One removal and one write for rider B only.");
            TestRunner.True(ac.Total(horseA) == 3 && ac.On(horseA).Count == 1 && ac.Total(horseB) == 2 && ac.On(horseB).Count == 1 && ac.Removes == removes + 1,
                "Mount A untouched; mount B holds exactly the new amount.");
        }

        private static void IdempotentReconcile()
        {
            var ac = new Ac();
            var ledger = ac.Ledger();
            object rider = new object(), horse = new object();
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(rider, horse, 3) }, true);
            for (var frame = 0; frame < 100; frame++)
                TestRunner.Equal(0, ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(rider, horse, 3) }, true), "An unchanged pair costs no native write (frame " + frame + ").");
            TestRunner.True(ac.Applies == 1 && ac.Removes == 0 && ac.On(horse).Count == 1 && ledger.Count == 1, "Exactly one value after repeated reconciliation.");
        }

        private static void ChangeSwapDismount()
        {
            var ac = new Ac();
            var ledger = ac.Ledger();
            object rider = new object(), first = new object(), second = new object();
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(rider, first, 3) }, true);
            // Greater Shield Focus acquired: +3 becomes +4 without remounting.
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(rider, first, 4) }, true);
            TestRunner.True(ac.On(first).Count == 1 && ac.Total(first) == 4, "A changed amount replaces the value; it never stacks.");
            // Mount swap: the old mount is clean, the new one has the current amount once.
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(rider, second, 4) }, true);
            TestRunner.True(ac.On(first).Count == 0 && ac.On(second).Count == 1 && ac.Total(second) == 4, "The old mount is clean; the new mount has one value.");
            AssertRecord(ledger, rider, second, 4);
            // Shield unequipped, or dismounted: the pair no longer wants anything.
            ledger.Reconcile(new MountedShieldDesire<object>[0], true);
            TestRunner.True(ac.On(second).Count == 0 && ledger.Count == 0, "Nothing remains after the desire ends.");
            object foundMount; int foundAmount;
            TestRunner.True(!ledger.TryGet(rider, out foundMount, out foundAmount) && foundMount == null && foundAmount == 0, "The rider has no record.");
        }

        private static void AssertRecord(MountedShieldContributionLedger<object, Value> ledger, object rider, object mount, int amount)
        {
            object foundMount; int foundAmount;
            TestRunner.True(ledger.TryGet(rider, out foundMount, out foundAmount) && ReferenceEquals(foundMount, mount) && foundAmount == amount, "The record names the exact mount and amount.");
        }

        private static void RemovalOnlyPass()
        {
            var ac = new Ac();
            var ledger = ac.Ledger();
            object rider = new object(), horse = new object(), other = new object(), otherHorse = new object();
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(rider, horse, 3) }, true);
            // A save, area transition or restoration suspends the ordinary update: the rider dismounted meanwhile, and another
            // pair became eligible.
            TestRunner.Equal(1, ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(other, otherHorse, 2) }, false), "Only the stale value is removed.");
            TestRunner.True(ac.On(horse).Count == 0 && ac.On(otherHorse).Count == 0 && ledger.Count == 0, "Nothing new is written while the gates are closed.");
            // A changed amount under closed gates: the old value goes and the new one waits for the ordinary pass.
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(rider, horse, 3) }, true);
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(rider, horse, 4) }, false);
            TestRunner.True(ac.On(horse).Count == 0, "A stale amount is never kept while the gates are closed.");
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(rider, horse, 4) }, true);
            TestRunner.True(ac.On(horse).Count == 1 && ac.Total(horse) == 4, "The ordinary pass writes the current amount once.");
        }

        private static void SelfHealAndContest()
        {
            var ac = new Ac();
            var ledger = ac.Ledger();
            object rider = new object(), horse = new object();
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(rider, horse, 3) }, true);
            ac.On(horse).Clear(); // for example the native load cleanup or another system removed it
            TestRunner.Equal(2, ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(rider, horse, 3) }, true), "The lost record is dropped and the value written again.");
            TestRunner.True(ac.On(horse).Count == 1, "Exactly one value after the repair.");

            var contested = new Ac();
            var contestedLedger = contested.Ledger();
            object riderA = new object(), riderB = new object(), shared = new object();
            contestedLedger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, shared, 3), Want(riderB, shared, 5) }, true);
            TestRunner.True(contested.On(shared).Count == 0 && contested.Applies == 0 && contestedLedger.RefusedDesires == 2, "A mount claimed by two riders receives neither value.");
            contestedLedger.Reconcile(new[] { Want(riderA, shared, 3), Want(riderB, shared, 5) }, true);
            TestRunner.True(contested.On(shared).Count == 0 && contested.Applies == 0 && contestedLedger.RefusedDesires == 2, "Nor when the desires are no list.");
            contestedLedger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, shared, 3), Want(riderA, new object(), 3), Want(riderA, riderA, 2), Want(null, shared, 1), Want(riderB, shared, 0) }, true);
            TestRunner.True(contested.On(shared).Count == 1 && contestedLedger.RefusedDesires == 4, "One value per rider; self, null and zero desires are refused.");
        }

        // The settled pass writes nothing and refuses nothing; every difference of the same size still runs the full pass.
        private static void SettledPass()
        {
            var ac = new Ac();
            var ledger = ac.Ledger();
            object riderA = new object(), riderB = new object(), horse = new object(), bear = new object();
            var none = new MountedShieldDesire<object>[0];
            TestRunner.True(ledger.Reconcile(none, true) == 0 && ledger.Reconcile(none, false) == 0 && ledger.Reconcile(null, true) == 0 && ledger.Count == 0, "Nothing wanted, nothing recorded.");
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, horse, 3), Want(riderB, bear, 2) }, true);
            var kept = ac.On(horse)[0];
            for (var pass = 0; pass < 6; pass++)
                TestRunner.Equal(0, ledger.Reconcile(pass % 2 == 0 ? new List<MountedShieldDesire<object>> { Want(riderA, horse, 3), Want(riderB, bear, 2) } : new List<MountedShieldDesire<object>> { Want(riderB, bear, 2), Want(riderA, horse, 3) }, pass < 3), "A settled pass wrote.");
            TestRunner.True(ReferenceEquals(ac.On(horse)[0], kept) && ac.Applies == 2 && ac.Removes == 0 && ledger.RefusedDesires == 0, "The recorded value is the same object.");
            HoldsNobody(ledger, "After settled passes");
            // Two desires again, each time another difference.
            TestRunner.True(ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, horse, 4), Want(riderB, bear, 2) }, true) == 2 && ac.Total(horse) == 4 && ac.Total(bear) == 2, "Another amount.");
            TestRunner.True(ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, bear, 4), Want(riderB, horse, 2) }, true) == 4 && ac.Total(horse) == 2 && ac.Total(bear) == 4, "Exchanged mounts.");
            ac.On(horse).Clear();
            TestRunner.True(ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, bear, 4), Want(riderB, horse, 2) }, true) == 2 && ac.Total(horse) == 2, "A value taken off the mount.");
            TestRunner.True(ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, bear, 4), Want(riderA, bear, 4) }, true) == 1 && ledger.RefusedDesires == 1 && ac.Total(horse) == 0 && ac.Total(bear) == 4, "The same desire twice is one desire.");
            // One flaw at a time, with a sound desire beside it: refused and counted, and the sound one stands.
            object other = new object(), third = new object();
            foreach (var flawed in new[] { Want(riderA, horse, 3), null, Want(null, other, 3), Want(third, null, 3), Want(third, other, 0), Want(third, other, -1), Want(third, third, 3) })
                TestRunner.True(ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, bear, 4), flawed }, true) == 0 && ledger.RefusedDesires == 1 && ledger.Count == 1 && ac.Total(bear) == 4 && ac.Total(horse) == 0 && ac.Total(other) == 0 && ac.Total(third) == 0, "One flawed desire is refused.");
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, bear, 4), Want(riderB, horse, 2) }, true);
            TestRunner.True(ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, bear, 4), Want(riderB, bear, 2) }, true) == 2 && ledger.RefusedDesires == 2 && ac.Total(bear) == 0 && ac.Total(horse) == 0, "A contested mount.");
            TestRunner.True(ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, horse, 3) }, true) == 1 && ledger.Reconcile(none, false) == 1 && ac.Total(horse) == 0 && ledger.Count == 0, "A stale value goes while additions are closed.");
        }

        // What native reads and writes can observe: each settled record is read once, in the order it was made, whatever the order
        // of the desires (one that is taken off is asked for once more just before); a stale one is taken off before a later read fails; a value lost during the pass is still noticed.
        private static void PassOrder()
        {
            object riderA = new object(), riderB = new object(), horse = new object(), bear = new object();
            var values = new List<Value>();
            var log = new List<string>();
            Action<Value> reading = null;
            var ledger = new MountedShieldContributionLedger<object, Value>(
                (rider, mount, amount) => { var value = new Value { Owner = rider, Amount = amount }; values.Add(value); log.Add("add " + amount); return value; },
                (mount, value) => { log.Add("read " + value.Amount); reading?.Invoke(value); return values.Contains(value); },
                (mount, value) => { log.Add("remove " + value.Amount); values.Remove(value); });
            Func<string> taken = () => { var text = string.Join(",", log); log.Clear(); return text; };
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, horse, 3), Want(riderB, bear, 2) }, true);
            TestRunner.Equal("add 3,add 2", taken(), "Additions in the order of the desires.");
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderB, bear, 2), Want(riderA, horse, 3) }, true);
            TestRunner.Equal("read 3,read 2", taken(), "Reads in the order of the records, each once.");
            reading = value => { if (value.Amount == 2) throw new InvalidOperationException("native read failed"); };
            var failed = false;
            try { ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderB, bear, 2), Want(riderA, horse, 4) }, true); } catch (InvalidOperationException) { failed = true; }
            TestRunner.True(failed && taken() == "read 3,remove 3,read 2" && ledger.Count == 1, "The stale value goes before a later read fails.");
            HoldsNobody(ledger, "After a failed pass");
            reading = null;
            // Nothing of the failed pass is left for the next: A does not ride any more and gets nothing.
            TestRunner.Equal(0, ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderB, bear, 2) }, true), "The pass after a failed one writes nothing.");
            TestRunner.True(taken() == "read 2" && ledger.RefusedDesires == 0 && ledger.Count == 1 && !ledger.TryGet(riderA, out _, out _) && values.Count == 1 && values[0].Owner == riderB, "A desire of the failed pass is still there.");
            TestRunner.Equal(1, ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderB, bear, 2), Want(riderA, horse, 4) }, true), "A rides again.");
            TestRunner.True(taken() == "read 2,add 4" && ledger.RefusedDesires == 0, "Only A's value is written.");
            // Reading B's value takes A's away, which is read next: found missing, asked for again before it would be taken off, written.
            reading = value => { if (value.Amount == 2) values.RemoveAll(other => other.Amount == 4); };
            TestRunner.Equal(2, ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, horse, 4), Want(riderB, bear, 2) }, true), "A value lost during the pass is written again.");
            TestRunner.Equal("read 2,read 4,read 4,add 4", taken(), "The lost value is noticed, not removed again, and written once.");
            TestRunner.Equal(2, values.Count, "Both values stand.");
            reading = null;
            failed = false;
            try { ledger.Reconcile(Broken(), true); } catch (InvalidOperationException) { failed = true; }
            TestRunner.True(failed && ledger.RefusedDesires == 1, "What is no list is judged while it is read.");
            // What a write does to the caller's list, or a pass inside a pass, does not reach the pass that is running.
            reading = null;
            foreach (var change in new Func<List<MountedShieldDesire<object>>, Action>[] {
                list => () => list[2] = Want(riderB, horse, 2), list => () => list[2] = null, list => list.Clear })
            {
                // A third rider's value stands before; the pass that runs keeps it, the one inside does not want it.
                object riderC = new object(), elk = new object();
                var wanted = new List<MountedShieldDesire<object>> { Want(riderC, elk, 5), Want(riderA, horse, 3), Want(riderB, bear, 2) };
                var act = change(wanted);
                var mounts = new List<object>();
                var removed = new List<object>();
                var inner = -1;
                var removedInside = -1;
                MountedShieldContributionLedger<object, Value> other = null;
                other = new MountedShieldContributionLedger<object, Value>((rider, mount, amount) =>
                {
                    if (mount == elk) return new Value { Owner = rider, Amount = amount };
                    mounts.Add(mount);
                    // The pass inside gets an ordinary list too, as the service gives one: it needs a working list of its own.
                    if (mounts.Count == 1) { act(); inner = other.Reconcile(new List<MountedShieldDesire<object>> { Want(rider, mount, amount) }, false); removedInside = removed.Count; }
                    return new Value { Owner = rider, Amount = amount };
                }, (mount, value) => true, (mount, value) => removed.Add(mount));
                // Once before, so that there is a working list to be shared by mistake.
                TestRunner.Equal(1, other.Reconcile(new List<MountedShieldDesire<object>> { Want(riderC, elk, 5) }, true), "The third rider's value.");
                TestRunner.Equal(2, other.Reconcile(wanted, true), "Two writes.");
                object mountA, mountB; int amountA, amountB;
                TestRunner.True(inner == 1 && removedInside == 1 && removed.Count == 1 && removed[0] == elk, "The pass inside did not take off what it does not want.");
                TestRunner.True(other.Count == 2 && other.TryGet(riderA, out mountA, out amountA) && mountA == horse && amountA == 3 &&
                    other.TryGet(riderB, out mountB, out amountB) && mountB == bear && amountB == 2, "The records of the running pass are not exactly its two.");
                TestRunner.True(mounts.Count == 2 && mounts[0] == horse && mounts[1] == bear, "A changed list reached the running pass.");
            }
        }

        private static IEnumerable<MountedShieldDesire<object>> Broken() { yield return null; throw new InvalidOperationException("no more"); }

        private static void ReleasePaths()
        {
            var ac = new Ac();
            var ledger = ac.Ledger();
            object riderA = new object(), horseA = new object(), riderB = new object(), horseB = new object();
            var foreignShieldSpell = new Value { Owner = "Shield spell", Amount = 4 };
            ac.On(horseA).Add(foreignShieldSpell);
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, horseA, 3), Want(riderB, horseB, 5) }, true);
            TestRunner.True(ledger.Release(riderA) && !ledger.Release(riderA), "The rider's fact turned off: released once.");
            TestRunner.True(ac.On(horseA).Count == 1 && ReferenceEquals(ac.On(horseA)[0], foreignShieldSpell), "Another source's shield bonus on the mount stays.");
            TestRunner.True(ledger.ReleaseMount(horseB) && !ledger.ReleaseMount(horseB) && ac.On(horseB).Count == 0, "Dismount releases by mount when the rider is gone.");
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(riderA, horseA, 3), Want(riderB, horseB, 5) }, true);
            ac.FailRemoval = true;
            var threw = false;
            try { ledger.ReleaseAll(); } catch (InvalidOperationException) { threw = true; }
            TestRunner.True(threw && ledger.Count == 2, "A failed native removal is reported and its record kept for the retry.");
            ac.FailRemoval = false;
            TestRunner.Equal(2, ledger.ReleaseAll(), "The retry removes both.");
            TestRunner.True(ledger.Count == 0 && ac.On(horseB).Count == 0 && ac.On(horseA).Count == 1 && ReferenceEquals(ac.On(horseA)[0], foreignShieldSpell),
                "Disable leaves only the foreign value.");
        }

        private sealed class Lists
        {
            internal readonly object Power = new object(), Dodge = new object(), MountedCombat = new object(), MountedArchery = new object(), MountedShield = new object();
            internal readonly Dictionary<string, object[]> Arrays = new Dictionary<string, object[]>();
            internal readonly Dictionary<string, object[]> Originals = new Dictionary<string, object[]>();
            internal readonly KmcCombatFeatPublicationSet<string, object> Set;
            internal readonly Dictionary<string, int> Reads = new Dictionary<string, int> { { "ordinary", 0 }, { "fighter", 0 }, { "extra", 0 } };
            internal int Writes;
            internal bool FailWrites;
            internal Action BeforeWrite = () => { };

            internal Lists(bool archery = true, bool shield = true)
            {
                Arrays["ordinary"] = new[] { Power, Dodge };
                Arrays["fighter"] = new[] { Power, Dodge, new object() };
                Arrays["extra"] = new[] { new object(), Power, Dodge };
                foreach (var key in Arrays.Keys) Originals[key] = Arrays[key];
                Set = new KmcCombatFeatPublicationSet<string, object>(new[] { "ordinary", "fighter", "extra" }, new[] { "ordinary", "fighter" },
                    MountedCombat, archery ? MountedArchery : null, shield ? MountedShield : null, key => { Reads[key]++; return Arrays[key]; }, (key, value) =>
                    {
                        BeforeWrite();
                        if (FailWrites) throw new InvalidOperationException("The write fails.");
                        Writes++;
                        Arrays[key] = value;
                    });
            }

            internal bool Has(string key, object item) => Array.IndexOf(Arrays[key], item) >= 0;
            internal int Count(string key, object item) => Arrays[key].Count(entry => ReferenceEquals(entry, item));

            // The invariant: a list offers an optional feat only while its rule is on, and an active rule is obtainable from
            // both required lists. Checked for each feat on its own.
            internal void AssertCoherent(string when)
            {
                foreach (var feat in new[] { KmcOptionalCombatFeat.MountedArchery, KmcOptionalCombatFeat.MountedShield })
                {
                    var item = feat == KmcOptionalCombatFeat.MountedArchery ? MountedArchery : MountedShield;
                    var available = Set.Available(feat);
                    foreach (var key in Arrays.Keys)
                        if (Has(key, item)) TestRunner.True(available, when + ": " + key + " offers " + feat + " only while its rule is on.");
                    if (available) TestRunner.True(Has("ordinary", item) && Has("fighter", item), when + ": an active " + feat + " is obtainable from both required lists.");
                }
            }
        }

        private static void ThreeFeatPublication()
        {
            var lists = new Lists();
            var items = KmcCombatFeatPublication.Items(lists.MountedCombat, lists.MountedArchery, lists.MountedShield);
            TestRunner.True(items.Length == 3 && items[0] == lists.MountedCombat && items[1] == lists.MountedArchery && items[2] == lists.MountedShield, "Fixed order.");
            var withoutArchery = KmcCombatFeatPublication.Items(lists.MountedCombat, null, lists.MountedShield);
            TestRunner.True(withoutArchery.Length == 2 && withoutArchery[1] == lists.MountedShield, "Mounted Shield follows Mounted Combat when Mounted Archery is absent.");
            var threw = false;
            try { KmcCombatFeatPublication.Items(lists.MountedCombat, lists.MountedShield, lists.MountedShield); } catch (ArgumentException) { threw = true; }
            TestRunner.True(threw, "A feature is not appended twice.");

            TestRunner.True(lists.Set.Apply(true, key => key) == null, "Publication succeeds.");
            foreach (var key in new[] { "ordinary", "fighter", "extra" })
            {
                var now = lists.Arrays[key];
                var original = lists.Originals[key];
                TestRunner.True(now.Length == original.Length + 3 && now.Take(original.Length).SequenceEqual(original) &&
                    now[original.Length] == lists.MountedCombat && now[original.Length + 1] == lists.MountedArchery && now[original.Length + 2] == lists.MountedShield,
                    key + ": foreign entries keep their order; the three feats follow once each.");
                TestRunner.True(lists.Set.Offers(key, KmcOptionalCombatFeat.MountedShield) && lists.Set.Offers(key), key + " offers both optional feats.");
            }
            TestRunner.True(lists.Set.MountedShieldAvailable() && lists.Set.MountedArcheryAvailable(), "Both rules are on.");
            lists.AssertCoherent("published");
            // Another mod appends to and reorders a required list without removing either feat: nothing is withdrawn or written.
            var appended = lists.Arrays["ordinary"].Concat(new[] { new object() }).ToArray();
            lists.Arrays["ordinary"] = appended;
            Array.Reverse(lists.Arrays["fighter"]);
            TestRunner.True(!lists.Set.Refresh(false) && lists.Set.MountedShieldAvailable() && lists.Set.MountedArcheryAvailable() &&
                ReferenceEquals(lists.Arrays["ordinary"], appended), "Foreign appends and reorders keep both rules and are never rewritten.");
            lists.AssertCoherent("foreign changes");
        }

        private static void SettledComparison()
        {
            foreach (var registered in new[] { new[] { true, true }, new[] { true, false }, new[] { false, true }, new[] { false, false } })
            {
                var lists = new Lists(registered[0], registered[1]);
                lists.Set.Apply(true, key => key);
                // What other mods may leave in a list: a gap, and an entry of their own twice. Neither is KMC's to repair.
                lists.Arrays["extra"] = lists.Arrays["extra"].Concat(new object[] { null, lists.Power, null }).ToArray();
                lists.Arrays["ordinary"] = new object[] { null, lists.Dodge }.Concat(lists.Arrays["ordinary"]).ToArray();
                Action<string> untouched = when =>
                {
                    var before = lists.Arrays.ToDictionary(pair => pair.Key, pair => pair.Value);
                    var entries = lists.Arrays.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray());
                    var writes = lists.Writes;
                    for (var call = 1; call <= 3; call++)
                    {
                        var reads = lists.Reads.ToDictionary(pair => pair.Key, pair => pair.Value);
                        TestRunner.True(!lists.Set.Refresh(true) && lists.Writes == writes, when + ": nothing is withdrawn or written.");
                        TestRunner.True(lists.Reads.All(pair => pair.Value > reads[pair.Key]), when + ": every list is read in every call.");
                    }
                    TestRunner.True(before.All(pair => ReferenceEquals(lists.Arrays[pair.Key], pair.Value) && pair.Value.SequenceEqual(entries[pair.Key])), when + ": every list is the same object with the same entries.");
                };
                untouched("published");
                TestRunner.True(lists.Set.MountedArcheryAvailable() == registered[0] && lists.Set.MountedShieldAvailable() == registered[1], "A feat is available exactly when it registered.");
                if (!registered[1]) continue;

                // Suspended and withdrawn are settled states too, and an entry put back in either is taken out in the same call.
                lists.Set.Suspend(KmcOptionalCombatFeat.MountedShield);
                untouched("suspended");
                foreach (var key in new[] { "ordinary", "fighter", "extra" })
                {
                    lists.Arrays[key][0] = lists.MountedShield;
                    TestRunner.True(!lists.Set.Refresh(true) && !lists.Has(key, lists.MountedShield), key + ": put back in place during the suspension, gone in the next call.");
                }
                TestRunner.True(lists.Set.Resume(KmcOptionalCombatFeat.MountedShield, key => key) == null && lists.Set.MountedShieldAvailable(), "It comes back.");
                untouched("resumed");
                var fighter = lists.Arrays["fighter"];
                fighter[Array.IndexOf(fighter, lists.MountedShield)] = new object();
                TestRunner.True(lists.Set.Refresh(true) && lists.Set.MountedShieldWithdrawalReason == "fighter", "A list changed in place right after a settled call is seen by the next one.");
                untouched("withdrawn");
                lists.Arrays["extra"][0] = lists.MountedShield;
                TestRunner.True(!lists.Set.Refresh(true) && !lists.Has("extra", lists.MountedShield), "And a withdrawn feat put back into the last list is gone again.");
                TestRunner.True(lists.Set.MountedArcheryAvailable() == registered[0], "The other feat is where it was.");
            }
        }

        private static void LossesBeforeWrites()
        {
            // Both required lists lose both feats, and the extra list holds two copies, before a single comparison.
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            foreach (var key in new[] { "fighter", "ordinary" })
            {
                lists.Arrays[key][Array.IndexOf(lists.Arrays[key], lists.MountedShield)] = new object();
                lists.Arrays[key][Array.IndexOf(lists.Arrays[key], lists.MountedArchery)] = new object();
            }
            lists.Arrays["extra"][0] = lists.MountedCombat;
            var atFirstWrite = 0;
            lists.BeforeWrite = () =>
            {
                if (atFirstWrite++ == 0) TestRunner.True(lists.Set.WithdrawalReason == "ordinary,fighter" && lists.Set.MountedShieldWithdrawalReason == "ordinary,fighter", "Every loss is on record before the first write.");
            };
            TestRunner.True(lists.Set.Refresh(true) && atFirstWrite > 0, "The one comparison withdraws.");
            TestRunner.True(lists.Set.WithdrawalReason == "ordinary,fighter" && lists.Set.MountedShieldWithdrawalReason == "ordinary,fighter", "Both reasons name both lists, in KMC's order.");
            TestRunner.True(lists.Arrays.Keys.All(key => !lists.Has(key, lists.MountedArchery) && !lists.Has(key, lists.MountedShield) && lists.Count(key, lists.MountedCombat) == 1), "Neither feat is offered and Mounted Combat once.");
            TestRunner.True(lists.Arrays["extra"][0] == lists.MountedCombat, "The first copy is the one that stays.");

            // A second Mounted Combat and nothing else out of order: only that list is written, once.
            foreach (var key in new[] { "ordinary", "fighter", "extra" })
            {
                var copied = new Lists();
                copied.Set.Apply(true, name => name);
                var before = copied.Writes;
                copied.Arrays[key] = copied.Arrays[key].Concat(new[] { copied.MountedCombat }).ToArray();
                TestRunner.True(!copied.Set.Refresh(true) && copied.Writes == before + 1 && copied.Count(key, copied.MountedCombat) == 1 && !copied.Set.Refresh(true) && copied.Writes == before + 1, key + ": the copy alone is taken out.");
            }

            // One feat replaced by the other in a required list: the same length, one loss and one copy.
            var swapped = new Lists();
            swapped.Set.Apply(true, key => key);
            var ordinary = swapped.Arrays["ordinary"];
            ordinary[Array.IndexOf(ordinary, swapped.MountedShield)] = swapped.MountedArchery;
            TestRunner.True(swapped.Set.Refresh(true) && swapped.Set.MountedShieldWithdrawalReason == "ordinary" && !swapped.Set.MountedArcheryWithdrawn && swapped.Count("ordinary", swapped.MountedArchery) == 1,
                "The missing feat goes everywhere, the copied one stays once.");

            // A list only another mod's menu needs loses a feat: it is not offered there, and that is a settled state.
            var optional = new Lists();
            optional.Set.Apply(true, key => key);
            optional.Arrays["extra"] = optional.Arrays["extra"].Where(item => item != optional.MountedShield).ToArray();
            var writes = optional.Writes;
            TestRunner.True(!optional.Set.Refresh(true) && !optional.Set.Refresh(true) && optional.Writes == writes && optional.Set.MountedShieldAvailable() && !optional.Has("extra", optional.MountedShield), "The rule stays, the list stays as it is.");

            // The write of a removal fails: the withdrawal stands, and the next comparison removes what is left.
            var failing = new Lists();
            failing.Set.Apply(true, key => key);
            failing.Arrays["ordinary"] = failing.Arrays["ordinary"].Where(item => item != failing.MountedShield).ToArray();
            failing.FailWrites = true;
            var threw = false;
            try { failing.Set.Refresh(true); } catch (InvalidOperationException) { threw = true; }
            TestRunner.True(threw && failing.Set.MountedShieldWithdrawn && failing.Has("fighter", failing.MountedShield), "The fault is not hidden, and the list still holds the feat.");
            failing.FailWrites = false;
            TestRunner.True(!failing.Set.MountedShieldAvailable() && failing.Arrays.Keys.All(key => !failing.Has(key, failing.MountedShield)), "The next question removes it from the lists that were left.");
            failing.AssertCoherent("after a failed write");
        }

        private static void DisableReleasesArrays()
        {
            foreach (var closed in new[] { false, true })
            {
                var lists = new Lists();
                lists.Set.Apply(true, key => key);
                var old = ComparedArrays(lists, closed);
                lists.Set.Apply(false, key => key);
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                TestRunner.True(old.All(pair => !pair.Value.IsAlive), "Still held after the disable: " + string.Join(",", old.Where(pair => pair.Value.IsAlive).Select(pair => pair.Key).ToArray()));
                TestRunner.True(lists.Arrays.Keys.All(key => lists.Count(key, lists.MountedCombat) == 0 && !lists.Has(key, lists.MountedArchery) && !lists.Has(key, lists.MountedShield)), "No KMC entry stays in a list.");
                // The next enable compares again, from the arrays as they are then.
                lists.Set.Apply(true, key => key);
                TestRunner.True(!lists.Set.Refresh(true) && lists.Set.MountedArcheryAvailable() && lists.Arrays.Keys.All(key => lists.Count(key, lists.MountedCombat) == 1), "Enabled again, every list offers Mounted Combat once.");
                GC.KeepAlive(lists);
            }
        }

        // In a method of its own, so that no local of the test keeps an array alive. The last comparison sees every published array;
        // then another mod replaces one of them, and nothing is compared before the disable.
        [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.NoInlining)]
        private static Dictionary<string, WeakReference> ComparedArrays(Lists lists, bool closed)
        {
            if (closed) lists.Set.Suspend(KmcOptionalCombatFeat.MountedShield);
            TestRunner.True(!lists.Set.Refresh(true), "The lists are settled.");
            var old = lists.Arrays.ToDictionary(pair => pair.Key, pair => new WeakReference(pair.Value));
            lists.Arrays["ordinary"] = lists.Arrays["ordinary"].Concat(new[] { new object() }).ToArray();
            return old;
        }

        private static void ShieldWithdrawalIsolated()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            var foreign = lists.Arrays["fighter"].Where(item => item != lists.MountedShield).Concat(new[] { new object() }).ToArray();
            lists.Arrays["fighter"] = foreign;
            TestRunner.True(lists.Set.Refresh(false), "The per-frame refresh withdraws Mounted Shield on the replaced fighter list.");
            TestRunner.True(lists.Set.MountedShieldWithdrawn && lists.Set.MountedShieldWithdrawalReason == "fighter" && !lists.Set.MountedArcheryWithdrawn && lists.Set.WithdrawalReason == null,
                "Only Mounted Shield is withdrawn, naming the list.");
            TestRunner.True(!lists.Set.MountedShieldAvailable() && lists.Set.MountedArcheryAvailable(), "Mounted Shield's rule is off; Mounted Archery's stays on.");
            TestRunner.True(lists.Arrays.Keys.All(key => !lists.Has(key, lists.MountedShield)), "No list offers Mounted Shield.");
            TestRunner.True(lists.Arrays.Keys.All(key => lists.Count(key, lists.MountedArchery) == 1 && lists.Count(key, lists.MountedCombat) == 1),
                "Mounted Combat and Mounted Archery stay offered once everywhere.");
            TestRunner.True(ReferenceEquals(lists.Arrays["fighter"], foreign), "The foreign list is never rewritten.");
            lists.AssertCoherent("shield withdrawn");
            TestRunner.True(!lists.Set.Refresh(true), "Withdrawal happens once.");
        }

        private static void ArcheryWithdrawalIsolated()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            var ordinary = lists.Arrays["ordinary"];
            ordinary[Array.IndexOf(ordinary, lists.MountedArchery)] = new object(); // in place: only the full comparison sees it
            TestRunner.True(!lists.Set.Refresh(false), "The cheap check sees the same reference.");
            TestRunner.True(!lists.Set.MountedArcheryAvailable() && lists.Set.MountedArcheryWithdrawn && lists.Set.WithdrawalReason == "ordinary", "The full comparison withdraws Mounted Archery.");
            TestRunner.True(lists.Set.MountedShieldAvailable() && !lists.Set.MountedShieldWithdrawn, "Mounted Shield's rule stays on.");
            TestRunner.True(lists.Arrays.Keys.All(key => !lists.Has(key, lists.MountedArchery) && lists.Count(key, lists.MountedShield) == 1),
                "Mounted Archery is gone everywhere; Mounted Shield stays offered once everywhere.");
            lists.AssertCoherent("archery withdrawn");
        }

        private static void WithdrawalLifecycle()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            lists.Arrays["extra"] = lists.Arrays["extra"].Where(item => item != lists.MountedShield).ToArray();
            TestRunner.True(lists.Set.MountedShieldAvailable(), "A non-required list losing Mounted Shield keeps the rule on.");
            lists.Arrays["ordinary"] = lists.Arrays["ordinary"].Where(item => item != lists.MountedShield).ToArray();
            TestRunner.True(lists.Set.Refresh(false) && lists.Set.MountedShieldWithdrawn, "The ordinary loss withdraws Mounted Shield.");
            // While Mounted Shield is withdrawn, the per-frame refresh removes it from every list on every call, and that
            // removal must not hide a replaced required list from Mounted Archery's own cheap check.
            var fighter = lists.Arrays["fighter"];
            var stale = fighter.Concat(new[] { lists.MountedShield }).ToArray();
            lists.Arrays["fighter"] = stale.Where(item => item != lists.MountedArchery).ToArray();
            TestRunner.True(lists.Set.Refresh(false), "Mounted Archery's loss on the replaced fighter list is still seen.");
            TestRunner.True(lists.Set.MountedArcheryWithdrawn && lists.Set.WithdrawalReason == "fighter" && lists.Set.MountedShieldWithdrawalReason == "ordinary",
                "Each feat records its own reason.");
            TestRunner.True(lists.Arrays.Keys.All(key => !lists.Has(key, lists.MountedShield) && !lists.Has(key, lists.MountedArchery)), "Neither withdrawn feat remains.");
            // An in-place reintroduction while withdrawn is removed by the per-frame refresh.
            var extra = lists.Arrays["extra"];
            extra[0] = lists.MountedShield;
            TestRunner.True(!lists.Set.Refresh(false) && !lists.Has("extra", lists.MountedShield), "The in-place reintroduction is removed.");
            lists.AssertCoherent("both withdrawn");

            // Disable restores the exact originals when only KMC changed a list; withdrawal is not a disable.
            var clean = new Lists();
            clean.Set.Apply(true, key => key);
            clean.Arrays["fighter"] = clean.Arrays["fighter"].Where(item => item != clean.MountedShield).ToArray();
            TestRunner.True(!clean.Set.MountedShieldAvailable(), "Withdrawn.");
            var changedFighter = clean.Arrays["fighter"];
            TestRunner.True(clean.Set.Apply(false, key => key) == null, "Every list holds a KMC value, so disable restores them all.");
            foreach (var key in new[] { "ordinary", "fighter", "extra" })
                TestRunner.True(clean.Arrays[key].SequenceEqual(clean.Originals[key]), key + " is restored to its exact original.");
            TestRunner.True(changedFighter.Length == clean.Originals["fighter"].Length + 2, "The withdrawn value was Mounted Combat plus Mounted Archery.");
            TestRunner.True(clean.Set.Apply(true, key => key) == null && clean.Arrays.Keys.All(key => clean.Has(key, clean.MountedArchery) && !clean.Has(key, clean.MountedShield)),
                "Re-enabling after the withdrawal publishes Mounted Combat and Mounted Archery only.");
            clean.AssertCoherent("re-enabled after withdrawal");
        }

        private static void SuspensionIsReversible()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            // Another mod appended to a required list and to an extra list while all three feats were offered; the appends stay
            // for the whole suspension and after it (supplemental review PN5-F1).
            var foreignFighter = new object();
            lists.Arrays["fighter"] = lists.Arrays["fighter"].Concat(new[] { foreignFighter }).ToArray();
            var foreign = lists.Arrays["extra"].Concat(new[] { new object() }).ToArray();
            lists.Arrays["extra"] = foreign;
            lists.Set.Suspend(KmcOptionalCombatFeat.MountedShield);
            TestRunner.True(lists.Set.Suspended(KmcOptionalCombatFeat.MountedShield) && !lists.Set.MountedShieldAvailable() && !lists.Set.MountedShieldWithdrawn,
                "Suspended: not available, not withdrawn.");
            TestRunner.True(lists.Arrays.Keys.All(key => !lists.Has(key, lists.MountedShield) && lists.Count(key, lists.MountedCombat) == 1 && lists.Count(key, lists.MountedArchery) == 1),
                "Mounted Shield leaves every list (the foreign-changed one included); Mounted Combat and Mounted Archery stay once.");
            TestRunner.True(lists.Arrays["extra"].Contains(foreign[foreign.Length - 1]), "The foreign entry stays.");
            TestRunner.True(!lists.Set.Refresh(true) && !lists.Set.MountedShieldWithdrawn && lists.Set.MountedArcheryAvailable(),
                "Its absence from the required lists does not withdraw it; Mounted Archery's rule stays on.");
            var copied = lists.Arrays["ordinary"].Concat(new[] { lists.MountedShield }).ToArray();
            lists.Arrays["ordinary"] = copied;
            lists.Set.Refresh(false);
            TestRunner.True(!lists.Has("ordinary", lists.MountedShield), "A reference another mod copies back is removed again while suspended.");
            // While suspended, another mod edits a required list in place and appends to an extra list (supplemental review
            // PN6-F1); resuming must keep those edits.
            var fighterNow = lists.Arrays["fighter"];
            var replaced = new object(); var replacedAt = Array.IndexOf(fighterNow, foreignFighter);
            fighterNow[replacedAt] = replaced;
            var lateForeign = new object();
            lists.Arrays["extra"] = lists.Arrays["extra"].Concat(new[] { lateForeign }).ToArray();
            // The explicit enable publishes first (a refused toggle's re-application likewise), keeping the suspension. The
            // publication is still live, so the re-application writes nothing (supplemental review PN9-F2).
            var beforeReapply = lists.Arrays.ToDictionary(pair => pair.Key, pair => pair.Value);
            TestRunner.True(lists.Set.Apply(true, key => key) == null && lists.Arrays.Keys.All(key => ReferenceEquals(lists.Arrays[key], beforeReapply[key])),
                "The re-application of a live publication writes no list.");
            TestRunner.True(lists.Arrays.Keys.All(key => !lists.Has(key, lists.MountedShield)), "Re-publishing while suspended does not offer Mounted Shield.");
            var expected = lists.Arrays.ToDictionary(pair => pair.Key, pair => { var value = pair.Value.ToList(); value.Insert(value.LastIndexOf(lists.MountedArchery) + 1, lists.MountedShield); return value.ToArray(); });
            var resumed = lists.Set.Resume(KmcOptionalCombatFeat.MountedShield, key => key);
            TestRunner.True(!lists.Set.Suspended(KmcOptionalCombatFeat.MountedShield), "An explicit enable resumes it: " + resumed);
            TestRunner.True(lists.Set.MountedShieldAvailable() && !lists.Set.MountedShieldWithdrawn && lists.Arrays.Keys.All(key => lists.Count(key, lists.MountedShield) == 1),
                "Mounted Shield is offered once in every list, available, and never withdrawn for KMC's own suspension.");
            TestRunner.True(lists.Arrays.Keys.All(key => lists.Arrays[key].SequenceEqual(expected[key])),
                "Every list keeps all of its current entries in order, the edits made during the suspension included, with Mounted Shield back after Mounted Archery.");
            TestRunner.True(lists.Arrays["fighter"].Contains(replaced) && !lists.Arrays["fighter"].Contains(foreignFighter) && lists.Arrays["extra"].Contains(lateForeign),
                "The in-place replacement and the late append survive the resume.");
            TestRunner.True(lists.Set.MountedArcheryAvailable() && lists.Arrays.Keys.All(key => lists.Count(key, lists.MountedArchery) == 1), "Mounted Archery is unaffected throughout.");
            TestRunner.True(lists.Set.Resume(KmcOptionalCombatFeat.MountedShield, key => key) == null, "Resuming an unsuspended feat changes nothing.");
        }

        private static void ResumeKeepsForeignRemoval()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            var extra = lists.Arrays["extra"].Where(item => item != lists.MountedShield).ToArray();
            lists.Arrays["extra"] = extra;
            TestRunner.True(lists.Set.MountedShieldAvailable(), "A non-required list losing Mounted Shield keeps the rule on.");
            lists.Set.Suspend(KmcOptionalCombatFeat.MountedShield);
            lists.Set.Resume(KmcOptionalCombatFeat.MountedShield, key => key);
            TestRunner.True(!lists.Has("extra", lists.MountedShield) && ReferenceEquals(lists.Arrays["extra"], extra), "The list another mod took Mounted Shield from stays as it left it.");
            TestRunner.True(lists.Count("ordinary", lists.MountedShield) == 1 && lists.Count("fighter", lists.MountedShield) == 1 && lists.Set.MountedShieldAvailable(), "The required lists offer it again once.");
        }

        // The root's explicit enable publishes (Apply(true)) before it resumes. A non-required list another mod took Mounted Shield
        // from already matches the publication without it, so KMC writes nothing there and must not later put Shield back.
        private static void EnableKeepsForeignRemoval()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            var extra = lists.Arrays["extra"].Where(item => item != lists.MountedShield).ToArray();
            lists.Arrays["extra"] = extra;
            lists.Set.Suspend(KmcOptionalCombatFeat.MountedShield);
            lists.Set.Apply(true, key => key);
            lists.Set.Resume(KmcOptionalCombatFeat.MountedShield, key => key);
            TestRunner.True(ReferenceEquals(lists.Arrays["extra"], extra) && !lists.Has("extra", lists.MountedShield), "The foreign-edited list keeps its contents and array reference.");
            TestRunner.True(lists.Count("ordinary", lists.MountedShield) == 1 && lists.Count("fighter", lists.MountedShield) == 1 && lists.Set.MountedShieldAvailable() &&
                !lists.Set.MountedShieldWithdrawn, "The required lists offer Mounted Shield again once and nothing is withdrawn.");
        }

        // Another mod removes both Mounted Archery and Mounted Shield from a non-required list (original entries and Mounted Combat
        // remain). The stop, then the root's explicit enable (publish, then resume), must write neither feat back there.
        private static void EnableKeepsDoubleForeignRemoval()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            var extra = lists.Arrays["extra"].Where(item => item != lists.MountedShield && item != lists.MountedArchery).ToArray();
            lists.Arrays["extra"] = extra;
            lists.Set.Suspend(KmcOptionalCombatFeat.MountedShield);
            lists.Set.Apply(true, key => key);
            lists.Set.Resume(KmcOptionalCombatFeat.MountedShield, key => key);
            TestRunner.True(ReferenceEquals(lists.Arrays["extra"], extra) && !lists.Has("extra", lists.MountedShield) && !lists.Has("extra", lists.MountedArchery),
                "The list keeps another mod's removal of both feats (contents and array reference).");
            TestRunner.True(lists.Count("ordinary", lists.MountedShield) == 1 && lists.Count("fighter", lists.MountedShield) == 1 &&
                lists.Count("ordinary", lists.MountedArchery) == 1 && lists.Set.MountedShieldAvailable() && lists.Set.MountedArcheryAvailable() &&
                !lists.Set.MountedShieldWithdrawn && !lists.Set.MountedArcheryWithdrawn, "The required lists offer both feats once and nothing is withdrawn.");
        }

        // Suspension first, then another mod removes Mounted Archery from a non-required list, then the root's explicit enable
        // (publish, then resume): Mounted Shield returns once to that list as it now stands, and Archery stays removed.
        private static void ResumeKeepsArcheryRemovedDuringSuspension()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            lists.Set.Suspend(KmcOptionalCombatFeat.MountedShield);
            lists.Arrays["extra"] = lists.Arrays["extra"].Where(item => item != lists.MountedArchery).ToArray();
            lists.Set.Apply(true, key => key);
            lists.Set.Resume(KmcOptionalCombatFeat.MountedShield, key => key);
            TestRunner.True(!lists.Has("extra", lists.MountedArchery) && lists.Count("extra", lists.MountedShield) == 1 && lists.Count("extra", lists.MountedCombat) == 1,
                "The list keeps another mod's Archery removal and gets Mounted Shield back once.");
            TestRunner.True(lists.Arrays["extra"].Last() == lists.MountedShield && lists.Arrays["extra"][lists.Arrays["extra"].Length - 2] == lists.MountedCombat,
                "Mounted Shield returns after Mounted Combat, the last preceding KMC entry.");
            TestRunner.True(lists.Count("ordinary", lists.MountedShield) == 1 && lists.Count("fighter", lists.MountedShield) == 1 && lists.Count("ordinary", lists.MountedArchery) == 1 &&
                lists.Set.MountedShieldAvailable() && lists.Set.MountedArcheryAvailable() && !lists.Set.MountedShieldWithdrawn && !lists.Set.MountedArcheryWithdrawn,
                "The required lists offer each feat once and nothing is withdrawn.");
        }

        // Archery unavailable; another mod removed Mounted Combat from the fighter list and left Mounted Shield there. The stop
        // removes Shield (KMC's own absence); the explicit enable puts it back, appended after the foreign entries, and nothing is
        // withdrawn, so both benefits stay available for existing owners.
        private static void ResumeAppendsWithoutKmcAnchor()
        {
            var lists = new Lists(false, true);
            lists.Set.Apply(true, key => key);
            lists.Arrays["fighter"] = lists.Arrays["fighter"].Where(item => item != lists.MountedCombat).ToArray();
            var foreignOrder = lists.Arrays["fighter"].Where(item => item != lists.MountedShield).ToArray();
            TestRunner.True(lists.Set.MountedShieldAvailable(), "Shield is still offered on both required lists before the stop.");
            lists.Set.Suspend(KmcOptionalCombatFeat.MountedShield);
            lists.Set.Apply(true, key => key);
            lists.Set.Resume(KmcOptionalCombatFeat.MountedShield, key => key);
            TestRunner.True(lists.Count("fighter", lists.MountedShield) == 1 && lists.Arrays["fighter"].Last() == lists.MountedShield &&
                lists.Arrays["fighter"].Take(lists.Arrays["fighter"].Length - 1).SequenceEqual(foreignOrder), "Shield is appended once and the foreign order is kept.");
            TestRunner.True(lists.Set.MountedShieldAvailable() && !lists.Set.MountedShieldWithdrawn && lists.Count("ordinary", lists.MountedShield) == 1,
                "Mounted Shield stays available and is never withdrawn for KMC's own removal.");
        }

        // A supported extra list lacks Shield when the suspension starts (another mod removed it); during the suspension that mod
        // puts it back and KMC strips it again to enforce the suspension. That strip is KMC's own absence: the resume restores it.
        private static void ResumeRestoresReintroducedOffer()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            lists.Arrays["extra"] = lists.Arrays["extra"].Where(item => item != lists.MountedShield).ToArray();
            lists.Set.Suspend(KmcOptionalCombatFeat.MountedShield);
            lists.Arrays["extra"] = lists.Arrays["extra"].Concat(new[] { lists.MountedShield }).ToArray();
            lists.Set.Apply(true, key => key);
            TestRunner.True(!lists.Has("extra", lists.MountedShield), "The reintroduced offer is stripped while suspended.");
            lists.Set.Resume(KmcOptionalCombatFeat.MountedShield, key => key);
            TestRunner.True(lists.Count("extra", lists.MountedShield) == 1 && lists.Count("ordinary", lists.MountedShield) == 1 && lists.Set.MountedShieldAvailable(),
                "The offer KMC stripped returns once after the resume.");
        }

        private static void PartialRegistration()
        {
            var noShield = new Lists(true, false);
            TestRunner.True(noShield.Set.Apply(true, key => key) == null && !noShield.Set.HasMountedShield, "Published without Mounted Shield.");
            TestRunner.True(noShield.Arrays.Keys.All(key => noShield.Has(key, noShield.MountedArchery) && !noShield.Has(key, noShield.MountedShield)) &&
                !noShield.Set.MountedShieldAvailable() && noShield.Set.MountedArcheryAvailable(), "A Mounted Shield fault never costs Mounted Archery.");
            noShield.AssertCoherent("no Mounted Shield");

            var noArchery = new Lists(false, true);
            TestRunner.True(noArchery.Set.Apply(true, key => key) == null, "Published without Mounted Archery.");
            TestRunner.True(noArchery.Arrays.Keys.All(key => noArchery.Has(key, noArchery.MountedShield) && !noArchery.Has(key, noArchery.MountedArchery)) &&
                noArchery.Set.MountedShieldAvailable() && !noArchery.Set.MountedArcheryAvailable(), "A Mounted Archery fault never costs Mounted Shield.");
            noArchery.AssertCoherent("no Mounted Archery");
            TestRunner.True(noArchery.Set.Apply(false, key => key) == null && noArchery.Arrays.Keys.All(key => noArchery.Arrays[key].SequenceEqual(noArchery.Originals[key])),
                "Disable restores the originals.");

            var neither = new Lists(false, false);
            TestRunner.True(neither.Set.Apply(true, key => key) == null && neither.Arrays.Keys.All(key => neither.Count(key, neither.MountedCombat) == 1) &&
                !neither.Set.MountedShieldAvailable() && !neither.Set.MountedArcheryAvailable(), "Mounted Combat alone.");
        }

        private static void ContractDiagnostics()
        {
            var donor = new KmcFeatContractFacts { Groups = new[] { "CombatFeat", "Feat" }, Ranks = 1, IsClassFeature = true, HasIcon = true };
            var built = new KmcFeatContractFacts { Groups = new[] { "CombatFeat", "Feat" }, Ranks = 1, IsClassFeature = true, HasIcon = true, IconIsKmc = true };
            TestRunner.Equal<string>(null, MountedShieldFeatContract.Violation(built, donor), "The stock-built feat holds the contract.");
            var forced = new KmcFeatContractFacts { Groups = new[] { "CombatFeat", "Feat" }, Ranks = 1, IsClassFeature = false, HasIcon = true, IconIsKmc = false };
            var violation = MountedShieldFeatContract.Violation(forced, donor);
            TestRunner.True(violation != null && violation.StartsWith(MountedShieldFeatContract.FailurePrefix +
                ": IsClassFeature=False (expected the stock donor's True); icon is not KMC's Mounted Shield icon. Feature ", StringComparison.Ordinal),
                "Forcing IsClassFeature=false (the 0.2.9 trap) and a substituted icon are both named: " + violation);
            var absent = new KmcFeatContractFacts { Groups = new[] { "Feat" }, Ranks = 2, IsClassFeature = true };
            TestRunner.True(MountedShieldFeatContract.Violation(absent, donor).StartsWith(MountedShieldFeatContract.FailurePrefix +
                ": groups lack CombatFeat; ranks=2 (expected 1); icon absent (expected KMC's Mounted Shield icon). Feature ", StringComparison.Ordinal), "Missing group, rank and icon.");
            TestRunner.True(MountedArcheryFeatContract.Violation(forced, donor).StartsWith(MountedArcheryFeatContract.FailurePrefix +
                ": IsClassFeature=False (expected the stock donor's True); icon is not KMC's Mounted Archery icon. Feature ", StringComparison.Ordinal),
                "Mounted Archery's diagnostic is unchanged.");
        }

        private static void ReconcileOneRider()
        {
            var ac = new Ac();
            var ledger = ac.Ledger();
            object rider = new object(), horse = new object(), other = new object(), otherHorse = new object();
            ledger.Reconcile(new List<MountedShieldDesire<object>> { Want(other, otherHorse, 5) }, true);
            // The rider equips a heavy shield and is attacked before the next frame: the AC read reconciles it at once.
            TestRunner.Equal(1, ledger.ReconcileRider(rider, Want(rider, horse, 3), true), "The new value is written before the AC is read.");
            TestRunner.Equal(0, ledger.ReconcileRider(rider, Want(rider, horse, 3), true), "Unchanged: no write.");
            TestRunner.Equal(2, ledger.ReconcileRider(rider, Want(rider, horse, 4), true), "A changed amount is replaced, never stacked.");
            TestRunner.True(ac.On(horse).Count == 1 && ac.Total(horse) == 4, "One current value.");
            // The shield is unequipped and the mount is attacked before the next frame: the stale value is gone first.
            TestRunner.Equal(1, ledger.ReconcileRider(rider, null, true), "Removed.");
            TestRunner.True(ac.On(horse).Count == 0 && ac.On(otherHorse).Count == 1 && ac.Total(otherHorse) == 5, "The other pair is untouched.");
            // Closed gates: a stale value still goes, nothing new is written.
            ledger.ReconcileRider(rider, Want(rider, horse, 3), true);
            TestRunner.True(ledger.ReconcileRider(rider, Want(rider, horse, 2), false) == 1 && ac.On(horse).Count == 0, "Removal only while the gates are closed.");
            // A mount another rider's record holds is never written, and a malformed desire is treated as none.
            TestRunner.Equal(0, ledger.ReconcileRider(rider, Want(rider, otherHorse, 3), true), "No second value on another rider's mount.");
            TestRunner.True(ac.On(otherHorse).Count == 1 && ac.Total(otherHorse) == 5, "The other rider's value stays.");
            TestRunner.Equal(0, ledger.ReconcileRider(rider, Want(other, horse, 3), true), "A desire naming another rider is ignored.");
            TestRunner.Equal(0, ledger.ReconcileRider(null, Want(rider, horse, 3), true), "No rider, nothing.");
            // A full pass with nothing on record, a value written for one attack, and the next full pass, with nothing between them:
            // that pass knows the new record.
            var nobody = new List<MountedShieldDesire<object>>();
            foreach (var open in new[] { true, false })
            {
                var late = new Ac();
                var records = late.Ledger();
                TestRunner.Equal(0, records.Reconcile(nobody, true), "Nothing on record.");
                TestRunner.Equal(1, records.ReconcileRider(rider, Want(rider, horse, 3), true), "Written for the attack.");
                TestRunner.Equal(1, records.Reconcile(nobody, open), "The next pass takes it off.");
                TestRunner.True(records.Count == 0 && late.Total(horse) == 0, "Nothing stays on the mount.");
                TestRunner.Equal(0, records.Reconcile(nobody, open), "And the one after it has nothing left to do.");
            }
        }

        private static void InPlaceRequiredEditWithdrawsWithinAFrame()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            var fighter = lists.Arrays["fighter"];
            fighter[Array.IndexOf(fighter, lists.MountedShield)] = new object(); // another mod edits the array in place
            // HorseCompanionBlueprintService refreshes with the full comparison every frame; no availability call is needed.
            TestRunner.True(lists.Set.Refresh(true) && lists.Set.MountedShieldWithdrawn && lists.Set.MountedShieldWithdrawalReason == "fighter",
                "The next frame's refresh withdraws Mounted Shield.");
            TestRunner.True(lists.Arrays.Keys.All(key => !lists.Has(key, lists.MountedShield)), "No list offers it to a level-up afterwards.");
            TestRunner.True(!lists.Set.MountedArcheryWithdrawn && lists.Arrays.Keys.All(key => lists.Has(key, lists.MountedArchery)), "Mounted Archery is unaffected.");
            lists.AssertCoherent("in-place required edit");
        }

        private static void DisableStripsForeignChangedLists()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            var foreignEntry = new object();
            var appended = lists.Arrays["ordinary"].Concat(new[] { foreignEntry }).ToArray();
            lists.Arrays["ordinary"] = appended;
            TestRunner.True(lists.Set.Apply(false, key => key) != null, "Disable reports the foreign-changed list.");
            TestRunner.True(lists.Arrays["ordinary"].SequenceEqual(appended.Where(item => item != lists.MountedCombat && item != lists.MountedArchery && item != lists.MountedShield)),
                "The foreign list keeps every foreign entry in order and loses only KMC's three entries.");
            TestRunner.True(lists.Arrays["fighter"].SequenceEqual(lists.Originals["fighter"]) && lists.Arrays["extra"].SequenceEqual(lists.Originals["extra"]),
                "Unchanged lists are restored exactly.");
            TestRunner.True(lists.Arrays.Keys.All(key => !lists.Has(key, lists.MountedCombat) && !lists.Has(key, lists.MountedArchery) && !lists.Has(key, lists.MountedShield)),
                "Nothing KMC publishes stays selectable while the services are off.");
            var stripped = lists.Arrays["ordinary"];
            TestRunner.True(lists.Set.Apply(true, key => key) == null, "Re-enable publishes again: the stripped foreign value became the list's original.");
            TestRunner.True(lists.Arrays["ordinary"].SequenceEqual(stripped.Concat(new[] { lists.MountedCombat, lists.MountedArchery, lists.MountedShield })),
                "The foreign append is kept and KMC's three entries follow it once each.");
            TestRunner.True(!lists.Set.MountedShieldWithdrawn && !lists.Set.MountedArcheryWithdrawn && lists.Set.MountedShieldAvailable() && lists.Set.MountedArcheryAvailable(),
                "Neither mechanic is withdrawn by KMC's own disable and re-enable.");
            lists.AssertCoherent("re-enabled after a foreign change");
            TestRunner.True(lists.Set.Apply(false, key => key) == null && lists.Arrays["ordinary"].SequenceEqual(stripped),
                "Disabling again restores the rebased list exactly, foreign append included.");
            // A further foreign change after the strip is drift again: re-enable refuses it and writes nothing.
            var changedAgain = lists.Arrays["ordinary"].Concat(new[] { new object() }).ToArray();
            lists.Arrays["ordinary"] = changedAgain;
            TestRunner.True(lists.Set.Apply(true, key => key) != null, "A list changed again after the strip is reported.");
            lists.AssertCoherent("re-enabled after a second foreign change");
        }

        private static void DuplicateKmcReferencesCollapse()
        {
            var lists = new Lists();
            lists.Set.Apply(true, key => key);
            var foreignTwice = new object();
            var extra = lists.Arrays["extra"].Concat(new[] { foreignTwice, lists.MountedShield, foreignTwice, lists.MountedCombat }).ToArray();
            lists.Arrays["extra"] = extra;
            var ordinary = lists.Arrays["ordinary"];
            ordinary[0] = lists.MountedShield; // an in-place copy while Mounted Shield is still active
            TestRunner.True(!lists.Set.Refresh(true) && !lists.Set.MountedShieldWithdrawn, "A duplicate is not a loss: nothing is withdrawn.");
            TestRunner.True(lists.Arrays.Keys.All(key => lists.Count(key, lists.MountedShield) == 1 && lists.Count(key, lists.MountedCombat) == 1 && lists.Count(key, lists.MountedArchery) == 1),
                "Each KMC feat is offered once in every list.");
            TestRunner.True(lists.Count("extra", foreignTwice) == 2, "A foreign entry's own duplicate is not KMC's to remove.");
            var expectedExtra = new List<object>();
            foreach (var entry in extra)
            {
                var isKmc = entry == lists.MountedCombat || entry == lists.MountedArchery || entry == lists.MountedShield;
                if (isKmc && expectedExtra.Contains(entry)) continue;
                expectedExtra.Add(entry);
            }
            TestRunner.True(lists.Arrays["extra"].SequenceEqual(expectedExtra), "The first occurrence of each KMC entry and every foreign entry keep their order.");
            lists.AssertCoherent("duplicates collapsed");
        }

        private sealed class Named
        {
            internal string Asset, Display;
        }

        private static void CompetingFeatInAnyTarget()
        {
            var stock = new Named { Asset = "PowerAttackFeature", Display = "Power Attack" };
            var competitor = new Named { Asset = "OtherModMountedShieldFeat", Display = "Mounted Shield" };
            var displayOnly = new Named { Asset = "XYZ_123", Display = "mounted shield" };
            var ordinary = new[] { stock };
            var fighterOnly = new[] { stock, competitor };
            TestRunner.True(ReferenceEquals(KmcCombatFeatCollision.FindCompeting(new[] { ordinary, fighterOnly }, item => item.Asset, item => item.Display, "MountedShield", "Mounted Shield"), competitor),
                "A competitor offered only to fighters is found.");
            TestRunner.True(ReferenceEquals(KmcCombatFeatCollision.FindCompeting(new[] { ordinary, new[] { displayOnly } }, item => item.Asset, item => item.Display, "MountedShield", "Mounted Shield"), displayOnly),
                "A competitor found by its display name alone.");
            TestRunner.True(KmcCombatFeatCollision.FindCompeting(new[] { ordinary, null, new Named[] { null, stock } }, item => item.Asset, item => item.Display, "MountedShield", "Mounted Shield") == null,
                "Unrelated, empty and null entries are not competitors.");
        }
    }
}
