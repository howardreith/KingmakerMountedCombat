# Cavalier Sprint 02: Challenge and mounted attack identity (02A `challenge` first)

## Launch (2026-12-14, owner authorization)

- Sprint 01 closed: #90, #91 and #92 merged in dependency order with merge commits (ancestry kept); integrated main
  `32c9b20fb45fea21b8b06b2ca190869d1bd55236` (version 0.2.22), verified in a clean checkout (combined Fast 13/0) and equal to the
  reviewed rehearsal apart from the final record fixes. The class stays hidden.
- Contract: the charter's Sprint 02 text (02A then 02B; C02A-1 to C02A-3, C02B). Enrollment check (2026-12-14, after Pro's review):
  the installed controller is `C:\Dev\agent-review` (`agent_review.py`, installed 2026-12-10; its review route is Codex, which is
  off by the owner's decision); no KingmakerMountedCombat project profile exists in `~/.agent-review/projects` (only Flight, Waking
  Rune, Dice Roller and Last Azlanti); `agent_review.py list` shows 11 enrollments, none for this repository or the Cavalier; no
  foreground sprint `kmc-cav-02-challenge` or `kmc-cav-01-foundation` exists (`sprint-status` refuses: no file under
  `C:\ProgramData\agent-review\foreground-sprints`); no `sprints/02-challenge/contracts.json` was found in the checked kit locations
  (`C:\Dev\missions`, `C:\Dev\development-process`, the repository). So Sprint 02 is **unenrolled** and proceeds under the owner's
  named fallback: the charter's C02A/C02B contracts with persistent manual launch, child, review, time and evidence records (this
  file, CURRENT.md, PR #96). The repository's validation-budget scripts (`scripts/WorkflowBudget.ps1`) are not a sprint controller;
  they only meter the validation minutes. Planned sprint id `kmc-cav-02-challenge`.
- Allowance: 12 elapsed development hours from 05:10 UTC on 14 December (to 17:10 UTC) and 90 validation minutes on the separate
  ledger `cavalier-sprint02-20261214` (created at the policy default of 90 minutes by its first tier run). Prior Sprint 02 seconds: none
  (the read-only Sprint 02 event map was Sprint 01 idle time, charged to nothing). Sprint 01's ledger closed at 177.68 of 240 and does
  not fund Sprint 02.
- Branch `codex/kmc-cav-02-challenge` from the integrated main; draft PR to main. 02B (`codex/kmc-cav-02-strike`) starts only from
  02A's reviewed source. Review: Pro primary; independent read-only Claude reviews for coherent changes; Codex review off.

## Native path trace (first slice)

- The engine owns the swift action and the daily use. KMC already builds the matching native shape for the Divine Mount's Celestial
  Smite (`HorseCompanionBlueprintService.DivineMount.cs`): a `BlueprintAbility` with `UnitCommand.CommandType.Swift`, an owned
  `BlueprintAbilityResource`, and a target buff. Challenge follows that shape: the ability spends the swift action and one resource
  use through the engine; refusals happen before activation and spend nothing.
- Swift-command accounting for mounted pairs is in `MountedCombatController.cs` (FreeOrSwift handling); the mark lifetime, attack,
  damage, AC and threat events are listed in the lab note `analysis-cache/cavalier-sprint01-20261212/sprint02-event-map.md`.

## Slice 1: the pure rules (`src/KingmakerMountedCombat/Domain/CavalierChallengeRules.cs`)

- C02A-1: daily uses 1 + floor((L - 1) / 3) for levels 1 to 20 (7 at L19 and L20); every refusal (no use, no swift action, the caster
  itself, a friendly, hidden or unconscious target, a second target while a mark is active) named so it costs nothing.
- C02A-2: +L damage only for the caster's own melee (including an eligible melee attack of opportunity) against its own mark; never
  ranged, area, pet or another attacker; the caster's -2 AC against everyone except its mark while the mark is active.
- C02A-3: Demanding Challenge from level 12 (never 11); the target's -2 AC against an attacker while another source threatens it; an
  attacker is exempt only from its own effect; any number of sources capped at one penalty.
- Focused gate `scripts/Test-CavalierChallenge.ps1` compiles this exact file and checks every table row and refusal: 39/0. Offline
  only; no native behavior is claimed.

## Post-integration harness correction (Pro review, P2) and records

- The diagnostic control contract of the isolated-create scenarios now compares the control's full feature identities (guid, rank,
  source, name) as a multiset and admits only exactly one added instance of `3ade320ab096401b9da60c6279701458|1||
  KMG_ExpandedSummoning_AlignmentMode_Feature` where none was present (shared `CavalierControlContract`; the same rules in the result
  reader); component tests through the real contract and reader cases (wrong guid, rank, source, duplicate, missing identities, an
  accompanying change). Commit `8a974039`; its new validation is charged to this sprint's ledger, nothing transferred from Sprint 01.
- Offline audit of the retained observations against it (`docs/missions/cavalier/control-identity-audit-20261214.json`): create
  `ac9ecd65` and Paw `328b0a64` unchanged; Paladin attempt 1 (`ac422b9b`) and closeout exactly one added explained identity, nothing
  removed or changed; original verdicts kept (attempt 1 FAIL). Limitation: in the Paladin case the last observation is at the finish,
  just after its control-after capture. No new game run was needed. The retained control objects carry no identities, so the current
  reader would refuse those receipts if re-read (by design: missing identities are never a match); their original verdicts stand
  with this audit attached.
- Review of `8a974039` (CHANGES REQUIRED): an extra copy beside a same-blueprint instance of another rank or guid was admitted; the
  reader compared culture-sensitively; identities, names and count were not required to agree. Corrected: no prior instance of the
  explained blueprint by guid or name, exactly one after; every reader comparison ordinal; each side's identities, names (as a
  multiset) and count must agree, and the identity list must be an array of four-part strings. New component and reader cases.
- CURRENT.md: the two leftover diff3 ancestor markers removed and a current Cavalier status added; the pure-test captions now state
  refusal selection and penalty calculation only (no budget, threat or source identity is observed by those 39 checks).

## Slice 2: the Challenge service core (`src/KingmakerMountedCombat/Domain/CavalierChallengeLedger.cs`, `b972d7d0`)

- Marks keyed to the individual caster (one active target per caster); several casters on one target independently; a replacement or
  duplicate refused with the original mark unchanged; closing removes only that caster's state; close by target (unconsciousness,
  death, invalidation: each caster's mark reported separately) and at combat end; a narrow `Closed(caster, target, reason)` hook for
  later orders' close reasons and kill attribution.
