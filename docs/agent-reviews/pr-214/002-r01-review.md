<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-05-casting-20270101101751-3845 key=r01-review part=1/1 sha256=53f257479dde280307aaae73c42f167b7ea90d8cb1d1098303bb8931b813d097 -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `3987dd1495`

**Decision:** `ready_for_owner_review` — The candidate satisfies KI05B1 through KI05B4 with focused offline behavioral evidence. The new cast check preserves native defensive casting, reaction eligibility, spending and disruption. The spell-only controls demonstrate the repair independently of the bow path. The remaining mount-only differences and hypothetical callback interactions are explicitly documented within the mission's permitted boundaries. No finding blocks owner review.

#### Findings

**R1-F1** · P3 · optional_polish · non-blocking — Clarify the extent of the casting assertions and controlled outcomes
- Location: `docs/MOUNTED-RANGED-AOO-PROVOCATION.md:371`; acceptance: KI05B2
- Basis: `follow_up` — Evidence description precision; origin: first_review (The first review compared the published description with the actual assertions and recorded outcomes.)
- Consequence: A reader could overestimate the breadth of the automated cost assertions or infer that ordinary die values were exercised.
- Evidence: Casting.cs lines 30-37, 136-141, 194, 226, 253 and 272-376, together with the 173 recorded gate casts.
- Trigger: Reading the handoff as a description of every recorded casting scenario.
- Expected: Describe which costs are asserted and how the fixture selects the defensive, concentration and attack outcomes.
- Actual: The handoff describes fixed-value comparisons for the slots and actions generally and says the dice are set. Costs() performs the complete fixed-value comparisons for 149 of 173 casts. The other 24 record costs with partial or no matching assertions. The fixture also sets Concentration to extreme values after the rule fires and uses AutoHit for enemy attacks.
- Why it blocks / does not: The primary cast matrix has exact cost assertions, all cast costs are recorded, and the developer explicitly disclosed the narrower comparison coverage. The required outcomes are supported.
- Requested correction: Qualify the fixed-value comparison statement and describe the forced rule outcomes accurately. Alternatively, extend the remaining applicable cost assertions.
- Requested evidence: A comparison of the revised description with Casting.cs and the retained measurements is sufficient for a documentation-only correction.

**R1-F2** · P3 · optional_polish · non-blocking — Avoid eager weapon-name reads for unrelated ranged attacks
- Location: `src/KingmakerMountedCombat/Integration/MountedRangedProvocationBridge.cs:503`; acceptance: KI05B3
- Basis: `follow_up` — Ranged observer diagnostic lookup; origin: first_review (The first review identified the changed evaluation order while comparing the shared bow observer with the merge base.)
- Consequence: Every provoking ranged weapon roll now performs an avoidable Unity name lookup, including unrelated actors and on-foot shooters. A failed diagnostic lookup can also consume the bridge's limited fault reports.
- Evidence: The changed call at line 503 evaluates its arguments before Queued runs its checks at lines 553-561. Record.Weapon is consumed by the optional trace at line 759.
- Trigger: An on-foot shooter or another unrelated actor makes a provoking ranged weapon attack.
- Expected: Keep diagnostic weapon-name access behind the applicable mounted-pair checks.
- Actual: The refactored bow observer evaluates rule.Weapon?.Blueprint?.name before Queued checks the controller, rider and applicable pair. Previously those checks preceded the name read.
- Why it blocks / does not: The lookup is exception-contained and follows native queueing. The matched on-foot observations show no combat regression.
- Requested correction: Defer obtaining the weapon name until the bridge needs a mounted record, preferably only when tracing requires it.
- Requested evidence: An observer regression showing an unrelated shooter requires no weapon-name access while a mounted trace retains its weapon identity.

