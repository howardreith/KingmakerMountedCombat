<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-05-leaving-20261231180041-c267 key=r02-review part=1/1 sha256=2f8f99b6f61032a8ed501aea31dba1ba17c63cb028b8997a4a380042df76e2e6 -->
### Codex GPT-6.3 Astra — review — round 2 — candidate `0634e6281d`

**Decision:** `changes_required` — The crossing correction, ordered retreats and multi-actor suppression evidence are verified. KI05A3 remains incomplete because the offline feature assembled by the fixture has no independent verification against the shipped Combat Reflexes grant.

## Continuation for Claude

Close R1-F3 by establishing that the offline feature represents the relevant Kingmaker 2.1.7b Combat Reflexes entitlement and eligibility. A bounded inspection of the installed feat's relevant components and their native contracts can establish this without a broad gameplay campaign. Retain the existing matched controls, observed allowances, individual payments and two-partner result. If the verified contract differs from the fixture, correct the fixture and repeat the affected checks. Preserve the veto-only implementation and the current rule permitting two independently legal provocations. Keep the work within the leaving child, existing authorization and validation budget.

#### Findings

**R1-F3** · P1 · evidence_gap · blocks readiness — The constructed Combat Reflexes grant still lacks verification against the shipped feat
- Location: `tests/MountedInteractions/Leaving.cs:79`; acceptance: KI05A3, KI05A4
- Basis: `required_evidence` — KI05A3,evidence:source:docs/LEAVING-REACH.md,evidence:source:docs/evidence/known-issues-2/leaving-reach-now.txt; origin: new_evidence (The repair replaces the direct remaining-count injection with a stat-derived feature and genuine native replenishment. Its newly supplied documentation establishes that the required equivalence to the shipped feature was never checked, leaving the original entitlement obligation open.)
- Consequence: The scenarios can pass with a working three-reaction feature even if the installed feat establishes a different allowance or additional relevant eligibility conditions. They establish payment behavior for the constructed configuration, leaving the named feat comparison incomplete.
- Evidence: Leaving.cs:77-86 constructs the grant. GameWorld.cs:322-341 and 424-432 establish that Find and Shipped use a synthetic library. Stock.cs:44-82 does not populate the shipped Combat Reflexes definition. docs/LEAVING-REACH.md:46 acknowledges the missing inspection. Gate lines 2250-2271 demonstrate the resulting balances and attacks, while step-tb.json supplies only the historical fact identity.
- Trigger: The comparisons labelled reflexes run with the fixture-created feature, including the foe making independent attacks against rider and mount in turns.
- Expected: The feat configuration is either exercised from the shipped definition or independently verified to reproduce its effective eligibility and per-round allowance for the tested actors.
- Actual: Reflexes creates a BlueprintFeature in the fixture's private library under the Combat Reflexes GUID and supplies its own DerivativeStatBonus mapping Dexterity to AttackOfOpportunityCount. Native code calculates and spends the resulting allowance correctly. The handoff explicitly says the shipped feat's contents were never inspected or exercised. The configured feature's equivalence therefore remains unverified.
- Why it blocks / does not: The owner explicitly requires comparison with and without Combat Reflexes. R1-F3 allowed a contract-verified offline representation. A real game component configured by the test itself establishes its own behavior but supplies no independent verification of the named feat's contract.
- Requested correction: Verify the relevant installed Combat Reflexes grant and eligibility contract against the offline representation, or exercise the shipped feat directly. Preserve the established native replenishment and payment paths. Correct and repeat the affected comparisons if the verified contract differs.
- Requested evidence: Provide version-bound installed-contract observations identifying the relevant feat components, stat mapping and eligibility, or equivalent direct feat evidence. Connect that evidence to the observed starting allowance, native first-reaction cooldown and spending, including the existing single-reaction, real-time and two-partner turn-based controls.

