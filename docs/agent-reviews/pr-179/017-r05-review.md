<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r05-review part=1/1 sha256=efb48a4c883031ffa1af1d8ebf3e65e120b7fb18d43f4c046d4dc8a56d6dd4b5 -->
### Codex GPT-6.3 Astra — review — round 5 — candidate `afdaaf0684`

**Decision:** `changes_required` — The native evidence establishes the main player outcome in both combat modes, the required first-batch controls and delayed delivery. The failed target-loss run also contains a credible interrupted Pounce. Four issues remain in the regression harness, evidence reader and target-loss fixture.

Continuation for Claude
Repair the existing attack-path harness so it compiles the changed production methods together. Correct skipped-strike accounting for initiative pauses, require attack-start plans from current writers, and distinguish a genuinely available carried attack from a cooling mount's lawful skip. Exercise those corrections with focused positive and negative cases, including the recorded failure conditions. Preserve the original native verdicts and rejudge unchanged evidence where applicable. The existing Smilodon results remain useful. Keep unplayed cases explicitly outstanding and respect the existing allowance, attempt limits and review requirements. This review authorizes no additional launches, budget extension, release or merge.

#### Findings

**R5-F1** · P2 · defect · blocks readiness — The production attack-path harness no longer compiles
- Location: `scripts/Test-MountedAlpha2AttackPathHarness.ps1:127`; acceptance: mission, exit:2
- Basis: `regression` — file:src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs; origin: first_review (The initial final review found an unchanged source-extraction caller broken by the feature diff.)
- Consequence: The existing production-path regression suite cannot compile, removing coverage for ordinary attack admission, charge handover, continuation, interruption and deferred pushes. Both existing MMR focused wrappers call this harness.
- Evidence: MountedPairAttackCommand.cs lines 1449, 1855 and 2972 introduce the references. The declarations are at lines 2984–3029. Test-MountedAlpha2AttackPathHarness.ps1 lines 112–132 extract individual members and lines 286–296 build the generated source without those declarations. The candidate's focused selection runs Test-MountedPounceStart.ps1 separately and omits this harness.
- Trigger: Run Test-MountedAlpha2AttackPathHarness.ps1 directly or through Test-MmrAttackOrdersFocused.ps1 or Test-MmrTbApproachFocused.ps1.
- Expected: The existing attack-path harness should compile the production command members and their new dependencies while preserving its existing behavioral cases.
- Actual: The generator extracts StartChildAttack, OnAction and TryContinueRoutineOnNextTarget. Those members now reference StartNativeAttack and mountPounce. Neither the extracted members nor AttackPathHarnessTemplate.cs supply their declarations. The compiler receives the generated facade, Domain sources and persistence inputs, so the new references are unresolved.
- Why it blocks / does not: A directly affected repository regression harness becomes uncompilable. The passing stand-alone planner test does not exercise the integration paths lost here.
- Requested correction: Update the production-source extraction and facade to include the actual planning method, required state and native surface. Preserve the existing ordinary attack, charge handover, continuation and push checks.
- Requested evidence: A focused execution of Test-MountedAlpha2AttackPathHarness.ps1 on the repaired candidate showing successful compilation, nonzero behavioral checks and zero failures. Include representative joint, delayed and ordinary attack controls.

