namespace KingmakerMountedCombat.Domain
{
    // What one refresh decides about one unit as a holder of a rider at the pair's body.
    public enum MountedBodyHolderChange
    {
        None,
        Admit,
        Keep,
        Release
    }

    // Mounted ranged provocation (owner report 2026-12-09).
    //
    // Installed Kingmaker asks for the attacks of opportunity a ranged weapon roll provokes from one collection only: the shooter's own
    // CombatState.EngagedBy (UnitCombatEngagementController.Tick). A unit enters that collection when the shooter's own position is inside
    // its reach measured against the shooter's own body radius (UnitEngagementExtension.IsEngage). A seated rider's position is its saddle
    // point inside the mount's larger body, so an enemy that closed on the pair threatens the mount's body and is absent from the rider's
    // collection: native asks nobody.
    //
    // This policy holds the rules of the one thing the repair keeps: who holds a rider engaged at the pair's body, decided when native
    // decides its own engagement (once per unit in its refresh). A unit engages the rider at the pair's body when native itself
    // registers it as engaging the mount (native's own admission, retention, reach and whatever another mod made of them, applied by
    // native to the mount's own body) and the rider's own terms hold (the rider is seated; the unit sees the rider; the rider is not
    // totally concealed from it). It decides no exemption, eligibility, reaction budget or attack: native asks each holder through
    // its ordinary UnitCombatState.AttackOfOpportunity(rider), which owns all of those.
    public static class MountedRangedProvocationPolicy
    {
        // The rider's synchronizer writes the rider's position; the rider counts as where it was put while its position is within the
        // synchronizer's own residual of that last write.
        public const float SeatedResidualMetres = 0.10f;

        // A roll is recorded, and its record used, only while every call site of the seam is bound, only for a roll native itself queued
        // as provoking from its ranged weapon roll handler, and only for the exact rider of a mounted pair whose mount is in the game.
        public static bool Applies(
            bool everySiteBound,
            bool nativeQueuedRangedWeaponRoll,
            bool relationshipMounted,
            bool provokerIsExactRider,
            bool mountHasCombatState)
        {
            return everySiteBound && nativeQueuedRangedWeaponRoll && relationshipMounted && provokerIsExactRider && mountHasCombatState;
        }

        // The rider is at the pair's body while its synchronizer is configured for this mounting, holds no scene placement, and the
        // rider still is where the synchronizer last wrote it. However far the mount has carried the saddle since that write, the
        // rider is still seated; a rider anything else has moved is not, whatever the distance.
        public static bool RiderSeated(bool synchronizerConfigured, bool scenePlacementHeld, bool hasLastWrite, float metresFromLastWrite)
        {
            return synchronizerConfigured && !scenePlacementHeld && hasLastWrite && metresFromLastWrite >= 0f &&
                metresFromLastWrite <= SeatedResidualMetres;
        }

        // A record or a body made for one pair is used only for that pair: the same mount, the same pair owner and generation.
        public static bool SamePair(bool sameMount, bool sameOwner, long recordedGeneration, long currentGeneration)
        {
            return sameMount && sameOwner && recordedGeneration == currentGeneration;
        }

        // Native's own engagement rule (UnitCombatEngagementController.TickUnit), for one unit and one rider, with the rider's body
        // widened to the pair's: a unit that does not hold the rider is admitted when it remembers the conscious rider as an enemy and
        // engages it; a unit that holds the rider keeps holding it for as long as it engages it, whatever it remembers. "Engages" is
        // native's own answer for the rider (nativeHolds, read after native refreshed this unit) or engaging at the pair's body
        // (EngagesAtBody).
        public static MountedBodyHolderChange Refresh(bool held, bool nativeHolds, bool remembersConsciousRiderAsEnemy, bool engagesAtBody)
        {
            if (held)
            {
                return nativeHolds || engagesAtBody ? MountedBodyHolderChange.Keep : MountedBodyHolderChange.Release;
            }
            return nativeHolds || remembersConsciousRiderAsEnemy && engagesAtBody ? MountedBodyHolderChange.Admit : MountedBodyHolderChange.None;
        }

        // Whether a unit engages the rider at the pair's body in one refresh: the rider's own terms held when native was about to
        // refresh the unit (read before the refresh, as native reads its own), and native registers the unit as engaging the mount
        // after that refresh. Native's registration is native's whole decision for the mount: a remembered conscious enemy the unit
        // reaches, sees and may engage, by the game's own test and with whatever another mod does to it (a veto of Engage, a unit
        // engaged from outside the enemy list, a changed reach). Nothing of it is decided again here.
        public static bool EngagesAtBody(bool riderTermsHeldBeforeRefresh, bool nativeRegistersMountAfterRefresh)
        {
            return riderTermsHeldBeforeRefresh && nativeRegistersMountAfterRefresh;
        }

        // Whether a holder the rider's own collection lacks is added to what native asks: it holds the rider at the body, native
        // still registers it as engaging the mount, the mount's own collection (the game's getter, with whatever another mod makes
        // of it) has it, and native does not register it as engaging the rider (a unit native registers for the rider and that the
        // rider's collection lacks was left out by whatever produced that collection). The body adds what mounting made invisible,
        // never what the game excludes.
        public static bool AddedByBody(bool heldAtBody, bool nativeRegistersMount, bool inMountCollection, bool nativeRegistersRider)
        {
            return heldAtBody && nativeRegistersMount && inMountCollection && !nativeRegistersRider;
        }

        // Whether native's own admission of the rider was refused for a unit in one refresh. Native engages a remembered conscious
        // enemy its unit IsEngage's in that same refresh; so where that was true before the refresh (admissionDue: read by the
        // game's own test, at the rider's own position) and native does not register the unit against the rider afterwards,
        // something native honours kept it from engaging the rider (another mod's veto). Such a unit does not engage the rider at
        // the body either, whatever it is registered against: on foot, in that same place, native would not hold it.
        public static bool RiderAdmissionRefused(bool admissionDue, bool nativeRegistersRiderAfterRefresh)
        {
            return admissionDue && !nativeRegistersRiderAfterRefresh;
        }

        // A refusal is about one thing: a registration of the unit against the mount that native keeps from before, and that
        // therefore does not show that native would take the unit against the rider now. It stands while native keeps that
        // registration and does not register the unit against the rider. Once native has ended the registration against the
        // mount, a later one is new, made by native's own Engage, and counts again.
        public static bool RefusalStands(bool nativeRegistersRiderAfterRefresh, bool nativeRegistersMountAfterRefresh)
        {
            return !nativeRegistersRiderAfterRefresh && nativeRegistersMountAfterRefresh;
        }
    }
}
