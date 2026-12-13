# Mudleaf: a mounted rider's skill-check click brings the pair to the plant (2026-12-12, owner mission)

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
  - It adds `SkillCheck` for an exact `InteractionSkillCheck` that `SkillCheckRefusal` accepts: Approach type, no component
    teleport, no dialog, no trap, and no scripted action.
  - `MountedScriptedActionScan` walks the pass and fail action trees with bounds of 16 levels and 1024 nodes. A tree beyond
    a bound counts as scripted. It looks for the native actions that move the party or a unit, change area or map, rest,
    open a dialog or play a cutscene: `TeleportParty`, `TranslocatePlayer`, `TranslocateUnit`, `GlobalMapTeleport`,
    `GlobalMapTeleportLast`, `EnterKingdomArea`, `FakePartyRest`, `StartDialog`, `ShowDialogBox`, `PlayCutscene` and
    `ContextActionTranslocate`.
  - The new kind `SkillCheckInteraction` has its own wording: "Mounted skill check accepted: Horse approach, rider attempts."
    and "Mounted skill check cancelled: ...".
  - `ReplacesOwnPlayerTravel(kind)` (chest or skill check) is the one eligibility decision at both travel sites.
- `Integration/MountedCarriedInteractionFactReader.cs` (new) only reads facts. It never interacts, rolls or runs an action.
  - It reads the exact command and component types, `Type`, the component teleports, `Dialog` and `Trap`.
  - The scan covers both action holders, plus the map object's `SkillCheckInteractionTrigger` lists, which native also runs.
    It recurses through every `ActionList`, `ActionList[]` and `ActionsHolder` field of an action (`Conditional`,
    `RunActionHolder`, the roll actions).
  - The scan result is cached per component instance in a `ConditionalWeakTable`.
  - A reference it cannot read counts as present, and a failed scan as scripted. Either way the check stays native.
- `Integration/MountedCombatController.cs`
  - `ClassifyCarriedInteraction` now just returns the classifier's decision on the reader's facts.
  - `ObserveContainerOrderRun` (the travel capture when the order runs) and the first-tick replacement use
    `ReplacesOwnPlayerTravel`.
  - Diagnostics:
    - The bind line adds `targetId` and `skill` for a skill check.
    - The terminal line adds `targetId`.
    - New: when an exact skill check of this mounted rider stays native, it logs "Mounted skill check left to the native
      approach: refusal=...; action=...; target...". This is once per command and at most 32 times a session.
- Carrier (`MountedCarriedApproach`): unchanged. The mount moves for the rider's own unstarted command, which keeps its
  executor, target, approach point, radius, line of sight and interaction state. In range, native starts the command, plays
  the animation, rolls, grants the reward or damage, and spends the plant.

Not done, by design: no direct `Interact` call, no forged roll, no larger reach, no teleport, no dismount, no plant name,
area, DC or GUID test. Doors and traps keep their own routing.

## Behaviour by case

| Case | Expected | Offline evidence |
| --- | --- | --- |
| Fresh bush, rider selected alone, stationary outside 2 m | One click, carried approach (`kind=SkillCheckInteraction`), native start in range, one roll, rider mounted; the next move works (the carrier releases its own move) | Classifier on the scene's own facts (contract PRODUCT-EXECUTED; components "Mudleaf: the observed ..."); `Decide` Carry; native contracts (one roll per action) |
| Already in range | No move, no second roll; success or failure keeps its own consequences | `Decide` refuses a started or finished command; the carrier returns false once `!ShouldUnitApproach`; native OnAction once |
| Dismounted control; party selection | Native approach; native `SelectUnit` decides; another member gets no mount approach | `Decide` unmounted / foreign executor refused; NATIVE-IL `SelectUnit` |
| Click while travelling, then stop or redirect | The earlier exact player travel yields on the first tick; a newer order wins; the abandoned check ends with the carrier | `ReplacesOwnPlayerTravel` and `NewOrderReplacesOwnTravel` cases; the request flow's existing release (`MountedCarriedRequestFlow`, unchanged) |
| Unavailable, unreachable, scripted, other objects | No remote harvest or repeated roll; bounded unreachable end; passages, dialogs, bridges, doors, traps, chests, corpses unchanged | Classifier and scan cases; contract: bridges and FindWay `Other/None`, loot `Container`, gate `Door`; native `ShouldBeInterrupted` when the check can no longer interact |

## Validation (focused; Fast tier)

Workflow budget `mudleaf-approach-20261212`, lab wrapper `analysis-cache/mudleaf-approach-20261212/Gate-Mudleaf.ps1`.

- `47d605f0`: `scripts/Test-Tiers.ps1 -Tier Fast -Focused Test-SkillCheckApproachContracts.ps1, Test-Sprint3ApproachReaders.ps1`
  gave `TIER FAST PASS=5 FAIL=0` in 0.38 min:
  - components 1636/0 (6 new cases), Validate-Source 154/0;
  - skill-check contracts 12/0;
  - Sprint 3 approach readers PASS.
  - Log `fast-47d605f0-2.log` (`90da6382...`). DLL `30f5fc5854d806fc904f229fcfc3e97f8962b02fb42c0c44c94527cf1573ce72`,
    MVID `127845c7-05f7-44cb-89ed-1362a92244f1`. Not packaged.
- The 0.2.21 release DLL (`249b3e2b...`, MVID `45fd62d7...`) fails exactly the five PRODUCT checks of
  `Test-SkillCheckApproachContracts.ps1` and passes its seven ASSET and NATIVE-IL checks (7/5, `contracts-base-0221.log`).
- **Baseline failure, not from this change:** `Test-MarkerOwnershipContracts.ps1` was in the first gate selection
  (`fast-47d605f0.log`) and failed 17/1. Its product inventory expects 6 play sites and finds 8, two of them
  `MountedPairAttackCommand.NewApproachMove`. None of the 8 is touched here. The 0.2.21 release DLL fails the same check
  with the same inventory (`marker-base-0221.log`, 17/1). The check is left as it is, not weakened.

## Not verified

- No native run. The pair's approach to a bush 2 m radius (the delegated radius is 1.5 m after the saddle margin) has not
  been observed. Chests in the same scene use the same 2 m radius, and the F4 chest repair was observed natively (r02).
- Turn-based combat uses the existing carried-approach semantics. The Mudleaf allows interaction in combat
  (`NotInCombat = false`), but no turn-based skill check was exercised.
- The owner's click is not correlated with this path (see above).

## Owner check with one fresh plant

Use a fresh, unspent Mudleaf, or a save made before any attempt on it. Play unpaused.

1. Select the mounted rider alone, about 10 m from the bush.
2. Click the Mudleaf once, and nothing else.
3. Expected:
   - The Horse walks to the bush and the rider stays mounted.
   - One Lore (Nature) roll appears in the combat log. On success the rider receives the herb; on failure, damage. Either
     way the bush disappears.
   - The next ground click moves the pair normally.
4. Expected log lines:
   - `Mounted carried approach bound: kind=SkillCheckInteraction; command=UnitInteractWithObject; ... target=Herbs3_N; targetId=...; skill=SkillLoreNature; approachRadius=2.00.`
   - Then `Mounted carried approach terminal: kind=SkillCheckInteraction; ... targetId=...; result=...; satisfied=True; ...`.
   - A line "Mounted skill check left to the native approach" means the classifier refused that object; send it with the
     log.
5. Control: repeat with another bush on foot (dismounted) and compare.
