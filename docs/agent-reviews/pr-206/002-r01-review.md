<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-09-lion-20261231180107-e51d key=r01-review part=1/1 sha256=68874ae22404dcbe88515756ca5b0d1eb0c86b6283f0be9deee0173eeb814321 -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `0a0fe9a41d`

**Decision:** `changes_required` — The focused offline gate passed, but the shield calculation still permits double subtraction, the supported Call of the Wild comparison is incomplete, and the display and native reaction claims lack sufficient evidence. The reported validation also exceeded the ordinary ceiling and preceded the required independent review.

Continuation for Claude
Correct the recognized shield overlap and verify absolute resolved AC, independent modifiers and accurate Lion attribution. Establish the supported Call of the Wild contracts and complete the requested save comparisons. Supply the existing recovered OLD LAPTOP observations and restoration evidence for the foot-ally run, retaining the original unknown verdict alongside the recovered result. Do not resubmit that unknown run. Account for the validation deviations and use a bounded selection that actually exercises the changed reader. Preserve native action authority, published stacking rules, foreign hooks and installation safeguards. Check the existing workflow allowance and obtain the required independent review before any further authorized live work.

#### Findings

**R1-F1** · P1 · evidence_gap · blocks readiness — The supported Call of the Wild comparison is replaced by incomplete stand-ins
- Location: `scripts/cavalier/CavalierLionProbe.cs:671`; acceptance: KI09A1, KI09A2
- Basis: `required_evidence` — KI09A1,KI09A2,mission; origin: first_review (The first review found that the exact-version and crossed-comparison claims exceed the supplied observations.)
- Consequence: The gate can pass even if the supported mod populates different suppression data, rejects the buff differently or supplies a different penalty source. The requested negative controls under Heart remain unverified.
- Evidence: CavalierLionProbe.cs lines 47–63, 637–682, 694–712, 754 and 882–914. CavalierInstalledOrder.ps1 identifies CallOfTheWild 1.14.4c-2.1 and its binary identity. The confirmed gate executes the stand-ins.
- Trigger: An ally receives Unbreakable Heart from the supported Call of the Wild build, or an attack uses one of its recognized shield-removal effects.
- Expected: Establish the actual supported suppression and penalty contracts. Compare identifiable fear, unrelated and ambiguous saves with Call of the Wild present and absent and Heart active and inactive, observing the die and Charisma effects separately.
- Actual: The probe defines its own UnitPartBuffSuppressSaved and empty RemoveShieldACBonus types, fills the suppression lists directly and substitutes a local shield-loss handler. The foreign save predicate omits the actual frightened outcome. Unrelated and ambiguous saves are exercised outside the foreign Heart fixture. Test-CavalierCotw.ps1 explicitly uses synthetic charge fixtures. No supplied observation binds these assumptions to the supported mod's actual effects.
- Why it blocks / does not: The mission expressly requires exact supported versions and the requested comparisons. Matching locally declared names cannot validate the foreign contract used in production.
- Requested correction: Complete the crossed save cases and verify the adapters against the identified supported dependency using a bounded real-contract fixture or appropriate guarded observations. Record the actual eligibility, modifier sources, dice and suppression outcome. Label synthetic controls accurately.
- Requested evidence: Version-bound observations for the supported Call of the Wild build and matched controls without it, including the unrelated and ambiguous cases under Heart, descriptor-only Charisma, suppressed fright, no additional KMC die on an existing reroll, and actual recognized shield penalty sources.

