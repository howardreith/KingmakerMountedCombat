<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-12-harness-20261231180125-e397 key=r01-review part=1/1 sha256=06ce18a97ce25217e7b50f7b6b4d1624495913b9a0cffc3baaa74a257eee052e -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `e2571672bf`

**Decision:** `changes_required` — The focused gate passed, and the T06, T07 and bootstrap repairs have substantive offline coverage. Readiness remains blocked by the unverified owned-area autosave repair, the incomplete K07 recovery exercise, misleading settlement diagnostics, the unresolved historical failure classification and defects in the new focused wrapper.

Continuation for Claude
Exercise reviewed recovery from the interrupted disposable settings without manually removing the offending change. Keep ordinary settlement fail-closed and report only lock and preference facts the caller can establish. Run the actual owned-area autosave boundary test and retain its results. Reconcile identifiable entries and duplicate invocations from the historical 62 separately from the new survey. Correct the wrapper's completion checks and configuration forwarding, then retain focused positive and negative evidence on the corrected candidate. Preserve the genuine missing-recording verdicts, existing recovery authority, locks and #71 coordination. This review requires no live disconnect, game launch, broad qualification campaign or gameplay change.

#### Findings

**R1-F1** · P1 · required_gap · blocks readiness — The K07 test removes the interruption before exercising recovery
- Location: `scripts/Test-CavalierDisplay.ps1:178`; acceptance: KI12A4
- Basis: `requirement` — KI12A4; origin: first_review (The initial candidate adds the interruption exercise and claims reviewed recovery in the handoff.)
- Consequence: The handoff claims successful reviewed recovery even though the test would remain green if recovery of the actual interrupted state were impossible or accepted stale review inputs.
- Evidence: Test-CavalierDisplay.ps1 lines 89–90 and 164–183. PersistenceProfileProtection.ps1 lines 296–304 admit the ordinary display pair, and lines 597–611 distinguish recovery authority from launch ownership. Recover-KmcPersistenceProfile.ps1 lines 35–40 and 90–99 describe the separate Cavalier recovery path. The historical Save-03 and party-save-01 records describe run-specific reviewed recovery.
- Trigger: A remote desktop transition changes Use Native during a guarded run, leaving a preference delta outside the ordinary console allowance.
- Expected: The disposable exercise preserves the interrupted state through refusal and demonstrates a separately reviewed, run-bound recovery with exact restoration and appropriate lock handling.
- Actual: The new K07 case checks that changing Use Native from 1 to 0 causes refusal. It then manually writes Use Native back to 1 before preview and restoration. The successful restoration therefore exercises the already admitted height and resolution pair under the original launch lock. Restore-TestSettings also calculates fresh expected-current hashes on every call. No reviewed recovery consumes the interrupted preference image.
- Why it blocks / does not: Reviewed recovery from the interruption is an explicit acceptance requirement. A successful ordinary restoration after undoing the interruption cannot establish it.
- Requested correction: Exercise the reviewed recovery procedure against the unchanged disposable interrupted image. Bind the review to the run, snapshot and reviewed current state, retain ordinary refusal and verify preview, restoration and ownership transitions. Keep any special recovery authority confined to the disposable exercise. Correct the handoff if the historical procedure is unavailable.
- Requested evidence: Retain candidate-bound output showing the initial refusal leaves every value and the lock intact, stale or foreign recovery inputs are refused, preview makes no changes, and reviewed recovery restores all original values and kinds including Use Native. Show the resulting lock state. Use disposable offline inputs only.

**R1-F2** · P1 · defect · blocks readiness — Preference refusal can misreport lock ownership and hide a mixed delta
- Location: `scripts/runtime/PersistenceProfileProtection.ps1:340`; acceptance: KI12A4
- Basis: `requirement` — KI12A4; origin: first_review (The candidate introduces this diagnostic helper into shared settlement and recovery validation.)
- Consequence: An operator can receive an incorrect assurance about exclusion or overlook an unexpected non-display preference change while reviewing a blocked recovery.
- Evidence: PersistenceProfileProtection.ps1 lines 330–340 skip names and assert lock state unconditionally. Lines 365–367 reject invalid kinds. Recover-KmcPersistenceProfile.ps1 lines 28–30 and 65 perform preflight before lock acquisition at line 92. PersistenceProfileProtection.ps1 line 492 explicitly requires no lock for the fresh post-transaction path.
- Trigger: Run a fresh -AfterTransactionRecovery preflight with a refused display change, or combine a display change with a Binary-to-DWord change to unity.player_session_count_h922449978.
- Expected: Report only verified facts about the refusal and lock state. Classify a delta as display-only only after accounting for unexpected changes to normally permitted keys.
- Actual: Get-KmcPreferenceDeltaText always says the lock stays for a screen-only refusal, even when called during a completed-transaction recovery preflight before a new lock exists. It also excludes three normally admitted names before comparing their types, although the validator rejects a non-Binary change to any of them. A mixed screen and invalid-kind change can consequently be described as screen-only.
- Why it blocks / does not: Safe reporting is explicitly required for K07. The shared refusal message makes claims contradicted by an existing supported caller.
- Requested correction: Make lock reporting dependent on the actual caller's verified ownership or leave it to that caller. Suppress routine startup keys only when their changes satisfy the existing admission rules. Retain the existing refusal policy and avoid attributing unrelated changes to a remote desktop.
- Requested evidence: Provide disposable checks for a held launch lock, a fresh post-transaction recovery preflight with no lock, and a screen change combined with an invalid kind for a normally admitted session key. Verify the reported facts and unchanged state in each case.

