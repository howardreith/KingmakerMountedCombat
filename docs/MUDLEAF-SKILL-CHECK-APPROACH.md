# Mudleaf: a mounted rider's skill-check click brings the pair to the plant (2026-12-12, owner mission)

Later change, 23 December 2026: the allowlist of ordinary actions described below no longer decides whether a check is carried.
See [CHARGE-INTERACTIONS-SURPRISE.md](CHARGE-INTERACTIONS-SURPRISE.md).

Owner task (the mission file `Kingmaker-Mounted-Combat-Mudleaf-Mission.md` in the lab): a mounted rider can move normally,
but clicking a reachable Mudleaf from a distance does not bring the pair to it. One ordinary click must take the pair into
range and let Kingmaker resolve the original interaction exactly once; the rider stays mounted; a failed Lore (Nature) roll
is a valid outcome. Branch `codex/mounted-mudleaf-approach` from main `19551933` (0.2.21 plus records). Independent of the
Cavalier work.

This is a reviewable checkpoint. **Nothing here was run in the game.** There is no KMC fixture on this machine, and the
installed game holds the owner's playthrough. The scene facts below come from the installed scene files. The engine
contracts come from the installed assembly. The classification gap is demonstrated in code against those facts. That the
owner's click took exactly this path is inferred, not observed: the owner's log never names Mudleaf.

## What the report establishes, and what it does not

- KMC 0.2.21, Horse, Swamp Witch's Hut, area `BigNarlmarches`. The owner's log (lines 100658-100659, 102099-102101) shows two
  carried `UnitInteractWithObject` container approaches of the same pair and, at 104376-104378, rider-only movement samples
  with displacement. None of them names a plant.
- The screenshot (paused, with a separate ground marker) shows Royon failing Lore (Nature) and taking 5 damage. It fits a
  Mudleaf failure but has no target or click correlation, and the quicksave came after the roll. A spent plant is no
  evidence of a movement failure.

## The Mudleaf (installed scene data, read in place)

Read with the Candlemere contract's minimal Unity reader. Lab probe:
`analysis-cache/mudleaf-approach-20261212/Probe-SceneInteractions.ps1`. The pinned checks are in
`scripts/Test-SkillCheckApproachContracts.ps1`.

| Fact | Value |
| --- | --- |
| Scene | `level342` / `sharedassets342.assets` (the `BigNarlmarches` scene: `SwampWitchHut`, the herb tasks) |
| Map objects | `Herbs3_1` to `Herbs3_6` |
| Display name | `BigNarlmarches_Mageshroom`, enGB key `0040bde5-bc3c-4a2f-8d79-57eec060758c`, text "Mudleaf" |
| Component | exact `InteractionSkillCheck`, `Type = Approach`, `ProximityRadius = 2` |
| Check | Lore (Nature) (StatType 35), DC 25, not exact, `OnlyCheckOnce`, `NotInCombat = false` |
| Passed actions | `ItemGive, SpawnFx, HideMapObject` |
| Failed actions | `SpawnFx, HideMapObject, DealDamage` (the bush is spent either way) |
| Teleport / dialog / trap | none / none / none |

The same scene holds skill-check passages: `Bush_Bridge*` and `NewBridge*` are approach `InteractionSkillCheck`s with a
component `TeleportOnSuccess`. Candlemere's `FindWay` ("Wade through", `level348`) has no component teleport, but its
passed actions choose a `TeleportParty` through a `Conditional`.

## The click, traced (installed 2.1.7b)

1. `ClickMapObjectHandler.TryInteract`: Direct and Approach components only. `interaction.SelectUnit(selected)` chooses one
   actor. A Direct component interacts at once, from any distance. An Approach component makes that actor `Run` one
   `UnitInteractWithObject { CreatedByPlayer = true }`.
2. `InteractionSkillCheck.SelectUnit` (not the base rule chests use) chooses the selected unit with the highest value of the
   check's skill among those that `CanAct && CanMove`, skipping pets when more than one is selected. KMC never changes a
   seated rider's `CanAct` or `CanMove`, so a rider selected alone is the actor. With a group, another member may be chosen:
   that member walks natively and the pair gets nothing.
