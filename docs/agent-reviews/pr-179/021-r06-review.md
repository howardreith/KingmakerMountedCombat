<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r06-review part=1/1 sha256=bac48798044c42add46c3d77fff67b39a5b73a9d3339395ec509d5814fa0cf37 -->
### Codex GPT-6.3 Astra — review — round 6 — candidate `8825786749`

**Decision:** `ready_for_owner_review` — All four round 5 findings are resolved. The DATA traces establish ridden Smilodon Pounce in both combat modes, independent rider and mount spending, live eligibility at delayed delivery, and correct behavior when the charged enemy dies. The focused gate passed on the candidate, and the native evidence is bound to the unchanged production DLL. All ten launched runs have verified restoration records. One nonblocking inconsistency remains between the offline movement-restriction models. The draft is ready for owner review.

#### Findings

**R6-F1** · P3 · optional_polish · non-blocking — The attack-path facade conflates two movement restrictions
- Location: `tests/Chunk7Diagnostics/AttackPathHarnessTemplate.cs:910`; acceptance: —
- Basis: `follow_up` — file:tests/Chunk7Diagnostics/AttackPathHarnessTemplate.cs; origin: repair_regression (The correction introduced this second planning model and its lost-move cases in the repaired attack-path harness.)
- Consequence: Both offline suites can pass while describing different real-time behavior under the same case name, which makes a future movement-policy regression harder to interpret.
- Evidence: AttackPathHarnessTemplate.cs lines 910 and 6842–6855 use the same restriction and one-blow expectation in both modes. Test-MountedPounceStart.ps1 lines 35 and 73 separate the two modes. Test-MmrAttackOrdersNativeContract.ps1 lines 194–206 distinguish the turn-based restriction from real-time Move expenditure.
- Trigger: Run the new real-time joint or delayed Pounce case with only MoveRestricted set.
- Expected: Both offline models should distinguish a lost turn-based move action from recent real-time expenditure of a nonwalking Move command.
- Actual: The attack-path facade applies Executor.MoveRestricted in both modes. Its new lost-move case expects one attack in real time, while the standalone planner expects five when only the turn-based lost-move condition is set. The installed-contract checks distinguish that condition from recent real-time nonwalking Move expenditure.
- Why it blocks / does not: The inconsistency is confined to the offline facade. The standalone planner independently covers the distinction, and the production implementation and required native outcomes are unaffected.
- Requested correction: Give the real-time expenditure condition a separate fixture flag and align the lost-move case names and expectations with the standalone planner.
- Requested evidence: Offline checks showing five attacks for the isolated lost-move flag in real time, one after recent nonwalking Move expenditure in real time, and one for a lost move action in turn-based combat.

#### Prior finding assessments

- **R5-F1** — `fix_verified` — The repaired generator extracts the production StartNativeAttack method and its state into the updated facade. The candidate gate includes the harness and confirms successful compilation and 1,684 passing checks covering joint and delayed attacks, ordinary attacks, handover, continuation and push behavior.
- **R5-F2** — `fix_verified` — Assert-KmcPlanSkippedDebt now accounts for initiative-paused time and constrains decay using the intermediate debt at target loss. The isolated recorded transition from 5.598 through 3.473 to 2.942 seconds is accepted. The regressions reject refunds and extra debits and retain continuously running cooldown controls. The complete pounce-loss-01 run retains its failed verdict.
- **R5-F3** — `fix_verified` — Historical compatibility now depends on identified older writers. Current and unknown writers must supply the native plan, command identity and payment evidence. The stored-record tests reject plan-stripped Smilodon, Elk and chosen-companion traces, mismatched or absent commands and insufficient remaining debt. Complete records and the intended historical control retain their verdicts.
- **R5-F4** — `fix_verified` — DATA pounce-cases-03 separates the two pre-swing outcomes. In fell-first the mount's action recovered before handover, command 399 began with zero debt and delivered one paid ordinary bite at t-side within reach without a charge bonus. In fell-cooling the alternate was within reach but the recovering mount made no attack or additional payment. In cut the mount stopped after three of five swings despite an eligible alternate in reach. The focused harness also covers carry and continuation in both modes. The superseded failed attempts remain recorded.

#### Evidence assessment