**R5-F2** · P2 · defect · blocks readiness — Skipped-strike accounting ignores time spent waiting for initiative
- Location: `scripts/runtime/CavalierPlan.ps1:650`; acceptance: mission, exit:2
- Basis: `requirement` — mission,exit:2; origin: first_review (The first final review can evaluate the skipped-payment rule against actual native initiative timing. The earlier synthetic cases did not reproduce this clock transition.); continues R1-F5
- Consequence: A genuine skipped strike is rejected, while an inappropriate reduction of the outstanding debt toward 0.469 seconds could satisfy this check. This prevents reliable verification that target loss neither spends nor refunds a Standard.
- Evidence: DATA cav08-plan-pounce-loss-01, fell-alone before/after rows, attack event 253 and meanwhile event 254. CavalierPlan.ps1 lines 648–651 omit initiative waiting, which the adjacent strike-debt logic accounts for. The recorded rejudgment stopped the generic orders loop at the earlier fell-first failure, leaving this defect hidden.
- Trigger: The charged enemy dies before the mount attacks, with no eligible replacement, while a previously paid Standard was frozen during part of the step awaiting initiative.
- Expected: Existing debt should decay only while the native action clock advances. The skipped-strike check should accept the observed unchanged entitlement and reject both refunds and additional debits.
- Actual: The fallen-target branch subtracts the entire elapsed game time from the mount's initial Standard debt. In the retained fell-alone step, the mount began waiting for initiative with 5.598 seconds owed at 43230.417. At the rider's hit it owed 3.473 seconds at 43235.016. It ended with 2.942 seconds at 43235.546 and made no attack. The reader expects 0.469 seconds, outside its 0.3-second tolerance.
- Why it blocks / does not: The mission expressly requires preservation of the action budget on a skipped strike. The supplied native record demonstrates that this reader gives the wrong answer for that required behavior.
- Requested correction: Account for initiative-paused time in the skipped-strike branch. Use the available waiting state and intermediate debt observation to constrain the expected remaining debt. Add an isolated regression for the recorded transition so an earlier failing order cannot mask it.
- Requested evidence: Show the retained fell-alone values passing the corrected isolated check, with otherwise equivalent premature-refund and additional-payment records rejected. Retain a continuously running cooldown control and the complete loss run's original failed verdict.

**R5-F3** · P2 · defect · blocks readiness — Missing all native plan rows disables current charge evidence checks
- Location: `scripts/runtime/CavalierPlan.ps1:668`; acceptance: mission, exit:2
- Basis: `protected_guarantee` — guarantee:false_readiness; origin: first_review (The first final review traced the fallback through the actual real-time companion acceptance path, which lacks the explicit Get-PouncePlan requirement used by the new chosen and delayed plans.); continues R1-F8
- Consequence: A current trace missing the observation that proves live eligibility, exact slot ownership and native replanning can pass. The same fallback also bypasses the stronger initial and terminal debt checks, allowing incomplete payment evidence to look conclusive.
- Evidence: CavalierPlan.ps1 lines 617–619, 662–675 and 718–721, Assert-BarebackArms.ps1 lines 164–185 and Test-MountedPounceReader.ps1 line 112. The regression removes one plan among several, leaving the all-missing branch untested. The three submitted DATA companion records contain their expected plans and are unaffected by this finding.
- Trigger: A current charge trace loses or fails to emit every mount act's plan object while retaining the attack rules, order-time feature and equipment list.
- Expected: Current writers must provide a complete attack-start plan and command/debt evidence for charged mount attacks. Historical compatibility should be selected by an established writer identity or equivalent explicit contract.
- Actual: Get-KmcPlanStrikePlan returns null when every act lacks a plan. For an unchanged feature, Assert-KmcPlanFollowThrough then uses order-time Pounce and the equipment list, and skips the product-command comparison and Assert-KmcPlanStrikeDebt. The real-time bearboar assertions check species and weapon counts without requiring the native plan independently. A missing sole plan on the Elk therefore takes the legacy branch just as a missing entire plan series on either cat does.
- Why it blocks / does not: The current acceptance reader can certify a charge without the required attack-start evidence. This is a concrete fail-open path in the checks used for the required companion controls.
- Requested correction: Require the native plan from current writers even when there is no meanwhile change. Restrict equipment-based compatibility to identified older records and keep the command and payment checks mandatory wherever those observations are expected.
- Requested evidence: Add negative reader cases removing every plan from an otherwise valid current Smilodon record and the sole plan from a current Elk record. Demonstrate refusal of missing or mismatched summary command and insufficient remaining debt, acceptance of the complete retained records, and preservation of intended historical compatibility.