3. The `UnitInteractWithObject` constructor sets `ApproachRadius = ProximityRadius` (2 m here) and `NeedLoS`. Its
   `OnAction` calls `Interaction.Interact` once. `InteractionSkillCheck.OnInteract` rolls once
   (`GameHelper.CheckSkillResult`), runs the pass or fail actions, and teleports only through its component teleports.
4. While the command is unstarted and out of range, `UnitCommand.TickApproaching` runs every tick. For a seated rider, KMC's
   prefix calls `TryTickCarriedApproach`. In 0.2.21 `ClassifyCarriedInteraction` returned `Other` for every skill check, so
   `Decide` said NotCarried and native approach drove the rider's disabled stock agent. Nothing moved and real time has no
   timeout. This is the F4 chest defect (`docs/FINALIZE-F4-REVIEW-HANDOFF.md`, WORLD-03) for a different component.

The other branches the mission named, sorted out:

- Rejection before command creation: the component's own `CanInteract` (`Enabled`, `NotInCombat`, its `Condition`), or no
  eligible actor. That behaviour is native for every unit and unchanged.
- A different interactor: native `SelectUnit` (item 2). This is unchanged, and the pair carries only its own rider's
  command.
- An unsupported rider order: **this one**, the classifier gap.
- A busy mount: the existing deferral (another pair operation or another mount command owns the movement). Unchanged.
- A delegated move that cannot reach: the existing bounded lifecycle ends it with "Mounted skill check cancelled: Horse
  cannot reach the target (...)".

## Repair

- `Domain/MountedCarriedApproachPolicy.cs`
  - `MountedCarriedInteractionClassifier.Classify(facts)` is the one live decision. It keeps 0.2.21's order and classes for
    corpse loot, trap, door, exact chest and exact loot.
  - It adds `SkillCheck` for an exact `InteractionSkillCheck` that `SkillCheckRefusal` accepts. Refusals are checked in this
    order: not Approach type, an unreadable field, a component teleport, a dialog, a trap, an authored after-interaction
    callback, then an action outside the verified ordinary set.
  - `MountedSkillCheckActionScan` uses an allowlist (Codex round 1 F2). Every action in the pass and fail trees must be a
    verified ordinary leaf or a verified wrapper:
    - Leaves (15): `ItemGive`, `ItemRemove`, `DealDamage`, `DamageParty`, `GainExp`, `AddFatigue`, `HideMapObject`,
      `DisableMapObjectInteraction`, `EnableMapObjectInteraction`, `DisableInteraction`, `SpotMapObject`, `SpawnFx`,
      `Play2DSound`, `ShowBark`, `ShowBarkShared`. `AttachBuff` and `DetachBuff` were removed in Codex round 2: a buff's
      own components can run action lists.
    - Wrappers, whose branches are walked: `Conditional`, `RandomAction`, `RunActionHolder`.
    - Everything else keeps the check native: `TeleportParty`, `PlayCutscene`, `StartDialog`, `RunCommand`, `Spawn`,
      `PartyUnits`, `StartCombat`, `TimeSkip`, `OpenDoor`, flags, objectives, locations, and any unknown type.
    - The bounds are 16 levels and 1024 references, charged as references are enumerated. A tree beyond a bound counts as
      non-ordinary.
    - The sets come from an inventory of every `InteractionSkillCheck` authored in the 1421 installed scenes (lab:
      `Probe-SkillCheckInventory.ps1`, `skillcheck-inventory.txt`).
    - Inventory results: 854 checks, 244 with the ordinary shape (Approach, no component teleport, dialog or trap), and none
      with an authored callback. 106 of the 244 are carried by the allowlist from their decoded trees. 25 more use
      `RunActionHolder`, which the lab probe did not decode and the live reader walks. The remainder stay native (71 play
      cutscenes, for example).
    - Every leaf is a native `GameAction` with no nested action list. Its `RunAction` constructs no `UnitCommand` and calls no
      `UnitCommands.Run`, `Game.Teleport`, `Game.LoadArea`, dialog or cutscene member (contract NATIVE-IL).
  - The new kind `SkillCheckInteraction` has its own wording: "Mounted skill check accepted: Horse approach, rider attempts."
    and "Mounted skill check cancelled: ...".
  - `ReplacesOwnPlayerTravel(kind)` (chest or skill check) is the one eligibility decision at both travel sites.
  - `NewerOrderDisplacesRiderOrder` (Codex round 1 F1) is described under the controller below.