**R1-F3** · P1 · evidence_gap · blocks readiness — The cited autosave evidence comes from a different harness
- Location: `docs/evidence/known-issues-2/older-scripts.md:48`; acceptance: KI12A3
- Basis: `required_evidence` — KI12A3; origin: first_review (The first review found that the candidate's evidence table attributes a different script's result to the required compile path.)
- Consequence: The original compile failure could remain, or the new overwrite and custody assertions could fail, while the gate and acceptance report still claim success.
- Evidence: The 0.3.3 release index line 43 names Test-Chunk7OwnedAreaAutosaveBoundary.ps1. Test-Chunk7NativeDiagnostics.ps1 lines 191 and 211 list the two distinct scripts. Test-RepairedHarnesses.ps1 line 13 selects only the quota and parameter script, reflected in gate log line 2038. The actual boundary script selects the changed template at line 9.
- Trigger: Run the recorded focused gate with an uncompilable or failing OwnedAreaAutosaveBoundaryTemplate.cs. None of the selected rows exercises that template.
- Expected: The actual owned-area autosave boundary script compiles the extracted production observers against the repaired template and executes the positive and refusal cases, or the precise remaining impediment is identified.
- Actual: The handoff credits two checks from Test-Chunk7SaveBoundaryProtocol.ps1 as owned-area autosave coverage. Those two checks inspect runner parameter registration. The separate Test-Chunk7OwnedAreaAutosaveBoundary.ps1 consumes the changed OwnedAreaAutosaveBoundaryTemplate.cs and is absent from the focused selection and supplied execution evidence.
- Why it blocks / does not: The named historical compile failure is an assigned requirement. Editing its template without evidence that it compiles and reaches its assertions leaves that requirement unverified.
- Requested correction: Run the actual owned-area boundary script on the corrected candidate, retain its receipt or include it in the focused selection, and distinguish its results from the save-quota and runner-parameter checks in the handoff.
- Requested evidence: Supply the candidate-bound OWNED AREA BOUNDARY summary and compile/test receipt, including successful first-save and staged-overwrite observations and refusal of foreign slot, seed and invalid staging cases. No native autosave is required.

**R1-F4** · P2 · required_gap · blocks readiness — The new survey does not reconcile the historical 62 failures
- Location: `docs/evidence/known-issues-2/older-scripts.md:69`; acceptance: KI12A3
- Basis: `requirement` — KI12A3,mission; origin: first_review (The enrolled mission explicitly requires historical classification, and this candidate supplies the replacement survey and acceptance claims.)
- Consequence: Readers cannot determine which historical failures were invocation mistakes, shared child failures, missing evidence or independent defects. The reported totals imply a reconciliation that the supplied records do not establish.
- Evidence: docs/evidence/lower-overhead/INDEX.md lines 51–56 describe the 339-script survey, overlapping callers, the historical 62 and specifically Test-AssemblyContracts and Test-Chunk7ObservationLifetime. The new handoff lines 3–12 and 65–69 describe a different population. Its line 10 also records a passing stale bootstrap reader, contrary to treating every baseline wrapper mismatch as a child that stopped before assertions.
- Trigger: Use the acceptance report to infer the number of distinct defects in the 0.3.6 survey or compare that survey with the 0.3.9 results.
- Expected: Keep historical and current populations distinct, reconcile identifiable historical entries and duplicate child failures, and state exactly which old rows cannot be recovered.
- Actual: The handoff classifies a new 242-script survey on 0.3.9 and gives the historical 62 only a general sentence. It supplies no reconciliation of duplicate callers or overlap with the older selection. The developer report assigns the new survey's 13 missing-argument and two machine-related results to the older count. The older ledger explicitly identifies Test-AssemblyContracts as a missing-target invocation, which is absent from the new list of 13.
- Why it blocks / does not: Separating missing arguments and duplicates in the older count is required work. A later survey with different selection criteria cannot establish that classification on its own.
- Requested correction: Reconcile the available historical names and invocation evidence against their prerequisites and callers. Distinguish unique defects, duplicate wrappers, missing arguments and missing recordings. Explicitly identify any unavailable historical roster or log and limit the totals accordingly. Correct the baseline description to distinguish incomplete execution from an assertion-count mismatch or a passing stale expectation.
- Requested evidence: Provide a traceable classification of the identifiable historical rows, including the missing Test-AssemblyContracts target and observation-lifetime overlap, with sources or an explicit record gap for the remainder. A broad historical rerun is unnecessary.