**R1-F2** · P1 · defect · blocks readiness — The combined shield penalty and Brilliant Energy still subtract a shield twice
- Location: `src/KingmakerMountedCombat/Domain/CavalierLionRules.cs:45`; acceptance: KI09A2
- Basis: `requirement` — KI09A2,mission; origin: first_review (The first review traced a covered combination through the new correction and found that its control shares the erroneous result.)
- Consequence: A qualifying ally can end below its shieldless AC because a single shield was removed twice, changing whether an attack hits. The 512-case check can report zero errors while this persists.
- Evidence: CavalierLionRules.cs lines 43–46, CavalierLion.cs lines 677–687 and 716–725, and MountedShieldService.cs lines 284–335 establish the arithmetic. CavalierLionProbe.cs lines 918–935 checks the near-versus-away difference. SPRINT-05B-LION.md line 132 explicitly leaves the ally's own double removal in place.
- Trigger: A melee attack against an adjacent ally combines a recognized raw shield penalty with Brilliant Energy while the ally already has a shield contribution.
- Expected: For the recognized overlap, remove the effective shield contribution once. A base-10 ally whose only protection is a +1 shield improved to +2 should resolve to 10 when that protection is stripped and bypassed. Preserve independently valid modifiers.
- Actual: LiegeCorrection returns only given when both mechanisms apply. On a base-10 ally with a +1 shield, the Lion adds 1, each removal takes 2 and the correction restores 1. The result is 9. The control without the Lion also resolves to 9, so the new relative assertion accepts the double subtraction. A late stacking shield included in both raw sums has the same exposure.
- Why it blocks / does not: KI09A2 requires preventing double subtraction and inspecting resolved AC. The implementation narrows that obligation to the Lion's incremental value without an owner amendment.
- Requested correction: Account for the actual overlapping shield loss on the covered attack and verify the absolute resolved result. Bound the correction to demonstrated sources, preserve unrelated modifiers and avoid rewriting foreign hooks or general native stacking rules. If the intended scope excludes this remaining overlap, obtain an explicit owner disposition.
- Requested evidence: A failing-before and passing-after absolute AC regression for the +1 example and combinations with a late stacking and nonstacking shield, including the independent modifier's value, single-removal controls and unrecognized-source control.

**R1-F3** · P2 · required_gap · blocks readiness — The feedback comparison can accept incorrect or missing Lion attribution
- Location: `src/KingmakerMountedCombat/Integration/CavalierLion.cs:724`; acceptance: KI09A3
- Basis: `requirement` — KI09A3,mission; origin: first_review (The first review found an unverified display path and a concrete provisional-value attribution that the new arithmetic check cannot distinguish.)
- Consequence: A player can receive misleading attribution for a bonus that the final stacking decision displaced. Missing or incorrect feedback can also pass the current probe.
- Evidence: CavalierLion.cs lines 721–725 retain given.ModValue for energy attacks. CavalierLionProbe.cs lines 119, 871–877 and 924–935 compare arithmetic discrepancies and permit zero matching sources. The developer report acknowledges that the on-screen log was not observed.
- Trigger: A late stronger nonstacking shield displaces the provisional Lion contribution, particularly on an attack that also bypasses shields.
- Expected: Compare the ally's icon, sheet and actual attack-log attribution with the resolved attack. Report the Lion's effective contribution accurately when full, partial, displaced or bypassed, without a lasting stat bonus.
- Actual: The probe reconstructs a sum and accepts equal discrepancies with and without the Lion. It checks for at most one Lion source, without requiring the correct source and amount in every case. Fact.Name is stubbed. The ally's displayed icon and sheet are inferred from temporary modifier cleanup. With a late nonstacking +4 and Brilliant Energy, shown remains the provisional +2 even though the stronger shield leaves no room for the Lion bonus.
- Why it blocks / does not: The required comparison addresses player-visible contextual feedback. Checking temporary-stat cleanup and equal aggregate discrepancies does not establish that feedback.
- Requested correction: Settle feedback against the finished shield calculation and verify the exact KMC source and amount, including when it should be absent or identified as bypassed. Observe the relevant icon, sheet and log outputs or their actual display consumers. Retain contextual-only AC.
- Requested evidence: Matched observations of the ally's icon and sheet before and after an attack, the attack's resolved AC and the displayed KMC entry for full +2, partial +1, stronger late shield and bypass cases. Include assertions that reject a missing, duplicate or incorrectly valued Lion source.

**R1-F4** · P1 · evidence_gap · blocks readiness — The reported OLD LAPTOP reaction and restoration result is not inspectable
- Location: `docs/missions/cavalier/SPRINT-05B-LION.md:192`; acceptance: KI09A4
- Basis: `required_evidence` — KI09A4,exit:1,exit:2; origin: first_review (The first review could confirm the relevant source identity and offline controls but could not inspect the claimed recovered native evidence.)
- Consequence: The review cannot establish the claimed in-game target change, exactly-once next-turn payment, clean exhausted-action refusal or verified restoration. A reader that would check these observations is insufficient without the recorded run.
- Evidence: SPRINT-05B-LION.md lines 192–196, the developer report and transcript guide, CavalierLiegeProbe.cs lines 200–213 and Read-CavalierPlanRun.ps1 lines 3–5. The supplied evidence folder contains only the offline focused gate receipt and log. The difference from 1e7af96b to the candidate is documentation only.
- Trigger: The final handoff relies on cav08-plan-liege-foot-02 to establish legal own-turn and off-turn payment and refusal without a resource.
- Expected: Provide inspectable, identity-bound native observations for the foot-ally sequence and the guarded transaction's restoration, preserving primary and recovered verdicts separately.
- Actual: The supplied record contains prose reporting an OLD LAPTOP recovered pass after the primary unknown verdict. It contains no machine-generated result or restoration receipt. The confirmed offline probe constructs a TurnController and checks that debt becomes Owed, then resets the fixture. It does not observe that debt being collected by the next native turn.
- Why it blocks / does not: The reported native acceptance and restoration are material claims. The repository requires structured game evidence, and the remaining offline observations do not demonstrate the complete payment cycle.
- Requested correction: Surface the existing recovered evidence for OLD LAPTOP run 53048810647 through the authorized evidence channel, with private material excluded. Preserve the original unknown verdict and identify the recovered result separately. Do not resubmit the unknown run. If the evidence cannot be recovered, record the native acceptance gap accurately.
- Requested evidence: The recovered request and structured result or equivalent machine-authored extracts bound to 1e7af96b, the full DLL, fixture and reader identities, the four foot cases and general checks, target and HP observations, swift spending, single debt collection, refusal, and the launcher's verified restoration verdict.

