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

        // One character levelled to reach: "level:feat" per Tactician choice. pin is the first hire's "1:feat" row.
        private static List<string> Hire(string pin, int reach, bool consume)
        {
            var pins = new Dictionary<string, string>(StringComparer.Ordinal);
            if (pin != null) pins["tactician"] = pin.Substring(2);
            var held = new List<string>(); var rows = new List<string>();
            for (var level = 1; level <= reach; level++)
            {
                if (level == 1 || level == 9 || level == 17)
                {
                    var options = new[] { "d", "c", "b", "a" }.Select(k => new Option { Key = k, Legal = !held.Contains(k), Accepts = !held.Contains(k) }).ToArray();
                    Option chosen, accepted = null; Option[] avoided;
                    if (BuilderFallbackChoice.Pinned(pins, "tactician", options, o => o.Key, out chosen)) { if (chosen.Accepts) accepted = chosen; }
                    else accepted = chosen = Pick(options, false, new List<string>(), out avoided);
                    if (accepted == null) throw new InvalidOperationException("refused " + chosen?.Key + " at " + level);
                    held.Add(accepted.Key); rows.Add(level + ":" + accepted.Key);
                }
                if (level == 1 && consume) BuilderFallbackChoice.ConsumeFirstLevelPin(pins, "tactician");
            }
            return rows;
        }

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
            // F3: the two-hire path of CavalierHires through the builder's own selection logic (Pinned, then Pick). The Tactician
            // selection opens at 1, 9 and 17 and each feat has one rank, so a feat already held is neither legal nor accepted.
            runner.Run("tactician hires: the second hire takes the first hire's level-1 feat and three different earned feats by 20", () => {
                var first = Hire(null, 20, true); var second = Hire(first[0], 20, true);
                TestRunner.Equal("1:a,9:b,17:c", string.Join(",", first), "The unpinned hire did not take three different feats.");
                TestRunner.Equal("1:a,9:b,17:c", string.Join(",", second), "The pinned hire did not share the first feat and take two others.");
                TestRunner.Equal("1:d,9:a,17:b", string.Join(",", Hire("1:d", 20, true)), "A pin other than the first legal feat was not honoured once.");
                TestRunner.Equal("1:a", string.Join(",", Hire(first[0], 5, true)), "A level-5 hire took more than its one choice.");
            });
            runner.Run("tactician hires: a pin kept past level 1 (the defect) is refused at level 9", () => {
                try { Hire("1:a", 20, false); }
                catch (InvalidOperationException error) { TestRunner.Equal("refused a at 9", error.Message, "The kept pin failed for another reason."); return; }
                throw new InvalidOperationException("The kept pin was accepted twice.");
            });
            runner.Run("tactician hires: consuming one pin keeps the others and a later deliberate pin", () => {
                var pins = new Dictionary<string, string>(StringComparer.Ordinal) { { "order", "sword" }, { "tactician", "a" } };
                BuilderFallbackChoice.ConsumeFirstLevelPin(pins, "tactician"); BuilderFallbackChoice.ConsumeFirstLevelPin(pins, "tactician");
                TestRunner.True(pins.Count == 1 && pins["order"] == "sword", "Another pin was consumed.");
                pins["tactician"] = "c"; Option chosen;
                TestRunner.True(BuilderFallbackChoice.Pinned(pins, "tactician", new[] { new Option { Key = "a" }, new Option { Key = "c" } }, o => o.Key, out chosen) && chosen.Key == "c", "The later pin was not used.");
            });
        }
    }
}