- `Integration/MountedCarriedInteractionFactReader.cs` (new) only reads facts. It never interacts, rolls, loads a blueprint
  or runs an action.
  - It reads the exact command and component types, `Type`, and the component teleports and `Dialog` (from their serialized
    `BlueprintReference.guid`). It also reads `Trap` and the persistent listener count of `m_AfterInteractionCallback`.
  - The scan covers both action holders plus the map object's `SkillCheckInteractionTrigger` lists, which native also runs.
    It walks only the three wrappers' branches.
  - References are tested by reference, never through Unity's object operators. Player builds deserialize a missing reference
    as a real null. This lets the same code run on the engine's own objects offline (contract F5). The live entry alone
    treats a component Unity reports destroyed as no component (`NotInteraction`), as the 0.2.21 test did.
  - The scan is cached per component while both holders and the trigger lists are the same objects. A failed trigger lookup
    or scan is not cached. It is reported as `unreadable component`, with its detail passed to the diagnostic.
  - Copying a list stops just past the scan bound.
- `Integration/MountedCombatController.cs`
  - `ClassifyCarriedInteraction` now just returns the classifier's decision on the reader's facts.
  - `ObserveContainerOrderRun` (the travel capture) and the first-tick replacement use `ReplacesOwnPlayerTravel`. After it
    interrupts the travel, the replacement stops the mount only if no successor owns its movement.
  - **Ground order (Codex rounds 1 and 2).** A rider's ground click is routed to the mount (`RouteGroundCommand`), so native
    `Run` never reaches the rider. On the rider it would have done two things (contract NATIVE-IL):
    - cleared the queue;
    - interrupted and removed the paired Standard slot whatever the range (`InterruptAndRemoveCommand(Move)`).

    Before this, the rider's pending plant order survived a redirect: the admission released the carrier, and the order
    bound again once the new move ended.
    - The ground-click prefix now hands `OpenGroundOrder` the unit the click addressed and the unit it runs on.
    - `ObserveGroundOrderRun` already applies one native effect of the routed order (`Rider.HoldState = false`). For the
      rider's own order rewritten to the mount, never an order addressed to the selected mount, it now also ends the rider's
      pending orders (`DisplaceRiderObjectOrders`, decided by `NewerOrderDisplacesRiderOrder`).
    - It interrupts the rider's slot command and drops the queued ones, if each is an unstarted, unfinished, non-AI chest,
      loot, corpse or ordinary skill-check order. There is no range exception.
    - This includes a redirect the busy mount queued: the older rider order could only act after it, which native
      promotion would end.
    - Spells, traps and an interaction already acting keep their existing handling.
    - Codex round 3 widened this to one displacement, `DisplaceRiderObjectOrders(newerOrder)`, decided by
      `NewerOrderDisplacesRiderOrder`. Every newer rider order the pair runs elsewhere reaches it:
      - the ground order rewritten to the mount;
      - an accepted rider-addressed attack dispatched on the mount (`AcceptStockRequest`). Native `Run` of the attack, a
        Standard command, would replace the rider's Standard slot. An attack addressed to the mount never displaces.
      - the stick taking the mount, for queued orders only (Codex round 4). `ContinuousDriveHost.ReleaseRiderHold` is
        reached only once the exact stick command owns the mount's Move slot, and it drops the queued orders
        (`slots: false`). Before this, a queued order promoted after the stick released the mount. A stick move that
        never starts drops nothing, and the rider's slot commands keep the established stick rules, so a held stick never
        cancels a newly clicked in-range chest.
      - the stick taking the mount, for the rider's slot orders (owner review of PR #93, P2).
        - At the fresh takeover, the prefix of native `UnitMoveContiniously.Init` (`CaptureRiderOrdersForStick`) captures
          the rider's eligible slot orders that are still out of range (`StickCapturesRiderOrder`). Each is held with its
          pair generation in `MountedStickOrderCapture`.
        - The capture is bound to the command native creates (the `Init` postfix).
        - At that exact command's confirmed admission (`ReleaseRiderHold`, `RetireStickCapture`), the captured orders the
          same pair still holds unstarted in the rider's slots end.
        - A refused or replaced stick command retires nothing, and each takeover replaces the capture.
        - Why: native `InterruptMove` at the takeover only reaches orders that have already ticked an approach
          (`IsMoveUnit`). A plant clicked just before the stick, not yet ticked, survived and could bind once the mount
          was idle.
        - An in-range chest clicked under a held stick is never captured.
    - All slot and queue work goes through the static `RetireRiderOrders(UnitCommands, endSlot, dropQueued, interrupt)`.
      The contract runs it on genuine containers.
  - A bound carrier whose command stops qualifying releases its delegated move (Codex round 1 F4). Cursor simulation is
    excluded.
  - Diagnostics:
    - The bind line (formatted inside the guarded logger) adds `targetId` and `skill` for a skill check.
    - The terminal line adds `targetId`.
    - "Mounted <ground order|attack order|stick movement> ended the rider's pending order: kind=...; from=<slot|queue>".
    - "Mounted skill check left to the native approach: refusal=...; action=...". This is once per command and at most 32
      times a session.
