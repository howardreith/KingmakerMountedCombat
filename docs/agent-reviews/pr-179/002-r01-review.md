<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r01-review part=1/2 sha256=3a940e5e407a24d7b95bff6ff1dfae5dc70f64747215b0163116205fbdc806cf -->
_Part 1 of 2._

### Codex GPT-6.3 Astra — review — round 1 — candidate `fe46ee853a`

**Decision:** `changes_required` — The focused Candidate gate passed, but the proposed experiment can reject a correct fallback and interruption, accept incorrect swing counts and payment, and miss a transferred bonus or repeated routine. The movement exception also lacks the required isolation from nested planning and unrelated restrictions.

Continuation for Claude
Resolve the planning-authority and measurement findings before launch. Exercise the actual plan assertions with records shaped like the production trace, including the failure cases in the findings. Confirm the remaining focused selection against the repaired inputs and obtain independent review of the resulting coherent change. Preserve the existing native spending, charge ownership, safety guards, failed evidence and workflow budget. In-game results remain pending at this checkpoint.

#### Findings

**R1-F1** · P1 · required_gap · blocks readiness — The movement exception does not identify the requesting attack or the cause of restriction
- Location: `src/KingmakerMountedCombat/Integration/MountedPatchController.cs:2540`; acceptance: exit:2, mission
- Basis: `requirement` — mission,exit:2; origin: first_review (The entire planning exception is part of the original draft under first review.)
- Consequence: A nested same-mount planning query can receive the outer charge's permission. A restriction independent of the ride can also be erased, granting a full attack without establishing the required entitlement.
- Evidence: MountedPairAttackCommand.cs lines 2989–3025 and MountedPatchController.cs lines 2536–2544 implement the ambient marker and unconditional override. Test-MmrAttackOrdersNativeContract.ps1 lines 77–85 identifies both UsedOneMoveAction and the actor context's EnabledFullAttack as inputs. PairedActivationControls.cs lines 206–236 preserves a separate partner attack-mode context. MountedCombatController.cs lines 3473–3476 demonstrates that attack objects can be initialized without occupying Standard.
- Trigger: A second attack is initialized for the same mount during the outer native planning call, or the native getter returns true because of a restriction other than the forced ride.
- Expected: Only the exact charging mount command's native planning may disregard the restriction attributable to its forced ride. Independent restrictions and nested queries must retain their native answers.
- Actual: The thread-static planningPounce covers all of base.OnStart. PlanningMountPounce establishes that the outer command occupies Standard, but it receives no identity for the attack whose InitAttacks is querying the combat state. The postfix also turns every affirmative native restriction into false while that marker matches.
- Why it blocks / does not: The mission explicitly requires isolation from nested commands and verification of the exact reason for overriding the native restriction. The slot check and scoped flag alone do not establish either property.
- Requested correction: Bind the exception to the requesting native attack plan and establish which restriction the ride caused. Preserve independent native restrictions. If the installed contract rules out a suspected path, supply the specific contract evidence and exercise that boundary.
- Requested evidence: Focused checks showing the eligible charge replan, a nested different attack for the same mount while the outer command still owns Standard, an independent restriction, a different actor, exceptional exit, cancellation and a subsequent ordinary attack. Confirm the relevant installed getter and planning contracts.

**R1-F2** · P1 · defect · blocks readiness — The target-loss reader rejects a valid fallback and cannot prove a stationary carry
- Location: `scripts/runtime/CavalierPlan.ps1:637`; acceptance: exit:1, exit:2, mission
- Basis: `requirement` — exit:1,exit:2,mission; origin: first_review (The new target-loss selection and its reader are being reviewed together for the first time.)
- Consequence: The intended successful fallback cannot pass the real reader. Removing the incompatible check alone would permit a fresh ordinary attack or a chase to masquerade as the authorized stationary carry. The alternate foe can be out of reach when the target-loss case claims otherwise.
- Evidence: RuntimeAutomationHost.CavalierPlanSteps.cs lines 1876–1877 and 1909–1912, MountedCombatController.ChargeFollowThrough.cs lines 63–65, CavalierPlan.ps1 lines 603, 637–642, 716–726 and 890–891. CavalierPlanTrace.cs line 845 records five foe attributes without reach. pounce-loss.assert.ps1 lines 10–18 and 25–27 rely on those attributes. Test-MountedPounceReader.ps1 lines 29–30 and 72 omit the production allowance fields.
- Trigger: In pounce-loss/fell-first the rider kills t-a before the mount starts and the carried attack correctly bites t-b once.
- Expected: A legitimate unspent ordinary bite on an already reachable replacement passes. It remains tied to the charge's carried order, receives no charge allowance or bonus, and cannot be replaced by a fresh command or approach.
- Actual: PlanCharge records a strike distance only when MountChargeTarget equals the original foe. The ordinary fallback correctly has a null MountChargeTarget, so its trace says measured = charge end. Test-KmcPlanAllowance rejects that non-skipped record before the another-enemy branch runs. The synthetic positive omits allowance entirely. The fallback branch also lacks a binding to the carried order and its replacement's actual reach. Assert-SecondInReach reads consciousness and targetability from foes, which contains no reach observation.
- Why it blocks / does not: This is a deterministic disagreement between the intended product behavior, observer and reader, with a separate false-pass risk on the same carry obligation.
- Requested correction: Record the actual carried command and replacement-target admission, including reach and movement at the handoff. Judge the fallback against its own ordinary-strike measurements and preserve the original-target allowance checks for charged strikes. Establish alternate-target reach or non-reach at the relevant loss boundary.
- Requested evidence: A production-shaped positive fallback record including allowance, measured, command ownership and roll identity. Negative cases should reject a fresh order, a mismatched command or roll, an approach, an unreachable alternate presented as reachable, a transferred bonus and a second swing.

**R1-F3** · P1 · defect · blocks readiness — PowerShell counts the planned attacks instead of delivered rows for singleton results
- Location: `scripts/runtime/MountedPounceChecks.ps1:17`; acceptance: exit:1, mission
- Basis: `requirement` — exit:1,mission; origin: first_review (These PowerShell output-shape assumptions occur in the newly added plan assertions.)
- Consequence: A correct skipped attack fails in StrictMode. A truncated rider routine can appear complete, undermining the independent-entitlement control.
- Evidence: MountedPounceChecks.ps1 lines 4 and 17, pounce-loss.assert.ps1 line 22, pounce-open.assert.ps1 line 23 and pounce-turns.assert.ps1 lines 18–19. Read-CavalierPlanRun.ps1 and both runtime result validators enable StrictMode. The independent PowerShell 5.1 probe reproduced both scalarization outcomes.
- Trigger: The mount correctly makes no attack in fell-alone, or a both-Pounce rider delivers just one row whose count is 2 or 3.
- Expected: Delivered swing cardinality is counted independently of each attack's declared count, including empty and singleton collections.
- Actual: Get-PounceSwings returns pipeline output. Calling .Count directly on that output accesses no object for zero rows and the attack row's own count field for one row. The latter is the native planned length. The both-Pounce assertions separately check each row's declared length, so a singleton reporting the expected plan length can satisfy the rider count.
- Why it blocks / does not: The affected cases are required controls for zero spending and independent rider attacks. The focused synthetic test calls the generic follow-through reader without exercising these assertions.
- Requested correction: Materialize the returned swing collection at the counting sites, including fell-alone, and compare actual delivered rows independently with planned counts.
- Requested evidence: Run the real plan assertions under StrictMode with zero, one, two and three delivered rows. A zero-row fell-alone case must pass, while one delivered rider swing declaring a two- or three-swing plan must fail the corresponding both-Pounce case.

