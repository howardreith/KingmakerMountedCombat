using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // What a character already has when the Cavalier bond is resolved, judged by the companion feature it owns (its AddPet's
    // unit), never by the last selected unit.
    internal enum CavalierExistingPet { None, KmcHorse, KmcRidingDog, StockDog, SupportedMammoth, Other }

    internal enum CavalierBondChoice { NewHorse, NewRidingDog, ContinueExisting }

    // Cavalier charter 01B: the order is resolved first, then exactly one companion. A Cavalier without a companion receives the
    // KMC Horse, or the KMC Riding Dog for Order of the Paw. An existing companion continues and advances; it is never replaced
    // or duplicated. Paw admits no companion but its own Riding Dog. One effective companion rank per Cavalier level, on the
    // same native rank feature every other source uses, so contributions add and the native cap holds.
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

        // Paw is refused before commit to a character whose companion is anything but the KMC Riding Dog; the other orders stay open.
        internal static bool OrderAllowed(CavalierOrder order, CavalierExistingPet pet) =>
            order != CavalierOrder.Paw || pet == CavalierExistingPet.None || pet == CavalierExistingPet.KmcRidingDog;

        internal static IReadOnlyList<CavalierBondChoice> Choices(CavalierOrder order, CavalierExistingPet pet)
        {
            if (!OrderAllowed(order, pet)) return new CavalierBondChoice[0];
            if (pet != CavalierExistingPet.None) return new[] { CavalierBondChoice.ContinueExisting };
            return new[] { order == CavalierOrder.Paw ? CavalierBondChoice.NewRidingDog : CavalierBondChoice.NewHorse };
        }

        // Whether Mounted Combat can seat this rider on the companion (README: the KMC Horse, the KMC Riding Dog for a Small
        // rider, a supported stock Mammoth). A companion that cannot carry the rider still continues and advances.
        internal static bool CanRide(CavalierExistingPet pet, bool smallRider)
        {
            switch (pet)
            {
                case CavalierExistingPet.KmcHorse: return true;
                // The supported Mammoth seats Medium riders only (no Small seat in the rider profiles).
                case CavalierExistingPet.SupportedMammoth: return !smallRider;
                case CavalierExistingPet.KmcRidingDog: return smallRider;
                default: return false;
            }
        }
    }
}