- Carrier (`MountedCarriedApproach`): unchanged. The mount moves for the rider's own unstarted command, which keeps its
  executor, target, approach point, radius, line of sight and interaction state. In range, native starts the command, plays
  the animation, rolls, grants the reward or damage, and spends the plant.

Not done, by design: no direct `Interact` call, no forged roll, no larger reach, no teleport, no dismount, no plant name,
area, DC or GUID test. Doors and traps keep their own routing.

## Behaviour by case

| Case | Expected | Offline evidence |
| --- | --- | --- |
| Fresh bush, rider selected alone, stationary outside 2 m | One click, carried approach (`kind=SkillCheckInteraction`), native start in range, one roll, rider mounted; the next move works (the carrier releases its own move) | The product's reader and classifier on the engine's objects built from each scene Mudleaf (contract PRODUCT-EXECUTED); `Decide` Carry; native contracts (one roll per action) |
| Already in range | No move, no second roll; success or failure keeps its own consequences | `Decide` refuses a started or finished command; the carrier returns false once `!ShouldUnitApproach`; native OnAction once |
| Dismounted control; party selection | Native approach; native `SelectUnit` decides; another member gets no mount approach | `Decide` unmounted / foreign executor refused; NATIVE-IL `SelectUnit` |
| Click while travelling, then stop or redirect | The earlier exact player travel yields on the first tick. A ground redirect ends the pending plant order, as native `Run` would; the abandoned bush is never checked later. A stop that interrupts the rider's command ends the carrier with it | `ReplacesOwnPlayerTravel`, `NewOrderReplacesOwnTravel`, `NewerOrderDisplacesRiderOrder` cases; NATIVE-IL native `Run` displacement; PRODUCT-IL the routed order reaches it |
| Unavailable, unreachable, scripted, other objects | No remote harvest or repeated roll; bounded unreachable end; passages, dialogs, cutscenes, commands, bridges, doors, traps, chests, corpses unchanged | Scan and classifier cases; contract: bridges, FindWay and the RunCommand, callback, trap and Direct variants `Other/None`, loot `Container`, gate `Door` through the live entry; native `ShouldBeInterrupted` when the check can no longer interact |

## Validation (focused; Fast tier)

Workflow budget `mudleaf-approach-20261212`, lab wrapper `analysis-cache/mudleaf-approach-20261212/Gate-Mudleaf.ps1`.

- `47d605f0` (first candidate): `scripts/Test-Tiers.ps1 -Tier Fast -Focused Test-SkillCheckApproachContracts.ps1,
  Test-Sprint3ApproachReaders.ps1` gave `TIER FAST PASS=5 FAIL=0` in 0.38 min.
  - Components 1636/0, contracts 12/0. Log `fast-47d605f0-2.log` (`90da6382...`).
  - DLL `30f5fc58...`, MVID `127845c7-05f7-44cb-89ed-1362a92244f1`.