**R1-F5** · P1 · required_gap · blocks readiness — Validation exceeded the ceiling and the proposed focused fallback skips the new reader
- Location: `scripts/Test-CavalierPlan.ps1:734`; acceptance: KI09A4
- Basis: `requirement` — exit:2,mission; origin: first_review (The first review identified admitted workflow violations and verified that the proposed replacement selection omits the changed reader.)
- Consequence: The new foot reader has no confirmed focused execution within the required workflow. Further work based on the earlier allowance or the proposed selection could exceed capacity or omit the changed checks again.
- Evidence: The developer report explicitly records both deviations. Mission lines 114–121 require a bounded selection and pre-live review. Test-CavalierPlan.ps1 lines 602 and 732–734 exclude the new reader checks under -EngineContracts. The confirmed receipt records the initial budget entry only.
- Trigger: The developer validates the changed foot plan through the broad default or substitutes the reported -EngineContracts invocation.
- Expected: Use the authorized focused selection, respect the ordinary ceiling and cumulative allowance, and obtain independent review before live use. Preserve the actual history and evidence of deviations.
- Actual: The developer reports starting the broad Cavalier plan and running it for 4,244 seconds, beyond the 1,800-second ordinary ceiling, and launching the OLD LAPTOP scenario before any independent review. The proposed -EngineContracts selection skips the block containing Test-LiegeFootPlan.ps1. The supplied gate predates the reported additional validation and shows only 8.15 minutes charged at that point.
- Why it blocks / does not: The final checkpoint requires compliance with the validation instructions. The current handoff cannot demonstrate a compliant selection for the new reader, and the historical sequence must remain explicit in the qualification record.
- Requested correction: Provide a bounded way to execute the changed foot reader and its positive and negative controls, or supply existing independently verifiable evidence covering them. Reconcile the dated handoff with the actual workflow record and both deviations. Check remaining authorization before further work, preserve the ledger and obtain the required review before any further live use.
- Requested evidence: A focused execution record identifying the foot cases and rejection controls, actual duration and candidate identity, together with the current budget disposition and an accurate record of the earlier out-of-sequence native use. Do not repeat the broad campaign or represent a later review as prior approval.

**R1-F6** · P3 · optional_polish · non-blocking — The missing-hook warning overstates the disabled feature
- Location: `src/KingmakerMountedCombat/Integration/CavalierPatchPolicy.cs:76`; acceptance: KI09A4
- Basis: `follow_up` — Redirect diagnostic wording; origin: first_review (The first review found a diagnostic wording discrepancy separate from the correctly exercised refusal behavior.)
- Consequence: The warning can lead a player or maintainer to believe the passive AC benefit was disabled too.
- Evidence: CavalierPatchPolicy.cs lines 24 and 76 use the entire feature name in the warning. CavalierLiegeProbe.cs lines 254 and 267–268 require the ally to retain AC 12 during hook loss.
- Trigger: A foreign mod removes one of the three watched Redirect Attack patches.
- Expected: The missing-hook warning distinguishes Redirect Attack from the passive shield benefit.
- Actual: The warning says Shield of the Liege does nothing while a patch is missing. The passive shield continues to work, as the removal probe itself requires.
- Why it blocks / does not: The refusal and zero-payment behavior are covered. The wording improvement can be handled separately.
- Requested correction: Name Redirect Attack as the unavailable action in the warning and retain the missing method name and once-per-absence behavior.
- Requested evidence: A removal probe showing the diagnostic identifies the redirect, retains the passive +2 and records no spending.

