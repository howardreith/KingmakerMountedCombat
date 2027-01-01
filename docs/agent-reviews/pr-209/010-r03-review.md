<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-12-harness-20261231180125-e397 key=r03-review part=1/1 sha256=1d2873886d69047331cbc68f84b0b170af9847cab53fde9d8b4e07e9e2c69a57 -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `4a3be08908`

**Decision:** `changes_required` — The historical reconciliation is corrected and the focused gate now records the K07 exercise. Reviewed recovery remains unverified because the exercise still succeeds with inputs that the guarded recovery command rejects.

Continuation for Claude

Address R1-F1 using disposable offline inputs. Supply valid Mods and save inventories, matching transaction records and fixed reviewed hashes for both Params.xml and PlayerPrefs. Exercise the applicable guarded preflight, preview and locked revalidation before restoration. Demonstrate refusal of an otherwise admissible settings change after review, exact restoration and the resulting receipt and lock state. Keep the special display admission local to the disposable exercise. Preserve the existing live guards, avoid any real disconnect or native launch, and leave #71 unchanged. Retain candidate-bound output and distinguish simulated stages in the handoff. R1-F4 is verified and needs no further repair.

#### Findings

**R1-F1** · P1 · required_gap · blocks readiness — The K07 exercise still bypasses required recovery preflight checks
- Location: `scripts/Test-CavalierDisplay.ps1:82`; acceptance: KI12A4
- Basis: `requirement` — KI12A4,evidence:source:scripts/Test-CavalierDisplay.ps1:114,evidence:source:scripts/Test-RepairedHarnesses.ps1:60; origin: new_evidence (The newly captured gate output and isolated preference-hash case establish real progress on the existing finding. The repair leaves the previously identified invalid inventory fixture and refreshed Params.xml pin unchanged, so the same required recovery behavior remains unverified.)
- Consequence: The focused gate can report successful reviewed recovery for a fixture that the guarded procedure refuses before restoration. It also cannot detect an otherwise admissible Params.xml change occurring after review.
- Evidence: Test-CavalierDisplay.ps1 lines 82–108, 113–129 and 148–150 construct the incomplete transaction, refresh the Params.xml pin and simulate receipt creation. Recover-KmcPersistenceProfile.ps1 lines 46–52, 72–98 and 108–123 validate actual inventories, reviewed pins, preview, locked revalidation and final receipt creation. RuntimeHarness.Common.ps1 line 390 rejects the missing Mods root. Gate log lines 2120–2141 confirm the narrower exercise executed successfully.
- Trigger: Apply Recover-KmcPersistenceProfile.ps1 -AfterTransactionRecovery to the exercise's completed transaction following the simulated Use Native change. The missing Mods directory prevents the guarded inventory preflight from succeeding.
- Expected: The interrupted disposable state passes the applicable guarded recovery admission and nonmutating preview with valid transaction records and fixed review pins, then restores exactly after locked revalidation. Stale review inputs are refused without writes.
- Actual: The exercise still declares an uncreated Mods root, uses literal d/e inventory digests and writes a Mods receipt without schemaVersion. It calls the lower-level settings writer after acquiring the recovery lock, recalculates the expected Params.xml hash on every call and creates the success receipt itself. The new negative case changes the hash used by the test-local display predicate while supplying the correct current preference hash to the writer.
- Why it blocks / does not: KI12A4 explicitly requires verification of reviewed recovery. A successful lower-level preference write under simulated authority cannot establish that the guarded procedure admits and safely restores the interrupted state.
- Requested correction: Create valid disposable Mods and save inventories with matching transaction records. Exercise the guarded post-transaction recovery checks before preview and again under the recovery lock. Capture both settings hashes at review time and retain them across calls. Include an otherwise admissible Params.xml change after review. Verify the recovery's resulting receipt and lock disposition, and accurately identify simulated stages in the handoff. Keep all special authorization local to the disposable test.
- Requested evidence: Provide candidate-bound offline output showing valid inventory admission, a nonmutating preview before lock acquisition, refusal of stale reviewed settings without writes, locked revalidation, exact restoration of Params.xml and all preference values and kinds including Use Native, and correct receipt, lock release and replay refusal. No native run or live disconnect is needed.

#### Prior finding assessments

