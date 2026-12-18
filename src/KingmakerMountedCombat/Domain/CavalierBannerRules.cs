namespace KingmakerMountedCombat.Domain
{
    // Cavalier Sprint 03B (charter C03B-1 to C03B-3): the pure Banner and Greater Banner rules, free of game types. Membership is the
    // native 60-foot area around a conscious source (native footprint and line of sight); morale stacking is native (the highest
    // morale bonus applies). L is the source's Cavalier class level.
    internal static class CavalierBannerRules
    {
        internal const int MaximumLevel = 20;
        internal const int BannerLevel = 5;
        internal const int GreaterBannerLevel = 14;
        internal const int RangeFeet = 60;
        internal const int GreaterBannerBonus = 2;

        internal static int Clamp(int level) { return level < 0 ? 0 : (level > MaximumLevel ? MaximumLevel : level); }

        internal static bool HasBanner(int level) { return Clamp(level) >= BannerLevel; }

        internal static bool HasGreaterBanner(int level) { return Clamp(level) >= GreaterBannerLevel; }

        // C03B-1: +2/+3/+4/+5 morale on saves against fear at 5/10/15/20.
        internal static int FearBonus(int level) { return HasBanner(level) ? 2 + (Clamp(level) - BannerLevel) / 5 : 0; }

        // C03B-1: +1/+2/+3/+4 morale on charge attack rolls at 5/10/15/20.
        internal static int ChargeBonus(int level) { return HasBanner(level) ? 1 + (Clamp(level) - BannerLevel) / 5 : 0; }

        // C03B-1: from 14, a separate +2 morale on saves against charm or compulsion.
        internal static int CharmCompulsionBonus(int level) { return HasGreaterBanner(level) ? GreaterBannerBonus : 0; }

        // One save, one morale bonus: the two Banner terms are both morale, so the native descriptor rule applies the higher once.
        internal static int SaveBonus(int level, bool fear, bool charmOrCompulsion) { return SaveBonus(level, fear, charmOrCompulsion, HasGreaterBanner(level)); }

        // The charm/compulsion term follows the source's actual Greater Banner feature (an archetype may remove it).
        internal static int SaveBonus(int level, bool fear, bool charmOrCompulsion, bool greaterBanner)
        {
            var a = fear ? FearBonus(level) : 0;
            var b = charmOrCompulsion && greaterBanner && HasBanner(level) ? GreaterBannerBonus : 0;
            return a > b ? a : b;
        }

        // C03B-3: only an actual charge attack roll (never an attack of opportunity) by a current beneficiary who can see the banner.
        internal static int ChargeAttackBonus(int level, bool isCharge, bool attackOfOpportunity, bool beneficiary, bool canSee)
        {
            return isCharge && !attackOfOpportunity && beneficiary && canSee ? ChargeBonus(level) : 0;
        }

        // C03B-2: a member benefits while it is an ally of a conscious source (not unconscious, dead or asleep) and can see it (not
        // blinded; an invisible source only with See Invisibility). Range and line of sight are the native area's membership.
        internal static bool Benefits(bool sourceConscious, bool ally, bool blind) { return sourceConscious && ally && !blind; }
        internal static bool Benefits(bool sourceConscious, bool ally, bool blind, bool sourceHidden) { return Benefits(sourceConscious, ally, blind || sourceHidden); }

        // C03B-2 "allies who can see it", for every recipient including the source itself: a blinded recipient never sees the banner
        // (a blinded source gains nothing from its own Banner); an invisible source is seen by itself or by a recipient with See
        // Invisibility. The source's own blindness is not an input: a conscious blinded source still helps its sighted allies.
        internal static bool CanSee(bool recipientBlind, bool recipientIsSource, bool sourceInvisible, bool recipientSeesInvisible)
        {
            return !recipientBlind && (recipientIsSource || !sourceInvisible || recipientSeesInvisible);
        }
    }
}