**R5-F4** · P2 · required_gap · blocks readiness — The positive target-loss fixture does not establish attack availability at handover
- Location: `scripts/runtime/cavalier-plans/pounce-cases.json:45`; acceptance: mission, exit:2
- Basis: `requirement` — mission; origin: first_review (The first final review compared the failed live attempt and replacement fixture with the production handover check. The measured cooldown reveals a second independent fixture condition beyond the previously corrected reach measurement.)
- Consequence: Even with the second foe placed correctly, the case can exercise a lawful refusal because the mount has no Standard. That would be reported as a missing bite and leave the actual carried-order behavior unresolved. The same failed run's mid-Pounce alternate was 2.465 m away against 2.370 m ordinary reach, so it cannot independently establish the no-transfer behavior with an eligible alternative.
- Evidence: pounce-cases.json lines 34–45 and pounce-cases.assert.ps1 lines 18–20. PlanReady checks the rider's cooldown. MountedCombatController.ChargeFollowThrough.cs lines 345–350 attempts fallen-target carry immediately, and MountedCombatController.cs lines 4808–4817 requires mount.HasStandardAction() for real-time partner admission. The DATA pounce-loss-01 UMM log records the missing Standard at joint admission and 2.985 seconds still owed at order 2 settlement. The second attempt refused the charge before this case ran.
- Trigger: The rider becomes ready for the next charge while the mount's earlier Standard has been paused by initiative, and the rider kills the charged enemy before the mount attacks.
- Expected: A positive carry case must establish that an unspent mount attack is legally available at handover and that the replacement is within ordinary reach. A cooling mount must have a separate lawful-skip control. After a Pounce swing, an eligible alternate must receive no remaining attacks.
- Actual: The combined fixture deliberately keeps the mount last in initiative and follows the first charge with fell-first as soon as the rider can charge. Its assertion requires an ordinary bite and verifies that the mount was cooling when the rider's strike began. It never establishes readiness at the fallen-target handover. In the first loss run the mount still owed 3.483 seconds at the kill and 2.985 seconds when the controller settled the order. The revised plan changes placement but retains the same readiness assumption.
- Why it blocks / does not: The declared positive fallback case lacks a discriminating eligibility precondition for a retarget path explicitly called out by the mission. The interruption itself is credited. This finding concerns the fixture's ability to test the intended branch, independent of the number of outstanding native follow-ups.
- Requested correction: Separate the positive carry setup from the cooling-mount control. Arrange and verify legitimate availability at handover without altering native entitlement, and keep the alternate within measured ordinary reach. Exercise the real carry and continuation paths with an eligible alternate in the focused behavioral harness. Preserve the precise guarded native case and its outstanding status if the existing allowance prevents execution.
- Requested evidence: Show a ready partner carrying one ordinary paid bite, a cooling partner skipping without an extra debit, and a started Pounce ending without transfer to an otherwise eligible alternate. Identify which observations are offline and which are native. Preserve both failed DATA attempts and observe all existing launch limits.

#### Evidence assessment

- **Inspected:** All 33 changed files in the feature diff, the handoff-to-candidate changes, target-main differences, mission, repository instructions, validation policy, developer report, controller records and prior findings ledger.; Raw command, attack, roll, feature, action, initiative, turn, movement, intervention and terminal events for the first batch, delayed Elk and both target-loss attempts. Also inspected the recorded reader rejudgment and sanitized PR summary.; The focused selection, companion and Pounce readers, plan declarations and assertions, existing attack-path harness generator and facade, and installed-contract checks.
- **Executed verification:** Confirmed the controller's focused Candidate receipt at afdaaf0684038cc5d35309b412ed043ebf62d9bf and its recorded log hash. Candidate passed 9/9 in 368.7 seconds, including the twelve focused checks, the 78-check extracted planner test, the 158-check Pounce reader test and 853 installed Kingmaker assembly checks.; Verified the separate six-part Cavalier plan records at the candidate, including shard identities, unchanged DLL and execution coverage. The union reports 1,341 keyed checks executed once, 6,030 distinct checks and zero failures in 932 seconds.; Inspected eight actual DATA game records, corresponding runtime results, requests and session logs. All used Kingmaker 2.1.7b, UMM 0.33.0.0 and DLL SHA-256 d4816f064385ac16a9093ba13e49e9b8e8ddd47f6b46be4101b8f0d0c91003d4, MVID 0bde5ced-712f-41dd-aecc-cf6438c4fdfe. The plans and manifests matched their respective tested commits. No test was run on OLD LAPTOP.; Confirmed the first five DATA runs at 02760bd2, the delayed and first loss runs at 691b0f07, and the second loss run at 0e7b0329. Product and diagnostic sources have not changed since the first tested build. The first four runs used the isolated base-game fixture and the remaining four used the live-clone fixture with sixteen additional mods.; Verified six passing current-reader results on retained records, including the original reader failures and subsequent corrections for real-time Smilodon and Elk. The first loss run remains failed and the second is incomplete. The combined pounce-cases plan was refused before launch.; Checked transaction and restoration records for all eight DATA attempts, including failed attempts. The recorded Mods and save digests matched before and after restoration, protected baseline and Working fixture checks passed, profile/cache restoration settled successfully and no restoration errors were recorded.
- **Source inspection only:** The command-local full-attack switch, exact Standard-slot check, restoration in finally, target-continuation guards, carried-order admission, rule and roll identity checks, and deferred Mighty Charge settlement were inspected in source. Native observations support the exercised paths only.; The existing attack-path harness's missing method and field were established by inspecting its source extraction and compilation inputs. I did not execute that harness.; The skipped-strike calculation was independently evaluated against the recorded DATA values. The missing-plan fallback and the revised combined fixture were evaluated through source and trace inspection, without executing modified records.
- **Required gaps:** Restore the existing production-path harness's ability to compile the changed command.; Correct the skipped-strike reader using the observed initiative clock and verify it independently of earlier failing steps.; Prevent current-writer charge records from silently falling back to equipment-only validation when all attack-start plans are missing.; Make the positive target-loss fixture distinguish an available carried strike from a cooling mount's lawful skip.
- **Limitations:** This was a read-only review. I did not compile, run PowerShell tests, launch Kingmaker or access the live PR. Executed results above come from inspected receipts and retained records. The foreground developer transcript was withheld.; The interrupted three-swing record establishes termination after death. Its second enemy was outside ordinary reach. Neither loss attempt establishes the positive carried-bite case or interruption with another eligible target in reach.; The combined plan was not played. Mount-first Pounce, simultaneous rider and mount Pounce, opening Pounce, Stop, stagger, an intervening opportunity or redirect, a subsequent ordinary mounted attack after movement and Mighty Charge with Pounce remain without demonstrated native results here. I also found no same-build execution of bearboar-smilodon-strikes or charge-joint.; The focused gate records 5.83 minutes remaining of the existing 90-minute allowance. No additional native capacity is assumed.

