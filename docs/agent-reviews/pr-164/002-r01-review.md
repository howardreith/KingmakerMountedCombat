<!-- agent-review:v1 enrollment=kmc-codex-resized-riders-20261229081811-a6f9 key=r01-review part=1/1 sha256=4e30b7dc97b61b84bfdca99c7b4bd98a774389848f6695b3fed6e25b82ab3a67 -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `e358dd7027`

**Decision:** `changes_required` — The focused offline gate passed, but the proposed experiment can accept a missed expiry window, attribute observations to the wrong command, and misjudge both refusal and action spending. These gaps could make the first game run inconclusive or misleading.

Continuation for Claude
Keep the instrumented gameplay baseline unchanged. Strengthen the trace and readers to establish movement while the timed fact is still present, bind observations to the exact admitted command and its execution process, and wait for that process to settle. Reconcile the equal-size refusal with the outer game-result validator and distinguish native walking expenditure from the Mount action. Add focused behavioral regressions for the failure paths and nearest valid cases in the findings, then verify the corrected candidate and resubmit before live use. Preserve existing safety guards, legacy scenarios and native action ownership. The actual stopping distance, any gameplay correction and native qualification remain later work.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — Prove the rider moved before the timed effect expired
- Location: `scripts/runtime/MountApproachChecks.ps1:57`; acceptance: exit:1, mission
- Basis: `requirement` — exit:1,mission; origin: first_review (The first review exposed a gap in the new timing predicate and its synthetic boundary coverage.)
- Consequence: A timer that expires before the rider actually starts walking can be credited as the required mid-approach expiry. A cancellation followed by expiry during the settlement frames can also satisfy the timing checks.
- Evidence: MountApproachChecks.ps1 lines 51–64 use the first missing-fact row for both displacement and movement. MountApproachTrace.cs lines 96–113 retain selected frames. A New-Walk-style trace with click and init still buffed, followed by its first 0.5 m moving sample already unbuffed at the scheduled expiry, meets these checks without any observed movement before expiry. The existing early-expiry test removes the fact at init and misses this boundary.
- Trigger: The timer expires between initialization and the first displaced observation, or an unstarted command ends during the walk and the effect expires during the subsequent wait.
- Expected: A successful natural-expiry observation establishes that the timed fact survived the click and initialization, the exact pending command moved while the fact was present, and removal occurred before execution or termination while the rider remained outside reach.
- Actual: Get-MountChange measures displacement on the first row without the fact and includes that same row in the search for movement. The removal event is checked against the scheduled end time but is not ordered against an earlier displaced, still-buffed approach sample. The reader also omits the finished flag when deciding whether the order was pending.
- Why it blocks / does not: Proving natural expiry after actual movement and before command execution is the central pre-game exit condition.
- Requested correction: Require an ordered, displaced approach observation with the timed fact still held and the command pending before the removal boundary. Correlate the native removal event with the observed transition and command lifetime. Treat ambiguous sampling windows and expiry after termination as unexercised.
- Requested evidence: Add focused negative cases for movement first observed with the fact absent, a removal event inconsistent with the sampled transition, and termination before expiry. Retain a passing case with observed movement while buffed and a subsequent eligible expiry outside reach.

