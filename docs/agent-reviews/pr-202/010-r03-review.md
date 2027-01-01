<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-05-leaving-20261231180041-c267 key=r03-review part=1/1 sha256=05775955bd42ed524681d504b1816b8ffbfd8909007144ad1655f84a52e5ffbc -->
### Codex GPT-6.3 Astra — review — round 3 — candidate `671e158a0a`

**Decision:** `ready_for_owner_review` — Both pending repairs are verified. The installed Combat Reflexes contract now supports the offline representation, and the candidate-bound scenarios demonstrate the intended reaction payments and independent provocations. The revised handoff accurately distinguishes eligible refusals from the exhausted-budget control. One minor documentation clarification remains. No finding blocks owner review.

#### Findings

**R3-F1** · P3 · optional_polish · non-blocking — Clarify which actors have explicitly configured Dexterity 14
- Location: `docs/evidence/known-issues-2/combat-reflexes-contract.txt:14`; acceptance: KI05A3
- Basis: `follow_up` — evidence:source:docs/evidence/known-issues-2/combat-reflexes-contract.txt; origin: new_evidence (The newly added installed-contract note introduced this qualification about the control's Dexterity.)
- Consequence: A reader could infer that the comparisons held Dexterity constant across both groups. The recorded reaction allowances and payments remain valid.
- Evidence: docs/evidence/known-issues-2/combat-reflexes-contract.txt:14 and tests/MountedInteractions/Leaving.cs:78-90, 202-203, 366-369 and 388-392.
- Trigger: A reader uses the new contract record to determine whether the feat comparison held Dexterity constant.
- Expected: The note distinguishes the explicitly configured Dexterity of the feated actors from the observed one-reaction controls.
- Actual: The contract note refers to a matched control with Dexterity 14 when named that way. Only Reflexes explicitly sets Dexterity to 14, and that same method grants the feat. No retained no-feat scenario names or verifies that Dexterity value.
- Why it blocks / does not: The mission requires with-feat and without-feat payment comparisons. The candidate demonstrates those comparisons, and the installed contract independently establishes the relevant grant.
- Requested correction: Remove the unsupported qualification about the control's Dexterity or identify the specific control that verifies it.
- Requested evidence: A wording check against the existing fixture and retained output is sufficient.

#### Prior finding assessments

- **R1-F3** — `fix_verified` — The new contract identifies Kingmaker 2.1.7b, the asset object, hash, feat GUID and all four components. Leaving.cs:82-89 reproduces the Dexterity-derived allowance with the Feat descriptor, recalculation and pre-initiative condition. The omitted recommendation is a level-up hint. The gate at lines 2070-2114 and 2250-2271 confirms native starting allowances and individual payments. With the feat, the enemy spends one of three reactions in real time and two of three against distinct partners in turns. The single-reaction controls spend exactly one. This resolves the missing installed-contract equivalence.
- **R2-F1** — `fix_verified` — The revised handoff and evidence introduction distinguish detailed cases, aggregate sweeps and the ride-away payment records. Gate lines 2148-2171 confirm that the second rider retained one reaction, the three-reaction rider retained two, and the exhausted control had zero at refusal. The revised description accurately identifies which cases demonstrate a veto with reactions available.

#### Evidence assessment

- **Inspected:** Mission, repository instructions, validation policy, current handoff context, developer report, prior findings ledger and controller evidence.; The four-file repair from 0634e6281df7f4de8815bdc6c0ecb22741cb5e02, including the installed feat contract, reconstructed feature and evidence descriptions.; Retained baseline results, the candidate scenario log, ordered retreat measurements, rotation sweeps, two-foe controls and second-pair observations.
- **Executed verification:** Verified the snapshot HEAD, mission SHA-256, requested repair diff and clean whitespace checks for both the repair and full feature diff.; Verified the controller's focused gate receipt for 671e158a0aa1322b24ce83955e0705aa36983e3a against the recorded log SHA-256. Candidate passed 9 stages with 0 failures in 446.4 seconds, with the worktree unchanged.; Confirmed the offline gate judged DLL SHA-256 bea53cdfbc3b3bc877d03e756464c9af0233a764886a4a0dafb85552f8c7a5fa. All 40 Leaving scenarios passed. All 252 retained scenario and measurement lines match the controller log after removing gate indentation and scenario descriptions.; Confirmed the recorded one-reaction and three-reaction comparisons in both combat modes, including separate turn-based attacks on Rider and Mount and an enemy balance falling from 3 to 1.; Checked that all three evidence links in docs/LEAVING-REACH.md resolve within the snapshot.
- **Source inspection only:** Compared the recorded Kingmaker 2.1.7b feat components and values against Leaving.Reflexes, the private blueprint library and the existing Combat Reflexes fact identity in step-tb.json.; Inspected native replenishment orchestration, reaction and attack observers, successful-case output retention, and the engagement hook's veto-only and exception paths.
- **Required gaps:** none
- **Limitations:** No builds, game launches or installation inspection were performed by this reviewer. The developer identifies the development PC for the offline work. The gate receipt does not independently name the host. No native game run on DATA or OLD LAPTOP is claimed.; The version-bound installed feat observations were available as a contract record. The original proprietary asset and extraction session were unavailable for independent decoding.; The foreground transcript was withheld. The three additional direct script passes and historical failing reruns have no separate controller receipts in this round.; The fixture sets the animal's heading directly. Live crowded-command behavior and Proper Flanking 2 interaction remain untested. The gate records reaction balances without a separate measurement of the first-reaction cooldown duration.

#### Summary

- **Delivered behavior:** The offline scenarios support KI05A1 through KI05A4. Rotation alone produces no free rider strike, genuine exits retain their native reactions, and rider and mount retain independent payments. The installed Combat Reflexes contract supports the tested allowance and eligibility. Multi-actor records distinguish seat-only refusals from exhausted reactions.
- **Scope reviewed:** Round 3 repair and affected KI05A1–KI05A4 behavior. Adjacent paths inspected include GameWorld blueprint registration and combat controllers, Stock.Register, Restart.Install and Meet, Table.TurnOf, Runner measurement retention, the focused scenario wrapper, MountedLeavingAdapter, MountedLeavingPolicy and the engagement and disengagement patches.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Accept the documented gameplay consequence when a turn has already taken a foe out of reach before its step.; Retain the established independent provocations against rider and mount unless a separate gameplay change is desired.; Decide on live playtesting, integration and publication of the draft.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d0dd-fa75-7e03-8a10-2efe70c57c5d`, duration 192.5s, response sha256 `0682cd850e109c311ede0330c8bace7a73fdd3dfee3b5c0d1b58e5a9a08f785b`, request `kmc-codex-kmc-ki2-05-leaving-20261231180041-c267-r03-e4634a`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "671e158a0aa1322b24ce83955e0705aa36983e3a",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "Both pending repairs are verified. The installed Combat Reflexes contract now supports the offline representation, and the candidate-bound scenarios demonstrate the intended reaction payments and independent provocations. The revised handoff accurately distinguishes eligible refusals from the exhausted-budget control. One minor documentation clarification remains. No finding blocks owner review.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the snapshot HEAD, mission SHA-256, requested repair diff and clean whitespace checks for both the repair and full feature diff.",
      "Verified the controller's focused gate receipt for 671e158a0aa1322b24ce83955e0705aa36983e3a against the recorded log SHA-256. Candidate passed 9 stages with 0 failures in 446.4 seconds, with the worktree unchanged.",
      "Confirmed the offline gate judged DLL SHA-256 bea53cdfbc3b3bc877d03e756464c9af0233a764886a4a0dafb85552f8c7a5fa. All 40 Leaving scenarios passed. All 252 retained scenario and measurement lines match the controller log after removing gate indentation and scenario descriptions.",
      "Confirmed the recorded one-reaction and three-reaction comparisons in both combat modes, including separate turn-based attacks on Rider and Mount and an enemy balance falling from 3 to 1.",
      "Checked that all three evidence links in docs/LEAVING-REACH.md resolve within the snapshot."
    ],
    "inspected": [
      "Mission, repository instructions, validation policy, current handoff context, developer report, prior findings ledger and controller evidence.",
      "The four-file repair from 0634e6281df7f4de8815bdc6c0ecb22741cb5e02, including the installed feat contract, reconstructed feature and evidence descriptions.",
      "Retained baseline results, the candidate scenario log, ordered retreat measurements, rotation sweeps, two-foe controls and second-pair observations."
    ],
    "limitations": [
      "No builds, game launches or installation inspection were performed by this reviewer. The developer identifies the development PC for the offline work. The gate receipt does not independently name the host. No native game run on DATA or OLD LAPTOP is claimed.",
      "The version-bound installed feat observations were available as a contract record. The original proprietary asset and extraction session were unavailable for independent decoding.",
      "The foreground transcript was withheld. The three additional direct script passes and historical failing reruns have no separate controller receipts in this round.",
      "The fixture sets the animal's heading directly. Live crowded-command behavior and Proper Flanking 2 interaction remain untested. The gate records reaction balances without a separate measurement of the first-reaction cooldown duration."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "Compared the recorded Kingmaker 2.1.7b feat components and values against Leaving.Reflexes, the private blueprint library and the existing Combat Reflexes fact identity in step-tb.json.",
      "Inspected native replenishment orchestration, reaction and attack observers, successful-case output retention, and the engagement hook's veto-only and exception paths."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "KI05A3"
      ],
      "actual": "The contract note refers to a matched control with Dexterity 14 when named that way. Only Reflexes explicitly sets Dexterity to 14, and that same method grants the feat. No retained no-feat scenario names or verifies that Dexterity value.",
      "basis": {
        "consequence": "A reader could infer that the comparisons held Dexterity constant across both groups. The recorded reaction allowances and payments remain valid.",
        "evidence": "docs/evidence/known-issues-2/combat-reflexes-contract.txt:14 and tests/MountedInteractions/Leaving.cs:78-90, 202-203, 366-369 and 388-392.",
        "kind": "follow_up",
        "origin": "new_evidence",
        "origin_rationale": "The newly added installed-contract note introduced this qualification about the control's Dexterity.",
        "reference": "evidence:source:docs/evidence/known-issues-2/combat-reflexes-contract.txt",
        "related_to": []
      },
      "blocking_rationale": "The mission requires with-feat and without-feat payment comparisons. The candidate demonstrates those comparisons, and the installed contract independently establishes the relevant grant.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The note distinguishes the explicitly configured Dexterity of the feated actors from the observed one-reaction controls.",
      "id": "R3-F1",
      "location": {
        "file": "docs/evidence/known-issues-2/combat-reflexes-contract.txt",
        "line": 14
      },
      "priority": "P3",
      "requested_correction": "Remove the unsupported qualification about the control's Dexterity or identify the specific control that verifies it.",
      "requested_evidence": "A wording check against the existing fixture and retained output is sufficient.",
      "title": "Clarify which actors have explicitly configured Dexterity 14",
      "trigger": "A reader uses the new contract record to determine whether the feat comparison held Dexterity constant."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The new contract identifies Kingmaker 2.1.7b, the asset object, hash, feat GUID and all four components. Leaving.cs:82-89 reproduces the Dexterity-derived allowance with the Feat descriptor, recalculation and pre-initiative condition. The omitted recommendation is a level-up hint. The gate at lines 2070-2114 and 2250-2271 confirms native starting allowances and individual payments. With the feat, the enemy spends one of three reactions in real time and two of three against distinct partners in turns. The single-reaction controls spend exactly one. This resolves the missing installed-contract equivalence."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R2-F1",
      "rationale": "The revised handoff and evidence introduction distinguish detailed cases, aggregate sweeps and the ride-away payment records. Gate lines 2148-2171 confirm that the second rider retained one reaction, the three-reaction rider retained two, and the exhausted control had zero at refusal. The revised description accurately identifies which cases demonstrate a veto with reactions available."
    }
  ],
  "request_id": "kmc-codex-kmc-ki2-05-leaving-20261231180041-c267-r03-e4634a",
  "round": 3,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The offline scenarios support KI05A1 through KI05A4. Rotation alone produces no free rider strike, genuine exits retain their native reactions, and rider and mount retain independent payments. The installed Combat Reflexes contract supports the tested allowance and eligibility. Multi-actor records distinguish seat-only refusals from exhausted reactions.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Accept the documented gameplay consequence when a turn has already taken a foe out of reach before its step.",
      "Retain the established independent provocations against rider and mount unless a separate gameplay change is desired.",
      "Decide on live playtesting, integration and publication of the draft."
    ],
    "scope_reviewed": "Round 3 repair and affected KI05A1\u2013KI05A4 behavior. Adjacent paths inspected include GameWorld blueprint registration and combat controllers, Stock.Register, Restart.Install and Meet, Table.TurnOf, Runner measurement retention, the focused scenario wrapper, MountedLeavingAdapter, MountedLeavingPolicy and the engagement and disengagement patches.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
