<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-09-lion-20261231180107-e51d key=r02-review part=1/1 sha256=84f0df758a652beee885686266ea1f62a4ab05d7dbe9479616d7b9022fec9b80 -->
### Codex GPT-6.3 Astra — review — round 2 — candidate `8ec4edf5d3`

**Decision:** `changes_required` — The repair establishes the supported Call of the Wild behavior, supplies inspectable native reaction evidence and corrects the missing-hook warning. Three obligations remain open. The combined shield calculation still permits AC below the shieldless value for competing shields, the icon comparison measures fact names instead of icon visibility, and the focused foot-reader execution lacks an inspectable record.

## Continuation for Claude

Address the remaining recognized shield overlap with an absolute AC check for a worn +1 and a late nonstacking +4. The current Brilliant Energy-only comparison accepts AC 9 on a base-10 target. Keep the correction bounded to the demonstrated covered interaction and preserve independent modifiers, ordinary native stacking and foreign hooks. Complete the contextual feedback comparison using actual icon visibility or its display consumer, retaining the corrected log attribution and unchanged sheet. Surface the existing focused foot-reader execution record with its positive and rejection cases, duration and build identity. Check the actual remaining workflow allowance before any further validation. Preserve both historical workflow deviations and the OLD LAPTOP primary unknown and recovered pass. Do not repeat the broad plan or resubmit the unknown native run. The structured findings describe the remaining evidence and scope.

#### Findings

**R1-F2** · P1 · defect · blocks readiness — The combined removal still deducts shield points that never raised AC
- Location: `src/KingmakerMountedCombat/Integration/CavalierLion.cs:732`; acceptance: KI09A2
- Basis: `requirement` — KI09A2,mission,evidence:source:scripts/cavalier/CavalierLionWild.cs:101,evidence:source:src/KingmakerMountedCombat/Integration/CavalierLion.cs:732; origin: new_evidence (The new real-component matrix and settlement code expose a remaining instance of R1-F2. The simple +1 example is repaired, but the requested combination with a competing late shield still accepts excess loss.)
- Consequence: A covered ally can still fall below its shieldless AC on the required combined attack. A modifier that contributed no AC can change a miss into a hit, while the 224-case gate reports zero errors.
- Evidence: CavalierLion.cs lines 684–695 and 724–738, CavalierLionRules.cs lines 43–47 and MountedShieldService.cs lines 284–328 establish the calculation. CavalierLionWild.cs lines 132–151 compare the overlap against one.Alone. The absolute nonstacking overlap example at line 164 has no worn shield. SPRINT-05B-LION.md lines 133–137 acknowledges the remaining raw-sum behavior.
- Trigger: An adjacent ally has an existing shield and receives a competing temporary nonstacking shield during an attack that combines a recognized Call of the Wild shield penalty with Brilliant Energy.
- Expected: For the recognized covered overlap, a base-10 target with a worn +1 and a competing late +4 should resolve to 10 after the effective shield is removed once. Independently valid modifiers should retain their effects.
- Actual: With base AC 10, a worn +1 and a late nonstacking +4, the Lion initially contributes +1. The stat reaches 15, while both removal mechanisms see six raw shield points. The repair restores one raw loss, leaving 15 - 6 - 6 + 6 = 9. The single-removal comparison also yields 9 because it subtracts the losing worn +1. CavalierLionWild.cs therefore accepts this case. With a worn +5 and late nonstacking +4 the same calculation leaves 6. The handoff explicitly leaves this raw-sum behavior in place.
- Why it blocks / does not: The earlier finding requires removal of the effective shield contribution once and absolute regressions with late stacking and nonstacking modifiers. Matching another calculation that already loses excess AC does not establish that result.
- Requested correction: Account for the effective shield contribution in the recognized combined removal. Bound the correction to the covered interaction, preserve independent modifiers and existing Mounted Shield accounting, and leave general native stacking and foreign hooks intact. Replace the shared-error comparison for these cases with an absolute expectation.
- Requested evidence: Show the failing-before and passing-after resolved AC for worn +1 with late nonstacking +4 and worn +5 with late nonstacking +4 under the recognized penalty and Brilliant Energy. Include stacking, single-removal, independent modifier and unknown-source controls. Record the actual AC and source amounts.

