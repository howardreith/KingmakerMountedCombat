using System;
using System.Reflection;
using Harmony12;
using Kingmaker.Achievements;

namespace KingmakerMountedCombat.Diagnostics
{
    // A plan arranges quests, kingdoms and victories nobody has played, on a computer where the owner's own account is signed in. From before its first step to the end of this process no achievement is
    // unlocked or counted, and the game's messenger to the store stands still. A test process plays no campaign afterwards, so nothing is ever given back.
    internal static class PlanAchievementHold
    {
        private static readonly string HarmonyId = "KingmakerMountedCombat.PlanAchievementHold";
        private static bool held;
        internal static int Refused { get; private set; }

        internal static void Begin()
        {
            if (held) return;
            const BindingFlags all = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            var harmony = HarmonyInstance.Create(HarmonyId);
            foreach (var method in new[] { typeof(AchievementEntity).GetMethod("Unlock", all, null, Type.EmptyTypes, null), typeof(AchievementEntity).GetMethod("IncrementCounter", all, null, Type.EmptyTypes, null) })
                harmony.Patch(method ?? throw new MissingMethodException("The game's achievements changed."), new HarmonyMethod(typeof(PlanAchievementHold).GetMethod(nameof(Refuse), BindingFlags.Static | BindingFlags.NonPublic)));
            harmony.Patch(typeof(SteamAchievementsManager).GetMethod("Update", all, null, Type.EmptyTypes, null) ?? throw new MissingMethodException("The game's achievements changed."),
                new HarmonyMethod(typeof(PlanAchievementHold).GetMethod(nameof(Still), BindingFlags.Static | BindingFlags.NonPublic)));
            held = true;
        }

        private static bool Refuse() { Refused++; return false; }
        private static bool Still() => false;
    }
}
