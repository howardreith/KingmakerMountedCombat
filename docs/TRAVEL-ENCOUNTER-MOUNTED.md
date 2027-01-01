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
  area is the world map; the transfer carries this world's world-map custody (an empty transfer's `WorldMapTravel` kind is
  only a default and never counts); the world map holds a current encounter (`GlobalMap.CurrentEncounterData`, which
  `EnterEncounter` loads under) and the full load's own enter point (now handed over by the `Game.LoadArea` prefix) is
  exactly the entrance `EnterEncounter` selects for it (a randomized combat's good-avoidance enter point after a passed check
  when it has one, otherwise its default enter point; a custom encounter's entrance); it is not a camp encounter
  (`RestStatus`) and Rest is not active. A peaceful world-map exit is never marked. A refused, undispatched transfer that restores in place clears it.
- **Per-pair arrival mark.** At placement, `MarksFreshArrival` marks only a carried pair that itself rode onto the world map
  (`AreaPair.RodeMounted`: mounted at a transfer's departure, or adopted from a world-map record; a row handed in by scene
  staging or the camp never is), that no earlier owner still holds for cleanup, and that nothing but its sleeping views held
  back. The mark (`AreaPair.FreshTravelTransfer`, `FreshTravelAreaId`) is never saved, adopted or copied into a newer
  transfer (contract-checked), unlike the arrival placement, which a save carries. At placement such a rider also waits for
  its actual views even under the party selector (ordinary arrivals keep the S02 allowance). A Dialog, Cutscene or Rest mode
  start, a native scene or Rest seen by the ordinary update, and a native party teleport spend it (and withdraw an in-flight
  transfer's evidence before its placement); a scripted scene placement (`TranslocateUnit`, `CommandMoveUnit`,
  `CommandTeleportParty`) spends only the rows whose rider or mount it actually moved or turned (before the arrival's placement,
  it withdraws only the moved row of the in-flight transfer); a pause or a menu keeps it. A marked
  row whose own rider or mount is already in combat (or unreadable) loses its mark at once. A second dispatch into the same
  unfinished transfer through another entrance withdraws the evidence. At the encounter's entry a carried row that did not
  ride onto the world map is never attached at placement, even with its views active or the selector open.
- **The callback.** A void prefix on `UnitCombatJoinController.Tick` (06009360), thin and guarded (its own error logging is
  guarded too): `PatchMethods.CombatJoinTickPrefix` to `MountedPersistenceService.RestoreFreshTravelBeforeCombatJoin`. It runs
  in Default only, after the wake of the same native tick and before any enrolment. It first lets the finished arrival
  transfer retire through `CompleteAreaTransitionIfReady` (its existing idle path), then evaluates the marked rows through
  the shared `RestoreRetainedIntentCore(beforeCombatJoin: true)`. The gate `DecideBeforeCombatJoin`: the mark observed in the
  loaded area, Default, no scene or Rest, not a camp encounter, the party outside combat, no load restoration or camp
  assembly pending, and the ordinary `Decide` not cancelling. While only the arrival's own transfer or a save (the deferred
  after-entry autosave) still owns the boundary, it **waits** (marks kept, at most 600 native Default ticks); otherwise the
  ordinary `Decide` must admit restoration. Then the same per-pair checks as the ordinary restore (identities, profile,
  reciprocal companion, alive, not already in a relationship, current views, separation or original arrival placement,
  staging) and, per pair, the rider and mount outside combat and both actual view objects active (the party selector's
  allowance does not count). `RestoreRetainedPair` with the captured owner and generation. It skips only the settle wait;
  it starts no patience or staging clock. Only a per-pair `Restore` is acted on; a retry, drop or regroup is left to the
  ordinary path with its own message. Each pair's evaluation is fault-isolated: a restored pair is finalized with its control
  slots, an unevaluated one stays in custody; the entry never drops the custody. A residue latch ends the evaluation even if
  its report fails, after the pairs it already restored got their slots. The marks are spent at the first evaluation
  that does not wait. A view is never forced active.
- **Ready for paired initiative in the same callback.** `RestoreRetainedPair` now calls
  `MountedPairTurnParticipant.ArmRestoredPairOutsideCombat` after the participation import: the established
  `ArmPairedEncounter` (outside combat only; it prepares nothing and writes no native resource). Its guard and
  `BeginNativeEncounter`'s are now the domain predicates `UnifiedMountedTurnPolicy.ShouldArmPairedEncounter` and
  `ShouldOwnNativeEncounterStart`, with the same conditions (component-checked over every input).
