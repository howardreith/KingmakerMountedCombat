<!-- agent-review:v1 enrollment=kmc-codex-resized-riders-20261229081811-a6f9 key=r06-review part=1/1 sha256=e67ea37c19d47f20664d9ea3943a88a2b86962f414a6c7edfa8f717811b02317 -->
### Codex GPT-6.3 Astra — review — round 6 — candidate `397bdf26fa`

**Decision:** `changes_required` — The restoration exception is now independently attributable to the owner. The native evidence supports the gameplay corrections. One provenance error remains in the revised handoff: three historical release tests are counted as executions of the resized-riders branch.

Continuation for Claude

Correct the scope of the run index and corresponding draft and report. The retained records establish 45 resized-riders attempts, comprising 25 on OLD LAPTOP and 20 on DATA, including one pre-launch refusal. The other three DATA entries are historical release comparisons. Preserve their original identities and verdicts. Separate feature-build observations already cover the relevant controls. This is a records-only correction that requires no new game execution, gameplay change or restoration work.

#### Findings

**R4-F5** · P2 · required_gap · blocks readiness — Separate historical release comparisons from resized-riders executions
- Location: `CURRENT.md:79`; acceptance: exit:3, mission
- Basis: `requirement` — exit:3,mission,evidence:source:CURRENT.md:79-130; origin: new_evidence (The correction introduced an explicit assertion that all 48 records belong to this branch. Comparing that new assertion with the retained transaction metadata exposes a remaining error in the same owner-facing provenance obligation.)
- Consequence: The owner receives an inflated count of native executions attributable to the feature and can mistake historical release comparisons for validation performed on resized-riders builds.
- Evidence: The revised CURRENT.md:79 claims 48 branch runs. The runtime-result.json files for cav08-plan-horse-held-01 and cav08-plan-horse-rear-01 identify codex/mounted-combat-release-0.3.4 at ab990e1f on December 28 before the first feature commit. cav08-plan-small-saddles-04 identifies codex/mounted-combat-release-0.3.2 at 97b2255e on December 27. Independent enumeration by recorded branch yields 20 DATA attempts and 25 unique OLD LAPTOP runs. The three historical records are the complete difference from the revised index.
- Trigger: Using the revised 48-run index to determine which native tests were actually performed on the feature branch.
- Expected: The handoff, draft and report distinguish native attempts on the resized-riders branch from historical release comparisons and preserve each execution's original source and verdict.
- Actual: CURRENT.md describes all 48 entries as runs of this branch. Three DATA entries predate the first resized-riders commit and identify different release branches. The actual feature total is 45 attempts, including the refused launch. The developer report also includes the three historical passes as required validation without identifying their release provenance beyond the abbreviated commits.
- Why it blocks / does not: Accurate provenance of the native results is an explicit final checkpoint requirement. The historical records carry correct individual hashes, but the new aggregate attribution is demonstrably incorrect.
- Requested correction: Identify the 45 feature attempts separately from the three historical DATA comparisons. Reconcile the totals and validation descriptions in the handoff, draft and report. Retain the historical rows with their actual release identities if useful.
- Requested evidence: A corrected records-only account reconcilable with the existing runtime-result.json branch, commit and start-time fields and the recovered laptop summaries. No additional game runs are needed.

#### Prior finding assessments

- **R4-F1** — `fix_verified` — The scoped transcript matches the controller's session identity and recorded file hash. The developer named cav08-plan-horse-fades-01 and described both settings changes. The subsequent question explicitly covered Params.xml, screen settings and lock recovery. The reply at 17:36:30 UTC is recorded as human-originated and suggestion-accepted. The combined recovery at 17:37:31 UTC independently matches the original Mods and save digests. The first launcher FAIL and retained settings differences remain disclosed. This establishes the owner-authorized exception without claiming exact restoration of those settings.
- **R4-F5** — `fix_rejected` — Verified the corrected separation of game, reader, restoration and launcher outcomes, including the unlaunched savepaused-03 and the successfully read horse-fades-01. Verified both formerly omitted laptop runs, the two laptop runs on 9722fc1d, and the Centipede's absent control with zero warnings and refusal events. The new assertion that all 48 entries are branch executions remains incorrect because three DATA records belong to earlier release branches. The remaining correction concerns provenance alone.

