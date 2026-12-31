<!-- agent-review:v1 enrollment=kmc-codex-resized-riders-20261229081811-a6f9 key=r02-review part=1/1 sha256=2b9bf46f54f1f9c697aabd207a44bb6cd1512b6bbc490aff87f25f27f85b3767 -->
### Codex GPT-6.3 Astra — review — round 2 — candidate `2121789452`

**Decision:** `changes_required` — All five original findings have verified repairs. Three regressions remain in observer cleanup, controlled-removal sampling and rejection-counter validation. They should be corrected before the first game run.

Continuation for Claude

Keep the instrumented gameplay baseline unchanged. Ensure the trace is disposed if the plan loses custody before Watch first runs. Preserve a moving, still-buffed observation immediately before controlled removal, including when ordinary frame sampling would discard it. Restore exact integer validation of rejected dispatches while retaining the two supported size-refusal outcomes.

Exercise these boundaries offline alongside the existing positive and negative controls, then resubmit the clean candidate through the focused gate. Keep the natural-expiry requirements and existing safety guards intact. Native observations and any gameplay correction remain subsequent work.

#### Findings

**R2-F1** · P1 · defect · blocks readiness — Release the observer when custody ends before Watch starts
- Location: `src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.MountApproach.cs:43`; acceptance: exit:2, mission
- Basis: `regression` — file:src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.MountApproach.cs; origin: repair_regression (The repair moved the using block from the acquiring parent into a lazily started child iterator. This creates a new uncovered lifetime before the repaired settlement wait begins.)
- Consequence: A stopped plan can retain the static active trace, its actor references, subscription and Harmony hooks beyond the diagnostic step. Subsequent callbacks can observe an aborted fixture, and another trace cannot start.
- Evidence: RuntimeAutomationHost.MountApproach.cs lines 43–46 acquire the observer before yielding. MountApproachTrace.cs lines 60–70 install hooks and lines 145–159 defer disposal ownership to the child iterator. RuntimeAutomationHost.CavalierPlan.cs lines 42–62 check custody before each MoveNext and dispose the stack. PlanRelease disposes only the separate CavalierPlanTrace. CavalierPlanProbe.cs lines 875–881 already model loss of custody before a child starts.
- Trigger: The launcher closes its launch phase or another admission check fails after trace construction and before PlanFlatten first advances Watch.
- Expected: Every successfully constructed trace has an active disposal guard before any subsequent custody check or yield can interrupt the plan.
- Actual: PlanTracedMount constructs MountApproachTrace and installs its five hooks and EventBus subscription before yielding Watch. The only enclosing disposal is inside Watch, whose iterator body has not yet run. PlanFlatten calls live() before the first MoveNext of that child. If this check throws, disposing the unstarted iterator does not enter its using block, and the parent has no disposal guard.
- Why it blocks / does not: The native experiment must release its observers on loss of custody. The repository explicitly requires bounded instrumentation and cleanup on exceptional exits.
- Requested correction: Keep disposal ownership in the acquiring iterator across the nested yield, or acquire the observer inside a lifetime that is already protected when construction completes. Preserve the existing partial-trace and timeout handling.
- Requested evidence: Exercise the actual PlanFlatten custody boundary immediately after observer acquisition and before the child starts. Verify no click occurs, the hooks and subscription are released, and a subsequent trace can be created. Retain the delayed-delivery and timeout cases.