- Damage and caster AC through the ledger (the caster's own melee on its own mark; -2 AC against everyone but its mark).
- Demanding Challenge from an explicit source set: the casters marking the target, level at least 12, actually threatening it (level
  and threat supplied by the adapter), excluding the attacker (exempt only from its own effect), capped at one penalty. The gate
  distinguishes: A threatens and B not (A exempt; B, A's pet and a third attacker penalized); both threaten (each penalized by the
  other; a third attacker -2 only); a source leaving threat (its contribution ends, the other's stays); level 11 none, level 12 yes.
- Focused gate 55/0 (the rules and this core compiled from the exact files; identities, levels and threat are supplied inputs, not
  game observations).

- Review of `b972d7d0`: CHANGES REQUIRED (close loops unsafe with re-entrant or throwing handlers; pre-cast check mixed with recording;
  no rehydration; no kill-attribution seam; a misleading refusal for missing identities; tests too weak). Corrected in `82f69909`:
  `Evaluate` (pre-cast, records nothing), `Commit` (after the engine's spend), `Restore` (from the persistent native mark, no spend),
  remove-then-raise with exception-safe handlers, `ReportDeath(target, killer)` read before closing, `InvalidIdentity`, documented
  attacker and threat conventions; gate 61/0; recheck ACCEPT. Carried to the adapters: report swallowed handler faults
  structurally; decide whether a kill on an unconscious former mark is attributed (a hit that drops the target closes its marks
  first); a `Commit` refusal after the engine's spend is logged as an anomaly and never refunded.

- Freeze `82f69909`: clean combined Fast with the affected Cavalier gates (challenge, chassis, bond, isolated create, profile
  protection) `TIER FAST PASS=8 FAIL=0` (1.8 min). Ledger `cavalier-sprint02-20261214`: 3.02 of 90 minutes (two entries).

## Slice 3: the native Challenge adapters (`6ca52a8c`, review fixes `ad04f4f1`, recheck ACCEPT)

Engine contracts traced read-only in the installed 2.1.7b assembly and confirmed by the independent review:
- Resource: `BlueprintAbilityResource.GetMaxAmount`'s `IncreasedByLevelStartPlusDivStep` branch over `ClassDiv` = the Cavalier class
  alone (`OtherClassesModifier` 0, so only Cavalier levels count: multiclass-correct), `BaseValue` 1, `StartingLevel` 4,
  `StartingIncrease` 1, `LevelStep` 3, `PerStepIncrease` 1, unclamped: 1 + floor((L - 1) / 3), 7 at 19. `AddAbilityResources`
  (RestoreAmount) on the level 1 feature; a load turns facts on without activating them, so a load never refills a use.
- Ability: swift (`UnitCommand.CommandType.Swift`), extraordinary, enemies only, `AbilityResourceLogic` spending exactly one use (no
  custom or increasing cost). `UnitUseAbility.OnAction` checks `CanTarget` before the single `Spend`, so a target the
  `IAbilityTargetChecker` refuses (not hostile, not conscious, the caster, or while the caster's own mark is live) spends nothing;
  delivery runs after the spend and either starts the mark or reports an anomaly ("its cost stands": never a refund).
- Mark: a `BlueprintBuff` with `Stacking = Stack` carrying the caster's context (one per source). Its component mirrors it into the
  ledger and ends the mark's state at once on the target's unconsciousness or death, at party combat end and on load (the buff
  leaves by the native deferred removal, as `RemoveBuffIfPartyNotInCombat`). Paired persistence can permit combat saves. PostLoad invalidates the mark and schedules removal.
- Effects (on the caster's feature): `RuleAttackWithWeapon` + temporary `AdditionalDamage` (as Celestial Smite) of the Cavalier
  level on the caster's own melee attacks (attacks of opportunity included; a pet or mount is its own initiator) against its live
  mark; `ITargetRulebookHandler<RuleCalculateAC>` + native `AddBonus(-2)` against every attacker but the mark.
- Lifetime: the caster losing Challenge (respec, removal; not a feature reapply) ends only its own mark. The ledger mirror empties
  with each game session (each load replaces the Player state) and at the mod's teardown.
- Binding: the four reserved Challenge identities are now active; the level 1 Challenge row binds the feature, later rows are
  resource increases (never a second binding); graph self-validation (`ChallengeShape`) pins the shape.
- Offline results at `ad04f4f1`: focused gate 64/0, chassis probe 150/0 (the built blueprints, the formula read back from the built
  resource at every level, shape refusals), bond 120/0, components 1666/0, isolated create 241/0 (incl. the reader's Challenge
  observation fixtures). Structure only: no swift spend, damage, AC or lifetime has been observed in the game.
- Not wired natively yet: kill attribution (`ReportDeath` is a seam only), Demanding Challenge (level 12; the core derivation is
  tested), order modifiers. Not traced: where the swift cooldown is consumed (shared with Celestial Smite). A cast that fails after
  acting spends its use natively.
- Native evidence path: the isolated create run (Cavalier 1) now records the Challenge grant as the game reports it (feature once,
  ability once, the resource's native maximum and amount, no mark), checked strictly by the game-result reader. The swift-action,
  damage and AC cases need a combat fixture this machine does not have (no KMC combat fixture on DATA).

## Native run 1: `cav02-create-ad04f4f1-1` (FAIL, restored)

- Candidate: reviewed `ad04f4f1` (gate in the run worktree `TIER FAST PASS=8 FAIL=0`), disposable worktree `kmc-cav-02-run-ad04f4f1`
  on alias `codex/mounted-combat-cavalier-challenge-ad04f4f1`. Package `KingmakerMountedCombat-0.2.22-cavalier-challenge-diagnostic.zip`
  SHA-256 `a9b88bf11eba6091087fcb0876ceba7779f1a8a35efcce5d36f518e48f45b984`, DLL `f246da97025342640b1958ef9f68cbc1319fe474eaf554331d631b12f4164bf0`,
  MVID `5830e795-a8c5-4300-bdcf-0a1107da98b5`. WhatIf purity PASS, then one live launch (attempt 1 of at most 2) at 15:37:53 UTC,
  after Gun Chemist released the lane. Scenario `cavalier-isolated-create` (Cavalier 1, Order of the Sword, Horse), unchanged twelve
  assertions plus the new Challenge observation.
- Game result FAIL at stage 6: 5 assertions passed, 1 failed: "The Horse or its native progression did not settle." The builder
  committed the Cavalier 1 level and the publication was withdrawn exactly, but the Horse was never spawned (`addPet=True;pet=<null>`)
  within the 20 s settlement window. The Challenge observation stage was not reached, so **no Challenge fact was observed natively**.
  The installed Mods digest (`d3ba94b1...`) equals the Sprint 01 PASS run `ac9ecd65`'s, so the product (the Challenge L1 grant) is
  the only declared difference and is the suspect: a fault swallowed by the engine during the L1 fact activation would not reach
  `output_log` (it goes to UberDebug). No product exception was logged; the installed Dice Roller mod logged a rejected
  character-creation context and a NullReferenceException in the same builder operation (also unattributed). Game log preserved:
  `analysis-cache/cavalier-sprint02-20261214/preserved/output_log-cav02-create-ad04f4f1-1.txt` (SHA-256 `2b55c11c...`).
- Restoration: the launcher's settlement stopped fail-closed ("PlayerPrefs delta is outside the observed native startup changes")
  with the lock held: the console display was 1280x720 (no remote session attached; the profile holds 1920x1200) and the game wrote
  `Screenmanager Resolution Height` 1200 -> 1080 (DWord) and `ScreenResolution` `MAA=` -> `OAA=` (plus the two session values),
  exactly the Sprint 01 display reset. **My error:** I relied on the WhatIf qualification and did not run the explicit display
  check before launch that Sprint 01 recorded as a lesson. Recovered by the reviewed Sprint 01 route:
  - 306 files preserved (`preserved/original-cav02-create-ad04f4f1-1.sha256`); read-only preflight: Mods and saves exact, profile
    tree unchanged, Params differ only in `LastUpdateCheck`, the PlayerPrefs delta exactly those four entries.
  - Recovery commit `12ab8bec` (branch `codex/kmc-cav-02-recovery-ad04f4f1`, pushed, not for merge): this one run id added to the
    run-pinned display admission (same keys, kinds and exact values; `cav02-create-ad04f4f1-2` still refused), under the owner's
    2026-12-14 Cavalier-only run-bound admission. Tests: focused profile protection 48/0, recovery entry 5/0, profile protection
    130/0 with a temporary LF copy of the recovery tool (its CRLF text-pattern failure reproduces identically on the unpatched
    `ad04f4f1`, as recorded in Sprint 01). Independent review ACCEPT.
  - `Recover-KingmakerRuntimeTransaction` WhatIf purity PASS, then PASS (Mods `d3ba94b1...`, saves `6a8a8ad1...`, lock released);
    `Recover-KmcPersistenceProfile -AfterTransactionRecovery` WhatIf PASS, then PASS. Independent re-reading: no game, no lock,
    Mods and saves equal to the pre-run digests, Params `d5985a92...`, PlayerPrefs identical to the run's snapshot, empty profile
    delta, no authorization file. Gun Chemist informed (blocked, then restored).
- The FAIL stands. No second attempt was made: with the console at 1280x720 every launch writes the same display values, and the
  recovery pin admits only attempt 1. Ledger `cavalier-sprint02-20261214` after the run: 10.6 of 90 minutes (6 entries; the launch
  entry is recorded failed).

## Continuation on 14 December 2026

The original 05:10 to 17:10 UTC window expired. The owner resumed Sprint 02 at 19:00:55 UTC on 14 December
with a fixed deadline of 19:00 UTC on 15 December (14:00 Eastern). Both children share the same window and ledger.
The [continuation handoff](SPRINT-02-CODEX-HANDOFF.md) records the scope, lane coordination and acceptance cases.

At 20:04:43 UTC the repository's exclusive budget lock protected the change from 90 to 240 minutes. The six original
entries sum to 645 charged seconds (10.75 minutes, including the failed run), leaving 229.25 minutes. The record's
entries, step history, creation time, block ceiling and identity matched the preserved original after the edit.
The original ledger is at `analysis-cache/cavalier-sprint02-20261214/preserved/budget-before-allowance-adjustment-to-240.json`
in the lab, SHA-256 `953de80c3ce522b177cf72eae3b7233a2b1493534ebe53ae4356c7aa900ef36f`.

The failed run's preserved output identifies Dice Roller's null reference in
`CharacterBuildController.SetupUI` during its skills-page refresh, after the builder committed and publication was
withdrawn. Its next refresh succeeded. This identifies the failing UI call. The Horse source's native activation,
its spawn reference and the owner link require separate observations. The combat fixture will be built in the
authorized isolated campaign after the Horse and Challenge are demonstrated on a real first-level hire.

### L1 instrumentation and Challenge lifetime

Source `d51cd874` adds bounded samples at Horse activation, turn-on, the native pet update and the two native Challenge
grant components. Each records entry and return by owner role. The create result also collects UberDebug exceptions,
the owner's pet ID, the component's spawned pet and their master links. The previous success and failure chose the
same eleven builder options. Both retained engine tails show the same two asset-bundle errors.

The lifetime edit uses the 2.1.7b `UnitHelper.AddBuff` overload at token `06001F3A` with a null nullable duration.
The native mark component registers its own buff instance. A delayed deactivation can close only that instance.
On successful disable or unload the owner stops new marks and removes the class's native mark buffs before clearing
the mirror. Re-enable opens the service without recreating a mark. Target checks now include native player visibility
and the in-game target's life and identity. The delivery path reports a failure and leaves spending to Kingmaker.

For `UnitUseAbility.OnAction` (`06002737`), the normal path checks `CanTarget` at IL 0068, triggers `RuleCastSpell`
at 01CB and calls `AbilityData.Spend` at 01F7 after the UMD-failure check. The separate 0101 spend belongs to a
different branch. The ordering of an actual Challenge delivery, resource decrement and swift debit needs the combat
fixture. Neither the installed method trace nor the pure refusal tests establishes the resulting budgets.

### Foundation candidate and display gate

Foundation candidate `37b2e2958f4bfa3ddc4e2a2bdf96e66fa5d2fe29` passed the combined offline Fast gate,
11 steps in 3.38 minutes. Selections covered Challenge, chassis, bond, display, publication profile protection,
profile recovery entry, isolated creation and paired activation contracts. The display test passed 26 checks on a
temporary registry key and profile. This candidate is suitable for independent inspection ahead of the L1 investigation.
The receipt for the console preference change requires the launcher's separately verified Kingmaker process ID and
matching start-receipt digest. The excluded run IDs and historical recovery rules retain their own admission requirements.

The prior attempt on `5dad66f1` stopped at the original-width check. Windows PowerShell 5.1 wrapped the parsed
registry rows in a second array. Reading the parsed array directly fixed the lookup while preserving exact DWord
and Binary comparisons. Both logs are retained in `analysis-cache/cavalier-sprint02-20261214`, named
`fast-5dad66f1-1.log` and `fast-37b2e295-1.log`. Ledger after the successful gate was 15.40/240 minutes.
The Gun Chemist E6 release was recorded at 19:05:13 UTC. Waking Rune retains lane priority.

### Demanding Challenge source

The L12 grant uses the reserved `DemandingChallenge.Feature` identity. Each incoming AC event elects one qualifying
mark instance from the target's buff collection. The source must still own the mark, hold the level-12 feature, be
able to attack, and satisfy the current native `UnitEngagementExtension.IsEngage` check for that target. The installed
method reads CanAct, the current threat hand, reach and concealment. The attacking source is excluded from its own
effect. The modifier lives on the individual AC rule.

For a direct death, the mark observes native damage and carries its attacker and attack-roll reference to the death
hook while the target's last damage and resulting HP still match. Scripted death has no inferred attacker.
Unconsciousness closes the mark immediately. A later death after that closure carries no Challenge credit.
The independent verdict and isolated native checks remain pending.

### Native action boundary and follow-up gates

The installed 2.1.7b `UnitActionController.TickCommand` (0600911E) reads IsActed at 00AE and 00BC
around Tick at 00B4 and calls UpdateCooldowns at 00C5. The controller's UpdateCooldowns (06009120)
can dispatch to UnitEntityData.UpdateCooldowns (0600838F) at 001B. The respective swift setters are
at 00B6 and 0083. Trace these branches, the normal ability resource Spend and the result of delivery in the
isolated combat fixture to establish the expenditure for a real use.

At `3bec3b66`, the combined Fast gate passed 11/11 in 2.44 minutes, including 67 Challenge core checks,
16 built graph and callback checks and 1,666 components. The detached callback probe substitutes the
engine session, entity list and deferred removal queue. The earlier exact candidates' failures remain in
`fast-28d8cd02-1.log` (two stale component expectations) and `fast-7881ef6d-1.log` (Unity singleton initialization).
An additional invalidation change closes marks on area unload or either actor leaving the game, preserves
their caster ID during detachment and queues a given buff once.

The diagnostic ZIP for foundation `37b2e295` is
`artifacts/KingmakerMountedCombat-0.2.22-cav02-foundation-37b2e295-diagnostic.zip`, SHA-256
`bc5151a3f0d27015041c82f9977e04592334fdf42b9c4839b150b28f3b2876d1`, DLL
`0cc6e722645899cb61c1c5a1365977922a07fef395666eb6263cf4fac6d54546`.
Its first WhatIf refused the display before staging. In Windows PowerShell 5.1 on active local console
session 2, EnumDisplaySettingsW reported 1920x1080 and Screen.Bounds reported 1280x720. The launcher's
original physical-mode expectation conflated those measurements. The new candidate binds both values plus
the non-remote session to the named run, package and transaction. Evidence is in
`package-37b2e295.log` and `whatif-foundation-37b2e295-1.log`. Ledger at this refusal was 19.15/240 minutes.

For a target no longer accepted by AbilityData.CanTarget, UnitUseAbility.OnAction returns ResultType.Fail
at 007D/007E. UnitCommand.Tick sets IsActed unconditionally after OnAction at 0181. During a real cast,
rejection at OnAction alone can therefore occur too late to prevent the native swift debit. The new adapter
uses the earlier native UnitUseAbility.ShouldBeInterrupted getter (0600271C). The controller reads it at
0012 of TickCommand and takes its existing Interrupt branch at 0056. Only the current graph's exact Challenge
ability adds a refusal. The target checker, native cast availability and native command cooldown decide the
answer. The control getter and all native spending still run through their ordinary game paths.

### Independent review checkpoint, 14 December, 21:02 UTC

| Scope | Source and evidence | Result |
| --- | --- | --- |
| Foundation candidate | `0dd0aeef1c36f1365c45e8652aad9ab119386076`, `fast-0dd0aeef-1.log` | Combined Fast 11/11 in 2.39 minutes, display 28/28 and Challenge adapters 17/17 |
| Guarded package | `artifacts/KingmakerMountedCombat-0.2.22-cav02-foundation-0dd0aeef-diagnostic.zip`, `package-0dd0aeef.log` | Package PASS in 0.99 minutes. ZIP SHA-256 `a97b7d024f65d8c002f3775b5b877cf8bea0db904d0ab95c6c2ffa50bf6a2ddd`. DLL SHA-256 `f17b756b4acc1693ba3724d1fd2de0155ce9d3ecf8e0b1d52a08238d02abea0f` |
| Foundation dry run | `cav02-foundation-horse-01`, `cavalier-isolated-create`, `whatif-foundation-0dd0aeef-1.log` | Full runtime WhatIf purity PASS on the console. Display plan `817ff29cb22903c498ac106a5ee3806c28aecb3d87eff8925a8c1ad955078433`. Zero input saves. Live attempts on this selection 0 |
| Later pre-action change | `e1f6c6ce891b98001f3115ed784726631f619ec1`, `fast-e1f6c6ce-1.log` | Combined Fast 11/11 in 2.39 minutes. Components 1666/1666, Challenge core 67/67, compiled adapters 19/19, chassis 152/152, bond 120/120, display 28/28, profile 46/46, recovery entry 5/5, isolated create 241/241, paired activation gate PASS |

All log names in this checkpoint are relative to `C:/Dev/KingmakerMountedCombatLab/analysis-cache/cavalier-sprint02-20261214`.
The foundation freeze precedes the pre-action change and is reserved for diagnosing L1 creation. The later source
requires its own qualification before combat use. Independent review is outstanding for both.
Automatic approval review declined sending the private diffs to the external Claude CLI. Owner authorization to send
those diffs, or an independent Pro verdict on the two source scopes, is pending. No private source was sent to Claude.

The previous live FAIL remains the only Sprint 02 native result. C02A-1 awaits real cost, all refusals, rest and
respec. C02A-2 awaits mounted and unmounted damage, AC and cleanup. C02A-3 awaits native L11/L12, two-source threat,
kill attribution, invalidation and spent-use cold reload. The disposable combat fixture follows the proven L1
foundation. Child 02B and the combined milestone remain pending. No game was launched during this continuation.
At checkpoint, ledger `cavalier-sprint02-20261214` has 15 entries, 25.17/240 minutes spent, 214.83 remaining,
and no running or unreconciled entry. Deadline remains 19:00 UTC on 15 December.

### Pro review and native foundation, 14 December

Pro accepted `0dd0aeef1c36f1365c45e8652aad9ab119386076` for the bounded Horse diagnostic. On
`e1f6c6ce891b98001f3115ed784726631f619ec1` Pro found an evidence gap in the command guard (R1, P2).
The two original cases never reached a legal cast. Final 02A acceptance is open. Checkpoint
`7eb51e34caca7d052c77efecbab3181bf77e7344` includes records and validation routing. Pro inspected source
through GitHub. Windows verification and raw game evidence are local engineering observations.

The declared first attempt `cav02-foundation-horse-01` passed at the accepted source and previously pinned package.
The hire committed as a level-1 human Cavalier with one native Horse, one Challenge feature, one ability,
one current use out of one, and zero open marks (12/12 assertions). The live AddPet return records owner
`725383ea-4bcd-414c-919c-c1a816494daa`, pet `3b5b7a7a-3ce0-4c55-86a6-f07260fd760a` and reciprocal master identity.
UberDebug recorded a KeyNotFoundException in OvertipManager.HandleFactionChanged during SetMaster notification.
The pet and link were intact after that callback. The failure on `ad04f4f1` remains preserved and unexplained.

The immutable Manual SHA-256 is `eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba`
(573,828 bytes), in campaign `e736da73-a287-4593-bf7e-1d651bb89bf3`. Two native writes, zero loads. Both
the producer and tip readers passed; standalone producer verification checked the actual Auto and Manual, their
individual hashes, sizes, link counts, the completed budget entry, and cold admission. Logs:
`live-foundation-0dd0aeef-1.log` and `verify-foundation-0dd0aeef-1.log` in the Sprint 02 analysis cache.
Settlement verified the actual current Mods, profile and save protection. Kingmaker exited, the lock was released
and the shared lane was returned. Ledger 27.67/240 minutes after the diagnostic.

R2 was nonblocking on the frozen diagnostic. The follow-up constructs the trace from retained buffers first and
records an error from its optional final snapshot alongside them. R1 adds a legal exact-command control and
single-input invalidations through the compiled interruption postfix. Guard admission and real native expenditure
have separate evidence requirements. The combat fixture and native observations remain outstanding.

### First disposable combat selection

The follow-up at `8069da37fd77ee11eb65cec39d2f9d4b232f8f02` passed Fast 7/7 in 1.46 minutes with 29 compiled
adapter checks. The superseded development gate at `067e773b` failed on the detached command type setter.
Both logs remain in the Sprint 02 cache. Independent follow-up review is pending.

The first combat selection is `cavalier-challenge-fixture`. The two declared attempt IDs are
`cav02-challenge-fixture-01` and `cav02-challenge-fixture-02`. It accepts the verified foundation Manual only
and takes its own ordinary copy. It has one native main-menu load and zero writes. Its admission rechecks the
live lock, process, request, candidate, save authority, root owner, campaign and reciprocal party actors.
The ordinary isolated cold scenario retains its identical producer/candidate requirement.

The driver takes the owner through the native L2–L5 builder at disclosed XP thresholds and settles native Horse
levels. It admits one run-owned stock foe with no XP, loot or temporary durability. For the on-foot real-time use,
it records the exact command act, the rider's SwiftAction setter within that command's native cooldown update,
and its ability's exact resource collection Spend. Both readers require the actual use and mark, intact control,
zero residual target/group/faction/leases and unchanged reward inventory. A compiled gate or reader test does
not demonstrate the live command. Freeze, review and full launcher WhatIf precede any live selection.

The native L5/AC/attack matrix, L11/L12 overlap, lifecycle, rest/respec and spent-use checkpoint/cold reload
remain open. Advance to 02B only after completed and independently accepted 02A.

The first freeze `81db0f709055616dcf42fdcf4573db7ef36df009` passed Fast 13/13, including 41 fixture-reader
checks and 1,666 components. The gate log is `fast-81db0f70-4.log`; earlier gate starts preserve a busy reservation,
missing loader references and missing local game paths. Diagnostic ZIP SHA-256
`faeb53c7541ad23f88dcf6bd08f886a66fcc2cbf016efdd6f0b006019308bc52`, DLL
`60390b2244700404a0dd94345c87ad6dc4eca88e29460f798beeb0ec0e9a4cb0`. Its WhatIf stopped on an active
Gunslinger compatibility game. Zero live attempts.

**Superseded before live use.** Source inspection found that the new post-load guard called the pristine cold
plan predicate, which requires zero admitted loads. Its next condition required one. The replacement retains the
pristine predicate at binding and uses a distinct post-load predicate for combat. The component regression drives
the real authority through its one admitted native request and tests both states and wrong identities.

### On-foot Challenge rules driver

The separate `cavalier-challenge-rules` selection declares `cav02-challenge-rules-01` and
`cav02-challenge-rules-02` from the same immutable L1 source. The first fixture still admits one opponent
without temporary durability. The rules selection admits its marked foe and a separate bystander with
bounded temporary HP for repeat attacks. Both must settle.

At L5 the rules driver uses native rest if the advance left a partially spent daily pool. It records self,
friendly, late-hidden, canceled, duplicate and replacement commands, including the state of the target
checker and each exact command's native act, swift and resource boundaries. The duplicate and replacement
have one remaining use and a ready swift. The weapon controls cover the marked target, bystander, Horse,
ordinary attacker and a legally equipped ranged weapon. The eligible opportunity uses the native simulation
check and the committing overload, and requires the actor's real reaction count to drop by one.
Incoming rolls measure the Challenge feature's own AC contributions against the mark and bystander.
The real rest API runs only after combat exits and the spent pool and mark cleanup have been observed.
The full main-character comparison reuses the established feature-identity contract.

The synthetic rules and fixture reader passed 61 checks with `scripts/Test-CavalierChallengeFixture.ps1`.
Fourteen PowerShell files parsed. At 22:29 UTC the shared Gunslinger loader-compat game was running with
its reservation present. The strict Windows compile and Fast gate for this driver are pending. The correction
to the first selection is frozen separately at `ed42327e2f8d723dd7fe1d25e7216928eb698d7e`.
The live ledger reported 36.90 of 240 minutes across 24 entries, all settled. Both combat selections
have zero native attempts. Lethal attribution, higher-level overlap, mounted controls and spent cold reload
still require dedicated observations.

### Spent-use Manual and fresh-process reload

`cavalier-challenge-spent` takes an ordinary copy of the frozen foundation Manual. At L5 it obtains the full daily
pool through the native rest API if needed and uses the real Challenge command once. Before reserving a new
Manual, the driver requires a spent pool of 1/2, no mark, native combat exit, the restored party AI and a clean
target teardown. The verified source stays read-only. Only the checkpoint selection can reserve the native
second Manual slot, then admit one write. Its raw record binds the native requested and written descriptors,
callback, save counts, resource, owner, pet and archive digest. The terminal inventory checks both leaves.

`cavalier-challenge-reload` uses a separate read-only process and one ordinary copy of the verified spent Manual.
Admission checks the producer's completed launch entry, raw result and both original archives. The consumer
must use the same candidate. The fresh game must observe the same L5 owner and Horse, the same ordinary
control under the existing full-identity policy, a daily pool of 1/2, zero native marks, zero ledger entries and
no writes. Both selections declare only the `-01` and `-02` run IDs. The original isolated-cold scenario still
uses its single read-only foundation-style Manual.

The focused reader command `scripts/Test-CavalierChallengeFixture.ps1` passed 88 synthetic cases and
14 changed PowerShell files parsed. A component regression uses the actual save authority and exercises early
write, wrong slot, duplicate load, direct storage, source mutation, output deletion and duplicate write refusals.
Its Windows compile, native spending, checkpoint serialization, and fresh-process restoration remain unverified.
No game launch or live save was attempted for these selections.

### Native life and attribution driver

`cavalier-challenge-life` is the fifth selection in the L5 combat batch, alongside fixture, rules, spent and reload.
It redeclares the immutable foundation input and permits two fresh attempts, `cav02-challenge-life-01` and
`cav02-challenge-life-02`. Neither opponent receives temporary HP, loot or XP. The first is marked, brought to
one positive HP by a labelled native direct-damage rule, then attacked by the rider through at most five real
single weapon commands. The killing damage, kill callback and exact committed attack roll must agree. The
native resurrection API restores the same target for an ordinary, unmarked weapon attack.

The second opponent uses a counted native dying-condition flag on that disposable entity. Its pre-existing
count is restored in a finally block. The native life controller chooses the transitions. The driver requires
an unconscious-target refusal, native healing, a second paid Challenge, mark closure on unconsciousness and
subsequent death with no second kill attribution. An otherwise valid command at zero uses must preserve the
swift action. The raw reader checks both close reasons, cost boundaries, modifiers and actor identities.

The expanded reader passed 107 synthetic cases. An initial synthetic direct-death sample encoded negative
HP as a string. Typing the fixture parameter as an integer corrected the sample. The Windows compile, live
transitions and attribution remain pending. The separate save/reload driver is frozen at
`6b91c23be086c340d54f89e96fb8ef55d9149fc3`. At 22:57 UTC the Gunslinger compatibility reservation
was active again. No L5 game has launched.

### Demanding Challenge at the level boundary

The next batch starts with `cavalier-demanding-eleven` and `cavalier-demanding-twelve`. Each takes its own
verified L1 input and records every native level, XP threshold, daily maximum and actual Demanding fact.
Both builds have four daily uses. The L11 and L12 selections require different raw AC results from the same
sequence of eight real weapon commands. The rider attacks its own mark, then an ordinary character and its
Horse attack. A native move takes the rider out of reach. A subsequent melee command re-engages it. Finally
a bounded native damage rule incapacitates the run-owned rider and a healing rule restores it.

The observer binds the actual AC event to the enclosing attack roll and command. It samples the source's
mark, level, feature, native capability, consciousness, hostility, engagement and distance during that event.
The mark buff and caster must own the -2 on qualifying L12 attacks. The L11 rolls and the distant or
incapacitated source controls must have zero such modifiers. This sequence declares the existing repeated-
attack temporary HP lease on its one disposable foe. The separate death selection still has no HP lease.

The two positive synthetic traces and their mutations brought the reader to 131 passing checks. Thirteen
changed PowerShell files parsed. No native threshold observation or Windows gate is recorded for this source.
The two-caster overlap remains a separate acceptance case.

### Two sources, separate marks and native retraining

The third selection in the Demanding batch is `cavalier-demanding-overlap`, with two declared run IDs,
`cav02-demanding-overlap-01` and `cav02-demanding-overlap-02`. It uses the foundation Manual and performs
one native load. The guarded launcher issues the existing private-publication authorization for the second
L1 hire. Its receipt requires the original class-array contents and native auto-level setting after the builder.
Each Cavalier has a distinct, reciprocal Horse and eleven observed native level gains.

Both L12 riders pay independently to mark the first foe. The ten weapon controls sample both casters during
the attack's incoming AC event. They cover B at range, both casters engaged and removal of A's exact buff.
A then spends another use on a different target while B's original buff remains. B restores its original
weapon. The fixture requires the two spent pools and zero active marks before leaving combat custody.

The terminal respec uses the existing guarded native trainer selector and observer. Its callback applies the
stock party rest, native starting gold, scroll refund and quoted respec cost. The reader requires a single
entry, preview, payment/finish and rebind, the observed rest and funds, a pure Fighter 12 and removal of B's
Horse and Cavalier grants. A then takes Fighter 1. Its character level is 13, its Cavalier level stays 12
and its Challenge maximum stays four. The ordinary main character is compared through the existing full
feature-identity reader.

The combined fixture reader passed 157 synthetic checks under Windows PowerShell. Fourteen modified
PowerShell files parsed and the diff check passed. No build or launch is claimed for the two-caster source.
The Gunslinger loader-compat reservation was active at 23:24 UTC on 14 December. The Horse foundation
remains the only new native pass. Mounted Challenge, area damage and hostile undead/construct admission
remain open in addition to the native qualification and independent review of the above selections.

### Mounted Challenge at level five

The fourth selection in the second batch is `cavalier-challenge-mounted`. The two declared attempts are
`cav02-challenge-mounted-01` and `cav02-challenge-mounted-02`. The driver levels the verified foundation
pair to Cavalier 5, selects the rider and uses the existing native Mount and Challenge ability clicks. The
delivery receipt binds its one native swift and one resource debit to the rider's queued ability command.

Five weapon controls cover rider versus mark, Horse versus mark, rider versus bystander and each enemy
versus the rider. The outgoing controls use ordinary hostile clicks and the resulting paired command for
the selected actor. The reader requires the same pair ID and generation at mount, cast, delivery, each roll
and dismount. It checks the typed +5 and -2 or their absence, the native Stop boundaries and restoration
of the original selected units. The on-foot rules selection separately exercises an eligible melee AoO.

The combined Windows PowerShell reader passed 174 synthetic checks and thirteen changed PowerShell files
parsed. The mounted selection has no native attempts or Windows build result. The first L5 freeze remains
`ed42327e` for the preliminary attempt, subject to its own qualification and review.

### Stock creature types, secondary area damage and the final daily maximum

The fifth entry in the second batch is `cavalier-challenge-types`, with two declared attempts ending in
`-01` and `-02`. Installed Kingmaker 2.1.7b asset metadata identifies the unarmed skeleton
`63276a7a516ffbf4abc8b94d0874200a` and CR4 scarecrow `19a8d635157d1814fb55fe270e1b5ccc`. Both have
native natural primary weapons. The fixture retains the stock target service's no-loot, no-XP, AI, group,
weapon and teardown checks and gives these combatants zero temporary HP. The reader requires the actual
Undead or Construct class and type fact, the weapon and reciprocal hostility for each target.

The rider's first paid Challenge marks the skeleton. The stock Alchemist's Fire item
`fd56596e273d1ff49a8c29cc9802ae6e` supplies an ability with a five-foot area around the addressed
scarecrow. The reader connects one unit of item expenditure to the cast and requires one point of real
splash damage to the marked skeleton. It checks the native item and execution context, secondary victim,
HP change, absence of a weapon attack and zero Challenge modifiers. The exact disposable item and original
quick slots must settle. The two-creature encounter is scoped to an area clear of all other units.

Native removal of the first buff must close it as invalidated. The second daily use then marks the construct.
The fixture releases its two run-owned enemy memory entries per opponent and moves only those disposable
units to the stock neutral faction. The game must end combat while the marked construct is present and
conscious. The reader requires the combat-end close reason and an empty daily pool. After cleanup it tracks
each native level and XP threshold from 6 through 19, the level-12 Demanding fact and the seven-use maximum.

The combined reader passed 195 synthetic checks. Thirteen changed PowerShell files parsed, and Roslyn
parsed all twenty C# files changed since `8069da37` under C# 7.3 syntax rules. The next combined gate
includes the existing casting-item observer regression. Windows compilation, independent review and
native receipts for both combat batches are pending. The external loader-compat game and lock were present
again at 23:42 UTC. No combat selection has consumed a live attempt.

### Mounted-control settlement and terminal Horse progression

The shared final reader required zero native mounted casts for every isolated scenario. The new mounted
selection issues exactly two. It now records the service counters before and after each click, and the
activation ledger's ordered requests and accepted deliveries. The reader binds each to the rider, target,
ability, frame and native sequence. It compares the last receipt with the final process totals. Other
isolated selections still require zero casts. Unmounting waits for the command shells, process bindings,
paired context and control facts to settle, then restores the original selection.

The Horse starts at 2 HD. At Cavalier 19, its rank entitles it to 15 HD. The old cumulative ten-commit
limit could stop manual progression at 12 HD. Each pet commit now requires native eligibility at the
source's current XP and rank, and must advance exactly one level. The terminal reader checks the same
Horse and master, one owned pet, rank 19, class level and HD 15, and no pending level. Weapon observers
retain bounded getter exceptions with their rule, actor, target and frame. An observer fault fails the fixture.

Windows PowerShell ran `scripts/Test-CavalierChallengeFixture.ps1` with **213 passing synthetic checks**.
Sixteen changed PowerShell scripts and twenty C# sources parsed against the `8069da37` comparison.
The two frozen preliminary builds are unchanged. Both combat batches still need qualification, Pro
review and native evidence. The external loader-compat lock was present during these checks.

The driver source is `6791c546901e327cf648805edb52aeaaf0d6627e`. The final transaction reader also
checks the mounted control totals when reopening its hash-bound raw game result. At 00:01 UTC on
15 December, `Verify-ChallengeProducer.ps1` replayed the preserved foundation evidence through the
producer and current readers in 10 seconds. Each accepted the game and final result. The inventory
contained one Auto and one Manual, both single-link files with the original lengths and hashes, two
admitted saves and zero loads. This replay used the original game evidence and consumed no game attempt.

### Pro source acceptance, 15 December 2026

| Scope | Reviewed commit | Verdict |
| --- | --- | --- |
| R1 legal-command test and R2 trace retention | `8069da37fd77ee11eb65cec39d2f9d4b232f8f02` | Accepted. Both findings closed. |
| Frozen first L5 combat fixture | `ed42327e2f8d723dd7fe1d25e7216928eb698d7e` | Accepted for bounded native qualification after its Windows gate, package validation and full launcher WhatIf pass. |
| Complete ten-selection driver | `6791c546901e327cf648805edb52aeaaf0d6627e` | Accepted for Windows qualification and both declared native batches. |
| Final transaction reader | `d9c38f86d600f000baacdcf6d5db53a8f4a0892e` | Accepted with the complete driver. The diff from the driver contains the reader and development record only. |

Pro inspected source and test code through GitHub. The 213 synthetic checks and the archived Horse
receipts are local engineering evidence. Pro reported no further blocking or should-fix issue in these
source scopes. The first fixture checks an actual command's swift debit, resource debit, remaining
balance and caster-owned mark. Its ordinary-character comparison covers Challenge state and rewards.
The later full driver supplies the ordinary character's full feature-identity comparison.

The first qualification checkout is `kmc-cav-02-run-ed42327e`. The later checkout is
`kmc-cav-02-run-d9c38f86`, which pairs the accepted driver with the accepted final reader.
Both were clean at preparation. At 00:29 UTC, DATA had an active Gun Chemist loader-compat
acceptance-lifecycle reservation and game process. The holder confirmed a five-session batch and will
signal after final cleanup, holding subsequent Gun Chemist launches for the coordinated Cavalier turn. All
ten combat selections have zero live attempts. Native acceptance of C02A-1 through C02A-3 and the
independent final 02A verdict precede 02B. The settled ledger is 36.90/240 minutes across 24 entries.

### First frozen Windows qualification, 15 December 2026

Gun Chemist explicitly released DATA after all five guarded sessions settled. The frozen first fixture
`ed42327e2f8d723dd7fe1d25e7216928eb698d7e` compiled with DLL SHA-256
`e70e2f9990d0b06a38599d13b62d09dfc8a531df281d84259f4daca90026ccc4`.
At 00:44 UTC the Candidate gate ran the build, component suite, source validation and all nine
focused checks. They passed, including 41 fixture, 29 compiled Challenge adapter and 241 isolated-create
checks. The shared harness then passed 286 cases and failed one. The original verdict is FAIL.
`candidate-ed42327e-1.log` has SHA-256 `40fdf2d980db9327723c0f2f4ef0dd5cbcc3a12b0b21ede9e4d5e787f04c512f`.
The three pending Candidate stages ran on the same frozen DLL in a separate metered entry. Paired
activation, the runtime artifact manifest contract and the Kingmaker assembly checks (844/844) passed.
`candidate-ed42327e-remaining-1.log` has SHA-256 `95c046016da583c3ad4fab28ecc6cb0aeb681b470370397f7e44120785ca2aa1`.

The failing harness case searched for the old rejection of save-backed scenarios. Since Sprint 01
commit `0e2b5988`, the launcher rejects the offline-cloud bootstrap switch for every scenario except
`mod-load-smoke`. The test correction at `71e3e09fc838a3340285b6bf9df30be45ec9d831` evaluates
the actual guard as a restricted predicate with the switch off and on. It verifies the position and
exact rejection, both preflights, strict postflight and all three Steam-safety calls. Windows PowerShell
passed the 261-scenario frozen launcher and the 270-scenario complete launcher. Six temporary mutations
were rejected, covering additional save-backed and no-save admissions, false refusals and relaxed Steam
checks. These are read-only source checks.

The local verification checkout `309edc684d053ae9755745f86e3e29bf42632ee0` differs from `ed42327e`
only in the two test files. Their Git blobs match `71e3e09f`. The original DLL, observer, component runner
and build receipt are present, and `Assert-KmcLoaderInputStamp` verified the inputs and all three outputs.
The checker correction is pending Pro review. The complete Candidate retest uses these exact bytes.
Packaging, full WhatIf and the bounded game run remain pending.

At release to Gun Chemist c5, DATA had zero Kingmaker processes, zero KMC transaction locks and no L5 run
transaction or evidence directory. The 26 ledger entries settled at 44.50 minutes used and 195.50 left.

### First L5 package and separate complete-driver compile, 15 December 2026

Gun Chemist released both DATA windows after its eight c5 sessions settled. At 01:19 UTC the corrected
Candidate tier ran on the original fixture DLL at verification checkout `309edc68`. The tier passed all
16 stages in 359 seconds, including 1,666 component checks, the nine focused checks, the shared harness
at 287/287 and Kingmaker assembly checks at 844/844. The failed original gate is retained above.
`candidate-ed42327e-reader-71e3e09f-1.log` SHA-256 is
`fe84b2d77a5693e31fb7ca87680e487e0b2439da71c87c9ae76da4bea8794e8c`.

Packaging rebuilt from the clean frozen `ed42327e` alias in 49 seconds. The validated ZIP and its
manifest are in the lab's artifacts directory. The DLL matched the prior Windows gate byte for byte.

| Artifact | Identity |
| --- | --- |
| `KingmakerMountedCombat-0.2.22-cav02-fixture-ed42327e-diagnostic.zip` | `b3906617ab41827af91db6363eb8c16ba3d6d270d1d29946c941dfd6425ceb79` |
| Adjacent `.zip.manifest.json` | `f58d0de4877a9f057f4806e37cc7f3cea8d58bf17d704330466d443d3d276d78` |
| DLL | `e70e2f9990d0b06a38599d13b62d09dfc8a531df281d84259f4daca90026ccc4`, MVID `37685e55-6092-4d96-aa2a-7b99b7a970e7` |
| `package-ed42327e-qualification-1.log` | `887ffe00ef4ec06028f29799cbde9f7e3f3ae08f22560a20f5eda1519d2c6e64` |
| `whatif-fixture-ed42327e-01.log` | `e47e65a5b756c4d066528a671bd46ebf2bb1db543ff447b4d3f3c38e468bd28e` |

The full launcher WhatIf for `cav02-challenge-fixture-01` passed in 77 seconds on that package.
The source was `cav02-foundation-horse-01` with Manual SHA-256
`eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba` and declared display plan
`8b685dddcb15da54ef2ef7ce4eca8cf976ee3be8a37a15f78b2557f77ad7e913`. Source checks passed
159/159 and package checks passed 12/12. WhatIf reported purity. The first fixture has zero live attempts.

The independent `Build-Local.ps1 -Configuration Release` at `d9c38f86` passed source validation
159/159 then failed in 61 seconds with one CS1061 at the opportunity observer. Preserve
`build-d9c38f86-1.log`, SHA-256 `a7b1045e6c422ddee599b45443862848c1ccc20e81978893eaeeef4f2b91294d`.
The installed `UnitAttackOfOpportunity.get_Target()` returns `UnitEntityData`. Correction
`3f6cafd37306688fd0f22530d70750049e0670ed` requires the single queued opportunity command whose
target is reference-identical to the intended victim. That diagnostic change awaits independent review
and Windows qualification. The separate checker review at `71e3e09f` is pending.

Cavalier explicitly returned the no-game window and runtime lane to Gun Chemist for c6. At handback
the machine had zero Kingmaker processes, KMC builds, active ledger entries or KMC transaction locks.
The first selection had no evidence directory or transaction. All 30 ledger entries settled at
53.60 of 240 minutes, leaving 186.40. Native C02A acceptance and 02B remain pending.

### C02A acceptance map and the L11 swift control

The L1 foundation observed one Cavalier, one bonded Horse and one daily Challenge use. The frozen first L5 fixture has passed offline qualification. Both narrow attempts failed. The spent-use producer and its cold reload passed with the full joint debit observation. Seven selections remain open. The table names the observations to verify in those receipts.

| Contract | Selection | Observation |
| --- | --- | --- |
| C02A-1 | L5 fixture, then spent-use producer | PASS on spent-use command 166053632. One Swift act, setter, daily debit and caster-owned mark. The two earlier narrow FAIL receipts remain distinct. |
| C02A-1 | L5 rules and life | Rules-01 observed six unchanged refusals and a full pool. Life-01 stopped before unconscious and exhausted-pool refusals. Both runs failed. |
| C02A-1 | L11 threshold | The first paid cast establishes a real swift cooldown. With its exact buff removed and three uses left, the otherwise legal retry finishes during that cooldown without act, debit or mark. A fresh command pays after the cooldown expires. |
| C02A-1 | Types and overlap | Undead and construct eligibility, progression through seven uses at L19, Cavalier 12/Fighter 1 retaining four uses and paid retraining out of Cavalier. |
| C02A-2 | L5 rules, mounted and types | Rules-01 recorded +5 on marked melee and opportunity. Mounted-01 recorded +5 on the rider roll. All scenario verdicts remain FAIL. Ranged, bystander, Horse, ordinary attacker, secondary area damage and both caster AC comparisons remain open. |
| C02A-2 | Life, types and overlap | Real lethal damage and attribution, unconsciousness before later death, revival, invalidation and combat end. Independent paid marks and survival of the other caster’s buff. |
| C02A-3 | L11 and L12 thresholds, overlap | Eight attack controls at each threshold plus both-source controls. Actual mark ownership, feature, consciousness, ability, hostility and engagement at the AC event. One capped penalty and the correct attacker exemptions. |
| C02A-3 | Spent and reload | PASS for the post-combat checkpoint. The same owner and Horse returned with 1/2 uses, zero native marks and zero ledger entries. Active-mark cold load remains unobserved. |

The previously accepted R1 check exercises unavailable swift at the compiled guard. All earlier live
refusal drivers waited for a ready swift at issue. Source `7c0bc37cfe0d831cbc4b8138e7f5332bc6d29622`
adds the L11 observation in the third row. It uses the original native cooldown, verifies the queued
command’s interrupt predicate, and waits for that command to finish before expiry. The eight threshold
rolls follow the successful fresh command. The selection, run IDs and batch allowance are unchanged.
The synthetic fixture reader passed 229 checks including 16 new negative cases. The source parsed as
C# 7.3. This diagnostic addition needs its own Windows qualification and Pro verdict before native use.

### Corrected complete-driver Windows qualification, 15 December 2026

Gun Chemist reported that its ten c7 transactions had settled and returned both windows. At 02:14 UTC
the clean `kmc-cav-02-run-7c0bc37c` checkout ran Candidate with the ten focused scripts and the
Kingmaker assembly target. The build used the pinned loader references. All 17 stages passed in 399
metered seconds, including 1,667 component checks, 229 fixture reader cases, 29 compiled Challenge
adapter cases, 204 casting-item observer checks, 287 shared harness cases and 844 assembly checks.
The earlier failed Windows build at `d9c38f86` remains in the record.

| Complete-driver artifact | SHA-256 |
| --- | --- |
| `candidate-7c0bc37c-1.log` | `e05c840b5d6fe3ba048205a8eda9176390b2380303b4df73fab668642116ba79` |
| `KingmakerMountedCombat-0.2.22-cav02-combat-7c0bc37c-diagnostic.zip` | `93da5fedeae76a31723eaa024891b150eb80dc4afed365edbf171b0fb48354a9` |
| Adjacent `.zip.manifest.json` | `d68cbc834d53359f720eb98b7157f71e325a982cf6db06e37f3866c4c6a7c986` |
| DLL, MVID `ee0afd7e-d321-4bdd-b16e-48dc3fd79375` | `01b57cf2bbcb324fb908b211c59d0336f012e314cb2800c91f989b36287634c7` |
| `package-7c0bc37c-qualification-1.log` | `b7e354f819f1cc08f91bbcc608079e0f5e2d52a4a247dfce71d0a1dc8c711e48` |

Packaging rebuilt the frozen source in 52 metered seconds. The resulting DLL matched the one from
the Candidate gate. Package validation passed 12/12. Eight full launcher WhatIfs passed in serial
on this ZIP using the verified Horse foundation Manual. Each used the matching scenario, explicit
producer identity, source hash and run-specific display hash. The WhatIf purity check verified
no evidence, lock, transaction, installation, game process or save mutation for each selection.
The generic confirmation text describes the main menu. The isolated-campaign arguments and
producer verification determine the actual save scope.

| Run ID | Seconds | Display plan SHA-256 | WhatIf log SHA-256 |
| --- | ---: | --- | --- |
| `cav02-challenge-rules-01` | 43 | `8ecb3e4d23f2874d0b08f7b3369673c3c1214714d36dd2335d77b13f8a6d4fc5` | `f5cca6571b8dbb3f6f1a0b60bd20315bfcf3aa85efd3b1903319bd4236c03c8b` |
| `cav02-challenge-spent-01` | 48 | `acee7087ec1d257c34e474617a160aef27b67946be96b587251592e4c2cc3392` | `cc7bdafc55cf4123b4c654dad3912e590dd21b2d115c5618bc0cab49d7f23bb0` |
| `cav02-challenge-life-01` | 56 | `a67a1bfa7b4193ec944bf030b827641ff5dff46dbff076565858b3d57048e70f` | `6f35d55b9b7d793104f44f22d5724ff8339f672525be224f5513ccd83ff80521` |
| `cav02-demanding-l11-01` | 36 | `8b3822286644bda95a0073133b3e6bbfb9e629a6c064b377801c8725205900ce` | `d686c15a85554f28d43eea9e53cfd96e9aa8f954e272916cf752ca5fbe196c1c` |
| `cav02-demanding-l12-01` | 31 | `4d8f8e7b00784959e1cd3459f87662f4d2fa4048b3b1ca819b5fc4474b568c31` | `e7907035ce4062f0f33bb6a73adecad78743bddad2605aa6a168e46feed1a217` |
| `cav02-demanding-overlap-01` | 56 | `0c3bdce8929d44b0320d2cd296f03fc2353ecc8b2335078d5bfb9f80ad107410` | `849c2fcd096179bbc6c92ebbf335091dade14590ca7b9432f7978de3230b5398` |
| `cav02-challenge-mounted-01` | 52 | `48b17a851f36c6e2eeed4d16d9ee23eb325cc228cd5944f4cd1e879772e222c2` | `fae99f628312cae181ff719c457a248a8f78eb4039bb6464e39e2425b5adba86` |
| `cav02-challenge-types-01` | 60 | `d87f569f4f3c96469364e5d188507d1cae42731794c7f00fcc7246b3ffc53a9c` | `c667f7e0d14b7fdc84b4e448550992c897da695a74a7955e737460ebe588aff2` |

The WhatIf logs are in `analysis-cache/cavalier-sprint02-20261214` with names
`whatif-<selection>-7c0bc37c-01.log`, where the selections in table order are
`rules`, `spent`, `life`, `l11`, `l12`, `overlap`, `mounted` and `types`.
The cold-reload WhatIf requires the actual verified Manual from the spent-use producer. The separate
first fixture at `ed42327e` has its own earlier validated package and full WhatIf.

Cavalier returned both windows to Gun Chemist c8. All 40 entries were settled at 67.48 of 240 minutes,
leaving 172.52. There were zero live combat attempts, Kingmaker processes, KMC builds, active KMC
transaction locks, combat transaction records, combat evidence directories or isolated combat save
roots. Pro's independent verdicts on the corrected checker, opportunity target and L11 control remain
pending. The only native PASS is the L1 Horse foundation. Final 02A acceptance still precedes 02B.

### Pro acceptance of the three qualification changes

Pro accepted all three changes on 15 December. The earlier source approvals and R1/R2 closure stand.

| Change | Reviewed identity | Verdict |
| --- | --- | --- |
| Smoke-only bootstrap qualification checker | `71e3e09fc838a3340285b6bf9df30be45ec9d831` | Accepted. The frozen first fixture can use its corrected Windows gate. The original failed gate is preserved. |
| Opportunity command target comparison | `3f6cafd37306688fd0f22530d70750049e0670ed` | Accepted. The diagnostic selects the single command whose target is the same victim instance. |
| L11 spent-swift control, reader and tests | `7c0bc37cfe0d831cbc4b8138e7f5332bc6d29622` | Accepted for the declared L11 selection, including the paid retry after native readiness. |

Pro reviewed the source, tests and committed qualification record. The Windows checks, local binary
hashes and raw logs were verified on DATA. At the review checkpoint the 40 ledger entries were
settled, with 172.52 minutes available and zero native combat attempts. Gun Chemist confirmed that
Cavalier has the next turn after the eight c8 sessions settle, before its separate controller retest.
Its explicit release and the current launcher preflight precede the frozen first selection. The
cold-reload consumer still requires the verified Manual from the spent-use producer.

### Native L5 fixture, attempt 1 of 2, 15 December 2026

`cav02-challenge-fixture-01` ran at 02:56 UTC on frozen source `ed42327e`, ZIP `b3906617`,
DLL `e70e2f99`, and display plan `8b685ddd`. The full hashes are in the qualification table above.
Process 53180 loaded the read-only foundation Manual from `cav02-foundation-horse-01`.
The final and raw verdicts were **FAIL**. The cold observer recorded seven passing assertions and
one failure. Ledger entry `cavalier-sprint02-20261214:20261215T025631653Z:64308:bdcf027d` charged
93 seconds to the existing `l5-combat` batch.

| Acceptance observation | Native evidence from attempt 1 |
| --- | --- |
| C02A-1 progression | The same owner reached Cavalier 2, 3, 4 and 5 through the native builder. The daily maximum was 1, 1, 2 and 2 respectively. One use remained at L5. Its bonded Horse committed levels 3, 4 and 5. |
| Challenge dispatch and debit | The L5 rider was on foot in real time with swift cooldown 0, no mark and one of two uses. The hostile foe was visible and legally targetable, and the ability was available. The gate stopped before creating the command, so there is no spending, mark or attack evidence. |
| Save and fixture cleanup | The engine reported one load and zero save requests. The owned target, group, faction and combat memory were removed and both AI leases and pause state settled. The sole isolated file remained the 573,828-byte source Manual with SHA-256 `eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba`. |

The failing field was `beforeCommand.saveAllowedInCombat=true`. The stock
`SaveManager.IsSaveAllowed` at `06008028` rejects `Player.IsInCombat`. The installed KMC
`CombatSaveAdmissionTranspiler` replaces that term with `NativeCombatBlocksSave`, which can open
the save menu in the supported paired configuration. The raw result records paired activation
enabled and the two actors had entered combat to reach this sample. It did not sample the separate
party-combat flag or paired predicate. The observed effective permission is proven. The exact
branch taken in this first run is unknown.

Correction `83b5653a340eb2f76d953af22ca15fd330c7f73c` waits for the party and both participants to
be in combat. At the cast it records the combat flags, effective menu permission and paired combat
term. It requires the bound isolated authority to have one entry, zero writable entries, one load,
zero admitted writes and zero save requests. The spent producer still reserves its output only after
combat and cleanup. The focused reader passed 240 synthetic checks including the historical refusal
on the frozen fixture. The retry uses the existing second selection ID and requires review and its
own qualification. The frozen FAIL remains attached to attempt 1.

Both the `ed42327e` and `7c0bc37c` readers validated the raw and final FAIL receipts. The transaction
reached `restored` with no restoration errors. An initial ad hoc digest comparison differed outside the
launcher's Windows PowerShell 5.1 host. Replaying in that host reproduced the actual pre-transaction Mods
digest `d3ba94b1426495638984aef7f1cb09b523088af5cc6abb336206b5a23d00befb` and protected save
metadata digest `6a8a8ad183999ba1a62a3a6494026ad6c4a72654524ab8f390b918240aaeda29`. Profile settings,
registry and caches matched the run snapshot with zero admitted cache changes. The launcher verified
the observed-console display receipt. At handback there were zero game processes, locks or active
ledger entries. Gun Chemist took its one controller retest and explicitly returned both windows after
verified restoration. The settled ledger after the first selection was 69.03/240 minutes.

| Local receipt in `runtime-evidence/cav02-challenge-fixture-01` | SHA-256 |
| --- | --- |
| `runtime-request.json` | `32fe620a0dd3ca0c9542243dc822395d244e99ee57fd604a1612b5892b121b72` |
| `runtime-game-result.json` | `fc3fa4fdf9159a66eef812ed2716ccbf5aeee4cf28f1180849132ccefd556261` |
| `runtime-result.json` | `cd98f56ed9365f25bb4a055ec63f85bcde73e8a5a85b38f51d496fae3b3ff52a` |
| `isolated-campaign-root.json` | `8acc5da64bbb3bfff95acb1137c416ee5c71942617b98943c3fa547e7ba376ad` |
| `cavalier-display-start.json` | `d94288d3656db7ba8bb9cb63b18de26df1cebed9c8925540fe413bd14b8992db` |

The launcher log `live-fixture-ed42327e-01.log` has SHA-256 `2ee5f62b359accb34f0823bb36ed74b629f4ceac8fb45d330a6d4e457f9bc991`.

### Qualification for the second L5 attempt

The clean `kmc-cav-02-run-83b5653a` checkout passed Candidate 18/18 in 728 metered seconds.
It used the installed Kingmaker assembly target, the ten focused checks from the complete-driver
gate and `Test-PersistenceContracts.ps1`. Component checks passed 1,667/1,667, the fixture reader
240/240, persistence assembly/storage contracts 228/228, shared harness 287/287 and Kingmaker
assembly checks 844/844. The package rebuilt in 92 seconds, passed 12/12 validation checks and
reproduced the tested DLL. The full guarded WhatIf for `cav02-challenge-fixture-02` passed in
84 seconds using the original foundation Manual. Its run-specific display plan is
`4dd97a444c0374970adf1aa62e44bd06b067db54279297c7b3e18154da9ee0fe`. The earlier WhatIfs for later selections remain attached to their own package.

| Retry artifact or log | SHA-256 |
| --- | --- |
| `KingmakerMountedCombat-0.2.22-cav02-combat-83b5653a-diagnostic.zip` | `d731e412513b12c32b8c0692aee6ade16394466064c5b972df9f373dbed9011e` |
| Adjacent manifest | `1ddb567cd3e03e093b1fbc970c6d8d76309e1bcd9420433a4648638103fc3ef9` |
| DLL, MVID `45d21648-5a7b-4ea3-afb2-5e7b9fcded2a` | `e9979f25dbca4e919bd0029c73442ee0cda03816e8589f4342666aacbc4f18a5` |
| `candidate-83b5653a-1.log` | `542f59d6acb1cdf6fc2c96a7b1cbeb6a8be9500379c33fc1af05f94ac2caa35a` |
| `package-83b5653a-qualification-1.log` | `3a273d7bb00724b0fe7106d58998ad65165927ebb60dbda7c78647287a95bd5e` |
| `whatif-fixture-83b5653a-02.log` | `d2d1c825ecb333f0c4e03b57750b86b2d6a3cb51fda73a7ba0ca848b01349710` |

The `83b5653a` raw and final readers also accepted the original hash-bound FAIL receipts, preserving the first verdict.
All 44 entries settled at 84.10 minutes used and 155.90 available. The second selection has no
launch entry, transaction, game evidence or save root. At the end of qualification there were zero
Kingmaker processes or KMC transaction locks. DATA is available while Pro reviews this correction.

### Second L5 fixture attempt, 15 December 2026

Pro accepted the fixture, reader and regression changes at `83b5653a340eb2f76d953af22ca15fd330c7f73c` for this attempt after reviewing the source and committed qualification. The guarded launch reused its qualified package and display plan. In process 36948, the verified foundation Manual loaded once. Party, rider and target were in combat. The paired combat term was false, the menu was permitted, and the sole entry was read-only with zero admitted writes and zero save requests.

**FAIL at fixture stage 4.** The Cavalier issued native command `-1940159232` at frame 1165. Frame 1449 contains one Swift act event and one Spend of resource `41793a4d36279bbceeca0b2d0a3eaa6f` by the same actor on the same target. The rider went from 1/2 to 0/2 uses. At frame 1450 the command had acted and finished and exactly one mark belonged to that rider on that target. Swift started at zero and reached an observed 5.985591 seconds. The observer recorded no swift setter boundary, so this run supplies daily spending and mark evidence only for that joint cost test. The first attempt's pre-cast FAIL stands. Both allowed attempts of the narrow selection are used.

The raw and final readers at `83b5653a` and `ff2f227e` verified the FAIL receipts. Cleanup released the target, group, faction, combat memory and AI leases, and restored pause. The combined transaction reached `restored`. Windows PowerShell 5.1 independently matched the active Mods and protected saves to the snapshot digests recorded above, verified registry, settings and caches (zero changed), and verified the single isolated input. At settlement there were zero game processes, shared locks or active budget entries. Entry `20261215T035435044Z:63444:1122059d` consumed 151 seconds. After 45 entries, 86.62 of 240 minutes are used, leaving 153.38.

| Receipt under `runtime-evidence/cav02-challenge-fixture-02` | SHA-256 |
| --- | --- |
| `runtime-request.json` | `5136d360bab02943b1ca9886b9e10a522056c3896948023fdacc08ba67c7a131` |
| `runtime-game-result.json` | `52329770111851fe36465a31b8724ab006893450b08fa7c47643a8839f1f072d` |
| `runtime-result.json` | `85aeb9a2423baf741a242b3dc5f9cd030b8ea22a1599b9645c3f6a371fcc0b0e` |
| `isolated-campaign-root.json` | `6b9503388e238be7c76909e854ff13d3211a7c624f858ccf53fe547f742f5b41` |
| `cavalier-display-start.json` | `44e0dd28aa0edfa8c489795ccf352762b8f46798dc27612ef4f9f81f593b5a1f` |
| `orchestration.json` | `02ce135c8cb69cd241980b16bde9b5b519f65c77d909c6357e099d4ef7c02a67` |

The launcher log `live-fixture-83b5653a-02.log` has SHA-256 `67adfe00c5c172bfd3aacf8722777741c2ce3e1872bee43d06e79dbedb08a18c`.

### Native swift writer correction

The receipt records a positive cooldown after the paid cast and no setter callback. It cannot identify the writer or establish why the old callback was missed. In the installed Kingmaker module `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`, native `UnitActionController.UpdateCooldowns` (06009120) and `UnitEntityData.UpdateCooldowns` (0600838f) each contain one direct call to the swift setter (0600c3bb). The setter stores its float argument. The earlier observer relied on a Harmony entry callback on that small setter and a separate enclosing-command depth.

Diagnostic source `e081b195e31df942a475d9a8926599a3c428de6d` observes the original call at each of those two sites. It carries the actual command, receiver, prior value, native argument and caller token across the original setter. After return it reads the same receiver, filters by exact command and executor cooldown identity and checks the written value. The existing cast, resource and mark observations still apply. The ledger and game action code have no changes in this commit.

The detached compiled checks exercised the two installed command methods, verified a positive native write in both, rejected a different command on the same actor and observed a further native write after observer disposal without adding a row. They supply a frame clock for the detached process. All 34 adapter checks and 246 synthetic reader checks passed. Replaying each pinned raw and final receipt with this reader preserved both native FAIL results. The second run’s retained Unity log is `analysis-cache/cavalier-sprint02-20261214/preserved/output_log-cav02-challenge-fixture-02.txt`, SHA-256 `86830a0eea5d3788c1f4764dbf61429ea1626a8c5352125be419adc892facc87`.

The next declared selection is `cav02-challenge-spent-01` in the existing L5 batch. It binds the shared legal cast to both native costs, starts from a full L5 pool, requires 1/2 uses and zero marks after cleanup, and produces a native Manual in its own root. Its successful paid cast can supply the missing C02A-1 write evidence. Both narrow L5 attempts retain their own FAIL verdicts. Only a verified completed producer can supply the cold-reload input.

### Qualification of the swift writer

The frozen checkout `kmc-cav-02-run-e081b195` passed Candidate 10/10 against the installed Kingmaker assemblies. The scoped gate included the Challenge adapter and reader, the casting observer, 1,667 component checks, source validation, the shared harness (287/287), paired activation, the runtime manifest and the assembly contract (844/844). The package passed 12/12 validation checks and reproduced the tested DLL. Candidate and package consumed 430 and 47 ledger seconds respectively.

| Artifact or log | SHA-256 |
| --- | --- |
| `candidate-e081b195-1.log` | `5fa8843d8894a320af6fffbfa1c11c04b9f0e0ca9d163f8b0e7ceabf7ee6be3e` |
| `package-e081b195-qualification-1.log` | `1b224263cb0f0accd67334e57db48aa18c3206604b158f15492308ff06dcfba3` |
| `KingmakerMountedCombat-0.2.22-cav02-combat-e081b195-diagnostic.zip` | `74b019f5b4ec80ab8c63d8e5d62e8534698c9487826beb116fac7c164ce49558` |
| Adjacent manifest | `40a345ae55046509b1ae2e546ea193e3555951d21c41f4c048c409dcdf68f143` |
| DLL, MVID `4a2e3d23-7136-4e6b-a8d7-8445b93b0818` | `80bd91e02c17260130ea0b435e6b54edf8a21ab38570dc1754d344895c4701d4` |

Eight full launcher WhatIfs passed against this ZIP and the verified Horse foundation Manual. Each used its own predeclared display hash. Purity receipts show zero game launches or changes to saves, installation, locks and transaction state. The next producer is `cav02-challenge-spent-01`; its WhatIf ledger entry is `cavalier-sprint02-20261214:20261215T041158487Z:36372:d8570523`. The reload WhatIf requires its actual verified output.

| Run ID | Ledger seconds | Display plan SHA-256 | WhatIf log SHA-256 |
| --- | ---: | --- | --- |
| `cav02-challenge-rules-01` | 31 | `44246395f4722361f0e778825982c067d401d9178c425158d3044f5d082ed095` | `beeaa85be1d47c9107c98e01bc070baf03e66b65ae881fa905ae38579a43ecf0` |
| `cav02-challenge-spent-01` | 36 | `c9b0813d40f62a60ea57f8b55fcdf4b805f3fad0569e1cde77e930a570afb35a` | `c6b9fb23f9a7b014bcf27a6b5164a67460a3341965423480c952d3eae206aac9` |
| `cav02-challenge-life-01` | 31 | `b0af19f6047c901a526923e3ae15dc5d9b5e875e6c282074a1ecc6df5c766daa` | `3f38e75f8f5d8fb60bad608dd0f3aa19aa700be491002149de53e9aa8193644b` |
| `cav02-demanding-l11-01` | 31 | `91e2382b11d1543699c321860f978abc82761f7bec57b2583630b0f39ab99a4b` | `7f87b2a08a713df752654b6f11bb697872c3906e2e92b55d5e1b86ccee7974b4` |
| `cav02-demanding-l12-01` | 30 | `526bb6762c1552528de3f8d4e47ee9fd07720bd9d2cd0c3ee6fad41d5f13f758` | `e749725ef0321052873e04e7d119abe6386dc0ea02477bed75b4e970b9d663ed` |
| `cav02-demanding-overlap-01` | 31 | `e74ce6ec17f86c2d4bcaa81f933a434c88a969536dce0854fb50b05c0aa88d68` | `3d2bbe52387eb08f17aff014ce2a7fdbed4211bd602782610439847f7048f43f` |
| `cav02-challenge-mounted-01` | 31 | `401c5ebfd8072e6602d99124eb3a074df3b90678d1b324fdfbd45f8ca961d77a` | `fcdb3da46ce93a88e59dacfdaf717ab7931dba6b23cd047b003de83b7d02c239` |
| `cav02-challenge-types-01` | 30 | `03039b960b9d359c2302de465c6ade3cc99c2e518a2f3991a9eb6a123367baba` | `7376d3346bbe4d3cf13b32f97972ac3be5f6d85971cb15d72869e3b85080f78e` |

There are 55 settled entries at 98.75/240 minutes and 141.25 minutes available. No live selection has used this package. The spent-use producer has no transaction, evidence directory or save at this checkpoint. DATA has zero game processes, active entries or locks. The new observer, reader and regressions await Pro's independent source verdict for the remaining selections. The fixed deadline is 15 December 2026 at 19:00 UTC.

### Independent verdict and scope of combat saves

Pro accepted `e081b195e31df942a475d9a8926599a3c428de6d` for the spent-use producer and remaining declared 02A selections with matching qualification. The review covered source, callers, readers, tests and the committed qualification through `07089ba7c42778e3ada328dfbc770507eb2a7702`. The Windows tests and gameplay observations are local engineering evidence. Pro suggested an additional positive synthetic spent-use case for writer `0600838f` when those checks next change. Both writers have compiled coverage.

The paired persistence service can open the menu during combat when restoration is settled and the paired configuration is supported. The second L5 receipt captured that state alongside one read-only entry, zero writable entries and no write request. The queue must still settle effects before writing. The combat selections use `SpawnForCavalier` with a transient diagnostic target, group and faction. Only the spent producer can reserve a second Manual, and `StartChallengeCheckpoint` requires combat exit, zero marks, verified target removal, restored AI and the unchanged source before reserving it. The foundation route supplies no persistable campaign encounter with an authorized active-mark slot. A separate experiment would require such a native encounter and a separately reviewed save plan.

For C02A-3 the supported path is invalidation. A new Player resets the session mirror. `CavalierChallengeMark.PostLoad` ends the loaded instance and schedules native buff removal without a daily-use grant. A post-combat reload can verify the remaining use and empty state. A cold load containing a live mark remains unobserved.

### Paid Challenge and post-combat checkpoint, 15 December 2026

The standalone producer used the accepted `e081b195` checkout, DLL, ZIP, launcher and verified foundation Manual above. Native rest took the Cavalier from 1/2 to 2/2 uses. With a ready swift, no mark and one read-only input, rider `725383ea-4bcd-414c-919c-c1a816494daa` dispatched command `166053632` at frame 553 against `27a1461f-8a2d-4597-89bc-122cbbefe170`. At frame 632 a single Swift act, native Spend of one use and writer `06009120` calling `0600c3bb` all matched that command and actor pair. The swift value changed from zero to 5.96515846 seconds. The native argument, immediate read-back and peak agreed. At frame 633 the command was finished, the rider had 1/2 uses, and one mark on that foe belonged to that rider. This supplies the missing joint cost for C02A-1.

The reader verified cleanup of the transient hostile, group, faction, AI leases and combat memory, zero marks, unchanged rewards and ordinary control identities. One native Manual request at frame 726 completed at frame 735 with one callback and one write. Both sides of the save showed 1/2 uses and zero marks. The cold-source reader checked the completed ledger entry, both archive lengths and hashes, and the isolated root inventory. The foundation copy retained its original hash. New `Manual_2_KMC_CAV_SPENT.zks` is 567,609 bytes at SHA-256 `218928131b48aeca928da7c7f2378c0d7c4371d4c3af0300bfe00ab60535a5cc`.

The matching full reload WhatIf passed in 46 ledger seconds against that output. Display plan `d262dee49c899dc9878163f8d3493b82e4cd1713a79b8f4358c1b564ee62526d`, log `whatif-reload-e081b195-01.log` SHA-256 `0fe8b2ec35ea1620e49d432d3f1ab438d766efd28eb881e5b1f0e9d1e5ee093b`, entry `cavalier-sprint02-20261214:20261215T050719201Z:26680:81da5e3d`.

The cold consumer loaded a new ordinary copy of the verified archive once with zero writes. It restored campaign `e736da73-a287-4593-bf7e-1d651bb89bf3`, area `c49315fe499f0e5468af6f19242499a2`, the original Cavalier 5 and bonded Horse 5 `3b5b7a7a-3ce0-4c55-86a6-f07260fd760a`, identical benefits and the unchanged ordinary control. The rider had one feature, one ability, 1/2 uses, zero mark buffs and zero ledger entries. The original producer archive still matched after consumption.

| Native run | PID | Raw / final | Ledger seconds | Request SHA-256 | Raw SHA-256 | Final SHA-256 |
| --- | ---: | --- | ---: | --- | --- | --- |
| `cav02-challenge-spent-01` | 44252 | PASS / PASS | 101 | `a6c4f4dcd87f57d1680fb18e2ea819a051ec3cc0d61c736600feed6e70715903` | `4326534e2916e8564943ad55abd67a991ef0d601a82ae3271a45377af2dab9af` | `dda2cdcb22d7362fcc038e993f90709d2323c417481de8a2dbd16575bdf6d45c` |
| `cav02-challenge-reload-01` | 52492 | PASS / PASS | 99 | `0d02f783307457a3a10802f0e70e70a0d4903ec5bbd8f6cb85d3c02b970bed77` | `20446b61d554ed9cf2ca0e4f788c11fa270b0f928fe99496f777aff87f58dfcc` | `8d4e8611bbfd72c0c7e6a97559935a18f083db54f64c77dfd15426280c0de346` |

For each row, `runtime-evidence/<run>/` holds `runtime-request.json`, `runtime-game-result.json`, `runtime-result.json`, the isolated inventory and display receipts. The guarded Windows PowerShell launcher used the matching `-Scenario`, `-RunId`, `-PackagePath`, `-PersistenceSourceRunId`, `-ExpectedPersistenceSourceSha256` and `-CavalierDisplayPlanSha256` from this record. The raw and final readers passed at `e081b195` and records-only `368d30a6`. Independent Windows PowerShell 5.1 checks reproduced each run's pre-run Mods and protected-save inventory digests (`d3ba94b1` and `6a8a8ad1`), profile settings and registry, with zero cache changes. Both transactions reached restored. The 58 settled entries total 6,171 seconds (102.85 used, 137.15 minutes available). DATA returned to Gun Chemist after both runs with zero game processes, locks or active entries. At the observed 99–101 seconds per transaction, seven further first attempts would use about 12 minutes before slower scenarios, fixes and qualification. The remaining budget spans both 02A and 02B.

## First rules, life, mounted and typed observations on e081b195

The four commands used the same frozen source, diagnostic package, launcher, input hash and individual display plans recorded in [the observer qualification](#qualification-of-the-swift-writer). Each invocation of `scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1` used its own matched `-RunId`, scenario and display hash with the previously validated package and unchanged foundation Manual. Each admitted one native load and zero writes. The rules and life runs used the L5 batch. The mounted and typed runs used the second batch.

| Native run | PID | Raw / final | Ledger seconds | Request SHA-256 | Raw SHA-256 | Final SHA-256 |
| --- | ---: | --- | ---: | --- | --- | --- |
| `cav02-challenge-rules-01` | 43240 | FAIL / FAIL | 216 | `4e5be5e7d5392cbda419acd7ced47e77325c8f2da640dabe5aa1b0c3fd162bb6` | `6abea93c8348205be85cc1b348355a9193eca431a0f47d1a20641e83892cd00c` | `0ed2fc4e556061c068ee7510ad714a59c161fbf68fe1043c556d915bf0d53b09` |
| `cav02-challenge-life-01` | 22028 | FAIL / FAIL | 152 | `60598cf7af41cc5a3385caa25f7d8401c081c1c164ed40d110d77307815724c3` | `419a21964389c4bd46a228e7b7dfbd3e73fa9b75c6b775646452950ab89be7e9` | `f03100932b1513c2f2f0b2042c97a208ee8c0eeeeca83551bb45531a9d7be029` |
| `cav02-challenge-mounted-01` | 52160 | FAIL / FAIL | 109 | `ae5311e51d55da36a989b2ce2f54c392e83270777f3d23823dd9166e7723e536` | `87f5477f7d149d0a557ad401ad06bf1c356aa6eefd3d3e3c9f1d7161910325a6` | `87d7389c91556a84c56a2489a86e1c2fba6407f5554f3f079f0aaf0755a8d799` |
| `cav02-challenge-types-01` | 62728 | FAIL / FAIL | 126 | `be543db54fed3f1f1f3b2c90a7c7fda6a003deecfcd4ea80fd30e9eeaf4da2e9` | `d610be2750a31935c28280393bf0eac304384e6b32292b221b567ada52ee263a` | `ce13b85ef03e02bb1ed6677b542cc275862b64ff42c2f43f2f96513aa031a198` |

The paths are `runtime-evidence/<run>/{runtime-request.json,runtime-game-result.json,runtime-result.json}`. In order, the retained Unity logs at `analysis-cache/cavalier-sprint02-20261214/preserved/output_log-<run>.txt` have these SHA-256 digests.

- `cav02-challenge-rules-01` — `365517c5d396f86862c62345c436cf13df9bd5094599e2e850ea2fc9ca899783`
- `cav02-challenge-life-01` — `384f3d4c1c51168e1847045beda4c7e76109f200dbe7b7ad490c8973d3980d33`
- `cav02-challenge-mounted-01` — `65934d7a05cb36bcf2af0fc39a6b76862420dcf9af4606bb3f4145299efdaaee`
- `cav02-challenge-types-01` — `9f099fa37e6180727ce814b06f1e04d25789aa825895d330a79a191ac274e793`

Both original readers verified each FAIL at `e081b195` and `56137199`. Each guarded transaction reached restored with matching installation, protected saves, registry, settings and cache. Independent checks reproduced Mods digest `d3ba94b1426495638984aef7f1cb09b523088af5cc6abb336206b5a23d00befb` and protected-save digest `6a8a8ad183999ba1a62a3a6494026ad6c4a72654524ab8f390b918240aaeda29`. No game, journal in progress, active ledger entry or held lock remained at handback. Both DATA windows returned to Gun Chemist after each agreed pair. A failed in-game cleanup assertion is separate from the verified launcher restoration.

### Findings and correction review

Review source `97c5440cae8cf3963366aac5d1af226dff678415` against accepted `e081b195`. Only documentation intervened. The two narrow fixture failures stay exhausted. Each of these four selections has one remaining attempt. L11, L12 and overlap have both attempts left. Hold the shared attack sequence until its correction is reviewed and qualified.

| Selection | Observations and first missing evidence | Change to review |
| --- | --- | --- |
| Rules | Six refusals completed without an act, debit or change of uses or marks. Self, friendly, hidden and canceled held at 2/2. Duplicate and replacement held at 1/2 with one mark. Marked melee at frame 1154 and the eligible opportunity at 1179 each had one +5 UntypedStackable modifier. The reaction count went from 1 to 0. Stage 7 timed out before the bystander command row. | The original receipt did not sample which readiness condition remained false. Installed `UnitCommands.UpdateCombatTarget` (060026b5) can leave a player attack's manual target intact across a same-target reaction. After a single completed attack, the diagnostic uses native `TryCancelCommands` (06008378) only on the idle party attacker with that manual target. It rejects queued work, Hold, unrelated targets and any change to the reaction count or cooldowns. The last blocked state is recorded. The old timeout's cause remains unproven. |
| Life | One paid mark at frame 906. Admission failed before any damaging stimulus or killing roll. The combined failure does not isolate a predicate. | The stock companion Mammoth includes AllowDyingCondition and has zero added levels. It was unsuitable for a direct-death path requiring no dying interval and HP above one. The primary now uses the stock unarmed skeleton seen with 11 HP in the typed run. The secondary retains its Mammoth identity and original counted flag. Record memory, identity, HP, mortality and ownership separately. Installed life controller 06009162 distinguishes an immediate death from a non-pet's counted dying interval at zero HP. The fatal rider roll and same-roll credit, revival, unmarked attack, later unconsciousness and no second credit remain required. |
| Mounted | Mount and mounted Challenge succeeded on pair `e923181b-50ab-4c95-9d77-2f662c78942b`, generation 1. Rider command −1809675776 missed at frame 818 with a +5 damage modifier. The separate Horse selection failed before a roll. The terminal cleanup also timed out. Unity recorded an accepted dismount and Unmounted state. | Use ordinary controls with retired helpers disabled for this selection. Real time gives both actors one rider order. Require exactly one rider and one Horse dispatch on each of two hostile clicks, distinct commands, exact roll owners, a common target and Stop after both commands. Compare the registry's compact GUID keys to native actor GUIDs. Shell registrations and process bindings only increase. Require 0, 1, 1, 2 at the four boundaries and query outstanding custody on the exact boundary. Keep the final process counter checks. |
| Types | The actual undead and construct had 11 and 53 HP. The first Challenge spent one use on the skeleton. The stock selector covered 1.352 m within 1.524 m with no extra units. Stage 11 timed out after creating the flask command row at frame 583, one frame after the cast ended. Both flasks remained at cleanup and no splash was recorded. | The original command state and interruption cause were not captured. Wait for native readiness, use the selected item click and exact queued command, and retain the command, process and trace on failure. Require a finished paid cast and unchanged selection, slots and inventory. The actual secondary point of damage, second paid mark, combat-end cleanup and L19 boundary remain open. |

The only product service edit corrects comments on mark invalidation. No change to Challenge math, save permissions, setup authority, timeouts, action costs, deployment or protected-state handling. The composition root opts this mounted diagnostic out of historical attack helpers. The reader now has positive synthetic receipts for both installed swift writers.

Windows PowerShell 5.1 ran `scripts/Test-CavalierChallengeFixture.ps1` under the shared ledger, 273 checks in 8 charged seconds before the item changes and 279 checks in 7 charged seconds with the completed edits. The changed `Test-RuntimeGameResult.ps1` and `Test-RuntimeResult.ps1` reader paths replayed all six pinned e081b195 pairs in 7 charged seconds. Both spent and reload stayed PASS and all four failures stayed FAIL. Each request, raw and final digest matched. No new execution on changed bytes is implied.

At entry 65 the total is 6,796 seconds, 113.27 minutes used and 126.73 remaining. Seven remaining selections at the observed 109–216 seconds each suggest 13–26 minutes of native work before extra attempts. Allow another 10–18 minutes for a clean Candidate, package and seven matched preflights. Preserve the remainder for any findings and 02B. The common deadline remains 15 December 2026 at 19:00 UTC.

## Windows qualification of 97c5440c

Source `97c5440cae8cf3963366aac5d1af226dff678415` was clean on `codex/mounted-combat-cavalier-challenge-97c5440c` in `worktrees/kmc-cav-02-run-97c5440c`. Review packet `4a5ffc1de09df3fd714a239e20f980e0afbb1b32` adds records only. All paths below refer to DATA under `C:/Dev/KingmakerMountedCombatLab`. Logs are under `analysis-cache/cavalier-sprint02-20261214`.

1. The first Candidate invocation took 77 ledger seconds and remains **FAIL**. Release built successfully. Components, source, Challenge, fixture and casting checks passed. The additional historical `Test-OrdinaryAttackControls.ps1` could not inspect `codex-policy/Manage-KingmakerMountedCombatDeployment.ps1` at line 12. That external host tool is absent from this lab. The test's initial scenario and save-backed registration checks passed. Its external host registration and subsequent synthetic controls are unverified. No replacement host was installed and no guard or test was edited. Log `candidate-97c5440c-1.log`, SHA-256 `60084e0df7a08a2db42eb2ba178acd317ddee40410a10bf0a9e47da72523681d`.
2. On the current repository launcher, the `Scenario` allowlist and save-backed registry each contain the exact ordinary TB and unmounted RT names once. The launcher excludes `ordinary-attack-unsafe`. The current frozen Candidate used `scripts/Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -SkipBuild -Focused Test-CavalierChallenge.ps1,Test-CavalierChallengeFixture.ps1,Test-CastingItemObserver.ps1,Test-Sprint4NaturalReaders.ps1`. This covers the affected Challenge and actual Sprint 4 real-time order path. The gate verified the build receipt and the same compiled DLL before and after. **11/11 passed** in 251 charged seconds, including 1,667 components, 159 source checks, 34 Challenge adapter checks, 279 fixture checks, 204 casting checks, 141 natural attack reader checks, 287 harness checks, paired activation, 13 manifest checks and 844 assembly checks. Log `candidate-97c5440c-2.log`, SHA-256 `e149f054a74f22fbaae1996e0e1b415969274bb04c32f797f43583acd077ff27`.
3. `Package-Challenge.ps1 -Expected 97c5440cae8cf3963366aac5d1af226dff678415 -Qualifier cav02-combat-97c5440c` passed 12/12 in 48 charged seconds. Package validation reproduced the exact tested DLL. Log `package-97c5440c-qualification-1.log`, SHA-256 `538d1ff5d5766366d2a807178bc65a0e7d1bf3135caa7255026725743152bdeb`.

| Artifact | SHA-256 or identity |
| --- | --- |
| `artifacts/KingmakerMountedCombat-0.2.22-cav02-combat-97c5440c-diagnostic.zip` | `dd2b52d735880b9ebe10f5d36ac46a0ee7c136968cc4af94cd2a29313fe20daf` |
| Adjacent `.zip.manifest.json` | `e400cc5de2eb74a6a7ae53055c1626fb4bfa006d65b379e4d195da323cb9beba` |
| `KingmakerMountedCombat.dll` | `68b4ec29b4465ca66c87665ccfe3a0207178b0f632e5b72200685034e3ad082b` |
| Module ID | `d1386a82-0f22-485f-8aa5-e24a13edaee0` |
| `Invoke-KingmakerRuntimeScenario.ps1` | `a7c24fb3bd5dad2cbe69db9806f582a6364dae388dbbf898c83ae7cffe79f191` |
| `CavalierCombatFixture.ps1` | `54f3317c630d59b8bd0fd5f472b2c5d6714cee8b32ee5d6eb276a53b2868e37b` |
| `Test-RuntimeGameResult.ps1` | `a7c21385816501deaa92498bea59d548137bccb90ba17803df0547c3760a24dc` |
| `Test-RuntimeResult.ps1` | `c30101e89a26cdad882e72649211597ea94683ba68c3bfec31be6a55eee0a609` |

All seven commands used the full guarded launcher in Windows PowerShell 5.1 with `-WhatIf`, the package above, the matching scenario, run ID and display plan below, `-PersistenceSourceRunId cav02-foundation-horse-01` and `-ExpectedPersistenceSourceSha256 eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba`. The run-specific logs, SHA-256 digests, completed ledger entries and purity verdicts were rechecked. No launch, deployment, run evidence directory or transaction was created. The ledger entry suffixes use the common prefix `cavalier-sprint02-20261214:`.

| Run ID | Scenario | Display plan SHA-256 | WhatIf log and SHA-256 | Entry suffix | Seconds |
| --- | --- | --- | --- | --- | ---: |
| `cav02-challenge-rules-02` | `cavalier-challenge-rules` | `8d61ad6d5e91530f7e1c8eb486f90b41d2c57ea0eed32b6fcb6e6db05f238079` | `whatif-rules-97c5440c-02.log` `3f09ef5fa305d3f52b80d8fbf55ab6d3920dec5790a841ae93305818403d45c0` | `20261215T060115322Z:63508:4e852147` | 50 |
| `cav02-challenge-life-02` | `cavalier-challenge-life` | `18c42cdf54d4db13a9d9b95d97ee263e0ab11ba3cd8131598deb24666a9ce38d` | `whatif-life-97c5440c-02.log` `398293c290b68fb8badb6e707c95bdad36df6c07f98c302b3f3f8c45c7691581` | `20261215T060215145Z:48792:091ef1e8` | 34 |
| `cav02-demanding-l11-01` | `cavalier-demanding-eleven` | `9a46389a3e28ec274127046c217dbd7dd32edd63f8cf86f733f036eeea6039d8` | `whatif-l11-97c5440c-01.log` `c9315093d6c84892f216cfc0177d1421011b3301e11356aca041375ee6356c0c` | `20261215T060257926Z:39924:668b1909` | 34 |
| `cav02-demanding-l12-01` | `cavalier-demanding-twelve` | `7b744fd7ee3159aea6eb63fd82d4b7a23176b1cbaa92939c79619b511b8b5275` | `whatif-l12-97c5440c-01.log` `ea31077857ed4a5fe0682c3120503373acd23735f197beb4d857d6d2330b4d31` | `20261215T060340999Z:42280:8e189f9e` | 34 |
| `cav02-demanding-overlap-01` | `cavalier-demanding-overlap` | `25dc86022663fefc67c6120d4914190a45a60a15f3df97a3a54af5b3504dd9cc` | `whatif-overlap-97c5440c-01.log` `f53fe588dcdc42893b8755c2659cce853909ea90185e4ad16a117d750e2dca4f` | `20261215T060423101Z:32400:49b09dde` | 34 |
| `cav02-challenge-mounted-02` | `cavalier-challenge-mounted` | `d682a7b809abc9e41632fb14b4e6962b6867ce574543f81d666fcba73fcd8fab` | `whatif-mounted-97c5440c-02.log` `e4adbbd77397c187dd31ef9eea48197a4203a0138a823a9d3ab62d40213f5bc5` | `20261215T060504751Z:41336:24e3eb8d` | 35 |
| `cav02-challenge-types-02` | `cavalier-challenge-types` | `a750ef3d47188377f4aea09f881ded4a29431b53872f8580c35119fa213b2a5d` | `whatif-types-97c5440c-02.log` `ce3453186a7f9bda0afc175a017abcf03ccf18f3261f521f853fae6ff30605ad` | `20261215T060546915Z:7660:1760f2ef` | 34 |

As of 06:07 UTC on 15 December, 75 entries are settled, 57 completed and 18 failed. The cumulative charge is 7,427 seconds, 123.78/240 minutes, leaving **116.22 minutes** through the unchanged 19:00 UTC deadline. At handback there were no Kingmaker processes, KMC builds, active entries, transaction locks or shared compatibility lock. Both DATA windows returned to Gun Chemist for the c10 rechecks and c11 build. Waking Rune keeps priority.

Independent review of `97c5440c` is pending for the affected live selections. Once accepted and the lane is returned, verify the current guarded preflight and run `cav02-challenge-rules-02` first on these exact artifacts, then life-02. Assess any shared failure before L11, L12 or overlap. The mounted and typed selections have one remaining attempt each. Preserve the L5 and demanding-mounted batch identities. Seven runs at 109–216 seconds would charge approximately 13–26 minutes and leave 90–103 minutes before any extra remediation. All changed-source native evidence and final C02A acceptance remain outstanding.

A read-only 02B event map and test plan are retained at `analysis-cache/cavalier-sprint02-20261214/charge-event-plan-97c5440c.md`, SHA-256 `a54d1a78bf5189aa805fcf9d0fc20d26f7350c072cb1c058e5ac26279934bc7e`. No 02B code or branch was started.

## L11 recovery review, 15 December 2026

**Hold both DATA windows.** Pro accepted the frozen 97c5440c correction for execution. The following launches all used that exact diagnostic ZIP, original readers, the earlier seven declared WhatIfs and the same unchanged foundation Manual. Before use, the 18 recorded hashes, seven ledger entries and frozen checkout were verified. Each launch verified the session display and protected preferences as matched at 1920×1200. Every earlier failure stands.

| Native run | PID | Raw / final | Ledger seconds | Request SHA-256 | Raw SHA-256 | Final SHA-256 |
| --- | ---: | --- | ---: | --- | --- | --- |
| `cav02-challenge-rules-02` | 50216 | PASS / PASS | 163 | `acb539af599dbf67758bff7744983f6e48d01274a77e7a30b3853bbd9ed6d8ee` | `8d728579634d218ca1af27129ee74a893aef6f59191bacebdffb9e4e7d1f40be` | `920aedf81618100ef04157fe5964682ad436a4f8e327ccdcb22c4b2677ec9015` |
| `cav02-challenge-life-02` | 54644 | FAIL / FAIL | 139 | `af9c385d95b580aaa3888e78b3cc4587b96608e1b2216ec8d45abb19ab5af386` | `3aaea8483b70f3ef22f9c17d9541dbd0198a61d9008fea9eb41c8e43a2648ff3` | `221b2d29da89f002a0e3a409381e8a1616b54c68739d2f3dea671235c347b711` |
| `cav02-demanding-l11-01` | 19820 | PASS / FAIL | 138 | `8bb8f254eb5155f8342355c2862b8507f7a022d093efa7f4f1a625383e3d63ab` | `7b7889d0d364e52e7d020e07e01026d88a25076738565e2970873364fe468c86` | `cb05384bacd42e0728fc23337b6fff63c44c14689db260157d774ad51a5876c4` |

- Rules passed. Six refusals, eight ordered attacks, +5 own marked melee and opportunity, no ranged, Horse, ordinary or bystander damage transfer, −2 incoming AC only from the bystander, native rest back to 2/2. Order frame 1082 equals the opportunity frame.
- Life exhausted its second attempt. The primary went from 11 HP to 1 by labelled preparation. The native 30 damage hit, attributed kill and TargetDead closure occurred at frame 841, with order completion and direct death at 867. The run timed out between direct death and a confirmed conscious revival. No recovered, unconscious, second-cast or later-death evidence. Preserved Unity log SHA-256 `8ca46b7119d568066310ab442ba2974d201e01901b71f074130497ff91a05d24`.
- For both L5 attempts the original readers independently verified the recorded outcome. The live inventory checks matched the pre-run Mods and saves, cache and settings exactly, with one isolated input, one admitted load, no writes, no game or lock before the next attempt.
- L11 raw gameplay reports a spent-swift refusal at frames 666–667, another paid cast at 845–846 and eight unpenalized attack samples from 969 through 1857. **Final FAIL**. The transaction reader correctly refused absent no-save proof. No acceptance credit for a completed L11 run. The original final receipt must stay failed even after recovery.

### Decision needed before restoring the L11 profile

Review only `482fa9a6..52fa93defa2d519810bda35bc4e61381322f844e` for guarded recovery. The separate reader correction `482fa9a6207abb17297151acdd93e89a9b6f8364` belongs in the consolidated code review. There was no rebuild or change to the frozen runtime.

At launch the attributed receipt shows remote 1920×1200, logical 1536×960. LocalSessionManager recorded a disconnect at 13:26:56 UTC (17217) and reconnect at 13:27:29 (17221) inside PID 19820's game observation interval 13:26:44–13:28:17. The postflight inspection saw the console at 1920×1080, logical 1280×720. Of 66 PlayerPrefs keys, only the DWord height 1200 → 1080 and the two Unity session binary values changed. The binary resolution index stayed MAA=. A session transition is confirmed, the precise write instant is unknown. The ordinary guard correctly refused this unpaired delta. UMM Params.xml remains at native startup state. The original transaction lock is held. The combined transaction already reports restored, and fresh live inventories match the exact original Mods and protected saves. No subsequent game launch, registry edit, manual lock operation or display adjustment.

| Bound input | SHA-256 |
| --- | --- |
| snapshot | `85543d5e7e19bae8e23fc412efba29c488ad052ea0922d7ff29790b4e8ec14ef` |
| display | `f58255825e68b306d0ca989bc4d13adc6025c17c10c6fc32d008248befe73f53` |
| orchestration | `eff27767c5942dee1f0d88f226f880e86fd935ab40ad36ad46346525ff35402a` |
| inventory | `54b5368e3468861c4dacc0b933e7046e103d3cc72753332f9e6e22d87f8456d3` |
| cache | `663df6ccab05897dbdb1341e797a4c19c106a3e82477434a0b98ed3abac62c26` |
| previousParams | `d5985a921f303a92cad04b3be03e31977e11886f96ecc5e2ab6d12af3a489e2a` |
| params | `c92d8a52f615560f2a6b4714b1473c752c032267489a8101edf09a55c9e985aa` |
| previousPrefs | `819224c99986016f06aeebb837c3f1ef5b3af4bc3124c7f73de7119e0adefe05` |
| prefs | `f451283536f85250150817472ae1fc8aa43cf9630c41782f068dfc59ce70cb07` |
| Preserved Unity log | `001f88f2498496a142494f632627d8c4c0cd44e5ef496b6cb431c7b419cdb4f9` |

The change admits only this failed run in the existing post-transaction recovery path. It verifies the exact matching receipt, request, snapshot, settings before and after, attributed orchestration, raw and failed final, isolated inventory and cache receipt. It checks the three exact typed changes again under the profile lock. All regular settlement and paired console rules remain unchanged. No new writer, replay, stale-lock bypass or broad display exception.

Read-only live admission selected exactly those three deltas. Eight mutations were refused, including ordinary settlement, another attempt, bad or missing receipt, foreign token and changed height, index or full input. Settings verified unchanged. Isolated Test-CavalierDisplay 31/31, Test-CavalierPublicationProfileProtection 46/46, Test-CavalierProfileRecoveryEntry 5/5. Recover-KingmakerRuntimeTransaction -WhatIf passed purity with the lock intact. The actual profile WhatIf must follow transaction recovery, because the original lock cannot authorize post-transaction profile restoration.

After independent approval, recheck the lock, settings, inventories and no game. Use only Recover-KingmakerRuntimeTransaction.ps1, then Recover-KmcPersistenceProfile.ps1 -AfterTransactionRecovery with the four exact pins above, first WhatIf then confirmed execution. Independently verify the recovery receipt, original settings and cache, Mods, saves, no game and no lock. Coordinate handback before another launch. No further live work if any check differs.

Ledger entries 76–83 in order, with prefix `cavalier-sprint02-20261214:`. Rules `20261215T131915133Z:45624:7f7512a5` 163 s, life `20261215T132239095Z:38308:82e989c5` 139 s, initial chronology tests 323/323 10 s, L11 `20261215T132601042Z:53720:b97135ab` 138 s, extended chronology tests 328/328 8 s, read-only admission 2 s, isolated profile checks 38 s, transaction recovery WhatIf 4 s. Total 7,929 s used, 107.85 minutes remain. Deadline 19:00 UTC unchanged.

## Contract evidence at the L11 hold

This is a partial acceptance map. No final 02A acceptance, 02B implementation, merge or release is claimed. The following keys distinguish the exact gameplay builds. Package paths are relative to DATA's lab `artifacts/`. SHA-256 values identify the actual ZIP and DLL. Reader and recovery changes after R are separate.

| Key | Source | Diagnostic ZIP | ZIP SHA-256 | DLL SHA-256 |
| --- | --- | --- | --- | --- |
| P | `e081b195e31df942a475d9a8926599a3c428de6d` | `KingmakerMountedCombat-0.2.22-cav02-combat-e081b195-diagnostic.zip` | `74b019f5b4ec80ab8c63d8e5d62e8534698c9487826beb116fac7c164ce49558` | `80bd91e02c17260130ea0b435e6b54edf8a21ab38570dc1754d344895c4701d4` |
| R | `97c5440cae8cf3963366aac5d1af226dff678415` | `KingmakerMountedCombat-0.2.22-cav02-combat-97c5440c-diagnostic.zip` | `dd2b52d735880b9ebe10f5d36ac46a0ee7c136968cc4af94cd2a29313fe20daf` | `68b4ec29b4465ca66c87665ccfe3a0207178b0f632e5b72200685034e3ad082b` |

The focused checks below refer to `scripts/Test-CavalierChallenge.ps1` (rule and ledger tests), `scripts/cavalier/CavalierProbe.cs` (compiled graph, cost and command guard checks via Test-CavalierChassis), and `scripts/Test-CavalierChallengeFixture.ps1` (synthetic receipt admission and mutations). The first two exercise product behavior and adapters. The third exercises evidence validation. For P and R, run labels omit the prefix `cav02-`. The qualification sections above bind the original readers and command lines. File names for the implementation are under `src/KingmakerMountedCombat/Domain` or `Integration`.

| Contract and requirement | Production implementation | Focused evidence | Native result and limitation |
| --- | --- | --- | --- |
| C02A-1 daily uses and rest | CavalierChallengeRules.DailyUses, NativeResourceAmount, CavalierChallengeBlueprints resource class and step fields | Formula and native amount checks at L1–20, compiled resource shape, grant and rest mutations | R challenge-rules-02 PASS through L5, two uses before cast, one at exit, two after native rest. R demanding-l11-01 raw four uses, failed settlement. L19/20 awaiting types. |
| C02A-1 class levels and respec | CavalierProgressionTable, class-bound resource, GetClassLevel in CavalierChallengeComponents | Level table, grant, class identity and overlap respec receipts | Native L12/Fighter 1 balance and actual retraining pending demanding-overlap. |
| C02A-1 legal swift and daily expenditure | CavalierChallengeBlueprints Swift ability and AbilityResourceLogic, CavalierChallengeLogic.CanTarget and Begin | Probe ChallengeChecks, cost-shape corruption, guard checks and command/debit mutations | P challenge-spent-01 PASS. Command 166053632, one act, native swift setter 0 → 5.96515846, one Spend, 2 → 1 and one owned mark. Both earlier narrow failures remain FAIL. |
| C02A-1 invalid, canceled and unavailable commands | CavalierChallengeService.MayChallenge and ShouldInterrupt plus stock targeting and action checks | Rules refusals, compiled pre-act guards, negative cooldown, resource and event cases | R challenge-rules-02 PASS for self, friendly, hidden, canceled, duplicate and replacement. R demanding-l11-01 raw only, 3 uses during otherwise legal refused command, swift still positive at finish, later paid 3 → 2. Unconscious and exhausted-pool native refusals unobserved. |
| C02A-1/2 ownership and replacement | CavalierChallengeLedger, LiveMarkOf, CavalierChallengeMark and EndOwn | Ledger rejects duplicate owner, probe verifies delayed old deactivation leaves successor intact | P paid mark and R refusal to replace a live mark PASS. R L11 recorded removal and new paid mark in failed transaction. Two actual casters and separate targets pending. |
| C02A-2 marked melee, opportunity and exclusions | CavalierChallengeBonus on RuleAttackWithWeapon, DamageBonus, rider and mark identity | Melee, weapon category, area, other-actor and pet exclusions, order attribution tests | R challenge-rules-02 PASS for +5 own melee, +5 eligible AoO, no bonus on own ranged, own other target, Horse or ordinary attacker. Native splash and second creature pending types-02. |
| C02A-2 incoming AC | CavalierChallengeBonus on RuleCalculateAC, CasterArmorPenalty | Marked vs unrelated attacker checks and exact source mutations | R challenge-rules-02 PASS. Marked incoming attack has zero penalty and bystander attack has −2. |
| C02A-2 end of combat, death, recovery and loss of consciousness | CavalierChallengeMark combat and life events, CloseDeath, ledger ReportDeath and CloseOwned | Ledger close reasons and killer attribution, lethal command and life event chronology tests | P spent and R rules PASS for combat exit and zero marks. R challenge-life-02 FAIL after native killing roll, credit and closure. No proof of post-revival attack, unconscious closure, suppressed later credit or recovery. Both life attempts exhausted. |
| C02A-2 mounted attribution | Same rider-bound weapon handler, existing mounted scheduler and rider/Horse attack routes | Exact pair generation, roll subjects, control requests and final counter reconciliation | P challenge-mounted-01 FAIL after rider +5. R challenge-mounted-02 pending. On-foot pet exclusion alone cannot establish mounted delivery. |
| C02A-3 below and at threshold | CavalierChallengeMark incoming AC, actual class level, capability, hostility, consciousness and engagement, DemandingPenalty | Supplied threat sets at L11/12, eight-event reader with loss, return and incapacitation controls | R demanding-l11-01 raw no penalty in all eight samples, final FAIL. L12 native application, departure, incapacity and recovery pending. |
| C02A-3 two sources and independent cleanup | Per-source buff identity, ledger SourceOf and CloseOwned, DemandingPenaltyFor cap | A-only, both, neither and attacker exemptions, survival of other buff, split-target mutations | R demanding-overlap pending. No native proof of capped −2, independent exemption or retained B instance yet. |
| C02A-3 persistence and supported invalidation | Native AbilityResourceLogic, session mirror reset, CavalierChallengeMark.PostLoad and deferred removal | Reload identity, grant, archive, zero-native-buff and zero-ledger checks | P challenge-spent-01 and challenge-reload-01 PASS. One fresh post-combat Manual, same rider/Horse, 1/2 uses and zero marks after fresh process. A save with an active mark was never admitted. No active-mark cold observation is claimed. |

### Independent reader replay

PRO-02A-01 at `482fa9a6207abb17297151acdd93e89a9b6f8364` orders the four drivers' phases. It accepts equality at real same-frame boundaries, keeps the kill and first closure within roll through observed death, and checks order completion separately. B has already paid in the A-alone threat phase. The separated-target cast follows the last shared-target order. L11 attacks require the replacement paid cast. Tests include both installed swift writers, same-frame controls and the impossible life and L11 timelines.

Entry 84 (11 seconds) replayed the exact 11 pinned request/raw/final triples with their own diagnostic packages under the revised readers at records commit `9078d702`. Both narrow failures and the four first P failures remained FAIL/FAIL. P spent and reload and R rules-02 remained PASS/PASS. R life-02 remained FAIL/FAIL. R L11 raw still passed. Its final FAIL was again refused for missing save protection. Nothing was rewritten or rerun in Kingmaker.

## Life correction for review, no further attempt authorized

The native result is still **FAIL**. The preserved life-02 receipt ends with `directDeath` and no `revived` sample. It establishes direct killing damage, native kill attribution and closure. No post-resurrection HP, awake membership or state transition was captured. The cause of the stalled wait is unresolved.

[Source 3c2a5e0a](https://github.com/howardreith/KingmakerMountedCombat/compare/9078d702...3c2a5e0a) changes only the life fixture, its target service and evidence checks. The installed two-argument UnitDescriptor.Resurrect (06001F11, implementation 06001F13) resets final death and damage and raises IUnitResurrectedHandler. Consciousness reads the separate UnitLifeState. BaseUnitController.Tick (0600910B) selects AwakeUnits, SleepingUnitsController.ShouldBeSleeping (060090B2) checks in-game presence before wake time or Sleepless, and UnitLifeController.TickOnUnit (06009162) drives SetLifeState (06009164). These are contract observations, not proof that a particular field caused the timeout.

- Capture pre-call, synchronous return, exact resurrection event, latest waiting state and the native transition from Dead to conscious. Fail on a different subject, impending destruction, a missing callback, a remaining final-death flag, nonpositive recovered HP or a stale ledger.
- After genuine health recovery only, return an inactive subject to the encounter if necessary and call native Wake on the same registered, run-owned target. Require the same group, faction, blueprint and object throughout. Wait for native consciousness and view. No direct life-state assignment, ForceUnitConscious, second target substitution, replayed action or injected Challenge.
- The fatal hit dealt 30 damage, while this skeleton started with 11 HP. A second ordinary hit could kill the revived control before the final unaffordable-target check. Require zero temporary HP at death and revival, then acquire the existing 128 temporary HP lease only around the unmarked attack. Require release and consciousness before continuing. Keep the Mammoth, its own dying interval and the later-death control independent. The risk of a second kill is separate from the earlier timeout.
- Review the new callback and ownership checks, conditional reactivation and temporary HP scope. The correction does not change product behavior, identify a proven root cause, or authorize a third life launch. That selection needs a separate allowance decision, review and new qualification before any additional evidence can be collected. Neither exhausted narrow fixture may be repeated.

Offline Windows evidence on source `3c2a5e0aa0b8dc77c88fece72eb6aebacdf74686` in detached worktree `kmc-cav-02-life-3c2a5e0a`. Test-CavalierChallengeFixture passed 348 checks including the new callbacks, phase boundaries and lease mutations. The first Build-Local invocation passed Validate-Source 159/159 and then failed because the new checkout lacked the ignored LocalGamePaths.props. The second used the unchanged source, byte-identical machine configuration from the review checkout and -SkipSourceValidation. It compiled Release against the pinned inputs. DLL SHA-256 `117be35b0256955bc70c71ba8de9e2129e65a5155f9e05ca6ca755c40b6cabfd`, MVID `9c2cdfd0-39a7-4e7d-972d-681426fbafdf`. Components passed 1667/1667, Test-CavalierChallenge passed 67/67 rules and 34/34 compiled adapter checks. No Candidate gate, ZIP or launch for this build.

| Local log under analysis-cache/cavalier-sprint02-20261214 | SHA-256 |
| --- | --- |
| life-offline-3c2a5e0a-1.log (FAIL) | `8c7034f54149cd8c79892c3fb41883fe4113096010d56420d077cef0cca6fef9` |
| life-offline-3c2a5e0a-2.log | `395f4dc725fec267189b32214131fd64397ea907c9471cddc66e0851ceb6cfe2` |
| life-components-3c2a5e0a-1.log | `1707455702a1625e9d298a3dbbe0a80a851d446115990245bbd41235bae9316a` |
| life-challenge-3c2a5e0a-1.log | `ba4bc7068aa39b15c32111eca8475502633f56c63dd58bdecbe5d464cac63b76` |

## 02B preparation, before production work

Two pre-implementation test inputs live beside `charge-event-plan-97c5440c.md` in the DATA analysis cache. No 02B production change or branch has been created.

| Lab file | SHA-256 | Verification |
| --- | --- | --- |
| Test-CavalierStrikeContractMap.ps1 | `fbd535de32cc250945d5a90f2783d82ed07d8359a60de530deb89d675c9b8624` | 14 metadata contracts against the installed Assembly-CSharp.dll and frozen R DLL. Both hashes and MVIDs checked. |
| CavalierStrikeCases.ps1 | `1e148a94790455625c72dd76cb6eee1c52327238238ebab24b763b6d8868c7d6` | Inventory verified for 144 modifier coordinates and 28 order sequences. These are expected inputs, with no claim of feature behavior. |

Implementation sequence once Pro has accepted the complete 02A source H and evidence at records A:

1. Verify H is an ancestor of A. Create `codex/kmc-cav-02-strike` from H, target the frozen #96 branch at A and keep both PRs in draft. Bind only the reserved Charge.Feature identity at Cavalier 3 through the existing private progression, registration, UI and removal contracts. Include loss on retraining. Use the charter's Test-CavalierStrike.ps1.
2. Extend the established ChargeOwner. Bound eligibility to the exact active rider, mount, target, pair generation, shell, context, command and mode. Require queue membership and scheduler confirmation. Keep payment at the native shell. Test the existing post-enqueue fault and compensation before relying on admission.
3. At the rider action, require the current weapon rule from UnitAttack.LastAttackRule and the exact roll's backlink. The weapon's AttackRoll is assigned **after** that roll returns. Native OnTrigger (06007173) dispatches AC, then one attack-bonus calculation at 01BD before assigning AttackBonusRule. Bind any extra +2 to that one bonus instance and consume on the first committed melee roll, hit or miss. The subsequent critical confirmation reads the stored total plus its existing confirmation bonus. No second charge award, damage adjustment or multiplier. Preserve the existing defense transpiler and other rule subscribers.
4. Observe the precise charge fact at creation before activation. Scope the AC exemption to the stock AddStatBonus instance and its own modifier. Check native and extended CotW component layouts separately. Preserve the independent context AC, Challenge's bystander penalty and unrelated effects. OnEnded may hand the original buff to native duration. Retire the attack effect independently, observe AC until exact expiry or removal, and cover rejected handoff, replaced owner and cleanup faults.
5. Exercise L2, L3, ordinary mounted, L3 on foot, paid and unmarked riders, and combined L12. Cross real time and both turn-based initiative orders with hit, miss and both confirmation outcomes. Check an intervening opportunity, unrelated or nested preview, Horse, Pounce and duplicate query. Revoke on illegal or blocked start, invalidation, interruption, target or command switch, dismount, death, replacement, load and mode change. Compare stock treatment before and after commitment. Each later ordinary attack must be clean and a fresh eligible order must get its own single contribution. Verify one native payment, one mount path, no rider path, no new preparation, no refund and no duplicate attack using the existing Sprint 7 trace.
6. Retain Test-ChargeBuffSurface, Test-ChargeBuffContracts, Test-ChargeOwnershipContracts, Test-Sprint7ChargeAdmission and Test-Sprint7ChargeReaders alongside Challenge, paired activation and the affected lifecycle checks. Rebind compiled metadata checks at H and qualify and review the actual 02B candidate before gameplay.

### Ledger and lane at entry 90

Entries 84–90 charged 11 s replay, 8 s life tests, 1 s charge metadata, 40 s failed build, 40 s corrected build, 4 s components/adapter and 0 s vector inventory. The 90 entries total 8,033 seconds (133.88 of 240 minutes used, **106.12 minutes available**). All 13 launch entries match their run IDs, transaction tokens, restored combined phases and recorded final verdicts, including failures (1,738 charged launch seconds). The L11 profile is still blocked independently of its restored combined phase. No allowance reset. With a 138–163 s recent launch cost, budget about 12–16 minutes for four queued cases and a possible second L11 attempt, before new failures or requalification. The standing deadline is 19:00 UTC on 15 December.

Gun Chemist returned its offline-only build window at 13:52:44 UTC. The original KMC runtime lock and hold remain. Once approved and independently verified, return both windows for Gun Chemist's single-item observation, subject to Waking Rune priority. Reconfirm lane, active display, budget and plan before L12 and overlap, then mounted-02 and types-02. Use only the qualified 97c5440c package for those selections. The L11 failure counts. Any second L11 needs its own declared run-plan pin and full WhatIf. Use a stable admitted session. Never change the display to make it fit.

## Recovery and additional attempts authorized on 15 December

Pro accepted recovery source `52fa93defa2d519810bda35bc4e61381322f844e`, accepted the separate life correction `3c2a5e0aa0b8dc77c88fece72eb6aebacdf74686` for qualification, and closed PRO-02A-01. The eleven original replays and every earlier failure stand.

The four operations in [the recovery packet](#l11-recovery-review-15-december-2026) completed from the exact detached recovery source. Before execution I rechecked the original lock, transaction, snapshot, current settings, display receipt, Mods, protected saves, profile and cache inventories, game absence and the four reviewed pins. Both guarded WhatIfs passed before their respective confirmations. The named transaction was recovered first, then the profile with `-AfterTransactionRecovery`. No manual file, registry or display edits. The recovery receipt at 17:47:06 UTC has SHA-256 `52937e68e907b49740ce1d6d5d7ea512507dcf81d7f5f2a53a5daa8cb857fa7c`. Independent readback matched the original UMM Params.xml, PlayerPrefs, profile, cache (zero changes), Mods and protected save inventories. No game, lock or active authorization remained. Raw and final result hashes were unchanged. **L11-01 remains raw PASS and final FAIL.** Both windows went to Gun Chemist for its single-item observation and were explicitly returned after verified restoration.

The existing `demanding-mounted` batch retains the same five scenario keys on R. Pro authorized `cav02-demanding-l11-02` as the second L11 attempt. Its full WhatIf passed in 146 s, entry `20261215T175134023Z:63864:eddfaccb`, log SHA-256 `519f885679ef64ba02c260e072a47711cba47c64d96658df736541d5a0cce0f7`, display plan `255eddb34101cf8df73b7d328c6eec186fbb207f05e649f72ff223f5487e7a28`. The other four R selections retain their own qualified plans. All use the foundation Manual `eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba` through the isolated route.

**One additional life selection only.** Pro expressly authorized `cav02-challenge-life-03` on the changed revival experiment, separate batch `cavalier-sprint02-20261214:life-revival`. The two earlier life attempts failed. No fourth selection, further narrow L5 attempt or budget extension is authorized. [228bf2c1](https://github.com/howardreith/KingmakerMountedCombat/compare/fe65b20b...228bf2c1) adds that one ID to compiled admission, request validation, display and evidence admission (PRO-02A-02). The recovered attack must be melee and non-opportunity with a typed hit result (PRO-02A-03). ObserveRoll samples the modifier lists at RuleAttackRoll on a hit or miss. A miss supplies no evidence of delivered damage. Positive and negative synthetic checks passed 374/374, including foreign source, candidate, plan and scenario controls. The independent Mounted Combat reviewer accepted exact source `228bf2c18dc0b9a87f0eea0bbfceb6e8777f2ac9` against `fe65b20b` for qualification after read-only review. The earlier 3c2a5e0a offline evidence remains separate.

## Threshold and overlap results on 97c5440c

These are new observations on R, with the original readers from R. The launcher and separate settlement check verified snapshot identity, settings and profile, zero changed caches, restored Mods and protected saves, one isolated input, one load, zero writes and no remaining runtime lease. The stable remote session matched the reviewed 1920×1200 physical and 1536×960 logical display before each launch. All three used their own scenario plans and the exact qualified package.

| Native run | PID | Raw / final | Ledger seconds | Request SHA-256 | Raw SHA-256 | Final SHA-256 |
| --- | ---: | --- | ---: | --- | --- | --- |
| `cav02-demanding-l11-02` | 36568 | PASS / PASS | 135 | `d30bb11ecc5ff98d6ff942c06f3d39f90956f1f76ba576d7fac8cc0105203b9c` | `3a8bb459a1df30035885c380fa67798981b0acbb01008a1bca577a11c11474df` | `94da7dc76e3d9f27a1202303153890928e9b3b370fd6ae0709d155863c26b9ca` |
| `cav02-demanding-l12-01` | 43348 | PASS / PASS | 122 | `e7eea7966800e1abc0b3586db32e808b531cb1b03e4d6867fd5aebc5ffc8bff1` | `0e06389fb82a3daf6dec9f99124de4cb9757dfeb0454af8dbdb366e7e0574562` | `92b70483f523a3dfdef1eac7104e62f1a57a90e63ab3e4778d1adda49140e8ed` |
| `cav02-demanding-overlap-01` | 16068 | FAIL / FAIL | 133 | `8258d69b4ee0c1538bb486ab70a589c9ad67f6a1ffd040c7b39f5f7450a9ae79` | `235e32ff73de73041bca6ae27fa786bb9beb2704f337994f10af38e6bcb45699` | `17321d3c9cdc1d40d11a14f263712b7c90714500fd21aff1decd4607671259d8` |

- L11-02. The first paid cast was followed by removal of its exact mark. The otherwise ready refusal at frames 627–628 retained three uses with swift cooldown 5.933816 to 5.893816 seconds. The distinct paid retry spent 3 → 2. All eight attacks at frames 946–1896 had zero Demanding penalty.
- L12-01. In order, the own, near ordinary, near Horse, distant Horse, re-engaged own, re-engaged Horse, incapacitated and recovered Horse samples showed 0, −2, −2, 0, 0, −2, 0, −2 at frames 1219–3511.
- Overlap-01. **FAIL** on retrain. Direct inspection shows different native buff identities −1076745984 and 1569313024. The A-only, both and separated attack groups had AC contributions [0, −2, −2, −2], [−2, −2, −2] and [0, −2, −2]. With both engaged each caster received the other's penalty. The shared-target ordinary attack had just one −2. B retained buff 1569313024 when A changed targets at frames 1415–1416. Only B's own attack in the last group earned +12. This is partial gameplay evidence from a failed transaction. No acceptance of the entire route follows from it.
- The run-bound Unity log in the local `preserved/` directory has SHA-256 `ae4848c93175d18c0bfd51130924d064c0e4671e0d9aa8b07bdb4ab68271e6b5`. It records a native first Fighter commit. The probe did not establish the required original-actor rebind. The selector or builder remained open at in-game termination. The external transaction still restored exactly. The receipt lacked the probe's internal errors. EddicKingmakerRespec logged entry. Its presence does not identify the cause.

### Independent overlap correction review

[4006c114](https://github.com/howardreith/KingmakerMountedCombat/compare/79e7cd40...4006c114) reserves the existing second selection `cav02-demanding-overlap-02` in the same demanding-mounted batch for the changed diagnostic. The preview must survive the selector callback before commit. Verify the same builder, controller and descriptor before filling choices and again at commit. Only the verified synchronous successor can be adopted. Capture first-commit observer state, including money, rest, Horse and callback evidence, and retain an incomplete probe on failure. A missing rebind still fails. The abort path cancels once and closes only the same owned window. The installed LevelUpController.Cancel stops that controller, while CharacterBuildController.OnHide clears the window's controller. A different owner or controller must be left alone.

The independent Mounted Combat reviewer identified a replacement-builder hazard during abort and later levels. The reviewer closed that finding on the corrected five-file diff against `79e7cd40` and accepted it for qualification and the bounded experiment. The 385 focused synthetic checks include 11 additional first-commit mutations. No production respec changes, mod removal, artificial success callback, money, XP refund or rest substitution.

### Executable Charge test adapter

The frozen 14 metadata contracts and 172 expected cases are unchanged. The local sprint cache now includes `Test-CavalierStrikeAdapter.ps1`, SHA-256 `994e35efc6dda29d182028c793cf30df3ef5d6fec6d9eac49c265c63bbd889cb`. Windows PowerShell `-CheckReader` passed all 144 modifier rows and 28 sequences and rejected 2,616 mutations. The offline adapter mode requires separate strike and sequence observers. Bind those to the actual product after independent 02A acceptance. The self-test exercises the expected deltas, including handoff AC, expiry, separate Challenge, critical, duplicate, Horse and preview controls. No charge behavior is claimed.

## Last two qualifications and native settlement

The [consolidated acceptance packet](SPRINT-02A-ACCEPTANCE.md) and [evidence index](SPRINT-02A-EVIDENCE.json) supersede the planning status above. P is e081b195, R is 97c5440c, L is 228bf2c1 and H is 4006c114. The historical review states and all FAIL outcomes stand.

### cav02-challenge-life-03 qualification

Clean Windows source `228bf2c18dc0b9a87f0eea0bbfceb6e8777f2ac9` on `codex/mounted-combat-cavalier-challenge-228bf2c1`. The first build stopped on absent ignored loader inputs after 3 s. Both local references were hash and assembly-identity verified with Get-PinnedLoaderReferences before and after copying into the clean alias. The next Candidate passed 15/15 including 1,667 component checks, 67 Challenge rules, 35 compiled adapter checks, 374 reader checks, 31 display checks, 153 chassis checks, 46 profile checks and 5 recovery-entry checks.

| Artifact | Identity |
| --- | --- |
| Candidate log SHA-256 | `e19ee5f0c5521dd2b1618e8e1a5fc15a1a00e4c1ab8d3fbe7a4d8b7fedf8227b` |
| DLL SHA-256 | `df6bae5f29f90d99788f8e5a8efe73f18a7e53de96c6e0d39dbc9932611a14ed` |
| MVID | `a5eebc56-44d3-4658-8cf9-84a4a31f21d4` |
| KingmakerMountedCombat-0.2.22-cav02-combat-228bf2c1-diagnostic.zip | `54ce9aae942eca484d31748f9aa883417400e0642d74ad87ef86e2b623b2247f` |
| Manifest SHA-256 | `486851da36d4969168c3d40969f7ba7619c9769e6e8dbf23e2ced451b35b88c5` |
| Package log SHA-256 | `b8d3d9feef23d64d42071c31fc2b7a6bc6b5b9505efd98c0e3c858276fe7c02d` |
| Display plan | `f8349c22668ea8ff367716834b45ee66e2a580db5c443da11e8ccdbd20659b56` |
| Full WhatIf log SHA-256 | `e7dcbe698d501643e27be7e406a1237766b53b924e59cee3c94d7c1e44f8b96c` |
| Full WhatIf entry | `cavalier-sprint02-20261214:20261215T182018370Z:31788:4539d59a` |

Package checks passed 12/12. SHA-256 over the single DLL stream inside the ZIP matched the tested build and manifest. Full launcher WhatIf passed in 50 s with whole-lab purity and no launch. The source and original raw and transaction readers share this identity.

### cav02-demanding-overlap-02 qualification

Clean Windows source `4006c1140a60bb2997e9d263458c8ed162cbb94e` on `codex/mounted-combat-cavalier-challenge-4006c114`. A separate missing-loader setup failure (entry 105, 3 s) is retained. The setup wrapper had omitted the cached inputs. After verifying the ignored pins in the new checkout, the combined Candidate passed 13/13 including 1,667 components, 67 Challenge rules, 35 compiled adapter checks and 385 reader controls. The lab wrapper ran Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker with Challenge, ChallengeFixture, CastingItemObserver, CavalierDisplay, CavalierChassis and Sprint4NaturalReaders focused checks. The package was generated from that exact clean alias.

| Artifact | Identity |
| --- | --- |
| Candidate log SHA-256 | `9248c252392f65342f6155edc2fb5de1e0fc4f1421a43e70b4451985c66fae21` |
| DLL SHA-256 | `0ccda7b591959763a1a1925cc05eca08eada38b9b9b85be8b4738d26698ba405` |
| MVID | `301f1b30-6e1c-45a9-9265-52f9275ea20f` |
| KingmakerMountedCombat-0.2.22-cav02-combat-4006c114-diagnostic.zip | `79f9831e1e111a0972a6602d32fe71e5da59dfd81ac27e53531d690e3a2a6003` |
| Manifest SHA-256 | `73dd3987f6f6ccd4f9baef7c12371f406fea9b4eccdc64a42196ae49da5044bc` |
| Package log SHA-256 | `37af9bccee276080fea5c4a689029b24fd47f95806452de7ca866897044d3ccf` |
| Display plan | `ef7780b2d620a1f40cf18945e8757cb7db032bbec7f6ca097da747323a525ecc` |
| Full WhatIf log SHA-256 | `51ac95a5c362bf46e58aec47a13b458dc37d0e593b7de353de31807152718128` |
| Full WhatIf entry | `cavalier-sprint02-20261214:20261215T183514535Z:29760:0196f490` |

Package checks passed 12/12. SHA-256 over the single DLL stream inside the ZIP matched the tested build and manifest. Full launcher WhatIf passed in 55 s with whole-lab purity and no launch. The source and original raw and transaction readers share this identity.

### Final four launches

| Native run | PID | Raw / final | Ledger seconds | Request SHA-256 | Raw SHA-256 | Final SHA-256 |
| --- | ---: | --- | ---: | --- | --- | --- |
| `cav02-challenge-mounted-02` | 48028 | FAIL / FAIL | 107 | `62c73d61c039bd2f44c707207a520cc9943c89bc46c7da5485ff94871526d757` | `b2dc673ccd8eb253a24ac15501b38372163f262679eda995bb4c126fb68ab617` | `db5482d502c4a817b79e8ad1b882c94e4ded81c45fc7f06fdfdd6871c3436418` |
| `cav02-challenge-types-02` | 35020 | FAIL / FAIL | 100 | `42426f4584c9fbf9e172c8394d604e7afadb0bebd91aaaaf42221915f7de60c5` | `3cdec43b263d84e285b1ffed98f6bda05ab7e0ea32441b898600c7d05664774c` | `4a05b31e829bd14f1bc9416b9f18d4265553e0870a91d0891d62936a977c4c84` |
| `cav02-challenge-life-03` | 18664 | FAIL / FAIL | 96 | `9876db51a873174fc285943a4d944aa1a0d265f6b29fe421be96a36110c33f03` | `13d45995cc5efa876b69c0efb6cdd4e1a2a58cfed153d3ad8777b3200b8db1eb` | `55ea46df8f34e38c777679ad1699a034a9eda8ba6e707bb67e56e47b58e01042` |
| `cav02-demanding-overlap-02` | 54956 | FAIL / FAIL | 102 | `136a8f34a9d5f4b78cd2ed84db1014040392b32561af67fb60b82b9d6b3cc528` | `637691f7ef854b8603dd5ff8949a61e062ca14b681bf4b4b3a4324d717d52f83` | `6d3c864a1a0ccc78e58fedb26ae2b7e1768ef21c509b745b739a0855a49da6ab` |

The same stable display (matched 1920×1200 physical and 1536×960 logical, remote session unchanged since 16:52:37 UTC) was explicitly checked before each run. All seven launches since recovery completed with independently checked transaction, settings, profile, cache (zero changes), installed Mods and protected save inventories. Each had one isolated load, no writes and one unchanged foundation input. The corresponding SHA-256 values for Mods and the protected save inventory were `d3ba94b1426495638984aef7f1cb09b523088af5cc6abb336206b5a23d00befb` and `6a8a8ad183999ba1a62a3a6494026ad6c4a72654524ab8f390b918240aaeda29`. No live lock, authorization, journal or game remained at the verified handback to Gun Chemist around 18:42 UTC.

### Retained failures and first unproven observations

- **Mounted-02 on R.** The first stock click at frame 1136 produced exactly one rider and one Horse command with no duplicates. The rider hit at 1307 with +5. The Horse's three natural rolls at 1404, 1564 and 1714 had no Challenge modifier. Both subjects stayed on generation 1. The order settled at 1778. The second stock click at 1838 ended in Interrupt before a bystander roll. The recorded terminal cause was ApproachFailed with OutsidePairRange. The first move covered 3.187 m. After four repaths, the final distance was 3.225 m with zero child attacks. No mounted bystander or incoming AC credit. The path logs do not isolate an underlying movement defect. Retained log `eb41bc017c3f36a511a1a830e7706af917301c58874bbb576887ad11be8e91a7`.
- **Types-02 on R.** The two disposable stock creatures were skeleton `63276a7a516ffbf4abc8b94d0874200a` and construct `19a8d635157d1814fb55fe270e1b5ccc`. The click resolved the construct. The marked skeleton was 1.351825 m away inside the 1.524 m radius with no other victims. Item 554760320 issued standard command −1388091904. Both start callbacks occurred at 1693. The command reached Interrupt at 0.08 s with no act, process or damage. The owned stack remained at two, was removed, and the slot was restored. No native item debit, unamplified splash, second paid cast against the construct or L19 grant follows. Eligibility at click time does not prove continued command legality. Retained log `d0347e818cc8a1c133a760e142cef6b3ce5b5014930629877be9fd9b5baa3f88`.
- **Life-03 on L.** The native kill at frame 1512 identified the exact rider, target and roll −1343430656. The direct-death sample at 1569 recorded 30 damage, −19 HP, zero temporary HP, finally dead, registered, view present, no destruction pending, outside the game and asleep. No resurrection or transition event preceded the refusal. No recovery attack, depleted-pool refusal, unconscious close or delayed death control followed. Retained log `11841dcdab368b8f54d2c91558f740155e0f185c73718f22680e5ca2a1622a81`.
- The installed module's UnitEntityData.OnIsInGameChanged (`06008341`) removes the unit and clears its group reference. Reading Group (`060082F7`) invokes UpdateGroup (`06008354`), which can create a temporary group while out of game. UnitGroupsController.Tick (`06009141`) can retire an empty group via `0600C2D7`. The old unconditional live singleton check is incompatible with that detached interval. The combined predicate did not record the first failed term or whether disposal already happened. No replacement entity or group is authorized.

- **Overlap-02 on H.** At frame 1722 the ordinary control hit on an 18. The roll had a single −2 modifier but its AC event 1862395392 had no matching `sourceThreat` sample. The first three attacks each had two source rows. The fourth case refused the gap. It did not reach the corrected retrain path. Retained log `4dc3134ea34d266eaa577698790e1ee440f6a7c0931a371c72b9d64ac779521d`.

All four routes are exhausted. No selection was re-labelled. The local log directory is `analysis-cache/cavalier-sprint02-20261214/preserved/` with filenames `output_log-<run>.txt`.

## Offline study after attempt exhaustion

The separate local worktree `kmc-cav-02-receipt-study` on `codex/kmc-cav-02-receipt-study` holds `b258d6e81d7bac766f186629604901fe177f68fb` relative to H. Read it locally with `git diff 4006c114 b258d6e8`. It was neither pushed as part of #96 nor packaged or run. All admission lists are unchanged. It carries no permission for another launch.

- Life records a detached interval without invoking the group-creating getter. Before the fatal stimulus and again on return, it requires the original singleton, the unique registered instance, exact pinned field `040054B6`, actor, faction and ownership. An empty but still registered original group can span the detached interval. A retired or replacement group is refused. The proposed change cannot guarantee a legal re-entry if the group is already disposed. The independent reviewer closed the live registry finding.
- Mounted finishes the marked order before choosing a second spawn. It checks the Horse's walkable origin, graph connectivity, position clearance and target separation without moving actors, extending retries or substituting an attack. The independent reviewer closed the disconnected candidate finding. A connected candidate does not prove a successful live approach.
- Types requires readiness on consecutive updates and retains up to 32 command boundary observations, including target, visibility, range, cooldown and count. It keeps the actual act, expenditure, secondary damage and restoration requirements.
- Overlap uses reference identity per RuleCalculateAC in the command observer instead of a single last event. Unknown AC returns no evidence. Duplicate or excessive samples fail through the observer error path. This addresses a demonstrable overwrite risk without attributing the row 109 failure to a proven interleaving. Independent review found no blocking issue. The optional 32/33 boundary probe was then added and passed locally.

Offline entry 110 (79 s) ran Build-Local.ps1 Release, 159 source checks, 67 Challenge checks, 37 adapter checks and 385 fixture checks. The study DLL SHA-256 is `a8a5efa6248b825d84d6dc3b0be1d690bbfc3e059dd8cfc12e489d5a4f1a75f3`, MVID `487b73ae-43fa-4b3f-81f8-892a95fb781b`. The extra test-only control used that same verified DLL and passed 38 adapter checks (entry 112, 1 s).

### Ledger and final verification

The seven new launches were entries 92, 94, 95, 102–104 and 109. The index ties each to its own qualifying WhatIf. Entries 91, 101 and 108 are the three new full WhatIfs (146, 50 and 55 s). Entries 93 and 96 charged 13 and 10 s for focused reader tests. Entries 97–100 and 105–107 cover the two retained setup failures, Candidate gates (369 and 300 s), the Charge adapter self-test (2 s) and packages (59 and 47 s). Entries 110 and 112 cover the offline follow-up. Entry 111 (8 s) rechecked the exact request, raw and final hashes and original packages and replayed both readers for all seven new launches at `fcb416ce` with unchanged H scripts. L11-02 and L12-01 remained PASS/PASS. The five failed runs remained FAIL/FAIL. The original eleven outcomes remain as recorded under PRO-02A-01.

Ledger `cavalier-sprint02-20261214` has 112 settled entries, **9,973 s used (166.22/240 minutes), 73.78 minutes remaining**. The 20 live entries account for 2,533 s with six final passes and fourteen final failures. The 33 launcher WhatIf records include two failures. The validation balance supplies no extra attempts. Deadline remains 19:00 UTC on 15 December. Keep the class hidden, #96 draft and 02B unstarted pending independent final 02A acceptance.

## Owner correction batch declared 15 December after entry 112

Pro reviewed H `4006c114` and A `15ffd9be` and closed PRO-02A-01 through -03. Six final PASS and fourteen final FAIL stand. L11-01 recovery remains complete. No preceding selection will be rerun. The deadline is extended to **16 December 2026 at 19:00 UTC**. Same ledger, 240 minutes, 9,973 seconds spent and 4,427 remaining at resumption. No reset. Waking Rune confirmed no reservation and retains priority. Gun Chemist confirmed both windows were released. Recheck before every protected operation.

Batch `cavalier-sprint02-20261214:correction-20261215` has the following owner limits. Only first slots are declared in the compiled candidate below. A contingency requires a failed predecessor, diagnosis and changed experiment with separate review and qualification. Stop a route on PASS. Unused slots expire with time or budget.

| Scenario | First | Contingency |
| --- | --- | --- |
| cavalier-demanding-overlap | `cav02-demanding-overlap-03` | `cav02-demanding-overlap-04` |
| cavalier-challenge-mounted | `cav02-challenge-mounted-03` | `cav02-challenge-mounted-04` |
| cavalier-challenge-types | `cav02-challenge-types-03` | `cav02-challenge-types-04` |
| cavalier-challenge-life | `cav02-challenge-life-04` | `cav02-challenge-life-05` |

The optional fifth selection `cav02-challenge-consciousness-01` is reserved only for a separately reviewed living-target experiment if the group cannot survive safely or revival stalls. It cannot earn resurrection credit. All use the existing exact foundation input and guarded isolated path. No active-mark save. No new attempt for any other route.

### First correction candidate

Verified direct ancestry of local study `b258d6e81d7bac766f186629604901fe177f68fb` from old H, inspected its six-file diff and applied that delta on top of A. The resulting `bb1aea7026dfb8d103fb44f2a173ed8b512375d4` includes these further edits. Independent local read-only source review accepted it for qualification and the four first attempts after gates. No production or ordinary save behavior changed.

- **PRO-02A-04.** Among the explicitly admitted overlap IDs only 01 uses the legacy reader. Every other ID requires first rebind and terminal proof. The new case repeats the full 02 mutation set, including first-commit accounting, plus missing first commit, original identity and usage failures. A command-local 32-event store matches the roll's AC rule by object reference. AC refusal, absence, different reference, duplicates and capacity have distinct diagnostics. The compiled controls use two native AC rule objects with the same actor and victim and different threat states.
- **Mounted.** After the first order settles, choose a clear point from the Horse's current position. Sample connected, walkable approach points and an endpoint outside body overlap but inside both native melee plans' range. Check the actual bystander again at click. The native order still decides path and attacks. No change to movement, retries or reach.
- **Types.** The installed UnitUseAbility.OnTick (06002734) rechecks targeting before acting. Interrupt at offset 0134 is possible but the old 0.08 s observation did not establish its caller. Require readiness on two updates. Capture the bound command, item, process, animation and target, plus the native end callback and bounded assembly call sites on a pre-act end. If already ended synchronously on click, attribution fails closed.
- **Life.** In the installed module, 06008341 detaches the actor and clears its group. Group.Empty (06002416) counts membership, and 06009141 with 0600C2D7 removes and disposes empty groups. UpdateGroup (06008354) can obtain a new same-ID instance through 06009140, or create an out-of-game placeholder. The native GroupId setter (060082F6) lets the exact still-living bystander join the primary's original group before death and before taking a memory lease. Release its original empty group immediately. Require unique registration, original reference, exact members and the non-creating field read before death, during detachment and after return. UnitDescriptor.Resurrect and the native life controller supply the callbacks. Temporary HP applies only to the recovered attack. A miss can show no modifier. No direct post-death rider AC claim.
- **Life review correction.** The initial peer cleanup could remove the shared reverse memory entry. Only the primary now writes and releases it. The peer owns only its player-group-to-peer entry even if queueing fails. Peer teardown precedes primary teardown. The reader requires peer release and preserved primary memory. The independent reviewer closed this finding.
- **Focused Windows results.** Entry 113 passed 513 reader checks. Entry 114 passed Build-Local Release with 159 source, 67 rules, 45 compiled adapter and 527 fixture checks on the pre-review delta. Entry 115 passed 530 reader checks after the review changes. The initial clean setup (116) stopped on an absent ignored LocalGamePaths.props. After comparing that file against the previous qualified checkout, the same verified input was copied to the new clean alias. Both ignored loader references passed Get-PinnedLoaderReferences before and after copying. The failed gate remains separate.

### Correction experiments and independent review

The local study and old packet remain separate from the tested source. The first four runs used `bb1aea7026dfb8d103fb44f2a173ed8b512375d4` in a clean qualification checkout. Windows Candidate entry 117 passed 13/13 in 321 s. The SHA-256 of the pass log is `8e5a5f42695fe6bbc4cf12726fa4b16fbf3e32f3fdde515a7249000f02dea40f`. Entry 118 passed 12/12 package checks in 48 s and compared the Release DLL to the sole DLL in the ZIP. The archive is `KingmakerMountedCombat-0.2.22-cav02-combat-bb1aea70-diagnostic.zip`.

| Artifact | SHA-256 |
| --- | --- |
| ZIP | `a01aaa12db3826cc957a0e4e7bdded8f0326737618e50d94433a87ed2f35e61d` |
| Release and packaged DLL | `66af5af4ef9f9d33956fd78d35640e652bbe5405b147a758ae1191607638f039` |
| Manifest | `880736098462f0608b487b07da6521af05a90483a9ac4bf46b6c703a912f34e0` |

Full launcher WhatIfs 119–122 took 75, 60, 56 and 53 s respectively. The [index](SPRINT-02A-EVIDENCE.json) maps these and subsequent WhatIfs to the actual request, candidate, reader blobs, log hashes and display plan for each run. The exact read-only input was a fresh copy of `Manual_1_KMC_CAV.zks`, SHA-256 `eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba`. No human save or active-mark reload was involved.

- **123, overlap-03, FAIL.** Two native marks were present. A's buff was −1857394560 and B's was −550291968. When A changed targets B retained exactly −550291968. All ten command-bound AC references were observed. The A-only, both and B-only groups yielded [0, −2, −2, −2], [−2, −2, −2] and [0, −2, −2]. Own marked melee damage had +12. First Fighter commit at frame 1632 reported original, subscribed, level 1, more, no preview, uses 0 → 1 and 1841 → 1841 funds at zero cost. The observer rejected the only credit before it could attest finish or rebind. The builder was still open inside the failing process at termination. Its successor was outside verified custody, so no replacement UI was canceled. No complete respec credit.
- **124, mounted-03, FAIL.** The ordinary click on the mark dispatched once per member. The rider and Horse stayed on generation 1. One rider roll received +5 and three Horse rolls received none. The pair stopped and settled at frame 978 after 6.468 m displacement. The return point search exhausted its candidates before a second click. This does not explain the earlier OutsidePairRange. Row 102's four repaths and the absence of a second dispatch at 124 are separate failures.
- **125, types-03, FAIL.** The ordinary flask action spent one unit at frame 997. The command reported success and the process ended. The scarecrow alone took one point at 1018. The marked skeleton remained at 11 HP at 1.351825 m from the primary. Selection, owned item and quick slot settled. This does not establish secondary splash or explain the earlier 0.08 s interruption.
- **126, life-04, raw PASS and final FAIL.** The original rider earned one kill for roll −1617319936 at frame 1330. The mark closed for TargetDead. The target was still attached to the exact two-member registered group before resurrection. Its callback and native return occurred at 1380, with −9 → 11 HP. It was conscious by 1381 without diagnostic reactivation. The fixture held 128 temporary HP only for the ordinary unmarked melee control, observed a hit with no Challenge damage modifier at 1569, then released the lease to zero. No direct incoming attack measured the rider's AC after death. The peer's unconscious refusal had no act or debit. Heal rule −1074842368 allowed recovery and the second paid mark took 1 → 0. It closed on nonfatal unconsciousness at 1599. Later death earned no second kill. A legal target with zero uses produced no act or debit. The dying count was 1 before, during and after. The peer left the primary memory intact and both leases settled.

The original life reader rejected the attached subject with “Challenge fixture inGame differs.” The evidence proves attachment at the sampled boundaries. It does not prove behavior on an unsampled frame or a detached revival. Reader-only commit `97bc7d2a35e595860b62df6cbe530402bcf242cf` requires unique registration and exact membership for attached and detached states. A retained corpse additionally requires an awake view, final death and an attached native return on that same frame. Entry 127 passed 535 focused checks and the preserved fixture after checking the original three hashes. The independent reviewer accepted the source and receipt. No result was edited. No life-05 or consciousness-01 was needed.

### Three conditional experiments

Only `cav02-demanding-overlap-04`, `cav02-challenge-mounted-04` and `cav02-challenge-types-04` were added to the four admission layers for this follow-up. The compiled probe, request, display and receipt tests cover the matching positive, next unauthorized ID, foreign scenario, candidate mismatch, altered plan and foreign input. PRO-02A-04 keeps the legacy path only for overlap-01, retains the full first-commit proof for 02 through 04 and exercises the existing eleven first-commit mutations on each extension.

- The installed Player callback 0600A3B0 calls GetScrollRefundForRespec followed by GainMoney. Row 123 observed this direct stack once with amount 0 and callback refund 0. The old probe interpreted any first call as class starting gold. The new experiment requires the pinned native preview token, one adjacent GainMoney and callback pair in the installed stack, exact player and builder, actual callback amount, no starting credit and the original balance before and after the credit. First commit and terminal captures must agree. The ordinary trainer still controls costs, rest, time, callback, pet removal and levels. Earlier scenarios keep their previous accounting. The reason this installed profile had no starting grant is unproven.
- The mounted search now tries positions recorded on the first order and a bounded full circle from the settled Horse. It tests the actual projected endpoint inside both ordinary attack plans, walkable connectivity, swept body clearance and the same checks again at click. It records candidates, rejection reasons and movement samples. This is a diagnostic placement change. The controller retains its paths, spending, range and retry limit.
- Native AbilityTargetsAround.Select (06002C4B) queries GameHelper.GetTargetsAround from the primary's eye with line of sight. The search checks the stock construct prefab and actual skeleton radii, projected visible range and exact pre-spawn set, then the actual two bodies and native query before dispatch and at settlement. An isolated paid command damaging only the construct may proceed to later observations after exact command, slot, item, selection and actor checks. Missing splash remains a terminal failure.

Entry 128 passed 159 source, 48 compiled, 67 rules and 654 reader checks on the initial contingency delta. Independent review found that the original placement ranking could consume the flask case on an undersized first gap and that the Horse's extra safety margin at its settled position could reject even a direction moving away. The corrected search checks actual clearance at the origin and the extra margin at the first step away. The updated flask ranking uses the measured stock view before spawn. The reviewer accepted exact source `9be9c0fb74196834f592c33de000893460769642` for these three guarded qualifications. No product or installation change.

### Final correction qualification

Clean build `9be9c0fb` passed Fast and the six focused suites, including the new projection test (655 reader checks). Candidate entry 129 failed after 405 s at the exact owned-payload test, 286/287 in the harness. Its DLL was 10,489,856 bytes, SHA-256 `55cd98d3f7bd86253d936bbd2152fd215d17b655ac7ee87d4ccc1729f15166af`. This exceeds the existing 10 MiB DLL ceiling by 4,096 bytes. No qualified package or launch on this build.

Combined source H `83e7dd77eb4fbc88064bbb6df6d59d95c9917a9a` shortens 126 exception strings in eight Cavalier diagnostic files. Independent local review verified that every other code token and the scripts were unchanged. The validator, limits and oversized controls remain intact. The tested DLL is 10,480,640 bytes, leaving only 5,120 bytes under the ceiling. Account for this constraint when preparing Charge. The existing archive and entry guards still apply.

Entry 130 ran Gate-Cavalier with Candidate on an exact fresh checkout with verified local and loader pins. All 13 stages passed in 552 s. Fast included 1,667 component and 159 source checks. Focused suites covered 67 rules, 48 compiled checks, 655 combat fixture and admission checks, casting item observation, display, chassis and Sprint 4 readers. The harness, paired contracts, runtime manifest and Kingmaker assembly gates passed. Entry 131 passed 12/12 in 57 s and compared the tested Release DLL against the sole packaged DLL and manifest. Archive `KingmakerMountedCombat-0.2.22-cav02-combat-83e7dd77-diagnostic.zip`, MVID `8265c4e0-0a9d-479f-b769-c2fc26a3cb95`.

| Artifact | SHA-256 |
| --- | --- |
| Clean Candidate log | `616263acef242544ea8d4e94a22550d20dd27649f1f1c1181a2cf63754bdb372` |
| ZIP | `995fd90d66ee73c0687842c86aa28d76f3216ee91b01b2d96082522a095108c5` |
| Release and packaged DLL | `0427584348701ffd6cf66bdcb4b5f0c9a8a4fa60bb77f6e11d649e1fc6b357f0` |
| Manifest | `c4186c30fd2f6abf404340e25611d6ec30fdb74139e163f31143f34f60689876` |

### Final three native outcomes and settlement

WhatIfs 132, 133 and 134 passed with the frozen 83e7dd77 package in 76, 49 and 43 s. See the [index](SPRINT-02A-EVIDENCE.json) for exact plan and receipt identities. The same correction batch covered four distinct scenarios and never exceeded two attempts per scenario.

- **135, overlap-04, PASS/PASS, 124 s.** Both paid native marks were on one target. The ten exact AC references yielded [0, −2, −2, −2], [−2, −2, −2] and [0, −2, −2]. A changed targets by a new paid cast ending at 2710. B's exact −190512256 buff survived. The trainer's first commit at frame 3317 rebound B, with original true, preview false, subscriber present and a next controller. There was one direct zero-value refund, no starting grant, 1841 funds before and after, zero cost, 0 → 1 trainer use, one advance and five rest entries and exits. B's original pet was removed. All twelve Fighter levels settled with no remaining Cavalier level, Horse, Challenge feature, ability, resource or Demanding grant. A had the same Horse and 4/4 uses at Cavalier 12/Fighter 1.
- **136, mounted-04, raw PASS and original final FAIL, 116 s.** On generation 1 the selected rider clicked at 830 and 1563. The first Stop settled at 1514, with 6.395 m first displacement. A traversed point passed the bystander screen. The rechecked endpoint was 1.945 m from the bystander against 1.600 m body clearance and 2.210 m reach. Two orders dispatched two rider and two Horse commands with no duplicate. Each order yielded one rider and three Horse rolls. Only the rider on the mark had +5. Incoming AC was 0 from the mark and −2 from the bystander. The second Stop settled at 2176, dismount at 3060. Exact original selection returned. No pending transition, unsettled shell, poison, rejection or retired helper. This order succeeded on a different path. It does not settle the cause of row 102.
- **137, types-04, FAIL/FAIL, 94 s.** The two-unit native query at click and settlement found the same actors with 1.265 m separation and 1 m body clearance. Command −1371979264 spent item 1338931712 at 1395, count 2 → 1. At 1433 the marked secondary skeleton lost one point, 11 → 10, before-difficulty and final damage both 1. Context 1362246144, rule −165994880, ordinary flask, no weapon attack, fake damage or Challenge modifier. The primary scarecrow took four points. The slot, owned item and selection settled at 1435. After invalidation of the skeleton mark, native command 1919587328 acted on the construct, with one swift and one resource debit, 1 → 0 and one mark, ending at 1436. The live-mark guard passed before withdrawal. Only the first close event is present. No combat-end or L19 claim.

All seven new sessions used the guarded launcher and a stable matched remote display (1920×1200, logical 1536×960). Waking Rune had no priority reservation, and Gun Chemist explicitly returned both windows. An intervening coordinated no-game interval ended before qualification of the contingencies. Independent per-run verification checked candidate and request identity, snapshot and display receipts, pre/post transaction inventories, original UMM settings and PlayerPrefs, unchanged protected profile and cache, one load, zero writes, the sole unchanged isolated input, process exit, lock and journal absence. Each restoration had Mods digest `d3ba94b1426495638984aef7f1cb09b523088af5cc6abb336206b5a23d00befb` and protected saves digest `6a8a8ad183999ba1a62a3a6494026ad6c4a72654524ab8f390b918240aaeda29`. The frozen game logs remain local. Both DATA windows were returned after row 137. No new recovery or live attempts.

### Post-run correction and reader replay

Combined source `b82648b80c3f8519db8d679524fda7224f666101` is offline only. Its local independent review accepted the two changes below. No slot or new launcher identifier was added.

1. **Mounted counters.** NativeMountedControlService increments NativeRelationshipShellCount on registration and NativeRelationshipProcessBindingCount on context binding. The counters do not decrement on dismount. The original top-level game reader applied a zero-total smoke condition even after the mounted fixture required 0 → 1 → 1 → 2 for both. For a successful mounted fixture only, the reader now reconciles both integer totals with the exact dismount boundary alongside requests and accepted dispatches. Rejections must stay zero. The transaction reader calls the same verifier. Standalone smoke and other scenarios keep their original zero checks. The old final FAIL is immutable.
2. **Typed withdrawal.** The first operation after the withdrawal boundary and scope check resolved `5b77c4c031391294b920f5a1e119b959`. The installed object is Zombie_Barks, BlueprintUnitAsksList, object 92865. Installed ResourcesLibrary.TryGetBlueprint<T> (06009719) casts the returned object to T. This cannot return a BlueprintFaction for that asset. The receipt has the boundary and InvalidCastException, without a throwing-frame stack. The corrected lookup resolves the exact stock TrueNeutrals faction, object 81853, `6e3318c9f3f1b044c8e72823ba2f9000`, with a checked cast and GUID, flag and empty attack-list checks before memory release. Existing custody, hostility, survival and terminal checks remain required. [Installed asset regression](../../../scripts/Test-CavalierWithdrawalContracts.ps1) checks both pinned asset hashes, managed scripts, names, GUIDs and faction data. No native run of this correction. The combat controller must still decide exit.

Entry 138 passed the installed metadata test and 669 combat reader checks, including missing, reset, extra and non-integer mounted counters. Entries 139 and 140 re-read the 25 combat, spending and reload triples at rows 41–137 with their own package hashes, PIDs and start times using Test-RuntimeGameResult and Test-RuntimeResult. Entry 139 (19 s) accepted the first ten receipt pairs and L11-01's raw result, then failed on the preserved row 79 final save-protection rejection. Entry 140 (23 s) continued at row 92 and validated the remaining fourteen pairs. The corrected game reader accepts rows 126 and 136. Validating a recorded FAIL under the transaction schema does not give it a PASS. The initial creation attempt and foundation producer are outside this replay. The prior PRO-02A-01 replays stand.

### Offline qualification and decision

Candidate entry 141 on H passed 14/14 in 332 s, including the seven focused suites and the existing Fast and Candidate checks. Offline package validation entry 142 passed 12/12 in 58 s. The Release DLL and the DLL inside the ZIP matched byte for byte. This unlaunched archive is separate from all ten game-tested packages.

| Offline artifact | Identity |
| --- | --- |
| Source | `b82648b80c3f8519db8d679524fda7224f666101` |
| ZIP | `KingmakerMountedCombat-0.2.22-cav02-combat-b82648b8-diagnostic.zip` |
| ZIP SHA-256 | `cfb89e593c953153b694226355c0084b8dfa5b310f95b2ca8986098030e2403a` |
| DLL SHA-256 | `7abac1d871517629a4e0ec42e733dbf820122867f5ca44852f93c385db879c86` |
| Manifest SHA-256 | `24e402863b032fd74d1e821a060d12750561f1ab7df6f09f440224c9e4aff6e6` |
| MVID | `7bae59d7-24aa-4d1b-b1e1-85e9cc706e9e` |
| DLL length | 10,480,640 bytes |

Ledger cavalier-sprint02-20261214 through entry 142 has 13,279 s charged out of 14,400 s and 1,121 s (18.68 min) left. All entries are terminal. The original 112 rows, the failed package-size gate and the historical failed replay remain recorded. No allowance reset. The deadline is 16 December at 19:00 UTC. The unused life-05 and consciousness-01 selections cannot be transferred. Hold #96 in draft. No 02B implementation before Pro's final 02A acceptance.

## Final Types batch

### Authority and scope

On 15 December 2026 Pro accepted the overlap-04 result and the corrected gameplay readings for life-04 and mounted-04. PRO-02A-01 through -04 are closed. Original terminal failures stay in the [index](SPRINT-02A-EVIDENCE.json). The continuation authorized one Types-05 experiment and one separately reviewed, changed Types-06 contingency. Both are now consumed. Source H is `9a0c46d6ff2be1a199444ea4a9339677fddd2880`. The [packet](SPRINT-02A-ACCEPTANCE.md) at its records-only child A recommends HOLD. No production combat, save, launcher protection, class visibility, version or size-limit change.

### PRO-02A-05 and independent review

- `ed35ca1b` removed the producer’s 04-only branch. Every execution requires the native selector pair, body clearance, exact item command, queue and slot settlement and a settlement frame. Missing secondary damage remains fatal. After explicit ID admission, only 01/02 skip readiness and command evidence. Only 01–03 skip selector evidence. Both new attempts require withdrawal evidence. Compiled protocol, request, display plan, fixture reader and probes were advanced by one exact ID per candidate. Negative cases include the next undeclared ID, a borrowed scenario, foreign input, mismatched package or plan, incomplete selectors, wrong target, command, payment, chronology, missing splash and incomplete cleanup. Overlap now checks 4/4 after the trainer and after Fighter with a separate 4-to-3 refusal for each.
- The independent local reviewer identified same-frame ambiguity. `28d1ba43` requires combat still active and the exact live rider-owned construct mark between the two withdrawals. Tests reject early exit, wrong target and absent mark. The reviewer accepted the exact source for qualification and Types-05.
- The skeleton withdrawal in 05 hit a combined assertion. Installed SwitchFactions (`06001EFE`) changes the descriptor. Handlers `06009147` and `0600914B` queue group updates. The IsEnemy path (`0600834C`, `0600241C`, `0600241B`, `0600241A`) can still consult the previous group cache until UnitGroupsController.Tick (`06009141`) runs `06002423`. A stale cache was plausible. The row cannot identify which operand failed.
- `81093c82` retained the immediate unit/faction check and recorded the cache and hostility. It checks both exact living registered groups again after yielding to native updates. Nothing clears the cache or ends combat artificially. A reviewer found that one cache membership and a bidirectional enemy test need not match. `9a0c46d6` keeps independent Boolean readings with a mixed positive case and two malformed-field refusals. The settled zero-cache and nonhostile requirements stand. The reviewer accepted this exact H for qualification and one Types-06 attempt. 07 remains refused.

### Qualification and accounting

Fresh worktrees used verified local references. Both Windows `Test-Tiers.ps1 -Tier Candidate` gates included Fast, the seven focused scripts and the installed withdrawal contract check, now discoverable in the impact map. Both passed the component (1,667), source (159), Challenge rules (67), harness (287), paired (40), shared manifest (13) and assembly (844) checks. Package validation and extracted DLL byte comparison preceded each full launcher WhatIf. The [index](SPRINT-02A-EVIDENCE.json) binds the original logs, plans, requests, readers and artifacts to the ledger.

| Ledger entry | Seconds | Observation |
| ---: | ---: | --- |
| 143 | 95 | Preliminary Release DLL 10,481,152 bytes. Rules 67, compiled adapter path, fixture 793 and installed contracts before the between-withdrawal correction. |
| 144 | 13 | Overlap-04 and Types-01 through 04 against original pinned inputs. Verdicts unchanged. |
| 145 | 515 | 28d1ba43 Candidate 14/14 with 49 compiled adapter and 796 fixture checks. |
| 146 | 64 | Package 12/12, exact bytes. |
| 147 | 109 | Full matching WhatIf, console 1920×1080, logical 1280×720. |
| 148 | 162 | Types-05 PID 59008, gameplay FAIL and final FAIL. Restored. |
| 149 | 401 | 9a0c46d6 Candidate 14/14 with 50 compiled adapter checks, 885 fixture checks and the installed withdrawal gate covering ten deferred hostility contracts. |
| 150 | 81 | Package 12/12, exact bytes. H has 3,072 bytes spare under 10 MiB. |
| 151 | 91 | Full matching WhatIf, stable remote session 1920×1200, logical 1536×960. |
| 152 | 153 | Types-06 PID 40308, gameplay FAIL and final FAIL. Restored. |
| 153 | 14 | Both result validators on original triples and packages for 135, 62, 103, 125, 137, 148 and 152. Full fixture accepted 135 and refused 148 and 152. |

After 147, the 600 s launch estimate exceeded the 325 s remaining under 240 minutes. Admission refused before any game or ledger row. At 21:51:47 UTC the authorized increase to 270 total minutes was recorded under lock with all 147 entries and 14,075 s preserved. Through entry 153 the same ledger `cavalier-sprint02-20261214` has 14,977 s used, including 3,675 s for launches, and 1,223 s left. No reset or 360-minute adjustment. Deadline 16 December 2026 at 19:00 UTC.

| Artifact | Types-05 | Types-06 |
| --- | --- | --- |
| commit | `28d1ba43806cd0e8760968fda336383483e46af2` | `9a0c46d6ff2be1a199444ea4a9339677fddd2880` |
| archive | `KingmakerMountedCombat-0.2.22-cav02-combat-28d1ba43-diagnostic.zip` | `KingmakerMountedCombat-0.2.22-cav02-combat-9a0c46d6-diagnostic.zip` |
| zipSha256 | `716e84778f45e7e0caf665fff6a151a827b65b43021e84f4a6e0a5c2aead8c59` | `aff487c611f9c96e63cce4759af688769603006b76ff349e126612664dfef3d3` |
| manifestSha256 | `6d9b6790ba05fa91db3dd8c170b10d03f642aefbb2731cf432acf4731ee2a0a6` | `463025b45e54aedc5c098d5289f2e25e0c7fe4eef9d945537a1c7f4c8a65c7e4` |
| dllSha256 | `6ec97e1d7e68b80acba72e439b37ac1cad63cd7b2107bb6b514a9c0bd4f93736` | `b5a86d3cc2cf934af7a0a09dae622692998f88e82670176ce3db32a83ba254cd` |
| dllBytes | `10481664` | `10482688` |
| mvid | `6f542232-8334-404d-a072-8e8df1945272` | `47dab51b-c539-4bee-90b5-0446c2ec8033` |

### Types-05, row 148

Both snapshots found exactly the two stock opponents. Flask command 1316699392 ran at frames 994–1063. Count fell 2 → 1. At 1061 the marked skeleton took one ordinary point (11 → 10) with no Challenge modifier. The construct took six. Slot and selection were restored. The skeleton mark closed as Invalidated at 1063. Command −992148224 paid 1 → 0 plus one swift debit and established the construct mark by 1064. The first withdrawal threw before returning a receipt. There is no observed second withdrawal, natural living expiry or L19 in this run. The later full reader first refuses absent controlAfter.

### Types-06, row 152

The paid flask command −337037312 had both expected targets at 1131 and 1202. Horizontal clearance was 1.26537693 against combined radii 1.0, with distance 1.33657312 inside 1.524. Count fell 2 → 1. The only damage at 1200 in context 1779248000 was one real point to the construct. Skeleton HP stayed 11. `missingSplash=true` is a genuine failure. Item, slot and selection were restored. The driver retained the failure while collecting the following independent observations after settlement.

1. The skeleton mark closed as Invalidated at 1202. Command −1306895360 paid 1 → 0 and swift 0 → 5.967413 through writer `06009120`. It finished at 1203 with one construct mark.
2. Both withdrawals at 1203 recorded the checked TrueNeutrals faction `6e3318c9f3f1b044c8e72823ba2f9000` and released memory. Each unit stopped attacking the player while its cache and immediate hostility still read true. Between switches combat remained active with that rider’s mark on the construct.
3. The exact rider/construct closure was CombatEnded at 1301. At 1302 each original opponent was registered and conscious with zero cached factions and no hostility. The live construct remained. The driver verified native mark and ledger clearance. Challenge showed 0 left of 2 and zero marks.
4. The secondary opponent was removed and primary cleanup succeeded. Group, faction, memory, brain, AI and pause cleanup reported no errors. Inventory, money, rider and main XP matched their precombat values. The ordinary control’s Challenge state matched. Real level-ups 6–19 retained zero uses and zero marks. Maximum uses were 2 at 6, then 3/4/5/6/7 from levels 7/10/13/16/19. Demanding appeared at 12. The same owner had Cavalier 19 and rank 19, with the original Horse, matching master, 15 HD, class level 15 and no pending level.
5. The driver reported the deferred failure before VerifyChallengeControl. The final feature identity snapshot `controlIdentityAfter` is absent. Entry 153 independently refused this incomplete fixture. The six Types verdict pairs remain FAIL/FAIL. The original overlap PASS/PASS still proves 4/4 at both retraining boundaries.

### Diagnosis and decision

The installed Alchemist’s Fire ability `ccecb2d7053d7d149bb1f295f54d1f30` has projectile delivery, an area selector and a miss effect. Projectile.Tick (`0600926A`) can change the target on a miss via CalculateMissTarget (`06009267`). Delivery (`0600AB93`) carries the projectile target and roll. ApplyEffect (`06008FDC`) has a hit-dependent branch and the selector (`06002C4B`) uses the delivery center. These local stock contracts make a displaced miss plausible. Neither bracketing query observes the actual point of impact. The receipts lack the bound roll, destination and impact-time victims. No root cause or production defect is established.

If a new experiment is authorized, capture those observations on the same native process, keep all ordinary spending and hit chances and record full control identity before the delayed failure. Require a single complete raw and final PASS. Do not join the secondary point from 05 to the later evidence from 06.

### Protected state

Both launches used fresh isolated copies of the foundation Manual `eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba`, one admitted load and zero writes each. Checks included matching display, lock and process state before use. Postflight independently reconciled the restored transaction, Mods, protected saves, original Params.xml and PlayerPrefs, profile, caches, source archive, process exit, authorization and locks. The two quarantined ZFavoredClass rewrites were in staged copies. The protected installation matched on both returns. Neither attempt required recovery or a drift exception. Gun Chemist received the windows between attempts and released both before 06. Both were returned after verified settlement. Waking Rune retained priority. No owner display or save changes.

The incomplete route keeps #96 in draft and Charge at preparation only. No further Types authority remains. The map preserves separate proof limits for the post-combat reload, attached revival and absence of a direct post-death incoming AC observation.

### Combined review of the handback

The original independent reviewer accepted the exact two candidate sources before their respective gates. Its session was unavailable after the restart. A separate local reviewer independently compared H to 37ee8508, reviewed the five working records and private evidence, and supported HOLD without a material finding. The reviewer checked both frozen Release DLLs, the package and display pins, the two transaction, profile and cache records, 29 original result pairs and the ledger. The review was read-only and did not rerun the game or inspect live host state. Row 143 lists the adapter path only because its retained log omits the count. The clean gate at 145 records 49. This records review grants no Types success or 02B acceptance.

## Types delivery and control identity

The owner accepted deferred hostility settlement, closed PRO-02A-05 and kept all six previous failures. The starting records `8a2db1bf` directly follow source `9a0c46d6`. The new batch admits only `cav02-challenge-types-07`. A contingency needs a diagnosed failure, a material change, independent review and new qualification. Successful routes stop immediately.

### Diagnostic scope at 55998bac

- The flask observer follows the actual projectile and roll through delivery into both installed ApplyEffect paths. It binds the exact command, execution process, context, caster, target and item. The observer records the selector's actual iteration, including exhaustion, without enumerating it twice. The two original queries still bracket the cast. Primary damage alone establishes neither a miss nor the effect center. The installed projectile and selector contracts are checked in Test-CavalierWithdrawalContracts.ps1. The compiled probe exercises patch installation and disposal.
- PRO-02A-06 moves the settled missing-secondary refusal past VerifyChallengeControl. A changed ordinary character fails independently. The full fixture reader checks the rest of the route before it can return the specific displaced-miss rejection. Earlier safety failures still terminate immediately.
- PRO-02A-07 binds setup, both daily debits, combat exit and every no-rest advancement. The sequence is 2 → 1 → 0, then zero throughout L6–19, checked separately from the level-dependent maximum. Tests reject broken continuity, intervening and terminal refills.
- Independent review required tighter historical admission, payment and terminal chronology, and a one-to-one comparison of delivery damage records. The corrected ten-file change was accepted for qualification and one guarded attempt. No ordinary Challenge, class visibility, display, save or restoration rule changed.

### Verification before launch

Rows 154 and 155 ran the reader suite (1,047 then 1,065 checks in 30 and 24 s). The ten hostility and six delivery metadata checks passed at 156, but the detached serializer setup lacked UnityEngine.CoreModule. Entry 157 used the standard resolver against the preceding DLL. Entry 158 replayed the seven pinned triples with their original packages in 15 s. Overlap-04 remained PASS/PASS and Types-01 through 06 remained FAIL/FAIL. The complete fixture accepted 135 and refused 148 and 152.

Row 159 passed 67 rules and 56 adapter checks, but the first build exceeded the 10 MiB limit by 1,536 bytes. No package or launch followed that build. Converting 52 auto-properties on a private combat receipt to fields saved 8,192 bytes. The reference serialization check compares populated and empty values across 28 types and 498 members. Row 160 passed 67 rules and 57 compiled checks in 33 s. The size guard is unchanged.

At entry 155 the remaining 1,169 s would not cover the previous 573 s gate sequence plus the 600 s launch reservation. The authorized 270 → 300 minute adjustment preserved all 15,031 charged seconds, step history and previous adjustments under the same ledger lock.

### Qualified package and one native observation

Entry 161 ran Test-Tiers Candidate with the Kingmaker assembly target and the Challenge, fixture, casting-item, display, chassis, Sprint 4 reader and withdrawal suites. All 14 stages passed in 366 s. Entry 162 passed 12/12 package checks in 61 s. Entry 163 passed full launcher WhatIf in 165 s. Exact identities follow.

| Input | Identity |
| --- | --- |
| Source H | `55998bac3fd65c82667825aef8a6e011fc60d6c7` |
| ZIP | `KingmakerMountedCombat-0.2.22-cav02-combat-55998bac-diagnostic.zip` |
| SHA-256 | `f09c3465d57de165b710ae29c140f8941c99e8c2658023dba5e35f9b59dd8016` |
| Manifest | `7004a2c889cc7071e7d947d250957b2ab2becbb5a0dc166804122860f01defbe` |
| Tested and packaged DLL | `f1e8205e0dc1f13aa58127e3f8b50a44639894314deb6759bf9083a37b26d6d6` (10,479,104 bytes, 6,656 bytes free) |
| MVID | `936f4caf-bba9-437d-9d0a-198375b0e28c` |
| Display plan | `506b50da741f205b3a7acff977a9507dc7cfe70d6742bfb09838343fba5c141b` |
| Request | `d757305c0ea8852a2e4a50ce1cf760db11e1fc3214a84e6c87d052b795764fd5` |
| Raw game result | `5d90939997d670a57612b306de1ac34cf581c0d08ce926bde322de1afa0bd569` |
| Final result | `3a42662fbf5cb4b4513d98976ea15cfc6fd7b1cd5f637d311eb5cef5e2d48558` |

At 00:09 UTC on 16 December, entry 164 admitted one `cav02-challenge-types-07` in batch `delivery-20261215`. Process 34160 completed in a 125 s launcher entry. The game and final result both passed.

- Command −331139072 spent 2 → 1 to mark the skeleton. Flask command −1229528832, item −668670720 and execution process −708497280 produced one payment and an ordinary 18 on the d20 at frame 954. Projectile 1182962688 hit the construct at the intended point (−21.80916, 7.7443285, 18.9982853). At frame 970 the hit selector used the unit eye and yielded the skeleton and construct. Exact context 1456303488 produced damage rules 340188032 and −483815936 respectively. The skeleton fell from 11 to 10 HP, the construct took 6, and neither received a Challenge modifier. The flask slot, selection and command queue settled.
- The first mark closed at 972. Command −158930176 paid 1 → 0 for the construct. At frame 973 the skeleton withdrew first, with combat and the exact living construct mark still present before the second withdrawal. Both units immediately had the neutral faction but retained transient hostility. The living construct mark closed at 1069 with `CombatEnded`. Frame 1070 found both conscious and registered without cached attacks or hostility. There were zero marks and 0/2 uses.
- Each no-rest advancement through L19 retained zero uses. Maxima advanced at L7, 10, 13, 16 and 19. Demanding Challenge appeared at 12. The final rider held 0/7 with the same Horse at 15 HD. The ordinary control identities matched in full. Cleanup removed both targets and temporary combat state, restored AI and pause, and recorded no errors.
- One fresh copy of the pinned foundation Manual admitted one load and no writes. The display stayed matched at 1920 × 1200, logical 1536 × 960. Independent postflight matched all 1,057 Mods files, 95 protected saves, PlayerPrefs, both Params.xml hashes and all 316 profile entries including caches. The staged ZFavoredClass listing was preserved and checked. No game, authorization or transaction lock remained. Both DATA windows were released. No recovery or display exception was used.

Ledger `cavalier-sprint02-20261214` through entry 164 has 15,830 s charged, including 3,800 s in launches. All entries settled. The 300-minute limit left 2,170 s before handoff. The deadline remains 16 December 2026 at 19:00 UTC.

Independent local review accepted H, tests, the five working records, C02A-1 through C02A-3 and the complete original PASS pair for the engineering handoff. PRO-02A-06 and -07 are resolved. The reviewer checked all 36 ordinary control features, both payments and the native damage, closure, progression and restoration receipts. The review reconciled 90 core and 202 supporting hashes, 43 WhatIf logs, 28 correction logs, 13 launched package sets plus the offline package, 40 original reader blobs and the full ledger. This was read-only review of source and retained evidence. It did not repeat tests, inspect the live machine or verify the subsequent commit and remote refs.

At 00:15:41 UTC the authorized 300 → 360 minute adjustment preserved all 164 charges and prior adjustments. The cumulative balance at handoff is **5,770 s (96 min 10 s)**. Active-mark cold load, detached revival and direct incoming AC after death remain unobserved.