**R1-F3** · P2 · evidence_gap · blocks readiness — The reported ally icons are raw fact names rather than display observations
- Location: `scripts/cavalier/CavalierLionWild.cs:84`; acceptance: KI09A3
- Basis: `required_evidence` — KI09A3,exit:1,evidence:source:scripts/cavalier/CavalierLionWild.cs:101,evidence:source:docs/evidence/known-issues-2/lion-checks.txt; origin: new_evidence (The repair introduces the purported icon comparison. Its implementation and printed rows show that it enumerates raw fact names. The earlier R1-F3 request for icon output or its actual display consumer remains outstanding despite the corrected log arithmetic.)
- Consequence: The evidence can report an icon for an effect that has no displayable icon and cannot establish the requested player-facing icon comparison. The recorded text also needs to distinguish fixture labels from observed UI names.
- Evidence: CavalierLionWild.cs lines 81–85, 105–113 and 145–157, CavalierLionProbe.cs lines 121 and 343, CavalierProbe.cs lines 55–64, and lion-checks.txt lines 67–76. The measured icons column contains Irresistible Dance even though the fixture creates its blueprint without assigning an icon.
- Trigger: An ally has a hidden or iconless effect during the contextual shield comparison, or the attack changes what the UI would display independently of the raw fact inventory.
- Expected: Observe the ally's icon visibility through the relevant display consumer or equivalent actual display evidence, alongside resolved AC, the sheet and the correct KMC log entry. Preserve contextual-only AC.
- Actual: The new log checks verify the amount and presence of the Lion entry through StatModifiersBreakdown, and the sheet values are compared before and after. However, Sheet labels every raw buff and progression feature name as an icon without examining an icon, visibility or display selection. The synthetic Dance blueprint is created without an assigned icon and still appears in the printed icons column. Fact.Name is also replaced and the expected Lion name is assigned directly in the fixture.
- Why it blocks / does not: KI09A3 explicitly requires comparing the ally icon, sheet and log against the contextual result. The icon portion cannot be established by renaming a raw fact inventory.
- Requested correction: Complete the icon comparison using the game's actual display eligibility or consumer, and describe any remaining fixture substitutions accurately. Retain the verified exact KMC entry checks and unchanged sheet checks. No permanent ally bonus or new gameplay rule is requested.
- Requested evidence: Matched full, partial, displaced and bypassed cases showing the ally's displayable icon state before and after, the sheet, resolved AC and the Lion entry when applicable. Demonstrate that the observation distinguishes visible effects from hidden or iconless facts.