- `3bd801ac` (Codex round 1 corrections): the same selection gave `TIER FAST PASS=5 FAIL=0` in 1.11 min.
  - Components 1637/0, Validate-Source 154/0, contracts 15/0, Sprint 3 approach readers PASS. Log `fast-3bd801ac.log`.
  - DLL `8a293fad6c79547a3b14151d89b1a6ae262d2a3801a8d61f8495cb03e2dfbd93`, MVID `472e5e7b-43a4-4580-afb4-7d25c2a1ec56`.
    Not packaged.
- `7ece4f08` (Codex round 2 corrections): the same selection gave `TIER FAST PASS=5 FAIL=0` in 1.28 min.
  - Components 1637/0, Validate-Source 154/0, contracts 16/0, Sprint 3 approach readers PASS. Log `fast-7ece4f08.log`.
  - DLL `d90cd5b91ebecc0e5dd845c577643ef89a07411ec551a0be44202d55d3ddcf99`, MVID `e81ad3e0-81e7-4d6f-865d-7c110d53f55f`.
    Not packaged.
- Controls for `Test-SkillCheckApproachContracts.ps1` on the round 2 code:
  - The 0.2.21 release DLL (`249b3e2b...`) scores 8/8: every product check fails, plus the leaf-safety check, which reads
    the product's allowlist (`contracts-base-0221-3.log`).
  - Mutant `kindof-2` (the reader stops recognizing the exact skill check) fails 4 checks (`contracts-mutation-kindof-2.log`).
  - Mutant `wrappers-2` (the reader walks no wrapper branch) fails the RunCommand-in-RandomAction variant
    (`contracts-mutation-wrappers-2.log`).
  - The round 1 mutants failed the same way.
  - The mutant DLLs are kept in the lab. Each source file was restored from the commit.
- `21702e7c` (Codex round 3 corrections, `a79be064`, plus the harness template stubs): `-Tier Fast -Focused
  Test-SkillCheckApproachContracts.ps1, Test-Sprint3ApproachReaders.ps1, Test-ContinuousDriveContracts.ps1,
  Test-MmrAttackOrdersFocused.ps1` gave `TIER FAST PASS=7 FAIL=0` in 4.08 min. Log `fast-21702e7c.log`.
  - Components 1637/0, contracts 16/0, continuous drive 59/0.
  - MMR attack orders: 16 of 16 children pass, including the attack-path harness and the lifecycle, ranged provocation,
    Mounted Shield and archery contracts.
  - DLL `58247b02192ef039b707ac6371b78807cfb73da2b252e661f2593a74136fa10e`, MVID `6757f5ca-5467-47bb-987b-9cda05d02ae1`.
    Not packaged.
  - On `a79be064` itself the same selection failed one step: the attack-path harness could not compile. It splices the
    production `AcceptStockRequest` and `CompleteGroundCommandAdmission`, which now reach `DisplaceRiderObjectOrders` and
    `groundOrderRiderToMount`. `21702e7c` adds both as stubs in `tests/Chunk7Diagnostics/AttackPathHarnessTemplate.cs`.
    Its attack scenarios hold no map-object order, so the displacement is counted, not modelled (`fast-a79be064.log`).
- `72e7f58d` (Codex round 4 corrections): the same four-script selection gave `TIER FAST PASS=7 FAIL=0` in 4.35 min. Log
  `fast-72e7f58d.log`.
  - Components 1637/0, contracts 16/0, continuous drive 59/0, MMR attack orders 16/16 children.
  - DLL `ba1884353592bcd821a0a243bd5771546c55b2b618c4a16671ae28c2d27813b4`, MVID `7dd17f44-b33f-4247-b7fd-43204a3cb942`.
    Not packaged.
- `8dc199ad` (accepted head, records only after `72e7f58d`): `-Tier Candidate -AssemblyTarget Kingmaker` with the same four focused
  scripts gave `TIER CANDIDATE PASS=11 FAIL=0` in 13.04 min (`candidate-8dc199ad.log`). This is superseded by the owner
  review correction. The worktree was edited while its later steps ran, so it is recorded as history, not as evidence for
  the final code.