#### Evidence assessment

- **Inspected:** All 718 lines of the feature diff across 19 files, the governing mission, repository instructions, validation policy, current handoff and support records, prior-finding ledger, developer report, transcript guide and supplied gate artifacts.; CavalierLion, CavalierLionRules, CavalierLiegeRedirect, CavalierPatchPolicy, MountedPatchController and MountedShieldService, including suppression, stacking, patch ownership, reaction spending and cleanup paths.; Lion and Redirect probes, supported mod inventory, source validation exceptions, plan manifest, shared mounted and foot readers, altered-record tests, workflow impact map and documented baseline failures.
- **Executed verification:** Confirmed the controller receipt and matching log SHA-256 for the exact candidate. Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-CavalierLion.ps1 exited 0 in 489.4 seconds with an unchanged worktree and nine passing offline stages.; The recorded offline gate reports 52 passing Lion wrapper checks, 122 passing Lion probe checks, 84 passing Redirect probe checks and 853 passing Kingmaker assembly checks. It includes the 512 foreign-shield combinations and individual removal and restoration of all three Redirect hooks.; Reviewer read-only checks confirmed the candidate identity, clean feature diff whitespace, the normalized liege-foot manifest hash and the documentation-only difference between native-run source 1e7af96b and the candidate.
- **Source inspection only:** The suppression adapter recognizes a foreign unit part by full type name and reads three private collections. The supplied probes construct their own matching types.; The shield correction restores only the provisional Lion increment when both removal mechanisms apply. The absolute AC examples in the findings are derived from the inspected calculation and fixture.; The new foot plan and reader encode own-turn payment, subsequent debt collection and refusal controls. Their presence alone does not establish execution in Kingmaker.
- **Required gaps:** Exact supported Call of the Wild evidence and the crossed fear, unrelated and ambiguous save comparisons.; Absolute AC and source-level checks for combined shield stripping, Brilliant Energy and late modifiers.; Observable ally icon, sheet and combat-log comparison against the resolved attack.; Structured OLD LAPTOP reaction, payment and restoration evidence.; A compliant focused verification path for the foot reader and an accurate handoff of the validation deviations.
- **Limitations:** The review environment was read-only. I performed no build, installation, game execution, network access or independent rerun of the developer's checks.; The foreground transcript was withheld. The supplied controller evidence establishes offline execution only and does not identify the machine by name. The reported additional direct scripts and 4,244-second broad run have no supplied execution logs.; OLD LAPTOP run 53048810647 has a reported primary verdict of unknown and a reported recovered pass. Its machine-generated result, full artifact identity, reader output and restoration verification were unavailable.; The supplied gate log does not independently establish the reported candidate DLL hash, supported Call of the Wild effects in operation, rendered ally feedback or the final workflow-budget balance.

#### Summary

