namespace KingmakerMountedCombat.Domain
{
    // In every Mounted Charge the mount charges too. Each blow of its charge against the original enemy gets the charge's +2 to
    // hit, and it takes the charge's -2 to Armor Class for as long as its rider's own charge effect lasts. A Cavalier's exemption from
    // the penalty is the rider's alone.
    internal static class MountedChargeMountRules
    {
        internal const int AttackBonus = 2;
        internal const int ArmorPenalty = 2;
        // The game's Powerful Charge adds one and a half times Strength to whatever share the blow has.
        internal const float PowerfulStrength = 1.5f;

        // The mount owns its Pounce. The rider's never helps it, and a staggered mount has one attack.
        internal static bool CanPounce(bool byMount, bool chargedEnemy, bool hasPounce, bool staggered) =>
            byMount && chargedEnemy && hasPounce && !staggered;

        // Native's own rule for the attack of a charge (UnitAttack.IsFullAttackRestricted with cooldowns ignored): on a turn the actor's travel does not
        // count, a lost move action does. Outside turns native ignores nothing.
        internal static bool IgnoresTravel(bool onTurn, bool moveActionRestricted) => onTurn && !moveActionRestricted;

        // An attack carried to a different enemy after the charged one fell is an ordinary attack.
        internal static bool Charges(bool byMount, bool chargedEnemy, bool alreadyStruck, bool pouncing) =>
            byMount && chargedEnemy && (!alreadyStruck || pouncing);

        // Inside the roll of that strike. A mount that holds the game's own charge effect already has both numbers from it.
        internal static int Attack(bool chargeStrike, bool opportunity, bool ownEffect, bool alreadyGiven) =>
            chargeStrike && !opportunity && !ownEffect && !alreadyGiven ? AttackBonus : 0;

        // The game's own conditions for the feature, which the mount has itself: its charge's first blow, and not already from an effect on it.
        internal static bool UsesPowerfulCharge(bool chargeStrike, bool firstBlow, bool opportunity, bool ownEffect) =>
            chargeStrike && firstBlow && !opportunity && !ownEffect;

        internal static int Armor(bool charged, bool riderEffectLasts, bool ownEffect) =>
            charged && riderEffectLasts && !ownEffect ? -ArmorPenalty : 0;

        // Whose charge the rider's effect belongs to. One made since the game was loaded is known with its mount, or as made by no Mounted
        // Charge (a charge on foot before mounting). One that came from a save tells by its saved origin, and carries the current mount.
        internal static bool Carried(bool madeHere, bool sameMount, bool savedByMountedCharge, bool ridden) =>
            madeHere ? sameMount : savedByMountedCharge && ridden;
    }
}
