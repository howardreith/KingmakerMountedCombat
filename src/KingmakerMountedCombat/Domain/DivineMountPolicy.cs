using System;
using System.Collections.Generic;
using System.Linq;

namespace KingmakerMountedCombat.Domain
{
    internal enum DivineMountCelestialTier
    {
        Lesser,
        Standard,
        Greater
    }

    /// <summary>
    /// PAL-01's numbers, from the Core Rulebook's Divine Bond with the adaptations in docs/SPRINT8-PALADIN-MOUNT.md.
    /// Paladin level is the effective druid level, one companion rank per level from the bond's level on.
    /// </summary>
    internal static class DivineMountPolicy
    {
        internal const int BondLevel = 5, MaximumClassLevel = 20;
        internal const int IntelligenceBonus = 4;
        internal const int CelestialLevel = 11, SpellResistanceLevel = 15, SpellResistanceBonus = 11;
        internal const int LesserCelestialResistance = 5;
        internal const int CelestialReduction = 5, GreaterCelestialReduction = 10, CelestialResistance = 10, GreaterCelestialResistance = 15;
        internal const int SmiteUsesPerDay = 1;

        // Paladin 11 unlocks the template. The Bestiary's table reads the creature's actual Hit Dice: 1-4, 5-10, 11+.
        internal static DivineMountCelestialTier CelestialTier(int hitDice) =>
            hitDice >= 11 ? DivineMountCelestialTier.Greater : hitDice >= 5 ? DivineMountCelestialTier.Standard : DivineMountCelestialTier.Lesser;

        // A mount's smite reaches only its own current target, on a live mark that mount placed.
        internal static bool SmiteApplies<TUnit>(IEnumerable<TUnit> markSources, TUnit attacker, TUnit currentTarget, TUnit target) where TUnit : class =>
            attacker != null && target != null && ReferenceEquals(currentTarget, target) && markSources.Any(source => ReferenceEquals(source, attacker));

        // Another mount's mark never stands in the way of this one's.
        internal static bool MayMark<TUnit>(IEnumerable<TUnit> markSources, TUnit attacker, TUnit currentTarget, TUnit target) where TUnit : class =>
            !SmiteApplies(markSources, attacker, currentTarget, target);

        // Gaining levels is no rest. How much of the mount's smite a level-up must give back up again: never more than it handed out, so a
        // use that was there before stays, and one that is spent meanwhile stays spent.
        internal static int UnearnedSmiteUses(int beforeLevels, int afterLevels) => Math.Max(0, afterLevels - beforeLevels);

        // Uses of the call: one at the bond's level, one more every four levels, four at 17th.
        // While mounted Celestial Smite works from where the mount stands. Unmounted, the native approach is untouched.
        internal static bool MountedSmiteNeedsApproach(bool mounted, float sqrDistance, float approachRadius, bool lineBlocked) =>
            mounted && (sqrDistance > approachRadius * approachRadius || lineBlocked);

        internal static int CallUses(int paladinLevel) =>
            paladinLevel < BondLevel ? 0 : 1 + (Math.Min(paladinLevel, 17) - BondLevel) / 4;

        internal static bool GrantsAdditionalCall(int paladinLevel) =>
            paladinLevel > BondLevel && CallUses(paladinLevel) > CallUses(paladinLevel - 1);

        internal static int SpellResistance(int paladinLevel) =>
            paladinLevel < SpellResistanceLevel ? 0 : paladinLevel + SpellResistanceBonus;

        // The choice's ranks, then one from the Paladin-only progression at each later level.
        internal static int ExpectedRankFromPaladin(int paladinLevel) => paladinLevel < BondLevel ? 0 : paladinLevel;

        // The class's later weapon-bond entries reach only a character without the mount bond.
        internal static bool KeepsLevelEntryFeature(bool isWeaponBondUpgrade, bool hasDivineMount) =>
            !isWeaponBondUpgrade || !hasDivineMount;

        // A class-levelled character outside the party has no one to make the choice, and keeps the stock bond.
        internal static bool SubstitutesStockBond(bool isPlayerFaction) => !isPlayerFaction;

        // Known issues Sprint 7 (U03): which bond the class progression panel describes for the character it shows (the
        // committed unit or the level-up/respec preview, whichever descriptor native passes). Read afresh each time.
        internal static DivineBondDisplayPath ProgressionDisplayPath(bool choiceApplied, bool substitutesStockBond,
            bool hasDivineMount, bool hasWeaponBond)
        {
            // The grant filter drops the upgrades for a mount owner whether or not the choice is currently applied.
            if (hasDivineMount) return DivineBondDisplayPath.DivineMount;
            if (!choiceApplied || substitutesStockBond) return DivineBondDisplayPath.Stock;
            return hasWeaponBond ? DivineBondDisplayPath.WeaponBond : DivineBondDisplayPath.Undecided;
        }

        // A weapon-bond upgrade row is promised only on a path that receives it: the stock class and a chosen Weapon Bond.
        // An undecided bond promises neither path's upgrades; the level-5 Divine Bond row names both choices.
        internal static bool ShowsProgressionRow(bool isWeaponBondUpgrade, DivineBondDisplayPath path) =>
            !isWeaponBondUpgrade || path == DivineBondDisplayPath.Stock || path == DivineBondDisplayPath.WeaponBond;
    }

    internal enum DivineBondDisplayPath
    {
        Stock,
        WeaponBond,
        DivineMount,
        Undecided
    }
}