- **R1-F1** — `fix_rejected` — The candidate-bound log now confirms the 79 display checks, including the isolated mismatch in the test-local review predicate. The fixture still cannot pass the guarded inventory preflight, refreshes the expected Params.xml hash on each invocation and supplies its own recovery receipt. The required reviewed recovery remains unverified.
- **R1-F4** — `fix_verified` — The corrected handoff separates the preview.43 manifest and matching DLL from the 20 missing-recording cases. The seven categories reconcile to 62 distinct historical scripts. The survey direction agrees with the original ledger, the collection contains 189 distinct selections at both historical tags and HEAD, and three added bootstrap rejection cases explain the increase from 132 to 135. The handoff distinguishes the source count from a completed collection run.

#### Evidence assessment

- **Inspected:** The enrolled mission, developer report, transcript guide, prior findings ledger, repository instructions, validation policy, current handoffs and controller receipt.; The complete repair diff from 69ee6300257fdb0910bf90a7d28a05cc7b5e0c8d to H and relevant portions of the feature diff.; The historical release and lower-overhead ledgers, frozen preview.43 prerequisites, bootstrap reader and active companion roster.; The K07 exercise, guarded transaction and profile recovery entry points, inventory readers, display receipt validation, preference restoration and adjacent offline recovery tests.
- **Executed verification:** Confirmed HEAD matches H, the mission SHA-256 matches the enrolled contract, and the supplied gate log SHA-256 matches its controller receipt. The repair diff passed git diff --check.; The controller receipt records a clean, unchanged candidate on DATA running Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-RepairedHarnesses.ps1 in 545.8 seconds, with 9 stages passed and zero failed.; The gate log records 36 wrapper checks, 49 completed scripts, zero failures and two missing-input results. It confirms T06 with 12 checks, T07 with 15, owned-area autosave with 46, observation lifetime with 76, bootstrap with 135 and ordinary attack controls with 42.; The log separately records the absent r05 request after 92 checks and five missing eligibility recordings. The retained T04, T05 and T08 checks passed with 178, 42 and 51 assertions respectively.; Gate log lines 2082–2161 record all 79 display checks, including interrupted settlement refusal, retention of the launch lock, the new mismatched-review case, preference restoration and replay refusal.; Counted 62 distinct historical scripts across the corrected categories and 189 distinct NativeDiagnostics selections at v0.3.6, v0.3.8 and HEAD.
- **Source inspection only:** The city wrapper now selects the actual area-restore adapter. Its source requires successful execution of the positive checks and rejection of four compiled faulty variants.; The bootstrap reader's fourteen ordered identities agree with RangerCompanionOptions and HorseCompanionBlueprintService. Three additional rejection cases account for the increase from 132 to 135.; The K07 test substitutes a local display admission predicate and calls the settings writer directly. Its simulated transaction and hand-written recovery receipt omit checks performed by the guarded entry point.
- **Required gaps:** KI12A4 still lacks a successful disposable reviewed recovery through the applicable guarded admission and inventory checks with fixed settings pins.
- **Limitations:** The reviewer performed read-only inspection. No build, native game, registry operation or recovery workflow was run independently.; The foreground transcript was withheld. The separate eight-child city wrapper run, developer's temporary mutation experiment and reported DLL hash cannot be independently confirmed from the supplied receipt. The gate does confirm execution of the repaired area-restore child.; The original survey logs and unavailable historical game recordings were outside the supplied inputs. The historical reconciliation was checked against the repository ledger and script definitions.; No live Remote Desktop interruption was attempted or required.

#### Summary

