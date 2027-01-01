using System;
using System.Collections.Generic;
using System.Reflection;
using Harmony12;
using Kingmaker.UI.LevelUp;
using Kingmaker.UnitLogic.Class.LevelUp;

namespace KingmakerMountedCombat.Diagnostics
{
    // Every level the game's own window opens while a plan retrains somebody, in the order in which they were made. The game opens a window, and the next one within a
    // commit, by a call to every listener: one of them may replace the level before the run can look, for the same character and the same level. Lab-only and read-only.
    internal sealed class RetrainOpenings : IDisposable
    {
        private const string HarmonyId = "kmc.diagnostics.retrain-openings";
        private static RetrainOpenings active;
        private readonly HarmonyInstance harmony = HarmonyInstance.Create(HarmonyId);
        private readonly CharacterBuildController window;
        private readonly List<LevelUpController> made = new List<LevelUpController>();
        private int entered;

        internal RetrainOpenings(CharacterBuildController window)
        {
            if (active != null) throw new InvalidOperationException("The level window is observed already");
            const BindingFlags members = BindingFlags.Static | BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            MethodInfo open = typeof(CharacterBuildController).GetMethod("HandleLevelUpStart", members), start = typeof(LevelUpController).GetMethod("Start", members);
            if (open == null || start == null) throw new MissingMethodException("The level window's opening differs");
            this.window = window;
            active = this;
            try
            {
                harmony.Patch(open, new HarmonyMethod(typeof(RetrainOpenings).GetMethod(nameof(Entering), members)));
                harmony.Patch(start, null, new HarmonyMethod(typeof(RetrainOpenings).GetMethod(nameof(Started), members)));
            }
            catch { Dispose(); throw; }
        }

        internal int Count => made.Count;
        // The level that opening made, or null if it made none.
        internal LevelUpController At(int index) => index < made.Count ? made[index] : null;

        // The one level opened since the last question, or null if there was none or more than one.
        internal LevelUpController Taken()
        {
            var one = made.Count == 1 ? made[0] : null;
            made.Clear();
            return one;
        }

        // Only what the window itself starts: a level made elsewhere (the gamepad's screens, a companion levelled at once) is not in it.
        private static void Entering(CharacterBuildController __instance) { if (active != null && ReferenceEquals(__instance, active.window)) active.entered++; }

        private static void Started(bool instantCommit, LevelUpController __result)
        {
            if (active == null || active.entered == 0 || instantCommit) return;
            active.entered--;
            active.made.Add(__result);
        }

        public void Dispose()
        {
            if (!ReferenceEquals(active, this)) return;
            try { harmony.UnpatchAll(HarmonyId); }
            finally { active = null; }
        }
    }
}
