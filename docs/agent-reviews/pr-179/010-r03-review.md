<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r03-review part=1/1 sha256=6e82a18b1ff923c1793ccd7005d12ba903634dec96246e98ecd9dba5c75eba41 -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `75ec985759`

**Decision:** `changes_required` — Four of the six pending repairs are verified. The recovery reader still rejects legitimate Smilodon and delayed Elk records, and the separate Cavalier plan validation lacks inspectable execution evidence. The controller's focused Candidate gate passed.

Continuation for Claude
Correct the recovery interval so that cleanup or repositioning following the observation cannot count as an intervening order. Exercise the complete declared step sequences, including successors that begin in the observation's frame, and retain the negative controls for actual intervention, repeated attacks and spending. Supply the planned selection and candidate-bound execution records for the applicable Cavalier plan checks, using existing records where valid. Preserve the successful gate and earlier evidence, respect the assigned validation budget, and obtain independent clearance before launching Kingmaker. No additional qualification campaign is requested.

#### Findings

**R1-F7** · P1 · defect · blocks readiness — Recovery checks mistake same-frame cleanup for an intervening order
- Location: `scripts/runtime/MountedPounceChecks.ps1:98`; acceptance: exit:1, exit:2, mission
- Basis: `regression` — file:scripts/runtime/MountedPounceChecks.ps1; origin: repair_regression (Round 3 supplies the missing observation states but introduces this timestamp-based intervention test. It leaves the same recovery obligation unresolved for the actual complete records.)
- Consequence: A valid real-time Smilodon recovery and a valid delayed Elk recovery will be reported as failed even when there is no repeat command, attack or payment. This prevents the required experiment from establishing quiet recovery.
- Evidence: MountedPounceChecks.ps1 lines 98-99 apply the inclusive predicate. RuntimeAutomationHost.CavalierPlan.cs lines 42-54, 129-139 and 191-220 advance nested steps without a frame boundary when the iterator completes. RuntimeAutomationHost.CavalierPlanSteps.cs lines 106-114 return PlanFrames(0) for this observation. The successors are declared at bearboar-smilodon-charge.json lines 40-41 and pounce-late.json lines 40-41. Test-MountedPounceReader.ps1 lines 60-67 omit them. A read-only reproduction of the predicate rejected both successors.
- Trigger: The eight-second wait completes, rested records the mount and foe, and the fixture immediately starts its declared cleanup or repositioning step.
- Expected: Only steps strictly between the charge and its recovery observation count as possible fixture intervention. Later cleanup or setup is excluded even when its start time equals the observation time. Repeat attacks and payment remain checked through the observation.
- Actual: Assert-PounceQuiet selects rows by an inclusive start-time comparison with the rested observation and a lower event-count bound. A plain observation returns PlanFrames(0), so the next step starts in the same frame and at the same game time. The complete Smilodon record consequently includes clear/remove in the purported intervening steps, and pounce-late includes back-3/place. Both are rejected. Add-Rest stops building its synthetic record at rested, hiding the failure.
- Why it blocks / does not: The mission expressly requires the first-batch Smilodon to demonstrate no second routine after recovery. The newly repaired reader rejects the declared valid sequence before it can establish that result.
- Requested correction: Bound the intervening steps by their ordered positions in the validated run, or an equivalent unambiguous sequence boundary. Preserve the command and payment event window, readiness, current reach and orderStopped checks. Extend the synthetic reader fixtures to include the following declared steps.
- Requested evidence: Show passing offline recovery records for the complete Smilodon, delayed Elk and Stop sequences with same-frame successors. Show rejection of a genuine intervening order, an early or missing observation, an unavailable or unreachable foe, fixture cancellation, a repeat attack and an additional payment.

