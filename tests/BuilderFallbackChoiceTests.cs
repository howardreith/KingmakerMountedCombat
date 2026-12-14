using System;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Diagnostics;

namespace KingmakerMountedCombat.Tests
{
    // The diagnostic builder's generic fallback (Sprint8Build.Choose for an unpinned selection) through its real choice function.
    internal static class BuilderFallbackChoiceTests
    {
        private sealed class Option
        {
            internal string Key; internal bool Present = true; internal bool Eligible = true; internal bool Faulting; internal bool Legal = true; internal bool Accepts = true;
        }

        private static Option Pick(IList<Option> options, bool avoidFaulting, List<string> offered, out Option[] avoided) =>
            BuilderFallbackChoice.Pick(options, o => o.Present, o => o.Eligible, avoidFaulting ? o => o.Faulting : (Func<Option, bool>)null, o => o.Legal,
                o => o.Key, o => { offered.Add(o.Key); return o.Accepts; }, out avoided);

        internal static void Register(TestRunner runner)
        {
            runner.Run("builder fallback: an ordinary caller (nothing avoided) takes the first legal accepted option by key, as before", () => {
                var options = new[] { new Option { Key = "c" }, new Option { Key = "a", Faulting = true }, new Option { Key = "b" } };
                var offered = new List<string>(); Option[] avoided;
                var chosen = Pick(options, false, offered, out avoided);
                TestRunner.Equal("a", chosen.Key, "The ordinary fallback changed its choice.");
                TestRunner.True(avoided.Length == 0 && offered.SequenceEqual(new[] { "a" }), "The ordinary fallback reported or offered differently.");
            });
            runner.Run("builder fallback: a faulting option is avoided, reported, never offered, and the next safe option is taken", () => {
                var options = new[] { new Option { Key = "c" }, new Option { Key = "a", Faulting = true }, new Option { Key = "b" } };
                var offered = new List<string>(); Option[] avoided;
                var chosen = Pick(options, true, offered, out avoided);
                TestRunner.Equal("b", chosen.Key, "The safe fallback was not taken.");
                TestRunner.True(avoided.Select(o => o.Key).SequenceEqual(new[] { "a" }) && !offered.Contains("a"), "The avoided option was offered or not reported.");
            });
            runner.Run("builder fallback: an option the native controller refuses is passed over for the next legal one", () => {
                var options = new[] { new Option { Key = "a", Accepts = false }, new Option { Key = "b", Legal = false }, new Option { Key = "c" } };
                var offered = new List<string>(); Option[] avoided;
                var chosen = Pick(options, true, offered, out avoided);
                TestRunner.Equal("c", chosen.Key, "A refused or illegal option was taken.");
                TestRunner.True(offered.SequenceEqual(new[] { "a", "c" }), "An illegal option was offered to the controller.");
            });
            runner.Run("builder fallback: a row with no safe option yields nothing (the builder then refuses the level)", () => {
                var options = new[] { new Option { Key = "a", Faulting = true }, new Option { Key = "b", Eligible = false }, new Option { Key = "c", Present = false, Faulting = true } };
                var offered = new List<string>(); Option[] avoided;
                var chosen = Pick(options, true, offered, out avoided);
                TestRunner.True(chosen == null && offered.Count == 0, "A row without a safe option produced or offered a choice.");
                TestRunner.True(avoided.Select(o => o.Key).SequenceEqual(new[] { "a" }), "A missing option was reported as avoided.");
            });
        }
    }
}