**R2-F1** · P3 · optional_polish · non-blocking — The evidence summary overstates the detail recorded for every case
- Location: `docs/LEAVING-REACH.md:37`; acceptance: KI05A4
- Basis: `follow_up` — Evidence summary precision; origin: new_evidence (The new handoff and evidence-file introduction describe the expanded measurements more broadly than the actual retained output.)
- Consequence: Readers can overestimate the coverage of the retained measurements and mistake the exhausted-budget control for an independently eligible refusal.
- Evidence: docs/LEAVING-REACH.md:37-41 and leaving-reach-now.txt:2, 124-139 and 218-255. The detailed second-pair and three-reaction controls do establish the requested eligible refusals.
- Trigger: A reader uses the handoff to determine which scenarios independently establish a veto with reactions available.
- Expected: The evidence description distinguishes detailed cases from aggregate sweeps and identifies which refusals occurred with reactions available.
- Actual: The handoff says the refused rider still had a reaction and that every loss has detailed positions, balances, outcomes and refusals. The single-reaction two-foe control records zero reactions left at refusal. The sweeps are aggregate summaries, and RidesOff records payments and attacks without detailed crossing positions.
- Why it blocks / does not: The necessary multi-actor observations are present and distinguish the exhausted control from the eligible refusals. Narrowing the prose requires no additional gameplay evidence.
- Requested correction: Qualify the handoff and evidence-file introduction to describe the recorded detail accurately. Identify the single-reaction case as an exhausted-budget control.
- Requested evidence: Check the revised summary against the existing retained output. No rerun is needed for this clarification.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — The direction threshold is removed. The adapter asks native reach at the two alternative positions and vetoes only when neither ordering yields a target crossing. Gate lines 2046-2062 show the shallow crossing spending one reaction and the small outward step preserving one. The component cases cover the original geometry, and both weapon sweeps retain 22 qualifying exits out of 32 retreat configurations.
- **R1-F2** — `fix_verified` — Retreats sends UnitMoveTo through Table.Send and the game's movement controller. Gate lines 2172-2249 show ordered movement, effective reach, before and after positions, engagement loss, individual outcomes and spending in both modes and on foot. The simultaneous spear turn also records movement across the boundary with both legitimate reactions paid.
- **R1-F3** — `fix_rejected` — The repair successfully removes assigned remaining counts from the feat comparisons and verifies native capacity, replenishment and individual spending. The resulting three-reaction configuration is genuine game-stat behavior. Its equivalence to the shipped Combat Reflexes feature remains unsupported, as the new handoff expressly acknowledges.
- **R1-F4** — `fix_verified` — Gate lines 2148-2171 record both deciding crossings, relevant starting and ending balances, resolved misses and actor-specific veto reasons. The second rider retains one reaction, the three-reaction rider retains two, and the single-reaction control explicitly records zero. The eligible cases assert the refusal and remaining budget, so absence of an attack alone cannot pass them.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, current handoff context, enrolled mission, developer report, prior findings and controller evidence.; The complete repair from 4375bc17d69f3fc07af0f042a94839ac2630cb38, relevant feature changes and the baseline and candidate evidence files.; MountedLeavingPolicy, MountedMotionRecord, MountedLeavingAdapter, Leaving.cs, MountedLeavingTests and the focused scenario wrapper.; The engagement and movement hooks, attack-path harness, game-world fixture, scenario runner, turn advancement, weapon setup, synthetic blueprint library and historical step-tb Combat Reflexes fixture.
- **Executed verification:** Verified snapshot HEAD, mission SHA-256, repair diff and clean git diff --check results.; Verified the controller's focused receipt and independently matched its log SHA-256. The clean candidate passed Candidate with Test-LeavingScenarios.ps1 in 465.8 seconds, 9 stages passed and 0 failed. Release DLL SHA-256 bea53cdfbc3b3bc877d03e756464c9af0233a764886a4a0dafb85552f8c7a5fa.; The offline development-machine gate recorded 1,843 component passes, 40 leaving scenarios passed and 0 failed, and 853 Kingmaker assembly-contract passes. The scenario log identifies the exact candidate with zero changed scenario files.; Compared all 252 retained candidate scenario and measurement lines against the controller log after removing presentation formatting. They match. The baseline and candidate records contain the same 40 scenario names and 42 detailed reach-loss measurements.; Confirmed nine order-driven retreat cases, including 14 movement observations under a walk order. The focused log records 40 individual reaction events with 11 hits and 29 misses outside the aggregate sweeps.
- **Source inspection only:** The new policy preserves the native affirmative decision whenever either ordering of movement and rotation produces a crossing. The existing postfix skips simulated and negative answers and retains native authority on exceptions.; The no-feat and constructed-feature scenarios observe native per-round and remaining balances. The real-time setup waits for cooldown expiry. The supplied measurements do not separately record the cooldown after first spending.; The historical step-tb plan identifies the same Combat Reflexes GUID, but its reader does not establish the feat's component configuration or exact allowance.
- **Required gaps:** KI05A3 lacks an independent link between the fixture's constructed Dexterity-derived reaction feature and the shipped Combat Reflexes entitlement and relevant eligibility rules.
- **Limitations:** This review was read-only. No build, game launch, installation or network operation was performed by the reviewer. The controller evidence is offline. Its log identifies the local development checkout but does not independently identify the host machine.; The foreground transcript was withheld. The separately reported Test-LeavingReachPlan, Test-CrowdedReaction and attack-path harness runs, and the reported four failures on the round-one DLL, have no supplied execution receipts.; The committed baseline record identifies c24da019 and DLL SHA-256 30690a9244d54c0e5774b3e4fb97ccdeaf008f91733bdf9f69f8c36dd71a1c16, with 29 passes and 11 failures. No independent baseline controller receipt was supplied.; The offline fixture uses controlled ground, synthetic weapon blueprints and direct animal heading changes. Actual crowded-command rotation, a running game and Proper Flanking 2 behavior remain unverified.

