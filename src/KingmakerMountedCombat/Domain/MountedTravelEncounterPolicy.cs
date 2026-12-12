namespace KingmakerMountedCombat.Domain
{
    // Travel-encounter repair (2026-12-12). A party that rode across the world map and is caught by a random encounter
    // arrives with its views asleep (AllUnitsSleepingController, GlobalMap mode). Native wakes the party in the first
    // Default tick after the loader goes idle (SleepingUnitsController.Tick 060090B1) and, in the same GameMode.Tick,
    // UnitCombatJoinController.Tick (06009360) enrols the party in the fight that CombatEncounterInitializer seeded
    // during OnAreaLoaded. The ordinary retained-intent restore waits for settled play (MountedRetainedIntentPolicy.Settled)
    // and is cancelled by combat, so the pair was lost. This policy names the one verified case in which that wait is
    // skipped: a pair carried from the world map into this arrival, held back at placement only because its views were
    // asleep, restored at the native combat-join prefix after the wake and before any enrolment. Every other check of
    // the ordinary restore still applies; nothing here grants an action, preparation or turn.
    public enum MountedTravelArrivalDecision
    {
        // No pair carries evidence of a fresh world-map arrival.
        NotApplicable,
        // The evidence is spent without a restoration; the ordinary retained-intent path keeps the pairs.
        Expire,
        // Restore the marked pairs now, through the ordinary restore checks, without the settle wait.
        Restore
    }

    public static class MountedTravelEncounterPolicy
    {
        // At the departure of an area transfer (Game.LoadArea 06000CD5 prefix): genuine world-map travel into a local
        // area. The departure must be the world map itself and the transfer must carry this world's world-map travel
        // custody. A transfer that carries nothing has the WorldMapTravel kind only as a default, so the kind alone is
        // not evidence. A camp encounter (its RandomEncounterData carries a RestStatus) or a departure while Rest is
        // active keeps the established rules for an attack while resting; a saved world is never a transfer.
        public static bool DepartsFreshWorldMapTravel(bool departureIsWorldMap, bool carriesRetainedIntent,
            MountedRetainedIntentKind carriedKind, bool campEncounter, bool restModeActive)
        {
            return departureIsWorldMap && carriesRetainedIntent && carriedKind == MountedRetainedIntentKind.WorldMapTravel &&
                !campEncounter && !restModeActive;
        }

        // At that transfer's native placement (RestoreAreaPair): only a carried pair that nothing but its sleeping views
        // held back is marked. A refusal, a held earlier owner or a pair already restored is never marked.
        public static bool MarksFreshArrival(bool transferIsFreshWorldMapTravel, MountedCarriedArrivalDecision arrival,
            bool heldByDetachedCleanup, string eligibilityRefusal, string viewReadinessRefusal)
        {
            return transferIsFreshWorldMapTravel && arrival == MountedCarriedArrivalDecision.Retain && !heldByDetachedCleanup &&
                eligibilityRefusal == null && viewReadinessRefusal != null;
        }

        // At the native combat-join prefix. The evidence is one-shot: it is spent at the first evaluation in the native
        // Default tick, restored or not, so it can never outlive the arrival it describes. The area transfer must have
        // retired through its established idle path, the evidence must have been observed in the area now loaded, the
        // ordinary restore decision must already admit restoration (same world, no combat, Default, no event mode, no
        // load, save or area boundary, no camp assembly), and the party, rider and mount must all be outside combat.
        public static MountedTravelArrivalDecision DecideBeforeCombatJoin(bool evidencePresent, bool evidenceObservedInLoadedArea,
            string currentModeName, bool areaTransferRetired, MountedRetainedIntentDecision ordinaryDecision, bool campEncounter,
            bool partyInCombat, bool anyMarkedActorInCombat)
        {
            if (!evidencePresent) return MountedTravelArrivalDecision.NotApplicable;
            if (!evidenceObservedInLoadedArea || !string.Equals(currentModeName, "Default", System.StringComparison.Ordinal) ||
                !areaTransferRetired || ordinaryDecision != MountedRetainedIntentDecision.Restore || campEncounter ||
                partyInCombat || anyMarkedActorInCombat)
                return MountedTravelArrivalDecision.Expire;
            return MountedTravelArrivalDecision.Restore;
        }

        // Per marked pair inside that evaluation: only the ordinary per-pair Restore is acted on. Every other per-pair
        // decision (retry, drop, regroup) is left to the ordinary path, unchanged and with its own message.
        public static bool RestoresPairBeforeCombatJoin(MountedRetainedPairDecision ordinaryPairDecision)
        {
            return ordinaryPairDecision == MountedRetainedPairDecision.Restore;
        }
    }
}
