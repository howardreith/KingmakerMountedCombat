namespace KingmakerMountedCombat.Domain
{
    // Cavalier Sprint 05C (charter C05C-1 to C05C-3): the pure Order of the Cockatrice rules, free of game types. L is the Cavalier
    // class level.
    internal static class CavalierCockatriceRules
    {
        internal const int MaximumLevel = 20;
        internal const int BraggartAttackBonus = 2;
        internal const int TriumphUsesPerDay = 1;
        internal const int TriumphRounds = 1;

        // C05C-1: B = 1 + floor(L / 4) morale on melee damage against the mark, while the Cavalier alone threatens it.
        internal static int ChallengeDamage(int level, bool melee, bool soleThreat)
        {
            if (level < 1 || !melee || !soleThreat) return 0;
            return 1 + (level > MaximumLevel ? MaximumLevel : level) / 4;
        }

        // C05C-1: +2 morale on a melee attack roll against a creature that is demoralized and still shaken by it.
        internal static int BraggartAttack(bool melee, bool demoralized, bool shaken)
        {
            return melee && demoralized && shaken ? BraggartAttackBonus : 0;
        }

        // C05C-2: another creature's confirmed critical hit on a living foe the Cavalier threatens, with an attack of opportunity left.
        // Never a critical scored by an attack that Steal Glory itself gave.
        internal static bool StealsGlory(bool confirmed, bool hit, bool own, bool fromStealGlory, bool livingFoe, bool available, bool threatens)
        {
            return confirmed && hit && !own && !fromStealGlory && livingFoe && available && threatens;
        }

        // C05C-3: C = max(0, Charisma modifier).
        internal static int TriumphBonus(int charismaModifier) { return charismaModifier > 0 ? charismaModifier : 0; }

        // C05C-3: an automatic hit has no roll that could threaten, and the native automatic-hit path ignores critical immunity.
        internal static bool ConfirmsThreat(bool automaticHit) { return !automaticHit; }
    }
}