#### Summary

- **Delivered behavior:** The draft distinguishes rotation-only reach loss from a foe's own crossing, preserves legitimate ordered retreat reactions and records independent spending and multi-actor vetoes. Three prior findings are verified. The named Combat Reflexes comparison still needs contract evidence.
- **Scope reviewed:** KI05A1 through KI05A4, focusing on the round-one repair, engagement history and veto ordering, rider synchronization, ordered movement and on-foot controls, native reaction allowances, multiple enemies and pairs, fixture construction, result filtering and candidate-bound evidence.
- **Pending later-phase work:** none
- **Unresolved questions:** Does the constructed Dexterity-derived feature reproduce the shipped Kingmaker 2.1.7b Combat Reflexes entitlement and all eligibility conditions relevant to these comparisons?
- **Remaining owner review:** Review the documented simultaneous-turn outcome when the turn loses reach before the foe's own step crosses it.; The current independent rider and mount provocations remain intact. Any change to once-per-pair behavior remains an owner decision.; Integration, publication and human gameplay acceptance remain with the owner.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d0a2-a69d-79f3-b112-be031da52409`, duration 457.5s, response sha256 `5e6da26331e06adec1fe696e01a3aa59f52a6a9dc6e0d66b05d607cbcb2ebb64`, request `kmc-codex-kmc-ki2-05-leaving-20261231180041-c267-r02-6cfdf7`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "0634e6281df7f4de8815bdc6c0ecb22741cb5e02",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The crossing correction, ordered retreats and multi-actor suppression evidence are verified. KI05A3 remains incomplete because the offline feature assembled by the fixture has no independent verification against the shipped Combat Reflexes grant.\n\n## Continuation for Claude\n\nClose R1-F3 by establishing that the offline feature represents the relevant Kingmaker 2.1.7b Combat Reflexes entitlement and eligibility. A bounded inspection of the installed feat's relevant components and their native contracts can establish this without a broad gameplay campaign. Retain the existing matched controls, observed allowances, individual payments and two-partner result. If the verified contract differs from the fixture, correct the fixture and repeat the affected checks. Preserve the veto-only implementation and the current rule permitting two independently legal provocations. Keep the work within the leaving child, existing authorization and validation budget.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified snapshot HEAD, mission SHA-256, repair diff and clean git diff --check results.",
      "Verified the controller's focused receipt and independently matched its log SHA-256. The clean candidate passed Candidate with Test-LeavingScenarios.ps1 in 465.8 seconds, 9 stages passed and 0 failed. Release DLL SHA-256 bea53cdfbc3b3bc877d03e756464c9af0233a764886a4a0dafb85552f8c7a5fa.",
      "The offline development-machine gate recorded 1,843 component passes, 40 leaving scenarios passed and 0 failed, and 853 Kingmaker assembly-contract passes. The scenario log identifies the exact candidate with zero changed scenario files.",
      "Compared all 252 retained candidate scenario and measurement lines against the controller log after removing presentation formatting. They match. The baseline and candidate records contain the same 40 scenario names and 42 detailed reach-loss measurements.",
      "Confirmed nine order-driven retreat cases, including 14 movement observations under a walk order. The focused log records 40 individual reaction events with 11 hits and 29 misses outside the aggregate sweeps."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, current handoff context, enrolled mission, developer report, prior findings and controller evidence.",
      "The complete repair from 4375bc17d69f3fc07af0f042a94839ac2630cb38, relevant feature changes and the baseline and candidate evidence files.",
      "MountedLeavingPolicy, MountedMotionRecord, MountedLeavingAdapter, Leaving.cs, MountedLeavingTests and the focused scenario wrapper.",
      "The engagement and movement hooks, attack-path harness, game-world fixture, scenario runner, turn advancement, weapon setup, synthetic blueprint library and historical step-tb Combat Reflexes fixture."
    ],
    "limitations": [
      "This review was read-only. No build, game launch, installation or network operation was performed by the reviewer. The controller evidence is offline. Its log identifies the local development checkout but does not independently identify the host machine.",
      "The foreground transcript was withheld. The separately reported Test-LeavingReachPlan, Test-CrowdedReaction and attack-path harness runs, and the reported four failures on the round-one DLL, have no supplied execution receipts.",
      "The committed baseline record identifies c24da019 and DLL SHA-256 30690a9244d54c0e5774b3e4fb97ccdeaf008f91733bdf9f69f8c36dd71a1c16, with 29 passes and 11 failures. No independent baseline controller receipt was supplied.",
      "The offline fixture uses controlled ground, synthetic weapon blueprints and direct animal heading changes. Actual crowded-command rotation, a running game and Proper Flanking 2 behavior remain unverified."
    ],
    "required_gaps": [
      "KI05A3 lacks an independent link between the fixture's constructed Dexterity-derived reaction feature and the shipped Combat Reflexes entitlement and relevant eligibility rules."
    ],
    "source_inspection_only": [
      "The new policy preserves the native affirmative decision whenever either ordering of movement and rotation produces a crossing. The existing postfix skips simulated and negative answers and retains native authority on exceptions.",
      "The no-feat and constructed-feature scenarios observe native per-round and remaining balances. The real-time setup waits for cooldown expiry. The supplied measurements do not separately record the cooldown after first spending.",
      "The historical step-tb plan identifies the same Combat Reflexes GUID, but its reader does not establish the feat's component configuration or exact allowance."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "KI05A3",
        "KI05A4"
      ],
      "actual": "Reflexes creates a BlueprintFeature in the fixture's private library under the Combat Reflexes GUID and supplies its own DerivativeStatBonus mapping Dexterity to AttackOfOpportunityCount. Native code calculates and spends the resulting allowance correctly. The handoff explicitly says the shipped feat's contents were never inspected or exercised. The configured feature's equivalence therefore remains unverified.",
      "basis": {
        "consequence": "The scenarios can pass with a working three-reaction feature even if the installed feat establishes a different allowance or additional relevant eligibility conditions. They establish payment behavior for the constructed configuration, leaving the named feat comparison incomplete.",
        "evidence": "Leaving.cs:77-86 constructs the grant. GameWorld.cs:322-341 and 424-432 establish that Find and Shipped use a synthetic library. Stock.cs:44-82 does not populate the shipped Combat Reflexes definition. docs/LEAVING-REACH.md:46 acknowledges the missing inspection. Gate lines 2250-2271 demonstrate the resulting balances and attacks, while step-tb.json supplies only the historical fact identity.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The repair replaces the direct remaining-count injection with a stat-derived feature and genuine native replenishment. Its newly supplied documentation establishes that the required equivalence to the shipped feature was never checked, leaving the original entitlement obligation open.",
        "reference": "KI05A3,evidence:source:docs/LEAVING-REACH.md,evidence:source:docs/evidence/known-issues-2/leaving-reach-now.txt",
        "related_to": []
      },
      "blocking_rationale": "The owner explicitly requires comparison with and without Combat Reflexes. R1-F3 allowed a contract-verified offline representation. A real game component configured by the test itself establishes its own behavior but supplies no independent verification of the named feat's contract.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The feat configuration is either exercised from the shipped definition or independently verified to reproduce its effective eligibility and per-round allowance for the tested actors.",
      "id": "R1-F3",
      "location": {
        "file": "tests/MountedInteractions/Leaving.cs",
        "line": 79
      },
      "priority": "P1",
      "requested_correction": "Verify the relevant installed Combat Reflexes grant and eligibility contract against the offline representation, or exercise the shipped feat directly. Preserve the established native replenishment and payment paths. Correct and repeat the affected comparisons if the verified contract differs.",
      "requested_evidence": "Provide version-bound installed-contract observations identifying the relevant feat components, stat mapping and eligibility, or equivalent direct feat evidence. Connect that evidence to the observed starting allowance, native first-reaction cooldown and spending, including the existing single-reaction, real-time and two-partner turn-based controls.",
      "title": "The constructed Combat Reflexes grant still lacks verification against the shipped feat",
      "trigger": "The comparisons labelled reflexes run with the fixture-created feature, including the foe making independent attacks against rider and mount in turns."
    },
    {
      "acceptance_ids": [
        "KI05A4"
      ],
      "actual": "The handoff says the refused rider still had a reaction and that every loss has detailed positions, balances, outcomes and refusals. The single-reaction two-foe control records zero reactions left at refusal. The sweeps are aggregate summaries, and RidesOff records payments and attacks without detailed crossing positions.",
      "basis": {
        "consequence": "Readers can overestimate the coverage of the retained measurements and mistake the exhausted-budget control for an independently eligible refusal.",
        "evidence": "docs/LEAVING-REACH.md:37-41 and leaving-reach-now.txt:2, 124-139 and 218-255. The detailed second-pair and three-reaction controls do establish the requested eligible refusals.",
        "kind": "follow_up",
        "origin": "new_evidence",
        "origin_rationale": "The new handoff and evidence-file introduction describe the expanded measurements more broadly than the actual retained output.",
        "reference": "Evidence summary precision",
        "related_to": []
      },
      "blocking_rationale": "The necessary multi-actor observations are present and distinguish the exhausted control from the eligible refusals. Narrowing the prose requires no additional gameplay evidence.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The evidence description distinguishes detailed cases from aggregate sweeps and identifies which refusals occurred with reactions available.",
      "id": "R2-F1",
      "location": {
        "file": "docs/LEAVING-REACH.md",
        "line": 37
      },
      "priority": "P3",
      "requested_correction": "Qualify the handoff and evidence-file introduction to describe the recorded detail accurately. Identify the single-reaction case as an exhausted-budget control.",
      "requested_evidence": "Check the revised summary against the existing retained output. No rerun is needed for this clarification.",
      "title": "The evidence summary overstates the detail recorded for every case",
      "trigger": "A reader uses the handoff to determine which scenarios independently establish a veto with reactions available."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "The direction threshold is removed. The adapter asks native reach at the two alternative positions and vetoes only when neither ordering yields a target crossing. Gate lines 2046-2062 show the shallow crossing spending one reaction and the small outward step preserving one. The component cases cover the original geometry, and both weapon sweeps retain 22 qualifying exits out of 32 retreat configurations."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F2",
      "rationale": "Retreats sends UnitMoveTo through Table.Send and the game's movement controller. Gate lines 2172-2249 show ordered movement, effective reach, before and after positions, engagement loss, individual outcomes and spending in both modes and on foot. The simultaneous spear turn also records movement across the boundary with both legitimate reactions paid."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F3",
      "rationale": "The repair successfully removes assigned remaining counts from the feat comparisons and verifies native capacity, replenishment and individual spending. The resulting three-reaction configuration is genuine game-stat behavior. Its equivalence to the shipped Combat Reflexes feature remains unsupported, as the new handoff expressly acknowledges."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "Gate lines 2148-2171 record both deciding crossings, relevant starting and ending balances, resolved misses and actor-specific veto reasons. The second rider retains one reaction, the three-reaction rider retains two, and the single-reaction control explicitly records zero. The eligible cases assert the refusal and remaining budget, so absence of an attack alone cannot pass them."
    }
  ],
  "request_id": "kmc-codex-kmc-ki2-05-leaving-20261231180041-c267-r02-6cfdf7",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The draft distinguishes rotation-only reach loss from a foe's own crossing, preserves legitimate ordered retreat reactions and records independent spending and multi-actor vetoes. Three prior findings are verified. The named Combat Reflexes comparison still needs contract evidence.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Review the documented simultaneous-turn outcome when the turn loses reach before the foe's own step crosses it.",
      "The current independent rider and mount provocations remain intact. Any change to once-per-pair behavior remains an owner decision.",
      "Integration, publication and human gameplay acceptance remain with the owner."
    ],
    "scope_reviewed": "KI05A1 through KI05A4, focusing on the round-one repair, engagement history and veto ordering, rider synchronization, ordered movement and on-foot controls, native reaction allowances, multiple enemies and pairs, fixture construction, result filtering and candidate-bound evidence.",
    "unresolved_questions": [
      "Does the constructed Dexterity-derived feature reproduce the shipped Kingmaker 2.1.7b Combat Reflexes entitlement and all eligibility conditions relevant to these comparisons?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
