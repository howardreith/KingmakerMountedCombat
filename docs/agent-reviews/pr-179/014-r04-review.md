<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r04-review part=1/1 sha256=c6b9a6b6706a0501485e9df0815285095ecb65c000b02c688b03292998120f4c -->
### Codex GPT-6.3 Astra — review — round 4 — candidate `02760bd233`

**Decision:** `checkpoint_passed` — Both pending findings are resolved. The recovery reader now distinguishes intervening orders from same-frame cleanup, and the separate Cavalier suite has independently inspectable execution evidence tied to this candidate and its DLL. The experiment supports the required immediate and delayed comparisons. The candidate passes the pre-launch checkpoint. Native gameplay and restoration results remain pending.

#### Findings

None.

#### Prior finding assessments

- **R1-F7** — `fix_verified` — Assert-PounceQuiet now selects only steps strictly between the validated charge and observation positions. The Smilodon clear, delayed Elk back-3 and Stop lend successors fall outside that interval even when they share the observation's timestamp. The event window still extends through the observation, and readiness, current reach, living combatants and fixture cancellation checks remain intact. The recorded 141-check reader run covers the complete recovery sequences and rejects intervening orders, misplaced or missing observations, early recovery, unavailable foes, cancellation, repeat attacks and additional payment.
- **R1-F10** — `fix_verified` — The separate selection and execution records are now accessible. I verified the selection and record hashes, all six shard hashes, the candidate SHA and the matching unchanged gate DLL. Independent reconciliation found all 1,343 keyed checks executed exactly once with zero failures. The logs include the affected plan admissions, the foundation comparison for 1,403 declared runs, the compiled engine probe with 180 passing checks and mounted-charge positive and negative controls.

#### Evidence assessment

- **Inspected:** Mission, repository instructions, validation policy, current handoffs, developer report, prior-finding ledger and controller evidence.; Round 3 to round 4 repair diff, feature scope and relevant merge-base changes in the charge implementation, diagnostics, fixtures and readers.; The external tiers-plan-r4.txt selection, wave-r4/RECORD.txt, checks.txt, plan0.txt through plan5.txt, PlanShard.ps1 and PlanUnion.ps1.; Recovery reader and synthetic cases, actual plan step production, observation state capture, event attribution, manifest admission and assertion dispatch.
- **Executed verification:** Verified the controller's DATA focused-gate receipt and log SHA-256 for commit 02760bd233c46ba81240b95f325407fbda55807c. Candidate passed 9/9 stages in 359.5 seconds with an unchanged worktree.; Confirmed all 12 focused scripts exited successfully, including 141 mounted Pounce reader checks and 78 stand-in planner checks. The recorded build passed 1,825 component checks and 853 Kingmaker assembly checks.; Inspected the separate DATA Cavalier suite record and six complete execution logs. Verified their SHA-256 hashes and independently reconciled all 1,343 keyed checks across six parts, each executed exactly once, with 6,070 distinct normalized checks and zero failures. The recorded duration was 1,058 seconds.; Confirmed the separate suite's before-and-after DLL SHA-256 matches the focused gate's d4816f064385ac16a9093ba13e49e9b8e8ddd47f6b46be4101b8f0d0c91003d4. Inspected successful plan admission, foundation selection, compiled engine probe and mounted-charge control outputs.; Independently verified all 218 manifest plan hashes using the reader's LF normalization and checked the recovery intervals against the three declared plan sequences. The repair diff also passed git diff --check.
- **Source inspection only:** Exact Standard-slot ownership, command-local native planning, live eligibility, charge bonus isolation, joint and delayed ownership, target-loss continuation and deferred bull-rush settlement were examined in source alongside the recorded offline contract checks.; The three recovery observations and their same-frame successors were traced through the runtime iterator, state writer, generic evidence validator and plan-specific assertions.; Guarded transaction and restoration suitability were assessed through the existing safety paths and recorded offline harness results. No live restoration occurred.
- **Required gaps:** none
- **Limitations:** This was a read-only review. I confirmed recorded DATA execution and performed independent read-only evidence checks without rebuilding, launching Kingmaker or running installation workflows.; The recovery fixtures synthesize records from the relevant charge through subsequent plan steps. Actual engine timing, native attack rebuilding and delivery remain unobserved.; The planning output displays the default development budget. The executed controller gate records the assigned mounted-pounce-20261230 budget and 38.23 minutes remaining at gate completion. Current live allowance must be checked at admission.

