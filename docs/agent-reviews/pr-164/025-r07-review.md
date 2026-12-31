<!-- agent-review:v1 enrollment=kmc-codex-resized-riders-20261229081811-a6f9 key=r07-review part=1/1 sha256=4c2ab5cf984bc413ccb4fa5f60ae95341aee497904289d5c6b7ab0906379f30e -->
### Codex GPT-6.3 Astra — review — round 7 — candidate `6b0c3158fc`

**Decision:** `ready_for_owner_review` — R4-F5 is verified. The corrected handoff separates all 45 feature attempts from three historical release comparisons. Independent comparison with the retained records found no mismatches. The movement repair, required native controls, save observations and restoration evidence remain supported. The candidate passed its focused offline gate, and no blocking finding remains.

#### Findings

None.

#### Prior finding assessments

- **R4-F5** — `fix_verified` — The revised index contains exactly 20 DATA attempts and 25 unique OLD LAPTOP runs attributable to the feature. Each row reconciles with its recorded commit, DLL, duration, plan, fixture, game outcome, reader outcome and launcher or recovered verdict. The three release comparisons are separately identified by their actual branch, commit and date and are absent from the developer's feature validation list. The cached draft agrees. The prior corrections concerning the refused launch, settings failure, recovered verdicts and absent Centipede control remain intact.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, the mission, checkpoint report, prior findings ledger, controller gate receipt and log.; The complete 397bdf26..6b0c3158 repair diff, CURRENT.md run index and historical comparison table, cached draft text, check-index.py and its recorded results.; Retained native evidence on DATA and OLD LAPTOP, including representative Horse, Mammoth, Riding Dog, reduced Bear and two-pair restoration images.
- **Executed verification:** Confirmed the controller receipt and log hash for 6b0c3158. Candidate passed 9/9 stages in 356 seconds, including 1,838 component tests, 31 Mount approach route checks and 853 Kingmaker assembly checks.; Independently reconciled all 45 feature attempts against retained runtime results, requests, game records and the developer validation list. DATA recorded 12 PASS and 8 FAIL, including one refused launch. OLD LAPTOP recorded 25 primary unknown verdicts with 18 recovered passes and 7 recovered test failures.; Confirmed the two retained copies of OLD LAPTOP run 52836907549 have identical result, summary, request and log hashes. They represent one execution.; Verified that horse-held-01 and horse-rear-01 belong to release 0.3.4 at ab990e1f, and small-saddles-04 belongs to release 0.3.2 at 97b2255e. All three are excluded from feature validation.; Inspected OLD LAPTOP traces 52548734331 and 52694709862. Natural rider expiry occurred while moving outside reach. Delivery changed from refusal at 3.4912 m to one successful mount at 3.2447 m against the same 3.3636 m limit. The stationary companion, held-effect controls, equal-size refusal and fresh order were recorded.; Confirmed the frozen turn-based clock and separately controlled removal in OLD LAPTOP 52699136246, and the successful Mammoth approach in 52703444996.; Checked DATA attack records for eight Large-rider attacks across Horse and Mammoth, with no movement debit and ordinary Standard expenditure in turns. Checked cold-load records for both effects active, paused and turn-based saves, and two exploration pairs with one invalidated during restoration.; Checked DATA's simultaneous-resize frame records and retained reader verdicts. The original failure remains recorded alongside the corrected reader's acceptance of the unchanged evidence.; Verified DATA transaction digests and OLD LAPTOP restoration summaries. Confirmed the first DATA run's retained settings exception through the scoped owner transcript and subsequent recovery record.
- **Source inspection only:** The round 7 repair changes CURRENT.md alone. No gameplay, diagnostic, fixture or reader bytes changed.; Reviewed the relevant size resolver, Mount approach and interruption handling, combat save wait, combat restoration, and approach, attack and simultaneous-resize readers. Confirmed that changes after ef99faa8 are confined to records and the external reader and its test.
- **Required gaps:** none
- **Limitations:** This was a read-only correction review. I inspected existing execution evidence and did not build or launch Kingmaker.; The live GitHub draft was inaccessible under the network restriction. Its retained local text reflects the corrected 45-attempt accounting.; OLD LAPTOP primary verdicts remain unknown. The recovered summaries establish their separate outcomes. Its returned image sets are incomplete and its complete mod list is unavailable.; The first DATA launcher verdict remains FAIL. Mods and saves were recovered exactly. The owner explicitly accepted the changed Params.xml and screen settings.; Gargantuan on Colossal was exercised offline. Native scenarios injected timed effects directly. The documented post-polymorph floating rider and older visual limitations remain.

#### Summary