**R1-F10** · P2 · evidence_gap · blocks readiness — The separate Cavalier plan run cannot be verified from the supplied evidence
- Location: `scripts/Test-MountedPounceSelection.ps1:7`; acceptance: exit:2, mission
- Basis: `required_evidence` — mission,exit:2,evidence:source:scripts/Test-CavalierPlan.ps1:718-718,evidence:source:scripts/cavalier/CavalierOrderWorld.cs:681-681; origin: new_evidence (Round 3 reports that the previously outstanding suite now passed and supplies a new gate receipt and source references. Inspection confirms the gate's selection but cannot establish the separate suite's execution, so the pending evidence obligation remains.)
- Consequence: The reviewer cannot confirm the required validation of the changed plan admission, foundation, compiled engine and mounted-charge controls before the first launch.
- Evidence: The foreground transcript identifies only the focused receipt. Its log lines 3787-3801 enumerate the twelve focused checks. Test-MountedPounceSelection.ps1 lines 3-8 exclude the separate suite. The newly cited Test-CavalierPlan.ps1 line 718 includes Test-MountChargePlan.ps1, and CavalierOrderWorld.cs line 681 concerns the repaired simulation. Both are source evidence. The reported PLAN UNION result and separate build identity appear only in the developer's validation claim.
- Trigger: The candidate proceeds to live testing on the strength of the focused receipt and the developer's uncorroborated separate-suite result.
- Expected: The reviewer can inspect the planned selection and actual candidate-bound pass/fail records for the applicable Cavalier plan coverage, including the repaired reader behavior.
- Actual: The developer reports a successful six-part Test-CavalierPlan.ps1 run and a separate selection file. The supplied transcript points only to the focused controller receipt. That receipt lists twelve scripts, and Test-MountedPounceSelection.ps1 explicitly excludes the plan suite. Neither the separate execution records nor the reported -Plan output are available in the review inputs.
- Why it blocks / does not: Mission section 4 requires planning and confirming the affected Cavalier plan checks before live use. The successful controller gate establishes the other selected checks. A developer success summary alone cannot establish the remaining execution.
- Requested correction: Make the existing selection output and valid separate execution records available through the review evidence route. Identify the source commit, build, commands, shard coverage and combined verdict. Run any affected checks still lacking valid evidence within the assigned limits. Preserve prior results and keep private raw logs outside Git.
- Requested evidence: Inspectable Test-Tiers -Plan output and candidate-bound execution output covering plan admission, foundation, compiled engine and mounted-charge controls. For a sharded run, include the shard outcomes and coverage reconciliation. Explicitly identify failures or incomplete coverage.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — StartNativeAttack now requires this exact command in the mount's Standard slot and records ownership. The installed-contract checks establish the native charge, cooldown, movement and attack-mode branches. The passing extracted-method tests cover owning, displaced and absent slots, independent restrictions, both combat modes, nested calls, cancellation, exceptions and subsequent ordinary attacks.
- **R1-F10** — `fix_rejected` — The candidate-bound focused gate is verified. The separate suite is now reported as completed, but its cited source lines establish inclusion only. The supplied evidence contains no independently inspectable selection file or execution records for that run.
- **R1-F2** — `fix_verified` — PlanMountReach now measures ordinary reach. The charged strike adds its own tolerance separately, and a carried attack is also bounded by the actual admission radius. The shared loss-boundary check uses ordinary reach. The recorded reader tests cover 2.39 m and 2.43 m around a 2.40 m ordinary radius and retain the charged-target tolerance case.
- **R1-F4** — `fix_verified` — Interrupted command-end records now capture target invalidity and life, actor capability and pending interruption state. The reader requires effective death at termination and rejects an unexplained native ending without the additional causal observations. Stop requires cancellation with the target still valid. The passing reader regressions exercise later death, competing interruption, Stop, additional swings and replacement attacks.
- **R1-F7** — `fix_rejected` — The actual rested observations, current positions, readiness, intervention and payment checks address the previous missing-state problem. The new time-based filter nevertheless includes following steps from the same frame, deterministically rejecting the complete Smilodon and delayed Elk records. The passing synthetic examples end before those steps.
- **R1-F9** — `fix_verified` — The comparison now starts with the encounter's activation history after initiative and inspects the fixture's ended-turn arrays. The recorded tests cover both initiative arrangements, early mount-owned or passed turns, a consumed initial rider turn, duplicate preparation, missing activation and a subsequent tested turn.

#### Evidence assessment