#### Summary

- **Delivered behavior:** The draft provides command-local mounted Pounce planning and structured evidence for individual attacks, payment, eligibility, target identity and recovery. The corrected reader accepts the declared same-frame cleanup sequences while preserving its rejection of genuine interventions and repeat spending. Both outstanding pre-launch obligations are verified.
- **Scope reviewed:** Round 4 correction against 75ec985759aeae1370db8663fb6080932fbef343, with the earlier whole-draft review and relevant merge-base changes checked for context. Adjacent paths included native planning and slot ownership, joint strike and delayed handoff, target-loss handling, charge modifiers, bull-rush settlement, runtime step iteration, observation and event boundaries, generic charge ownership and payment validation, Bareback and Cavalier plan assertions, focused selection, fixture admission and guarded restoration.
- **Pending later-phase work:** Begin with the guarded chosen-pounce case after current executor, budget, artifact identity and WhatIf checks. Retain the complete attack trace, action ledger and restoration disposition.; Measure the real-time Smilodon, Leopard, Elk and rider-only controls, both initiative arrangements and the unmounted comparison.; Obtain direct delayed-delivery, changing-eligibility, target-loss, interruption, reaction, ordinary-attack and Mighty Charge evidence. Establish whether the planned timing actually occurs.; Preserve failed and recovered verdicts, bind evidence to the tested build and readers, verify exact restoration after each attempt, and complete the final independent review.
- **Unresolved questions:** Will the native delayed Elk fixture establish genuine unavailability at joint impact and the intended feature changes during the wait?; Will native execution deliver the expected full routines and interruption timing while preserving exactly-once spending and bonus isolation?
- **Remaining owner review:** Human gameplay acceptance and the eventual merge decision remain with Howie.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c853-1f09-7e43-ad34-66e2cee486a2`, duration 246.0s, response sha256 `72d524f5f78548a02742bc0ad650a6f1454fd71ab409e1efd89f3946a8cd75d5`, request `kmc-codex-mounted-charge-pounce-20261230101048-6c18-r04-79b788`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "02760bd233c46ba81240b95f325407fbda55807c",
  "checkpoint_id": "before-native",
  "checkpoint_type": "intermediate",
  "decision": "checkpoint_passed",
  "decision_rationale": "Both pending findings are resolved. The recovery reader now distinguishes intervening orders from same-frame cleanup, and the separate Cavalier suite has independently inspectable execution evidence tied to this candidate and its DLL. The experiment supports the required immediate and delayed comparisons. The candidate passes the pre-launch checkpoint. Native gameplay and restoration results remain pending.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller's DATA focused-gate receipt and log SHA-256 for commit 02760bd233c46ba81240b95f325407fbda55807c. Candidate passed 9/9 stages in 359.5 seconds with an unchanged worktree.",
      "Confirmed all 12 focused scripts exited successfully, including 141 mounted Pounce reader checks and 78 stand-in planner checks. The recorded build passed 1,825 component checks and 853 Kingmaker assembly checks.",
      "Inspected the separate DATA Cavalier suite record and six complete execution logs. Verified their SHA-256 hashes and independently reconciled all 1,343 keyed checks across six parts, each executed exactly once, with 6,070 distinct normalized checks and zero failures. The recorded duration was 1,058 seconds.",
      "Confirmed the separate suite's before-and-after DLL SHA-256 matches the focused gate's d4816f064385ac16a9093ba13e49e9b8e8ddd47f6b46be4101b8f0d0c91003d4. Inspected successful plan admission, foundation selection, compiled engine probe and mounted-charge control outputs.",
      "Independently verified all 218 manifest plan hashes using the reader's LF normalization and checked the recovery intervals against the three declared plan sequences. The repair diff also passed git diff --check."
    ],
    "inspected": [
      "Mission, repository instructions, validation policy, current handoffs, developer report, prior-finding ledger and controller evidence.",
      "Round 3 to round 4 repair diff, feature scope and relevant merge-base changes in the charge implementation, diagnostics, fixtures and readers.",
      "The external tiers-plan-r4.txt selection, wave-r4/RECORD.txt, checks.txt, plan0.txt through plan5.txt, PlanShard.ps1 and PlanUnion.ps1.",
      "Recovery reader and synthetic cases, actual plan step production, observation state capture, event attribution, manifest admission and assertion dispatch."
    ],
    "limitations": [
      "This was a read-only review. I confirmed recorded DATA execution and performed independent read-only evidence checks without rebuilding, launching Kingmaker or running installation workflows.",
      "The recovery fixtures synthesize records from the relevant charge through subsequent plan steps. Actual engine timing, native attack rebuilding and delivery remain unobserved.",
      "The planning output displays the default development budget. The executed controller gate records the assigned mounted-pounce-20261230 budget and 38.23 minutes remaining at gate completion. Current live allowance must be checked at admission."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Exact Standard-slot ownership, command-local native planning, live eligibility, charge bonus isolation, joint and delayed ownership, target-loss continuation and deferred bull-rush settlement were examined in source alongside the recorded offline contract checks.",
      "The three recovery observations and their same-frame successors were traced through the runtime iterator, state writer, generic evidence validator and plan-specific assertions.",
      "Guarded transaction and restoration suitability were assessed through the existing safety paths and recorded offline harness results. No live restoration occurred."
    ]
  },
  "findings": [],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F7",
      "rationale": "Assert-PounceQuiet now selects only steps strictly between the validated charge and observation positions. The Smilodon clear, delayed Elk back-3 and Stop lend successors fall outside that interval even when they share the observation's timestamp. The event window still extends through the observation, and readiness, current reach, living combatants and fixture cancellation checks remain intact. The recorded 141-check reader run covers the complete recovery sequences and rejects intervening orders, misplaced or missing observations, early recovery, unavailable foes, cancellation, repeat attacks and additional payment."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F10",
      "rationale": "The separate selection and execution records are now accessible. I verified the selection and record hashes, all six shard hashes, the candidate SHA and the matching unchanged gate DLL. Independent reconciliation found all 1,343 keyed checks executed exactly once with zero failures. The logs include the affected plan admissions, the foundation comparison for 1,403 declared runs, the compiled engine probe with 180 passing checks and mounted-charge positive and negative controls."
    }
  ],
  "request_id": "kmc-codex-mounted-charge-pounce-20261230101048-6c18-r04-79b788",
  "round": 4,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The draft provides command-local mounted Pounce planning and structured evidence for individual attacks, payment, eligibility, target identity and recovery. The corrected reader accepts the declared same-frame cleanup sequences while preserving its rejection of genuine interventions and repeat spending. Both outstanding pre-launch obligations are verified.",
    "pending_later_phase_work": [
      "Begin with the guarded chosen-pounce case after current executor, budget, artifact identity and WhatIf checks. Retain the complete attack trace, action ledger and restoration disposition.",
      "Measure the real-time Smilodon, Leopard, Elk and rider-only controls, both initiative arrangements and the unmounted comparison.",
      "Obtain direct delayed-delivery, changing-eligibility, target-loss, interruption, reaction, ordinary-attack and Mighty Charge evidence. Establish whether the planned timing actually occurs.",
      "Preserve failed and recovered verdicts, bind evidence to the tested build and readers, verify exact restoration after each attempt, and complete the final independent review."
    ],
    "remaining_owner_review": [
      "Human gameplay acceptance and the eventual merge decision remain with Howie."
    ],
    "scope_reviewed": "Round 4 correction against 75ec985759aeae1370db8663fb6080932fbef343, with the earlier whole-draft review and relevant merge-base changes checked for context. Adjacent paths included native planning and slot ownership, joint strike and delayed handoff, target-loss handling, charge modifiers, bull-rush settlement, runtime step iteration, observation and event boundaries, generic charge ownership and payment validation, Bareback and Cavalier plan assertions, focused selection, fixture admission and guarded restoration.",
    "unresolved_questions": [
      "Will the native delayed Elk fixture establish genuine unavailability at joint impact and the intended feature changes during the wait?",
      "Will native execution deliver the expected full routines and interruption timing while preserving exactly-once spending and bonus isolation?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
