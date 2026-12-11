using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    // Proper Flanking 2 compatibility (owner report 2026-12-11, Wolf Lair; docs/PROPER-FLANKING-COVER-COMPATIBILITY.md).
    // Proper Flanking 2 measures soft cover between a target and an attacker from every living, standing creature around the
    // midpoint of the two, and a mounted pair's two members always stand inside each other's body: the rider's position is its
    // saddle point, a few centimetres from the mount's centre. Each partner therefore counted as cover for the other, and its
    // attack-of-opportunity patch refuses every request whose cover mask is not zero. The rules here say which single
    // contribution this mod removes, and how Proper Flanking reads the mask that remains; the mask is Proper Flanking's own
    // value and is not changed in any other way.
    internal static class MountedCoverPartnerPolicy
    {
        // Proper Flanking 2's Cover.CoverType flag values (1.2.3, read from the installed assembly by
        // scripts/Test-ProperFlankingCoverCompatibility.ps1).
        internal const int None = 0;
        internal const int Low = 1;
        internal const int Left = 2;
        internal const int Right = 4;
        internal const int Center = 8;
        internal const int High = 16;
        internal const int Full = Left | Right | Center;
        internal const int NoCover = Low | High;

        // A provider's contribution is the mounted partner's own when the provider and the target, or the provider and the
        // attacker, are the two distinct members of one current mounted pair. Only that contribution is removed; another
        // creature's cover, a pair's cover between two units outside it and every exemption Proper Flanking applies are kept.
        internal static bool ExcludesPartner(bool providerPairsWithTarget, bool providerPairsWithAttacker) =>
            providerPairsWithTarget || providerPairsWithAttacker;

        // What Proper Flanking's aggregation receives for one provider: its own contribution, or none for the partner. The
        // exclusion happens before Proper Flanking counts providers, combines their flags and returns early on full cover.
        internal static int Contribution(int contribution, bool providerPairsWithTarget, bool providerPairsWithAttacker) =>
            ExcludesPartner(providerPairsWithTarget, providerPairsWithAttacker) ? None : contribution;

        // Proper Flanking's own readings of a mask (Cover.isFull, isNone, isPartial), for the diagnostics. Its armour-class patch
        // uses them; its attack-of-opportunity patch does not: it refuses on any non-zero mask, High or Low alone included.
        internal static bool IsFull(int mask) => (~mask & Full) == 0;

        internal static bool IsNone(int mask) => (mask | NoCover) == NoCover;

        internal static bool IsPartial(int mask) => !IsFull(mask) && !IsNone(mask);

        internal static bool RefusesOpportunity(int mask) => mask != None;

        internal static string ArmourClassReading(int mask) => IsFull(mask) ? "full" : IsPartial(mask) ? "partial" : "none";

        internal static string Describe(int mask)
        {
            if (mask == None) return "None";
            var parts = new List<string>();
            if ((mask & High) != 0) parts.Add("High");
            if ((mask & Low) != 0) parts.Add("Low");
            if ((mask & Center) != 0) parts.Add("Center");
            if ((mask & Left) != 0) parts.Add("Left");
            if ((mask & Right) != 0) parts.Add("Right");
            var rest = mask & ~(High | Low | Center | Left | Right);
            if (rest != 0) parts.Add("0x" + rest.ToString("X"));
            return string.Join("|", parts.ToArray());
        }
    }
}