- **Inspected:** Mission, applicable repository instructions and validation policy, developer report and transcript, prior findings ledger, pre-native review decision, controller gate receipt and focused log.; Complete feature diff against b7e7052696f45aa133722322dc9a94d5fe618f5d and the 14-file repair diff from afdaaf0684038cc5d35309b412ed043ebf62d9bf. Verified unchanged production source since the approved pre-native commit 02760bd2 and documentation-only changes since the last played commit 7bcf5bfe.; Private DATA runtime-game-result.json, runtime-request.json, runtime-result.json, orchestration and run-transaction records, retained UnityModManager logs, package manifests and hashes, rejudge-2.txt, rejudge-3.txt and the candidate suite records.; Updated charge documentation and the sanitized local draft PR report.
- **Executed verification:** DATA controller gate on 88257867492cd345d84db7fbf4aedb3998ca5799 passed all 9 Candidate steps in 440.1 seconds. The focused selection passed 14/14, including 1,684 attack-path checks with zero failures and 190 Pounce reader checks. Verified the gate log against its receipt hash.; DATA Cavalier plan suite on the candidate completed in 925 seconds. Verified the five shard log hashes and reconciled all 1,343 keyed cases, each executed exactly once with zero failures.; DATA Kingmaker 2.1.7b runs chosen-pounce-01, bearboar-smilodon-charge-01, bearboar-leopard-charge-01, bearboar-elk-charge-01 and charge-tb-11 establish the first-batch results. The original real-time Smilodon and Elk reader failures remain recorded alongside the corrected verdicts on the same evidence.; DATA pounce-late-01 demonstrates an ordinary Elk strike and delayed changes in both directions between one and three attacks as live Pounce eligibility changes.; DATA pounce-cases-03 on 7bcf5bfe passed all 14 cases in game and in the live reader. Inspected the actual attack events for delayed delivery, target loss, Stop, stagger, opening initiative, both participants having Pounce, an intervening reaction, ordinary movement and Mighty Charge.; Independently reconciled 28 charge steps and 114 pair attack events across seven accepted DATA records, including 78 charged mount swings. Checked command, actor, target and roll identities, charge attribution, payment, defensive penalties and terminal state.; Verified the retained DATA failures pounce-loss-01, pounce-loss-02 and pounce-cases-02 and the pre-launch refusal pounce-cases-01. None contributes a passing case. The stored-record rejudgments preserve the earlier verdicts and demonstrate rejection of current records stripped of their native plans.; Verified the ten launched DATA runs against request and result identities, plan and manifest contents, fixture records, DLL identity, transaction receipts and restored profile records. Mods and save digests matched before and after each launch. The tested DLL SHA-256 was d4816f064385ac16a9093ba13e49e9b8e8ddd47f6b46be4101b8f0d0c91003d4.
- **Source inspection only:** Reviewed the production planning exception, Standard-slot ownership, cleanup on exception or cancellation, target identity, both retarget paths, reaction and redirect isolation, and deferred push settlement against the installed-contract checks.; Reviewed the harness extraction, simulated Cavalier worlds, historical writer allowlist, current-plan and payment requirements, skipped-debt bounds, native fixture definitions and assertions. The two offline models disagree on the isolated real-time lost-move condition described in R6-F1.
- **Required gaps:** none
- **Limitations:** The review was read-only. I verified recorded executions and raw evidence without rerunning builds, game launches or installation workflows. The foreground transcript points to the gate records. I could not independently inspect the live GitHub draft or remote refs.; The unmounted bearboar-smilodon-strikes and ordinary charge-joint plans were not repeated on this DLL. Their historical results remain tied to earlier builds. Redirect coverage is offline only. An intervening opportunity attack was observed in game.; The skipped-payment reader can bound cooldown decay between initiative observations but cannot recover the exact instant initiative became available between samples.

#### Summary