- **Inspected:** Mission, repository instructions, validation policy, current handoffs, developer report, transcript, prior findings ledger, controller receipt and complete focused log.; All 21 files in the repair diff from 28751b54abea8dc536af3b80d712d0cc569ecd00, with targeted inspection of the wider feature diff and affected callers.; Installed-contract branch checks, command-local planning model, runtime trace schema, step scheduling and state capture, shared charge and Pounce readers, plan declarations, manifest, offline worlds and test selection.
- **Executed verification:** Verified the snapshot HEAD, mission digest, repair diff and clean git diff --check result using read-only commands.; Verified the controller receipt and its log SHA-256 ef67c5677d5d6e8d333e3401f194c54185e3bd2adc539350ab20714fef3bac81. The DATA offline Candidate gate on 75ec985759aeae1370db8663fb6080932fbef343 passed all nine stages in 349.9 seconds with an unchanged worktree.; Confirmed all twelve focused scripts exited successfully, including 78 mounted-start checks, 135 mounted-reader checks and 36 attack-order contract checks. The installed Kingmaker assembly check reported 853 passes and zero failures. The recorded DLL SHA-256 is d4816f064385ac16a9093ba13e49e9b8e8ddd47f6b46be4101b8f0d0c91003d4.; Independently checked the manifest's plan hashes using the repository's line-ending normalization. No mismatches were found. The eleven mission plans and their assertion companions are present, with no save steps in those cases.; Reproduced the recovery filter using the declared plan successors and equal observation/successor timestamps in a read-only PowerShell expression. It selected and rejected clear/remove and back-3/place. It also selected lend/inject, which is an allowed operation.
- **Source inspection only:** Immediate and delayed command ownership, retarget suppression, charge bonus attribution, pending Mighty Charge resolution and interruption cleanup were traced through their affected callers.; Checked the guarded plan declarations, fixture admission paths and existing restoration boundaries. The feature leaves the guarded launch and restoration machinery unchanged. Live restoration is due with the native evidence.; Inspected the separate Cavalier plan suite's admission, foundation, compiled-engine and mounted-charge controls. Their inclusion in source does not establish execution.
- **Required gaps:** R1-F7 requires a recovery reader that accepts complete production-shaped quiet sequences and rejects genuine intervening orders.; R1-F10 requires inspectable selection and execution evidence for the affected Cavalier plan checks on the reviewed inputs.
- **Limitations:** The foreground transcript supplies only the controller gate receipt. The reported separate six-part Cavalier plan execution, its union result, the associated build and tiers-plan-r3.txt were unavailable for independent inspection.; The reviewer performed read-only inspection and small in-memory checks. No builds, repository test workflows, installation operations or native runs were initiated. Kingmaker was not run on DATA or OLD LAPTOP.; Native timing, attack delivery, actual resource consumption and restoration remain unverified at this intermediate checkpoint. The native target-loss fallback infers its cause from the command-end observations when the command has no named cause.

#### Summary