#### Evidence assessment

- **Inspected:** Mission, repository validation policy, AGENTS.md, CURRENT.md, AUTONOMOUS-RESUME.md, current support contract, developer report, prior findings ledger and controller gate records.; The requested 25a180b2..397bdf26 repair, feature build history, movement policy and interruption handling, original-body profile resolution, save waiting, combat restoration and associated readers.; Retained DATA and OLD LAPTOP evidence, the scoped owner transcript, historical release metadata, corrected reader results and the locally retained draft PR text.
- **Executed verification:** Confirmed the controller's focused Candidate receipt for 397bdf26faf5ef2ee49d7c99d94c753c00273b4e and verified its log hash. All nine stages passed in 351.1 seconds, including 1,838 component checks and 31 Mount approach route checks.; Compared all 48 indexed records against retained requests, game results, launcher results, source and DLL identities, fixture hashes, elapsed times and restoration records. Independently enumerated 20 DATA resized-riders transactions and 25 unique OLD LAPTOP resized-riders runs.; Verified the four-message owner-disposition extract against its recorded SHA-256 and the controller's developer session identity. Compared the first DATA transaction, recovery digests, profile snapshots and subsequent settlement receipts.; Examined the original and corrected OLD LAPTOP movement traces, turn-based controls, Horse and Mammoth growth observations, refused controls, simultaneous Bear resize evidence and DATA cold-load archive identities. Inspected representative retained images.; Confirmed that the correction changes only CURRENT.md and that the feature and correction diffs pass git diff --check.
- **Source inspection only:** Inspected the movement refresh and former-path handling, neighboring command and cancellation behavior, profile resolution, scale retention, deferred save and combat restoration paths without executing them.; Inspected the timing, refusal, saddle-transition and save readers and their regression coverage. Native observations were assessed separately from source inspection.
- **Required gaps:** R4-F5 remains open for the incorrect attribution of three historical DATA release runs to the resized-riders branch.
- **Limitations:** This read-only review did not run a build, launch Kingmaker, contact GitHub or change the installation. The live draft PR body could not be independently queried.; The foreground session transcript is withheld. The scoped owner-disposition extract and retained execution records were available for inspection.; OLD LAPTOP results retain their primary unknown status. Recovered summaries establish 18 passes and seven test-failed outcomes. Only the transferred subset of images was available.; The earlier whole-plan and specialized offline suite totals were not independently rerun.

#### Summary

