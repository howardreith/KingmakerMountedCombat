# Travel encounters: riders who were riding start the fight mounted (2026-12-12, owner mission)

Owner task: a party riding across the world map that is caught by a random encounter, including a failed avoidance check,
loses its saddle. Each valid pair that was riding must start the encounter mounted, with surprise, initiative, action
budgets and reactions as for a party that was already mounted; an on-foot traveller stays on foot; an attack while resting
keeps its established rules. Branch `codex/travel-encounter-mounted` from main `088cb195` (0.2.20 plus records).

This is a reviewable checkpoint. **Nothing here was run in the game**: no KMC combat fixture exists on this machine, and the
installed game holds the owner's playthrough. The cause below is read from the installed assembly; the first round must
still be verified in the game before anyone claims gameplay success.

## Where the pair was lost

Installed `Assembly-CSharp.dll` SHA-256 `3b6450ff...` (2.1.7b, MVID `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`), read by IL
(decompiled in the session scratchpad only; nothing imported). Tokens are those the repository pins.

1. **The road.** `RandomEncountersController.StartEncounter` rolls the avoidance check (`Fail` or `CriticalFail` when it
   fails). Entering, `GlobalMapRules.EnterEncounter` calls `Game.LoadArea(enterPoint, AutoSaveMode.AfterEntry)` (the
   default enter point after a failed check) and only then subscribes `CombatEncounterInitializer`.
2. **Departure** (`MountedAreaPersistence.BeginAreaTransition`). The world map has no combat-join controller (it is
   registered for Default only), so nothing is in combat; an owned save is the only other refusal. The pairs already
   travel as world-map custody (`WorldMapTravel`), so the transfer carries them. *Not where the pair is lost* (unless a
   save is still owned, which reports "A mounted save is still owned; pairs are not carried across this area change.").
3. **Placement** (`RestoreAreaPair`, `Game.OnAreaLoaded` 06000CD7 postfix). Native `OnAreaLoaded` starts Default, raises
   `OnAreaDidLoad` (the initializer spawns the enemies at their default spawners; the better positions are only for a passed check), then
   `CombatEncounterInitializer.StartCombatIfNeeded`, which after a failed check only adds every controllable character to
   each hostile unit's memory (`UnitMemoryController.AddToMemory`). It enrols nobody: `UnitEntityData.JoinCombat`
   (06008355) has exactly one caller in the assembly, `UnitCombatJoinController.TickUnit` (06009361), whose one caller is
   `Tick` (06009360), and `Game.Tick` runs no game mode while a loading process is active. So `arrivalInCombat` is false and
   "the party arrived in combat" is *not* this path. The party's views are still asleep (`AllUnitsSleepingController`,
   GlobalMap mode; S02), so each carried pair is retained: "Mounted arrival restoration deferred until the exact views are
   active".
4. **First playable frames** (`RestoreRetainedIntentCore`). The first Default `GameMode.Tick` after the loader is idle runs
   the registered controllers in registration order: `SleepingUnitsController` (060090B1) wakes the party, then
   `UnitMemoryController`, `UnitGuardController`, `UnitFearController`, then `UnitCombatJoinController`, which enrols the
   party when `ShouldEngageEnemy` admits an enemy that remembers it. The ordinary restore waits for five settled frames and
   0.3 s (`MountedRetainedIntentPolicy.Settled`) in the mod update, and world-map custody is cancelled by combat: **this is
   where the pair is lost**, with "Automatic remount cancelled because combat began; 1 pair stays dismounted. Mount again
   when ready." (the same text can occur at departure; here it follows the deferral line of the same arrival).
5. **After attachment** (`PairedActivationLifecycle`). A pair the ordinary restore did re-attach (an encounter whose enemies
   engage later than the settle window) is armed for paired initiative only by the next `MaintainPairedLifetime` update:
   `RestoreSavedPair` raises no `MountedPairActivated`, and a row adopted from a world-map save carries no participation.
   A turn-based combat start in between (`CombatController.HandleCombatStart` 06000BE2, prefix `BeginNativeEncounter`)
   would find nothing armed and schedule rider and mount as two independent turns.