#### Summary

- **Delivered behavior:** On DATA, the level 7 rider's chosen Smilodon travelled 6.654 m in turn-based combat. Ability 20 paid 6 Standard and 3 Move, sword command 22 added no cost, and mount command 23 paid one Standard from 0 to 6. The sequence was bite hit, sword hit, claw hit, claw hit, claw miss, claw hit. The target survived and the next activation worked. In real time, mount command 18 delivered bite hit and four claws with hit, miss, miss, hit, alongside one rider sword hit. Its Standard declined from 5.611 seconds to zero with no repeat during the subsequent observation. Each recorded mount swing received one charge +2. The Leopard delivered three swings, the non-Pouncing Elk one gore, and the rider-only Horse control retained independent attacks. Delayed Elk delivery responded to Pounce gained or lost during the wait. The interrupted Smilodon stopped after three of five swings on target death.
- **Scope reviewed:** Complete PR from b7e70526 through afdaaf06, changes since a518b139, focused validation, native evidence and restoration. Adjacent paths included joint admission, late follow-through, ordinary and carried attacks, native target validation, both continuation mechanisms, rider full-attack restrictions, nested and opportunity rule attribution, paired activation, Mighty Charge settlement, cancellation, command cleanup, the existing attack-path harness and companion/evidence readers.
- **Pending later-phase work:** none
- **Unresolved questions:** The two failed target-loss attempts leave an ordinary carried bite and mid-Pounce interruption with a reachable alternative unobserved in game.; The other combined-plan follow-ups and same-build unmounted comparison remain unplayed. No native pass is assigned to them.
- **Remaining owner review:** Howie's assessment of the mounted attack presentation and play experience.; Howie's decision on the remaining unplayed follow-up risks and any future testing allocation.; Final draft acceptance and the merge decision remain with Howie.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c8bd-c102-7ff1-a9bb-c23a05f595b9`, duration 918.9s, response sha256 `c24d4fbc89353b0985ebbda9e4c49ec919fbb3c9cf6fb5e0f5f1bff5c4581bb5`, request `kmc-codex-mounted-charge-pounce-20261230101048-6c18-r05-1ea24c`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "afdaaf0684038cc5d35309b412ed043ebf62d9bf",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The native evidence establishes the main player outcome in both combat modes, the required first-batch controls and delayed delivery. The failed target-loss run also contains a credible interrupted Pounce. Four issues remain in the regression harness, evidence reader and target-loss fixture.\n\nContinuation for Claude\nRepair the existing attack-path harness so it compiles the changed production methods together. Correct skipped-strike accounting for initiative pauses, require attack-start plans from current writers, and distinguish a genuinely available carried attack from a cooling mount's lawful skip. Exercise those corrections with focused positive and negative cases, including the recorded failure conditions. Preserve the original native verdicts and rejudge unchanged evidence where applicable. The existing Smilodon results remain useful. Keep unplayed cases explicitly outstanding and respect the existing allowance, attempt limits and review requirements. This review authorizes no additional launches, budget extension, release or merge.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller's focused Candidate receipt at afdaaf0684038cc5d35309b412ed043ebf62d9bf and its recorded log hash. Candidate passed 9/9 in 368.7 seconds, including the twelve focused checks, the 78-check extracted planner test, the 158-check Pounce reader test and 853 installed Kingmaker assembly checks.",
      "Verified the separate six-part Cavalier plan records at the candidate, including shard identities, unchanged DLL and execution coverage. The union reports 1,341 keyed checks executed once, 6,030 distinct checks and zero failures in 932 seconds.",
      "Inspected eight actual DATA game records, corresponding runtime results, requests and session logs. All used Kingmaker 2.1.7b, UMM 0.33.0.0 and DLL SHA-256 d4816f064385ac16a9093ba13e49e9b8e8ddd47f6b46be4101b8f0d0c91003d4, MVID 0bde5ced-712f-41dd-aecc-cf6438c4fdfe. The plans and manifests matched their respective tested commits. No test was run on OLD LAPTOP.",
      "Confirmed the first five DATA runs at 02760bd2, the delayed and first loss runs at 691b0f07, and the second loss run at 0e7b0329. Product and diagnostic sources have not changed since the first tested build. The first four runs used the isolated base-game fixture and the remaining four used the live-clone fixture with sixteen additional mods.",
      "Verified six passing current-reader results on retained records, including the original reader failures and subsequent corrections for real-time Smilodon and Elk. The first loss run remains failed and the second is incomplete. The combined pounce-cases plan was refused before launch.",
      "Checked transaction and restoration records for all eight DATA attempts, including failed attempts. The recorded Mods and save digests matched before and after restoration, protected baseline and Working fixture checks passed, profile/cache restoration settled successfully and no restoration errors were recorded."
    ],
    "inspected": [
      "All 33 changed files in the feature diff, the handoff-to-candidate changes, target-main differences, mission, repository instructions, validation policy, developer report, controller records and prior findings ledger.",
      "Raw command, attack, roll, feature, action, initiative, turn, movement, intervention and terminal events for the first batch, delayed Elk and both target-loss attempts. Also inspected the recorded reader rejudgment and sanitized PR summary.",
      "The focused selection, companion and Pounce readers, plan declarations and assertions, existing attack-path harness generator and facade, and installed-contract checks."
    ],
    "limitations": [
      "This was a read-only review. I did not compile, run PowerShell tests, launch Kingmaker or access the live PR. Executed results above come from inspected receipts and retained records. The foreground developer transcript was withheld.",
      "The interrupted three-swing record establishes termination after death. Its second enemy was outside ordinary reach. Neither loss attempt establishes the positive carried-bite case or interruption with another eligible target in reach.",
      "The combined plan was not played. Mount-first Pounce, simultaneous rider and mount Pounce, opening Pounce, Stop, stagger, an intervening opportunity or redirect, a subsequent ordinary mounted attack after movement and Mighty Charge with Pounce remain without demonstrated native results here. I also found no same-build execution of bearboar-smilodon-strikes or charge-joint.",
      "The focused gate records 5.83 minutes remaining of the existing 90-minute allowance. No additional native capacity is assumed."
    ],
    "required_gaps": [
      "Restore the existing production-path harness's ability to compile the changed command.",
      "Correct the skipped-strike reader using the observed initiative clock and verify it independently of earlier failing steps.",
      "Prevent current-writer charge records from silently falling back to equipment-only validation when all attack-start plans are missing.",
      "Make the positive target-loss fixture distinguish an available carried strike from a cooling mount's lawful skip."
    ],
    "source_inspection_only": [
      "The command-local full-attack switch, exact Standard-slot check, restoration in finally, target-continuation guards, carried-order admission, rule and roll identity checks, and deferred Mighty Charge settlement were inspected in source. Native observations support the exercised paths only.",
      "The existing attack-path harness's missing method and field were established by inspecting its source extraction and compilation inputs. I did not execute that harness.",
      "The skipped-strike calculation was independently evaluated against the recorded DATA values. The missing-plan fallback and the revised combined fixture were evaluated through source and trace inspection, without executing modified records."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "mission",
        "exit:2"
      ],
      "actual": "The generator extracts StartChildAttack, OnAction and TryContinueRoutineOnNextTarget. Those members now reference StartNativeAttack and mountPounce. Neither the extracted members nor AttackPathHarnessTemplate.cs supply their declarations. The compiler receives the generated facade, Domain sources and persistence inputs, so the new references are unresolved.",
      "basis": {
        "consequence": "The existing production-path regression suite cannot compile, removing coverage for ordinary attack admission, charge handover, continuation, interruption and deferred pushes. Both existing MMR focused wrappers call this harness.",
        "evidence": "MountedPairAttackCommand.cs lines 1449, 1855 and 2972 introduce the references. The declarations are at lines 2984\u20133029. Test-MountedAlpha2AttackPathHarness.ps1 lines 112\u2013132 extract individual members and lines 286\u2013296 build the generated source without those declarations. The candidate's focused selection runs Test-MountedPounceStart.ps1 separately and omits this harness.",
        "kind": "regression",
        "origin": "first_review",
        "origin_rationale": "The initial final review found an unchanged source-extraction caller broken by the feature diff.",
        "reference": "file:src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs",
        "related_to": []
      },
      "blocking_rationale": "A directly affected repository regression harness becomes uncompilable. The passing stand-alone planner test does not exercise the integration paths lost here.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The existing attack-path harness should compile the production command members and their new dependencies while preserving its existing behavioral cases.",
      "id": "R5-F1",
      "location": {
        "file": "scripts/Test-MountedAlpha2AttackPathHarness.ps1",
        "line": 127
      },
      "priority": "P2",
      "requested_correction": "Update the production-source extraction and facade to include the actual planning method, required state and native surface. Preserve the existing ordinary attack, charge handover, continuation and push checks.",
      "requested_evidence": "A focused execution of Test-MountedAlpha2AttackPathHarness.ps1 on the repaired candidate showing successful compilation, nonzero behavioral checks and zero failures. Include representative joint, delayed and ordinary attack controls.",
      "title": "The production attack-path harness no longer compiles",
      "trigger": "Run Test-MountedAlpha2AttackPathHarness.ps1 directly or through Test-MmrAttackOrdersFocused.ps1 or Test-MmrTbApproachFocused.ps1."
    },
    {
      "acceptance_ids": [
        "mission",
        "exit:2"
      ],
      "actual": "The fallen-target branch subtracts the entire elapsed game time from the mount's initial Standard debt. In the retained fell-alone step, the mount began waiting for initiative with 5.598 seconds owed at 43230.417. At the rider's hit it owed 3.473 seconds at 43235.016. It ended with 2.942 seconds at 43235.546 and made no attack. The reader expects 0.469 seconds, outside its 0.3-second tolerance.",
      "basis": {
        "consequence": "A genuine skipped strike is rejected, while an inappropriate reduction of the outstanding debt toward 0.469 seconds could satisfy this check. This prevents reliable verification that target loss neither spends nor refunds a Standard.",
        "evidence": "DATA cav08-plan-pounce-loss-01, fell-alone before/after rows, attack event 253 and meanwhile event 254. CavalierPlan.ps1 lines 648\u2013651 omit initiative waiting, which the adjacent strike-debt logic accounts for. The recorded rejudgment stopped the generic orders loop at the earlier fell-first failure, leaving this defect hidden.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first final review can evaluate the skipped-payment rule against actual native initiative timing. The earlier synthetic cases did not reproduce this clock transition.",
        "reference": "mission,exit:2",
        "related_to": [
          "R1-F5"
        ]
      },
      "blocking_rationale": "The mission expressly requires preservation of the action budget on a skipped strike. The supplied native record demonstrates that this reader gives the wrong answer for that required behavior.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Existing debt should decay only while the native action clock advances. The skipped-strike check should accept the observed unchanged entitlement and reject both refunds and additional debits.",
      "id": "R5-F2",
      "location": {
        "file": "scripts/runtime/CavalierPlan.ps1",
        "line": 650
      },
      "priority": "P2",
      "requested_correction": "Account for initiative-paused time in the skipped-strike branch. Use the available waiting state and intermediate debt observation to constrain the expected remaining debt. Add an isolated regression for the recorded transition so an earlier failing order cannot mask it.",
      "requested_evidence": "Show the retained fell-alone values passing the corrected isolated check, with otherwise equivalent premature-refund and additional-payment records rejected. Retain a continuously running cooldown control and the complete loss run's original failed verdict.",
      "title": "Skipped-strike accounting ignores time spent waiting for initiative",
      "trigger": "The charged enemy dies before the mount attacks, with no eligible replacement, while a previously paid Standard was frozen during part of the step awaiting initiative."
    },
    {
      "acceptance_ids": [
        "mission",
        "exit:2"
      ],
      "actual": "Get-KmcPlanStrikePlan returns null when every act lacks a plan. For an unchanged feature, Assert-KmcPlanFollowThrough then uses order-time Pounce and the equipment list, and skips the product-command comparison and Assert-KmcPlanStrikeDebt. The real-time bearboar assertions check species and weapon counts without requiring the native plan independently. A missing sole plan on the Elk therefore takes the legacy branch just as a missing entire plan series on either cat does.",
      "basis": {
        "consequence": "A current trace missing the observation that proves live eligibility, exact slot ownership and native replanning can pass. The same fallback also bypasses the stronger initial and terminal debt checks, allowing incomplete payment evidence to look conclusive.",
        "evidence": "CavalierPlan.ps1 lines 617\u2013619, 662\u2013675 and 718\u2013721, Assert-BarebackArms.ps1 lines 164\u2013185 and Test-MountedPounceReader.ps1 line 112. The regression removes one plan among several, leaving the all-missing branch untested. The three submitted DATA companion records contain their expected plans and are unaffected by this finding.",
        "kind": "protected_guarantee",
        "origin": "first_review",
        "origin_rationale": "The first final review traced the fallback through the actual real-time companion acceptance path, which lacks the explicit Get-PouncePlan requirement used by the new chosen and delayed plans.",
        "reference": "guarantee:false_readiness",
        "related_to": [
          "R1-F8"
        ]
      },
      "blocking_rationale": "The current acceptance reader can certify a charge without the required attack-start evidence. This is a concrete fail-open path in the checks used for the required companion controls.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "Current writers must provide a complete attack-start plan and command/debt evidence for charged mount attacks. Historical compatibility should be selected by an established writer identity or equivalent explicit contract.",
      "id": "R5-F3",
      "location": {
        "file": "scripts/runtime/CavalierPlan.ps1",
        "line": 668
      },
      "priority": "P2",
      "requested_correction": "Require the native plan from current writers even when there is no meanwhile change. Restrict equipment-based compatibility to identified older records and keep the command and payment checks mandatory wherever those observations are expected.",
      "requested_evidence": "Add negative reader cases removing every plan from an otherwise valid current Smilodon record and the sole plan from a current Elk record. Demonstrate refusal of missing or mismatched summary command and insufficient remaining debt, acceptance of the complete retained records, and preservation of intended historical compatibility.",
      "title": "Missing all native plan rows disables current charge evidence checks",
      "trigger": "A current charge trace loses or fails to emit every mount act's plan object while retaining the attack rules, order-time feature and equipment list."
    },
    {
      "acceptance_ids": [
        "mission",
        "exit:2"
      ],
      "actual": "The combined fixture deliberately keeps the mount last in initiative and follows the first charge with fell-first as soon as the rider can charge. Its assertion requires an ordinary bite and verifies that the mount was cooling when the rider's strike began. It never establishes readiness at the fallen-target handover. In the first loss run the mount still owed 3.483 seconds at the kill and 2.985 seconds when the controller settled the order. The revised plan changes placement but retains the same readiness assumption.",
      "basis": {
        "consequence": "Even with the second foe placed correctly, the case can exercise a lawful refusal because the mount has no Standard. That would be reported as a missing bite and leave the actual carried-order behavior unresolved. The same failed run's mid-Pounce alternate was 2.465 m away against 2.370 m ordinary reach, so it cannot independently establish the no-transfer behavior with an eligible alternative.",
        "evidence": "pounce-cases.json lines 34\u201345 and pounce-cases.assert.ps1 lines 18\u201320. PlanReady checks the rider's cooldown. MountedCombatController.ChargeFollowThrough.cs lines 345\u2013350 attempts fallen-target carry immediately, and MountedCombatController.cs lines 4808\u20134817 requires mount.HasStandardAction() for real-time partner admission. The DATA pounce-loss-01 UMM log records the missing Standard at joint admission and 2.985 seconds still owed at order 2 settlement. The second attempt refused the charge before this case ran.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first final review compared the failed live attempt and replacement fixture with the production handover check. The measured cooldown reveals a second independent fixture condition beyond the previously corrected reach measurement.",
        "reference": "mission",
        "related_to": []
      },
      "blocking_rationale": "The declared positive fallback case lacks a discriminating eligibility precondition for a retarget path explicitly called out by the mission. The interruption itself is credited. This finding concerns the fixture's ability to test the intended branch, independent of the number of outstanding native follow-ups.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "A positive carry case must establish that an unspent mount attack is legally available at handover and that the replacement is within ordinary reach. A cooling mount must have a separate lawful-skip control. After a Pounce swing, an eligible alternate must receive no remaining attacks.",
      "id": "R5-F4",
      "location": {
        "file": "scripts/runtime/cavalier-plans/pounce-cases.json",
        "line": 45
      },
      "priority": "P2",
      "requested_correction": "Separate the positive carry setup from the cooling-mount control. Arrange and verify legitimate availability at handover without altering native entitlement, and keep the alternate within measured ordinary reach. Exercise the real carry and continuation paths with an eligible alternate in the focused behavioral harness. Preserve the precise guarded native case and its outstanding status if the existing allowance prevents execution.",
      "requested_evidence": "Show a ready partner carrying one ordinary paid bite, a cooling partner skipping without an extra debit, and a started Pounce ending without transfer to an otherwise eligible alternate. Identify which observations are offline and which are native. Preserve both failed DATA attempts and observe all existing launch limits.",
      "title": "The positive target-loss fixture does not establish attack availability at handover",
      "trigger": "The rider becomes ready for the next charge while the mount's earlier Standard has been paused by initiative, and the rider kills the charged enemy before the mount attacks."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmc-codex-mounted-charge-pounce-20261230101048-6c18-r05-1ea24c",
  "round": 5,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "On DATA, the level 7 rider's chosen Smilodon travelled 6.654 m in turn-based combat. Ability 20 paid 6 Standard and 3 Move, sword command 22 added no cost, and mount command 23 paid one Standard from 0 to 6. The sequence was bite hit, sword hit, claw hit, claw hit, claw miss, claw hit. The target survived and the next activation worked. In real time, mount command 18 delivered bite hit and four claws with hit, miss, miss, hit, alongside one rider sword hit. Its Standard declined from 5.611 seconds to zero with no repeat during the subsequent observation. Each recorded mount swing received one charge +2. The Leopard delivered three swings, the non-Pouncing Elk one gore, and the rider-only Horse control retained independent attacks. Delayed Elk delivery responded to Pounce gained or lost during the wait. The interrupted Smilodon stopped after three of five swings on target death.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Howie's assessment of the mounted attack presentation and play experience.",
      "Howie's decision on the remaining unplayed follow-up risks and any future testing allocation.",
      "Final draft acceptance and the merge decision remain with Howie."
    ],
    "scope_reviewed": "Complete PR from b7e70526 through afdaaf06, changes since a518b139, focused validation, native evidence and restoration. Adjacent paths included joint admission, late follow-through, ordinary and carried attacks, native target validation, both continuation mechanisms, rider full-attack restrictions, nested and opportunity rule attribution, paired activation, Mighty Charge settlement, cancellation, command cleanup, the existing attack-path harness and companion/evidence readers.",
    "unresolved_questions": [
      "The two failed target-loss attempts leave an ordinary carried bite and mid-Pounce interruption with a reachable alternative unobserved in game.",
      "The other combined-plan follow-ups and same-build unmounted comparison remain unplayed. No native pass is assigned to them."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
