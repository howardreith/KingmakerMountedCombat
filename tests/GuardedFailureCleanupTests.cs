using System;
using System.Collections.Generic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // Every cell of the table in GuardedFailureCleanup: each state, reached by its own events, then each event once; for a quit only that the state
    // says whether the run may end. The row without a declared scenario, and the order of events in a run, are played through the composition root
    // by scripts/Test-CavalierPublic.ps1; the host's own dispatcher and a real quit are not.
    internal static class GuardedFailureCleanupTests
    {
        private const double Start = 1000;
        private static readonly string[] Events = { "update failure", "save settles", "cleanup returns", "cleanup throws", "bound reached", "quit requested" };

        private static GuardedFailureCleanup In(GuardedCleanupState state)
        {
            var cleanup = new GuardedFailureCleanup();
            if (state == GuardedCleanupState.NotNeeded) return cleanup;
            cleanup.UpdateFailed();
            if (state == GuardedCleanupState.Succeeded) cleanup.Step(Start, false, null, () => { });
            if (state == GuardedCleanupState.Failed)
            {
                cleanup.Step(Start, false, "held", () => { });
                cleanup.Step(Start + GuardedFailureCleanup.BoundSeconds, false, "held", () => { });
            }
            TestRunner.True(cleanup.State == state, "The state " + state + " is not reached by its own events.");
            return cleanup;
        }

        // The event on the state; returns how often the cleanup was asked for by it.
        private static int Play(GuardedFailureCleanup cleanup, string what)
        {
            var asked = 0; var at = Start + 2000;
            Action works = () => asked++, throws = () => { asked++; throw new InvalidOperationException("residue"); };
            switch (what)
            {
                case "update failure": cleanup.UpdateFailed(); break;
                case "save settles":
                    // A long save: no attempt and no time while it is outstanding; then the first attempt at once.
                    cleanup.Step(at, true, null, works);
                    cleanup.Step(at + 10000, true, null, works);
                    if (asked != 0) return -1;
                    cleanup.Step(at + 10000.1, false, null, throws);
                    break;
                case "cleanup returns": cleanup.Step(at, false, null, works); break;
                case "cleanup throws": cleanup.Step(at, false, null, throws); break;
                case "bound reached":
                    for (var now = at; now <= at + GuardedFailureCleanup.BoundSeconds; now += 0.25) cleanup.Step(now, false, null, throws);
                    break;
                case "quit requested": break;
                default: throw new ArgumentException(what);
            }
            return asked;
        }

        internal static void Register(TestRunner runner)
        {
            var table = new Dictionary<GuardedCleanupState, GuardedCleanupState[]>
            {
                { GuardedCleanupState.NotNeeded, new[] { GuardedCleanupState.Outstanding, GuardedCleanupState.NotNeeded, GuardedCleanupState.NotNeeded, GuardedCleanupState.NotNeeded, GuardedCleanupState.NotNeeded, GuardedCleanupState.NotNeeded } },
                { GuardedCleanupState.Outstanding, new[] { GuardedCleanupState.Outstanding, GuardedCleanupState.Outstanding, GuardedCleanupState.Succeeded, GuardedCleanupState.Outstanding, GuardedCleanupState.Failed, GuardedCleanupState.Outstanding } },
                { GuardedCleanupState.Succeeded, new[] { GuardedCleanupState.Succeeded, GuardedCleanupState.Succeeded, GuardedCleanupState.Succeeded, GuardedCleanupState.Succeeded, GuardedCleanupState.Succeeded, GuardedCleanupState.Succeeded } },
                { GuardedCleanupState.Failed, new[] { GuardedCleanupState.Failed, GuardedCleanupState.Failed, GuardedCleanupState.Failed, GuardedCleanupState.Failed, GuardedCleanupState.Failed, GuardedCleanupState.Failed } }
            };
            foreach (var row in table)
                for (var index = 0; index < Events.Length; index++)
                {
                    var from = row.Key; var what = Events[index]; var to = row.Value[index];
                    runner.Run("guarded failure cleanup: " + from + ", " + what + " -> " + to, () =>
                    {
                        var cleanup = In(from); var asked = Play(cleanup, what);
                        TestRunner.True(cleanup.State == to, "The state is " + cleanup.State + ".");
                        // Only an outstanding cleanup is ever asked for; the result and the quit wait for it and for nothing else.
                        TestRunner.True(asked >= 0 && (from == GuardedCleanupState.Outstanding && index >= 1 && index <= 4) == asked > 0, "The cleanup was asked for " + asked + " times.");
                        TestRunner.True(cleanup.MayEnd == (to != GuardedCleanupState.Outstanding), "The run may end in the wrong state.");
                    });
                }
            runner.Run("guarded failure cleanup: a failing one is tried again every half second and then once succeeds, and is never asked for again", () =>
            {
                var cleanup = In(GuardedCleanupState.Outstanding); var asked = 0;
                for (var now = Start; now < Start + 10; now += 0.05) cleanup.Step(now, false, null, () => { if (++asked < 5) throw new InvalidOperationException("residue " + asked); });
                TestRunner.True(cleanup.State == GuardedCleanupState.Succeeded && asked == 5 && cleanup.Attempts == 5 && cleanup.Last.Contains("residue 4"), "The cleanup was asked for " + asked + " times: " + cleanup.State + ", " + cleanup.Last);
            });
            foreach (var at in new[] { 149.9, 150.0, 151.0 })
                runner.Run("guarded failure cleanup: an obstacle that is gone after " + at + " seconds is " + (at < GuardedFailureCleanup.BoundSeconds ? "in time" : "too late, and nothing is tried any more"), () =>
                {
                    var cleanup = In(GuardedCleanupState.Outstanding); var asked = 0;
                    cleanup.Step(Start, false, "stick", () => asked++);
                    cleanup.Step(Start + 149.8, false, "stick", () => asked++);
                    cleanup.Step(Start + at, false, null, () => asked++);
                    var intime = at < GuardedFailureCleanup.BoundSeconds;
                    TestRunner.True(cleanup.State == (intime ? GuardedCleanupState.Succeeded : GuardedCleanupState.Failed) && asked == (intime ? 1 : 0) && cleanup.Last == "stick", cleanup.State + " after " + asked + " attempts.");
                });
            runner.Run("guarded failure cleanup: what forbids the attempt uses up the same time, and is named; a save that comes back starts it anew", () =>
            {
                var cleanup = In(GuardedCleanupState.Outstanding); var asked = 0;
                cleanup.Step(Start, false, "stick", () => asked++);
                cleanup.Step(Start + 100, true, null, () => asked++);
                cleanup.Step(Start + 200, false, "stick", () => asked++);
                cleanup.Step(Start + 349.9, false, "stick", () => asked++);
                TestRunner.True(cleanup.State == GuardedCleanupState.Outstanding, "The time of the save was counted.");
                cleanup.Step(Start + 350, false, "stick", () => asked++);
                TestRunner.True(cleanup.State == GuardedCleanupState.Failed && asked == 0 && cleanup.Last == "stick", "The bound is missed: " + cleanup.State);
            });
        }
    }
}