**Proven** (IL, checked by `scripts/Test-PostLoadViewReadinessContracts.ps1`, NATIVE and NATIVE TRAVEL groups): the sole
`JoinCombat` path; the enrolling `UnitCombatState.JoinCombat` called only from it; the combat-join controller registered for
Default only and after the waking controller, `GameModesFactory.Create` keeping registration order and `GameMode.Tick`
walking it in order; `EnterEncounter` loading through `Game.LoadArea`; `StartCombatIfNeeded` seeding memory only; no mode
tick while loading. **Not proven** (needs a native run): the frame of the first enrolment (it depends on fog of war, stealth
and ambush distance, and, turn-based, on the enemy being awake); that both views are active at the combat-join prefix in
practice; the order of the mod's own update and `Game.Tick` in the first idle frame (the repair does not depend on it); no
log of a failed ambush on 0.2.20 exists yet.

## Repair

- **Departure evidence, on the transfer itself.** `MountedTravelEncounterPolicy.DepartsFreshWorldMapTravel`: the departure
  area is the world map, the transfer carries this world's world-map custody (an empty transfer's `WorldMapTravel` kind is
  only a default and never counts), the encounter is not a camp encounter (`RandomEncounterData.RestStatus`) and Rest is
  not active. A refused, undispatched transfer that restores in place clears it.
- **Per-pair arrival mark.** At placement, `MarksFreshArrival` marks only a carried pair that nothing but its sleeping views
  held back (no refusal, no held earlier owner). The mark (`AreaPair.FreshTravelTransfer`, `FreshTravelAreaId`) is never
  saved, adopted or copied into a newer transfer (contract-checked), unlike the arrival placement, which a save carries.
- **The callback.** A void prefix on `UnitCombatJoinController.Tick` (06009360), thin and guarded
  (`PatchMethods.CombatJoinTickPrefix` to `MountedPersistenceService.RestoreFreshTravelBeforeCombatJoin`). It runs in
  Default only, after the wake of the same native tick and before any enrolment. It first lets the finished arrival
  transfer retire through `CompleteAreaTransitionIfReady` (its existing idle path), then evaluates the marked rows once
  through the shared `RestoreRetainedIntentCore(beforeCombatJoin: true)`: the same `Decide` (same world, not in combat,
  Default, no event mode, no load, save or area boundary, no camp assembly), plus the gate `DecideBeforeCombatJoin` (mark
  observed in the loaded area, transfer retired, not a camp encounter, party, rider and mount outside combat); the same
  per-pair checks (identities, profile, reciprocal companion, alive, not already in a relationship, current views,
  separation or original arrival placement, staging); `RestoreRetainedPair` with the captured owner and generation. It
  skips only the settle wait and does not start or spend patience. Only a per-pair `Restore` is acted on; a retry, drop
  or regroup is left to the ordinary path with its own message. The marks are spent whatever happens. A view is never
  forced active; control slots are restored as before.
- **Ready for paired initiative in the same callback.** `RestoreRetainedPair` now calls
  `MountedPairTurnParticipant.ArmRestoredPairOutsideCombat` after the participation import: the established
  `ArmPairedEncounter` (outside combat only; it prepares nothing and writes no native resource). Its guard and
  `BeginNativeEncounter`'s are now the domain predicates `UnifiedMountedTurnPolicy.ShouldArmPairedEncounter` and
  `ShouldOwnNativeEncounterStart`, with the same conditions (component-checked over every input).