**R1-F4** · P1 · defect · blocks readiness — The interruption reader accepts extra claws and rejects a legitimate Stop reason
- Location: `scripts/runtime/CavalierPlan.ps1:665`; acceptance: exit:1, mission
- Basis: `requirement` — exit:1,mission; origin: first_review (The cut-short result and its Stop and target-death cases are new in this candidate.)
- Consequence: The reader can approve attacks made after an effective interruption and reject an appropriate cancellation, obscuring whether the command actually stopped at the required boundary.
- Evidence: CavalierPlan.ps1 lines 610–613, 663–667, 693–697 and 713. pounce-open.assert.ps1 lines 16–20 only excludes five or more blows. Test-MountedPounceReader.ps1 lines 67–71 tests two and five without testing three or four. MountedCombatController.cs lines 2734–2744 and 4130–4135 call AbandonDrainedCharge, which records the reason at MountedCombatController.ChargeFollowThrough.cs lines 255–260 and 389–399.
- Trigger: The charge is cut after swing two, with the rider already finished and the mount still executing its routine.
- Expected: An effective Stop or death after two delivered swings ends the routine with no further attack. The terminal disposition and product summary must agree with the observed cause.
- Actual: The cut branch permits any delivered total from change.seen through planned.count minus one. The meanwhile check only establishes when the intervention was requested. A five-swing plan stopped after two can deliver three or four and still pass. Conversely the common summary check requires a null reason even when Stop ends a drained charge and the product records ended by stop or hold.
- Why it blocks / does not: Stopping remaining swings after target loss or interruption is an explicit behavior under test. The current verdict does not discriminate the relevant boundary.
- Requested correction: Bind the interruption to the effective Stop or life-state event and the command's terminal record. Reject subsequent swings and replacement attacks. Accept only the corresponding legitimate terminal reasons, including the drained-charge Stop path.
- Requested evidence: Positive production-shaped Stop and death traces after two blows, plus negative mutations with three, four and five delivered blows, an unrelated terminal cause, an ineffective intervention and a replacement command.

**R1-F5** · P1 · defect · blocks readiness — The payment checks do not establish recovery or preservation of the Standard debit
- Location: `scripts/runtime/MountedPounceChecks.ps1:30`; acceptance: exit:1, mission
- Basis: `requirement` — exit:1,mission; origin: first_review (The new delayed and full-routine paths depend on the combined payment readers for their acceptance.)
- Consequence: An early action, refund or incorrectly charged skipped attack can be reported as a legitimate delayed, exactly-once payment.
- Evidence: MountedPounceChecks.ps1 lines 25–32, CavalierPlan.ps1 lines 643–645, 688–705 and 1665–1678. RuntimeAutomationHost.CavalierPlanSteps.cs lines 1763–1764 already records the intervention's mountStandard. CavalierPlanTrace.cs lines 677–683 records all three action counters after acts. The current tests mutate the first payment without exercising the later debt trajectory.
- Trigger: A mount still owes part of its prior Standard when its delayed attack starts, or the first swing pays correctly and a later swing clears the remaining cooldown.
- Expected: The mount is unavailable at joint impact, legitimately recovers before its delayed native attack starts, pays one Standard at the first swing and retains the expected remaining debt through later swings and termination. A skipped strike changes no entitlement.
- Actual: Assert-PounceCooling establishes that an earlier Standard would still be owed at the rider's attack start. It never compares recovery with the mount's actual strike start. The generic reader checks the first mount payment and only an upper bound on later Standard debt. A premature drop to zero or an early delayed strike followed by an apparently normal first debit can pass. The skipped-strike check only compares the final value with the initial value.
- Why it blocks / does not: The checkpoint explicitly requires distinguishing incorrect payment. A positive initial debit and an upper bound on later debt do not establish that the debit remained in force or that the mount was ready when it attacked.
- Requested correction: Correlate the prior payment, actual readiness and native strike start using the game clock and observed action state. Check both excessive and insufficient remaining debt through later acts and terminal state, accounting for legitimate clock progression and turn boundaries. Verify skipped strikes against the expected decay of existing debt.
- Requested evidence: Focused regressions rejecting a delayed attack that starts before recovery, a later swing that refunds the first debit, a repeated debit and a skipped strike that consumes action time. Include valid immediate, delayed, turn-based and real-time records.

**R1-F6** · P1 · required_gap · blocks readiness — The reaction case proves a request during Pounce but not an isolated delivery
- Location: `scripts/runtime/cavalier-plans/pounce-loss.assert.ps1:31`; acceptance: exit:1, mission
- Basis: `requirement` — exit:1,mission; origin: first_review (The opportunity intervention and its acceptance checks are new in this round.)
- Consequence: A reaction queued until after the Pounce, an unrelated reaction or a wrongly charged reaction roll can satisfy the isolation case without testing the intended overlap.
- Evidence: CavalierPlanTrace.cs lines 253–279 permits a queued command and returns only a boolean. RuntimeAutomationHost.CavalierPlanSteps.cs line 1771 records that boolean. pounce-loss.assert.ps1 lines 29–32 checks the entire step. CavalierPlan.ps1 lines 581–589 derives owed from roll.charge, while lines 706–710 bind only the non-opportunity mount blows.
- Trigger: Native queues the requested opportunity after swing two and executes it only after the Pounce ends, or another reaction occurs during the same step.
- Expected: The exact requested native reaction is delivered during the mount's ongoing Pounce, has its own command and roll, receives no charge bonus and leaves the original routine and payment intact.
- Actual: AskAside discards the exact opportunity command once it sees that native accepted or queued it. The reaction assertion searches the whole step for an opportunity with a different order and checks the attack's flags. It does not require that command's delivery between the Pounce swings or bind its roll and bonus sources. The generic bonus check derives the expected bonus from the roll's own charge flag.
- Why it blocks / does not: The experiment must distinguish a transferred charge bonus during delivery. Requesting an opportunity in that window does not establish that its roll occurred there.
- Requested correction: Retain the requested reaction command identity. Bind the delivered attack and roll to it, require delivery inside the intended swing interval and explicitly exclude the charge flag and attributed bonus on that roll.
- Requested evidence: An interleaved reaction passing the complete assertion, plus refusals for a reaction after the final claw, a different command, a mismatched roll and a reaction roll carrying the mount's charge bonus.

