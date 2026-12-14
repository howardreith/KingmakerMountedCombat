namespace KingmakerMountedCombat.Domain
{
    // Cavalier Sprint 02A (charter C02A-1 to C02A-3): the pure Challenge rules, free of game types, so the table and every refusal are
    // testable offline. The native ability, its swift action and its daily resource spend through the engine (the engine owns action
    // budgets and resources); these rules only decide what the engine is asked to do and what the mark changes.
    internal static class CavalierChallengeRules
    {
        internal const int MaximumLevel = 20;
        // C02A-3: Demanding Challenge from level 12, never 11.
        internal const int DemandingChallengeLevel = 12;
        // C02A-2: the rider's AC against everyone but its mark; C02A-3: the target's AC against other attackers (capped at this, never stacked).
        internal const int ChallengeArmorPenalty = 2;
        internal const int DemandingArmorPenalty = 2;

        // C02A-1: 1 + floor((L - 1) / 3) uses per day, 7 at L19 and L20; none below level 1.
        internal static int DailyUses(int cavalierLevel)
        {
            if (cavalierLevel < 1) return 0;
            var level = cavalierLevel > MaximumLevel ? MaximumLevel : cavalierLevel;
            return 1 + (level - 1) / 3;
        }

        // C02A-2: rider melee against its own mark adds the Cavalier level to damage.
        internal static int MarkDamageBonus(int cavalierLevel)
        {
            return cavalierLevel < 1 ? 0 : (cavalierLevel > MaximumLevel ? MaximumLevel : cavalierLevel);
        }

        // The native resource formula (BlueprintAbilityResource.GetMaxAmount, IncreasedByLevelStartPlusDivStep over the Cavalier class
        // alone, no other-class share): BaseValue + max(StartingIncrease + PerStepIncrease * (L - StartingLevel) / LevelStep, 0) once
        // L >= StartingLevel. The blueprint uses these constants; NativeResourceAmount transcribes that branch so the gate can compare
        // it with DailyUses at every level.
        internal const int ResourceBaseValue = 1, ResourceStartingLevel = 4, ResourceStartingIncrease = 1, ResourcePerStepIncrease = 1, ResourceLevelStep = 3;

        internal static int NativeResourceAmount(int cavalierLevel)
        {
            var amount = ResourceBaseValue;
            if (ResourceStartingLevel <= cavalierLevel)
                amount += System.Math.Max(ResourceStartingIncrease + ResourcePerStepIncrease * (cavalierLevel - ResourceStartingLevel) / ResourceLevelStep, 0);
            return amount;
        }

        internal static bool HasDemandingChallenge(int cavalierLevel)
        {
            return cavalierLevel >= DemandingChallengeLevel;
        }

        internal enum ChallengeRefusal
        {
            None,
            NoUsesLeft,
            NoSwiftAction,
            TargetNotHostile,
            TargetNotVisible,
            TargetNotConscious,
            TargetIsCaster,
            MarkAlreadyActive,
            InvalidIdentity
        }

        // C02A-1: whether a Challenge may start. Every refusal costs nothing (the engine is not asked to spend the swift action or a
        // use). One active target per caster: a second target, or the same one again, is refused while a mark is active.
        internal static ChallengeRefusal Evaluate(int usesLeft, bool swiftAvailable, bool targetIsCaster, bool targetHostile, bool targetVisible,
            bool targetConscious, bool casterHasActiveMark)
        {
            if (usesLeft < 1) return ChallengeRefusal.NoUsesLeft;
            if (!swiftAvailable) return ChallengeRefusal.NoSwiftAction;
            if (targetIsCaster) return ChallengeRefusal.TargetIsCaster;
            if (!targetHostile) return ChallengeRefusal.TargetNotHostile;
            if (!targetVisible) return ChallengeRefusal.TargetNotVisible;
            if (!targetConscious) return ChallengeRefusal.TargetNotConscious;
            if (casterHasActiveMark) return ChallengeRefusal.MarkAlreadyActive;
            return ChallengeRefusal.None;
        }

        // C02A-2: the damage bonus applies only to this caster's own melee attack (including an eligible melee attack of opportunity)
        // against its own mark; never ranged, area, pet or another attacker's attack, nor against a different enemy.
        internal static int DamageBonusFor(int cavalierLevel, bool attackerIsCaster, bool targetIsCastersMark, bool melee, bool area, bool petAttack)
        {
            return attackerIsCaster && targetIsCastersMark && melee && !area && !petAttack ? MarkDamageBonus(cavalierLevel) : 0;
        }

        // C02A-2: the caster's AC penalty applies against every attacker except its own mark, while the mark is active.
        internal static int CasterArmorPenaltyAgainst(bool markActive, bool attackerIsCastersMark)
        {
            return markActive && !attackerIsCastersMark ? ChallengeArmorPenalty : 0;
        }

        // C02A-3: the target's AC is reduced against an attacker while at least one OTHER caster with Demanding Challenge actually
        // threatens it as its mark: an attacker is exempt only from its own effect (a second source still applies to it), and any
        // number of sources is capped at one penalty (never stacked).
        internal static int DemandingPenaltyFor(int threateningDemandingSourcesOtherThanAttacker)
        {
            return threateningDemandingSourcesOtherThanAttacker > 0 ? DemandingArmorPenalty : 0;
        }
    }
}
