using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // Cavalier charter 01B, and the companion choices added after 0.3.4: the order is resolved first, then exactly one companion. A Cavalier
    // without a companion chooses one of CavalierMounts.All, in every order. An existing companion that the native companion rank advances
    // continues; it is never replaced or duplicated. One effective companion rank per Cavalier level, on the same native rank feature every
    // other source uses, so contributions add and the native cap holds. Who can ride what is decided by the supported mount profiles and the
    // sizes of the moment, never here.
    internal static class CavalierBondPolicy
    {
        internal const int RankCap = HorseCompanionProgressionPolicy.MaximumRank;

        // The bond choice adds the level 1 rank when applied; the bond progression adds one at each later Cavalier level.
        internal static int RanksFromCavalier(int cavalierLevel) => Math.Max(0, Math.Min(CavalierProgressionTable.MaximumLevel, cavalierLevel));
        internal static bool ProgressionGrantsRank(int cavalierLevel) => cavalierLevel >= 2 && cavalierLevel <= CavalierProgressionTable.MaximumLevel;

        // The Paladin's Divine Mount adds its rank at 5 for every level so far and one per later level (DivineMountPolicy).
        internal static int RanksFromPaladin(int paladinLevel) => DivineMountPolicy.ExpectedRankFromPaladin(Math.Min(DivineMountPolicy.MaximumClassLevel, paladinLevel));

        internal static int EffectiveRank(int cavalierLevel, int paladinLevel, int otherRanks) =>
            Math.Min(RankCap, RanksFromCavalier(cavalierLevel) + RanksFromPaladin(paladinLevel) + Math.Max(0, otherRanks));

        internal static int ExpectedPetHitDice(int cavalierLevel, int paladinLevel, int otherRanks) =>
            HorseCompanionProgressionPolicy.ExpectedCharacterLevel(EffectiveRank(cavalierLevel, paladinLevel, otherRanks));
    }
}