- **Delivered behavior:** The repaired harnesses reach their recorded offline assertions, retain the three earlier passes and distinguish the two missing-recording results. The historical reconciliation is corrected. The K07 exercise demonstrates safe refusal and typed preference restoration under a disposable lock, with guarded recovery admission still outstanding.
- **Scope reviewed:** Round 3 correction of R1-F1 and R1-F4 across Test-CavalierDisplay.ps1, Test-RepairedHarnesses.ps1 and older-scripts.md. Adjacent paths inspected include transaction recovery, profile recovery, inventory and preference guards, Cavalier display receipts, existing recovery fixtures, the city wrapper and area-restore child, bootstrap roster validation, historical survey selection and the focused gate's result handling.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether the authentic r05 request or the five eligibility recordings can be recovered remains unknown. The mission permits their explicit missing-input disposition.
- **Remaining owner review:** Decide whether to retain or retire checks whose authentic historical recordings remain unavailable.; Review the draft for integration after the outstanding recovery verification is resolved. Publication and installation remain outside this review.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d162-2c10-7c81-8e25-1714e212b68c`, duration 280.6s, response sha256 `5bc446cee82d808cce89185e7a65564c9060e6060c5385dc3334f64cc586b298`, request `kmc-codex-kmc-ki2-12-harness-20261231180125-e397-r03-77b938`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "4a3be08908856709f7972577b33aba4a39992ac7",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The historical reconciliation is corrected and the focused gate now records the K07 exercise. Reviewed recovery remains unverified because the exercise still succeeds with inputs that the guarded recovery command rejects.\n\nContinuation for Claude\n\nAddress R1-F1 using disposable offline inputs. Supply valid Mods and save inventories, matching transaction records and fixed reviewed hashes for both Params.xml and PlayerPrefs. Exercise the applicable guarded preflight, preview and locked revalidation before restoration. Demonstrate refusal of an otherwise admissible settings change after review, exact restoration and the resulting receipt and lock state. Keep the special display admission local to the disposable exercise. Preserve the existing live guards, avoid any real disconnect or native launch, and leave #71 unchanged. Retain candidate-bound output and distinguish simulated stages in the handoff. R1-F4 is verified and needs no further repair.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed HEAD matches H, the mission SHA-256 matches the enrolled contract, and the supplied gate log SHA-256 matches its controller receipt. The repair diff passed git diff --check.",
      "The controller receipt records a clean, unchanged candidate on DATA running Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-RepairedHarnesses.ps1 in 545.8 seconds, with 9 stages passed and zero failed.",
      "The gate log records 36 wrapper checks, 49 completed scripts, zero failures and two missing-input results. It confirms T06 with 12 checks, T07 with 15, owned-area autosave with 46, observation lifetime with 76, bootstrap with 135 and ordinary attack controls with 42.",
      "The log separately records the absent r05 request after 92 checks and five missing eligibility recordings. The retained T04, T05 and T08 checks passed with 178, 42 and 51 assertions respectively.",
      "Gate log lines 2082\u20132161 record all 79 display checks, including interrupted settlement refusal, retention of the launch lock, the new mismatched-review case, preference restoration and replay refusal.",
      "Counted 62 distinct historical scripts across the corrected categories and 189 distinct NativeDiagnostics selections at v0.3.6, v0.3.8 and HEAD."
    ],
    "inspected": [
      "The enrolled mission, developer report, transcript guide, prior findings ledger, repository instructions, validation policy, current handoffs and controller receipt.",
      "The complete repair diff from 69ee6300257fdb0910bf90a7d28a05cc7b5e0c8d to H and relevant portions of the feature diff.",
      "The historical release and lower-overhead ledgers, frozen preview.43 prerequisites, bootstrap reader and active companion roster.",
      "The K07 exercise, guarded transaction and profile recovery entry points, inventory readers, display receipt validation, preference restoration and adjacent offline recovery tests."
    ],
    "limitations": [
      "The reviewer performed read-only inspection. No build, native game, registry operation or recovery workflow was run independently.",
      "The foreground transcript was withheld. The separate eight-child city wrapper run, developer's temporary mutation experiment and reported DLL hash cannot be independently confirmed from the supplied receipt. The gate does confirm execution of the repaired area-restore child.",
      "The original survey logs and unavailable historical game recordings were outside the supplied inputs. The historical reconciliation was checked against the repository ledger and script definitions.",
      "No live Remote Desktop interruption was attempted or required."
    ],
    "required_gaps": [
      "KI12A4 still lacks a successful disposable reviewed recovery through the applicable guarded admission and inventory checks with fixed settings pins."
    ],
    "source_inspection_only": [
      "The city wrapper now selects the actual area-restore adapter. Its source requires successful execution of the positive checks and rejection of four compiled faulty variants.",
      "The bootstrap reader's fourteen ordered identities agree with RangerCompanionOptions and HorseCompanionBlueprintService. Three additional rejection cases account for the increase from 132 to 135.",
      "The K07 test substitutes a local display admission predicate and calls the settings writer directly. Its simulated transaction and hand-written recovery receipt omit checks performed by the guarded entry point."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "KI12A4"
      ],
      "actual": "The exercise still declares an uncreated Mods root, uses literal d/e inventory digests and writes a Mods receipt without schemaVersion. It calls the lower-level settings writer after acquiring the recovery lock, recalculates the expected Params.xml hash on every call and creates the success receipt itself. The new negative case changes the hash used by the test-local display predicate while supplying the correct current preference hash to the writer.",
      "basis": {
        "consequence": "The focused gate can report successful reviewed recovery for a fixture that the guarded procedure refuses before restoration. It also cannot detect an otherwise admissible Params.xml change occurring after review.",
        "evidence": "Test-CavalierDisplay.ps1 lines 82\u2013108, 113\u2013129 and 148\u2013150 construct the incomplete transaction, refresh the Params.xml pin and simulate receipt creation. Recover-KmcPersistenceProfile.ps1 lines 46\u201352, 72\u201398 and 108\u2013123 validate actual inventories, reviewed pins, preview, locked revalidation and final receipt creation. RuntimeHarness.Common.ps1 line 390 rejects the missing Mods root. Gate log lines 2120\u20132141 confirm the narrower exercise executed successfully.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The newly captured gate output and isolated preference-hash case establish real progress on the existing finding. The repair leaves the previously identified invalid inventory fixture and refreshed Params.xml pin unchanged, so the same required recovery behavior remains unverified.",
        "reference": "KI12A4,evidence:source:scripts/Test-CavalierDisplay.ps1:114,evidence:source:scripts/Test-RepairedHarnesses.ps1:60",
        "related_to": []
      },
      "blocking_rationale": "KI12A4 explicitly requires verification of reviewed recovery. A successful lower-level preference write under simulated authority cannot establish that the guarded procedure admits and safely restores the interrupted state.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The interrupted disposable state passes the applicable guarded recovery admission and nonmutating preview with valid transaction records and fixed review pins, then restores exactly after locked revalidation. Stale review inputs are refused without writes.",
      "id": "R1-F1",
      "location": {
        "file": "scripts/Test-CavalierDisplay.ps1",
        "line": 82
      },
      "priority": "P1",
      "requested_correction": "Create valid disposable Mods and save inventories with matching transaction records. Exercise the guarded post-transaction recovery checks before preview and again under the recovery lock. Capture both settings hashes at review time and retain them across calls. Include an otherwise admissible Params.xml change after review. Verify the recovery's resulting receipt and lock disposition, and accurately identify simulated stages in the handoff. Keep all special authorization local to the disposable test.",
      "requested_evidence": "Provide candidate-bound offline output showing valid inventory admission, a nonmutating preview before lock acquisition, refusal of stale reviewed settings without writes, locked revalidation, exact restoration of Params.xml and all preference values and kinds including Use Native, and correct receipt, lock release and replay refusal. No native run or live disconnect is needed.",
      "title": "The K07 exercise still bypasses required recovery preflight checks",
      "trigger": "Apply Recover-KmcPersistenceProfile.ps1 -AfterTransactionRecovery to the exercise's completed transaction following the simulated Use Native change. The missing Mods directory prevents the guarded inventory preflight from succeeding."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F1",
      "rationale": "The candidate-bound log now confirms the 79 display checks, including the isolated mismatch in the test-local review predicate. The fixture still cannot pass the guarded inventory preflight, refreshes the expected Params.xml hash on each invocation and supplies its own recovery receipt. The required reviewed recovery remains unverified."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "The corrected handoff separates the preview.43 manifest and matching DLL from the 20 missing-recording cases. The seven categories reconcile to 62 distinct historical scripts. The survey direction agrees with the original ledger, the collection contains 189 distinct selections at both historical tags and HEAD, and three added bootstrap rejection cases explain the increase from 132 to 135. The handoff distinguishes the source count from a completed collection run."
    }
  ],
  "request_id": "kmc-codex-kmc-ki2-12-harness-20261231180125-e397-r03-77b938",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repaired harnesses reach their recorded offline assertions, retain the three earlier passes and distinguish the two missing-recording results. The historical reconciliation is corrected. The K07 exercise demonstrates safe refusal and typed preference restoration under a disposable lock, with guarded recovery admission still outstanding.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Decide whether to retain or retire checks whose authentic historical recordings remain unavailable.",
      "Review the draft for integration after the outstanding recovery verification is resolved. Publication and installation remain outside this review."
    ],
    "scope_reviewed": "Round 3 correction of R1-F1 and R1-F4 across Test-CavalierDisplay.ps1, Test-RepairedHarnesses.ps1 and older-scripts.md. Adjacent paths inspected include transaction recovery, profile recovery, inventory and preference guards, Cavalier display receipts, existing recovery fixtures, the city wrapper and area-restore child, bootstrap roster validation, historical survey selection and the focused gate's result handling.",
    "unresolved_questions": [
      "Whether the authentic r05 request or the five eligibility recordings can be recovered remains unknown. The mission permits their explicit missing-input disposition."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