- **Diagnostics, bounded to this transfer.** "Mounted travel arrival marked" (once per marked pair), "Mounted travel arrival
  before the native combat join" (once per evaluation, a wait only at its first tick: decision, ordinary decision, mode,
  scene, transfer, loader and save state, combat flags, frame), "Mounted travel arrival evidence spent at ..." (a scene, Rest
  or teleport), "Mounted travel arrival pair" (restored with owner, participation, initiative arming and combat flags, or left
  to the ordinary restore and why), and "Mounted travel arrival encounter began" (once, at the first combat within 600
  Default ticks of the same transfer, player instance and area: turn-based, round, current turn, pair state, owner and
  `LastInitiativeObservation`).
- Departure (owner review, diagnostic playtest): "Mounted travel departure" once per departure from the world map, or while a
  world-map encounter is current, at most 64 per session: whether the transfer qualified and, if not, why (the first
  refusing condition of `DepartsFreshWorldMapTravel`, from `FreshWorldMapTravelRefusal`, or why no transfer began), the
  dispatch route, the encounter and its avoidance result, the selected and the received entrance (name/guid@area), their
  reference equality, the carried travel custody, camp and Rest. A full-load dispatch into a transfer that already began
  logs its own line. It re-reads the state the departure read and decides nothing.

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
| The encounter's own after-entry autosave, loaded | Since KI08A: marked from the save itself, restored before the join, as on the arrival |
| Any other save loaded in the encounter area (an ongoing fight, a pair that has moved, a rider who was on foot) | No mark; ordinary rules |
| A peaceful world-map exit, or an encounter whose entry leads elsewhere | Not marked; ordinary settle wait |
| A pair already held by scene staging when another rider leaves for the world map | Not marked (provenance kept per row) |
| The deferred after-entry autosave still running at the first Default tick | Marks wait (nobody fighting), restore at the first tick after it |
| A scene, Rest or party teleport between arrival and the join | Marks spent; ordinary rules |
| One pair's rider or mount already in combat | That pair is left to the ordinary path; the others restore |
| Views still asleep at the prefix | Nothing attached; the mark is spent; combat then cancels (the S02 safety control) |

## Open branches

- **A fight during the deferred save.** If native enrols the party while the after-entry autosave still owns the boundary,
  nothing restores into it (the save fence stays authoritative); the pair then follows the ordinary rules.
- **Ordinary fallback with an actor in combat (pre-existing, review F5).** The ordinary retained restore judges combat by the
  party flag only; this change adds the per-actor check to the before-join path and leaves the ordinary path as it was.
- **Rows adopted from a world-map save** count as having ridden (the save format keeps only the record's kind); a scene-staged
  pair saved in a world-map record therefore counts as a rider after a reload (Codex round 2 F3). Keeping the per-row status
  across a save needs a retained-intent record change; that is the owner's decision and is not made here. The existing code
  already remounts such a pair at any later peaceful arrival (the world-map custody has one kind), so the travel path
  extends that existing outcome to the encounter after a reload; in memory, staged rows are never marked.
- **The chunk-7 area-preflight adapter (T07, a known stale harness)** fails on 0.2.20 with 63 compiler diagnostics and here
  with 71; the 8 new ones are the same missing-facade class (the new policy, fields and helpers). Not repaired here.
- **Surprise and the candidate filter are modelled offline.** The component case shows the pairing is taken at combat start,
  before the roster; native surprise eligibility and the production candidate filter need the native first round.

- **Native confirmation.** The first round of a caught party has not been observed. The repair assumes the party's views are
  active at the combat-join prefix of the tick that wakes them (`ShouldBeSleeping` is false for an in-game party unit
  outside fog). If a log shows "left to the ordinary restore: Retry (... not active ...)", that assumption failed.
- **Same-tick placement.** Restoration seats the rider through the established attachment; within the remainder of that
  native tick the rider's stock agent is already disabled and avoidance-leased (so a turn-based start does not block
  navigation with it), but its exact position before the next synchronizer update is unmeasured.
- **Repaired (KI08A, 2026-12-31): the encounter's own arrival autosave.** Up to 0.3.10 a load of the autosave the game writes
  on arrival in the encounter area had no transfer and no mark, so the fight cancelled the remount and the pair fought on
  foot. The save already proves the arrival, so no format change was needed: the custody is world-map travel, the row holds
  the place this arrival put rider and mount, both still stand there, the area is a random encounter's and not a camp's
  (`AreaPersistentState.Encounter`, `RestStatus`), and nobody is in combat (`MarksLoadedArrival`). Then the row is marked as
  the arrival itself marks it and spent by the same evaluation before the join, once. If one part is missing, the pair stays
  on foot in that fight, as before. The row has no room for "this rider was on foot when the party left", so in an
  encounter's area such a row is now saved without its arrival placement (`SavesArrivalPlacement`). An autosave written by
  an older version works too; there a rider whom a scene had staged at departure counts as a rider, as it already does after
  a world-map save. Offline only; loading such an autosave has not been tried in a game.