**R1-F2** · P1 · required_gap · blocks readiness — Bind the trace to the actual admitted and delivered Mount command
- Location: `src/KingmakerMountedCombat/Diagnostics/MountApproachTrace.cs:86`; acceptance: exit:1, mission
- Basis: `requirement` — exit:1,mission; origin: first_review (The first review compared the new recorder's evidence with the existing exact-command instrumentation and its affected readers.)
- Consequence: The evidence cannot reliably distinguish the clicked order from replacement movement, a different delivery for the same actors or an unrelated refusal. A failed reproduction lacks the original shell and generation needed to establish what was refused.
- Evidence: MountApproachTrace.cs lines 70–99 assign Order once and call Row(at, Order) for delivery. RuntimeAutomationHost.MountApproach.cs lines 70–84 snapshot the last refusal and only record a successful owner's generation. MountApproachChecks.ps1 lines 17–23 compare the resulting labels. NativeMountedControlService.cs lines 268–283 and 1113–1116 expose the command identity and pass the delivering shell's control identity. NativeRelationshipCommandProbe.cs lines 101–108 and 139–175 demonstrate exact slot and context observations already available in the repository.
- Trigger: An approaching Mount is interrupted or replaced, or an outstanding execution for the same actors delivers while the trace is active.
- Expected: The trace identifies the admitted command, its caster, pet, control shell and initial generation, establishes its ownership during movement, and ties delivery or refusal to that command's actual execution identity.
- Actual: The recorder stores the first matching Mount command and uses that stored object to label every movement and delivery row. The delivery hooks ignore the actual controlIdentity argument. The trace never verifies Move-slot ownership during approach, and its final refusal is whichever LastDispatchRefusal changed. Pair generation is recorded only for a successful final pair.
- Why it blocks / does not: The checkpoint explicitly requires distinguishing unrelated orders, and the mission requires exact command, caster, pet, pair generation and matched refusal evidence.
- Requested correction: Capture the immutable admitted relationship identity and compare it with the actual installed command and delivery context or control identity. Correlate command events and refusals with that identity, including on failed orders. Reject or classify as inconclusive any replacement, foreign delivery or unmatched refusal.
- Requested evidence: Provide focused cases for replacement of the pending Move slot, another shell for the same caster and pet, an unrelated refusal and a valid failed delivery. Show that the failure record retains the original identity and generation and that the genuine single-order control still passes.

**R1-F3** · P1 · defect · blocks readiness — Wait for the native execution process before closing the trace
- Location: `src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.MountApproach.cs:62`; acceptance: exit:2, mission
- Basis: `requirement` — exit:2,mission; origin: first_review (The first review found that the new wait predicate omits the established native execution lifetime.)
- Consequence: The observer can be removed and the step counters and refusal finalized before the real delivery. A delayed delivery can be reported as a missing delivery or affect the following plan step.
- Evidence: RuntimeAutomationHost.MountApproach.cs lines 62–66 use a fixed ten-frame tail. NativeMountedControlService.cs lines 577–587 document that UnitUseAbility can finish and leave the Move slot while its process continues delivering. Lines 648–655 describe the transition flag as a synchronous window. NativeMountedControlService.Ownership.cs lines 39–51 and NativeRelationshipCommandProbe.cs line 48 explicitly include process termination in settlement.
- Trigger: UnitUseAbility finishes and clears its Move slot while its relationship ability process continues for more than ten frames.
- Expected: The observer remains active until the exact command and any execution process have reached their terminal boundaries, with a separately supported unacted outcome and bounded failure handling.
- Actual: The step declares settlement after IsFinished, empty command collections, no synchronous relationship transition and ten additional frames. It never checks whether the command's AbilityExecutionProcess has ended.
- Why it blocks / does not: A fixed frame delay cannot establish terminal delivery or preserve a trustworthy failed trace for the proposed experiment.
- Requested correction: Include the exact execution process in the bounded settlement predicate and record its terminal state. Permit a proven unacted termination without a process. Keep partial evidence and dispose the observer on timeout or exception.
- Requested evidence: Exercise a finished command with empty slots whose process remains live beyond ten frames and subsequently delivers, a valid unacted termination without a process, and a timeout that retains the partial trace and removes the hooks.

**R1-F4** · P1 · defect · blocks readiness — Make the equal-size refusal decisive and consistent across readers
- Location: `scripts/runtime/cavalier-plans/horse-fades.assert.ps1:19`; acceptance: exit:1, exit:2, mission
- Basis: `requirement` — exit:1,exit:2,mission; origin: first_review (The first review followed the new negative control through both the plan assertions and the complete game-result reader.)
- Consequence: An unrelated interruption can be credited as the equal-size control, while a genuine delivered size refusal represented by the passing focused fixture fails the outer result validator.
- Evidence: horse-fades.assert.ps1 lines 16–19 make the reason optional. CavalierPlan.ps1 lines 1295–1310 admit an unacted order and account for a delivered rejection. Test-MountApproachReader.ps1 lines 31–45 and 62 construct and accept the delivered-rejection case. Test-RuntimeGameResult.ps1 lines 560–562, 584–586 and 660–661 retain dispatchRejectedCount in zeroCounts. NativeMountedControlService.RejectDispatch increments it at line 1209.
- Trigger: Animal Growth expires while the order is pending and native processing either cancels it before action or reaches KMC delivery and rejects it for size.
- Expected: The control accepts only a demonstrated size-invalidated pending order or a matched size refusal. The plan-specific and outer readers agree on every supported outcome and enforce exact counts for all other dispatches.
- Actual: The gone case accepts an unmounted result with zero accepted dispatches and no refusal reason, without proving why the order ended. Conversely, the focused positive fixture models a delivered size refusal with one rejected dispatch. Assert-KmcPlanFinalControls reconciles that rejection, but Test-RuntimeGameResult still requires dispatchRejectedCount to be zero for a successful cavalier-plan.
- Why it blocks / does not: The companion-shrink control is part of the required experiment. Both an unexplained cancellation passing and an expected refusal failing would undermine its diagnostic value.
- Requested correction: Establish the cause and terminal state of the unacted path, or require an exact matched delivered size refusal. Reconcile the permitted outcome with the outer game-result counter checks while retaining strict rejection of unrelated or excess dispatches and preserving legacy scenario guards.
- Requested evidence: Exercise the supported equal-size outcomes through the complete reader path, including Test-RuntimeGameResult. Reject a cancellation unrelated to size, a missing or foreign delivered refusal and an extra rejected dispatch. Keep the valid fresh remount and existing dog negative control covered.

**R1-F5** · P2 · required_gap · blocks readiness — Separate turn-based walking expenditure from the Mount action
- Location: `scripts/runtime/cavalier-plans/horse-fades-tb.assert.ps1:9`; acceptance: exit:2, mission
- Basis: `requirement` — exit:2,mission; origin: first_review (The first review checked the synthetic success fixture against the repository's existing native movement and command-cost contracts.)
- Consequence: A missing movement debit, a shared incorrect action charge or expenditure from the wrong budget can pass all controls. Legitimate differences in walking time can also be mistaken for an action-cost regression.
- Evidence: horse-fades-tb.assert.ps1 lines 5–10 and MountApproachChecks.ps1 lines 78–83 implement these predicates. Test-MountApproachReader.ps1 lines 23–35, 45 and 63 supply the accepted turn-based records without TimeMoved or a walking debit. MountApproachTrace.cs line 144 records TimeMoved. NativeApproachMovementEvidence.cs lines 73–86 and NativeResourceWindowPolicy.ExactMoveCallback in RelationshipCommandIdentity.cs lines 72–80 describe separate native movement and acted Move charges.
- Trigger: The plain and resized approaches all omit the walking debit or all charge the same incorrect action, so their endpoint totals agree.
- Expected: The observation and reader distinguish the native walking debit from exactly one Mount action, preserve other budgets and account for an unacted refusal without inventing a cost.
- Actual: Assert-MountTurn only requires an initially unused action array and at least 2.5 seconds of combined Standard and Move expenditure. Assert-MountCost compares endpoints with the plain walk. Neither reader evaluates the recorded TimeMoved or separates walking expenditure from the Mount action. The passing synthetic turn-based walks show zero expenditure throughout movement and exactly three seconds of Move at the end.
- Why it blocks / does not: The proposed turn-based experiment must be able to distinguish an approach failure from action exhaustion and establish ordinary native spending. The current positive fixture does not establish either.
- Requested correction: Use the native movement and command-payment observations to reconcile walking and acted costs independently for the relevant mode. Check the correct action type, unrelated budgets and any unacted terminal path. Keep the plain control as a comparison without assuming identical walking expenditure.
- Requested evidence: Add passing records with measured walking and one correct Mount debit, including different legal walking distances. Reject missing walking expenditure, a free or double Mount charge shared by all controls, the wrong action budget and an unexplained companion debit.

#### Evidence assessment

- **Inspected:** The mission, checkpoint contract, AGENTS.md, validation policy, current handoff, support documentation, developer report, transcript notice, prior ledger and complete feature diff.; The proposed real-time and turn-based plans, diagnostic hooks, trace lifetime, generic plan runner and readers, final game-result validator, focused reader tests and neighboring native command probes.; The resized-rider policy, original-body profile selection, mounting and continued eligibility, seat geometry, transform restoration, pause-aware save waiting and archive restoration paths.
- **Executed verification:** Confirmed the controller's focused gate receipt and matching log hash for e358dd702702ffc9daed32aa9bf87199892a5bee on the Windows DATA worktree. Test-Tiers.ps1 -Tier Fast -Focused Test-MountApproachReader.ps1 exited 0 in 118.5 seconds with five stages passing and the worktree unchanged.; The recorded gate passed the build, Fast components, Validate-Source.ps1, Test-PatchOrder.ps1 and 56 focused checks. The focused checks include synthetic reader cases, plan validation and offline Harmony hook installation and removal.; Independently checked the detached HEAD, compared production sources against the earlier PR head 4967787ed05d89fdc2098806c8e844399e0c721b and verified the normalized SHA-256 manifest entries for all six changed plans using read-only commands on DATA.
- **Source inspection only:** The changes after the earlier PR head are confined in src to diagnostics and project inclusion. The inspected gameplay still computes the approach radius at initialization and checks current corpulence at delivery.; The reader counterexamples and command-lifetime findings follow from source inspection of the candidate, existing native-contract probes and supplied synthetic fixtures. They were not executed as new tests.; The new profile, seat, dismount and restoration behavior has been inspected in source. Its native visual and persistence behavior remains unverified.
- **Required gaps:** The timing reader needs evidence that the same pending order actually moved before natural expiry.; The trace needs exact command, shell, generation and process attribution through terminal delivery or refusal.; The equal-size control and final validator need consistent verdicts, and the turn-based controls need independent movement and action accounting.
- **Limitations:** The foreground developer session transcript was withheld. Separate reported runs of Test-GrowingMountReader, Test-MountedAlpha2SeatAttachment, Test-SaddleChecks, Test-DeferredSaveWait and Test-PlanStepUnits have no independent receipts in the supplied evidence. The developer also identified the broader Cavalier plan suite as unfinished.; The review was read-only. No build, installation, game launch or native test was performed by the reviewer on DATA or OLD LAPTOP. Native outcomes are outside this checkpoint.; The focused gate exercised synthetic records and installed the hooks offline. It did not exercise the observer callbacks during native movement or establish engine timing.

#### Summary

- **Delivered behavior:** The candidate implements current-size eligibility using original supported seat identities and adds real-time and turn-based traced Mount plans. The instrumentation preserves the existing PR's gameplay sources. The focused gate passed, but the trace and readers require correction before native exercise.
- **Scope reviewed:** Reviewed the full feature diff and focused evidence. Adjacent paths included Sprint5Fixture.Click, PlanReady, PlanOwnPath, plan disposal and failure recording, native approach interruption, shell registration and process binding, Mount delivery, action accounting, the existing dog late-order control, generic plan and game-result validation, original-body selection, active-pair invalidation, saddle and transform cleanup, deferred save readiness and exploration versus combat archive restoration.
- **Pending later-phase work:** Run the reviewed instrumented baseline in Kingmaker 2.1.7b and establish actual corpulence, approach radius, stopping distance, delivery legality and the timed-expiry outcome with controls.; Correct only demonstrated gameplay defects and repeat affected native cases on the final relevant build.; Complete the required riding, pose, reach, simultaneous resize, action, persistence, paused-save, restoration and boundary observations, including unmounted controls.; Record final qualification, machine and artifact identities, native verdicts, failed evidence, images and exact restoration for every live transaction. Submit the final checkpoint.
- **Unresolved questions:** Whether Kingmaker changes the rider's effective corpulence during the walk and whether the original Mount order stops outside the new legal distance remains a native question.
- **Remaining owner review:** Visual and HUMAN PLAY acceptance of the resized seats and transitions.; The decision on the draft PR and any eventual release.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c20f-2268-7151-ada3-a863599f54b8`, duration 937.2s, response sha256 `841e3a71069a4f317dc1a8bb7a6eaf411836d46f7ba9999c663c38c938b066a2`, request `kmc-codex-resized-riders-20261229081811-a6f9-r01-d941a4`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "e358dd702702ffc9daed32aa9bf87199892a5bee",
  "checkpoint_id": "before-game",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The focused offline gate passed, but the proposed experiment can accept a missed expiry window, attribute observations to the wrong command, and misjudge both refusal and action spending. These gaps could make the first game run inconclusive or misleading.\n\nContinuation for Claude\nKeep the instrumented gameplay baseline unchanged. Strengthen the trace and readers to establish movement while the timed fact is still present, bind observations to the exact admitted command and its execution process, and wait for that process to settle. Reconcile the equal-size refusal with the outer game-result validator and distinguish native walking expenditure from the Mount action. Add focused behavioral regressions for the failure paths and nearest valid cases in the findings, then verify the corrected candidate and resubmit before live use. Preserve existing safety guards, legacy scenarios and native action ownership. The actual stopping distance, any gameplay correction and native qualification remain later work.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's focused gate receipt and matching log hash for e358dd702702ffc9daed32aa9bf87199892a5bee on the Windows DATA worktree. Test-Tiers.ps1 -Tier Fast -Focused Test-MountApproachReader.ps1 exited 0 in 118.5 seconds with five stages passing and the worktree unchanged.",
      "The recorded gate passed the build, Fast components, Validate-Source.ps1, Test-PatchOrder.ps1 and 56 focused checks. The focused checks include synthetic reader cases, plan validation and offline Harmony hook installation and removal.",
      "Independently checked the detached HEAD, compared production sources against the earlier PR head 4967787ed05d89fdc2098806c8e844399e0c721b and verified the normalized SHA-256 manifest entries for all six changed plans using read-only commands on DATA."
    ],
    "inspected": [
      "The mission, checkpoint contract, AGENTS.md, validation policy, current handoff, support documentation, developer report, transcript notice, prior ledger and complete feature diff.",
      "The proposed real-time and turn-based plans, diagnostic hooks, trace lifetime, generic plan runner and readers, final game-result validator, focused reader tests and neighboring native command probes.",
      "The resized-rider policy, original-body profile selection, mounting and continued eligibility, seat geometry, transform restoration, pause-aware save waiting and archive restoration paths."
    ],
    "limitations": [
      "The foreground developer session transcript was withheld. Separate reported runs of Test-GrowingMountReader, Test-MountedAlpha2SeatAttachment, Test-SaddleChecks, Test-DeferredSaveWait and Test-PlanStepUnits have no independent receipts in the supplied evidence. The developer also identified the broader Cavalier plan suite as unfinished.",
      "The review was read-only. No build, installation, game launch or native test was performed by the reviewer on DATA or OLD LAPTOP. Native outcomes are outside this checkpoint.",
      "The focused gate exercised synthetic records and installed the hooks offline. It did not exercise the observer callbacks during native movement or establish engine timing."
    ],
    "required_gaps": [
      "The timing reader needs evidence that the same pending order actually moved before natural expiry.",
      "The trace needs exact command, shell, generation and process attribution through terminal delivery or refusal.",
      "The equal-size control and final validator need consistent verdicts, and the turn-based controls need independent movement and action accounting."
    ],
    "source_inspection_only": [
      "The changes after the earlier PR head are confined in src to diagnostics and project inclusion. The inspected gameplay still computes the approach radius at initialization and checks current corpulence at delivery.",
      "The reader counterexamples and command-lifetime findings follow from source inspection of the candidate, existing native-contract probes and supplied synthetic fixtures. They were not executed as new tests.",
      "The new profile, seat, dismount and restoration behavior has been inspected in source. Its native visual and persistence behavior remains unverified."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "exit:1",
        "mission"
      ],
      "actual": "Get-MountChange measures displacement on the first row without the fact and includes that same row in the search for movement. The removal event is checked against the scheduled end time but is not ordered against an earlier displaced, still-buffed approach sample. The reader also omits the finished flag when deciding whether the order was pending.",
      "basis": {
        "consequence": "A timer that expires before the rider actually starts walking can be credited as the required mid-approach expiry. A cancellation followed by expiry during the settlement frames can also satisfy the timing checks.",
        "evidence": "MountApproachChecks.ps1 lines 51\u201364 use the first missing-fact row for both displacement and movement. MountApproachTrace.cs lines 96\u2013113 retain selected frames. A New-Walk-style trace with click and init still buffed, followed by its first 0.5 m moving sample already unbuffed at the scheduled expiry, meets these checks without any observed movement before expiry. The existing early-expiry test removes the fact at init and misses this boundary.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review exposed a gap in the new timing predicate and its synthetic boundary coverage.",
        "reference": "exit:1,mission",
        "related_to": []
      },
      "blocking_rationale": "Proving natural expiry after actual movement and before command execution is the central pre-game exit condition.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A successful natural-expiry observation establishes that the timed fact survived the click and initialization, the exact pending command moved while the fact was present, and removal occurred before execution or termination while the rider remained outside reach.",
      "id": "R1-F1",
      "location": {
        "file": "scripts/runtime/MountApproachChecks.ps1",
        "line": 57
      },
      "priority": "P1",
      "requested_correction": "Require an ordered, displaced approach observation with the timed fact still held and the command pending before the removal boundary. Correlate the native removal event with the observed transition and command lifetime. Treat ambiguous sampling windows and expiry after termination as unexercised.",
      "requested_evidence": "Add focused negative cases for movement first observed with the fact absent, a removal event inconsistent with the sampled transition, and termination before expiry. Retain a passing case with observed movement while buffed and a subsequent eligible expiry outside reach.",
      "title": "Prove the rider moved before the timed effect expired",
      "trigger": "The timer expires between initialization and the first displaced observation, or an unstarted command ends during the walk and the effect expires during the subsequent wait."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "mission"
      ],
      "actual": "The recorder stores the first matching Mount command and uses that stored object to label every movement and delivery row. The delivery hooks ignore the actual controlIdentity argument. The trace never verifies Move-slot ownership during approach, and its final refusal is whichever LastDispatchRefusal changed. Pair generation is recorded only for a successful final pair.",
      "basis": {
        "consequence": "The evidence cannot reliably distinguish the clicked order from replacement movement, a different delivery for the same actors or an unrelated refusal. A failed reproduction lacks the original shell and generation needed to establish what was refused.",
        "evidence": "MountApproachTrace.cs lines 70\u201399 assign Order once and call Row(at, Order) for delivery. RuntimeAutomationHost.MountApproach.cs lines 70\u201384 snapshot the last refusal and only record a successful owner's generation. MountApproachChecks.ps1 lines 17\u201323 compare the resulting labels. NativeMountedControlService.cs lines 268\u2013283 and 1113\u20131116 expose the command identity and pass the delivering shell's control identity. NativeRelationshipCommandProbe.cs lines 101\u2013108 and 139\u2013175 demonstrate exact slot and context observations already available in the repository.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review compared the new recorder's evidence with the existing exact-command instrumentation and its affected readers.",
        "reference": "exit:1,mission",
        "related_to": []
      },
      "blocking_rationale": "The checkpoint explicitly requires distinguishing unrelated orders, and the mission requires exact command, caster, pet, pair generation and matched refusal evidence.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The trace identifies the admitted command, its caster, pet, control shell and initial generation, establishes its ownership during movement, and ties delivery or refusal to that command's actual execution identity.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerMountedCombat/Diagnostics/MountApproachTrace.cs",
        "line": 86
      },
      "priority": "P1",
      "requested_correction": "Capture the immutable admitted relationship identity and compare it with the actual installed command and delivery context or control identity. Correlate command events and refusals with that identity, including on failed orders. Reject or classify as inconclusive any replacement, foreign delivery or unmatched refusal.",
      "requested_evidence": "Provide focused cases for replacement of the pending Move slot, another shell for the same caster and pet, an unrelated refusal and a valid failed delivery. Show that the failure record retains the original identity and generation and that the genuine single-order control still passes.",
      "title": "Bind the trace to the actual admitted and delivered Mount command",
      "trigger": "An approaching Mount is interrupted or replaced, or an outstanding execution for the same actors delivers while the trace is active."
    },
    {
      "acceptance_ids": [
        "exit:2",
        "mission"
      ],
      "actual": "The step declares settlement after IsFinished, empty command collections, no synchronous relationship transition and ten additional frames. It never checks whether the command's AbilityExecutionProcess has ended.",
      "basis": {
        "consequence": "The observer can be removed and the step counters and refusal finalized before the real delivery. A delayed delivery can be reported as a missing delivery or affect the following plan step.",
        "evidence": "RuntimeAutomationHost.MountApproach.cs lines 62\u201366 use a fixed ten-frame tail. NativeMountedControlService.cs lines 577\u2013587 document that UnitUseAbility can finish and leave the Move slot while its process continues delivering. Lines 648\u2013655 describe the transition flag as a synchronous window. NativeMountedControlService.Ownership.cs lines 39\u201351 and NativeRelationshipCommandProbe.cs line 48 explicitly include process termination in settlement.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review found that the new wait predicate omits the established native execution lifetime.",
        "reference": "exit:2,mission",
        "related_to": []
      },
      "blocking_rationale": "A fixed frame delay cannot establish terminal delivery or preserve a trustworthy failed trace for the proposed experiment.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The observer remains active until the exact command and any execution process have reached their terminal boundaries, with a separately supported unacted outcome and bounded failure handling.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.MountApproach.cs",
        "line": 62
      },
      "priority": "P1",
      "requested_correction": "Include the exact execution process in the bounded settlement predicate and record its terminal state. Permit a proven unacted termination without a process. Keep partial evidence and dispose the observer on timeout or exception.",
      "requested_evidence": "Exercise a finished command with empty slots whose process remains live beyond ten frames and subsequently delivers, a valid unacted termination without a process, and a timeout that retains the partial trace and removes the hooks.",
      "title": "Wait for the native execution process before closing the trace",
      "trigger": "UnitUseAbility finishes and clears its Move slot while its relationship ability process continues for more than ten frames."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "exit:2",
        "mission"
      ],
      "actual": "The gone case accepts an unmounted result with zero accepted dispatches and no refusal reason, without proving why the order ended. Conversely, the focused positive fixture models a delivered size refusal with one rejected dispatch. Assert-KmcPlanFinalControls reconciles that rejection, but Test-RuntimeGameResult still requires dispatchRejectedCount to be zero for a successful cavalier-plan.",
      "basis": {
        "consequence": "An unrelated interruption can be credited as the equal-size control, while a genuine delivered size refusal represented by the passing focused fixture fails the outer result validator.",
        "evidence": "horse-fades.assert.ps1 lines 16\u201319 make the reason optional. CavalierPlan.ps1 lines 1295\u20131310 admit an unacted order and account for a delivered rejection. Test-MountApproachReader.ps1 lines 31\u201345 and 62 construct and accept the delivered-rejection case. Test-RuntimeGameResult.ps1 lines 560\u2013562, 584\u2013586 and 660\u2013661 retain dispatchRejectedCount in zeroCounts. NativeMountedControlService.RejectDispatch increments it at line 1209.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review followed the new negative control through both the plan assertions and the complete game-result reader.",
        "reference": "exit:1,exit:2,mission",
        "related_to": []
      },
      "blocking_rationale": "The companion-shrink control is part of the required experiment. Both an unexplained cancellation passing and an expected refusal failing would undermine its diagnostic value.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The control accepts only a demonstrated size-invalidated pending order or a matched size refusal. The plan-specific and outer readers agree on every supported outcome and enforce exact counts for all other dispatches.",
      "id": "R1-F4",
      "location": {
        "file": "scripts/runtime/cavalier-plans/horse-fades.assert.ps1",
        "line": 19
      },
      "priority": "P1",
      "requested_correction": "Establish the cause and terminal state of the unacted path, or require an exact matched delivered size refusal. Reconcile the permitted outcome with the outer game-result counter checks while retaining strict rejection of unrelated or excess dispatches and preserving legacy scenario guards.",
      "requested_evidence": "Exercise the supported equal-size outcomes through the complete reader path, including Test-RuntimeGameResult. Reject a cancellation unrelated to size, a missing or foreign delivered refusal and an extra rejected dispatch. Keep the valid fresh remount and existing dog negative control covered.",
      "title": "Make the equal-size refusal decisive and consistent across readers",
      "trigger": "Animal Growth expires while the order is pending and native processing either cancels it before action or reaches KMC delivery and rejects it for size."
    },
    {
      "acceptance_ids": [
        "exit:2",
        "mission"
      ],
      "actual": "Assert-MountTurn only requires an initially unused action array and at least 2.5 seconds of combined Standard and Move expenditure. Assert-MountCost compares endpoints with the plain walk. Neither reader evaluates the recorded TimeMoved or separates walking expenditure from the Mount action. The passing synthetic turn-based walks show zero expenditure throughout movement and exactly three seconds of Move at the end.",
      "basis": {
        "consequence": "A missing movement debit, a shared incorrect action charge or expenditure from the wrong budget can pass all controls. Legitimate differences in walking time can also be mistaken for an action-cost regression.",
        "evidence": "horse-fades-tb.assert.ps1 lines 5\u201310 and MountApproachChecks.ps1 lines 78\u201383 implement these predicates. Test-MountApproachReader.ps1 lines 23\u201335, 45 and 63 supply the accepted turn-based records without TimeMoved or a walking debit. MountApproachTrace.cs line 144 records TimeMoved. NativeApproachMovementEvidence.cs lines 73\u201386 and NativeResourceWindowPolicy.ExactMoveCallback in RelationshipCommandIdentity.cs lines 72\u201380 describe separate native movement and acted Move charges.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review checked the synthetic success fixture against the repository's existing native movement and command-cost contracts.",
        "reference": "exit:2,mission",
        "related_to": []
      },
      "blocking_rationale": "The proposed turn-based experiment must be able to distinguish an approach failure from action exhaustion and establish ordinary native spending. The current positive fixture does not establish either.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The observation and reader distinguish the native walking debit from exactly one Mount action, preserve other budgets and account for an unacted refusal without inventing a cost.",
      "id": "R1-F5",
      "location": {
        "file": "scripts/runtime/cavalier-plans/horse-fades-tb.assert.ps1",
        "line": 9
      },
      "priority": "P2",
      "requested_correction": "Use the native movement and command-payment observations to reconcile walking and acted costs independently for the relevant mode. Check the correct action type, unrelated budgets and any unacted terminal path. Keep the plain control as a comparison without assuming identical walking expenditure.",
      "requested_evidence": "Add passing records with measured walking and one correct Mount debit, including different legal walking distances. Reject missing walking expenditure, a free or double Mount charge shared by all controls, the wrong action budget and an unexplained companion debit.",
      "title": "Separate turn-based walking expenditure from the Mount action",
      "trigger": "The plain and resized approaches all omit the walking debit or all charge the same incorrect action, so their endpoint totals agree."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmc-codex-resized-riders-20261229081811-a6f9-r01-d941a4",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate implements current-size eligibility using original supported seat identities and adds real-time and turn-based traced Mount plans. The instrumentation preserves the existing PR's gameplay sources. The focused gate passed, but the trace and readers require correction before native exercise.",
    "pending_later_phase_work": [
      "Run the reviewed instrumented baseline in Kingmaker 2.1.7b and establish actual corpulence, approach radius, stopping distance, delivery legality and the timed-expiry outcome with controls.",
      "Correct only demonstrated gameplay defects and repeat affected native cases on the final relevant build.",
      "Complete the required riding, pose, reach, simultaneous resize, action, persistence, paused-save, restoration and boundary observations, including unmounted controls.",
      "Record final qualification, machine and artifact identities, native verdicts, failed evidence, images and exact restoration for every live transaction. Submit the final checkpoint."
    ],
    "remaining_owner_review": [
      "Visual and HUMAN PLAY acceptance of the resized seats and transitions.",
      "The decision on the draft PR and any eventual release."
    ],
    "scope_reviewed": "Reviewed the full feature diff and focused evidence. Adjacent paths included Sprint5Fixture.Click, PlanReady, PlanOwnPath, plan disposal and failure recording, native approach interruption, shell registration and process binding, Mount delivery, action accounting, the existing dog late-order control, generic plan and game-result validation, original-body selection, active-pair invalidation, saddle and transform cleanup, deferred save readiness and exploration versus combat archive restoration.",
    "unresolved_questions": [
      "Whether Kingmaker changes the rider's effective corpulence during the walk and whether the original Mount order stops outside the new legal distance remains a native question."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