- **Delivered behavior:** The candidate adds foreign suppression inspection, late shield adjustment, a pre-payment Harmony hook check and a foot-ally turn-based scenario. The confirmed offline gate exercises the synthetic compatibility fixtures, regular and opportunity attacks, resource refusal and individual missing hooks. The native recovered result remains unverified.
- **Scope reviewed:** KI09A1–KI09A4 across the full feature diff. Adjacent paths included save-action provenance, immunity, suppression and replacement dice, Mounted Shield and Brilliant Energy, attack-log source assembly, ordinary and opportunity attack transpilers, rend, Harmony conflict recovery, immediate-action spending and debt, mounted-plan reader controls, manifest admission and validation selection.
- **Pending later-phase work:** none
- **Unresolved questions:** Can the existing OLD LAPTOP recovered run and restoration records be made available for independent inspection?; What allowance remains in the actual kmc-ki2-09 workflow record after the reported additional checks?
- **Remaining owner review:** Judge the player-facing presentation once the contextual feedback comparison is available.; Decide any proposed exception to the assigned shield-overlap scope or validation requirements. Integration and publication remain owner decisions.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d0c6-1993-72d1-b1c3-34123ba7a982`, duration 571.9s, response sha256 `d1edd44789842306a3b2d2a6fd467d7336fdb3872094d8117542229999d9c2c3`, request `kmc-codex-kmc-ki2-09-lion-20261231180107-e51d-r01-9aafe0`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "0a0fe9a41da7aab867b96409dd8070ce09e96d34",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The focused offline gate passed, but the shield calculation still permits double subtraction, the supported Call of the Wild comparison is incomplete, and the display and native reaction claims lack sufficient evidence. The reported validation also exceeded the ordinary ceiling and preceded the required independent review.\n\nContinuation for Claude\nCorrect the recognized shield overlap and verify absolute resolved AC, independent modifiers and accurate Lion attribution. Establish the supported Call of the Wild contracts and complete the requested save comparisons. Supply the existing recovered OLD LAPTOP observations and restoration evidence for the foot-ally run, retaining the original unknown verdict alongside the recovered result. Do not resubmit that unknown run. Account for the validation deviations and use a bounded selection that actually exercises the changed reader. Preserve native action authority, published stacking rules, foreign hooks and installation safeguards. Check the existing workflow allowance and obtain the required independent review before any further authorized live work.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the controller receipt and matching log SHA-256 for the exact candidate. Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-CavalierLion.ps1 exited 0 in 489.4 seconds with an unchanged worktree and nine passing offline stages.",
      "The recorded offline gate reports 52 passing Lion wrapper checks, 122 passing Lion probe checks, 84 passing Redirect probe checks and 853 passing Kingmaker assembly checks. It includes the 512 foreign-shield combinations and individual removal and restoration of all three Redirect hooks.",
      "Reviewer read-only checks confirmed the candidate identity, clean feature diff whitespace, the normalized liege-foot manifest hash and the documentation-only difference between native-run source 1e7af96b and the candidate."
    ],
    "inspected": [
      "All 718 lines of the feature diff across 19 files, the governing mission, repository instructions, validation policy, current handoff and support records, prior-finding ledger, developer report, transcript guide and supplied gate artifacts.",
      "CavalierLion, CavalierLionRules, CavalierLiegeRedirect, CavalierPatchPolicy, MountedPatchController and MountedShieldService, including suppression, stacking, patch ownership, reaction spending and cleanup paths.",
      "Lion and Redirect probes, supported mod inventory, source validation exceptions, plan manifest, shared mounted and foot readers, altered-record tests, workflow impact map and documented baseline failures."
    ],
    "limitations": [
      "The review environment was read-only. I performed no build, installation, game execution, network access or independent rerun of the developer's checks.",
      "The foreground transcript was withheld. The supplied controller evidence establishes offline execution only and does not identify the machine by name. The reported additional direct scripts and 4,244-second broad run have no supplied execution logs.",
      "OLD LAPTOP run 53048810647 has a reported primary verdict of unknown and a reported recovered pass. Its machine-generated result, full artifact identity, reader output and restoration verification were unavailable.",
      "The supplied gate log does not independently establish the reported candidate DLL hash, supported Call of the Wild effects in operation, rendered ally feedback or the final workflow-budget balance."
    ],
    "required_gaps": [
      "Exact supported Call of the Wild evidence and the crossed fear, unrelated and ambiguous save comparisons.",
      "Absolute AC and source-level checks for combined shield stripping, Brilliant Energy and late modifiers.",
      "Observable ally icon, sheet and combat-log comparison against the resolved attack.",
      "Structured OLD LAPTOP reaction, payment and restoration evidence.",
      "A compliant focused verification path for the foot reader and an accurate handoff of the validation deviations."
    ],
    "source_inspection_only": [
      "The suppression adapter recognizes a foreign unit part by full type name and reads three private collections. The supplied probes construct their own matching types.",
      "The shield correction restores only the provisional Lion increment when both removal mechanisms apply. The absolute AC examples in the findings are derived from the inspected calculation and fixture.",
      "The new foot plan and reader encode own-turn payment, subsequent debt collection and refusal controls. Their presence alone does not establish execution in Kingmaker."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "KI09A1",
        "KI09A2"
      ],
      "actual": "The probe defines its own UnitPartBuffSuppressSaved and empty RemoveShieldACBonus types, fills the suppression lists directly and substitutes a local shield-loss handler. The foreign save predicate omits the actual frightened outcome. Unrelated and ambiguous saves are exercised outside the foreign Heart fixture. Test-CavalierCotw.ps1 explicitly uses synthetic charge fixtures. No supplied observation binds these assumptions to the supported mod's actual effects.",
      "basis": {
        "consequence": "The gate can pass even if the supported mod populates different suppression data, rejects the buff differently or supplies a different penalty source. The requested negative controls under Heart remain unverified.",
        "evidence": "CavalierLionProbe.cs lines 47\u201363, 637\u2013682, 694\u2013712, 754 and 882\u2013914. CavalierInstalledOrder.ps1 identifies CallOfTheWild 1.14.4c-2.1 and its binary identity. The confirmed gate executes the stand-ins.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The first review found that the exact-version and crossed-comparison claims exceed the supplied observations.",
        "reference": "KI09A1,KI09A2,mission",
        "related_to": []
      },
      "blocking_rationale": "The mission expressly requires exact supported versions and the requested comparisons. Matching locally declared names cannot validate the foreign contract used in production.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Establish the actual supported suppression and penalty contracts. Compare identifiable fear, unrelated and ambiguous saves with Call of the Wild present and absent and Heart active and inactive, observing the die and Charisma effects separately.",
      "id": "R1-F1",
      "location": {
        "file": "scripts/cavalier/CavalierLionProbe.cs",
        "line": 671
      },
      "priority": "P1",
      "requested_correction": "Complete the crossed save cases and verify the adapters against the identified supported dependency using a bounded real-contract fixture or appropriate guarded observations. Record the actual eligibility, modifier sources, dice and suppression outcome. Label synthetic controls accurately.",
      "requested_evidence": "Version-bound observations for the supported Call of the Wild build and matched controls without it, including the unrelated and ambiguous cases under Heart, descriptor-only Charisma, suppressed fright, no additional KMC die on an existing reroll, and actual recognized shield penalty sources.",
      "title": "The supported Call of the Wild comparison is replaced by incomplete stand-ins",
      "trigger": "An ally receives Unbreakable Heart from the supported Call of the Wild build, or an attack uses one of its recognized shield-removal effects."
    },
    {
      "acceptance_ids": [
        "KI09A2"
      ],
      "actual": "LiegeCorrection returns only given when both mechanisms apply. On a base-10 ally with a +1 shield, the Lion adds 1, each removal takes 2 and the correction restores 1. The result is 9. The control without the Lion also resolves to 9, so the new relative assertion accepts the double subtraction. A late stacking shield included in both raw sums has the same exposure.",
      "basis": {
        "consequence": "A qualifying ally can end below its shieldless AC because a single shield was removed twice, changing whether an attack hits. The 512-case check can report zero errors while this persists.",
        "evidence": "CavalierLionRules.cs lines 43\u201346, CavalierLion.cs lines 677\u2013687 and 716\u2013725, and MountedShieldService.cs lines 284\u2013335 establish the arithmetic. CavalierLionProbe.cs lines 918\u2013935 checks the near-versus-away difference. SPRINT-05B-LION.md line 132 explicitly leaves the ally's own double removal in place.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review traced a covered combination through the new correction and found that its control shares the erroneous result.",
        "reference": "KI09A2,mission",
        "related_to": []
      },
      "blocking_rationale": "KI09A2 requires preventing double subtraction and inspecting resolved AC. The implementation narrows that obligation to the Lion's incremental value without an owner amendment.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "For the recognized overlap, remove the effective shield contribution once. A base-10 ally whose only protection is a +1 shield improved to +2 should resolve to 10 when that protection is stripped and bypassed. Preserve independently valid modifiers.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerMountedCombat/Domain/CavalierLionRules.cs",
        "line": 45
      },
      "priority": "P1",
      "requested_correction": "Account for the actual overlapping shield loss on the covered attack and verify the absolute resolved result. Bound the correction to demonstrated sources, preserve unrelated modifiers and avoid rewriting foreign hooks or general native stacking rules. If the intended scope excludes this remaining overlap, obtain an explicit owner disposition.",
      "requested_evidence": "A failing-before and passing-after absolute AC regression for the +1 example and combinations with a late stacking and nonstacking shield, including the independent modifier's value, single-removal controls and unrecognized-source control.",
      "title": "The combined shield penalty and Brilliant Energy still subtract a shield twice",
      "trigger": "A melee attack against an adjacent ally combines a recognized raw shield penalty with Brilliant Energy while the ally already has a shield contribution."
    },
    {
      "acceptance_ids": [
        "KI09A3"
      ],
      "actual": "The probe reconstructs a sum and accepts equal discrepancies with and without the Lion. It checks for at most one Lion source, without requiring the correct source and amount in every case. Fact.Name is stubbed. The ally's displayed icon and sheet are inferred from temporary modifier cleanup. With a late nonstacking +4 and Brilliant Energy, shown remains the provisional +2 even though the stronger shield leaves no room for the Lion bonus.",
      "basis": {
        "consequence": "A player can receive misleading attribution for a bonus that the final stacking decision displaced. Missing or incorrect feedback can also pass the current probe.",
        "evidence": "CavalierLion.cs lines 721\u2013725 retain given.ModValue for energy attacks. CavalierLionProbe.cs lines 119, 871\u2013877 and 924\u2013935 compare arithmetic discrepancies and permit zero matching sources. The developer report acknowledges that the on-screen log was not observed.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review found an unverified display path and a concrete provisional-value attribution that the new arithmetic check cannot distinguish.",
        "reference": "KI09A3,mission",
        "related_to": []
      },
      "blocking_rationale": "The required comparison addresses player-visible contextual feedback. Checking temporary-stat cleanup and equal aggregate discrepancies does not establish that feedback.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Compare the ally's icon, sheet and actual attack-log attribution with the resolved attack. Report the Lion's effective contribution accurately when full, partial, displaced or bypassed, without a lasting stat bonus.",
      "id": "R1-F3",
      "location": {
        "file": "src/KingmakerMountedCombat/Integration/CavalierLion.cs",
        "line": 724
      },
      "priority": "P2",
      "requested_correction": "Settle feedback against the finished shield calculation and verify the exact KMC source and amount, including when it should be absent or identified as bypassed. Observe the relevant icon, sheet and log outputs or their actual display consumers. Retain contextual-only AC.",
      "requested_evidence": "Matched observations of the ally's icon and sheet before and after an attack, the attack's resolved AC and the displayed KMC entry for full +2, partial +1, stronger late shield and bypass cases. Include assertions that reject a missing, duplicate or incorrectly valued Lion source.",
      "title": "The feedback comparison can accept incorrect or missing Lion attribution",
      "trigger": "A late stronger nonstacking shield displaces the provisional Lion contribution, particularly on an attack that also bypasses shields."
    },
    {
      "acceptance_ids": [
        "KI09A4"
      ],
      "actual": "The supplied record contains prose reporting an OLD LAPTOP recovered pass after the primary unknown verdict. It contains no machine-generated result or restoration receipt. The confirmed offline probe constructs a TurnController and checks that debt becomes Owed, then resets the fixture. It does not observe that debt being collected by the next native turn.",
      "basis": {
        "consequence": "The review cannot establish the claimed in-game target change, exactly-once next-turn payment, clean exhausted-action refusal or verified restoration. A reader that would check these observations is insufficient without the recorded run.",
        "evidence": "SPRINT-05B-LION.md lines 192\u2013196, the developer report and transcript guide, CavalierLiegeProbe.cs lines 200\u2013213 and Read-CavalierPlanRun.ps1 lines 3\u20135. The supplied evidence folder contains only the offline focused gate receipt and log. The difference from 1e7af96b to the candidate is documentation only.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The first review could confirm the relevant source identity and offline controls but could not inspect the claimed recovered native evidence.",
        "reference": "KI09A4,exit:1,exit:2",
        "related_to": []
      },
      "blocking_rationale": "The reported native acceptance and restoration are material claims. The repository requires structured game evidence, and the remaining offline observations do not demonstrate the complete payment cycle.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Provide inspectable, identity-bound native observations for the foot-ally sequence and the guarded transaction's restoration, preserving primary and recovered verdicts separately.",
      "id": "R1-F4",
      "location": {
        "file": "docs/missions/cavalier/SPRINT-05B-LION.md",
        "line": 192
      },
      "priority": "P1",
      "requested_correction": "Surface the existing recovered evidence for OLD LAPTOP run 53048810647 through the authorized evidence channel, with private material excluded. Preserve the original unknown verdict and identify the recovered result separately. Do not resubmit the unknown run. If the evidence cannot be recovered, record the native acceptance gap accurately.",
      "requested_evidence": "The recovered request and structured result or equivalent machine-authored extracts bound to 1e7af96b, the full DLL, fixture and reader identities, the four foot cases and general checks, target and HP observations, swift spending, single debt collection, refusal, and the launcher's verified restoration verdict.",
      "title": "The reported OLD LAPTOP reaction and restoration result is not inspectable",
      "trigger": "The final handoff relies on cav08-plan-liege-foot-02 to establish legal own-turn and off-turn payment and refusal without a resource."
    },
    {
      "acceptance_ids": [
        "KI09A4"
      ],
      "actual": "The developer reports starting the broad Cavalier plan and running it for 4,244 seconds, beyond the 1,800-second ordinary ceiling, and launching the OLD LAPTOP scenario before any independent review. The proposed -EngineContracts selection skips the block containing Test-LiegeFootPlan.ps1. The supplied gate predates the reported additional validation and shows only 8.15 minutes charged at that point.",
      "basis": {
        "consequence": "The new foot reader has no confirmed focused execution within the required workflow. Further work based on the earlier allowance or the proposed selection could exceed capacity or omit the changed checks again.",
        "evidence": "The developer report explicitly records both deviations. Mission lines 114\u2013121 require a bounded selection and pre-live review. Test-CavalierPlan.ps1 lines 602 and 732\u2013734 exclude the new reader checks under -EngineContracts. The confirmed receipt records the initial budget entry only.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The first review identified admitted workflow violations and verified that the proposed replacement selection omits the changed reader.",
        "reference": "exit:2,mission",
        "related_to": []
      },
      "blocking_rationale": "The final checkpoint requires compliance with the validation instructions. The current handoff cannot demonstrate a compliant selection for the new reader, and the historical sequence must remain explicit in the qualification record.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "Use the authorized focused selection, respect the ordinary ceiling and cumulative allowance, and obtain independent review before live use. Preserve the actual history and evidence of deviations.",
      "id": "R1-F5",
      "location": {
        "file": "scripts/Test-CavalierPlan.ps1",
        "line": 734
      },
      "priority": "P1",
      "requested_correction": "Provide a bounded way to execute the changed foot reader and its positive and negative controls, or supply existing independently verifiable evidence covering them. Reconcile the dated handoff with the actual workflow record and both deviations. Check remaining authorization before further work, preserve the ledger and obtain the required review before any further live use.",
      "requested_evidence": "A focused execution record identifying the foot cases and rejection controls, actual duration and candidate identity, together with the current budget disposition and an accurate record of the earlier out-of-sequence native use. Do not repeat the broad campaign or represent a later review as prior approval.",
      "title": "Validation exceeded the ceiling and the proposed focused fallback skips the new reader",
      "trigger": "The developer validates the changed foot plan through the broad default or substitutes the reported -EngineContracts invocation."
    },
    {
      "acceptance_ids": [
        "KI09A4"
      ],
      "actual": "The warning says Shield of the Liege does nothing while a patch is missing. The passive shield continues to work, as the removal probe itself requires.",
      "basis": {
        "consequence": "The warning can lead a player or maintainer to believe the passive AC benefit was disabled too.",
        "evidence": "CavalierPatchPolicy.cs lines 24 and 76 use the entire feature name in the warning. CavalierLiegeProbe.cs lines 254 and 267\u2013268 require the ally to retain AC 12 during hook loss.",
        "kind": "follow_up",
        "origin": "first_review",
        "origin_rationale": "The first review found a diagnostic wording discrepancy separate from the correctly exercised refusal behavior.",
        "reference": "Redirect diagnostic wording",
        "related_to": []
      },
      "blocking_rationale": "The refusal and zero-payment behavior are covered. The wording improvement can be handled separately.",
      "blocks_readiness": false,
      "category": "optional_polish",
      "expected": "The missing-hook warning distinguishes Redirect Attack from the passive shield benefit.",
      "id": "R1-F6",
      "location": {
        "file": "src/KingmakerMountedCombat/Integration/CavalierPatchPolicy.cs",
        "line": 76
      },
      "priority": "P3",
      "requested_correction": "Name Redirect Attack as the unavailable action in the warning and retain the missing method name and once-per-absence behavior.",
      "requested_evidence": "A removal probe showing the diagnostic identifies the redirect, retains the passive +2 and records no spending.",
      "title": "The missing-hook warning overstates the disabled feature",
      "trigger": "A foreign mod removes one of the three watched Redirect Attack patches."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmc-codex-kmc-ki2-09-lion-20261231180107-e51d-r01-9aafe0",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds foreign suppression inspection, late shield adjustment, a pre-payment Harmony hook check and a foot-ally turn-based scenario. The confirmed offline gate exercises the synthetic compatibility fixtures, regular and opportunity attacks, resource refusal and individual missing hooks. The native recovered result remains unverified.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Judge the player-facing presentation once the contextual feedback comparison is available.",
      "Decide any proposed exception to the assigned shield-overlap scope or validation requirements. Integration and publication remain owner decisions."
    ],
    "scope_reviewed": "KI09A1\u2013KI09A4 across the full feature diff. Adjacent paths included save-action provenance, immunity, suppression and replacement dice, Mounted Shield and Brilliant Energy, attack-log source assembly, ordinary and opportunity attack transpilers, rend, Harmony conflict recovery, immediate-action spending and debt, mounted-plan reader controls, manifest admission and validation selection.",
    "unresolved_questions": [
      "Can the existing OLD LAPTOP recovered run and restoration records be made available for independent inspection?",
      "What allowance remains in the actual kmc-ki2-09 workflow record after the reported additional checks?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