**R2-F2** · P2 · defect · blocks readiness — Preserve the moving sample before controlled size removal
- Location: `src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.MountApproach.cs:54`; acceptance: exit:1, mission
- Basis: `regression` — file:scripts/runtime/MountApproachChecks.ps1; origin: repair_regression (The new pre-expiry movement predicate correctly closes the original false positive, but the controlled fixture was not adapted to preserve the observation that predicate now requires.)
- Consequence: The required controlled turn-based boundary can be reported as unexercised solely because the recorder discarded evidence available immediately before its own removal. This can obscure the predicted stopping-distance failure and waste a bounded native attempt.
- Evidence: MountApproachTrace.cs lines 162–179 retain a stable moving sample every fifth frame and omit position from the key. RuntimeAutomationHost.MountApproach.cs lines 54–59 remove the effect at 0.5 m and force only the post-removal row. MountApproachChecks.ps1 lines 74–80 require the preceding retained row to show 0.3 m. Test-MountApproachReader.ps1 lines 33 and 53 use unthinned 0.5 m increments and remove at 1 m. docs/CHUNK6A-COMBAT-MOUNT.md line 1671 documents a native approach tick of 0.1219 m.
- Trigger: During horse-fades-tb's lost step, the rider crosses 0.5 m in four or five moving frames without another change in the recorder's sampling key.
- Expected: A controlled removal after observed movement preserves a still-buffed, pending, moving observation immediately before the effect is removed, independently of ordinary frame thinning.
- Actual: The repaired reader requires the last retained buffed row to show at least 0.3 m of movement. The turn-based fixture removes the effect at 0.5 m after calling Frame, which can discard that frame and the previous three moving frames. With stable trace keys and 0.1219 m per frame, the first moving row is retained at 0.1219 m and removal occurs on the fifth moving frame at 0.6095 m. The reader therefore rejects a correctly timed controlled removal. The new synthetic positive fixture instead removes at 1 m and retains every walking row.
- Why it blocks / does not: The proposed experiment must distinguish an actual movement boundary from a missed window. The fixture controls this removal and can preserve the decisive observation without changing gameplay or relaxing the reader.
- Requested correction: Retain the pre-removal boundary explicitly when the controlled trigger fires. Keep natural-expiry evidence independent and retain the existing movement and pending-command requirements.
- Requested evidence: Cover a steady walk that crosses 0.5 m before the next retained periodic frame, using the production sampling cadence. Show that the controlled boundary qualifies, a missing pre-removal movement observation still fails, and the stale-radius outcome reaches its distance diagnosis.

**R2-F3** · P2 · defect · blocks readiness — Keep rejected-dispatch counts strictly integral
- Location: `scripts/runtime/Test-RuntimeGameResult.ps1:587`; acceptance: exit:2, mission
- Basis: `regression` — file:scripts/runtime/Test-RuntimeGameResult.ps1; origin: repair_regression (The repair correctly permits a matched delivered refusal, but also removes an existing type and exactness guard for all other Cavalier plans.)
- Consequence: A malformed rejection counter can qualify on existing plans that previously required an exact integer zero, and the new permitted rejection can also be reconciled approximately. This weakens the shared completion validator.
- Evidence: Test-RuntimeGameResult.ps1 lines 584–587 remove the field from zeroCounts, bypassing the Test-KmcManifestJsonInteger check at lines 661–662. CavalierPlan.ps1 lines 1310–1313 delegate to the tolerance-based numeric comparison at lines 341–346. The focused negatives at Test-MountApproachReader.ps1 lines 233–238 cover excess whole counts but omit nonintegral counters.
- Trigger: A passing Cavalier result contains a fractional dispatchRejectedCount close to its expected whole-number total.
- Expected: The observed rejection counter is an integer equal to the exact permitted count, including zero on plans without a rejected late order.
- Actual: The outer reader now removes dispatchRejectedCount from the strict integer-zero checks for every passing cavalier-plan. Its replacement, Assert-KmcPlanFinalControls, uses Assert-KmcPlanEqual, which permits fractional numeric differences below 0.0005. A game counter of 0.0001 with a plan total of zero therefore passes the replacement comparison.
- Why it blocks / does not: The repository requires preservation of completion validators and strict older-scenario guards. Dispatch counts are discrete observations with an existing integer contract.
- Requested correction: Retain explicit integer validation and exact equality for the rejection counter while allowing the plan's verified rejection total. Avoid applying measurement tolerances to this count.
- Requested evidence: Through the affected counter-validation path, reject fractional values near zero and one, retain valid integer zero and one cases, and show that an ordinary plan without a late rejection still requires exactly zero.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — Get-MountChange now requires a preceding displaced, moving sample with the effect present, pending command state across removal, bounded frame separation and a matching removal event. The focused gate rejected first movement after expiry, inconsistent event frames and expiry after termination. R2-F2 addresses a distinct false negative introduced by the stricter predicate.
- **R1-F2** — `fix_verified` — The recorder captures the admitted shell identity and generation, observes Move-slot ownership, matches the delivering context to the command's exact process binding, checks the control identity and associates rejection with the recorded dispatch. The gate covers replacements, foreign deliveries, missing admission and unrelated refusals.
- **R1-F3** — `fix_verified` — Settlement now requires a finished command and termination of any existing execution process. The compiled wait test confirmed delivery 35 frames after command completion, termination without a process, and timeout with partial rows and hook removal. R2-F1 concerns the separate lifetime before this wait starts.
- **R1-F4** — `fix_verified` — The size control now requires the size-specific eligibility transition and either an unacted interruption attributed to the ability tick or a matched delivered rejection. The focused tests accept both supported outcomes and reject unrelated cancellation, foreign refusals and excess whole dispatches through the affected outer-reader statements. R2-F3 identifies a separate loss of the integer guard.
- **R1-F5** — `fix_verified` — The reader independently compares walking expenditure to TimeMoved and the acted Mount debit to three seconds in turn-based combat. It checks free out-of-combat orders, unchanged unrelated action budgets and post-delivery expenditure. The gate covers different walk lengths, free walking, free and double Mount charges, incorrect budgets, refunds and companion charges.