**R1-F7** · P2 · required_gap · blocks readiness — The real-time Smilodon control ends before it proves no repeat after recovery
- Location: `scripts/runtime/cavalier-plans/bearboar-smilodon-charge.json:36`; acceptance: exit:1, mission
- Basis: `requirement` — mission,exit:1; origin: first_review (The mission assigns a new no-repeat obligation to this existing first-batch plan.)
- Consequence: A second routine that begins when Standard becomes available can remain completely outside the experiment, even though the first five swings pass.
- Evidence: bearboar-smilodon-charge.json lines 35–38, Assert-BarebackArms.ps1 lines 163–181, BarebackSeatChecks.ps1 lines 189–191 and RuntimeAutomationHost.CavalierPlanSteps.cs lines 1097–1104 and 1913. The seat checks measure frames and rendering, without a recovery deadline or ready-state assertion.
- Trigger: A completed Pounce leaves a retained attack that starts again when the mount's six-second Standard recovers.
- Expected: The completed mounted Smilodon charge remains under observation through actual Standard recovery with a surviving, available target and no new player order. No second charge-owned routine begins.
- Actual: The existing real-time Smilodon plan observes the seat and removes the hostile immediately after the charge. The revised assertion counts attacks within charge and checks survival there. Neither the observation nor the assertion establishes that the mount recovered while the same enemy remained available. The common charge runner can also cancel a residual manual target before the observation.
- Why it blocks / does not: The first-batch Smilodon case is expressly required to demonstrate no second routine after recovery. Its current observation window can end before that behavior becomes possible.
- Requested correction: Provide a guarded recovery observation for the completed real-time Smilodon charge. Establish elapsed game time and actual readiness, account for any fixture-issued cancellation, and reject a second routine or payment before target removal.
- Requested evidence: A reader regression accepting a quiet interval through verified recovery and rejecting an interval ending early or containing a second attack command or routine after recovery.

**R1-F8** · P2 · required_gap · blocks readiness — Equipment is still treated as the complete native attack plan
- Location: `scripts/runtime/CavalierPlan.ps1:669`; acceptance: exit:1, mission
- Basis: `requirement` — mission,exit:1; origin: first_review (The starting draft added the generic equipment comparison, and the new trace and assertions retain it.)
- Consequence: The reader rejects a legitimate repeated weapon granted by an additional-attack effect and cannot compare the native replan's weapon sequence with delivery. An incorrect single hoof can pass the required Elk gore control.
- Evidence: RuntimeAutomationHost.BarebackPlan.cs lines 465–467 enumerates equipped limbs. RuntimeAutomationHost.CavalierPlanSteps.cs lines 1788–1790 records them before the order. CavalierPlanTrace.cs lines 1070–1073 records flags and length at act. CavalierPlan.ps1 lines 663–674 compares against equipment. Assert-BarebackArms.ps1 lines 67–74 and 169–175 checks membership and count for Elk.
- Trigger: An eligible mount has an effect that grants an additional attack with an equipped weapon, or the non-Pounce Elk delivers the wrong one of its three weapons.
- Expected: The experiment can compare the admitted primary plan, the final native plan and delivered rules, including legal repeated weapons. The unbuffed Smilodon, Leopard and Elk controls independently establish the specified weapon routines.
- Actual: The generic Pounce reader always equates the delivered weapon multiset with the equipment list captured at order time. The trace exposes the native plan length on act rows but does not record the initial and rebuilt weapon plans. For the base-game Elk, the control checks that it bears Gore and two Hooves and delivers one listed weapon, without requiring that delivered weapon to be Gore.
- Why it blocks / does not: The mission explicitly requires the native routine as the reference for effects that add attacks and independent fixed checks for the unbuffed controls.
- Requested correction: Capture enough of the native plan before and after the replan to identify the weapons and their multiplicities. Compare delivery with that plan or its valid interrupted prefix. Keep species-specific fixed expectations in the unbuffed fixtures and require the Elk's actual single gore.
- Requested evidence: Reader cases for a legitimate additional attack from the native plan, a duplicated or substituted weapon absent from that plan, a truncated routine and an Elk that delivers a hoof instead of its gore.

**R1-F9** · P2 · required_gap · blocks readiness — The timing controls do not establish the claimed activation and opening conditions
- Location: `scripts/runtime/cavalier-plans/chosen-pounce.assert.ps1:17`; acceptance: exit:1, mission
- Basis: `requirement` — mission,exit:1; origin: first_review (These initiative and opening controls are new mission cases under first review.)
- Consequence: A reversed first initiative, a duplicate mount turn consumed by the fixture or an opener that never exercised the pre-initiative strike can all be reported as the intended timing controls.
- Evidence: chosen-pounce.assert.ps1 lines 17–21 and 30–33, pounce-turns.assert.ps1 lines 12–26 and pounce-open.assert.ps1 lines 4–6. RuntimeAutomationHost.CavalierPlanSteps.cs lines 1582–1584 samples initiative at first movement and lines 2032–2053 records turns advanced by the fixture. CavalierPlanTrace.cs lines 691–706 and 843 already provides native turn and waiting observations. CavalierPlan.ps1 line 1155 distinguishes genuine turn starts from paired preparation.
- Trigger: The mount receives its own intervening turn, or combat initiative completes between the first movement sample and the mount's attack.
- Expected: The first case verifies the rider actually won initiative. Both turn-based cases establish one paired activation per expected round. The opening test establishes the mount's initiative state at the strike and the end of any exemption before spending.
- Actual: chosen-pounce sets initiative modifiers but checks only that the attacks occur on the rider's turn. The turn-based plans compare attack rounds without inspecting intervening independent turns. PlanNextTurn can end a controllable turn while seeking the next rider turn. The opening case checks initiative when movement first begins, without establishing that the mount was still waiting when its strike started.
- Why it blocks / does not: The mission requires both initiative arrangements, an actual opening strike and no stolen or duplicate turn. The current predicates can pass without establishing those conditions.
- Requested correction: Use the recorded initiative results, actual turn starts and fixture-ended turns to judge the turn sequence. Capture or correlate the opening mount strike's initiative state at admission and its normal payment state at delivery.
- Requested evidence: Positive records for both initiative arrangements and the opening strike, with negative cases for reversed initiative, an extra mount turn, a missing rider activation and an opening attack that began only after initiative was available.