**R1-F5** · P2 · defect · blocks readiness — The focused wrapper can accept incomplete children and reject valid completions
- Location: `scripts/Test-RepairedHarnesses.ps1:56`; acceptance: KI12A2, KI12A4
- Basis: `protected_guarantee` — guarantee:false_readiness,instruction:docs/VALIDATION-POLICY.md; origin: first_review (The candidate introduces the aggregate validator and asserts that it prevents early or incomplete success.)
- Consequence: The wrapper can certify a child that ran no assertions and can reject a valid completion solely because the available loader references or recording-dependent checks differ. Its claim of enforcing each child's exact completion is unreliable.
- Evidence: Test-RepairedHarnesses.ps1 lines 31–38 and 56–60. Gate log lines 2054–2056 contain no child counts. The retained children emit named positive summaries in Test-ChargeOwnershipContracts.ps1 line 875, SixPairNativeOwnershipTests.cs line 160 and SixPairArchiveAdapterTemplate.cs line 482. Test-UmmLoaderContractChecks.ps1 lines 78–84 and 246–272 derive the totals from available references. Test-Finalize2UpgradeReaders.ps1 lines 295–313 distinguish the partial and full paths.
- Trigger: A retained child exits successfully before emitting assertions, or a configured genuine UMM reference changes the assessed and unassessed totals.
- Expected: Verify each child's actual named completion result, nonzero required work and failure status. Distinguish missing recordings from completed validation and account for legitimate environment-dependent totals.
- Actual: The wrapper treats an empty expected string as a successful count check for T04, T05, T08 and eligibility. Any zero exit therefore passes those rows without a completion summary. The success branch also accepts a matching count alongside a missing-input message. Conversely, the UMM row fixes DATA's 25 passes and two unassessed references despite the child's supported variable reference inventory. The r05 row uses the 92-check missing-input count for the full path, which contains six additional checks.
- Why it blocks / does not: The new gate is the primary evidence for the retained checks. Its present acceptance rules conflict with the repository's requirement to reject zero-test selections and the mission's missing-recording distinction.
- Requested correction: Validate the relevant terminal summaries and exit codes for each child, reject missing-input or incomplete output on the success path, and report observed counts. Preserve meaningful fixed expectations where the suite is fixed. Handle valid UMM inventory variation and the distinct partial and full r05 paths without weakening identity checks.
- Requested evidence: Show focused wrapper checks rejecting a zero-exit child with no completion summary, a reduced or failed required suite and a zero-exit missing-input result. Show acceptance of complete retained children and valid differing UMM inventories. Exercise result parsing with disposable output fixtures without representing them as genuine game recordings.