- `d1afebe6` (owner review P2 and P3): the same four-script Fast selection gave `TIER FAST PASS=7 FAIL=0` in 8.24 min. Log
  `fast-d1afebe6.log`.
  - Components 1638/0, contracts 18/0 (the P3 compiled-reader cases and the P2 genuine-container cases among them),
    continuous drive 59/0, MMR attack orders 16/16 children.
  - DLL `6da39af891718ec650e54faab6d206831fba7e299c68d3a42d911b10bb8b9e27`, MVID `ff5c30a1-d2ae-45ae-a9f7-7424bf4e8c04`.
    Not packaged.
- **Baseline failure, not from this change:** `Test-MarkerOwnershipContracts.ps1` was in the first gate selection
  (`fast-47d605f0.log`) and failed 17/1. Its product inventory expects 6 play sites and finds 8, two of them
  `MountedPairAttackCommand.NewApproachMove`. None of the 8 is touched here. The 0.2.21 release DLL fails the same check
  with the same inventory (`marker-base-0221.log`, 17/1). The check is left as it is, not weakened.

## Independent review (direct read-only Codex)

- **Round 1** on `44340bcf`: CHANGES REQUIRED, five findings and three notes, all accepted. They are corrected in `3bd801ac`
  (lab `codex-r01/`).
  - F1, high: a ground redirect left the abandoned plant order live. Fixed with the routed-order displacement above.
  - F2, high: the denylist admitted `RunCommand`. Replaced by the allowlist from the inventory.
  - F3: authored after-interaction callbacks were not read. They now keep the check native.
  - F4: the scan cache was stale, a failure was cached for good, and a bound carrier drove on after its command lost
    eligibility. Now validated by holder identity, failures are not cached, and the carrier is released.
  - F5: the contracts built their own facts. They now run the product's reader on the engine's objects, with two mutation
    controls.
  - Notes: the replacement stops the mount only when no successor owns its movement; the bound is charged per reference;
    unreadable fields are reported; the bind line is guarded.
  - Left open at round 1: queued rider commands (closed in round 2) and the trigger lookup (still open, see below).
- **Round 2** on `7cd00c30`: CHANGES REQUIRED, five findings and four notes, all accepted. They are corrected in `7ece4f08`
  (lab `codex-r02/`).
  - F1, high: a queued plant order survived a redirect. Eligible queued orders are now dropped.
  - F2, high: a redirect queued on the busy mount missed the displacement. It now displaces at admission.
  - F3, high: a turn-based order addressed to the selected mount could end the rider's command. Displacement now requires
    the rider-to-mount rewrite.
  - F4: a short redirect kept the plant order. There is no range exception, matching native's paired-slot eviction.
  - F5: a failed read was reported as a non-ordinary action. It is now an unreadable component, with detail.
  - Notes:
    - The live entry rejects destroyed components.
    - The trigger lists are part of the cache key, with a two-read regression.
    - `AttachBuff` and `DetachBuff` were removed from the allowlist.
    - List copying is bounded.
  - Still open: the live trigger lookup is not exercised offline. It needs the engine's `GetComponent`, and none of the six
    Mudleaf objects has a `FactHolder`. The authored action lists are not watched for in-place edits; they are scene data.
- **Round 3** on `8b9746ba`: CHANGES REQUIRED, two medium findings and one low, all accepted. They are corrected in
  `a79be064` (lab `codex-r03/`).
  - F1: a later rider attack dispatched on the Horse left the plant order active.
  - F2: a queued plant order survived the stick.
  - Both now reach `DisplaceRiderObjectOrders`.
  - F3: the diagnostic now uses the deciding read's facts and detail.
- **Round 4** on `e7ff7464`: CHANGES REQUIRED, two P2 findings in the round 3 stick addition, both accepted. They are
  corrected in `72e7f58d` (lab `codex-r04/`).
  - F1: a stick move that never started could erase a queued interaction.
  - F2: a held stick could cancel a newly clicked in-range chest.
  - The stick now drops only queued orders, and only once its command owns the mount's Move slot.