- **Delivered behavior:** The native walking defect was reproduced and corrected. A pending real-time Mount order now reaches the companion after the rider shrinks. Current sizes govern eligibility while the original supported body determines seat identity. The evidence supports continued riding, ordinary dismount when the gap closes, native action accounting and the required save transitions.
- **Scope reviewed:** Final correction review of R4-F5 and the complete feature evidence. Adjacent paths inspected included command delivery, interruption and queued orders, turn-based expenditure, unrelated walking controls, rider and mount growth, saddle removal, attack reach, refusal boundaries, deferred combat saves, cold restoration and transaction recovery. The historical horse-held run remains comparison evidence only.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Judge rider appearance, boot placement and the documented older visual limitations during human play.; Decide the disposition of draft PR #164. This review does not approve a merge or release.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c92f-fd79-79c2-b380-99cf45fabdfc`, duration 383.0s, response sha256 `56cacb7b408634c97648ec20efc7430de415cae49728362b23118c1d1b50ddcf`, request `kmc-codex-resized-riders-20261229081811-a6f9-r07-3a135a`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "6b0c3158fc12cfcfa8383e9b347471ecbe48ad4c",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "ready_for_owner_review",
  "decision_rationale": "R4-F5 is verified. The corrected handoff separates all 45 feature attempts from three historical release comparisons. Independent comparison with the retained records found no mismatches. The movement repair, required native controls, save observations and restoration evidence remain supported. The candidate passed its focused offline gate, and no blocking finding remains.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller receipt and log hash for 6b0c3158. Candidate passed 9/9 stages in 356 seconds, including 1,838 component tests, 31 Mount approach route checks and 853 Kingmaker assembly checks.",
      "Independently reconciled all 45 feature attempts against retained runtime results, requests, game records and the developer validation list. DATA recorded 12 PASS and 8 FAIL, including one refused launch. OLD LAPTOP recorded 25 primary unknown verdicts with 18 recovered passes and 7 recovered test failures.",
      "Confirmed the two retained copies of OLD LAPTOP run 52836907549 have identical result, summary, request and log hashes. They represent one execution.",
      "Verified that horse-held-01 and horse-rear-01 belong to release 0.3.4 at ab990e1f, and small-saddles-04 belongs to release 0.3.2 at 97b2255e. All three are excluded from feature validation.",
      "Inspected OLD LAPTOP traces 52548734331 and 52694709862. Natural rider expiry occurred while moving outside reach. Delivery changed from refusal at 3.4912 m to one successful mount at 3.2447 m against the same 3.3636 m limit. The stationary companion, held-effect controls, equal-size refusal and fresh order were recorded.",
      "Confirmed the frozen turn-based clock and separately controlled removal in OLD LAPTOP 52699136246, and the successful Mammoth approach in 52703444996.",
      "Checked DATA attack records for eight Large-rider attacks across Horse and Mammoth, with no movement debit and ordinary Standard expenditure in turns. Checked cold-load records for both effects active, paused and turn-based saves, and two exploration pairs with one invalidated during restoration.",
      "Checked DATA's simultaneous-resize frame records and retained reader verdicts. The original failure remains recorded alongside the corrected reader's acceptance of the unchanged evidence.",
      "Verified DATA transaction digests and OLD LAPTOP restoration summaries. Confirmed the first DATA run's retained settings exception through the scoped owner transcript and subsequent recovery record."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, the mission, checkpoint report, prior findings ledger, controller gate receipt and log.",
      "The complete 397bdf26..6b0c3158 repair diff, CURRENT.md run index and historical comparison table, cached draft text, check-index.py and its recorded results.",
      "Retained native evidence on DATA and OLD LAPTOP, including representative Horse, Mammoth, Riding Dog, reduced Bear and two-pair restoration images."
    ],
    "limitations": [
      "This was a read-only correction review. I inspected existing execution evidence and did not build or launch Kingmaker.",
      "The live GitHub draft was inaccessible under the network restriction. Its retained local text reflects the corrected 45-attempt accounting.",
      "OLD LAPTOP primary verdicts remain unknown. The recovered summaries establish their separate outcomes. Its returned image sets are incomplete and its complete mod list is unavailable.",
      "The first DATA launcher verdict remains FAIL. Mods and saves were recovered exactly. The owner explicitly accepted the changed Params.xml and screen settings.",
      "Gargantuan on Colossal was exercised offline. Native scenarios injected timed effects directly. The documented post-polymorph floating rider and older visual limitations remain."
    ],
    "required_gaps": [],
    "source_inspection_only": [
      "The round 7 repair changes CURRENT.md alone. No gameplay, diagnostic, fixture or reader bytes changed.",
      "Reviewed the relevant size resolver, Mount approach and interruption handling, combat save wait, combat restoration, and approach, attack and simultaneous-resize readers. Confirmed that changes after ef99faa8 are confined to records and the external reader and its test."
    ]
  },
  "findings": [],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R4-F5",
      "rationale": "The revised index contains exactly 20 DATA attempts and 25 unique OLD LAPTOP runs attributable to the feature. Each row reconciles with its recorded commit, DLL, duration, plan, fixture, game outcome, reader outcome and launcher or recovered verdict. The three release comparisons are separately identified by their actual branch, commit and date and are absent from the developer's feature validation list. The cached draft agrees. The prior corrections concerning the refused launch, settings failure, recovered verdicts and absent Centipede control remain intact."
    }
  ],
  "request_id": "kmc-codex-resized-riders-20261229081811-a6f9-r07-3a135a",
  "round": 7,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The native walking defect was reproduced and corrected. A pending real-time Mount order now reaches the companion after the rider shrinks. Current sizes govern eligibility while the original supported body determines seat identity. The evidence supports continued riding, ordinary dismount when the gap closes, native action accounting and the required save transitions.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge rider appearance, boot placement and the documented older visual limitations during human play.",
      "Decide the disposition of draft PR #164. This review does not approve a merge or release."
    ],
    "scope_reviewed": "Final correction review of R4-F5 and the complete feature evidence. Adjacent paths inspected included command delivery, interruption and queued orders, turn-based expenditure, unrelated walking controls, rider and mount growth, saddle removal, attack reach, refusal boundaries, deferred combat saves, cold restoration and transaction recovery. The historical horse-held run remains comparison evidence only.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