**R1-F10** · P2 · evidence_gap · blocks readiness — The remaining required focused validation is not confirmed
- Location: `scripts/Test-CavalierPlan.ps1:3`; acceptance: exit:2, mission
- Basis: `required_evidence` — mission,exit:2; origin: first_review (This is the initial assessment of the available pre-launch validation evidence.)
- Consequence: The build gate is green while validation of the modified plan engine and the rest of the mission's focused selection remains unconfirmed. The unexercised plan-specific assertions contain material failures identified in this review.
- Evidence: The controller receipt and log for gate-focused-fe46ee853a92-d43d449b6c4-a3545e14304 identify the actual nine stages. developer-tool-transcript.md says the foreground log was withheld. developer-report.json lines 48–68 lists the additional claims and unfinished Cavalier plan suite. The mission's section 4 requires planning and confirming the affected focused selection.
- Trigger: The candidate proceeds to native testing on the strength of the nine-stage receipt and the developer's unverified additional test summaries.
- Expected: The actual focused selection and outcomes for the affected domain, companion and charge readers, opening callbacks, rider full-attack policy, paired activation and Cavalier plan checks are identifiable and bound to the reviewed inputs.
- Actual: The confirmed focused receipt ran Test-CompanionAttackReader.ps1 alongside the standard Candidate stages. The developer reports additional Pounce, charge, opening, rider and plan checks separately, but their execution records are unavailable. Test-CavalierPlan.ps1 is explicitly unfinished.
- Why it blocks / does not: The required focused gate itself passed. The additional pre-launch checks expressly selected by the mission still need verifiable coverage before the experiment is suitable for launch.
- Requested correction: Supply the focused selection and execution records for the missing checks, including the applicable Cavalier plan validation and repaired reader regressions. Reuse verified unchanged artifacts where permitted and keep the work within the assigned validation limits.
- Requested evidence: A candidate-bound selection record and actual pass/fail output for the relevant checks, with any incomplete or failed shard explicitly identified. Existing verifiable records are sufficient where input identity is established.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, CURRENT.md, AUTONOMOUS-RESUME.md, the mission, developer report, withheld-transcript notice, gate receipt and prior-findings ledger.; The handoff implementation and subsequent changes, command admission and ownership, movement and paired activation contracts, native attack lifecycle, charge bonuses and defense, target carry, interruption and deferred Mighty Charge resolution.; Cavalier plan execution and tracing, generic and plan-specific readers, synthetic reader tests, manifest selection, harness guard changes, charge and companion controls, runtime launcher and restoration checks.
- **Executed verification:** On DATA, verified the detached HEAD and inspected the complete 31-file feature diff from b7e7052696f45aa133722322dc9a94d5fe618f5d. The diff passed git diff --check.; Verified the controller's focused receipt against the candidate SHA and its log SHA-256 6bdde7d7529c7613aa842bfdfcc520bd13c68010fce1df350ed3f33e16d11956. The DATA Candidate run completed in 527 seconds with 9/9 stages passing and an unchanged worktree.; The receipt confirms the Release build, 1,824 component checks, 163 source checks, 9 patch-order checks, 124 companion-reader checks, 293 harness checks, paired activation contracts, runtime artifact manifest checks and 853 Kingmaker assembly checks. The Release DLL MVID was 1e8e4b2f-f0a9-46cc-bce4-b254e2e479b8.; Independently checked the manifest's 218 distinct plan names and normalized plan hashes for the five new Pounce selections and the six relevant existing controls. The new selections each declare cav08 run suffixes 01 through 04.; Reproduced the swing-count problem in a read-only Windows PowerShell 5.1 StrictMode probe on DATA. An empty filtered pipeline raised a missing Count property error. A single JSON attack row with count 3 returned 3 for the unwrapped expression's Count.
- **Source inspection only:** The joint and delayed paths both reach StartNativeAttack after single-primary admission. The implementation reads the live Pounce and stagger state and restores the planning marker in a finally block.; The attack-rule handler checks the delivering command's last rule, executor, target, weapon and opportunity status. The revised bull-rush wait uses attack-plan exhaustion or termination.; The harness change limits the additional IsCharge assignment to the scoped planning block. The launcher retains plan validation, identity checks, lock and transaction boundaries, isolated fixture handling and restoration verdicts.
- **Required gaps:** Command-specific and cause-specific isolation of the mount's planning exception has not been established.; The proposed readers and fixtures do not yet discriminate all required fallback, interruption, reaction, payment, recovery, native routine and initiative outcomes.; The evidence supplied does not confirm the complete focused selection required before launch.
- **Limitations:** The foreground developer transcript was withheld. The controller receipt is the available execution record for the Candidate gate. Separate reported test runs and direct installed-game decompilation could not be independently confirmed.; The read-only review did not execute builds, repository runtime workflows, WhatIf qualification or native scenarios. No Kingmaker run occurred on DATA or OLD LAPTOP for this review.; The installed game contracts were assessed through the repository's contract checks, recorded gate output and source. Actual native planning, timing and restoration remain unobserved.

#### Summary