- **Combat before the wake.** Not possible by the installed order (the wake precedes the only enrolment in the same tick).
  If native evidence ever shows otherwise, preserving the pair before native enrolment with presentation delayed is the
  branch to investigate; a timer change is not a fix for it.

## Independent review

Codex round 1 (`bd050771`, read-only, 15.9 min): CHANGES REQUIRED, F1 to F11 and note F12. All accepted and corrected in
`6e8e768a` (see that commit message): F1 wait for the arrival's own transfer and save; F2 positive encounter evidence; F3
scene, Rest and teleport spend the marks; F4 per-pair fault isolation, no custody drop, guarded prefix logging; F5 and F8
per-pair combat and actual-view checks; F6 per-row provenance; F7 held-cleanup observation; F9 staging clock; F10 and F11
stricter contracts; F12 trace binding and an allocation-free idle scan. Coverage gaps it named are answered by the three
new component cases; its surprise-round and fight-save notes are recorded above as offline limits. Lab evidence:
`analysis-cache/travel-encounter-mounted-20261211/codex-r01/`.

Codex round 2 (`7ae80b5b`, 15.5 min): CHANGES REQUIRED, F1 to F8 and notes F9 to F11. Corrected in `7cba999d`: F1 per-row
spend for an actor already in combat; F2 terminal residue with slots of already restored pairs; F4 exact encounter entrance;
F5 mode-start and scripted-placement spending; F6 actual views at placement for encounter riders; F7 the settle guard pinned
(a build with an unconditional settle fails the contract: `postload-contracts-mutation-settle.log`); F8 forward traversal and
delegate bindings in the contracts; F9 trace cleared by a new transfer or a spend; F10 no allocation while waiting. F3 is
recorded as an open branch (save format), F11 as the known stale T07 harness. Evidence: `codex-r02/`.

Codex round 3 (`d546179c`, 16.3 min): CHANGES REQUIRED, F1 to F9 and notes F10, F11. Corrected in `5cb4cf3c`: F2 walkers
held at the encounter's entry; F3 a scripted placement spends only the rows it moved; F4 in-flight evidence withdrawn by a
scene or placement before the arrival's placement; F5 superseding dispatch; F6 residue latch before display names; F7
per-row isolation of actor reads; F11 trace cleared at every accepted departure. Recorded, not changed: F1 (the same save
format question as round 2 F3), F8 (a slot replay that faults part-way is logged and not retried; the ordinary path has the
same established behaviour), F9 (the bounded wait resolves actors through the existing allocating lookup, at most 600
ticks), F10 (combat is sampled at each prefix; a join and leave between two prefixes during a save wait is not seen).
Evidence: `codex-r03/`.

Codex round 4 (`b5d27417`, 14.5 min): CHANGES REQUIRED. Corrected in `8a21cecb`: F2 per-row withdrawal of the in-flight
transfer and unresolved actors not judged; F5 written facing; F6 slot replay in a finally around the latch report; F7 the
entrance selection is the component-tested `SelectEncounterEntrance`, and the contract pins the Harmony name binding of
native parameter 1; F8 a bounded snapshot stack for nested operations; F9 per-row snapshot isolation. Declined: F1 and F4
treat a scene-staged pair (its rider handed off by a cutscene, "the pair remounts automatically when the scene releases
them") or a pair deferred at a door as a walker; the mod's established retained intent is that both are still meant to be
mounted, and the ordinary restore remounts them once play settles, as it does at any arrival. The travel path neither marks
nor immediately attaches a staged row at an encounter's entry. F3: once a scene withdrew the evidence, the arrival is an
ordinary one and keeps the S02 selector allowance. Evidence: `codex-r04/`.

Codex round 5 (`efc957e7`, 14.2 min): CHANGES REQUIRED, F1 blocking, F2 should-fix, notes F3 to F6. Corrected in `4e872c02`:
F1 a row a scripted placement moved before arrival keeps the ordinary placement readiness (it can no longer be marked, so
it must not also lose the immediate restore under the selector); F2 and F3 each actor judged on its own with the scene
placement attribution's `PositionWritten` and `OrientationWritten`; F5 the withdrawal logged once. Recorded: F4 (a fault
inside the established `CampAssemblyPending` scan still ends that evaluation and spends every mark; the ordinary path
keeps the pairs), F6 (the reference comparison of the selected and loaded enter points is not exercised offline: native
blueprint objects cannot be built outside the game; the selection itself is component-tested). Evidence: `codex-r05/`.

