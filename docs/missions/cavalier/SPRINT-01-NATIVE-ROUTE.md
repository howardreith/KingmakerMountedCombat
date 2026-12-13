# Cavalier Sprint 01: the isolated level-up and cold-reload route (design)

Status: DESIGN, with the first slice in progress (2026-12-13, owner assignment "isolated level-up and cold reload"). Nothing in
this document has run natively. It records the route chosen for the first deliverable (a human built through the native builder
takes Cavalier and the Order of the Sword, receives exactly one KMC Horse, saves, exits and reloads with the same mount in a fresh
process) and why, from the code and the lab's records.

## Facts that shape the route

- **The lab cannot run any save-backed route.** `runtime-state/fixture-qualification.json` is absent, and the configured save root
  holds no `KMC_AUTOMATION_BASELINE` and no Working save (checked 2026-12-13). Every save-backed scenario in
  `Invoke-KingmakerRuntimeScenario.ps1` needs the suite pins, `-SaveAccessAllowed`, the allowlist, `Assert-KmcQualificationSuiteContinuity`
  (which validates the Baseline/Working pair in the human save root) and the Working save transaction. The native isolation itself
  (`PersistenceSaveAuthorization`) needs an A-campaign identity, the protected baseline hash and one read-only fixture entry: its
  constructor refuses an allowlist made only of bootstrap (campaign B) leaves ("needs the validated fixture campaign beside it").
- **The native new game starts with the preset's player.** `Game.LoadNewGame(preset)` uses `Game.NewGameUnit` when the main-menu
  character generator has set it, else `preset.PlayerCharacter ?? BlueprintRoot.DefaultPlayerCharacter`, mints `Player.GameId`
  and queues the preset's first autosave. Main-menu character generation (a unit created before any world exists, and its pet) is an
  unverified path in this repository; the existing bootstrap requires `NewGameUnit == null`.
- **The native bootstrap never passed.** `chunk7-native-main-bootstrap` used nine native attempts, all FAIL
  (`docs/CHUNK7-NATIVE-OBSERVATIONS-2026-10-12.md`). Attempt 8 reached the native world and completed the autosave, then the main
  campaign entered its authored opening dialogue (Default at readiness, Dialog a frame later); the scenario never gives story input.
- **The native builder is already driven by code.** `Sprint8Build` (`Diagnostics/Sprint8PaladinScenario.cs`) hires a custom
  companion through the native `CreateCustomCompanion` action (character-generation mode), fills race, class, selections, skills,
  name, alignment and voice, and commits through the native builder; its generic choice fallback skips `AddPet` features, so the order
  and the mount must be pinned explicitly. Its callers today are save-backed (Phase3d Horse tranche, Chunk7 Paladin bond).
- **Saves.** A native Manual is `SaveManager.CreateNewSave(name)` plus `Game.SaveGame(descriptor, callback)` (campaign-B pattern);
  the installed game issues no level-up autosave. In an otherwise empty isolated root the first native Manual is numbered 1.

## The route

Two new lab-only scenarios in the no-save-v1 shape with a run-owned isolated root, each separately authorized; the one-update
`cavalier-private-publication` menu scenario is unchanged.

1. **`cavalier-isolated-create`** (zero input saves).
   - Launcher: a new route beside the menu route (not a relabelled save-backed one): the profile snapshot (Params, PlayerPrefs,
     profile), a fresh owned root `runtime-staging/persistence-<runId>/` with empty `Saved Games` and `Areas` and an `owner.json`
     binding run, token, scenario, package and declared operations (no source save); the Cavalier publication authorization (held
     launch phase, as today); `New-KmcRunTransactionState -Mode no-save-v1`; after exit the isolated leaves are hashed into evidence,
     the human save metadata must be unchanged, and the usual settlement restores and verifies the profile.
   - Isolation: a fixture-free authorization mode in `PersistenceSaveAuthorization`, selected only by this scenario and bound to the
     owned root: every entry is a campaign-B writable leaf (the first autosave, admitted before any area, and one Manual); no load is
     permitted; the A identity is a run-derived sentinel that can never equal a real campaign id, and the baseline hash is a value no
     save can have; the root must be empty at binding; `NativePersistenceIsolation.Install/Bind` are reused unchanged (save path,
     stash folder, slot settings, write leases, Steam cloud blocked) and redirection is verified before `LoadNewGame`. Isolation is
     held for the process lifetime, as today.
   - Engine: menu admission and `LoadNewGame` with the authored preset and its default player (the bootstrap's flow), so the main
     character is the unchanged control; wait for the world; then, under the guarded builder operation, publish the Cavalier
     privately, hire a custom companion through the native builder and fill it as a human Cavalier with explicit choices (Order of
     the Sword, the KMC Horse bond), commit, withdraw the publication (also on cancellation, lost authorization or failure); verify
     one order, its skill, one Horse whose master and source match, rank 1 and 2 HD; then one native Manual save, waited to
     completion; then exit.
   - Open question to settle natively first: the authored opening dialogue. The Endless start (`NativeCampaignBootstrap.Resolve`,
     licensed installs only) may avoid it; otherwise the engine must act in Default windows or wait for the dialogue state, without
     synthesizing story input. The first native run of this scenario is therefore also an observation of the start.
2. **`cavalier-isolated-cold`**: a fresh process, a fresh owned root holding an ordinary copy of the verified Manual (never a hard
   link; the master stays outside writable roots), one read-only hashed entry with the created campaign's identity, one load, no write;
   the Cavalier selection stays hidden (no publication); it compares stable owner, pet, source, order, progression and benefit
   identities with the create run's evidence.

Readers: v1 branches and scenario lists in `Test-RuntimeRequest.ps1`, `Test-RuntimeGameResult.ps1` and `Test-RuntimeResult.ps1`,
and an evidence module modelled on `Chunk7NativeBootstrapEvidence.ps1`. Recovery: the new transaction shape must be exercised by
`Recover-KingmakerRuntimeTransaction.ps1` and the profile tool's `-AfterTransactionRecovery` (the default mode already refuses the
Cavalier shapes); the isolated root is run-owned output and is never written by recovery.

## Risks

1. Fixture-free isolation is the safety core: a mistake would let the new campaign's autosave rotation write into the human save
   folder. It is built first, offline, with its own tests and an independent review, before any launcher or engine work uses it.
2. The authored opening dialogue (above).
3. Custom-companion hire inside a fresh campaign (cost, area and UI preconditions of `CreateCustomCompanion`) is unproven outside
   the save-backed tranches.
4. The publication window must cover the builder's preview and commit and be withdrawn before the save; the cold process must resolve
   the Cavalier without publication.
5. Story and UI writes to PlayerPrefs, Params and the profile are settled by the existing snapshot and restoration.

## Order of work

1. Fixture-free authorization mode with offline tests (bad paths, links, stale identity, undeclared reads and writes, cancellation).
2. Launcher route, protocol admission, readers and recovery for the create shape, with WhatIf and temporary-lab tests.
3. Create engine, then an observation run of the start (one native attempt), then the first pair.
4. Cold engine and the cold-load proof.
5. Then the matrix (Paw, order switch and cancel, levels 1/4/20, Paladin multiclass, respec, death, removal, clean control).