- **Delivered behavior:** The draft routes immediate and delayed mount strikes through a live Pounce decision at native attack start, scopes the planning and delivery flags, suppresses continuation onto another enemy and delays Mighty Charge push until the joint routine ends. It adds five guarded plans and associated readers. The production build and confirmed offline gate passed. Native behavior remains a hypothesis.
- **Scope reviewed:** Reviewed the complete merge-base-to-candidate draft and subsequent edits. The principal risks examined were a valid carry or Stop being rejected, a truncated routine or incorrect debit passing, and a reaction occurring outside the claimed overlap. Adjacent paths included joint admission, delayed dispatch, native attack replanning, paired movement and activation, rider full attacks, opening cooldown handling, rule and roll attribution, AC and CMD, target handoff and routine continuation, cancellation, charge draining, Mighty Charge resolution, fixture custody, plan selection and guarded restoration.
- **Pending later-phase work:** After correcting the blocking issues and completing pre-launch review, qualify the guarded launcher and fresh run identity, then begin with chosen-pounce under the existing executor and budget rules.; Collect the first-batch and follow-up native traces, command and payment ledgers, target-loss and bonus-isolation evidence, and exact restoration dispositions on the machine actually used.; Preserve failed attempts and reader verdicts, update the draft and support documentation with measured results, and obtain the final independent review.
- **Unresolved questions:** Whether Kingmaker rebuilds and delivers the complete mounted routine on both paths, including the actual timing of the delayed and interrupted fixtures, remains for native verification.
- **Remaining owner review:** Howie retains player-facing acceptance, review of the final evidence and the merge decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c799-ec20-7ee0-aafb-6dc550cc376b`, duration 983.3s, response sha256 `c9dd926f1199c6f795e00a78a2ebe39a94935067b701d722412d484fbd3f521f`, request `kmc-codex-mounted-charge-pounce-20261230101048-6c18-r01-15f14a`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "fe46ee853a920b22438e9fb91f0b43d6b3241151",
  "checkpoint_id": "before-native",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The focused Candidate gate passed, but the proposed experiment can reject a correct fallback and interruption, accept incorrect swing counts and payment, and miss a transferred bonus or repeated routine. The movement exception also lacks the required isolation from nested planning and unrelated restrictions.\n\nContinuation for Claude\nResolve the planning-authority and measurement findings before launch. Exercise the actual plan assertions with records shaped like the production trace, including the failure cases in the findings. Confirm the remaining focused selection against the repaired inputs and obtain independent review of the resulting coherent change. Preserve the existing native spending, charge ownership, safety guards, failed evidence and workflow budget. In-game results remain pending at this checkpoint.",
  "evidence_assessment": {
    "executed_verification": [
      "On DATA, verified the detached HEAD and inspected the complete 31-file feature diff from b7e7052696f45aa133722322dc9a94d5fe618f5d. The diff passed git diff --check.",
      "Verified the controller's focused receipt against the candidate SHA and its log SHA-256 6bdde7d7529c7613aa842bfdfcc520bd13c68010fce1df350ed3f33e16d11956. The DATA Candidate run completed in 527 seconds with 9/9 stages passing and an unchanged worktree.",
      "The receipt confirms the Release build, 1,824 component checks, 163 source checks, 9 patch-order checks, 124 companion-reader checks, 293 harness checks, paired activation contracts, runtime artifact manifest checks and 853 Kingmaker assembly checks. The Release DLL MVID was 1e8e4b2f-f0a9-46cc-bce4-b254e2e479b8.",
      "Independently checked the manifest's 218 distinct plan names and normalized plan hashes for the five new Pounce selections and the six relevant existing controls. The new selections each declare cav08 run suffixes 01 through 04.",
      "Reproduced the swing-count problem in a read-only Windows PowerShell 5.1 StrictMode probe on DATA. An empty filtered pipeline raised a missing Count property error. A single JSON attack row with count 3 returned 3 for the unwrapped expression's Count."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, CURRENT.md, AUTONOMOUS-RESUME.md, the mission, developer report, withheld-transcript notice, gate receipt and prior-findings ledger.",
      "The handoff implementation and subsequent changes, command admission and ownership, movement and paired activation contracts, native attack lifecycle, charge bonuses and defense, target carry, interruption and deferred Mighty Charge resolution.",
      "Cavalier plan execution and tracing, generic and plan-specific readers, synthetic reader tests, manifest selection, harness guard changes, charge and companion controls, runtime launcher and restoration checks."
    ],
    "limitations": [
      "The foreground developer transcript was withheld. The controller receipt is the available execution record for the Candidate gate. Separate reported test runs and direct installed-game decompilation could not be independently confirmed.",
      "The read-only review did not execute builds, repository runtime workflows, WhatIf qualification or native scenarios. No Kingmaker run occurred on DATA or OLD LAPTOP for this review.",
      "The installed game contracts were assessed through the repository's contract checks, recorded gate output and source. Actual native planning, timing and restoration remain unobserved."
    ],
    "required_gaps": [
      "Command-specific and cause-specific isolation of the mount's planning exception has not been established.",
      "The proposed readers and fixtures do not yet discriminate all required fallback, interruption, reaction, payment, recovery, native routine and initiative outcomes.",
      "The evidence supplied does not confirm the complete focused selection required before launch."
    ],
    "source_inspection_only": [
      "The joint and delayed paths both reach StartNativeAttack after single-primary admission. The implementation reads the live Pounce and stagger state and restores the planning marker in a finally block.",
      "The attack-rule handler checks the delivering command's last rule, executor, target, weapon and opportunity status. The revised bull-rush wait uses attack-plan exhaustion or termination.",
      "The harness change limits the additional IsCharge assignment to the scoped planning block. The launcher retains plan validation, identity checks, lock and transaction boundaries, isolated fixture handling and restoration verdicts."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "exit:2",
        "mission"
      ],
      "actual": "The thread-static planningPounce covers all of base.OnStart. PlanningMountPounce establishes that the outer command occupies Standard, but it receives no identity for the attack whose InitAttacks is querying the combat state. The postfix also turns every affirmative native restriction into false while that marker matches.",
      "basis": {
        "consequence": "A nested same-mount planning query can receive the outer charge's permission. A restriction independent of the ride can also be erased, granting a full attack without establishing the required entitlement.",
        "evidence": "MountedPairAttackCommand.cs lines 2989\u20133025 and MountedPatchController.cs lines 2536\u20132544 implement the ambient marker and unconditional override. Test-MmrAttackOrdersNativeContract.ps1 lines 77\u201385 identifies both UsedOneMoveAction and the actor context's EnabledFullAttack as inputs. PairedActivationControls.cs lines 206\u2013236 preserves a separate partner attack-mode context. MountedCombatController.cs lines 3473\u20133476 demonstrates that attack objects can be initialized without occupying Standard.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The entire planning exception is part of the original draft under first review.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires isolation from nested commands and verification of the exact reason for overriding the native restriction. The slot check and scoped flag alone do not establish either property.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Only the exact charging mount command's native planning may disregard the restriction attributable to its forced ride. Independent restrictions and nested queries must retain their native answers.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerMountedCombat/Integration/MountedPatchController.cs",
        "line": 2540
      },
      "priority": "P1",
      "requested_correction": "Bind the exception to the requesting native attack plan and establish which restriction the ride caused. Preserve independent native restrictions. If the installed contract rules out a suspected path, supply the specific contract evidence and exercise that boundary.",
      "requested_evidence": "Focused checks showing the eligible charge replan, a nested different attack for the same mount while the outer command still owns Standard, an independent restriction, a different actor, exceptional exit, cancellation and a subsequent ordinary attack. Confirm the relevant installed getter and planning contracts.",
      "title": "The movement exception does not identify the requesting attack or the cause of restriction",
      "trigger": "A second attack is initialized for the same mount during the outer native planning call, or the native getter returns true because of a restriction other than the forced ride."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "exit:2",
        "mission"
      ],
      "actual": "PlanCharge records a strike distance only when MountChargeTarget equals the original foe. The ordinary fallback correctly has a null MountChargeTarget, so its trace says measured = charge end. Test-KmcPlanAllowance rejects that non-skipped record before the another-enemy branch runs. The synthetic positive omits allowance entirely. The fallback branch also lacks a binding to the carried order and its replacement's actual reach. Assert-SecondInReach reads consciousness and targetability from foes, which contains no reach observation.",
      "basis": {
        "consequence": "The intended successful fallback cannot pass the real reader. Removing the incompatible check alone would permit a fresh ordinary attack or a chase to masquerade as the authorized stationary carry. The alternate foe can be out of reach when the target-loss case claims otherwise.",
        "evidence": "RuntimeAutomationHost.CavalierPlanSteps.cs lines 1876\u20131877 and 1909\u20131912, MountedCombatController.ChargeFollowThrough.cs lines 63\u201365, CavalierPlan.ps1 lines 603, 637\u2013642, 716\u2013726 and 890\u2013891. CavalierPlanTrace.cs line 845 records five foe attributes without reach. pounce-loss.assert.ps1 lines 10\u201318 and 25\u201327 rely on those attributes. Test-MountedPounceReader.ps1 lines 29\u201330 and 72 omit the production allowance fields.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new target-loss selection and its reader are being reviewed together for the first time.",
        "reference": "exit:1,exit:2,mission",
        "related_to": []
      },
      "blocking_rationale": "This is a deterministic disagreement between the intended product behavior, observer and reader, with a separate false-pass risk on the same carry obligation.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A legitimate unspent ordinary bite on an already reachable replacement passes. It remains tied to the charge's carried order, receives no charge allowance or bonus, and cannot be replaced by a fresh command or approach.",
      "id": "R1-F2",
      "location": {
        "file": "scripts/runtime/CavalierPlan.ps1",
        "line": 637
      },
      "priority": "P1",
      "requested_correction": "Record the actual carried command and replacement-target admission, including reach and movement at the handoff. Judge the fallback against its own ordinary-strike measurements and preserve the original-target allowance checks for charged strikes. Establish alternate-target reach or non-reach at the relevant loss boundary.",
      "requested_evidence": "A production-shaped positive fallback record including allowance, measured, command ownership and roll identity. Negative cases should reject a fresh order, a mismatched command or roll, an approach, an unreachable alternate presented as reachable, a transferred bonus and a second swing.",
      "title": "The target-loss reader rejects a valid fallback and cannot prove a stationary carry",
      "trigger": "In pounce-loss/fell-first the rider kills t-a before the mount starts and the carried attack correctly bites t-b once."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "mission"
      ],
      "actual": "Get-PounceSwings returns pipeline output. Calling .Count directly on that output accesses no object for zero rows and the attack row's own count field for one row. The latter is the native planned length. The both-Pounce assertions separately check each row's declared length, so a singleton reporting the expected plan length can satisfy the rider count.",
      "basis": {
        "consequence": "A correct skipped attack fails in StrictMode. A truncated rider routine can appear complete, undermining the independent-entitlement control.",
        "evidence": "MountedPounceChecks.ps1 lines 4 and 17, pounce-loss.assert.ps1 line 22, pounce-open.assert.ps1 line 23 and pounce-turns.assert.ps1 lines 18\u201319. Read-CavalierPlanRun.ps1 and both runtime result validators enable StrictMode. The independent PowerShell 5.1 probe reproduced both scalarization outcomes.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "These PowerShell output-shape assumptions occur in the newly added plan assertions.",
        "reference": "exit:1,mission",
        "related_to": []
      },
      "blocking_rationale": "The affected cases are required controls for zero spending and independent rider attacks. The focused synthetic test calls the generic follow-through reader without exercising these assertions.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Delivered swing cardinality is counted independently of each attack's declared count, including empty and singleton collections.",
      "id": "R1-F3",
      "location": {
        "file": "scripts/runtime/MountedPounceChecks.ps1",
        "line": 17
      },
      "priority": "P1",
      "requested_correction": "Materialize the returned swing collection at the counting sites, including fell-alone, and compare actual delivered rows independently with planned counts.",
      "requested_evidence": "Run the real plan assertions under StrictMode with zero, one, two and three delivered rows. A zero-row fell-alone case must pass, while one delivered rider swing declaring a two- or three-swing plan must fail the corresponding both-Pounce case.",
      "title": "PowerShell counts the planned attacks instead of delivered rows for singleton results",
      "trigger": "The mount correctly makes no attack in fell-alone, or a both-Pounce rider delivers just one row whose count is 2 or 3."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "mission"
      ],
      "actual": "The cut branch permits any delivered total from change.seen through planned.count minus one. The meanwhile check only establishes when the intervention was requested. A five-swing plan stopped after two can deliver three or four and still pass. Conversely the common summary check requires a null reason even when Stop ends a drained charge and the product records ended by stop or hold.",
      "basis": {
        "consequence": "The reader can approve attacks made after an effective interruption and reject an appropriate cancellation, obscuring whether the command actually stopped at the required boundary.",
        "evidence": "CavalierPlan.ps1 lines 610\u2013613, 663\u2013667, 693\u2013697 and 713. pounce-open.assert.ps1 lines 16\u201320 only excludes five or more blows. Test-MountedPounceReader.ps1 lines 67\u201371 tests two and five without testing three or four. MountedCombatController.cs lines 2734\u20132744 and 4130\u20134135 call AbandonDrainedCharge, which records the reason at MountedCombatController.ChargeFollowThrough.cs lines 255\u2013260 and 389\u2013399.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The cut-short result and its Stop and target-death cases are new in this candidate.",
        "reference": "exit:1,mission",
        "related_to": []
      },
      "blocking_rationale": "Stopping remaining swings after target loss or interruption is an explicit behavior under test. The current verdict does not discriminate the relevant boundary.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "An effective Stop or death after two delivered swings ends the routine with no further attack. The terminal disposition and product summary must agree with the observed cause.",
      "id": "R1-F4",
      "location": {
        "file": "scripts/runtime/CavalierPlan.ps1",
        "line": 665
      },
      "priority": "P1",
      "requested_correction": "Bind the interruption to the effective Stop or life-state event and the command's terminal record. Reject subsequent swings and replacement attacks. Accept only the corresponding legitimate terminal reasons, including the drained-charge Stop path.",
      "requested_evidence": "Positive production-shaped Stop and death traces after two blows, plus negative mutations with three, four and five delivered blows, an unrelated terminal cause, an ineffective intervention and a replacement command.",
      "title": "The interruption reader accepts extra claws and rejects a legitimate Stop reason",
      "trigger": "The charge is cut after swing two, with the rider already finished and the mount still executing its routine."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "mission"
      ],
      "actual": "Assert-PounceCooling establishes that an earlier Standard would still be owed at the rider's attack start. It never compares recovery with the mount's actual strike start. The generic reader checks the first mount payment and only an upper bound on later Standard debt. A premature drop to zero or an early delayed strike followed by an apparently normal first debit can pass. The skipped-strike check only compares the final value with the initial value.",
      "basis": {
        "consequence": "An early action, refund or incorrectly charged skipped attack can be reported as a legitimate delayed, exactly-once payment.",
        "evidence": "MountedPounceChecks.ps1 lines 25\u201332, CavalierPlan.ps1 lines 643\u2013645, 688\u2013705 and 1665\u20131678. RuntimeAutomationHost.CavalierPlanSteps.cs lines 1763\u20131764 already records the intervention's mountStandard. CavalierPlanTrace.cs lines 677\u2013683 records all three action counters after acts. The current tests mutate the first payment without exercising the later debt trajectory.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The new delayed and full-routine paths depend on the combined payment readers for their acceptance.",
        "reference": "exit:1,mission",
        "related_to": []
      },
      "blocking_rationale": "The checkpoint explicitly requires distinguishing incorrect payment. A positive initial debit and an upper bound on later debt do not establish that the debit remained in force or that the mount was ready when it attacked.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The mount is unavailable at joint impact, legitimately recovers before its delayed native attack starts, pays one Standard at the first swing and retains the expected remaining debt through later swings and termination. A skipped strike changes no entitlement.",
      "id": "R1-F5",
      "location": {
        "file": "scripts/runtime/MountedPounceChecks.ps1",
        "line": 30
      },
      "priority": "P1",
      "requested_correction": "Correlate the prior payment, actual readiness and native strike start using the game clock and observed action state. Check both excessive and insufficient remaining debt through later acts and terminal state, accounting for legitimate clock progression and turn boundaries. Verify skipped strikes against the expected decay of existing debt.",
      "requested_evidence": "Focused regressions rejecting a delayed attack that starts before recovery, a later swing that refunds the first debit, a repeated debit and a skipped strike that consumes action time. Include valid immediate, delayed, turn-based and real-time records.",
      "title": "The payment checks do not establish recovery or preservation of the Standard debit",
      "trigger": "A mount still owes part of its prior Standard when its delayed attack starts, or the first swing pays correctly and a later swing clears the remaining cooldown."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "mission"
      ],
      "actual": "AskAside discards the exact opportunity command once it sees that native accepted or queued it. The reaction assertion searches the whole step for an opportunity with a different order and checks the attack's flags. It does not require that command's delivery between the Pounce swings or bind its roll and bonus sources. The generic bonus check derives the expected bonus from the roll's own charge flag.",
      "basis": {
        "consequence": "A reaction queued until after the Pounce, an unrelated reaction or a wrongly charged reaction roll can satisfy the isolation case without testing the intended overlap.",
        "evidence": "CavalierPlanTrace.cs lines 253\u2013279 permits a queued command and returns only a boolean. RuntimeAutomationHost.CavalierPlanSteps.cs line 1771 records that boolean. pounce-loss.assert.ps1 lines 29\u201332 checks the entire step. CavalierPlan.ps1 lines 581\u2013589 derives owed from roll.charge, while lines 706\u2013710 bind only the non-opportunity mount blows.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The opportunity intervention and its acceptance checks are new in this round.",
        "reference": "exit:1,mission",
        "related_to": []
      },
      "blocking_rationale": "The experiment must distinguish a transferred charge bonus during delivery. Requesting an opportunity in that window does not establish that its roll occurred there.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The exact requested native reaction is delivered during the mount's ongoing Pounce, has its own command and roll, receives no charge bonus and leaves the original routine and payment intact.",
      "id": "R1-F6",
      "location": {
        "file": "scripts/runtime/cavalier-plans/pounce-loss.assert.ps1",
        "line": 31
      },
      "priority": "P1",
      "requested_correction": "Retain the requested reaction command identity. Bind the delivered attack and roll to it, require delivery inside the intended swing interval and explicitly exclude the charge flag and attributed bonus on that roll.",
      "requested_evidence": "An interleaved reaction passing the complete assertion, plus refusals for a reaction after the final claw, a different command, a mismatched roll and a reaction roll carrying the mount's charge bonus.",
      "title": "The reaction case proves a request during Pounce but not an isolated delivery",
      "trigger": "Native queues the requested opportunity after swing two and executes it only after the Pounce ends, or another reaction occurs during the same step."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "mission"
      ],
      "actual": "The existing real-time Smilodon plan observes the seat and removes the hostile immediately after the charge. The revised assertion counts attacks within charge and checks survival there. Neither the observation nor the assertion establishes that the mount recovered while the same enemy remained available. The common charge runner can also cancel a residual manual target before the observation.",
      "basis": {
        "consequence": "A second routine that begins when Standard becomes available can remain completely outside the experiment, even though the first five swings pass.",
        "evidence": "bearboar-smilodon-charge.json lines 35\u201338, Assert-BarebackArms.ps1 lines 163\u2013181, BarebackSeatChecks.ps1 lines 189\u2013191 and RuntimeAutomationHost.CavalierPlanSteps.cs lines 1097\u20131104 and 1913. The seat checks measure frames and rendering, without a recovery deadline or ready-state assertion.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The mission assigns a new no-repeat obligation to this existing first-batch plan.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The first-batch Smilodon case is expressly required to demonstrate no second routine after recovery. Its current observation window can end before that behavior becomes possible.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The completed mounted Smilodon charge remains under observation through actual Standard recovery with a surviving, available target and no new player order. No second charge-owned routine begins.",
      "id": "R1-F7",
      "location": {
        "file": "scripts/runtime/cavalier-plans/bearboar-smilodon-charge.json",
        "line": 36
      },
      "priority": "P2",
      "requested_correction": "Provide a guarded recovery observation for the completed real-time Smilodon charge. Establish elapsed game time and actual readiness, account for any fixture-issued cancellation, and reject a second routine or payment before target removal.",
      "requested_evidence": "A reader regression accepting a quiet interval through verified recovery and rejecting an interval ending early or containing a second attack command or routine after recovery.",
      "title": "The real-time Smilodon control ends before it proves no repeat after recovery",
      "trigger": "A completed Pounce leaves a retained attack that starts again when the mount's six-second Standard recovers."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "mission"
      ],
      "actual": "The generic Pounce reader always equates the delivered weapon multiset with the equipment list captured at order time. The trace exposes the native plan length on act rows but does not record the initial and rebuilt weapon plans. For the base-game Elk, the control checks that it bears Gore and two Hooves and delivers one listed weapon, without requiring that delivered weapon to be Gore.",
      "basis": {
        "consequence": "The reader rejects a legitimate repeated weapon granted by an additional-attack effect and cannot compare the native replan's weapon sequence with delivery. An incorrect single hoof can pass the required Elk gore control.",
        "evidence": "RuntimeAutomationHost.BarebackPlan.cs lines 465\u2013467 enumerates equipped limbs. RuntimeAutomationHost.CavalierPlanSteps.cs lines 1788\u20131790 records them before the order. CavalierPlanTrace.cs lines 1070\u20131073 records flags and length at act. CavalierPlan.ps1 lines 663\u2013674 compares against equipment. Assert-BarebackArms.ps1 lines 67\u201374 and 169\u2013175 checks membership and count for Elk.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The starting draft added the generic equipment comparison, and the new trace and assertions retain it.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly requires the native routine as the reference for effects that add attacks and independent fixed checks for the unbuffed controls.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The experiment can compare the admitted primary plan, the final native plan and delivered rules, including legal repeated weapons. The unbuffed Smilodon, Leopard and Elk controls independently establish the specified weapon routines.",
      "id": "R1-F8",
      "location": {
        "file": "scripts/runtime/CavalierPlan.ps1",
        "line": 669
      },
      "priority": "P2",
      "requested_correction": "Capture enough of the native plan before and after the replan to identify the weapons and their multiplicities. Compare delivery with that plan or its valid interrupted prefix. Keep species-specific fixed expectations in the unbuffed fixtures and require the Elk's actual single gore.",
      "requested_evidence": "Reader cases for a legitimate additional attack from the native plan, a duplicated or substituted weapon absent from that plan, a truncated r

---

<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r01-review part=2/2 sha256=f34ced784b33352092df2cfbdf7eeac295734b7b2537bba17103a667814aa200 -->
_Part 2 of 2._

outine and an Elk that delivers a hoof instead of its gore.",
      "title": "Equipment is still treated as the complete native attack plan",
      "trigger": "An eligible mount has an effect that grants an additional attack with an equipped weapon, or the non-Pounce Elk delivers the wrong one of its three weapons."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "mission"
      ],
      "actual": "chosen-pounce sets initiative modifiers but checks only that the attacks occur on the rider's turn. The turn-based plans compare attack rounds without inspecting intervening independent turns. PlanNextTurn can end a controllable turn while seeking the next rider turn. The opening case checks initiative when movement first begins, without establishing that the mount was still waiting when its strike started.",
      "basis": {
        "consequence": "A reversed first initiative, a duplicate mount turn consumed by the fixture or an opener that never exercised the pre-initiative strike can all be reported as the intended timing controls.",
        "evidence": "chosen-pounce.assert.ps1 lines 17\u201321 and 30\u201333, pounce-turns.assert.ps1 lines 12\u201326 and pounce-open.assert.ps1 lines 4\u20136. RuntimeAutomationHost.CavalierPlanSteps.cs lines 1582\u20131584 samples initiative at first movement and lines 2032\u20132053 records turns advanced by the fixture. CavalierPlanTrace.cs lines 691\u2013706 and 843 already provides native turn and waiting observations. CavalierPlan.ps1 line 1155 distinguishes genuine turn starts from paired preparation.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "These initiative and opening controls are new mission cases under first review.",
        "reference": "mission,exit:1",
        "related_to": []
      },
      "blocking_rationale": "The mission requires both initiative arrangements, an actual opening strike and no stolen or duplicate turn. The current predicates can pass without establishing those conditions.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The first case verifies the rider actually won initiative. Both turn-based cases establish one paired activation per expected round. The opening test establishes the mount's initiative state at the strike and the end of any exemption before spending.",
      "id": "R1-F9",
      "location": {
        "file": "scripts/runtime/cavalier-plans/chosen-pounce.assert.ps1",
        "line": 17
      },
      "priority": "P2",
      "requested_correction": "Use the recorded initiative results, actual turn starts and fixture-ended turns to judge the turn sequence. Capture or correlate the opening mount strike's initiative state at admission and its normal payment state at delivery.",
      "requested_evidence": "Positive records for both initiative arrangements and the opening strike, with negative cases for reversed initiative, an extra mount turn, a missing rider activation and an opening attack that began only after initiative was available.",
      "title": "The timing controls do not establish the claimed activation and opening conditions",
      "trigger": "The mount receives its own intervening turn, or combat initiative completes between the first movement sample and the mount's attack."
    },
    {
      "acceptance_ids": [
        "exit:2",
        "mission"
      ],
      "actual": "The confirmed focused receipt ran Test-CompanionAttackReader.ps1 alongside the standard Candidate stages. The developer reports additional Pounce, charge, opening, rider and plan checks separately, but their execution records are unavailable. Test-CavalierPlan.ps1 is explicitly unfinished.",
      "basis": {
        "consequence": "The build gate is green while validation of the modified plan engine and the rest of the mission's focused selection remains unconfirmed. The unexercised plan-specific assertions contain material failures identified in this review.",
        "evidence": "The controller receipt and log for gate-focused-fe46ee853a92-d43d449b6c4-a3545e14304 identify the actual nine stages. developer-tool-transcript.md says the foreground log was withheld. developer-report.json lines 48\u201368 lists the additional claims and unfinished Cavalier plan suite. The mission's section 4 requires planning and confirming the affected focused selection.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "This is the initial assessment of the available pre-launch validation evidence.",
        "reference": "mission,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The required focused gate itself passed. The additional pre-launch checks expressly selected by the mission still need verifiable coverage before the experiment is suitable for launch.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The actual focused selection and outcomes for the affected domain, companion and charge readers, opening callbacks, rider full-attack policy, paired activation and Cavalier plan checks are identifiable and bound to the reviewed inputs.",
      "id": "R1-F10",
      "location": {
        "file": "scripts/Test-CavalierPlan.ps1",
        "line": 3
      },
      "priority": "P2",
      "requested_correction": "Supply the focused selection and execution records for the missing checks, including the applicable Cavalier plan validation and repaired reader regressions. Reuse verified unchanged artifacts where permitted and keep the work within the assigned validation limits.",
      "requested_evidence": "A candidate-bound selection record and actual pass/fail output for the relevant checks, with any incomplete or failed shard explicitly identified. Existing verifiable records are sufficient where input identity is established.",
      "title": "The remaining required focused validation is not confirmed",
      "trigger": "The candidate proceeds to native testing on the strength of the nine-stage receipt and the developer's unverified additional test summaries."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmc-codex-mounted-charge-pounce-20261230101048-6c18-r01-15f14a",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The draft routes immediate and delayed mount strikes through a live Pounce decision at native attack start, scopes the planning and delivery flags, suppresses continuation onto another enemy and delays Mighty Charge push until the joint routine ends. It adds five guarded plans and associated readers. The production build and confirmed offline gate passed. Native behavior remains a hypothesis.",
    "pending_later_phase_work": [
      "After correcting the blocking issues and completing pre-launch review, qualify the guarded launcher and fresh run identity, then begin with chosen-pounce under the existing executor and budget rules.",
      "Collect the first-batch and follow-up native traces, command and payment ledgers, target-loss and bonus-isolation evidence, and exact restoration dispositions on the machine actually used.",
      "Preserve failed attempts and reader verdicts, update the draft and support documentation with measured results, and obtain the final independent review."
    ],
    "remaining_owner_review": [
      "Howie retains player-facing acceptance, review of the final evidence and the merge decision."
    ],
    "scope_reviewed": "Reviewed the complete merge-base-to-candidate draft and subsequent edits. The principal risks examined were a valid carry or Stop being rejected, a truncated routine or incorrect debit passing, and a reaction occurring outside the claimed overlap. Adjacent paths included joint admission, delayed dispatch, native attack replanning, paired movement and activation, rider full attacks, opening cooldown handling, rule and roll attribution, AC and CMD, target handoff and routine continuation, cancellation, charge draining, Mighty Charge resolution, fixture custody, plan selection and guarded restoration.",
    "unresolved_questions": [
      "Whether Kingmaker rebuilds and delivers the complete mounted routine on both paths, including the actual timing of the delayed and interrupted fixtures, remains for native verification."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