- **Diagnostics, bounded to this transfer.** "Mounted travel arrival marked" (once per marked pair), "Mounted travel arrival
  before the native combat join" (once per evaluation: decision, ordinary decision, mode, transfer, loader and save state,
  combat flags, frame), "Mounted travel arrival pair" (restored with owner, participation, initiative arming and combat
  flags, or left to the ordinary restore and why), and "Mounted travel arrival encounter began" (once, at the first combat
  within 600 Default ticks in the same area: turn-based, round, current turn, pair state and `LastInitiativeObservation`).

Never: cancelling a native join, rerolling initiative, the Mount ability, native preparation, merging a running turn,
refunds, or a save-format change (save format unchanged, schema 4).

## Behaviour by case

| Case | Result |
|---|---|
| Uninterrupted travel, caught (turn-based or real-time, any avoidance result) | Restored before the join, armed; turn-based combat start pairs rider and mount |
| A world-map save loaded, then caught | The same (armed in the callback; the adopted row has no participation) |
| Surprise round, enemies first | Pairing is taken at the combat start, before the roster; the mount has no separate turn |
| Several riders, one invalid | Valid pairs restore; the invalid pair keeps its ordinary outcome (dismounted when combat begins) |
| Arrival through a door or any transfer not from the world map | Unchanged (settle wait) |
| On-foot traveller | Unchanged (never carried) |
| Manual dismount before the join | Released as before; nothing re-attaches |
| Camp ambush (world map or local) | Unchanged: not marked, dismounted |
| Scene-staging custody | Unchanged: never world-map evidence, held through the fight |
| Replaced world | Gate refuses; the ordinary path cancels |
| Save loaded from an ongoing fight, or the encounter's after-entry autosave | No transfer, no mark; ordinary rules (see open branches) |
| Views still asleep at the prefix | Nothing attached; the mark is spent; combat then cancels (the S02 safety control) |

## Open branches

- **Native confirmation.** The first round of a caught party has not been observed. The repair assumes the party's views are
  active at the combat-join prefix of the tick that wakes them (`ShouldBeSleeping` is false for an in-game party unit
  outside fog). If a log shows "left to the ordinary restore: Retry (... not active ...)", that assumption failed.
- **Same-tick placement.** Restoration seats the rider through the established attachment; within the remainder of that
  native tick the rider's stock agent is already disabled and avoidance-leased (so a turn-based start does not block
  navigation with it), but its exact position before the next synchronizer update is unmeasured.
- **The encounter's after-entry autosave.** Loading the autosave written on arrival (before the first Default tick)
  restores its pair through the ordinary path, which combat still cancels. The evidence is deliberately per transfer and
  not saved; covering that load needs its own decision.
- **Combat before the wake.** Not possible by the installed order (the wake precedes the only enrolment in the same tick).
  If native evidence ever shows otherwise, preserving the pair before native enrolment with presentation delayed is the
  branch to investigate; a timer change is not a fix for it.

## Validation (focused; Fast tier)

See CURRENT.md for the commands, durations and counts of this checkpoint. Component cases in `tests/TravelEncounterArrivalTests.cs`
(registered from `tests/PostLoadViewReadinessTests.cs`, whose harness gained the fresh-travel marks, participation and
arming, and the before-join evaluation); the S02 combat-before-readiness case is kept unchanged as the safety control. The
post-load contract script gained the NATIVE TRAVEL and PRODUCT TRAVEL groups; against the 0.2.20 DLL (`0aa7c27b...`) all
native checks pass and the seven product travel checks fail, plus the existing settle-order check, which now pins the
core's one parameter.

## Playtest (owner)

1. Mount a pair, leave to the world map, travel until a random encounter; try to avoid it and fail (or accept it).
2. Expected: "N mounted relationship(s) restored on arrival from the world map, before the encounter began, without Mount
   or preparation." Turn-based: the rider's turn carries the Horse; the Horse has no turn of its own. Real-time: the pair
   fights mounted from the first second.
3. Repeat after loading a world-map save; once with a walker in the party; once camping on the world map and being
   attacked (the sleepers stay dismounted).
4. Send the `UnityModManager` log: the four "Mounted travel arrival" lines above show each decision.