**R1-F5** · P1 · evidence_gap · blocks readiness — Focused foot-reader execution is still unconfirmed
- Location: `scripts/Test-CavalierPlanReader.ps1:25`; acceptance: KI09A4
- Basis: `required_evidence` — exit:2,mission,evidence:source:scripts/Test-CavalierPlanReader.ps1:25,evidence:source:docs/missions/cavalier/SPRINT-05B-LION.md:203; origin: new_evidence (The new wrapper resolves the selection problem and the dated handoff acknowledges the earlier violations. The focused execution record specifically requested by R1-F5 is still absent from the available evidence.)
- Consequence: The review cannot confirm that the new selection actually executed its four positive worlds and 19 negative controls successfully within the authorized workflow. The reader's ability to reject incorrect payment and debt records remains unverified by an inspectable execution record.
- Evidence: Test-CavalierPlanReader.ps1 lines 13–26 and Test-LiegeFootPlan.ps1 contain the intended selection and controls. The only supplied controller receipt selects Test-CavalierLion.ps1. Gate log lines 1, 2397 and 4031–4032 establish the executed selection and recorded allowance. The developer report identifies the separate commands as unreceipted.
- Trigger: The handoff relies on the separately reported Test-CavalierPlanReader.ps1 pass to close the earlier validation finding.
- Expected: An inspectable focused execution record identifies the accepted worlds, rejection controls, result, duration and candidate or verified artifact, with the actual workflow allowance accounted for.
- Actual: The new wrapper provides a bounded selection and the handoff records both earlier deviations. The developer reports a separate 25-second execution, but the supplied transcript points only to the Candidate gate focused on Test-CavalierLion.ps1. Its log contains no foot-reader worlds or rejection checks. Neither Lion evidence file contains the focused reader output. The verified budget receipt ends at 87.08 of 90 minutes before the separately reported checks.
- Why it blocks / does not: The checkpoint requires appropriate evidence for the changed reader and compliance with the bounded validation workflow. Source inspection confirms the intended assertions but cannot confirm their execution.
- Requested correction: Surface the captured output of the reported focused reader execution and reconcile the current budget disposition. If the record is unavailable, use only an authorized bounded selection after checking remaining capacity. Preserve the historical deviations and avoid repeating the broad plan or native run.
- Requested evidence: A candidate-bound execution log or equivalent machine-produced record showing all four accepted worlds, all 19 expected refusals, the final count and exit result, elapsed time and current budget disposition. A separate controller receipt is unnecessary if equivalent evidence is available.

#### Prior finding assessments

