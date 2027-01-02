namespace KingmakerMountedCombat.Domain
{
    // Cavalier Sprint 05B (charter C05B-1 to C05B-3): the pure Order of the Lion rules, free of game types. L is the source's Cavalier
    // class level, C its Charisma modifier at the cast, never below 0. Stacking is native (dodge stacks; the highest competence and
    // the highest shield bonus apply).
    internal static class CavalierLionRules
    {
        internal const int MaximumLevel = 20;
        internal const int CallRangeFeet = 60;
        internal const int CallAttackBonus = 1;
        internal const int KingRangeFeet = 30;
        internal const int KingRounds = 1;
        internal const int KingUsesPerCombat = 1;
        internal const int LiegeShieldBonus = 2;

        internal static int Clamp(int level) { return level < 0 ? 0 : (level > MaximumLevel ? MaximumLevel : level); }

        // B = 1 + floor(L / 4), only against the live mark's own attacks.
        internal static int ChallengeDodge(int level, bool attackerIsMark) { return attackerIsMark && Clamp(level) > 0 ? 1 + Clamp(level) / 4 : 0; }

        internal static int CallRounds(int level) { return Clamp(level); }

        internal static int Charisma(int modifier) { return modifier > 0 ? modifier : 0; }

        // A recipient at the cast: the source or its ally, conscious, in range and line of sight (both native).
        internal static bool Receives(bool ally, bool conscious, bool inRange) { return ally && conscious && inRange; }

        // Every effect that frightens is a fear effect, whether or not its native blueprint carries the fear descriptor.
        internal static int FearSaveBonus(int charisma, bool fear, bool frightens) { return fear || frightens ? Charisma(charisma) : 0; }

        // One extra roll at most: a roll another effect already rerolls is left as it is.
        // And only the save's original die, never one that replaces it.
        internal static bool MayRollTwice(bool original, int rerolls) { return original && rerolls == 0; }

        // For the King's use returns when the party's combat ends, and when its owner joins a combat the party was not yet in.
        internal static bool RenewsOnJoin(bool ownerJoined, bool partyAlreadyInCombat) { return ownerJoined && !partyAlreadyInCombat; }

        // Shield bonuses do not stack: what the bonus adds beyond the best other one.
        internal static int LiegeAdds(int bonus, int bestOther) { return bonus > bestOther ? bonus - (bestOther > 0 ? bestOther : 0) : 0; }

        // Shields of one kind that do not stack: only the best bonus (and the worst penalty) counts. What the others add up to never changed the armor class.
        internal static int ShieldIdle(int[] notStacking)
        {
            int all = 0, best = 0, worst = 0;
            foreach (int one in notStacking) { all += one; if (one > best) best = one; if (one < worst) worst = one; }
            return all - best - worst;
        }

        // A shield is lost once for one attack. Each of these effects took what the shields add up to (as a positive number), and a weapon that passes
        // shields takes that again at the end. Of the effects' losses this one stays: none beside such a weapon; of several the largest, but no more
        // than the shields had raised the armor class; a single one as it is.
        internal static int ShieldLossKept(int[] taken, bool bypassed, int raised)
        {
            int most = 0;
            foreach (int one in taken) if (one > most) most = one;
            return bypassed ? 0 : taken.Length > 1 && most > raised ? (raised > 0 ? raised : 0) : most;
        }

        internal static int LiegeBonus(bool sourceConscious, bool self, bool ally, bool adjacent) { return sourceConscious && !self && ally && adjacent ? LiegeShieldBonus : 0; }

        // An attack he takes on himself: an enemy's, that enemy in his reach, against another creature beside him that is not his enemy.
        // He must be in the fight; whether he still has the immediate action is the engine's answer.
        internal static bool Redirects(bool chosen, bool fighting, bool hostile, bool onEnemy, bool adjacent, bool inReach) { return chosen && fighting && hostile && !onEnemy && adjacent && inReach; }
    }
}