- **Delivered behavior:** OLD LAPTOP reproduced natural mid-walk Enlarge Person expiry with one order, a stationary Huge Horse and a rider radius change from 0.7576 to 0.5000 m. The original order stopped at 3.4912 m against a 3.3636 m limit and was refused. The corrected order shortened its radius and mounted at 3.2447 m. Held, Medium, shrinking-companion and fresh-order controls support the result. Turn-based game time remained frozen, with controlled removal separately recorded as a refusal. The retained evidence also supports original-body seats, ordinary dismounts, growth transitions, action accounting and cold restoration.
- **Scope reviewed:** Round 6 records-only correction and both pending findings, with adjacent inspection of command admission, approach refresh, interruption and delivery, profile and seat resolution, refusal controls, saddle transitions, deferred saves, combat clocks, exploration pair restoration, launcher settlement and recovered laptop evidence. Historical release comparisons were checked against the branch-specific execution records.
- **Pending later-phase work:** none
- **Unresolved questions:** The reported 48-entry evidence collection includes three earlier release comparisons. The handoff still needs to distinguish those from the 45 feature attempts.
- **Remaining owner review:** Visual acceptance of the riding poses and documented clipping or standing appearance.; Human play acceptance, disposition of the older polymorph presentation issue and the eventual draft PR decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c91c-38d2-78d0-b0fd-7feef21383ec`, duration 565.1s, response sha256 `0922365aa1c66af1318cb30897759d16441822f57025e9dfe85a1a713a49753d`, request `kmc-codex-resized-riders-20261229081811-a6f9-r06-021336`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "397bdf26faf5ef2ee49d7c99d94c753c00273b4e",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The restoration exception is now independently attributable to the owner. The native evidence supports the gameplay corrections. One provenance error remains in the revised handoff: three historical release tests are counted as executions of the resized-riders branch.\n\nContinuation for Claude\n\nCorrect the scope of the run index and corresponding draft and report. The retained records establish 45 resized-riders attempts, comprising 25 on OLD LAPTOP and 20 on DATA, including one pre-launch refusal. The other three DATA entries are historical release comparisons. Preserve their original identities and verdicts. Separate feature-build observations already cover the relevant controls. This is a records-only correction that requires no new game execution, gameplay change or restoration work.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's focused Candidate receipt for 397bdf26faf5ef2ee49d7c99d94c753c00273b4e and verified its log hash. All nine stages passed in 351.1 seconds, including 1,838 component checks and 31 Mount approach route checks.",
      "Compared all 48 indexed records against retained requests, game results, launcher results, source and DLL identities, fixture hashes, elapsed times and restoration records. Independently enumerated 20 DATA resized-riders transactions and 25 unique OLD LAPTOP resized-riders runs.",
      "Verified the four-message owner-disposition extract against its recorded SHA-256 and the controller's developer session identity. Compared the first DATA transaction, recovery digests, profile snapshots and subsequent settlement receipts.",
      "Examined the original and corrected OLD LAPTOP movement traces, turn-based controls, Horse and Mammoth growth observations, refused controls, simultaneous Bear resize evidence and DATA cold-load archive identities. Inspected representative retained images.",
      "Confirmed that the correction changes only CURRENT.md and that the feature and correction diffs pass git diff --check."
    ],
    "inspected": [
      "Mission, repository validation policy, AGENTS.md, CURRENT.md, AUTONOMOUS-RESUME.md, current support contract, developer report, prior findings ledger and controller gate records.",
      "The requested 25a180b2..397bdf26 repair, feature build history, movement policy and interruption handling, original-body profile resolution, save waiting, combat restoration and associated readers.",
      "Retained DATA and OLD LAPTOP evidence, the scoped owner transcript, historical release metadata, corrected reader results and the locally retained draft PR text."
    ],
    "limitations": [
      "This read-only review did not run a build, launch Kingmaker, contact GitHub or change the installation. The live draft PR body could not be independently queried.",
      "The foreground session transcript is withheld. The scoped owner-disposition extract and retained execution records were available for inspection.",
      "OLD LAPTOP results retain their primary unknown status. Recovered summaries establish 18 passes and seven test-failed outcomes. Only the transferred subset of images was available.",
      "The earlier whole-plan and specialized offline suite totals were not independently rerun."
    ],
    "required_gaps": [
      "R4-F5 remains open for the incorrect attribution of three historical DATA release runs to the resized-riders branch."
    ],
    "source_inspection_only": [
      "Inspected the movement refresh and former-path handling, neighboring command and cancellation behavior, profile resolution, scale retention, deferred save and combat restoration paths without executing them.",
      "Inspected the timing, refusal, saddle-transition and save readers and their regression coverage. Native observations were assessed separately from source inspection."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "exit:3",
        "mission"
      ],
      "actual": "CURRENT.md describes all 48 entries as runs of this branch. Three DATA entries predate the first resized-riders commit and identify different release branches. The actual feature total is 45 attempts, including the refused launch. The developer report also includes the three historical passes as required validation without identifying their release provenance beyond the abbreviated commits.",
      "basis": {
        "consequence": "The owner receives an inflated count of native executions attributable to the feature and can mistake historical release comparisons for validation performed on resized-riders builds.",
        "evidence": "The revised CURRENT.md:79 claims 48 branch runs. The runtime-result.json files for cav08-plan-horse-held-01 and cav08-plan-horse-rear-01 identify codex/mounted-combat-release-0.3.4 at ab990e1f on December 28 before the first feature commit. cav08-plan-small-saddles-04 identifies codex/mounted-combat-release-0.3.2 at 97b2255e on December 27. Independent enumeration by recorded branch yields 20 DATA attempts and 25 unique OLD LAPTOP runs. The three historical records are the complete difference from the revised index.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The correction introduced an explicit assertion that all 48 records belong to this branch. Comparing that new assertion with the retained transaction metadata exposes a remaining error in the same owner-facing provenance obligation.",
        "reference": "exit:3,mission,evidence:source:CURRENT.md:79-130",
        "related_to": []
      },
      "blocking_rationale": "Accurate provenance of the native results is an explicit final checkpoint requirement. The historical records carry correct individual hashes, but the new aggregate attribution is demonstrably incorrect.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The handoff, draft and report distinguish native attempts on the resized-riders branch from historical release comparisons and preserve each execution's original source and verdict.",
      "id": "R4-F5",
      "location": {
        "file": "CURRENT.md",
        "line": 79
      },
      "priority": "P2",
      "requested_correction": "Identify the 45 feature attempts separately from the three historical DATA comparisons. Reconcile the totals and validation descriptions in the handoff, draft and report. Retain the historical rows with their actual release identities if useful.",
      "requested_evidence": "A corrected records-only account reconcilable with the existing runtime-result.json branch, commit and start-time fields and the recovered laptop summaries. No additional game runs are needed.",
      "title": "Separate historical release comparisons from resized-riders executions",
      "trigger": "Using the revised 48-run index to determine which native tests were actually performed on the feature branch."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F1",
      "rationale": "The scoped transcript matches the controller's session identity and recorded file hash. The developer named cav08-plan-horse-fades-01 and described both settings changes. The subsequent question explicitly covered Params.xml, screen settings and lock recovery. The reply at 17:36:30 UTC is recorded as human-originated and suggestion-accepted. The combined recovery at 17:37:31 UTC independently matches the original Mods and save digests. The first launcher FAIL and retained settings differences remain disclosed. This establishes the owner-authorized exception without claiming exact restoration of those settings."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R4-F5",
      "rationale": "Verified the corrected separation of game, reader, restoration and launcher outcomes, including the unlaunched savepaused-03 and the successfully read horse-fades-01. Verified both formerly omitted laptop runs, the two laptop runs on 9722fc1d, and the Centipede's absent control with zero warnings and refusal events. The new assertion that all 48 entries are branch executions remains incorrect because three DATA records belong to earlier release branches. The remaining correction concerns provenance alone."
    }
  ],
  "request_id": "kmc-codex-resized-riders-20261229081811-a6f9-r06-021336",
  "round": 6,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "OLD LAPTOP reproduced natural mid-walk Enlarge Person expiry with one order, a stationary Huge Horse and a rider radius change from 0.7576 to 0.5000 m. The original order stopped at 3.4912 m against a 3.3636 m limit and was refused. The corrected order shortened its radius and mounted at 3.2447 m. Held, Medium, shrinking-companion and fresh-order controls support the result. Turn-based game time remained frozen, with controlled removal separately recorded as a refusal. The retained evidence also supports original-body seats, ordinary dismounts, growth transitions, action accounting and cold restoration.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Visual acceptance of the riding poses and documented clipping or standing appearance.",
      "Human play acceptance, disposition of the older polymorph presentation issue and the eventual draft PR decision."
    ],
    "scope_reviewed": "Round 6 records-only correction and both pending findings, with adjacent inspection of command admission, approach refresh, interruption and delivery, profile and seat resolution, refusal controls, saddle transitions, deferred saves, combat clocks, exploration pair restoration, launcher settlement and recovered laptop evidence. Historical release comparisons were checked against the branch-specific execution records.",
    "unresolved_questions": [
      "The reported 48-entry evidence collection includes three earlier release comparisons. The handoff still needs to distinguish those from the 45 feature attempts."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
