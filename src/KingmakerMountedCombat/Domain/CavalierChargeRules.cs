using System;

namespace KingmakerMountedCombat.Domain
{
    // The one maneuver a level 11 cavalier may add to the qualifying charge strike. Off is the default.
    internal enum CavalierManeuver { Off, Trip, BullRush }

    // Cavalier Sprint 04: Mighty Charge (level 11), and the level 20 capstones. Plain arithmetic with no game type (charter
    // "Charge arithmetic" and C04A to C04C), compiled from source as C# 5 by the focused gates.
    internal static class CavalierChargeRules
    {
        internal const int MightyLevel = 11;
        internal const int CapstoneLevel = 20;

        internal static bool HasMightyCharge(int level, bool feature) { return feature && level >= MightyLevel; }
        internal static bool HasCapstone(int level, bool feature) { return feature && level >= CapstoneLevel; }

        // Both toggles on is not a choice: nothing is attempted until the player resolves it.
        internal static CavalierManeuver Preference(bool trip, bool bullRush)
        {
            if (trip == bullRush) return CavalierManeuver.Off;
            return trip ? CavalierManeuver.Trip : CavalierManeuver.BullRush;
        }

        // What the native life tick will decide from the damage already applied, without running it: a hit is complete before the engine
        // updates anyone's life state. Doomed covers the native marks, petrification and lethal negative levels.
        internal static bool StaysConscious(bool conscious, bool doomed, bool regenerates, bool ferocious, int damage, int nonlethalDamage, int hitPoints, int constitution)
        {
            if (!conscious || doomed) return false;
            if (regenerates) return damage < hitPoints || ferocious;
            if (damage >= hitPoints + constitution) return false;
            return damage + nonlethalDamage < hitPoints || ferocious;
        }

        // M: Supreme Charge doubles, a longspear (this game's lance) triples; Transfixing Charge is one step higher.
        internal static int ChargeMultiplier(bool transfixing, bool longspear)
        {
            return (transfixing ? 3 : 2) + (longspear ? 1 : 0);
        }

        // M + K - 1, with K = 1 for a hit that is not a confirmed critical.
        internal static int CombinedMultiplier(int chargeMultiplier, int criticalMultiplier)
        {
            return Math.Max(1, chargeMultiplier) + Math.Max(1, criticalMultiplier) - 1;
        }

        // Supreme Charge: one Will save per confirmed critical, DC 10 + the current base attack bonus.
        internal static int SupremeDifficultyClass(int baseAttackBonus) { return 10 + baseAttackBonus; }
    }
}