Codex round 6 (`3323d0a2`, 10.7 min): **VERDICT: ACCEPT**, two notes. F1: the moved-rider case is exercised through the
harness copy of the guard; `0d56b208` adds a compiled-product check (both `ScenePlacedInFlight` reads at placement), which a
build without the wake-override exclusion fails (`postload-contracts-mutation-placed.log`). F2: the travel subgroup has 16
component cases (the round-5 record said 17). Evidence: `codex-r06/`.

## Validation (focused; Fast tier)

Final checkpoint `0d56b208` (product source unchanged since `4e872c02`; the DLL is byte-identical): `scripts/Test-Tiers.ps1
-Tier Fast -Focused Test-PostLoadViewReadinessContracts.ps1, Test-ScenePlacementAttributionContracts.ps1,
Test-ContinuousDriveContracts.ps1, Test-PersistenceContracts.ps1, Test-PairedActivationContracts.ps1` `TIER FAST PASS=8 FAIL=0`
(0.57 min): components 1630/0 (16 travel-encounter cases), Validate-Source 154/0, post-load contracts 38/0, scene placement
24/0, continuous drive 59/0, persistence 228/0, paired activation all groups. Workflow budget
`travel-encounter-mounted-20261211`: 4.23 of 90 minutes over seven gate runs. See CURRENT.md for each round's identities. Component cases in `tests/TravelEncounterArrivalTests.cs`
(registered from `tests/PostLoadViewReadinessTests.cs`, whose harness gained the fresh-travel marks, participation and
arming, and the before-join evaluation); the S02 combat-before-readiness case is kept unchanged as the safety control. The
post-load contract script gained the NATIVE TRAVEL and PRODUCT TRAVEL groups; against the 0.2.20 DLL (`0aa7c27b...`) all
native checks pass and the seven product travel checks fail, plus the existing settle-order check, which now pins the
core's one parameter.

## Playtest (owner, diagnostic package)

Before starting: **autosaves enabled** in the game options (the after-entry autosave is part of the tested path), the
diagnostic package installed, at least one pair mounted, and preferably one companion on foot.

1. **Required: a failed avoidance with immediate combat.** Ride onto the world map and travel until a random combat
   encounter. Let the avoidance check run and **fail** (do not accept the encounter), so the fight starts on arrival.
   Turn-based once and real-time once if you can. Expected:
   - log: "Mounted travel departure: ... qualified=True; reason=qualified; ... avoidance=Fail (or CriticalFail) ...; sameReference=True;
     entranceMatches=True; custody=WorldMapTravel; camp=False", then "Mounted travel arrival marked", "Mounted travel arrival
     before the native combat join: ... Restore ...", "Mounted travel arrival pair: ... restored ...", and "Mounted travel
     arrival encounter began";
   - in game: "N mounted relationship(s) restored on arrival from the world map, before the encounter began, without Mount
     or preparation." Turn-based: surprise, initiative order, actions and reactions as for a party that was already
     mounted; the rider's turn carries the Horse and the Horse has no turn of its own. Real-time: the pair fights mounted
     from the first second;
   - the companion on foot stays on foot.
2. **Control: a voluntarily accepted encounter.** The same journey, but accept the encounter. Expected: the same result;
   the departure line records whatever avoidance result native keeps for an accepted encounter.
3. **After reloading a world-map save.** Save on the world map while riding, load that save, travel and fail the avoidance
   as in step 1. Expected: the same as step 1 (the departure line shows `custody=WorldMapTravel`).
4. **After reloading the encounter's own arrival autosave.** After step 1's fight has begun, load the autosave the game wrote
   on arrival in the encounter area. Expected since KI08A: the same as step 1, the pair starts the fight mounted (up to
   0.3.10 it started on foot). Please note whether anything else misbehaves: rider and Horse both present and controllable,
   no duplicated or missing turns, nothing stuck.
5. **Established rules.** Camp on the world map and be attacked: the sleepers stay dismounted. A peaceful arrival at a
   location: the ordinary remount once play settles.
6. Send the `UnityModManager` log. If a failed-avoidance departure says `qualified=False`, its `reason`, the selected and
   received entrances and `sameReference` show which condition refused.