- **Delivered behavior:** On DATA the naturally selected level 7 Smilodon delivered a bite and four claws against the charged enemy in both combat modes. In chosen-pounce-01 the pair traveled 6.654 m, the rider made one sword attack, the mount spent one Standard from 0 to 6, the target survived and the next activation worked. The real-time Smilodon did not repeat its routine after recovery. Leopard delivered three attacks, Elk without Pounce delivered one, and the rider-only Pounce control preserved the Horse's single attack. Delayed eligibility, interrupted routines, ordinary fallback, bonus isolation and deferred Mighty Charge settlement have direct supporting evidence. The repair changed validation and fixtures while preserving the approved production DLL.
- **Scope reviewed:** Reviewed PR #179 against its merge base, the handoff and the round 5 repair. Adjacent paths included StrikeWithRider, HandOverDrainedCharge, TryExecuteAction, LateChargeTarget, SelectHandoffTarget, TryCarryOrderPastFallenTarget, TryContinueRoutineOnNextTarget, MountedPairAttackCommand planning and delivery, rider full-attack restrictions, mount charge rules and roll attribution, AfterMountStrike and SettleChargePush, Cavalier diagnostics, plan readers, simulated worlds, guarded fixtures and restoration records.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Howie's human-play and visual acceptance, review of the draft and evidence with ChatGPT, and the eventual merge decision.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2ca34-d49e-7403-9724-dc19468a678f`, duration 609.4s, response sha256 `709d1b03408ee7e86c5019e78b99acf23fde417326f3596e46805a4041217f5d`, request `kmc-codex-mounted-charge-pounce-20261230101048-6c18-r06-541146`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "88257867492cd345d84db7fbf4aedb3998ca5799",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "All four round 5 findings are resolved. The DATA traces establish ridden Smilodon Pounce in both combat modes, independent rider and mount spending, live eligibility at delayed delivery, and correct behavior when the charged enemy dies. The focused gate passed on the candidate, and the native evidence is bound to the unchanged production DLL. All ten launched runs have verified restoration records. One nonblocking inconsistency remains between the offline movement-restriction models. The draft is ready for owner review.",
  "evidence_assessment": {
    "executed_verification": [
      "DATA controller gate on 88257867492cd345d84db7fbf4aedb3998ca5799 passed all 9 Candidate steps in 440.1 seconds. The focused selection passed 14/14, including 1,684 attack-path checks with zero failures and 190 Pounce reader checks. Verified the gate log against its receipt hash.",
      "DATA Cavalier plan suite on the candidate completed in 925 seconds. Verified the five shard log hashes and reconciled all 1,343 keyed cases, each executed exactly once with zero failures.",
      "DATA Kingmaker 2.1.7b runs chosen-pounce-01, bearboar-smilodon-charge-01, bearboar-leopard-charge-01, bearboar-elk-charge-01 and charge-tb-11 establish the first-batch results. The original real-time Smilodon and Elk reader failures remain recorded alongside the corrected verdicts on the same evidence.",
      "DATA pounce-late-01 demonstrates an ordinary Elk strike and delayed changes in both directions between one and three attacks as live Pounce eligibility changes.",
      "DATA pounce-cases-03 on 7bcf5bfe passed all 14 cases in game and in the live reader. Inspected the actual attack events for delayed delivery, target loss, Stop, stagger, opening initiative, both participants having Pounce, an intervening reaction, ordinary movement and Mighty Charge.",
      "Independently reconciled 28 charge steps and 114 pair attack events across seven accepted DATA records, including 78 charged mount swings. Checked command, actor, target and roll identities, charge attribution, payment, defensive penalties and terminal state.",
      "Verified the retained DATA failures pounce-loss-01, pounce-loss-02 and pounce-cases-02 and the pre-launch refusal pounce-cases-01. None contributes a passing case. The stored-record rejudgments preserve the earlier verdicts and demonstrate rejection of current records stripped of their native plans.",
      "Verified the ten launched DATA runs against request and result identities, plan and manifest contents, fixture records, DLL identity, transaction receipts and restored profile records. Mods and save digests matched before and after each launch. The tested DLL SHA-256 was d4816f064385ac16a9093ba13e49e9b8e8ddd47f6b46be4101b8f0d0c91003d4."
    ],
    "inspected": [
      "Mission, applicable repository instructions and validation policy, developer report and transcript, prior findings ledger, pre-native review decision, controller gate receipt and focused log.",
      "Complete feature diff against b7e7052696f45aa133722322dc9a94d5fe618f5d and the 14-file repair diff from afdaaf0684038cc5d35309b412ed043ebf62d9bf. Verified unchanged production source since the approved pre-native commit 02760bd2 and documentation-only changes since the last played commit 7bcf5bfe.",
      "Private DATA runtime-game-result.json, runtime-request.json, runtime-result.json, orchestration and run-transaction records, retained UnityModManager logs, package manifests and hashes, rejudge-2.txt, rejudge-3.txt and the candidate suite records.",
      "Updated charge documentation and the sanitized local draft PR report."
    ],
    "limitations": [
      "The review was read-only. I verified recorded executions and raw evidence without rerunning builds, game launches or installation workflows. The foreground transcript points to the gate records. I could not independently inspect the live GitHub draft or remote refs.",
      "The unmounted bearboar-smilodon-strikes and ordinary charge-joint plans were not repeated on this DLL. Their historical results remain tied to earlier builds. Redirect coverage is offline only. An intervening opportunity attack was observed in game.",
      "The skipped-payment reader can bound cooldown decay between initiative observations but cannot recover the exact instant initiative became available between samples."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Reviewed the production planning exception, Standard-slot ownership, cleanup on exception or cancellation, target identity, both retarget paths, reaction and redirect isolation, and deferred push settlement against the installed-contract checks.",
      "Reviewed the harness extraction, simulated Cavalier worlds, historical writer allowlist, current-plan and payment requirements, skipped-debt bounds, native fixture definitions and assertions. The two offline models disagree on the isolated real-time lost-move condition described in R6-F1."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [],
      "actual": "The attack-path facade applies Executor.MoveRestricted in both modes. Its new lost-move case expects one attack in real time, while the standalone planner expects five when only the turn-based lost-move condition is set. The installed-contract checks distinguish that condition from recent real-time nonwalking Move expenditure.",
      "basis": {
        "consequence": "Both offline suites can pass while describing different real-time behavior under the same case name, which makes a future movement-policy regression harder to interpret.",
        "evidence": "AttackPathHarnessTemplate.cs lines 910 and 6842\u20136855 use the same restriction and one-blow expectation in both modes. Test-MountedPounceStart.ps1 lines 35 and 73 separate the two modes. Test-MmrAttackOrdersNativeContract.ps1 lines 194\u2013206 distinguish the turn-based restriction from real-time Move expenditure.",
        "kind": "follow_up",
        "origin": "repair_regression",
        "origin_rationale": "The correction introduced this second planning model and its lost-move cases in the repaired attack-path harness.",
        "reference": "file:tests/Chunk7Diagnostics/AttackPathHarnessTemplate.cs",
        "related_to": []
      },
      "blocking_rationale": "The inconsistency is confined to the offline facade. The standalone planner independently covers the distinction, and the production implementation and required native outcomes are unaffected.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "Both offline models should distinguish a lost turn-based move action from recent real-time expenditure of a nonwalking Move command.",
      "id": "R6-F1",
      "location": {
        "file": "tests/Chunk7Diagnostics/AttackPathHarnessTemplate.cs",
        "line": 910
      },
      "priority": "P3",
      "requested_correction": "Give the real-time expenditure condition a separate fixture flag and align the lost-move case names and expectations with the standalone planner.",
      "requested_evidence": "Offline checks showing five attacks for the isolated lost-move flag in real time, one after recent nonwalking Move expenditure in real time, and one for a lost move action in turn-based combat.",
      "title": "The attack-path facade conflates two movement restrictions",
      "trigger": "Run the new real-time joint or delayed Pounce case with only MoveRestricted set."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F1",
      "rationale": "The repaired generator extracts the production StartNativeAttack method and its state into the updated facade. The candidate gate includes the harness and confirms successful compilation and 1,684 passing checks covering joint and delayed attacks, ordinary attacks, handover, continuation and push behavior."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F2",
      "rationale": "Assert-KmcPlanSkippedDebt now accounts for initiative-paused time and constrains decay using the intermediate debt at target loss. The isolated recorded transition from 5.598 through 3.473 to 2.942 seconds is accepted. The regressions reject refunds and extra debits and retain continuously running cooldown controls. The complete pounce-loss-01 run retains its failed verdict."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F3",
      "rationale": "Historical compatibility now depends on identified older writers. Current and unknown writers must supply the native plan, command identity and payment evidence. The stored-record tests reject plan-stripped Smilodon, Elk and chosen-companion traces, mismatched or absent commands and insufficient remaining debt. Complete records and the intended historical control retain their verdicts."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R5-F4",
      "rationale": "DATA pounce-cases-03 separates the two pre-swing outcomes. In fell-first the mount's action recovered before handover, command 399 began with zero debt and delivered one paid ordinary bite at t-side within reach without a charge bonus. In fell-cooling the alternate was within reach but the recovering mount made no attack or additional payment. In cut the mount stopped after three of five swings despite an eligible alternate in reach. The focused harness also covers carry and continuation in both modes. The superseded failed attempts remain recorded."
    }
  ],
  "request_id": "kmc-codex-mounted-charge-pounce-20261230101048-6c18-r06-541146",
  "round": 6,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "On DATA the naturally selected level 7 Smilodon delivered a bite and four claws against the charged enemy in both combat modes. In chosen-pounce-01 the pair traveled 6.654 m, the rider made one sword attack, the mount spent one Standard from 0 to 6, the target survived and the next activation worked. The real-time Smilodon did not repeat its routine after recovery. Leopard delivered three attacks, Elk without Pounce delivered one, and the rider-only Pounce control preserved the Horse's single attack. Delayed eligibility, interrupted routines, ordinary fallback, bonus isolation and deferred Mighty Charge settlement have direct supporting evidence. The repair changed validation and fixtures while preserving the approved production DLL.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Howie's human-play and visual acceptance, review of the draft and evidence with ChatGPT, and the eventual merge decision."
    ],
    "scope_reviewed": "Reviewed PR #179 against its merge base, the handoff and the round 5 repair. Adjacent paths included StrikeWithRider, HandOverDrainedCharge, TryExecuteAction, LateChargeTarget, SelectHandoffTarget, TryCarryOrderPastFallenTarget, TryContinueRoutineOnNextTarget, MountedPairAttackCommand planning and delivery, rider full-attack restrictions, mount charge rules and roll attribution, AfterMountStrike and SettleChargePush, Cavalier diagnostics, plan readers, simulated worlds, guarded fixtures and restoration records.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
