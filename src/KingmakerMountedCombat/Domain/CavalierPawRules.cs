using System;

namespace KingmakerMountedCombat.Domain
{
    // Cavalier Sprint 06B, Order of the Paw: the charter numbers and decisions, free of engine types.
    internal static class CavalierPawRules
    {
        internal const int WardRangeFeet = 30;
        internal const int WardMinutes = 1;
        internal const int WardDailyUses = 1;
        internal const int WardBonus = 4;
        internal const int FerocityBonus = 4;
        internal const int GiantSlayerLevel = 15;
        internal const int GiantSlayerSizes = 2;

        internal static readonly string[] Wards = { "Fortitude", "Reflex", "Will" };

        // The dodge bonus the ridden dog has against every attacker, only while the dog itself threatens the rider's mark.
        internal static int ChallengeDodge(int level, bool dogThreatensMark)
        {
            return level < 1 || !dogThreatensMark ? 0 : 1 + Math.Min(level, 20) / 4;
        }

        // A unit with the toggle reacts as its toggle says, whoever controls it now. Without one, only a unit the player does not control reacts.
        internal static bool Reacts(bool hasToggle, bool toggleOn, bool playerControlled)
        {
            return hasToggle ? toggleOn : !playerControlled;
        }

        // Untyped melee damage against the rider's own mark, from 15th level, at least two current size categories larger.
        internal static int GiantSlayerDamage(int level, bool melee, bool mark, int sizesLarger)
        {
            return level >= GiantSlayerLevel && melee && mark && sizesLarger >= GiantSlayerSizes ? Math.Min(level, 20) / 2 : 0;
        }
    }
}
