# Cavalier Sprint 01: the isolated level-up and cold-reload route (design)

**Closed (2026-12-14):** Sprint 01 is integrated at main `32c9b20fb45fea21b8b06b2ca190869d1bd55236` (ledger closed at 177.68 of
240 minutes). This document is the Sprint 01 record; current work is Sprint 02A (`docs/missions/cavalier/SPRINT-02-CHALLENGE.md`).
The control-identity audit of the retained runs is `docs/missions/cavalier/control-identity-audit-20261214.json`.

Status (2026-12-14): the zero-input-save isolation, the create and cold scenarios are implemented and independently reviewed; three
native create attempts ran (all FAIL, each restored exactly; the third through a reviewed guarded recovery). Attempt 3 observed the
human Cavalier 1 of the Sword with its skill and one 2 HD KMC Horse at rank 1 in the native builder; its control check failed. The
cold reload, the Paw hire and the matrix have not run natively. See "Progress" at the end. It records the route chosen for the first deliverable (a human built through the native builder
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

## Progress (2026-12-13)

- Ledger `cavalier-sprint01-20261212` raised once from 120 to 240 minutes (owner assignment; recorded in `allowanceAdjustments`,
  71 prior entries and 92.82 charged minutes kept; copy `analysis-cache/cavalier-sprint01-20261212/preserved/budget-before-allowance-adjustment-2.json`).
- `CURRENT.md`'s historical 01A paragraph restored to its `0db3c378` wording (the #92 documentation conflict); the handoff's
  multiclass proficiency claim is an expectation until observed (`5c5bb49d`).
- **Fixture-free isolation** (`7567dc50`, `952d7fe1`, `7c2b71fc`): `PersistenceSaveAuthorization.ForIsolatedCampaign` (only the run's
  own `runtime-staging/persistence-<runId>` with an empty, unlinked save folder and area stash; only empty writable leaves of its own new
  campaign; no load; a non-GUID sentinel fixture identity and an impossible baseline hash; the constructor flag enforces its own
  bounds; the general rule that a bootstrap campaign needs the fixture campaign is unchanged), `RuntimeSaveAuthorization.ActivateIsolatedCampaign`
  (activation with that authority bound in the same lock; an inactive authorization would leave the native save routine ungated) and
  `IsolatedCampaignIsolation` (at the empty menu: authority, activation, the unchanged native redirection, an empty redirected
  enumeration; held for the process lifetime). Component tests 1643/0; each protection's removal fails its test. Independent review:
  ACCEPT, three should-fix items corrected before wiring.
- **Create scenario** `cavalier-isolated-create` (`c56eb105`, `2e4caeac`): launcher route (own empty root and `owner.json` under the
  lock before the game starts, the publication authorization, the profile snapshot, a declared 780-second budget, a hashed inventory of
  the isolated root after exit that fails on any undeclared leaf), host engine (isolation before any world; the authored native new
  game with the preset player as the unchanged control; the first autosave freezes the engine-minted campaign; an ordinary Default
  state is awaited, no story input is given; the publication covers only the native builder operation, with the Order of the Sword
  and the KMC Horse bond pinned, one builder step per frame and automatic level-up off, withdrawn after the commit and on every
  failure; the Horse's native progression settles and its native levels are committed; owner, Horse and control are verified; one
  native Manual save is waited to completion), readers, recovery predicates (the default recovery entry refuses this shape too) and
  tests (`Test-CavalierIsolatedCreate.ps1` 52/0; focused Fast 14/0 on `c56eb105`). Independent review: two rounds of corrections
  (a compile error, the owned-pet count type, the leased mounted-control counts, the outer budget, withdrawal exception safety, stage
  guards, pet settlement, builder pacing, reader field checks, the KMC Horse GUID), then ACCEPT at `2e4caeac`.
- Known first-run uncertainties (each fails safely): the authored opening dialogue; whether the hired companion has a view when
  brought to the field; the exact number of leased mounted-control facts (accepted 1 to 2 until observed); the native Manual number
  (declared `Manual_1_KMC_CAV.zks`).
- Cold-load scenario `cavalier-isolated-cold` (`73a935dd`, review corrections to `39a9283f`; independent ACCEPT): one read-only,
  hash-pinned copy of the producer's verified Manual in its own run root, loaded through `MainMenu.LoadGame` after a full process
  exit; it verifies owner, order and skill, bond, the same pet id, blueprint and master, rank 1, 2 HD, hidden selection, loads 1 and
  writes 0. Not yet run natively (it needs a create PASS first).
- Native create attempt 1, `cavalier-create-39a9283f-live-1` (package `6fbd1cdb...`, DLL `29f7fc42...`): **FAIL** at stage 5, 4
  assertions passed and 1 failed. The preset (dlc-endless), isolation in its own root, the frozen world and autosave
  (`Auto_1.zks` only) and the exact private publication were observed. The builder commit faulted ("Collection was modified"): the
  generic fallback had taken a TweakOrTreat human alternate racial trait whose `TweakOrTreat.RemoveSelection` component calls the
  native `UpdatePreview` inside `ApplyLevelup` (game log stack). Restoration: exact (independent before/after Params, PlayerPrefs,
  Mods, saves; profile bytes; no lock or authorization).
- Native create attempt 2, `cavalier-create-de0d7a7a-live-1` (package `7e2c9080...`, DLL `faf708de...`; correction `ecfc4168`,
  review narrowing `de0d7a7a`): **FAIL** at stage 5, 4 passed and 1 failed: the native level was incomplete. The correction left
  optional selections empty, but native `LevelUpState.IsComplete` requires every selection with a selectable item filled, optional
  or not. Observed choices: HumanExtraFeat, BasicFeatSelection, the pinned Sword order and Horse bond (illegal Paw order and
  `CavalierMountContinue` attempts refused); empty: TraitsSelection, TraitSelection2Feature, FavoredClassSelection,
  AlternativeRacialTraitsSelection0HumanRace. Restoration: exact (same independent readings).
- Correction `a7dcbad7` (independent ACCEPT): the skip is removed; `Sprint8Build.AvoidOption` (null by default, so Sprint 8 and
  Chunk 7 are unchanged) excludes, for this hire only, options whose feature carries `TweakOrTreat.RemoveSelection` (exact type and
  assembly); every selection is still filled and avoided options are recorded. Clean Fast 13/0 (4.23 min); package `377e25d5...`,
  DLL `92d1f51b...`, MVID `4907804f-...`; WhatIf `cavalier-create-a7dcbad7-whatif-1` PASS. Not run natively: the two attempts this
  selection is allowed are used, so a third needs authorization. Ledger: 119.43 of 240 minutes.
- Owner authorization (2026-12-14) of a third create attempt on the unchanged `a7dcbad7` package, then the cold WhatIf and one live
  cold reload of its verified Manual. Declared native batch `cav01-create-filter-a7dcbad7` (for `cavalier-isolated-create/-` and
  `cavalier-isolated-cold/-`), recorded before launch. Rationale: attempt 1 (stage 5) took an alternate trait whose component changed
  the selection collection during the commit; attempt 2 (stage 5) left four selectable rows empty, which native completeness refuses.
  Changed input: the builder fills every selectable row and removes options carrying `TweakOrTreat.RemoveSelection` from this hire's
  fallback only; native completeness and the pinned Sword and Horse remain mandatory. Predicted discriminating result: stage 5
  completes with every formerly empty row filled by an option without that component (recorded in `*AvoidedOptions`), and no
  "Collection was modified" fault; a fault or incomplete level would refute the hypothesis. Attempt numbering continues: this is
  create attempt 3.
- Native create attempt 3, `cavalier-create-a7dcbad7-live-1` (batch `cav01-create-filter-a7dcbad7`, the unchanged `a7dcbad7`
  package `377e25d5...`, DLL `92d1f51b...`, MVID `4907804f-...`): **FAIL** at stage 6, 10 assertions passed, 1 failed, 54 s in game.
  - Observed (expected): the preset (dlc-endless), isolation in the run's own root, the frozen campaign and its one autosave, the exact
    private publication and its exact withdrawal; the builder completed: every formerly empty selectable row filled (TraitsSelection
    CombatTrait, TraitSelection2Feature FaithTrait, FavoredClassSelection, both alternate-trait rows: GiantAncestery and the keep-normal
    choice), the eight `TweakOrTreat.RemoveSelection` alternatives recorded in `*AvoidedOptions` and none chosen, the illegal Paw order
    and the illegal continue-companion bond offered and refused, a repeated click on each pinned choice not accepted
    (`*DuplicateAccepted` false; a native no-op, not a grant); a native human Cavalier 1, exactly the Order of the Sword with Lore
    (Religion) as a class skill, one KMC Horse (`4016c7db...`) whose master is the Cavalier, companion rank 1, 2 HD, its native level
    committed once. The hypothesis of attempts 1 and 2 is confirmed: no fault, a complete level.
  - Failed: the control (the preset's main character) gained one feature (35 to 36) between the world capture and the pair check;
    the evidence recorded only counts, so the feature is unknown. The run also reported 2 leased mounted-control facts, a lead to
    check. Not saved (no Manual), so no cold reload was possible.
  - Restoration: the launcher's settlement stopped fail-closed ("PlayerPrefs delta is outside the observed native startup
    changes") and kept the lock: the console display had become 1280x720 (the profile held 1920x1200) and the game wrote
    `Screenmanager Resolution Height` 1200 to 1080 and `ScreenResolution` 0 to 8 at startup (plus UMM's `LastUpdateCheck` and the
    two session values). Mods, saves and Areas were exact. Recovered: preserved state hashes
    (`preserved/original-cavalier-create-a7dcbad7-live-1.sha256`, 306 files); recovery branch `codex/kmc-cav-01-recovery-a7dcbad7`
    from `a7dcbad7`, commit `99c09081`: a run-pinned exact admission of that one display reset (a DWord written back as a DWord),
    sandbox cases 41/0, profile protection 130/0 with the LF recovery tool (the CRLF failure is pre-existing on the unpatched
    candidate), independent review ACCEPT; read-only preflight clean; `Recover-KingmakerRuntimeTransaction` WhatIf PASS then PASS
    (Mods `d3ba94b1...`, saves `6a8a8ad1...`, lock released); `Recover-KmcPersistenceProfile -AfterTransactionRecovery` WhatIf PASS then
    PASS. Independent readings equal the pre-run readings (Params `d5985a92...`, PlayerPrefs, Mods, saves, Areas); no lock, process or
    authorization. The verdict stays FAIL.
  - Further launches are held: while the console display stays 1280x720 every launch writes the same display values and the
    unmodified settlement refuses them. Admitting that delta for every run is a safety-guard decision for the owner and Pro.
- Corrections after attempt 3 (bond tip, independently reviewed; not run natively):
  - Cold producer admission (`9dd222c9`, `3eb1fb12`): the producer must have one completed launcher entry in the workflow ledger
    (written only after its final reader passed; the PASS string in `runtime-result.json` is written before that reader), pass the
    create reader's own evidence contract (shared `CavalierColdSource.ps1`) and still hold exactly its recorded Auto and Manual on
    disk, before admission and again under the lock before the copy. Behavioral cases against a temporary lab (a valid producer,
    a missing Auto, changed bytes, another run, late failed, incomplete, interrupted and absent ledger entries, and more) and the
    real launcher refusing an absent producer before admission (no ledger entry, evidence, root or copy).
  - Builder evidence (`9dd222c9`, `3eb1fb12`): the fallback choice is a pure tested helper (safe fallback, refused option, a row with
    no safe option, an unchanged ordinary caller); a faulted level keeps its partial record; the create reader rejects missing or
    contradictory builder evidence. The trait filter stays diagnostic-only (this hire only); whether an ordinary player taking that
    trait with any class meets the same fault is a separate compatibility question, not isolated by these runs.
  - Benefit ownership (`90bf93a3`, `30039137`): the bond's copied pet benefits and saved claims are observed immediately before the save
    and after the cold reload, and the final cold reader requires them equal. Scope: the cold assertions prove the pair; benefit
    rows are evidence only where they are non-empty, and no withdrawal of an independently held benefit has run natively.
  - Paw hire (`60259105`, `30039137`): after the human pair and before the save, a native halfling takes Cavalier 1 of the Paw with
    the KMC Riding Dog bond pinned, then the disclosed experience to exactly the level-4 threshold (refused unless the rate is 100
    percent), three native level-ups inside the guarded publication window, the same dog from rank 1 and 2 HD to rank 4 and 4 HD,
    the control re-checked and a second settlement pass that adds nothing; 18 assertions in all. The control records feature names.
    The cold scenario does not yet re-verify the Paw pair after reload.
- Not proven: the first pair's save, the cold reload, the Paw hire and the rest of the matrix. No Sprint 01 acceptance is claimed.
- Reviewed source `30039137` (records `1cce16c6`): clean combined Fast `TIER FAST PASS=13 FAIL=0` (3.33 min) in a disposable checkout;
  diagnostic package `artifacts/KingmakerMountedCombat-0.2.21-cavalier-native-30039137-diagnostic.zip` (zip `098539b6...`, DLL
  `9d43a115...`, MVID `7320a97a-d909-4594-84cd-f63b7b497f16`, version 0.2.21). Its create WhatIf was refused while another project's
  game was running (correct); repeated as `cavalier-create-30039137-whatif-2`: purity PASS (ledger 129.2 of 240 minutes).
- Integration rehearsal (disposable, not pushed): detached from main `0791033a` (0.2.22), merged charter `f0b88cc6`, chassis
  `ac4b11f6` and bond `7307e1ce`; the only conflicts were the top of CURRENT.md (twice), combined by hand keeping every section
  (main's three newest, then 01B, then 01A); both project files merged automatically with main's `MountedCarriedInteractionFactReader.cs`
  and every Cavalier entry and no duplicate; version 0.2.22 kept. Rehearsal `d88a42e5` (tree `4abfd4aa...`): clean Fast
  `TIER FAST PASS=13 FAIL=0` (2.95 min). Not an integration: the PRs stay drafts and the conditions above are unmet. Reviews: `9dd222c9` ACCEPT, `60259105` CHANGES REQUIRED
  (corrected in `30039137`, recheck ACCEPT), recovery `99c09081` ACCEPT. Pro remains the primary reviewer.

- Pro's review of `30039137` (2026-12-14): the human case must save without the Paw stages; mounted controls checked per owner;
  the control's added feature identified. Display: the active session's mode follows whether a remote-desktop connection is
  attached. At 00:40 UTC session 2 was on the console (reported 1280x720, the reading behind attempt 3's display delta); at 02:28
  UTC the same session 2 is a remote-desktop session (`rdp-tcp#50`) whose effective mode (DPI-aware metrics and the active display
  device) is 1920x1200, the mode PlayerPrefs holds. No host display setting was changed. Attempt 3's single delta does not prove
  a fixed rewrite on every launch; the earlier categorical statement is withdrawn.
- Correction `3bb33c0a` (human case only; per-owner control checks; the control's features by identity at four points):
  clean Fast 13/0 (2.69 min); package `269dd91d...` (DLL `adc17b4f...`, MVID `6d78b194-...`); WhatIf `cavalier-create-3bb33c0a-whatif-1`
  PASS (ledger 132.37 of 240).
- Declared batch `cav01-create-human-3bb33c0a` (create attempt 4, then the cold reload). Changed inputs: the Paw stages removed
  from the human case; the control's features recorded by identity at the world capture, before publication, after the builder
  commit and after pet settlement; per-owner control checks; the display effective at 1920x1200. Predicted: the human pair is made
  again as in attempt 3 and saved (Auto and Manual), with exactly MountCompanion and MountState on the Cavalier owner. If the
  control's change repeats, the run fails at stage 6 again (the control check stays strict) and its staged diffs name the feature
  by GUID, name, rank and source; that run is then diagnostic only, and the unexplained mutation remains FAIL.

- Review of `3bb33c0a`: ACCEPT with two should-fix items (a multiset feature diff; MountState only when movement is disabled), corrected
  in `ac9ecd65` with three notes (a first-point fault recorded, an observation at the finish, per-unit hotbar refusal); recheck
  ACCEPT. Reviewed source `ac9ecd65`: clean Fast 13/0 (2.78 min); package `95c5f9f7...` (DLL `68ed2f63...`, MVID
  `941aa645-16e4-43d0-872c-4e39cbce647e`); WhatIf `cavalier-create-ac9ecd65-whatif-1` PASS. The batch declared for `3bb33c0a` ran as
  `cav01-create-human-ac9ecd65` for this corrected candidate.
- **Native create attempt 4, `cavalier-create-ac9ecd65-live-1`: PASS** (48 s in game; 12 assertions, no error; both readers; the
  launcher's final verdict; ledger entry completed). Session 2 was the remote-desktop session at 1920x1200.
  - The authored new game (dlc-endless, area `c49315fe...`), campaign `9f8b9852-3134-4548-b4f4-0b1626d539d4`, main actor (the control)
    `5f58e96e...`; the private publication for the builder and its exact withdrawal; a native human Cavalier 1, owner
    `12f684ab-b3ab-446c-94e3-78f3e6f8bc41`, exactly the Order of the Sword with Lore (Religion), one KMC Horse
    `c12ed004-5254-497b-bfb9-22382cc4b481` (`4016c7db...`) whose master it is, rank 1, 2 HD.
  - The control: 35 features at every point (world capture, before publication, after the builder commit, after pet settlement, at
    the finish), none added or removed. Attempt 3's single added feature did not recur; its identity remains unknown (attempt 3
    recorded only counts), so that observation stays unexplained and its FAIL stands.
  - Mounted controls: exactly `KMC_MountCompanionAbility` and `KMC_MountStateAbility` on the Cavalier owner, one each, as the lease
    policy decided; none on the control or the Horse; one managed hotbar slot.
  - Benefits before the save: `ShareFavoredEnemyPet` (`cd7b8316...`) claimed by the bond for the Horse and held at rank 1.
  - Producer verified before cold (`Verify-CavalierProducer.ps1`): one completed launch entry; both readers of the candidate; exactly
    `Auto_1.zks` (543175 bytes, `983f1f1d...`) and `Manual_1_KMC_CAV.zks` (542025 bytes,
    `e7f44ab7c33a787aa55603adf573fed2681b6fa53b7f917a9f7d10545caa0ee3`), unlinked, equal across the game evidence, the inventory and the
    disk; two saves, no load; the reviewed cold admission admitted it. A read-only master copy is kept in
    `analysis-cache/cavalier-sprint01-20261212/masters/` and the producer leaves were made read-only.
  - Restoration exact (independent Params, PlayerPrefs, Mods, saves and Areas readings; profile bytes; settled marker; no lock or
    authorization).
- **Native cold reload, `cavalier-cold-ac9ecd65-live-1`: PASS** (fresh process, the same source commit and DLL, the pinned Manual
  as an ordinary copy in its own root; WhatIf `cavalier-cold-ac9ecd65-whatif-1` PASS first): 7 assertions, no error, one load, no
  write; the same campaign, area and main actor; the same owner as Cavalier 1 of the Sword with its skill and the Horse bond, the
  same Horse with the same master, rank 1, 2 HD; the class hidden; the benefit row equal to the producer's before the save; the copy
  unchanged; both readers and the launcher's verdict; ledger entry completed. Restoration exact (independent readings, profile
  bytes, settled marker, no lock). The producer is unchanged. Ledger: 139.12 of 240 minutes.
- The first deliverable is shown natively: a human created through the native builder took Cavalier and the Order of the Sword,
  received exactly one KMC Horse, saved, and reloaded with the same mount in a fresh process. The benefit row shows one observed
  claimed benefit surviving the reload; withdrawal of an independently held benefit has not run.

- The Paw case as its own selected scenario `cavalier-isolated-paw` (`55330bef`; review CHANGES REQUIRED: the stage-7 human benefit
  write would have made a genuine Paw PASS fail its reader; corrected in `328b0a64`, recheck ACCEPT). Clean Fast 13/0 (5.06 min);
  package `b0387ef3...` (DLL `c2bf0b15...`, MVID `ccf44f86-b35f-4340-8ad2-0710e7bba844`). Declared batch `cav01-paw-328b0a64`
  (new case, Paw attempt 1). Predicted: a native halfling hired through the builder takes Cavalier 1 of the Paw with one new KMC
  Riding Dog at rank 1 and 2 HD; after the disclosed experience to exactly the level-4 threshold (refused unless the rate is 100)
  three native level-ups take the same dog to rank 4 and 4 HD; a second settlement pass adds nothing; the control is unchanged;
  exactly MountCompanion and MountState on the Paw owner; the campaign saves Auto and Manual. This case does not cover continuing an
  eligible dog obtained from another source, nor refusing an incompatible existing pet.

- **Native Paw case `cavalier-paw-328b0a64-live-1` (batch `cav01-paw-328b0a64`, package `b0387ef3...`): PASS** (55 s in game; 10
  assertions, no error; both readers; the launcher's verdict; ledger entry completed; WhatIf `cavalier-paw-328b0a64-whatif-1` first).
  Run in a gap Gun Chemist opened by stopping its chain at a session boundary.
  - A native halfling hired through the builder (owner `36d8eab6-a00c-481d-b677-b440276f98d4`) took Cavalier 1 with exactly the Order
    of the Paw and one new KMC Riding Dog `ce9772d2-e8ae-49a1-946f-cf1312f21174` (`b7a14f25...`) at rank 1 and 2 HD; the illegal
    continue-the-Riding-Dog choice was offered and refused (no dog yet). The disclosed experience: 0 to exactly 9000, the level-4
    threshold, at a 100 percent rate. Three native level-ups (Cavalier 2 to 4; the level-3 feat by the generic fallback) and three
    native dog level commits took the same dog, not replaced, to rank 4 and 4 HD with Cavalier 4 and the one Paw order; a second
    settlement pass added nothing. Exactly MountCompanion and MountState on the Paw owner; none on the control or the dog.
  - The benefit row: `ShareFavoredEnemyPet` claimed and held at rank 1, and still at rank 4.
  - The campaign saved `Auto_1.zks` (548582) and `Manual_1_KMC_CAV.zks` (572658) in its own root, nothing else. Restoration exact
    (independent readings, profile bytes, settled marker, no lock). Ledger: 149.33 of 240 minutes; one entry is `interrupted` (a
    queued gate stopped by hand 45 s into its run; charged its 166-second estimate, see Accounting).
  - Not covered by this case: continuing an eligible dog obtained from another source (a halfling Paladin's Divine Mount Riding
    Dog), and refusing an existing incompatible pet before commit while other orders stay open.
- The control's feature (attempt 3), identified by identity: in the Paw run the control already held 36 features at its world
  capture (49.3 s, before any Cavalier step), against 35 in attempt 4 (captured at 44.8 s, unchanged to its finish at 48.3 s). The one
  difference is `KMG_ExpandedSummoning_AlignmentMode_Feature` (`3ade320ab096401b9da60c6279701458`, rank 1, no source), registered by
  the separately installed KingmakerGunslinger mod (`blueprints/blueprints.json`: `KMG.Summoning.AlignmentMode.Feature`, "Registered
  in every feature-module state"). It reached the main character tens of seconds after load before any Cavalier step, which makes
  that mod's initialization the likely explanation of attempt 3's 35 to 36 (attempt 3 recorded only the count). Attempt 3's verdict stays FAIL; the
  strict control check is unchanged. A future reviewed change may admit exactly this transition (that guid, rank and source) with
  a regression, or take the baseline after it settles; none is needed for the passed runs.

- Integration rehearsal refreshed (disposable, not pushed): main `0791033a` (0.2.22) with charter `f0b88cc6`, chassis `ac4b11f6` and
  bond `d1e758f4`; only the top of CURRENT.md conflicted (twice), combined keeping every section; rehearsal `a3e3f5c9`: clean Fast
  `TIER FAST PASS=13 FAIL=0` (3.82 min).

- The Paladin case as its own selected scenario `cavalier-isolated-paladin` (`14c409da`; review CHANGES REQUIRED: the shared-claim
  check would have counted the Divine Mount's Intelligence link, which the Cavalier bond does not carry, failing a genuine run; the
  experience record kept only its first grant; native level-ups lost their record on a fault; corrected in `ac422b9b`, recheck ACCEPT).
  Declared batch `cav01-paladin-ac422b9b` (new case, attempt 1). Predicted: two native halfling Paladin 5 owners (A with the Divine
  Mount Riding Dog, B with the Horse), each at rank 5 and 5 HD before any Cavalier step; A's first Cavalier level takes Paw and continues
  the same dog (same master and Divine Mount source, one companion, Paladin 5 + Cavalier 1, rank 6, 6 HD), the stock benefit
  `ShareFavoredEnemyPet` claimed by both bonds and held once, the Intelligence link still the Divine Mount's, a second pass adding
  nothing; B's Paw offered and refused before commit while a complete Sword preview continuing the Horse is filled and then cancelled
  with B, its Horse, rank, benefits and claims unchanged; exactly MountCompanion and MountState on each Paladin; the control unchanged;
  the campaign saved. A refusal of a pinned choice, an incomplete level or a mismatch fails the run with its partial record.

- **Native Paladin case attempt 1, `cavalier-paladin-ac422b9b-live-1` (batch `cav01-paladin-ac422b9b`, package `ad9f04c3...`): FAIL**
  (44 s in game; 10 assertions passed, 1 failed). Every case observation passed: two native halfling Paladin 5 owners, A with the
  Divine Mount Riding Dog (`08bef437...`) and B with the Horse, each at rank 5 and 5 HD; A's first Cavalier level took Paw and continued
  the same dog to Paladin 5 + Cavalier 1, rank 6 and 6 HD, with `ShareFavoredEnemyPet` claimed by both bonds and the Divine Mount
  Intelligence link still the Divine Mount's, and a second pass adding nothing; B's Paw was offered and refused before commit while a
  complete Sword preview continued the Horse, and the cancelled preview left B identical; exactly MountCompanion and MountState on
  each Paladin; experience grants exact at 100 percent. Failed: the final combined assertion, because the control gained
  `KMG_ExpandedSummoning_AlignmentMode_Feature` (`3ade320a...`) between its world capture (38.0 s) and the finish (44.1 s): the
  installed-mod feature observed directly within one run. The display check and the launch were started together by mistake; the
  console was 1920x1080, the game rewrote the two display values, and settlement stopped fail-closed with the lock held. Recovered:
  306 files preserved; the reviewed run-pinned display admission (`a842825c`, review ACCEPT) and the guarded tools: transaction PASS,
  profile recovery PASS; independent readings exact. The FAIL stands.
- Correction `a842825c` / `71a86c7b` / `4511bd78` (review ACCEPT with should-fix items corrected; the last commit only rewords a comment
  for the source validator): exactly that explained control transition admitted (one feature added once, everything else identical)
  in the host and the readers; the display admission pinned to attempt 3, the Paladin run and one pre-declared closeout run; the
  typed writer exercised against a temporary key. Reviewed source `4511bd78`: clean Fast 13/0 (2.84 min); package `1173b0bc...` (DLL
  `296d0d2d...`, MVID `5fb1ae04-568b-4ebc-be37-9749a6112040`); WhatIf `cavalier-paladin-closeout-whatif-2` PASS (ledger 166.1 of 240).
- Declared batch `cav01-paladin-closeout` (the Paladin case, materially changed: the explained control transition admitted and the
  display reset of this one pinned run restored by settlement). Run `cavalier-paladin-closeout-live-2`. Predicted: the same case
  observations as attempt 1, all twelve assertions passing (the control may gain exactly the explained feature), settlement restoring
  the pinned display values and the session values with the settled marker.

- **Native Paladin closeout, `cavalier-paladin-closeout-live-2` (batch `cav01-paladin-closeout`, reviewed source `4511bd78`, package
  `1173b0bc...`): PASS** (46 s in game; 12 assertions, no error; both readers; the launcher's verdict; ledger entry completed). The same
  case observations as attempt 1, on new owners: A's halfling Paladin 5 with its Divine Mount Riding Dog (rank 5, 5 HD) took Paw at its
  first Cavalier level and continued the same dog (same master and Divine Mount source, one companion) to Paladin 5 + Cavalier 1,
  rank 6 and 6 HD; `ShareFavoredEnemyPet` claimed by both bonds and held once, the Intelligence link still the Divine Mount's; a second
  pass added nothing. B's Paladin 5 with the Horse: Paw offered and refused before commit, a complete Sword preview continuing the
  Horse, cancelled with the owner, Horse, rank, source, benefits and claims identical and no Cavalier fact. Four owner controls,
  exactly MountCompanion and MountState on each Paladin. The control gained exactly the explained installed-mod feature again
  (admitted, recorded as `controlExplainedTransition`). The console was 1920x1080 (checked before launch this time); the game
  rewrote the two display values and the launcher's own settlement restored them through the pinned admission (settled marker,
  profile bytes exact); independent readings exact; campaign root `Auto_1.zks` and `Manual_1_KMC_CAV.zks` only. Ledger: 167.55 of 240.

## Acceptance status (2026-12-14, corrected after Pro's review of `bdb940f2`)

Engineering review is not native proof. Offline evidence: the chassis and bond handoffs and the focused gates (`Test-CavalierChassis`
142/0, `Test-CavalierBond` 120/0, `Test-CavalierIsolatedCreate`, components). Native evidence: the guarded lab runs named here, each on
its own source and package (a later candidate's records do not make an earlier binary a native run of it).

- **C01A-1** (one class, d10, 4 ranks, BAB and saves through the native tables, levels 1-20): offline: the full class table (chassis
  gate). Native: the class published privately, offered and used by the native builder for real level 1s (human, `ac9ecd65`; halfling,
  `328b0a64`) and real level-ups 2 to 4 (Paw case, `328b0a64`). Not native: levels 5 to 20, the BAB/save values themselves.
- **C01A-2** (each order grants its own skills once; mutually exclusive orders): offline: all six orders. Native: exactly one order per
  character: Sword with Lore (Religion) observed as a class skill (`ac9ecd65`); Paw chosen by a halfling (`328b0a64`) and by a halfling
  Paladin continuing its dog (`4511bd78`; Paw's order skills not observed); Paw offered to a human and refused before commit (wrong
  race); Paw refused for a halfling Paladin with a Horse while Sword stayed selectable and filled a complete preview (`4511bd78`).
  Not native: the other four orders, the Paw skills, switching a committed order.
- **C01A-3** (registration once, private publication, hidden in ordinary play): offline; native: publication and withdrawal
  (`85a8b6e6`), every builder window withdrawn exactly (attempts 3 and 4, Paw), and the class hidden after the fresh-process cold
  reload (`cavalier-cold-ac9ecd65-live-1`).
- **C01B-1** (one native rank per contributing level, the bond progression, one companion): offline: Paladin 5 and Cavalier ranks in
  both orders and the 20-level split ledger (bond probe). Native: one KMC Horse from the bond at rank 1 and 2 HD (`ac9ecd65`); one KMC
  Riding Dog from the Paw bond advancing with three native Cavalier levels from rank 1 / 2 HD to rank 4 / 4 HD with no second
  increment (`328b0a64`); Paladin 5 + Cavalier 1 = rank 6 and 6 HD on the Paladin's own continued dog, a second pass adding nothing
  (`4511bd78`). Not native: Cavalier 1 then Paladin 5, L20 and the cap (offline: the 20-level split ledger).
- **C01B-2** (Paw ownership): offline: fresh and continuing halflings, refusal for other companions (bond probe). Native: a fresh
  halfling selected Paw and received a new KMC Riding Dog kept through advancement (`328b0a64`); a human refused Paw (wrong race); a
  halfling Paladin's existing Divine Mount Riding Dog continued by Paw at the first Cavalier level (same dog, master and source, one
  companion), and an existing incompatible pet (the Paladin's Horse) refused by Paw before commit with Sword still available
  (`4511bd78`). Not native: the wrong-owner and pet-class controls (offline in the bond probe).
- **C01B-3** (lifecycle, persistence, removal): offline: the bond probe's lifecycle and ownership cases (Paladin-only activation,
  deferred grants, repeat synchronization and withdrawal; older Divine Mount facts without saved claims; all four grant/withdrawal
  orders of a shared benefit; independent, earned and natively granted benefits surviving withdrawal; replacement pets and foreign
  masters; failure and retry; retraining and a modelled reload of the saved claim). Native: the Manual save and the fresh-process
  cold reload of the pair through production persistence, with one claimed benefit (`ShareFavoredEnemyPet`) equal before and after
  (`ac9ecd65`); the shared Divine Mount claim joined by the Cavalier bond with the benefit held once and a Divine-only benefit kept,
  and a cancelled native Cavalier preview leaving a Paladin, its Horse, benefits and claims unchanged (`4511bd78`). Not native
  (explicitly pending, supported by the offline lifecycle and ownership cases above): respec, death and recovery, benched-owner
  removal, withdrawal of an independently held benefit, Cavalier 1 then Paladin 5, the cap, a Paladin save made before the saved-claim
  change loading on this code (the legacy-claim path, modelled offline only: it relies on the native PostLoad running before the
  fact's activation; if reversed, a legacy benefit would be kept, not removed, at a later withdrawal), and the historical clean-save
  control (an older save without KMC references; distinct from the party-control observations made in every create run).

The attempt 3 control count: later runs identify the cross-run feature difference as `KMG_ExpandedSummoning_AlignmentMode_Feature`
(KingmakerGunslinger), present before any Cavalier step in the Paw run, which makes that mod's delayed initialization the likely
explanation; attempt 3 itself recorded only the count, so its added feature cannot now be established directly. Its FAIL and the
strict control check stand.

Accounting (2026-12-14): the owner extended the development deadline by four hours, from 04:38 UTC to 08:38 UTC on 14 December
(the assignment's start and earlier allowances unchanged). The validation cap stays 240 cumulative minutes on
`cavalier-sprint01-20261212`. The one `interrupted` entry (`...20261214T024723623Z:40316:80636c3b`, the queued Fast gate of `55330bef`)
was stopped by hand between its last heartbeat (02:48:09, 45.3 s measured) and 02:50:13; the controller had already reconciled it at
02:50:26 by charging its 166-second estimate (`charged-estimate-over-partial-measurement`), within that evidence bound, so its seconds
are accounted and nothing was changed. Ledger at 04:00 UTC: 153.17 of 240 minutes (86.83 remaining).

## Integration recommendation

Superseded (2026-12-14, 04:50 UTC): the two remaining native cases are observed (`cavalier-paladin-closeout-live-2`); integration
proceeds once the final independent review of the combined changes, receipts and rehearsal recommends it. The earlier hold, kept for
the record: Hold (2026-12-14, 03:10 UTC). Met natively: the first pair created, saved and reloaded (`ac9ecd65`), the halfling Paw hire with
its Riding Dog and real rank 1 to 4 / 2 to 4 HD advancement with no second increment (`328b0a64`), the cold admission repair with
behavioral regressions, builder evidence, observed benefits. Not met before the deadline: continuing an eligible dog obtained from
another source, refusing an existing incompatible pet before commit, adequate positive and negative Paladin/shared-claim
regression evidence for this stack, the per-ID map with the final independent review of the combined changes. The earlier steps
below are kept for the record (the display question resolved itself):
1. Decide the display delta: either restore the console to 1920x1200 before the next launch, or authorize a reviewed admission of
   the exact native display reset for every run (restored to the snapshot), which changes a safety guard.
2. Repeat the create WhatIf on `30039137`, declare a new batch for this changed, reviewed experiment and run create; the control's
   feature names identify attempt 3's drift (a deterministic drift fails at stage 6 again, before the Paw stages).
3. On a create PASS, verify the producer as recorded above and run the cold WhatIf and the live cold reload of its Manual.
4. Then the remaining matrix (order switch and cancel, L20 and the cap, Paladin 5 + Cavalier 1 in both orders, respec, death,
   removal, the clean control) and the integration rehearsal against current main (0.2.22; CURRENT.md's top needs a manual merge).

First executable 02A item, once 01 is integrated (not started): on `codex/kmc-cav-02-challenge` from the recorded main, trace the
native swift-action ability path and its use accounting (resource, activation, cancellation) in the installed assembly, then build
`scripts/Test-CavalierChallenge.ps1` around a C02A-1 table of daily uses 1 + floor((L - 1) / 3) for levels 1 to 20 (7 at L19) and
the no-cost refusals (invalid, hidden or friendly target, insufficient swift, a second active target).