- **R1-F1** — `fix_verified` — The hash-pinned Call of the Wild assembly is loaded and its real suppression part, suppression component, activation prefix and both shield-removal components execute in the confirmed gate. The 50 save cases cover identifiable, unrelated and ambiguous effects, descriptor-only Charisma, suppression, Heart and existing rerolls. The handoff distinguishes inspection of the foreign Heart rewrite from execution of the bounded fixture.
- **R1-F2** — `fix_rejected` — The simple +1 and +5 overlap cases now resolve to 10, and the stacking example passes. The competing worn and late nonstacking combination still loses AC that was never gained. The new matrix accepts that result through its single-removal comparison.
- **R1-F3** — `fix_rejected` — The repair correctly settles KMC attribution after the calculation and checks exact +2, +1 and absent entries through the native breakdown helper. The sheet comparisons also improve the evidence. The claimed icon observations still enumerate unfiltered fact names, so the explicitly requested icon comparison remains incomplete.
- **R1-F4** — `fix_verified` — The supplied OLD LAPTOP extract binds run 53048810647 to 1e7af96b, its DLL, package, game, loader and verified plan identities. It records the own-turn swift payment, enemy-turn debt, next-turn consumption, exhausted-action refusal, following free swift action and restoration. The primary unknown and recovered laptop pass remain distinct.
- **R1-F5** — `fix_rejected` — The bounded wrapper selects the intended foot cases and the handoff records the 4,244-second broad run and pre-review native launch. The only supplied execution receipt covers the separate Lion gate. The reported 25-second reader execution still lacks an inspectable record of its positive and rejection cases.
- **R1-F6** — `fix_verified` — The diagnostic now names Redirect Attack. The confirmed removal probes for TriggerAttackRule, OnAction and IsRend each require one warning naming the method, retained passive +2 AC, zero spending or debt and restored redirect behavior when the hook returns.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, current handoff documents, the governing mission, developer report, transcript guide and all six prior findings.; CavalierLionRules.cs, CavalierLion.cs, MountedShieldService.cs, CavalierLiegeRedirect.cs, CavalierPatchPolicy.cs and MountedPatchController.cs.; Test-CavalierLion.ps1, CavalierLionProbe.cs, CavalierLionWild.cs, CavalierLiegeProbe.cs, the focused plan-reader wrapper, its shared helpers, the foot plan and associated runtime assertions.; The mission handoff, both Lion evidence files, installed-version identity references and the existing Mounted Shield Brilliant Energy contract.
- **Executed verification:** Confirmed detached HEAD 8ec4edf5d3336af7e26863930c3cb11e6b983731 and inspected the round-1-to-round-2 repair diff. Both the repair and complete feature diff passed git diff --check.; Verified the controller receipt and its log SHA-256 e98cebcab307d2caa3967fb387965dc9a5dd1a36126583b1977149346d622432. The DATA offline Candidate gate completed in 492.6 seconds with 9 stages passed, zero failed and the worktree unchanged.; The confirmed DATA gate recorded 52 Lion gate checks, 151 Lion probe checks and 84 redirect probe checks, including 50 crossed save cases, 224 cases with the supported foreign penalty components, and removal and restoration of each watched redirect hook.; Compared all 70 printed measurement rows in the candidate gate log against lion-checks.txt. They match in order, including 50 save rows and 20 AC examples.; Verified the normalized liege-foot plan and manifest hashes against the OLD LAPTOP extract. The plan, runtime readers and redirect implementation are unchanged from native commit 1e7af96b38c384de2df0f3d062b3ee1bea44d363.; Inspected the structured extract of OLD LAPTOP run 53048810647. Its primary hosted verdict remains unknown, with a recovered laptop pass, recorded attacks and payments, and matching pre-run and restored Mods and save digests.
- **Source inspection only:** Traced the native raw-shield subtraction and the candidate's restoration arithmetic. A separate arithmetic evaluation of the 28 declared worn/late shield combinations predicts nine nonstacking combinations below base AC under the combined removal. This is a source-derived result, not a game run.; Verified that the new focused wrapper selects the foot case file, imports the relevant existing helpers and contains nonzero and failure guards. Its execution could not be confirmed.; Checked the foreign suppression lookup, eligibility and reroll paths, temporary modifier ownership, attack-log settlement, patch group checks before payment and unchanged native reaction ownership.
- **Required gaps:** R1-F2. Absolute resolved AC for the recognized overlap with competing, nonstacking shield modifiers.; R1-F3. An actual icon visibility comparison alongside the corrected contextual log attribution and sheet observations.; R1-F5. An inspectable focused execution record for the four accepted foot worlds and 19 rejection controls, with duration, candidate identity and current budget disposition.
- **Limitations:** The snapshot is read-only. I performed no builds, live tests, installation operations or network requests.; The foreground transcript is withheld. The supplied controller evidence covers the Lion gate only. The three separately reported post-gate scripts have no supplied execution logs.; The gate identifies the product MVID, but its supplied output does not independently establish the developer's reported DLL SHA-256 f9b1c5eb... or reconcile it with the earlier a04ae8f7... artifact in lion-checks.txt.; The OLD LAPTOP extract establishes the recorded native sequence on 1e7af96b. I could not inspect the underlying private transaction files or independently rerun their reader. No native execution of the round-2 binary is claimed.; The supported foreign Heart rewrite is examined through pinned assembly inspection and represented in a bounded fixture. Full foreign-mod initialization and the rendered game UI were not exercised.

#### Summary