#### Evidence assessment

- **Inspected:** Mission, checkpoint contract, prior findings and dispositions, repository instructions, validation policy, current handoff and support documentation.; Complete e358dd702..212178945 repair, focused gate receipt and log, both plan documents, manifest and relevant feature changes since 4967787e.; Mount command registration, native process binding, delivery and refusal, movement and action-cost contracts, plan iterator custody and cleanup, and the plan-specific and outer result readers.
- **Executed verification:** Confirmed snapshot HEAD, the ten-file repair diff, and a clean tracked worktree. The repair passes git diff --check.; Verified the mission SHA-256 and both normalized plan SHA-256 values against their manifest entries. Each plan has four registered run IDs.; Verified the controller's candidate-bound Windows Fast receipt and its log SHA-256. The gate completed in 90.3 seconds with five stages passed, including the build, 1,827 component checks, 163 source checks, nine patch-order checks and 103 focused Mount-approach checks.; Independently modeled the recorder's five-frame sampling cadence using the repository's documented 0.1219 m movement increment. The controlled removal occurs at 0.6095 m with only 0.1219 m retained under the effect.; Confirmed with a read-only PowerShell JSON example that 0.0001 is nonintegral and falls within the plan reader's numeric tolerance.
- **Source inspection only:** The current approach radius, actual stopping distance, native event ordering and size-expiry outcomes remain unverified in the running game.; The pre-start observer cleanup failure and loss of strict counter validation were established by tracing the affected source paths. I did not execute product or repository test workflows in the read-only snapshot.
- **Required gaps:** none
- **Limitations:** The foreground developer transcript contains a receipt guide. Separate developer-reported reader runs and the unfinished Test-CavalierPlan run lack independent completion receipts in the supplied evidence.; The focused gate exercised synthetic records, compiled observer hooks and the wait iterator. Its outer-reader checks execute selected statements extracted from Test-RuntimeGameResult.ps1. They do not execute the entire game-result reader.; The Windows gate ran in the DATA worktree identified by the dispatch. The receipt does not independently stamp a hostname. No Kingmaker run on DATA or OLD LAPTOP was performed or claimed.; The sampling calculation is a source-based counterexample, not an observation of this candidate in Kingmaker.