**R1-F3** · P3 · optional_polish · non-blocking — Strengthen the installed cast instruction comparison
- Location: `scripts/Test-MountedRangedProvocationNativeContract.ps1:758`; acceptance: KI05B2
- Basis: `follow_up` — Cast transpiler contract precision; origin: first_review (The first review examined how the installed-method test might pass despite a change outside its intended rewrite.)
- Consequence: A future unintended change to a branch target or another operand could pass this particular installed-method comparison.
- Evidence: Names at lines 758-760 compared with SameOperand, SameBlocks and Test-Sites earlier in the same script. The current production rewrite itself changes only the two intended call instructions.
- Trigger: A later transpiler edit preserves opcode names and label counts while changing an unrelated operand or branch destination.
- Expected: The installed-method comparison should distinguish the two permitted replacements from any unintended operand or control-flow change.
- Actual: The new installed-cast comparison reduces each instruction to its opcode, member name and label count. It omits branch destinations, exact member identity, other operands and exception markers, although the neighboring ranged checks already compare those properties.
- Why it blocks / does not: The production shape checks and successful behavioral scenarios support the current implementation. This is an opportunity to strengthen future regression detection.
- Requested correction: Reuse the script's operand, branch and exception-marker comparisons for the two in-place cast replacements.
- Requested evidence: Show that a changed branch destination or unrelated operand fails the comparison while the intended installed rewrite passes.

#### Evidence assessment

- **Inspected:** Complete 13-file feature diff, governing mission, developer report, prior-findings ledger, repository instructions, validation policy, current support and relevant historical casting and provocation contracts.; MountedCastingProvocationSeam, MountedPatchController, MountedRangedProvocationBridge, MountedRangedProvocationSeam and MountedRangedProvocationPolicy.; Casting.cs, shared Leaving.cs fixture, runner, game-world and turn controls, scenario wrapper, impact map, native contract checks and both retained evidence files.
- **Executed verification:** Verified snapshot HEAD, mission SHA-256, feature diff and a clean git diff --check against the supplied merge base.; Verified the controller receipt and matching log SHA-256 4d868850baa93f9237997e845d092c12d5d7cbc2ee25212fe32c306738d68f08. The exact candidate passed Candidate with Test-CastingScenarios.ps1, 9/9 stages in 705.5 seconds, with an unchanged worktree.; The candidate's Release DLL SHA-256 was ac7b3cbf5e8e01962d390597a2981ce4c4e24030c91964bb048faf85f9388002. The focused scenarios passed 65/65, with 173 casts and 22 shots recorded.; Compared all 195 candidate measurements with the committed branch evidence. Every measurement matched. Compared against the retained c24da019b baseline, which recorded 50 passes and 15 failures. All 50 on-foot measurements were unchanged.; Confirmed the recorded mount-only defensive checks, successful and disrupted casts, reaction requests and totals, mixed bow-and-spell results, sight controls, interrupted refresh and recovery.
- **Source inspection only:** The cast transpiler validates the two related call sites before changing either. The original defensive roll, exemption checks and native queueing call remain in place.; The bridge reads current pair identity and engagement registrations, rejects incomplete refreshes, preserves native enumeration priority and delegates reaction spending to the game.; Inspected the adjacent opportunity suppression, forced-reaction attribution, command initialization and action boundaries, cleanup and unpatch paths, and the existing casting evidence reader.; Reviewed the added malformed-instruction contract cases and installed-method comparison without executing them.
- **Required gaps:** none
- **Limitations:** The confirmed execution was offline on Windows using the installed game assemblies and a Unity stand-in. No native game run on DATA or OLD LAPTOP was supplied or attempted. The receipt does not identify the offline host by machine name.; The fixture controls defensive and concentration outcomes, forces enemy hits and extends the cast gesture. It establishes the resulting command and resource behavior without establishing ordinary dice distributions, animation timing or live gameplay.; The foreground transcript withholds the separate direct-check logs. I could confirm Test-PatchOrder through the gate, but could not independently confirm the separately reported Leaving, ranged native-contract, casting-item observer and attack-path harness executions.; Potions, scrolls, wands and Call of the Wild's defensive roll changes were not exercised by the focused scenarios. Spellbreaker was examined through the documented contract only.; The deliberately constructed queue-veto ordering can still produce an extra mount-only reaction when another cause already queued the rider. The handoff records this ambiguity and identifies no supported player or installed-mod route.