- **Delivered behavior:** The repair verifies the supported foreign suppression behavior, corrects the simple combined shield loss and provisional Lion log attribution, supplies the recovered native foot-reaction observations, adds a bounded reader selection and fixes the misleading warning. Three prior obligations remain open.
- **Scope reviewed:** All six round-1 findings against KI09A1–KI09A4. Adjacent paths inspected include fear eligibility and native reroll ownership, foreign buff activation, competing and force-stacking shields, Mounted Shield settlement and Brilliant Energy correction, temporary modifier cleanup, native stat breakdown, redirect payment and patch registration, foot-plan custody, shared mounted-reader helpers and restoration evidence.
- **Pending later-phase work:** none
- **Unresolved questions:** The handoff treats raw subtraction of competing shields as an inherited native limit. No owner amendment excludes the resulting excess loss from the required covered overlap.
- **Remaining owner review:** Human acceptance of the contextual feedback and play experience after the required corrections.; Integration, release and installation decisions remain with Howie.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d156-09bb-7ef2-9218-8c32e3708875`, duration 499.0s, response sha256 `e7d7cb8a01f1a6bfa8a130466e3a003a40db3871dc1b369ee88035ad16c44c37`, request `kmc-codex-kmc-ki2-09-lion-20261231180107-e51d-r02-895b61`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "8ec4edf5d3336af7e26863930c3cb11e6b983731",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The repair establishes the supported Call of the Wild behavior, supplies inspectable native reaction evidence and corrects the missing-hook warning. Three obligations remain open. The combined shield calculation still permits AC below the shieldless value for competing shields, the icon comparison measures fact names instead of icon visibility, and the focused foot-reader execution lacks an inspectable record.\n\n## Continuation for Claude\n\nAddress the remaining recognized shield overlap with an absolute AC check for a worn +1 and a late nonstacking +4. The current Brilliant Energy-only comparison accepts AC 9 on a base-10 target. Keep the correction bounded to the demonstrated covered interaction and preserve independent modifiers, ordinary native stacking and foreign hooks. Complete the contextual feedback comparison using actual icon visibility or its display consumer, retaining the corrected log attribution and unchanged sheet. Surface the existing focused foot-reader execution record with its positive and rejection cases, duration and build identity. Check the actual remaining workflow allowance before any further validation. Preserve both historical workflow deviations and the OLD LAPTOP primary unknown and recovered pass. Do not repeat the broad plan or resubmit the unknown native run. The structured findings describe the remaining evidence and scope.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed detached HEAD 8ec4edf5d3336af7e26863930c3cb11e6b983731 and inspected the round-1-to-round-2 repair diff. Both the repair and complete feature diff passed git diff --check.",
      "Verified the controller receipt and its log SHA-256 e98cebcab307d2caa3967fb387965dc9a5dd1a36126583b1977149346d622432. The DATA offline Candidate gate completed in 492.6 seconds with 9 stages passed, zero failed and the worktree unchanged.",
      "The confirmed DATA gate recorded 52 Lion gate checks, 151 Lion probe checks and 84 redirect probe checks, including 50 crossed save cases, 224 cases with the supported foreign penalty components, and removal and restoration of each watched redirect hook.",
      "Compared all 70 printed measurement rows in the candidate gate log against lion-checks.txt. They match in order, including 50 save rows and 20 AC examples.",
      "Verified the normalized liege-foot plan and manifest hashes against the OLD LAPTOP extract. The plan, runtime readers and redirect implementation are unchanged from native commit 1e7af96b38c384de2df0f3d062b3ee1bea44d363.",
      "Inspected the structured extract of OLD LAPTOP run 53048810647. Its primary hosted verdict remains unknown, with a recovered laptop pass, recorded attacks and payments, and matching pre-run and restored Mods and save digests."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, current handoff documents, the governing mission, developer report, transcript guide and all six prior findings.",
      "CavalierLionRules.cs, CavalierLion.cs, MountedShieldService.cs, CavalierLiegeRedirect.cs, CavalierPatchPolicy.cs and MountedPatchController.cs.",
      "Test-CavalierLion.ps1, CavalierLionProbe.cs, CavalierLionWild.cs, CavalierLiegeProbe.cs, the focused plan-reader wrapper, its shared helpers, the foot plan and associated runtime assertions.",
      "The mission handoff, both Lion evidence files, installed-version identity references and the existing Mounted Shield Brilliant Energy contract."
    ],
    "limitations": [
      "The snapshot is read-only. I performed no builds, live tests, installation operations or network requests.",
      "The foreground transcript is withheld. The supplied controller evidence covers the Lion gate only. The three separately reported post-gate scripts have no supplied execution logs.",
      "The gate identifies the product MVID, but its supplied output does not independently establish the developer's reported DLL SHA-256 f9b1c5eb... or reconcile it with the earlier a04ae8f7... artifact in lion-checks.txt.",
      "The OLD LAPTOP extract establishes the recorded native sequence on 1e7af96b. I could not inspect the underlying private transaction files or independently rerun their reader. No native execution of the round-2 binary is claimed.",
      "The supported foreign Heart rewrite is examined through pinned assembly inspection and represented in a bounded fixture. Full foreign-mod initialization and the rendered game UI were not exercised."
    ],
    "required_gaps": [
      "R1-F2. Absolute resolved AC for the recognized overlap with competing, nonstacking shield modifiers.",
      "R1-F3. An actual icon visibility comparison alongside the corrected contextual log attribution and sheet observations.",
      "R1-F5. An inspectable focused execution record for the four accepted foot worlds and 19 rejection controls, with duration, candidate identity and current budget disposition."
    ],
    "source_inspection_only": [
      "Traced the native raw-shield subtraction and the candidate's restoration arithmetic. A separate arithmetic evaluation of the 28 declared worn/late shield combinations predicts nine nonstacking combinations below base AC under the combined removal. This is a source-derived result, not a game run.",
      "Verified that the new focused wrapper selects the foot case file, imports the relevant existing helpers and contains nonzero and failure guards. Its execution could not be confirmed.",
      "Checked the foreign suppression lookup, eligibility and reroll paths, temporary modifier ownership, attack-log settlement, patch group checks before payment and unchanged native reaction ownership."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "KI09A2"
      ],
      "actual": "With base AC 10, a worn +1 and a late nonstacking +4, the Lion initially contributes +1. The stat reaches 15, while both removal mechanisms see six raw shield points. The repair restores one raw loss, leaving 15 - 6 - 6 + 6 = 9. The single-removal comparison also yields 9 because it subtracts the losing worn +1. CavalierLionWild.cs therefore accepts this case. With a worn +5 and late nonstacking +4 the same calculation leaves 6. The handoff explicitly leaves this raw-sum behavior in place.",
      "basis": {
        "consequence": "A covered ally can still fall below its shieldless AC on the required combined attack. A modifier that contributed no AC can change a miss into a hit, while the 224-case gate reports zero errors.",
        "evidence": "CavalierLion.cs lines 684\u2013695 and 724\u2013738, CavalierLionRules.cs lines 43\u201347 and MountedShieldService.cs lines 284\u2013328 establish the calculation. CavalierLionWild.cs lines 132\u2013151 compare the overlap against one.Alone. The absolute nonstacking overlap example at line 164 has no worn shield. SPRINT-05B-LION.md lines 133\u2013137 acknowledges the remaining raw-sum behavior.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new real-component matrix and settlement code expose a remaining instance of R1-F2. The simple +1 example is repaired, but the requested combination with a competing late shield still accepts excess loss.",
        "reference": "KI09A2,mission,evidence:source:scripts/cavalier/CavalierLionWild.cs:101,evidence:source:src/KingmakerMountedCombat/Integration/CavalierLion.cs:732",
        "related_to": []
      },
      "blocking_rationale": "The earlier finding requires removal of the effective shield contribution once and absolute regressions with late stacking and nonstacking modifiers. Matching another calculation that already loses excess AC does not establish that result.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "For the recognized covered overlap, a base-10 target with a worn +1 and a competing late +4 should resolve to 10 after the effective shield is removed once. Independently valid modifiers should retain their effects.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerMountedCombat/Integration/CavalierLion.cs",
        "line": 732
      },
      "priority": "P1",
      "requested_correction": "Account for the effective shield contribution in the recognized combined removal. Bound the correction to the covered interaction, preserve independent modifiers and existing Mounted Shield accounting, and leave general native stacking and foreign hooks intact. Replace the shared-error comparison for these cases with an absolute expectation.",
      "requested_evidence": "Show the failing-before and passing-after resolved AC for worn +1 with late nonstacking +4 and worn +5 with late nonstacking +4 under the recognized penalty and Brilliant Energy. Include stacking, single-removal, independent modifier and unknown-source controls. Record the actual AC and source amounts.",
      "title": "The combined removal still deducts shield points that never raised AC",
      "trigger": "An adjacent ally has an existing shield and receives a competing temporary nonstacking shield during an attack that combines a recognized Call of the Wild shield penalty with Brilliant Energy."
    },
    {
      "acceptance_ids": [
        "KI09A3"
      ],
      "actual": "The new log checks verify the amount and presence of the Lion entry through StatModifiersBreakdown, and the sheet values are compared before and after. However, Sheet labels every raw buff and progression feature name as an icon without examining an icon, visibility or display selection. The synthetic Dance blueprint is created without an assigned icon and still appears in the printed icons column. Fact.Name is also replaced and the expected Lion name is assigned directly in the fixture.",
      "basis": {
        "consequence": "The evidence can report an icon for an effect that has no displayable icon and cannot establish the requested player-facing icon comparison. The recorded text also needs to distinguish fixture labels from observed UI names.",
        "evidence": "CavalierLionWild.cs lines 81\u201385, 105\u2013113 and 145\u2013157, CavalierLionProbe.cs lines 121 and 343, CavalierProbe.cs lines 55\u201364, and lion-checks.txt lines 67\u201376. The measured icons column contains Irresistible Dance even though the fixture creates its blueprint without assigning an icon.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The repair introduces the purported icon comparison. Its implementation and printed rows show that it enumerates raw fact names. The earlier R1-F3 request for icon output or its actual display consumer remains outstanding despite the corrected log arithmetic.",
        "reference": "KI09A3,exit:1,evidence:source:scripts/cavalier/CavalierLionWild.cs:101,evidence:source:docs/evidence/known-issues-2/lion-checks.txt",
        "related_to": []
      },
      "blocking_rationale": "KI09A3 explicitly requires comparing the ally icon, sheet and log against the contextual result. The icon portion cannot be established by renaming a raw fact inventory.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Observe the ally's icon visibility through the relevant display consumer or equivalent actual display evidence, alongside resolved AC, the sheet and the correct KMC log entry. Preserve contextual-only AC.",
      "id": "R1-F3",
      "location": {
        "file": "scripts/cavalier/CavalierLionWild.cs",
        "line": 84
      },
      "priority": "P2",
      "requested_correction": "Complete the icon comparison using the game's actual display eligibility or consumer, and describe any remaining fixture substitutions accurately. Retain the verified exact KMC entry checks and unchanged sheet checks. No permanent ally bonus or new gameplay rule is requested.",
      "requested_evidence": "Matched full, partial, displaced and bypassed cases showing the ally's displayable icon state before and after, the sheet, resolved AC and the Lion entry when applicable. Demonstrate that the observation distinguishes visible effects from hidden or iconless facts.",
      "title": "The reported ally icons are raw fact names rather than display observations",
      "trigger": "An ally has a hidden or iconless effect during the contextual shield comparison, or the attack changes what the UI would display independently of the raw fact inventory."
    },
    {
      "acceptance_ids": [
        "KI09A4"
      ],
      "actual": "The new wrapper provides a bounded selection and the handoff records both earlier deviations. The developer reports a separate 25-second execution, but the supplied transcript points only to the Candidate gate focused on Test-CavalierLion.ps1. Its log contains no foot-reader worlds or rejection checks. Neither Lion evidence file contains the focused reader output. The verified budget receipt ends at 87.08 of 90 minutes before the separately reported checks.",
      "basis": {
        "consequence": "The review cannot confirm that the new selection actually executed its four positive worlds and 19 negative controls successfully within the authorized workflow. The reader's ability to reject incorrect payment and debt records remains unverified by an inspectable execution record.",
        "evidence": "Test-CavalierPlanReader.ps1 lines 13\u201326 and Test-LiegeFootPlan.ps1 contain the intended selection and controls. The only supplied controller receipt selects Test-CavalierLion.ps1. Gate log lines 1, 2397 and 4031\u20134032 establish the executed selection and recorded allowance. The developer report identifies the separate commands as unreceipted.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new wrapper resolves the selection problem and the dated handoff acknowledges the earlier violations. The focused execution record specifically requested by R1-F5 is still absent from the available evidence.",
        "reference": "exit:2,mission,evidence:source:scripts/Test-CavalierPlanReader.ps1:25,evidence:source:docs/missions/cavalier/SPRINT-05B-LION.md:203",
        "related_to": []
      },
      "blocking_rationale": "The checkpoint requires appropriate evidence for the changed reader and compliance with the bounded validation workflow. Source inspection confirms the intended assertions but cannot confirm their execution.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "An inspectable focused execution record identifies the accepted worlds, rejection controls, result, duration and candidate or verified artifact, with the actual workflow allowance accounted for.",
      "id": "R1-F5",
      "location": {
        "file": "scripts/Test-CavalierPlanReader.ps1",
        "line": 25
      },
      "priority": "P1",
      "requested_correction": "Surface the captured output of the reported focused reader execution and reconcile the current budget disposition. If the record is unavailable, use only an authorized bounded selection after checking remaining capacity. Preserve the historical deviations and avoid repeating the broad plan or native run.",
      "requested_evidence": "A candidate-bound execution log or equivalent machine-produced record showing all four accepted worlds, all 19 expected refusals, the final count and exit result, elapsed time and current budget disposition. A separate controller receipt is unnecessary if equivalent evidence is available.",
      "title": "Focused foot-reader execution is still unconfirmed",
      "trigger": "The handoff relies on the separately reported Test-CavalierPlanReader.ps1 pass to close the earlier validation finding."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F1",
      "rationale": "The hash-pinned Call of the Wild assembly is loaded and its real suppression part, suppression component, activation prefix and both shield-removal components execute in the confirmed gate. The 50 save cases cover identifiable, unrelated and ambiguous effects, descriptor-only Charisma, suppression, Heart and existing rerolls. The handoff distinguishes inspection of the foreign Heart rewrite from execution of the bounded fixture."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F2",
      "rationale": "The simple +1 and +5 overlap cases now resolve to 10, and the stacking example passes. The competing worn and late nonstacking combination still loses AC that was never gained. The new matrix accepts that result through its single-removal comparison."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F3",
      "rationale": "The repair correctly settles KMC attribution after the calculation and checks exact +2, +1 and absent entries through the native breakdown helper. The sheet comparisons also improve the evidence. The claimed icon observations still enumerate unfiltered fact names, so the explicitly requested icon comparison remains incomplete."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F4",
      "rationale": "The supplied OLD LAPTOP extract binds run 53048810647 to 1e7af96b, its DLL, package, game, loader and verified plan identities. It records the own-turn swift payment, enemy-turn debt, next-turn consumption, exhausted-action refusal, following free swift action and restoration. The primary unknown and recovered laptop pass remain distinct."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F5",
      "rationale": "The bounded wrapper selects the intended foot cases and the handoff records the 4,244-second broad run and pre-review native launch. The only supplied execution receipt covers the separate Lion gate. The reported 25-second reader execution still lacks an inspectable record of its positive and rejection cases."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "The diagnostic now names Redirect Attack. The confirmed removal probes for TriggerAttackRule, OnAction and IsRend each require one warning naming the method, retained passive +2 AC, zero spending or debt and restored redirect behavior when the hook returns."
    }
  ],
  "request_id": "kmc-codex-kmc-ki2-09-lion-20261231180107-e51d-r02-895b61",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The repair verifies the supported foreign suppression behavior, corrects the simple combined shield loss and provisional Lion log attribution, supplies the recovered native foot-reaction observations, adds a bounded reader selection and fixes the misleading warning. Three prior obligations remain open.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Human acceptance of the contextual feedback and play experience after the required corrections.",
      "Integration, release and installation decisions remain with Howie."
    ],
    "scope_reviewed": "All six round-1 findings against KI09A1\u2013KI09A4. Adjacent paths inspected include fear eligibility and native reroll ownership, foreign buff activation, competing and force-stacking shields, Mounted Shield settlement and Brilliant Energy correction, temporary modifier cleanup, native stat breakdown, redirect payment and patch registration, foot-plan custody, shared mounted-reader helpers and restoration evidence.",
    "unresolved_questions": [
      "The handoff treats raw subtraction of competing shields as an inherited native limit. No owner amendment excludes the resulting excess loss from the required covered overlap."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
