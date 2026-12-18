namespace KingmakerMountedCombat.Domain
{
    // Cavalier Sprint 06A (charter C06A-1 to C06A-3): the pure Order of the Shroud rules, free of game types. "Marked undead" is the
    // live mark of this rider's own Challenge whose target has the native undead type when the rule is used. Stacking is native.
    internal static class CavalierShroudRules
    {
        internal const int MaximumLevel = 20;
        internal const double AttackSeconds = 60;
        internal const int StandMorale = 2;

        // B = 1 + floor(L / 4).
        internal static int Morale(int level)
        {
            return level < 1 ? 0 : 1 + (level > MaximumLevel ? MaximumLevel : level) / 4;
        }

        // C06A-1: morale on the rider's attack rolls for the first minute of game time of that Challenge.
        internal static int AttackBonus(int level, bool markedUndead, double secondsSinceChallenge)
        {
            return markedUndead && secondsSinceChallenge >= 0 && secondsSinceChallenge < AttackSeconds ? Morale(level) : 0;
        }

        // C06A-1 and C06A-3: C = max(0, Charisma modifier), as deflection.
        internal static int Deflection(int charismaModifier, bool markedUndead, bool confirmationOnly, bool confirmation)
        {
            return markedUndead && charismaModifier > 0 && (confirmation || !confirmationOnly) ? charismaModifier : 0;
        }

        // C06A-3: a melee hit by the marked undead on the rider or on an ally adjacent to him.
        internal static bool MayStand(bool markedUndead, bool hit, bool melee, bool onRider, bool onAlly, bool adjacent)
        {
            return markedUndead && hit && melee && (onRider || onAlly && adjacent);
        }
    }
}