- **Round 5** on `39296608`: **VERDICT: ACCEPT**, no blocking defect, no notes (lab `codex-r05/`). Codex confirmed:
  - the classifier admits the Mudleaf from its observed fields and rejects the bridge teleports and the nested Candlemere
    teleport;
  - the rider command keeps its target, range, line of sight and single native attempt;
  - travel capture and replacement share one decision;
  - the stick correction drops queued orders only after its command owns the mount.

  In-game verification remains.
- **Owner review of PR #93** (Pro, forwarded by the owner, on `8dc199ad`): one focused correction requested before merge.
  - P2: a stick redirect before the first approach tick left the older plant order in the rider's Standard slot (the
    successful stick admission passed `slots: false`). Corrected with the stick capture above. The executable regression
    on genuine rider containers covers:
    - a takeover before the first tick ends the distant plant;
    - a failed admission leaves the slot and queued interaction;
    - an in-range chest under a held stick survives;
    - a ground or attack redirect ends eligible slot and queued orders and leaves unrelated work.

    The mount-addressed row is the PRODUCT-IL pin: rider-to-mount only, and `!ownerIsMount`.
  - P3: the contract decoder merged the Conditional branches and the builder never made a `RunActionHolder.Holder`. The
    split is now kept. Three compiled-reader cases put the sole disallowed action in `IfFalse`, in the failed-check list,
    and behind a holder; each stays native, and the identical plant with `SpawnFx` is the positive control.
  - Disposition notes: the PR body is refreshed with the final results, the 16 contract checks are kept apart from the
    scene checks, and the marker baseline stays visible. The authored DC 25 and 2 m radius are recorded; the effective roll
    is the engine's. The owner check order is now cancellation first, then the same unspent bush.
- **Round 6** (Codex on the owner review correction, `49fadf5b`): CHANGES REQUIRED, two findings, both accepted. They are
  corrected in `11c5f1d5` (lab `codex-r06/`).
  - F1: a refused stick command, and a dismount, left the capture holding the command, its executor and the captured
    orders. Now a stick command that native `Run` observed without admitting spends its capture
    (`ObserveContinuousDriveRun` → `DiscardStickCaptureFor`), and `ReleaseContinuousDrive` discards any capture.
  - F2: the capture read range before eligibility, so a faulting read (a destroyed door) could skip the established stick
    cancellation. Now the capture runs after the established interrupts, checks eligibility first, and contains a
    faulting read to its slot.
  - Evidence on `11c5f1d5`, direct runs while Waking Rune held the lane: components 1638/0, contracts 18/0, continuous
    drive 59/0. The gate is to follow.
- **Round 7** on `ff92cce9`: CHANGES REQUIRED, one finding, accepted and corrected in `70ae2373` (lab `codex-r07/`).
  - The finding: a stick command that `Init` bound but native `Run` never installed is retired by a later drive settlement
    as orphaned, without passing `ObserveContinuousDriveRun`, so its capture stayed.
  - The fix: the capture lives only while the drive is still bound to its command. `SettleContinuousDrive` and the host's
    `Forget` call `DiscardStickCaptureUnlessDriveHolds`. Component cases cover the orphan.
  - Gate on `70ae2373` (same four-script Fast selection): `TIER FAST PASS=7 FAIL=0` in 6.8 min (`fast-70ae2373.log`).
    Components 1638/0, contracts 18/0, continuous drive and MMR attack orders pass. DLL
    `3e1ccd59a24115803daad568a653b9384a1af428a4a5b5ffa0f1ea839923ab6f`, MVID `66af86f5-d0e7-4ff6-9809-ff5daadd2e5a`.
- **Round 8** on `4038abbd`: it confirmed the round 7 fix and found two retention issues, both accepted and corrected in
  `fb5db34f` (lab `codex-r08/`).
  - P2: an `Init` aborted after the capture (a cancellation that throws) left an open capture. Now the takeover only
    stages its orders. The `Init` postfix takes them before the drive binds and publishes them bound to that exact
    command, and every settlement or dismount clears the staging.
  - P3: a retired order stayed in the travel tracker. `ForgetContainerOrder` now drops it.
  - Gate on `fb5db34f`: `TIER FAST PASS=7 FAIL=0` in 6.63 min (`fast-fb5db34f.log`). Components 1638/0, contracts 18/0.
    DLL `99b88ac7460e3a69334e406d6783b8e68915e2ca47fb660ac55cf80dcbedfb02`, MVID `7447b3d4-7f58-4c78-a6bd-6c3e5f674f44`.