- **Delivered behavior:** The candidate restricts the native Pounce replan to the charging mount's own command, separates ordinary replacement reach from charged reach, records interruption conditions and checks paired initiative from the encounter's start. The focused offline gate passes. Two pre-launch obligations remain open.
- **Scope reviewed:** Round 3 corrections and all six pending findings, with wider inspection of immediate StrikeWithRider and delayed TryExecuteAction admission, StartNativeAttack, native restrictions, both retarget paths, charge effects and push settlement, command terminal capture, opportunity isolation, fixture scheduling, observation and turn records, shared charge readers, recovery assertions, guarded manifests and offline selection evidence.
- **Pending later-phase work:** After independent clearance, run chosen-pounce first and the declared guarded batches within the remaining workflow allowance. Preserve machine, build, fixture, reader, attack, payment and restoration evidence for every attempt.; Establish actual immediate and delayed routines, live eligibility changes, target loss and interruption, both initiative orders, bonus isolation, Mighty Charge ordering and unmounted controls in Kingmaker.; Complete the final independent review and measured draft documentation with explicit dispositions for any outstanding cases.
- **Unresolved questions:** The delayed fixture's timing and whether the intervention reliably occurs after the third native swing remain predictions for the authorized game runs.
- **Remaining owner review:** Howie's human-play and visual acceptance, review with ChatGPT, and eventual merge decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c82d-ee28-7b30-b70f-d3aabcbb1885`, duration 531.9s, response sha256 `071b807816dc80ff31eacfa56de5dd15d52fec0859165cc577ed0e081a41961c`, request `kmc-codex-mounted-charge-pounce-20261230101048-6c18-r03-522ae3`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "75ec985759aeae1370db8663fb6080932fbef343",
  "checkpoint_id": "before-native",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "Four of the six pending repairs are verified. The recovery reader still rejects legitimate Smilodon and delayed Elk records, and the separate Cavalier plan validation lacks inspectable execution evidence. The controller's focused Candidate gate passed.\n\nContinuation for Claude\nCorrect the recovery interval so that cleanup or repositioning following the observation cannot count as an intervening order. Exercise the complete declared step sequences, including successors that begin in the observation's frame, and retain the negative controls for actual intervention, repeated attacks and spending. Supply the planned selection and candidate-bound execution records for the applicable Cavalier plan checks, using existing records where valid. Preserve the successful gate and earlier evidence, respect the assigned validation budget, and obtain independent clearance before launching Kingmaker. No additional qualification campaign is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the snapshot HEAD, mission digest, repair diff and clean git diff --check result using read-only commands.",
      "Verified the controller receipt and its log SHA-256 ef67c5677d5d6e8d333e3401f194c54185e3bd2adc539350ab20714fef3bac81. The DATA offline Candidate gate on 75ec985759aeae1370db8663fb6080932fbef343 passed all nine stages in 349.9 seconds with an unchanged worktree.",
      "Confirmed all twelve focused scripts exited successfully, including 78 mounted-start checks, 135 mounted-reader checks and 36 attack-order contract checks. The installed Kingmaker assembly check reported 853 passes and zero failures. The recorded DLL SHA-256 is d4816f064385ac16a9093ba13e49e9b8e8ddd47f6b46be4101b8f0d0c91003d4.",
      "Independently checked the manifest's plan hashes using the repository's line-ending normalization. No mismatches were found. The eleven mission plans and their assertion companions are present, with no save steps in those cases.",
      "Reproduced the recovery filter using the declared plan successors and equal observation/successor timestamps in a read-only PowerShell expression. It selected and rejected clear/remove and back-3/place. It also selected lend/inject, which is an allowed operation."
    ],
    "inspected": [
      "Mission, repository instructions, validation policy, current handoffs, developer report, transcript, prior findings ledger, controller receipt and complete focused log.",
      "All 21 files in the repair diff from 28751b54abea8dc536af3b80d712d0cc569ecd00, with targeted inspection of the wider feature diff and affected callers.",
      "Installed-contract branch checks, command-local planning model, runtime trace schema, step scheduling and state capture, shared charge and Pounce readers, plan declarations, manifest, offline worlds and test selection."
    ],
    "limitations": [
      "The foreground transcript supplies only the controller gate receipt. The reported separate six-part Cavalier plan execution, its union result, the associated build and tiers-plan-r3.txt were unavailable for independent inspection.",
      "The reviewer performed read-only inspection and small in-memory checks. No builds, repository test workflows, installation operations or native runs were initiated. Kingmaker was not run on DATA or OLD LAPTOP.",
      "Native timing, attack delivery, actual resource consumption and restoration remain unverified at this intermediate checkpoint. The native target-loss fallback infers its cause from the command-end observations when the command has no named cause."
    ],
    "required_gaps": [
      "R1-F7 requires a recovery reader that accepts complete production-shaped quiet sequences and rejects genuine intervening orders.",
      "R1-F10 requires inspectable selection and execution evidence for the affected Cavalier plan checks on the reviewed inputs."
    ],
    "source_inspection_only": [
      "Immediate and delayed command ownership, retarget suppression, charge bonus attribution, pending Mighty Charge resolution and interruption cleanup were traced through their affected callers.",
      "Checked the guarded plan declarations, fixture admission paths and existing restoration boundaries. The feature leaves the guarded launch and restoration machinery unchanged. Live restoration is due with the native evidence.",
      "Inspected the separate Cavalier plan suite's admission, foundation, compiled-engine and mounted-charge controls. Their inclusion in source does not establish execution."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "exit:1",
        "exit:2",
        "mission"
      ],
      "actual": "Assert-PounceQuiet selects rows by an inclusive start-time comparison with the rested observation and a lower event-count bound. A plain observation returns PlanFrames(0), so the next step starts in the same frame and at the same game time. The complete Smilodon record consequently includes clear/remove in the purported intervening steps, and pounce-late includes back-3/place. Both are rejected. Add-Rest stops building its synthetic record at rested, hiding the failure.",
      "basis": {
        "consequence": "A valid real-time Smilodon recovery and a valid delayed Elk recovery will be reported as failed even when there is no repeat command, attack or payment. This prevents the required experiment from establishing quiet recovery.",
        "evidence": "MountedPounceChecks.ps1 lines 98-99 apply the inclusive predicate. RuntimeAutomationHost.CavalierPlan.cs lines 42-54, 129-139 and 191-220 advance nested steps without a frame boundary when the iterator completes. RuntimeAutomationHost.CavalierPlanSteps.cs lines 106-114 return PlanFrames(0) for this observation. The successors are declared at bearboar-smilodon-charge.json lines 40-41 and pounce-late.json lines 40-41. Test-MountedPounceReader.ps1 lines 60-67 omit them. A read-only reproduction of the predicate rejected both successors.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "Round 3 supplies the missing observation states but introduces this timestamp-based intervention test. It leaves the same recovery obligation unresolved for the actual complete records.",
        "reference": "file:scripts/runtime/MountedPounceChecks.ps1",
        "related_to": []
      },
      "blocking_rationale": "The mission expressly requires the first-batch Smilodon to demonstrate no second routine after recovery. The newly repaired reader rejects the declared valid sequence before it can establish that result.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Only steps strictly between the charge and its recovery observation count as possible fixture intervention. Later cleanup or setup is excluded even when its start time equals the observation time. Repeat attacks and payment remain checked through the observation.",
      "id": "R1-F7",
      "location": {
        "file": "scripts/runtime/MountedPounceChecks.ps1",
        "line": 98
      },
      "priority": "P1",
      "requested_correction": "Bound the intervening steps by their ordered positions in the validated run, or an equivalent unambiguous sequence boundary. Preserve the command and payment event window, readiness, current reach and orderStopped checks. Extend the synthetic reader fixtures to include the following declared steps.",
      "requested_evidence": "Show passing offline recovery records for the complete Smilodon, delayed Elk and Stop sequences with same-frame successors. Show rejection of a genuine intervening order, an early or missing observation, an unavailable or unreachable foe, fixture cancellation, a repeat attack and an additional payment.",
      "title": "Recovery checks mistake same-frame cleanup for an intervening order",
      "trigger": "The eight-second wait completes, rested records the mount and foe, and the fixture immediately starts its declared cleanup or repositioning step."
    },
    {
      "acceptance_ids": [
        "exit:2",
        "mission"
      ],
      "actual": "The developer reports a successful six-part Test-CavalierPlan.ps1 run and a separate selection file. The supplied transcript points only to the focused controller receipt. That receipt lists twelve scripts, and Test-MountedPounceSelection.ps1 explicitly excludes the plan suite. Neither the separate execution records nor the reported -Plan output are available in the review inputs.",
      "basis": {
        "consequence": "The reviewer cannot confirm the required validation of the changed plan admission, foundation, compiled engine and mounted-charge controls before the first launch.",
        "evidence": "The foreground transcript identifies only the focused receipt. Its log lines 3787-3801 enumerate the twelve focused checks. Test-MountedPounceSelection.ps1 lines 3-8 exclude the separate suite. The newly cited Test-CavalierPlan.ps1 line 718 includes Test-MountChargePlan.ps1, and CavalierOrderWorld.cs line 681 concerns the repaired simulation. Both are source evidence. The reported PLAN UNION result and separate build identity appear only in the developer's validation claim.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "Round 3 reports that the previously outstanding suite now passed and supplies a new gate receipt and source references. Inspection confirms the gate's selection but cannot establish the separate suite's execution, so the pending evidence obligation remains.",
        "reference": "mission,exit:2,evidence:source:scripts/Test-CavalierPlan.ps1:718-718,evidence:source:scripts/cavalier/CavalierOrderWorld.cs:681-681",
        "related_to": []
      },
      "blocking_rationale": "Mission section 4 requires planning and confirming the affected Cavalier plan checks before live use. The successful controller gate establishes the other selected checks. A developer success summary alone cannot establish the remaining execution.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The reviewer can inspect the planned selection and actual candidate-bound pass/fail records for the applicable Cavalier plan coverage, including the repaired reader behavior.",
      "id": "R1-F10",
      "location": {
        "file": "scripts/Test-MountedPounceSelection.ps1",
        "line": 7
      },
      "priority": "P2",
      "requested_correction": "Make the existing selection output and valid separate execution records available through the review evidence route. Identify the source commit, build, commands, shard coverage and combined verdict. Run any affected checks still lacking valid evidence within the assigned limits. Preserve prior results and keep private raw logs outside Git.",
      "requested_evidence": "Inspectable Test-Tiers -Plan output and candidate-bound execution output covering plan admission, foundation, compiled engine and mounted-charge controls. For a sharded run, include the shard outcomes and coverage reconciliation. Explicitly identify failures or incomplete coverage.",
      "title": "The separate Cavalier plan run cannot be verified from the supplied evidence",
      "trigger": "The candidate proceeds to live testing on the strength of the focused receipt and the developer's uncorroborated separate-suite result."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "StartNativeAttack now requires this exact command in the mount's Standard slot and records ownership. The installed-contract checks establish the native charge, cooldown, movement and attack-mode branches. The passing extracted-method tests cover owning, displaced and absent slots, independent restrictions, both combat modes, nested calls, cancellation, exceptions and subsequent ordinary attacks."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F10",
      "rationale": "The candidate-bound focused gate is verified. The separate suite is now reported as completed, but its cited source lines establish inclusion only. The supplied evidence contains no independently inspectable selection file or execution records for that run."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "PlanMountReach now measures ordinary reach. The charged strike adds its own tolerance separately, and a carried attack is also bounded by the actual admission radius. The shared loss-boundary check uses ordinary reach. The recorded reader tests cover 2.39 m and 2.43 m around a 2.40 m ordinary radius and retain the charged-target tolerance case."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "Interrupted command-end records now capture target invalidity and life, actor capability and pending interruption state. The reader requires effective death at termination and rejects an unexplained native ending without the additional causal observations. Stop requires cancellation with the target still valid. The passing reader regressions exercise later death, competing interruption, Stop, additional swings and replacement attacks."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F7",
      "rationale": "The actual rested observations, current positions, readiness, intervention and payment checks address the previous missing-state problem. The new time-based filter nevertheless includes following steps from the same frame, deterministically rejecting the complete Smilodon and delayed Elk records. The passing synthetic examples end before those steps."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F9",
      "rationale": "The comparison now starts with the encounter's activation history after initiative and inspects the fixture's ended-turn arrays. The recorded tests cover both initiative arrangements, early mount-owned or passed turns, a consumed initial rider turn, duplicate preparation, missing activation and a subsequent tested turn."
    }
  ],
  "request_id": "kmc-codex-mounted-charge-pounce-20261230101048-6c18-r03-522ae3",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate restricts the native Pounce replan to the charging mount's own command, separates ordinary replacement reach from charged reach, records interruption conditions and checks paired initiative from the encounter's start. The focused offline gate passes. Two pre-launch obligations remain open.",
    "pending_later_phase_work": [
      "After independent clearance, run chosen-pounce first and the declared guarded batches within the remaining workflow allowance. Preserve machine, build, fixture, reader, attack, payment and restoration evidence for every attempt.",
      "Establish actual immediate and delayed routines, live eligibility changes, target loss and interruption, both initiative orders, bonus isolation, Mighty Charge ordering and unmounted controls in Kingmaker.",
      "Complete the final independent review and measured draft documentation with explicit dispositions for any outstanding cases."
    ],
    "remaining_owner_review": [
      "Howie's human-play and visual acceptance, review with ChatGPT, and eventual merge decision."
    ],
    "scope_reviewed": "Round 3 corrections and all six pending findings, with wider inspection of immediate StrikeWithRider and delayed TryExecuteAction admission, StartNativeAttack, native restrictions, both retarget paths, charge effects and push settlement, command terminal capture, opportunity isolation, fixture scheduling, observation and turn records, shared charge readers, recovery assertions, guarded manifests and offline selection evidence.",
    "unresolved_questions": [
      "The delayed fixture's timing and whether the intervention reliably occurs after the third native swing remain predictions for the authorized game runs."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
