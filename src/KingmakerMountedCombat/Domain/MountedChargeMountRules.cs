namespace KingmakerMountedCombat.Domain
{
    // Owner decision of 25 December 2026: in every Mounted Charge the mount charges too. Its one strike at the end gets the charge's +2 to
    // hit, and it takes the charge's -2 to Armor Class for as long as its rider's own charge effect lasts. A Cavalier's exemption from
    // the penalty is the rider's alone.
    internal static class MountedChargeMountRules
    {
        internal const int AttackBonus = 2;
        internal const int ArmorPenalty = 2;

        // The strike counts as a charge attack: the mount's own first blow of this order, against the enemy the pair charged. An attack
        // carried on to another enemy after the charged one fell is an ordinary one.
        internal static bool Charges(bool byMount, bool chargedEnemy, bool alreadyStruck) => byMount && chargedEnemy && !alreadyStruck;

        // Inside the roll of that strike. A mount that holds the game's own charge effect already has both numbers from it.
        internal static int Attack(bool chargeStrike, bool opportunity, bool ownEffect, bool alreadyGiven) =>
            chargeStrike && !opportunity && !ownEffect && !alreadyGiven ? AttackBonus : 0;

        internal static int Armor(bool charged, bool riderEffectLasts, bool ownEffect) =>
            charged && riderEffectLasts && !ownEffect ? -ArmorPenalty : 0;

        // Whose charge the rider's effect belongs to. One made since the game was loaded is known with its mount, or as made by no Mounted
        // Charge (a charge on foot before mounting). One that came from a save tells by its saved origin, and carries the current mount.
        internal static bool Carried(bool madeHere, bool sameMount, bool savedByMountedCharge, bool ridden) =>
            madeHere ? sameMount : savedByMountedCharge && ridden;
    }
}