**R1-F6** · P2 · defect · blocks readiness — The wrapper silently selects Release for a Debug validation
- Location: `scripts/Test-RepairedHarnesses.ps1:46`; acceptance: KI12A4
- Basis: `regression` — file:scripts/Test-RepairedHarnesses.ps1; origin: first_review (The newly added wrapper introduces this mismatch when used through the repository's supported focused-test entry point.)
- Consequence: A Debug validation can inspect an old Release DLL and report a misleading pass, or fail on a clean Debug-only checkout because the required Release artifact is absent.
- Evidence: Test-Tiers.ps1 lines 10, 108–109 and 257–259 select and forward the configuration. Test-RepairedHarnesses.ps1 lines 2 and 46 discard it. Test-ChargeOwnershipContracts.ps1 lines 2 and 8 select bin/$Configuration/KingmakerMountedCombat.dll. Test-UmmLoaderContractChecks.ps1 lines 7 and 34 use the same configuration contract.
- Trigger: Select Test-RepairedHarnesses.ps1 through Test-Tiers.ps1 with -Configuration Debug, particularly when a previous Release build is present.
- Expected: Children that consume a product build receive the same configuration selected by Test-Tiers.
- Actual: Test-RepairedHarnesses.ps1 accepts only Parallel and launches every child without build arguments. Test-Tiers forwards Configuration only to a focused script declaring it. The charge ownership and UMM checks consequently default to Release even when the selected tier built Debug.
- Why it blocks / does not: The wrapper must preserve the selected artifact identity for the retained charge ownership check. The recorded Release run does not cover this supported configuration mismatch.
- Requested correction: Declare the supported Configuration parameter on the wrapper and forward it to children that accept it. Keep the default Release behavior and avoid adding unsupported switches to source-only checks.
- Requested evidence: Demonstrate that a Debug selection resolves the Debug product for charge ownership and loader inspection, and that Release continues to resolve Release. A focused argument or artifact-selection regression is sufficient.

#### Evidence assessment

- **Inspected:** The governing mission, developer report, prior findings ledger, foreground transcript guide, controller receipt and gate log, AGENTS.md, validation policy and current project records.; The full 1,683-line feature diff across 47 files, including the diagnostic request guard, test templates, reader fixtures, workflow impact map and documentation.; The 0.3.3 and 0.3.8 release evidence, lower-overhead survey, historical T04–T09 ledger and Cavalier settlement and recovery records.
- **Executed verification:** Confirmed the snapshot HEAD, mission hash, clean feature diff whitespace check and focused log hash through read-only inspection.; The controller receipt for e2571672bfa70e2db89d7efdc93f411517a0253a confirms Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-RepairedHarnesses.ps1 exited 0 in 589.1 seconds with the worktree unchanged. The handoff identifies DATA as the machine.; The recorded offline Candidate run passed 9 of 9 steps, including 853 Kingmaker assembly checks. The focused wrapper reported 27 passes, zero failures and two missing-recording results in 54 seconds.; The focused log records T06 at 12 checks, T07 at 15, observation lifetime at 76, bootstrap at 135 and ordinary attack controls at 42. The T06 and T07 scripts require their negative cases to succeed before successful completion.; The log separately records the missing r05 input after 92 reader checks and the five absent eligibility recordings, including c6a-envelope-a-obstruction. Neither recording-dependent selection was reported as passed.
- **Source inspection only:** Traced T06 reader assignments, T07 extracted restore and carried-copy methods, the city wrapper, both recording readers and their callers.; Compared the bootstrap fixture and reader with the active Ranger prefix, Horse and Riding Dog registrations. Inspected the attack launcher policy, observation lifetime adapters, save-boundary quota selector and owned-area observers.; Inspected the save-backed request validator against its no-save counterpart, external request validation and assisted fixture authority checks.; Traced the settlement preference comparison, launch ownership, completed-transaction admission, recovery preflight, recovery lock acquisition and exact restoration paths.
- **Required gaps:** Candidate-bound execution evidence for Test-Chunk7OwnedAreaAutosaveBoundary.ps1 and its changed template.; Disposable K07 evidence covering the interrupted state through a reviewed recovery, including negative authority and stale-state controls.; Accurate classification of the identifiable historical 62-script failures, duplicate invocations and any genuinely unavailable historical records.; Focused verification of child completion handling and build-configuration propagation after correcting the wrapper.
- **Limitations:** The review environment was read-only. I ran no build, test, game, installation or recovery workflow and made no network requests.; The foreground transcript is withheld. No candidate-bound output was supplied for the separately claimed Test-CityToolbarProneFocused.ps1 or Test-CavalierDisplay.ps1 runs. The repaired city child was independently selected by the recorded gate, but the complete eight-child city run remains unconfirmed.; The earlier 242-script survey, baseline wrapper comparison, pinned-loader MSBuild repair and reported product DLL hash lack independently inspectable execution records in the supplied evidence.; The authentic r05 request and eligibility recordings remain unavailable. The mission explicitly permits these missing-input outcomes. No native behavior or live restoration is established by this review.

#### Summary

- **Delivered behavior:** T06 reaches its reader checks and challenges invalid counts and assignments. T07 compiles the actual restore and carried-copy members and rejects four altered implementations. The city wrapper selects that repaired child. The recording readers preserve distinct missing-input outcomes. The bootstrap reader checks fourteen ordered identities against the active roster. The attack and observation checks reached their recorded assertions. The save-backed diagnostic guard rejects foreign Cavalier and Bear and Boar selections. K07 adds a refusal exercise, with reviewed recovery still unverified.
- **Scope reviewed:** Reviewed KI12A1–KI12A4 across the complete feature diff. Checked whether a green wrapper could omit a required child, accept partial work or inspect a different DLL, whether missing recordings could be mistaken for defects or successful replay, and whether ordinary restoration could be mistaken for reviewed recovery. Adjacent paths inspected include Test-Tiers, city and Chunk 7 callers, runtime game-result and request validators, area restore and owned-save observers, Ranger registration, assisted authorization, UMM reference selection, launch settlement and post-transaction profile recovery.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether the original per-script roster and invocation records for the historical 62 can still be recovered.; Whether the historical run-specific recovery procedure is available for an isolated offline exercise. The supplied candidate does not demonstrate it.
- **Remaining owner review:** Howie retains the integration and publication decision after the required corrections and independent review.; Any real run-specific recovery authority remains an owner decision outside this disposable offline mission.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d08d-c12e-76b3-bdf1-44cc5f9addb7`, duration 689.7s, response sha256 `f5a34dffcbe8c6a98964f28fd6837441f0da4ca6e4b1683e7e3360332bbbf74e`, request `kmc-codex-kmc-ki2-12-harness-20261231180125-e397-r01-014771`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "e2571672bfa70e2db89d7efdc93f411517a0253a",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The focused gate passed, and the T06, T07 and bootstrap repairs have substantive offline coverage. Readiness remains blocked by the unverified owned-area autosave repair, the incomplete K07 recovery exercise, misleading settlement diagnostics, the unresolved historical failure classification and defects in the new focused wrapper.\n\nContinuation for Claude\nExercise reviewed recovery from the interrupted disposable settings without manually removing the offending change. Keep ordinary settlement fail-closed and report only lock and preference facts the caller can establish. Run the actual owned-area autosave boundary test and retain its results. Reconcile identifiable entries and duplicate invocations from the historical 62 separately from the new survey. Correct the wrapper's completion checks and configuration forwarding, then retain focused positive and negative evidence on the corrected candidate. Preserve the genuine missing-recording verdicts, existing recovery authority, locks and #71 coordination. This review requires no live disconnect, game launch, broad qualification campaign or gameplay change.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the snapshot HEAD, mission hash, clean feature diff whitespace check and focused log hash through read-only inspection.",
      "The controller receipt for e2571672bfa70e2db89d7efdc93f411517a0253a confirms Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-RepairedHarnesses.ps1 exited 0 in 589.1 seconds with the worktree unchanged. The handoff identifies DATA as the machine.",
      "The recorded offline Candidate run passed 9 of 9 steps, including 853 Kingmaker assembly checks. The focused wrapper reported 27 passes, zero failures and two missing-recording results in 54 seconds.",
      "The focused log records T06 at 12 checks, T07 at 15, observation lifetime at 76, bootstrap at 135 and ordinary attack controls at 42. The T06 and T07 scripts require their negative cases to succeed before successful completion.",
      "The log separately records the missing r05 input after 92 reader checks and the five absent eligibility recordings, including c6a-envelope-a-obstruction. Neither recording-dependent selection was reported as passed."
    ],
    "inspected": [
      "The governing mission, developer report, prior findings ledger, foreground transcript guide, controller receipt and gate log, AGENTS.md, validation policy and current project records.",
      "The full 1,683-line feature diff across 47 files, including the diagnostic request guard, test templates, reader fixtures, workflow impact map and documentation.",
      "The 0.3.3 and 0.3.8 release evidence, lower-overhead survey, historical T04\u2013T09 ledger and Cavalier settlement and recovery records."
    ],
    "limitations": [
      "The review environment was read-only. I ran no build, test, game, installation or recovery workflow and made no network requests.",
      "The foreground transcript is withheld. No candidate-bound output was supplied for the separately claimed Test-CityToolbarProneFocused.ps1 or Test-CavalierDisplay.ps1 runs. The repaired city child was independently selected by the recorded gate, but the complete eight-child city run remains unconfirmed.",
      "The earlier 242-script survey, baseline wrapper comparison, pinned-loader MSBuild repair and reported product DLL hash lack independently inspectable execution records in the supplied evidence.",
      "The authentic r05 request and eligibility recordings remain unavailable. The mission explicitly permits these missing-input outcomes. No native behavior or live restoration is established by this review."
    ],
    "required_gaps": [
      "Candidate-bound execution evidence for Test-Chunk7OwnedAreaAutosaveBoundary.ps1 and its changed template.",
      "Disposable K07 evidence covering the interrupted state through a reviewed recovery, including negative authority and stale-state controls.",
      "Accurate classification of the identifiable historical 62-script failures, duplicate invocations and any genuinely unavailable historical records.",
      "Focused verification of child completion handling and build-configuration propagation after correcting the wrapper."
    ],
    "source_inspection_only": [
      "Traced T06 reader assignments, T07 extracted restore and carried-copy methods, the city wrapper, both recording readers and their callers.",
      "Compared the bootstrap fixture and reader with the active Ranger prefix, Horse and Riding Dog registrations. Inspected the attack launcher policy, observation lifetime adapters, save-boundary quota selector and owned-area observers.",
      "Inspected the save-backed request validator against its no-save counterpart, external request validation and assisted fixture authority checks.",
      "Traced the settlement preference comparison, launch ownership, completed-transaction admission, recovery preflight, recovery lock acquisition and exact restoration paths."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "KI12A4"
      ],
      "actual": "The new K07 case checks that changing Use Native from 1 to 0 causes refusal. It then manually writes Use Native back to 1 before preview and restoration. The successful restoration therefore exercises the already admitted height and resolution pair under the original launch lock. Restore-TestSettings also calculates fresh expected-current hashes on every call. No reviewed recovery consumes the interrupted preference image.",
      "basis": {
        "consequence": "The handoff claims successful reviewed recovery even though the test would remain green if recovery of the actual interrupted state were impossible or accepted stale review inputs.",
        "evidence": "Test-CavalierDisplay.ps1 lines 89\u201390 and 164\u2013183. PersistenceProfileProtection.ps1 lines 296\u2013304 admit the ordinary display pair, and lines 597\u2013611 distinguish recovery authority from launch ownership. Recover-KmcPersistenceProfile.ps1 lines 35\u201340 and 90\u201399 describe the separate Cavalier recovery path. The historical Save-03 and party-save-01 records describe run-specific reviewed recovery.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The initial candidate adds the interruption exercise and claims reviewed recovery in the handoff.",
        "reference": "KI12A4",
        "related_to": []
      },
      "blocking_rationale": "Reviewed recovery from the interruption is an explicit acceptance requirement. A successful ordinary restoration after undoing the interruption cannot establish it.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The disposable exercise preserves the interrupted state through refusal and demonstrates a separately reviewed, run-bound recovery with exact restoration and appropriate lock handling.",
      "id": "R1-F1",
      "location": {
        "file": "scripts/Test-CavalierDisplay.ps1",
        "line": 178
      },
      "priority": "P1",
      "requested_correction": "Exercise the reviewed recovery procedure against the unchanged disposable interrupted image. Bind the review to the run, snapshot and reviewed current state, retain ordinary refusal and verify preview, restoration and ownership transitions. Keep any special recovery authority confined to the disposable exercise. Correct the handoff if the historical procedure is unavailable.",
      "requested_evidence": "Retain candidate-bound output showing the initial refusal leaves every value and the lock intact, stale or foreign recovery inputs are refused, preview makes no changes, and reviewed recovery restores all original values and kinds including Use Native. Show the resulting lock state. Use disposable offline inputs only.",
      "title": "The K07 test removes the interruption before exercising recovery",
      "trigger": "A remote desktop transition changes Use Native during a guarded run, leaving a preference delta outside the ordinary console allowance."
    },
    {
      "acceptance_ids": [
        "KI12A4"
      ],
      "actual": "Get-KmcPreferenceDeltaText always says the lock stays for a screen-only refusal, even when called during a completed-transaction recovery preflight before a new lock exists. It also excludes three normally admitted names before comparing their types, although the validator rejects a non-Binary change to any of them. A mixed screen and invalid-kind change can consequently be described as screen-only.",
      "basis": {
        "consequence": "An operator can receive an incorrect assurance about exclusion or overlook an unexpected non-display preference change while reviewing a blocked recovery.",
        "evidence": "PersistenceProfileProtection.ps1 lines 330\u2013340 skip names and assert lock state unconditionally. Lines 365\u2013367 reject invalid kinds. Recover-KmcPersistenceProfile.ps1 lines 28\u201330 and 65 perform preflight before lock acquisition at line 92. PersistenceProfileProtection.ps1 line 492 explicitly requires no lock for the fresh post-transaction path.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The candidate introduces this diagnostic helper into shared settlement and recovery validation.",
        "reference": "KI12A4",
        "related_to": []
      },
      "blocking_rationale": "Safe reporting is explicitly required for K07. The shared refusal message makes claims contradicted by an existing supported caller.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Report only verified facts about the refusal and lock state. Classify a delta as display-only only after accounting for unexpected changes to normally permitted keys.",
      "id": "R1-F2",
      "location": {
        "file": "scripts/runtime/PersistenceProfileProtection.ps1",
        "line": 340
      },
      "priority": "P1",
      "requested_correction": "Make lock reporting dependent on the actual caller's verified ownership or leave it to that caller. Suppress routine startup keys only when their changes satisfy the existing admission rules. Retain the existing refusal policy and avoid attributing unrelated changes to a remote desktop.",
      "requested_evidence": "Provide disposable checks for a held launch lock, a fresh post-transaction recovery preflight with no lock, and a screen change combined with an invalid kind for a normally admitted session key. Verify the reported facts and unchanged state in each case.",
      "title": "Preference refusal can misreport lock ownership and hide a mixed delta",
      "trigger": "Run a fresh -AfterTransactionRecovery preflight with a refused display change, or combine a display change with a Binary-to-DWord change to unity.player_session_count_h922449978."
    },
    {
      "acceptance_ids": [
        "KI12A3"
      ],
      "actual": "The handoff credits two checks from Test-Chunk7SaveBoundaryProtocol.ps1 as owned-area autosave coverage. Those two checks inspect runner parameter registration. The separate Test-Chunk7OwnedAreaAutosaveBoundary.ps1 consumes the changed OwnedAreaAutosaveBoundaryTemplate.cs and is absent from the focused selection and supplied execution evidence.",
      "basis": {
        "consequence": "The original compile failure could remain, or the new overwrite and custody assertions could fail, while the gate and acceptance report still claim success.",
        "evidence": "The 0.3.3 release index line 43 names Test-Chunk7OwnedAreaAutosaveBoundary.ps1. Test-Chunk7NativeDiagnostics.ps1 lines 191 and 211 list the two distinct scripts. Test-RepairedHarnesses.ps1 line 13 selects only the quota and parameter script, reflected in gate log line 2038. The actual boundary script selects the changed template at line 9.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The first review found that the candidate's evidence table attributes a different script's result to the required compile path.",
        "reference": "KI12A3",
        "related_to": []
      },
      "blocking_rationale": "The named historical compile failure is an assigned requirement. Editing its template without evidence that it compiles and reaches its assertions leaves that requirement unverified.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The actual owned-area autosave boundary script compiles the extracted production observers against the repaired template and executes the positive and refusal cases, or the precise remaining impediment is identified.",
      "id": "R1-F3",
      "location": {
        "file": "docs/evidence/known-issues-2/older-scripts.md",
        "line": 48
      },
      "priority": "P1",
      "requested_correction": "Run the actual owned-area boundary script on the corrected candidate, retain its receipt or include it in the focused selection, and distinguish its results from the save-quota and runner-parameter checks in the handoff.",
      "requested_evidence": "Supply the candidate-bound OWNED AREA BOUNDARY summary and compile/test receipt, including successful first-save and staged-overwrite observations and refusal of foreign slot, seed and invalid staging cases. No native autosave is required.",
      "title": "The cited autosave evidence comes from a different harness",
      "trigger": "Run the recorded focused gate with an uncompilable or failing OwnedAreaAutosaveBoundaryTemplate.cs. None of the selected rows exercises that template."
    },
    {
      "acceptance_ids": [
        "KI12A3"
      ],
      "actual": "The handoff classifies a new 242-script survey on 0.3.9 and gives the historical 62 only a general sentence. It supplies no reconciliation of duplicate callers or overlap with the older selection. The developer report assigns the new survey's 13 missing-argument and two machine-related results to the older count. The older ledger explicitly identifies Test-AssemblyContracts as a missing-target invocation, which is absent from the new list of 13.",
      "basis": {
        "consequence": "Readers cannot determine which historical failures were invocation mistakes, shared child failures, missing evidence or independent defects. The reported totals imply a reconciliation that the supplied records do not establish.",
        "evidence": "docs/evidence/lower-overhead/INDEX.md lines 51\u201356 describe the 339-script survey, overlapping callers, the historical 62 and specifically Test-AssemblyContracts and Test-Chunk7ObservationLifetime. The new handoff lines 3\u201312 and 65\u201369 describe a different population. Its line 10 also records a passing stale bootstrap reader, contrary to treating every baseline wrapper mismatch as a child that stopped before assertions.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The enrolled mission explicitly requires historical classification, and this candidate supplies the replacement survey and acceptance claims.",
        "reference": "KI12A3,mission",
        "related_to": []
      },
      "blocking_rationale": "Separating missing arguments and duplicates in the older count is required work. A later survey with different selection criteria cannot establish that classification on its own.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Keep historical and current populations distinct, reconcile identifiable historical entries and duplicate child failures, and state exactly which old rows cannot be recovered.",
      "id": "R1-F4",
      "location": {
        "file": "docs/evidence/known-issues-2/older-scripts.md",
        "line": 69
      },
      "priority": "P2",
      "requested_correction": "Reconcile the available historical names and invocation evidence against their prerequisites and callers. Distinguish unique defects, duplicate wrappers, missing arguments and missing recordings. Explicitly identify any unavailable historical roster or log and limit the totals accordingly. Correct the baseline description to distinguish incomplete execution from an assertion-count mismatch or a passing stale expectation.",
      "requested_evidence": "Provide a traceable classification of the identifiable historical rows, including the missing Test-AssemblyContracts target and observation-lifetime overlap, with sources or an explicit record gap for the remainder. A broad historical rerun is unnecessary.",
      "title": "The new survey does not reconcile the historical 62 failures",
      "trigger": "Use the acceptance report to infer the number of distinct defects in the 0.3.6 survey or compare that survey with the 0.3.9 results."
    },
    {
      "acceptance_ids": [
        "KI12A2",
        "KI12A4"
      ],
      "actual": "The wrapper treats an empty expected string as a successful count check for T04, T05, T08 and eligibility. Any zero exit therefore passes those rows without a completion summary. The success branch also accepts a matching count alongside a missing-input message. Conversely, the UMM row fixes DATA's 25 passes and two unassessed references despite the child's supported variable reference inventory. The r05 row uses the 92-check missing-input count for the full path, which contains six additional checks.",
      "basis": {
        "consequence": "The wrapper can certify a child that ran no assertions and can reject a valid completion solely because the available loader references or recording-dependent checks differ. Its claim of enforcing each child's exact completion is unreliable.",
        "evidence": "Test-RepairedHarnesses.ps1 lines 31\u201338 and 56\u201360. Gate log lines 2054\u20132056 contain no child counts. The retained children emit named positive summaries in Test-ChargeOwnershipContracts.ps1 line 875, SixPairNativeOwnershipTests.cs line 160 and SixPairArchiveAdapterTemplate.cs line 482. Test-UmmLoaderContractChecks.ps1 lines 78\u201384 and 246\u2013272 derive the totals from available references. Test-Finalize2UpgradeReaders.ps1 lines 295\u2013313 distinguish the partial and full paths.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The candidate introduces the aggregate validator and asserts that it prevents early or incomplete success.",
        "reference": "guarantee:false_readiness,instruction:docs/VALIDATION-POLICY.md",
        "related_to": []
      },
      "blocking_rationale": "The new gate is the primary evidence for the retained checks. Its present acceptance rules conflict with the repository's requirement to reject zero-test selections and the mission's missing-recording distinction.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Verify each child's actual named completion result, nonzero required work and failure status. Distinguish missing recordings from completed validation and account for legitimate environment-dependent totals.",
      "id": "R1-F5",
      "location": {
        "file": "scripts/Test-RepairedHarnesses.ps1",
        "line": 56
      },
      "priority": "P2",
      "requested_correction": "Validate the relevant terminal summaries and exit codes for each child, reject missing-input or incomplete output on the success path, and report observed counts. Preserve meaningful fixed expectations where the suite is fixed. Handle valid UMM inventory variation and the distinct partial and full r05 paths without weakening identity checks.",
      "requested_evidence": "Show focused wrapper checks rejecting a zero-exit child with no completion summary, a reduced or failed required suite and a zero-exit missing-input result. Show acceptance of complete retained children and valid differing UMM inventories. Exercise result parsing with disposable output fixtures without representing them as genuine game recordings.",
      "title": "The focused wrapper can accept incomplete children and reject valid completions",
      "trigger": "A retained child exits successfully before emitting assertions, or a configured genuine UMM reference changes the assessed and unassessed totals."
    },
    {
      "acceptance_ids": [
        "KI12A4"
      ],
      "actual": "Test-RepairedHarnesses.ps1 accepts only Parallel and launches every child without build arguments. Test-Tiers forwards Configuration only to a focused script declaring it. The charge ownership and UMM checks consequently default to Release even when the selected tier built Debug.",
      "basis": {
        "consequence": "A Debug validation can inspect an old Release DLL and report a misleading pass, or fail on a clean Debug-only checkout because the required Release artifact is absent.",
        "evidence": "Test-Tiers.ps1 lines 10, 108\u2013109 and 257\u2013259 select and forward the configuration. Test-RepairedHarnesses.ps1 lines 2 and 46 discard it. Test-ChargeOwnershipContracts.ps1 lines 2 and 8 select bin/$Configuration/KingmakerMountedCombat.dll. Test-UmmLoaderContractChecks.ps1 lines 7 and 34 use the same configuration contract.",
        "kind": "regression",
        "origin": "first_review",
        "origin_rationale": "The newly added wrapper introduces this mismatch when used through the repository's supported focused-test entry point.",
        "reference": "file:scripts/Test-RepairedHarnesses.ps1",
        "related_to": []
      },
      "blocking_rationale": "The wrapper must preserve the selected artifact identity for the retained charge ownership check. The recorded Release run does not cover this supported configuration mismatch.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Children that consume a product build receive the same configuration selected by Test-Tiers.",
      "id": "R1-F6",
      "location": {
        "file": "scripts/Test-RepairedHarnesses.ps1",
        "line": 46
      },
      "priority": "P2",
      "requested_correction": "Declare the supported Configuration parameter on the wrapper and forward it to children that accept it. Keep the default Release behavior and avoid adding unsupported switches to source-only checks.",
      "requested_evidence": "Demonstrate that a Debug selection resolves the Debug product for charge ownership and loader inspection, and that Release continues to resolve Release. A focused argument or artifact-selection regression is sufficient.",
      "title": "The wrapper silently selects Release for a Debug validation",
      "trigger": "Select Test-RepairedHarnesses.ps1 through Test-Tiers.ps1 with -Configuration Debug, particularly when a previous Release build is present."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmc-codex-kmc-ki2-12-harness-20261231180125-e397-r01-014771",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "T06 reaches its reader checks and challenges invalid counts and assignments. T07 compiles the actual restore and carried-copy members and rejects four altered implementations. The city wrapper selects that repaired child. The recording readers preserve distinct missing-input outcomes. The bootstrap reader checks fourteen ordered identities against the active roster. The attack and observation checks reached their recorded assertions. The save-backed diagnostic guard rejects foreign Cavalier and Bear and Boar selections. K07 adds a refusal exercise, with reviewed recovery still unverified.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Howie retains the integration and publication decision after the required corrections and independent review.",
      "Any real run-specific recovery authority remains an owner decision outside this disposable offline mission."
    ],
    "scope_reviewed": "Reviewed KI12A1\u2013KI12A4 across the complete feature diff. Checked whether a green wrapper could omit a required child, accept partial work or inspect a different DLL, whether missing recordings could be mistaken for defects or successful replay, and whether ordinary restoration could be mistaken for reviewed recovery. Adjacent paths inspected include Test-Tiers, city and Chunk 7 callers, runtime game-result and request validators, area restore and owned-save observers, Ranger registration, assisted authorization, UMM reference selection, launch settlement and post-transaction profile recovery.",
    "unresolved_questions": [
      "Whether the original per-script roster and invocation records for the historical 62 can still be recovered.",
      "Whether the historical run-specific recovery procedure is available for an isolated offline exercise. The supplied candidate does not demonstrate it."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
