using System;
using System.Collections.Generic;
using KingmakerMountedCombat.Diagnostics;

namespace KingmakerMountedCombat.Tests
{
    internal static class PlanTeardownTests
    {
        internal static void Register(TestRunner runner)
        {
            foreach (var mayTouch in new[] { true, false })
                foreach (var breaks in new[] { "nothing", "the observer", "the first step" })
                    runner.Run("a plan step ends: the game " + (mayTouch ? "may" : "may not") + " be touched, " + breaks + " fails", () =>
                    {
                        // As the host does it: at once while the run has its place in the game, otherwise kept for later.
                        var done = new List<string>(); var held = new Queue<KeyValuePair<string, Action>>(); var failures = new List<string>();
                        PlanTeardown.Release(() => { done.Add("observer"); if (breaks == "the observer") throw new InvalidOperationException("gone"); },
                            (name, action) => { if (mayTouch) action(); else held.Enqueue(new KeyValuePair<string, Action>(name, action)); }, failures.Add,
                            new KeyValuePair<string, Action>("trap", () => { done.Add("trap"); if (breaks == "the first step") throw new InvalidOperationException("stuck"); }),
                            new KeyValuePair<string, Action>("skills", () => done.Add("skills")));
                        TestRunner.True(string.Join(",", done) == (mayTouch ? "observer,trap,skills" : "observer"), "done: " + string.Join(",", done));
                        TestRunner.True(held.Count == (mayTouch ? 0 : 2), "held back: " + held.Count);
                        TestRunner.True(failures.Count == (breaks == "the observer" || mayTouch && breaks == "the first step" ? 1 : 0), "told: " + string.Join("; ", failures));
                    });
        }
    }
}
