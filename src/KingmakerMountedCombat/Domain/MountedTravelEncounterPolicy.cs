namespace KingmakerMountedCombat.Domain
{
    // Travel-encounter repair (2026-12-12). A party that rode across the world map and is caught by a random encounter
    // arrives with its views asleep (AllUnitsSleepingController, GlobalMap mode). Native wakes the party in the first
    // Default tick after the loader goes idle (SleepingUnitsController.Tick 060090B1) and, in the same GameMode.Tick,
    // UnitCombatJoinController.Tick (06009360) enrols the party in the fight that CombatEncounterInitializer seeded
    // during OnAreaLoaded. The ordinary retained-intent restore waits for settled play (MountedRetainedIntentPolicy.Settled)
    // and is cancelled by combat, so the pair was lost. This policy names the one verified case in which that wait is
    // skipped: a pair that rode onto the world map, carried by the transfer of a non-camp encounter into this area, held
    // back at placement only because its views were asleep, restored at the native combat-join prefix after the wake and
    // before any enrolment. Every other check of the ordinary restore still applies; nothing here grants an action,
    // preparation or turn.
    public enum MountedTravelArrivalDecision
    {
        // No pair carries evidence of a fresh encounter arrival.
        NotApplicable,
        // The evidence is spent without a restoration; the ordinary retained-intent path keeps the pairs.
        Expire,
        // The arrival's own transfer or save still owns the boundary while nobody is in combat: keep the evidence, try
        // again at the next native combat-join prefix (bounded by MaximumWaitEvaluations).
        Wait,
        // Restore the marked pairs now, through the ordinary restore checks, without the settle wait.
        Restore
    }

    public static class MountedTravelEncounterPolicy
    {
        // Native Default ticks (combat-join prefix evaluations) the evidence may wait for its own transfer or save.
        public const int MaximumWaitEvaluations = 600;

        // At the departure of an area transfer (Game.LoadArea 06000CD5 prefix): the entry of a world-map encounter into
        // this area. The departure must be the world map itself, the transfer must carry this world's world-map travel
        // custody (a transfer that carries nothing has the WorldMapTravel kind only as a default), the world map must hold
        // a current encounter (GlobalMapRules.EnterEncounter loads its area while it is current) whose own entry leads to
        // the area being loaded, and that encounter must not be a camp encounter (its RandomEncounterData carries a
        // RestStatus) nor Rest active. A peaceful world-map exit, a door, a teleport or a saved world never qualifies.
        public static bool DepartsFreshWorldMapTravel(bool departureIsWorldMap, bool carriesRetainedIntent,
            MountedRetainedIntentKind carriedKind, bool encounterCurrent, bool encounterLeadsToDestination, bool campEncounter,
            bool restModeActive)
        {
            return FreshWorldMapTravelRefusal(departureIsWorldMap, carriesRetainedIntent, carriedKind, encounterCurrent,
                encounterLeadsToDestination, campEncounter, restModeActive) == null;
        }

        // Diagnostic playtest (owner review 2026-12-12): the first condition of DepartsFreshWorldMapTravel that refuses, in
        // its order, or null when the departure qualifies. Logged once per departure (MountedPersistenceService
        // .TraceTravelDeparture); it never changes the decision.
        public static string FreshWorldMapTravelRefusal(bool departureIsWorldMap, bool carriesRetainedIntent,
            MountedRetainedIntentKind carriedKind, bool encounterCurrent, bool encounterLeadsToDestination, bool campEncounter,
            bool restModeActive)
        {
            if (!departureIsWorldMap) return "the departure is not the world map";
            if (!carriesRetainedIntent) return "no world-map travel custody is carried";
            if (carriedKind != MountedRetainedIntentKind.WorldMapTravel) return "the carried custody is " + carriedKind + ", not world-map travel";
            if (!encounterCurrent) return "no world-map encounter is current";
            if (!encounterLeadsToDestination) return "the loaded entrance is not the current encounter's selected entrance (or this is not the full-load dispatch)";
            if (campEncounter) return "the encounter is a camp encounter";
            if (restModeActive) return "Rest is active";
            return null;
        }

        // Review R4 F7: the entrance GlobalMapRules.EnterEncounter loads for the current encounter: a randomized combat's
        // good-avoidance enter point after a passed check when it has one, otherwise its default enter point; a custom
        // encounter's entrance; nothing for any other encounter (a book event loads no area).
        public static T SelectEncounterEntrance<T>(bool randomizedCombat, bool custom, bool avoidancePassed, T goodEntrance,
            T defaultEntrance, T customEntrance) where T : class
        {
            if (randomizedCombat) return goodEntrance != null && avoidancePassed ? goodEntrance : defaultEntrance;
            return custom ? customEntrance : null;
        }

        // At that transfer's native placement (RestoreAreaPair): only a carried pair that itself rode onto the world map,
        // and that nothing but its sleeping views held back, is marked. A refusal, an earlier owner still holding cleanup
        // (held at all, whatever the deferral bookkeeping), a pair already restored, or a row that entered the custody
        // through scene staging or the camp is never marked.
        public static bool MarksFreshArrival(bool transferIsFreshWorldMapTravel, bool rowRodeOntoWorldMap,
            MountedCarriedArrivalDecision arrival, bool heldByDetachedCleanup, string eligibilityRefusal, string viewReadinessRefusal)
        {
            return transferIsFreshWorldMapTravel && rowRodeOntoWorldMap && arrival == MountedCarriedArrivalDecision.Retain &&
                !heldByDetachedCleanup && eligibilityRefusal == null && viewReadinessRefusal != null;
        }

        // Known issues KI08A: the same arrival, loaded from a save the game wrote before the party's first step in the encounter
        // (its own arrival autosave). What the save itself proves is enough, and nothing less is: the custody was world-map
        // travel, the row holds the place this arrival put rider and mount (written only for a pair that rode in, see
        // SavesArrivalPlacement), both still stand there, the loaded area is a random encounter's and not a camp's, and
        // nobody of the party is in combat. Anything else keeps the ordinary remount, which a fight cancels.
        public static bool MarksLoadedArrival(MountedRetainedIntentKind kind, bool standsAtArrivalPlacement, bool encounterArea,
            bool campEncounter, bool partyInCombat, bool riderInCombat, bool mountInCombat)
        {
            return kind == MountedRetainedIntentKind.WorldMapTravel && standsAtArrivalPlacement && encounterArea && !campEncounter &&
                !partyInCombat && !riderInCombat && !mountInCombat;
        }

        // The saved row has no room to say that its rider was on foot when the party left (staged by a scene, or camping).
        // In an encounter's area such a row is saved without its arrival placement: a load then keeps it on foot in that fight.
        public static bool SavesArrivalPlacement(bool rowRodeOntoWorldMap, bool encounterArea)
        {
            return rowRodeOntoWorldMap || !encounterArea;
        }

        // Review R3 F2: at the encounter's own entry, a carried row that did not ride onto the world map is never attached at
        // placement (it would otherwise be restored at once when its views were already active or the party selector open).
        public static bool HoldsWalkerAtEncounterEntry(bool transferIsFreshWorldMapTravel, bool rowRodeOntoWorldMap,
            MountedCarriedArrivalDecision arrival)
        {
            return transferIsFreshWorldMapTravel && !rowRodeOntoWorldMap && arrival == MountedCarriedArrivalDecision.Restore;
        }

        // A native scene (Dialog, Cutscene, the cutscene lock) or Rest between the arrival and the combat join can move or
        // stage the party and is not this arrival any more: the evidence is spent (the ordinary restore keeps its rules).
        // A pause, a menu or a full-screen UI moves nobody and keeps it.
        public static bool SpentByNativeScene(bool sceneActive, bool restActive)
        {
            return sceneActive || restActive;
        }

        // At the native combat-join prefix (Default only, after the wake of the same native tick). The evidence is spent at
        // the first evaluation that is not Wait. Wait only while the arrival's own transfer has not retired or a save owns
        // the boundary (the deferred after-entry autosave), nobody is in combat, nothing else refuses, and the bound holds.
        public static MountedTravelArrivalDecision DecideBeforeCombatJoin(bool evidencePresent, bool evidenceObservedInLoadedArea,
            string currentModeName, bool sceneOrRestActive, bool campEncounter, bool partyInCombat, bool otherBoundaryOwned,
            bool areaTransferRetired, bool saveBoundaryOwned, int waitedEvaluations, MountedRetainedIntentDecision ordinaryDecision)
        {
            if (!evidencePresent) return MountedTravelArrivalDecision.NotApplicable;
            if (!evidenceObservedInLoadedArea || !string.Equals(currentModeName, "Default", System.StringComparison.Ordinal) ||
                sceneOrRestActive || campEncounter || partyInCombat || otherBoundaryOwned ||
                ordinaryDecision == MountedRetainedIntentDecision.Cancel)
                return MountedTravelArrivalDecision.Expire;
            if (!areaTransferRetired || saveBoundaryOwned)
                return waitedEvaluations < MaximumWaitEvaluations ? MountedTravelArrivalDecision.Wait : MountedTravelArrivalDecision.Expire;
            return ordinaryDecision == MountedRetainedIntentDecision.Restore ? MountedTravelArrivalDecision.Restore
                : MountedTravelArrivalDecision.Expire;
        }

        // Per marked pair inside a Restore evaluation: only the ordinary per-pair Restore is acted on, and only when this
        // pair's rider and mount are both outside combat and both of their actual view objects are active (the native
        // party selector's allowance, which the ordinary readiness grants to inactive views, is not a wake). Every other
        // case (retry, drop, regroup, an actor in combat, a view still asleep) is left to the ordinary path.
        public static bool RestoresPairBeforeCombatJoin(MountedRetainedPairDecision ordinaryPairDecision, bool riderInCombat,
            bool mountInCombat, bool bothViewsActive)
        {
            return ordinaryPairDecision == MountedRetainedPairDecision.Restore && !riderInCombat && !mountInCombat && bothViewsActive;
        }
    }
}