#### Summary

- **Delivered behavior:** A mounted caster threatened only at the animal now enters the game's defensive-casting check. A failed defense produces the native reaction and concentration sequence, with the observed slot and action costs matching the foot controls. Eligible enemies react once per queued provocation, while an ineligible first enemy spends nothing. The interrupted-refresh cases fall back to native behavior and recover. No engagement-list entries or additional ray-only provocation were introduced.
- **Scope reviewed:** KI05B1 through KI05B4, including cast eligibility, defensive and concentration outcomes, resource ownership, mixed provocation ordering, sight and reach controls, interrupted refreshes and foreign vetoes. Examined the adjacent bow and ray handlers, engagement cache and queue cleanup, pair identity, leaving-reach suppression, forced opportunities, command and charge boundaries, and offline harness. Checked specifically whether stale state could add a reaction, whether the bow could conceal a missing cast contribution, and whether an intentional ray exclusion might be mistaken for a regression. The mixed arrow case can pass on the baseline, but the spell-only controls independently establish the correction.
- **Pending later-phase work:** none
- **Unresolved questions:** Whether an ordinary installed configuration can produce the documented foreign queue-veto ordering or the five historical callback sequences remains unestablished.
- **Remaining owner review:** Review the documented limits for an unseen animal, Counterstrike and Spellbreaker at mount-only reach, and the intentionally omitted second ray provocation. Any change to the ray rule requires a separate owner decision.; Judge live gameplay acceptance and decide whether to integrate or publish the draft.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d24c-5c98-7d83-902a-16f7259c4147`, duration 441.8s, response sha256 `c4bf251021095c8894b43ddc9e97948e085b41df62098df162fe32710f459334`, request `kmc-codex-kmc-ki2-05-casting-20270101101751-3845-r01-cc6bc5`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "3987dd1495b06a0ab7c6cf9e52942d7d71b5c8e0",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "The candidate satisfies KI05B1 through KI05B4 with focused offline behavioral evidence. The new cast check preserves native defensive casting, reaction eligibility, spending and disruption. The spell-only controls demonstrate the repair independently of the bow path. The remaining mount-only differences and hypothetical callback interactions are explicitly documented within the mission's permitted boundaries. No finding blocks owner review.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified snapshot HEAD, mission SHA-256, feature diff and a clean git diff --check against the supplied merge base.",
      "Verified the controller receipt and matching log SHA-256 4d868850baa93f9237997e845d092c12d5d7cbc2ee25212fe32c306738d68f08. The exact candidate passed Candidate with Test-CastingScenarios.ps1, 9/9 stages in 705.5 seconds, with an unchanged worktree.",
      "The candidate's Release DLL SHA-256 was ac7b3cbf5e8e01962d390597a2981ce4c4e24030c91964bb048faf85f9388002. The focused scenarios passed 65/65, with 173 casts and 22 shots recorded.",
      "Compared all 195 candidate measurements with the committed branch evidence. Every measurement matched. Compared against the retained c24da019b baseline, which recorded 50 passes and 15 failures. All 50 on-foot measurements were unchanged.",
      "Confirmed the recorded mount-only defensive checks, successful and disrupted casts, reaction requests and totals, mixed bow-and-spell results, sight controls, interrupted refresh and recovery."
    ],
    "inspected": [
      "Complete 13-file feature diff, governing mission, developer report, prior-findings ledger, repository instructions, validation policy, current support and relevant historical casting and provocation contracts.",
      "MountedCastingProvocationSeam, MountedPatchController, MountedRangedProvocationBridge, MountedRangedProvocationSeam and MountedRangedProvocationPolicy.",
      "Casting.cs, shared Leaving.cs fixture, runner, game-world and turn controls, scenario wrapper, impact map, native contract checks and both retained evidence files."
    ],
    "limitations": [
      "The confirmed execution was offline on Windows using the installed game assemblies and a Unity stand-in. No native game run on DATA or OLD LAPTOP was supplied or attempted. The receipt does not identify the offline host by machine name.",
      "The fixture controls defensive and concentration outcomes, forces enemy hits and extends the cast gesture. It establishes the resulting command and resource behavior without establishing ordinary dice distributions, animation timing or live gameplay.",
      "The foreground transcript withholds the separate direct-check logs. I could confirm Test-PatchOrder through the gate, but could not independently confirm the separately reported Leaving, ranged native-contract, casting-item observer and attack-path harness executions.",
      "Potions, scrolls, wands and Call of the Wild's defensive roll changes were not exercised by the focused scenarios. Spellbreaker was examined through the documented contract only.",
      "The deliberately constructed queue-veto ordering can still produce an extra mount-only reaction when another cause already queued the rider. The handoff records this ambiguity and identifies no supported player or installed-mod route."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "The cast transpiler validates the two related call sites before changing either. The original defensive roll, exemption checks and native queueing call remain in place.",
      "The bridge reads current pair identity and engagement registrations, rejects incomplete refreshes, preserves native enumeration priority and delegates reaction spending to the game.",
      "Inspected the adjacent opportunity suppression, forced-reaction attribution, command initialization and action boundaries, cleanup and unpatch paths, and the existing casting evidence reader.",
      "Reviewed the added malformed-instruction contract cases and installed-method comparison without executing them."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "KI05B2"
      ],
      "actual": "The handoff describes fixed-value comparisons for the slots and actions generally and says the dice are set. Costs() performs the complete fixed-value comparisons for 149 of 173 casts. The other 24 record costs with partial or no matching assertions. The fixture also sets Concentration to extreme values after the rule fires and uses AutoHit for enemy attacks.",
      "basis": {
        "consequence": "A reader could overestimate the breadth of the automated cost assertions or infer that ordinary die values were exercised.",
        "evidence": "Casting.cs lines 30-37, 136-141, 194, 226, 253 and 272-376, together with the 173 recorded gate casts.",
        "kind": "follow_up",
        "origin": "first_review",
        "origin_rationale": "The first review compared the published description with the actual assertions and recorded outcomes.",
        "reference": "Evidence description precision",
        "related_to": []
      },
      "blocking_rationale": "The primary cast matrix has exact cost assertions, all cast costs are recorded, and the developer explicitly disclosed the narrower comparison coverage. The required outcomes are supported.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "Describe which costs are asserted and how the fixture selects the defensive, concentration and attack outcomes.",
      "id": "R1-F1",
      "location": {
        "file": "docs/MOUNTED-RANGED-AOO-PROVOCATION.md",
        "line": 371
      },
      "priority": "P3",
      "requested_correction": "Qualify the fixed-value comparison statement and describe the forced rule outcomes accurately. Alternatively, extend the remaining applicable cost assertions.",
      "requested_evidence": "A comparison of the revised description with Casting.cs and the retained measurements is sufficient for a documentation-only correction.",
      "title": "Clarify the extent of the casting assertions and controlled outcomes",
      "trigger": "Reading the handoff as a description of every recorded casting scenario."
    },
    {
      "acceptance_ids": [
        "KI05B3"
      ],
      "actual": "The refactored bow observer evaluates rule.Weapon?.Blueprint?.name before Queued checks the controller, rider and applicable pair. Previously those checks preceded the name read.",
      "basis": {
        "consequence": "Every provoking ranged weapon roll now performs an avoidable Unity name lookup, including unrelated actors and on-foot shooters. A failed diagnostic lookup can also consume the bridge's limited fault reports.",
        "evidence": "The changed call at line 503 evaluates its arguments before Queued runs its checks at lines 553-561. Record.Weapon is consumed by the optional trace at line 759.",
        "kind": "follow_up",
        "origin": "first_review",
        "origin_rationale": "The first review identified the changed evaluation order while comparing the shared bow observer with the merge base.",
        "reference": "Ranged observer diagnostic lookup",
        "related_to": []
      },
      "blocking_rationale": "The lookup is exception-contained and follows native queueing. The matched on-foot observations show no combat regression.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "Keep diagnostic weapon-name access behind the applicable mounted-pair checks.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerMountedCombat/Integration/MountedRangedProvocationBridge.cs",
        "line": 503
      },
      "priority": "P3",
      "requested_correction": "Defer obtaining the weapon name until the bridge needs a mounted record, preferably only when tracing requires it.",
      "requested_evidence": "An observer regression showing an unrelated shooter requires no weapon-name access while a mounted trace retains its weapon identity.",
      "title": "Avoid eager weapon-name reads for unrelated ranged attacks",
      "trigger": "An on-foot shooter or another unrelated actor makes a provoking ranged weapon attack."
    },
    {
      "acceptance_ids": [
        "KI05B2"
      ],
      "actual": "The new installed-cast comparison reduces each instruction to its opcode, member name and label count. It omits branch destinations, exact member identity, other operands and exception markers, although the neighboring ranged checks already compare those properties.",
      "basis": {
        "consequence": "A future unintended change to a branch target or another operand could pass this particular installed-method comparison.",
        "evidence": "Names at lines 758-760 compared with SameOperand, SameBlocks and Test-Sites earlier in the same script. The current production rewrite itself changes only the two intended call instructions.",
        "kind": "follow_up",
        "origin": "first_review",
        "origin_rationale": "The first review examined how the installed-method test might pass despite a change outside its intended rewrite.",
        "reference": "Cast transpiler contract precision",
        "related_to": []
      },
      "blocking_rationale": "The production shape checks and successful behavioral scenarios support the current implementation. This is an opportunity to strengthen future regression detection.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The installed-method comparison should distinguish the two permitted replacements from any unintended operand or control-flow change.",
      "id": "R1-F3",
      "location": {
        "file": "scripts/Test-MountedRangedProvocationNativeContract.ps1",
        "line": 758
      },
      "priority": "P3",
      "requested_correction": "Reuse the script's operand, branch and exception-marker comparisons for the two in-place cast replacements.",
      "requested_evidence": "Show that a changed branch destination or unrelated operand fails the comparison while the intended installed rewrite passes.",
      "title": "Strengthen the installed cast instruction comparison",
      "trigger": "A later transpiler edit preserves opcode names and label counts while changing an unrelated operand or branch destination."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmc-codex-kmc-ki2-05-casting-20270101101751-3845-r01-cc6bc5",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "A mounted caster threatened only at the animal now enters the game's defensive-casting check. A failed defense produces the native reaction and concentration sequence, with the observed slot and action costs matching the foot controls. Eligible enemies react once per queued provocation, while an ineligible first enemy spends nothing. The interrupted-refresh cases fall back to native behavior and recover. No engagement-list entries or additional ray-only provocation were introduced.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Review the documented limits for an unseen animal, Counterstrike and Spellbreaker at mount-only reach, and the intentionally omitted second ray provocation. Any change to the ray rule requires a separate owner decision.",
      "Judge live gameplay acceptance and decide whether to integrate or publish the draft."
    ],
    "scope_reviewed": "KI05B1 through KI05B4, including cast eligibility, defensive and concentration outcomes, resource ownership, mixed provocation ordering, sight and reach controls, interrupted refreshes and foreign vetoes. Examined the adjacent bow and ray handlers, engagement cache and queue cleanup, pair identity, leaving-reach suppression, forced opportunities, command and charge boundaries, and offline harness. Checked specifically whether stale state could add a reaction, whether the bow could conceal a missing cast contribution, and whether an intentional ray exclusion might be mistaken for a regression. The mixed arrow case can pass on the baseline, but the spell-only controls independently establish the correction.",
    "unresolved_questions": [
      "Whether an ordinary installed configuration can produce the documented foreign queue-veto ordering or the five historical callback sequences remains unestablished."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
