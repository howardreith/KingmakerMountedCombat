using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using Harmony12;
using Kingmaker.UI.LevelUp;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Class.LevelUp;
using Newtonsoft.Json.Linq;

namespace KingmakerMountedCombat.Diagnostics
{
    // Every level the game's own window opens while a plan retrains somebody, in the order in which they were made. The game opens a window, and the next one within a
    // commit, by a call to every listener: one of them may replace the level before the run can look, for the same character and the same level. Lab-only and read-only.
    internal sealed class RetrainOpenings : IDisposable
    {
        private const string HarmonyId = "kmc.diagnostics.retrain-openings";
        private const BindingFlags Members = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
        private static RetrainOpenings active;
        private readonly HarmonyInstance harmony = HarmonyInstance.Create(HarmonyId);
        private readonly CharacterBuildController window;
        private readonly List<LevelUpController> made = new List<LevelUpController>();
        private readonly List<bool> outer = new List<bool>();
        private static int depth;

        internal RetrainOpenings(CharacterBuildController window)
        {
            if (active != null) throw new InvalidOperationException("The level window is observed already");
            var open = typeof(CharacterBuildController).GetMethod("HandleLevelUpStart", Members);
            if (open == null) throw new MissingMethodException("The level window's opening differs");
            this.window = window;
            active = this;
            try { harmony.Patch(open, null, null, new HarmonyMethod(typeof(RetrainOpenings).GetMethod(nameof(Observed), Members))); }
            catch { Dispose(); throw; }
        }

        internal int Count => made.Count;

        // The level that the first opening from there on made, or null if it made none. One that somebody opened while that level was still being made is not it.
        internal LevelUpController At(int index)
        {
            for (; index < made.Count; index++) if (outer[index]) return made[index];
            return null;
        }

        // The one level opened since the last question, or null if there was none or more than one.
        internal LevelUpController Taken()
        {
            var one = made.Count == 1 ? made[0] : null;
            made.Clear();
            outer.Clear();
            return one;
        }

        // The window's own handler makes the level by one call. That call alone is observed, and before the window shows itself and calls its listeners: an opening that
        // the handler refuses, and a level made elsewhere (the gamepad's screens, a companion levelled at once), are not in it.
        private static IEnumerable<CodeInstruction> Observed(IEnumerable<CodeInstruction> code)
        {
            var start = typeof(LevelUpController).GetMethod("Start", Members); var calls = 0;
            foreach (var each in code)
            {
                if (start != null && Equals(each.operand, start))
                {
                    calls++;
                    var window = new CodeInstruction(OpCodes.Ldarg_0) { labels = new List<Label>(each.labels) };
                    each.labels.Clear();
                    each.opcode = OpCodes.Call;
                    each.operand = typeof(RetrainOpenings).GetMethod(nameof(Start), Members);
                    yield return window;
                }
                yield return each;
            }
            if (calls != 1) throw new InvalidOperationException("The level window makes its level by " + calls + " calls");
        }

        private static LevelUpController Start(UnitDescriptor unit, bool instantCommit, JToken unitJson, Action onSuccess, LevelUpState.CharBuildMode mode, CharacterBuildController window)
        {
            LevelUpController level;
            depth++;
            try { level = LevelUpController.Start(unit, instantCommit, unitJson, onSuccess, mode); }
            finally { depth--; }
            Record(window, level, depth == 0);
            return level;
        }

        private static void Record(CharacterBuildController window, LevelUpController level, bool whole)
        {
            if (active == null || !ReferenceEquals(window, active.window)) return;
            active.made.Add(level);
            active.outer.Add(whole);
        }

        public void Dispose()
        {
            if (!ReferenceEquals(active, this)) return;
            try { harmony.UnpatchAll(HarmonyId); }
            finally { active = null; }
        }
    }
}