#### Summary

- **Delivered behavior:** The candidate retains the resized-rider gameplay implementation from 4967787e and improves the diagnostic baseline for natural and controlled expiry. The five previous defects have verified repairs. Three newly introduced diagnostic or validation regressions prevent pre-game acceptance.
- **Scope reviewed:** Round-two repair and its affected callers, including Sprint5Fixture.Click, PlanReady, PlanOwnPath, PlanFlatten, PlanLive, PlanRelease, native relationship-shell registration and delivery, target eligibility, action accounting, both horse-fades readers, the existing bearboar-dog-late control, final control reconciliation and Test-RuntimeGameResult. Checked instrumentation isolation against the original PR head and relevant native contracts.
- **Pending later-phase work:** After pre-game acceptance, complete the reviewed Candidate build and guarded native reproduction with real-time and turn-based controls.; Measure actual corpulence, approach radius, stopping distance, delivery legality and spending. Correct only a demonstrated gameplay defect and retest on the relevant build.; Complete the mission's riding, resize, visual, reach, eligibility, persistence and restoration checks, preserving genuine failures and unexercised cases.; Record machine, artifact, fixture, reader and transaction identities, restoration evidence and the final independent review.
- **Unresolved questions:** Whether Kingmaker changes the effective body radii and retains a stale stopping distance during natural rider expiry remains a native question.; The full Cavalier plan suite and separately reported neighboring reader runs have no completed candidate-bound receipts in the supplied evidence.
- **Remaining owner review:** Judge visual and human-play acceptance and decide the disposition of draft PR #164. No merge, release or permanent installation is authorized.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c239-952c-71b3-9c62-f80b0edcc91e`, duration 779.3s, response sha256 `f4d1f34835433992f7a2e3883f096b1e80be797d39b0584169fe567460ad8748`, request `kmc-codex-resized-riders-20261229081811-a6f9-r02-34dd05`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "21217894525b704cebe8dd9e433ec9d9f9887867",
  "checkpoint_id": "before-game",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "All five original findings have verified repairs. Three regressions remain in observer cleanup, controlled-removal sampling and rejection-counter validation. They should be corrected before the first game run.\n\nContinuation for Claude\n\nKeep the instrumented gameplay baseline unchanged. Ensure the trace is disposed if the plan loses custody before Watch first runs. Preserve a moving, still-buffed observation immediately before controlled removal, including when ordinary frame sampling would discard it. Restore exact integer validation of rejected dispatches while retaining the two supported size-refusal outcomes.\n\nExercise these boundaries offline alongside the existing positive and negative controls, then resubmit the clean candidate through the focused gate. Keep the natural-expiry requirements and existing safety guards intact. Native observations and any gameplay correction remain subsequent work.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed snapshot HEAD, the ten-file repair diff, and a clean tracked worktree. The repair passes git diff --check.",
      "Verified the mission SHA-256 and both normalized plan SHA-256 values against their manifest entries. Each plan has four registered run IDs.",
      "Verified the controller's candidate-bound Windows Fast receipt and its log SHA-256. The gate completed in 90.3 seconds with five stages passed, including the build, 1,827 component checks, 163 source checks, nine patch-order checks and 103 focused Mount-approach checks.",
      "Independently modeled the recorder's five-frame sampling cadence using the repository's documented 0.1219 m movement increment. The controlled removal occurs at 0.6095 m with only 0.1219 m retained under the effect.",
      "Confirmed with a read-only PowerShell JSON example that 0.0001 is nonintegral and falls within the plan reader's numeric tolerance."
    ],
    "inspected": [
      "Mission, checkpoint contract, prior findings and dispositions, repository instructions, validation policy, current handoff and support documentation.",
      "Complete e358dd702..212178945 repair, focused gate receipt and log, both plan documents, manifest and relevant feature changes since 4967787e.",
      "Mount command registration, native process binding, delivery and refusal, movement and action-cost contracts, plan iterator custody and cleanup, and the plan-specific and outer result readers."
    ],
    "limitations": [
      "The foreground developer transcript contains a receipt guide. Separate developer-reported reader runs and the unfinished Test-CavalierPlan run lack independent completion receipts in the supplied evidence.",
      "The focused gate exercised synthetic records, compiled observer hooks and the wait iterator. Its outer-reader checks execute selected statements extracted from Test-RuntimeGameResult.ps1. They do not execute the entire game-result reader.",
      "The Windows gate ran in the DATA worktree identified by the dispatch. The receipt does not independently stamp a hostname. No Kingmaker run on DATA or OLD LAPTOP was performed or claimed.",
      "The sampling calculation is a source-based counterexample, not an observation of this candidate in Kingmaker."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "The current approach radius, actual stopping distance, native event ordering and size-expiry outcomes remain unverified in the running game.",
      "The pre-start observer cleanup failure and loss of strict counter validation were established by tracing the affected source paths. I did not execute product or repository test workflows in the read-only snapshot."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "exit:2",
        "mission"
      ],
      "actual": "PlanTracedMount constructs MountApproachTrace and installs its five hooks and EventBus subscription before yielding Watch. The only enclosing disposal is inside Watch, whose iterator body has not yet run. PlanFlatten calls live() before the first MoveNext of that child. If this check throws, disposing the unstarted iterator does not enter its using block, and the parent has no disposal guard.",
      "basis": {
        "consequence": "A stopped plan can retain the static active trace, its actor references, subscription and Harmony hooks beyond the diagnostic step. Subsequent callbacks can observe an aborted fixture, and another trace cannot start.",
        "evidence": "RuntimeAutomationHost.MountApproach.cs lines 43\u201346 acquire the observer before yielding. MountApproachTrace.cs lines 60\u201370 install hooks and lines 145\u2013159 defer disposal ownership to the child iterator. RuntimeAutomationHost.CavalierPlan.cs lines 42\u201362 check custody before each MoveNext and dispose the stack. PlanRelease disposes only the separate CavalierPlanTrace. CavalierPlanProbe.cs lines 875\u2013881 already model loss of custody before a child starts.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair moved the using block from the acquiring parent into a lazily started child iterator. This creates a new uncovered lifetime before the repaired settlement wait begins.",
        "reference": "file:src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.MountApproach.cs",
        "related_to": []
      },
      "blocking_rationale": "The native experiment must release its observers on loss of custody. The repository explicitly requires bounded instrumentation and cleanup on exceptional exits.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Every successfully constructed trace has an active disposal guard before any subsequent custody check or yield can interrupt the plan.",
      "id": "R2-F1",
      "location": {
        "file": "src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.MountApproach.cs",
        "line": 43
      },
      "priority": "P1",
      "requested_correction": "Keep disposal ownership in the acquiring iterator across the nested yield, or acquire the observer inside a lifetime that is already protected when construction completes. Preserve the existing partial-trace and timeout handling.",
      "requested_evidence": "Exercise the actual PlanFlatten custody boundary immediately after observer acquisition and before the child starts. Verify no click occurs, the hooks and subscription are released, and a subsequent trace can be created. Retain the delayed-delivery and timeout cases.",
      "title": "Release the observer when custody ends before Watch starts",
      "trigger": "The launcher closes its launch phase or another admission check fails after trace construction and before PlanFlatten first advances Watch."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "mission"
      ],
      "actual": "The repaired reader requires the last retained buffed row to show at least 0.3 m of movement. The turn-based fixture removes the effect at 0.5 m after calling Frame, which can discard that frame and the previous three moving frames. With stable trace keys and 0.1219 m per frame, the first moving row is retained at 0.1219 m and removal occurs on the fifth moving frame at 0.6095 m. The reader therefore rejects a correctly timed controlled removal. The new synthetic positive fixture instead removes at 1 m and retains every walking row.",
      "basis": {
        "consequence": "The required controlled turn-based boundary can be reported as unexercised solely because the recorder discarded evidence available immediately before its own removal. This can obscure the predicted stopping-distance failure and waste a bounded native attempt.",
        "evidence": "MountApproachTrace.cs lines 162\u2013179 retain a stable moving sample every fifth frame and omit position from the key. RuntimeAutomationHost.MountApproach.cs lines 54\u201359 remove the effect at 0.5 m and force only the post-removal row. MountApproachChecks.ps1 lines 74\u201380 require the preceding retained row to show 0.3 m. Test-MountApproachReader.ps1 lines 33 and 53 use unthinned 0.5 m increments and remove at 1 m. docs/CHUNK6A-COMBAT-MOUNT.md line 1671 documents a native approach tick of 0.1219 m.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The new pre-expiry movement predicate correctly closes the original false positive, but the controlled fixture was not adapted to preserve the observation that predicate now requires.",
        "reference": "file:scripts/runtime/MountApproachChecks.ps1",
        "related_to": []
      },
      "blocking_rationale": "The proposed experiment must distinguish an actual movement boundary from a missed window. The fixture controls this removal and can preserve the decisive observation without changing gameplay or relaxing the reader.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A controlled removal after observed movement preserves a still-buffed, pending, moving observation immediately before the effect is removed, independently of ordinary frame thinning.",
      "id": "R2-F2",
      "location": {
        "file": "src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.MountApproach.cs",
        "line": 54
      },
      "priority": "P2",
      "requested_correction": "Retain the pre-removal boundary explicitly when the controlled trigger fires. Keep natural-expiry evidence independent and retain the existing movement and pending-command requirements.",
      "requested_evidence": "Cover a steady walk that crosses 0.5 m before the next retained periodic frame, using the production sampling cadence. Show that the controlled boundary qualifies, a missing pre-removal movement observation still fails, and the stale-radius outcome reaches its distance diagnosis.",
      "title": "Preserve the moving sample before controlled size removal",
      "trigger": "During horse-fades-tb's lost step, the rider crosses 0.5 m in four or five moving frames without another change in the recorder's sampling key."
    },
    {
      "acceptance_ids": [
        "exit:2",
        "mission"
      ],
      "actual": "The outer reader now removes dispatchRejectedCount from the strict integer-zero checks for every passing cavalier-plan. Its replacement, Assert-KmcPlanFinalControls, uses Assert-KmcPlanEqual, which permits fractional numeric differences below 0.0005. A game counter of 0.0001 with a plan total of zero therefore passes the replacement comparison.",
      "basis": {
        "consequence": "A malformed rejection counter can qualify on existing plans that previously required an exact integer zero, and the new permitted rejection can also be reconciled approximately. This weakens the shared completion validator.",
        "evidence": "Test-RuntimeGameResult.ps1 lines 584\u2013587 remove the field from zeroCounts, bypassing the Test-KmcManifestJsonInteger check at lines 661\u2013662. CavalierPlan.ps1 lines 1310\u20131313 delegate to the tolerance-based numeric comparison at lines 341\u2013346. The focused negatives at Test-MountApproachReader.ps1 lines 233\u2013238 cover excess whole counts but omit nonintegral counters.",
        "kind": "regression",
        "origin": "repair_regression",
        "origin_rationale": "The repair correctly permits a matched delivered refusal, but also removes an existing type and exactness guard for all other Cavalier plans.",
        "reference": "file:scripts/runtime/Test-RuntimeGameResult.ps1",
        "related_to": []
      },
      "blocking_rationale": "The repository requires preservation of completion validators and strict older-scenario guards. Dispatch counts are discrete observations with an existing integer contract.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The observed rejection counter is an integer equal to the exact permitted count, including zero on plans without a rejected late order.",
      "id": "R2-F3",
      "location": {
        "file": "scripts/runtime/Test-RuntimeGameResult.ps1",
        "line": 587
      },
      "priority": "P2",
      "requested_correction": "Retain explicit integer validation and exact equality for the rejection counter while allowing the plan's verified rejection total. Avoid applying measurement tolerances to this count.",
      "requested_evidence": "Through the affected counter-validation path, reject fractional values near zero and one, retain valid integer zero and one cases, and show that an ordinary plan without a late rejection still requires exactly zero.",
      "title": "Keep rejected-dispatch counts strictly integral",
      "trigger": "A passing Cavalier result contains a fractional dispatchRejectedCount close to its expected whole-number total."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "Get-MountChange now requires a preceding displaced, moving sample with the effect present, pending command state across removal, bounded frame separation and a matching removal event. The focused gate rejected first movement after expiry, inconsistent event frames and expiry after termination. R2-F2 addresses a distinct false negative introduced by the stricter predicate."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "The recorder captures the admitted shell identity and generation, observes Move-slot ownership, matches the delivering context to the command's exact process binding, checks the control identity and associates rejection with the recorded dispatch. The gate covers replacements, foreign deliveries, missing admission and unrelated refusals."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "Settlement now requires a finished command and termination of any existing execution process. The compiled wait test confirmed delivery 35 frames after command completion, termination without a process, and timeout with partial rows and hook removal. R2-F1 concerns the separate lifetime before this wait starts."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "The size control now requires the size-specific eligibility transition and either an unacted interruption attributed to the ability tick or a matched delivered rejection. The focused tests accept both supported outcomes and reject unrelated cancellation, foreign refusals and excess whole dispatches through the affected outer-reader statements. R2-F3 identifies a separate loss of the integer guard."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "The reader independently compares walking expenditure to TimeMoved and the acted Mount debit to three seconds in turn-based combat. It checks free out-of-combat orders, unchanged unrelated action budgets and post-delivery expenditure. The gate covers different walk lengths, free walking, free and double Mount charges, incorrect budgets, refunds and companion charges."
    }
  ],
  "request_id": "kmc-codex-resized-riders-20261229081811-a6f9-r02-34dd05",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate retains the resized-rider gameplay implementation from 4967787e and improves the diagnostic baseline for natural and controlled expiry. The five previous defects have verified repairs. Three newly introduced diagnostic or validation regressions prevent pre-game acceptance.",
    "pending_later_phase_work": [
      "After pre-game acceptance, complete the reviewed Candidate build and guarded native reproduction with real-time and turn-based controls.",
      "Measure actual corpulence, approach radius, stopping distance, delivery legality and spending. Correct only a demonstrated gameplay defect and retest on the relevant build.",
      "Complete the mission's riding, resize, visual, reach, eligibility, persistence and restoration checks, preserving genuine failures and unexercised cases.",
      "Record machine, artifact, fixture, reader and transaction identities, restoration evidence and the final independent review."
    ],
    "remaining_owner_review": [
      "Judge visual and human-play acceptance and decide the disposition of draft PR #164. No merge, release or permanent installation is authorized."
    ],
    "scope_reviewed": "Round-two repair and its affected callers, including Sprint5Fixture.Click, PlanReady, PlanOwnPath, PlanFlatten, PlanLive, PlanRelease, native relationship-shell registration and delivery, target eligibility, action accounting, both horse-fades readers, the existing bearboar-dog-late control, final control reconciliation and Test-RuntimeGameResult. Checked instrumentation isolation against the original PR head and relevant native contracts.",
    "unresolved_questions": [
      "Whether Kingmaker changes the effective body radii and retains a stale stopping distance during natural rider expiry remains a native question.",
      "The full Cavalier plan suite and separately reported neighboring reader runs have no completed candidate-bound receipts in the supplied evidence."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