- **Round 9** on `b651cefd`: **VERDICT: ACCEPT**, no blocking defect (lab `codex-r09/`). This closes the owner review's
  correction. In-game verification remains.

## Candidate and diagnostic package (final head)

- `67263423` (code identical to `fb5db34f`; records only after it): `-Tier Candidate -AssemblyTarget Kingmaker -Focused
  Test-SkillCheckApproachContracts.ps1, Test-Sprint3ApproachReaders.ps1, Test-ContinuousDriveContracts.ps1,
  Test-MmrAttackOrdersFocused.ps1` gave `TIER CANDIDATE PASS=11 FAIL=0` in 13.11 min (`candidate-67263423.log`,
  `b5e0928d...`). It adds Test-Harness, the paired activation and runtime manifest contracts, and the Kingmaker assembly
  contracts to the Fast selection. Run in a window with no Kingmaker process, by agreement with the Flight lab.
- Package: `scripts/Package.ps1 -ArtifactQualifier mudleaf-approach` under Windows PowerShell 5.1. It ran on a clean
  worktree, on the local alias branch `codex/mounted-combat-mudleaf-native` at `67263423`, in 1.19 min
  (`package-67263423.log`, `2e94ca7e...`).
  - ZIP `artifacts/KingmakerMountedCombat-0.2.21-mudleaf-approach-diagnostic.zip`
    `3d1a11625c125e10b4c7fc7dfadd3ddbd2108fd1bd4531f587de3fc15d05d75e`.
  - DLL `99b88ac7460e3a69334e406d6783b8e68915e2ca47fb660ac55cf80dcbedfb02`, the bytes both gates built. MVID
    `7447b3d4-7f58-4c78-a6bd-6c3e5f674f44`.
  - Validator 12/0. Python's namelist is exactly the two members (`Info.json`, the DLL). The version stays 0.2.21.
  - Not installed and not run in the game.

## Not verified

- No native run. The pair's approach to a bush 2 m radius (the delegated radius is 1.5 m after the saddle margin) has not
  been observed. Chests in the same scene use the same 2 m radius, and the F4 chest repair was observed natively (r02).
- Turn-based combat uses the existing carried-approach semantics. The Mudleaf allows interaction in combat
  (`NotInCombat = false`), but no turn-based skill check was exercised.
- The owner's click is not correlated with this path (see above).

## Owner check with one fresh plant (order from the owner review)

Use a fresh, unspent Mudleaf, or a save made before any attempt on it. Play unpaused, with the mounted rider selected alone.

1. Cancellation first. From about 10 m, click the bush. While the Horse is still walking, click the ground elsewhere, or
   push the stick.
   - Wait until the Horse has stopped.
   - Expected: no roll, no return trip, and the bush is still there.
   - Expected log line: "Mounted ground order ended the rider's pending order: kind=SkillCheckInteraction; ... from=slot"
     (or "Mounted stick movement ...").
2. The same unspent bush. From outside 2 m, click it once and nothing else.
   - Expected: the Horse walks to it and the rider stays mounted.
   - Expected: one native Lore (Nature) attempt in the combat log. On success the rider receives the herb; on failure,
     damage. Either way the bush disappears.
   - Expected: the next ground click moves the pair normally.
3. Expected log lines for step 2:
   - `Mounted carried approach bound: kind=SkillCheckInteraction; command=UnitInteractWithObject; ... target=Herbs3_N; targetId=...; skill=SkillLoreNature; approachRadius=2.00.`
   - Then `Mounted carried approach terminal: kind=SkillCheckInteraction; ... targetId=...; result=...; satisfied=True; ...`.
   - A line "Mounted skill check left to the native approach" means the classifier refused that object; send it with the
     log.
4. Control: repeat step 2 with another bush on foot (dismounted) and compare.
