using System;

namespace KingmakerMountedCombat.Domain
{
    // Cavalier Sprint 05A, Order of the Sword (charter C05A-1 to C05A-3). Plain arithmetic with no game type, compiled from source as
    // C# 5 by the focused gate. L is the Cavalier class level.
    internal static class CavalierSwordRules
    {
        internal const int HonorBonus = 2;
        internal const int KnightsDailyUses = 1;
        internal const int KnightsConfirmationBonus = 4;

        // By My Honor: the player picks one of each. The names are the native Alignment values and the native save stats without "Save".
        internal static readonly string[] HonorAlignments =
        {
            "LawfulGood", "NeutralGood", "ChaoticGood", "LawfulNeutral", "TrueNeutral", "ChaoticNeutral", "LawfulEvil", "NeutralEvil", "ChaoticEvil"
        };
        internal static readonly string[] HonorSaves = { "Fortitude", "Reflex", "Will" };

        internal static string HonorKey(string choice) { return "Order.Sword.Honor." + choice; }

        // B = 1 + floor(L / 4) morale on the rider's attack rolls against its own mark, only while mounted.
        internal static int ChallengeAttackBonus(int level, bool againstMark, bool mounted)
        {
            return level > 0 && againstMark && mounted ? 1 + Math.Min(level, 20) / 4 : 0;
        }

        // C: the current Charisma modifier, never negative, on attack and damage rolls against a Knight's mark only.
        internal static int KnightsBonus(int charismaModifier, bool knightsMark) { return knightsMark ? Math.Max(0, charismaModifier) : 0; }

        // Mounted Mastery adds the mount's Strength modifier as it is: unlike Knight's Challenge the rule names the modifier, not a
        // bonus, so a weakened mount with a negative modifier lowers the damage (the engine keeps every hit at 1 or more).
        internal static int MasteryDamage(int mountStrengthModifier, bool qualifyingStrike) { return qualifyingStrike ? mountStrengthModifier : 0; }
    }
}
