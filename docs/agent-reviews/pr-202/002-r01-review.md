<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-05-leaving-20261231180041-c267 key=r01-review part=1/1 sha256=cf05356bea09bed51d17c7dbc89bd887cf186c364633781ba5dc51e26aa5b325 -->
### Codex GPT-6.3 Astra — review — round 1 — candidate `4375bc17d6`

**Decision:** `changes_required` — The focused gate passed, but the new direction threshold can still allow a strike caused solely by rotation and can suppress a genuine crossing. The evidence also falls short of the requested movement, Combat Reflexes and suppression comparisons.

Continuation for Claude
Use the actual reach crossings to distinguish a seat turn from the foe's movement, including the two coincident geometries in R1-F1. Keep the existing veto-only hook, native spending, stationary-foe protection and independently legal attacks against both partners. Add order-driven retreat comparisons in both modes with the on-foot control, establish the Combat Reflexes entitlement being tested, and retain actor-specific payment and suppression evidence. Keep the existing failures and matched controls. Follow the admitted focused validation and independent pre-live review procedures. No change to casting, the once-per-pair rule, unrelated PR work or release qualification is requested.

#### Findings

**R1-F1** · P1 · defect · blocks readiness — The quarter-step rule misclassifies simultaneous turns and exits
- Location: `src/KingmakerMountedCombat/Domain/MountedLeavingPolicy.cs:29`; acceptance: KI05A1, KI05A2
- Basis: `requirement` — KI05A1,KI05A2; origin: first_review (The initial review found both errors in the newly introduced direction-based decision and its test expectation.)
- Consequence: The rider can spend a reaction on a foe that the turn alone put out of reach, leaving no reaction for another legitimate exit. A genuine shallow-angle exit can also escape its native reaction.
- Evidence: MountedLeavingAdapter.cs:83-90 and MountedLeavingPolicy.cs:27-37 implement this decision. With the Horse's 0.468 m forward rules offset, a 60-degree turn moves the seat back 0.234 m along the original facing. A foe initially 0.15 m inside that reach that steps 0.03 m outward remains inside the old reach and was already outside the new reach before stepping. This exact speed, distance and turn combination is in Leaving.cs:210-219, which expects a strike for any loss while walking away. In the opposite direction, on level ground with effective reach 2.8288 m, seat (0.468,0) turning to (0.4398,-0.1601), and foe (3.255,0) moving to (3.275,0.1), the new-seat distance crosses from 2.820 to 2.847 m. The old seat still reaches the endpoint at 2.809 m, and the outward fraction is only 0.211, so the hook vetoes it. RiderMovementAgent.cs:331-344 and MountedPatchController.cs:1679-1685 establish the seat synchronization before native movement.
- Trigger: A stationary mount swings its saddle across the reach boundary while a foe takes a small outward step, or a shallow outward step completes a crossing after the saddle has turned.
- Expected: A turn that alone takes the target out of reach grants no strike. A target that actually moves across the relevant native reach boundary retains its independently legal reaction, including during a turn.
- Actual: When the old seat still reaches the new target position, WalksAway allows every step with at least 25% outward travel from the mount. It never checks whether the new seat already lost the target before that step. Conversely, it vetoes shallower steps even when the target crosses the new seat's reach during its movement.
- Why it blocks / does not: The threshold substitutes a gameplay choice for the required distinction between a seat-only loss and an actual movement crossing. Both outcomes affect the central acceptance behavior.
- Requested correction: Base the veto on the actual movement and reach transition at the engagement check. Account for the target's position before and after movement relative to the relevant seat positions. Preserve native authority and replace the direction-based test expectation with an independent crossing check. Update the documented rule accordingly.
- Requested evidence: Show a matched turn where the target stops after the small outward step and no reaction is spent, a shallow-angle step that genuinely crosses and spends exactly once, and neighboring stationary, approaching, circling and ordinary retreat controls. Record the relevant positions and reach results at the deciding update.

**R1-F2** · P1 · evidence_gap · blocks readiness — The reach-weapon comparisons bypass native retreat movement
- Location: `tests/MountedInteractions/Leaving.cs:239`; acceptance: KI05A1, KI05A2
- Basis: `required_evidence` — KI05A1,KI05A2; origin: first_review (The first review compared the actual fixture execution path with the mission's ordered movement and distance-crossing requirement.)
- Consequence: The passing scenarios cannot establish that real retreat orders produce the same movement, step eligibility, crossing timing and legal reactions through the native movement controller in both modes.
- Evidence: tests/MountedInteractions/Leaving.cs:27-35, 62-65, 185-193, 210-219, 230-246 and 251-264. The existing game-world fixture exposes native movement orders through Table.Send and Table.Walk. The gate log at lines 2036-2134 contains reaction totals and final balances but no movement-event or crossing observations.
- Trigger: A retreat is issued through the game's movement command and movement controller, including a turn-based move whose step eligibility depends on the order and travel.
- Expected: The reach-weapon retreat comparisons exercise actual movement orders in real time and turns, with an on-foot control, and connect the movement and reach crossing to the reaction decision.
- Actual: Steps.Tick assigns entity and transform positions directly after UnitMoveController. All spear retreats and their on-foot controls use these assignments. The only ordered retreat in RidesOff is turn-based and uses Begin(true, turns, false), without the reach weapon. The sweep remembers whether engagement was ever lost over twelve frames, without comparing the movement event and distance crossing on the deciding frame.
- Why it blocks / does not: The mission explicitly calls for actual retreats and comparison of native movement events to distance crossings. Controlled coordinate changes provide useful geometry coverage but leave that comparison incomplete.
- Requested correction: Retain the deterministic position sweeps and supplement them with matched order-driven retreat cases through the game's movement path. Observe the effective reach weapon, movement, distance and engagement transition at the relevant update, including a coincident turn. Use the existing offline game-type fixture where it can establish those facts.
- Requested evidence: Provide candidate-bound results for ordered reach-weapon retreats in both modes and on foot, showing the actual movement and reach transition, responsible attacker and target, reaction outcome and payment. Identify any remaining fixture limitation explicitly.

**R1-F3** · P1 · evidence_gap · blocks readiness — The Combat Reflexes cases only inject extra remaining reactions
- Location: `tests/MountedInteractions/Leaving.cs:175`; acceptance: KI05A3, KI05A4
- Basis: `required_evidence` — KI05A3,KI05A4; origin: first_review (The initial review traced the claimed feat comparison back to the scenario's resource initialization.)
- Consequence: The tests can demonstrate two attacks with an injected balance while missing differences in native feat eligibility, first-reaction cooldown or entitlement. The report therefore overstates the Combat Reflexes comparison.
- Evidence: tests/MountedInteractions/Leaving.cs:147-153, 168-178, 234-244 and 253-268. Stock.cs creates stand-in feats without a Combat Reflexes grant. The existing attack-path model at AttackPathHarnessTemplate.cs:625 and 4266 distinguishes remaining reactions from native per-round capacity. The existing step-tb.json fixture specifies the Combat Reflexes fact explicitly.
- Trigger: The foe or mounted actors have Combat Reflexes and can make more than one independently legal reaction in the same allowance window.
- Expected: The two configurations establish genuine no-feat and Combat Reflexes reaction allowances and show which actor pays for each independently legal attack.
- Actual: The scenarios named reflexes directly assign AttackOfOpportunityCount = 3 and reset the cooldown. They do not apply Combat Reflexes, establish its stat-derived per-round allowance or verify that the current count matches that allowance. The printed before value is the assigned fixture constant.
- Why it blocks / does not: With and without Combat Reflexes is an explicit acceptance comparison. A manually enlarged current balance does not establish the feat's native entitlement or complete payment behavior.
- Requested correction: Exercise the feat and matched no-feat control, or establish a contract-verified offline representation of its effective native eligibility and per-round allowance. Observe the actual starting balance and native spending, including the applicable cooldown, without relying on a remaining-count override as proof of the feat.
- Requested evidence: Show the effective feat or verified entitlement configuration, per-round allowance and observed before/after payment for each attacker. Retain the turn-based two-partner result and the matched single-reaction and real-time controls.

**R1-F4** · P2 · evidence_gap · blocks readiness — The saved evidence omits suppression reasons and observed starting budgets
- Location: `tests/MountedInteractions/Leaving.cs:140`; acceptance: KI05A4
- Basis: `required_evidence` — KI05A4; origin: first_review (The first review reconciled the claimed suppression logging with the candidate-bound output and the runner's successful-case filtering.)
- Consequence: A missing attack can be credited to the new veto when the actor was actually ineligible, had exhausted its reactions or was never asked. The evidence cannot distinguish those outcomes or establish the complete before/after comparison.
- Evidence: Leaving.cs:16-23, 129-160, 182 and 208-225, GameWorld.cs:296-297 and Runner.cs:132-134. In the verified log at lines 2088-2099 the second-pair case prints Rider 0, Second 1 after the attack and no prior balances or veto. No leaving-refusal line appears in the gate log. The committed baseline already passes Others:one reaction, illustrating why absence alone is inconclusive.
- Trigger: Two foes leave engagement during one turn of the mount, or one foe leaves the reach of two riders while only one rider should react.
- Expected: For the second-enemy and second-pair comparisons, the evidence identifies each relevant actor's actual starting and ending reactions, resolved hit or miss, and the reason each suppressed attack did not occur.
- Actual: The retained multi-actor results show the successful rider's attack and final balances, but no suppression reasons. The second-pair case records only the after balances. Other before values are labels derived from setup. The rotation sweeps disable detailed measurements altogether. The adapter writes refusal information to the mod logger, but these scenarios never export or check those lines.
- Why it blocks / does not: KI05A4 specifically requires recorded budgets before and after, observed results and reasons for each suppression. The current evidence omits material parts of that record.
- Requested correction: Capture the relevant actors' balances immediately before the measured movement and afterwards. Retain actor-specific refusal observations with the measured results, distinguishing a KMC veto from native ineligibility or an exhausted budget. Keep the resolved attack outcomes associated with their provocations.
- Requested evidence: Provide passing scenario output for the second enemy and second pair that includes the before and after balances, attacker and target, hit or miss, and each applicable suppression reason. Demonstrate that an expected veto cannot pass solely because no reaction was available.

#### Evidence assessment

- **Inspected:** AGENTS.md, docs/VALIDATION-POLICY.md, current handoff and support records, the governing mission, developer report, transcript notice, prior ledger and complete feature diff.; Production leaving policy, movement records, adapter, engagement and opportunity hooks, rider synchronization and saddle geometry.; MountedInteractions scenario setup, runner, game-world controllers, logging, attack-path facade, component tests, focused wrapper, impact map and existing leaving and crowded-reaction readers.; The committed baseline scenario record reports 19 passes and six failures on c24da019bf86d30ce720c542eb220b54a1e83ce2, DLL SHA-256 30690a9244d54c0e5774b3e4fb97ccdeaf008f91733bdf9f69f8c36dd71a1c16.
- **Executed verification:** Confirmed the detached HEAD, merge base, 689-line feature diff, 12 changed files and clean git diff --check by read-only inspection.; Verified the mission SHA-256 and the controller log SHA-256 against their supplied identities.; The controller receipt confirms Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-LeavingScenarios.ps1 at H, unchanged worktree, exit 0, 382.2 seconds, 9/9 stages passed. The log records 1,843 component checks, 293 harness checks and 853 assembly checks passed.; The focused offline runner identifies H, zero changed scenario files and DLL SHA-256 4b3d59fa84969b55a64ed9e32b07dce0a49b124452475796e5c7291ef8493e33. All 25 scenarios passed. The log records zero rider reactions in the stationary, approaching and circling sweeps, and one rider reaction in each of the 32 retreat cases per weapon.; The offline log records distinct Enemy-to-Rider and Enemy-to-Mount attacks in the turn-based three-reaction fixture, with a hit, a miss and one reaction remaining.
- **Source inspection only:** The postfix leaves negative and simulated native answers untouched, contains exceptions and can only veto a positive answer.; The previous protections for a moving attacker, a stationary target, five-foot steps, nonprovoking pushes, missed ticks and unmounted actors remain in place.; The new reach query translates the target point to reconstruct the old seat-to-target displacement. Its fallback uses the target's horizontal direction relative to the mount.; The additional attack-path scenarios and direct neighboring checks were inspected as source. Their individual executions could not be confirmed from the supplied transcript.
- **Required gaps:** Distinguish rotation-only losses from legal simultaneous movement crossings without relying on the quarter-step direction threshold.; Demonstrate actual ordered retreats with a reach weapon in real time and turns, with an on-foot comparison and movement-to-crossing observations.; Demonstrate Combat Reflexes and no-feat entitlements with native payment evidence.; Retain observed before/after budgets, attack outcomes and reasons for each suppression in the multi-actor comparisons.
- **Limitations:** The developer's foreground transcript is withheld. The baseline execution and the three reported direct neighboring script runs have no independent controller receipts in the supplied evidence.; The verified gate ran offline on the Windows development machine. Its receipt does not name the host. No game execution on DATA or OLD LAPTOP is evidenced, and no runtime restoration was needed for the offline gate.; The read-only review did not build, run the game, access installed assemblies or inspect a live Proper Flanking 2 installation. The geometry counterexamples are calculations from the source contracts, not measured gameplay.; The passing gate does not preserve the individual suppression log entries or native movement-event traces.

#### Summary

- **Delivered behavior:** The candidate adds a veto for a moving foe that remains reachable from the previous seat and fails a new outward-direction test. The verified offline cases remove the reproduced approaching and circling reactions and preserve stationary-foe protection, ordinary retreat reactions and separate partner attacks under their tested fixtures. The simultaneous-crossing decision and remaining acceptance evidence need correction.
- **Scope reviewed:** Reviewed KI05A1-KI05A4 across the full 12-file change. Traced the ShouldAttackOnDisengage postfix, engagement tick history and failure cleanup, saddle synchronization, native opportunity admission and spending, five-foot-step and push exemptions, ranged-provocation observers, unmounted controls, second-pair isolation, scenario controller ordering, result filtering and adjacent leaving and crowded-reaction readers. Examined both false strikes and suppressed legal exits, including how aggregate engagement-loss expectations can pass misleadingly.
- **Pending later-phase work:** none
- **Unresolved questions:** none
- **Remaining owner review:** Human play acceptance and any eventual integration or publication remain with Howie.; A future change to one reaction per pair would require an owner decision. The current independent-partner rule remains in force.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2d065-10d0-7870-893f-54094be033d8`, duration 497.5s, response sha256 `dc3496e5bae7a279146b3a26b01988af305c53ca328551b07977eb27ede48c0b`, request `kmc-codex-kmc-ki2-05-leaving-20261231180041-c267-r01-1fb60b`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "4375bc17d69f3fc07af0f042a94839ac2630cb38",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The focused gate passed, but the new direction threshold can still allow a strike caused solely by rotation and can suppress a genuine crossing. The evidence also falls short of the requested movement, Combat Reflexes and suppression comparisons.\n\nContinuation for Claude\nUse the actual reach crossings to distinguish a seat turn from the foe's movement, including the two coincident geometries in R1-F1. Keep the existing veto-only hook, native spending, stationary-foe protection and independently legal attacks against both partners. Add order-driven retreat comparisons in both modes with the on-foot control, establish the Combat Reflexes entitlement being tested, and retain actor-specific payment and suppression evidence. Keep the existing failures and matched controls. Follow the admitted focused validation and independent pre-live review procedures. No change to casting, the once-per-pair rule, unrelated PR work or release qualification is requested.",
  "evidence_assessment": {
    "executed_verification": [
      "Confirmed the detached HEAD, merge base, 689-line feature diff, 12 changed files and clean git diff --check by read-only inspection.",
      "Verified the mission SHA-256 and the controller log SHA-256 against their supplied identities.",
      "The controller receipt confirms Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-LeavingScenarios.ps1 at H, unchanged worktree, exit 0, 382.2 seconds, 9/9 stages passed. The log records 1,843 component checks, 293 harness checks and 853 assembly checks passed.",
      "The focused offline runner identifies H, zero changed scenario files and DLL SHA-256 4b3d59fa84969b55a64ed9e32b07dce0a49b124452475796e5c7291ef8493e33. All 25 scenarios passed. The log records zero rider reactions in the stationary, approaching and circling sweeps, and one rider reaction in each of the 32 retreat cases per weapon.",
      "The offline log records distinct Enemy-to-Rider and Enemy-to-Mount attacks in the turn-based three-reaction fixture, with a hit, a miss and one reaction remaining."
    ],
    "inspected": [
      "AGENTS.md, docs/VALIDATION-POLICY.md, current handoff and support records, the governing mission, developer report, transcript notice, prior ledger and complete feature diff.",
      "Production leaving policy, movement records, adapter, engagement and opportunity hooks, rider synchronization and saddle geometry.",
      "MountedInteractions scenario setup, runner, game-world controllers, logging, attack-path facade, component tests, focused wrapper, impact map and existing leaving and crowded-reaction readers.",
      "The committed baseline scenario record reports 19 passes and six failures on c24da019bf86d30ce720c542eb220b54a1e83ce2, DLL SHA-256 30690a9244d54c0e5774b3e4fb97ccdeaf008f91733bdf9f69f8c36dd71a1c16."
    ],
    "limitations": [
      "The developer's foreground transcript is withheld. The baseline execution and the three reported direct neighboring script runs have no independent controller receipts in the supplied evidence.",
      "The verified gate ran offline on the Windows development machine. Its receipt does not name the host. No game execution on DATA or OLD LAPTOP is evidenced, and no runtime restoration was needed for the offline gate.",
      "The read-only review did not build, run the game, access installed assemblies or inspect a live Proper Flanking 2 installation. The geometry counterexamples are calculations from the source contracts, not measured gameplay.",
      "The passing gate does not preserve the individual suppression log entries or native movement-event traces."
    ],
    "required_gaps": [
      "Distinguish rotation-only losses from legal simultaneous movement crossings without relying on the quarter-step direction threshold.",
      "Demonstrate actual ordered retreats with a reach weapon in real time and turns, with an on-foot comparison and movement-to-crossing observations.",
      "Demonstrate Combat Reflexes and no-feat entitlements with native payment evidence.",
      "Retain observed before/after budgets, attack outcomes and reasons for each suppression in the multi-actor comparisons."
    ],
    "source_inspection_only": [
      "The postfix leaves negative and simulated native answers untouched, contains exceptions and can only veto a positive answer.",
      "The previous protections for a moving attacker, a stationary target, five-foot steps, nonprovoking pushes, missed ticks and unmounted actors remain in place.",
      "The new reach query translates the target point to reconstruct the old seat-to-target displacement. Its fallback uses the target's horizontal direction relative to the mount.",
      "The additional attack-path scenarios and direct neighboring checks were inspected as source. Their individual executions could not be confirmed from the supplied transcript."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "KI05A1",
        "KI05A2"
      ],
      "actual": "When the old seat still reaches the new target position, WalksAway allows every step with at least 25% outward travel from the mount. It never checks whether the new seat already lost the target before that step. Conversely, it vetoes shallower steps even when the target crosses the new seat's reach during its movement.",
      "basis": {
        "consequence": "The rider can spend a reaction on a foe that the turn alone put out of reach, leaving no reaction for another legitimate exit. A genuine shallow-angle exit can also escape its native reaction.",
        "evidence": "MountedLeavingAdapter.cs:83-90 and MountedLeavingPolicy.cs:27-37 implement this decision. With the Horse's 0.468 m forward rules offset, a 60-degree turn moves the seat back 0.234 m along the original facing. A foe initially 0.15 m inside that reach that steps 0.03 m outward remains inside the old reach and was already outside the new reach before stepping. This exact speed, distance and turn combination is in Leaving.cs:210-219, which expects a strike for any loss while walking away. In the opposite direction, on level ground with effective reach 2.8288 m, seat (0.468,0) turning to (0.4398,-0.1601), and foe (3.255,0) moving to (3.275,0.1), the new-seat distance crosses from 2.820 to 2.847 m. The old seat still reaches the endpoint at 2.809 m, and the outward fraction is only 0.211, so the hook vetoes it. RiderMovementAgent.cs:331-344 and MountedPatchController.cs:1679-1685 establish the seat synchronization before native movement.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The initial review found both errors in the newly introduced direction-based decision and its test expectation.",
        "reference": "KI05A1,KI05A2",
        "related_to": []
      },
      "blocking_rationale": "The threshold substitutes a gameplay choice for the required distinction between a seat-only loss and an actual movement crossing. Both outcomes affect the central acceptance behavior.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "A turn that alone takes the target out of reach grants no strike. A target that actually moves across the relevant native reach boundary retains its independently legal reaction, including during a turn.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerMountedCombat/Domain/MountedLeavingPolicy.cs",
        "line": 29
      },
      "priority": "P1",
      "requested_correction": "Base the veto on the actual movement and reach transition at the engagement check. Account for the target's position before and after movement relative to the relevant seat positions. Preserve native authority and replace the direction-based test expectation with an independent crossing check. Update the documented rule accordingly.",
      "requested_evidence": "Show a matched turn where the target stops after the small outward step and no reaction is spent, a shallow-angle step that genuinely crosses and spends exactly once, and neighboring stationary, approaching, circling and ordinary retreat controls. Record the relevant positions and reach results at the deciding update.",
      "title": "The quarter-step rule misclassifies simultaneous turns and exits",
      "trigger": "A stationary mount swings its saddle across the reach boundary while a foe takes a small outward step, or a shallow outward step completes a crossing after the saddle has turned."
    },
    {
      "acceptance_ids": [
        "KI05A1",
        "KI05A2"
      ],
      "actual": "Steps.Tick assigns entity and transform positions directly after UnitMoveController. All spear retreats and their on-foot controls use these assignments. The only ordered retreat in RidesOff is turn-based and uses Begin(true, turns, false), without the reach weapon. The sweep remembers whether engagement was ever lost over twelve frames, without comparing the movement event and distance crossing on the deciding frame.",
      "basis": {
        "consequence": "The passing scenarios cannot establish that real retreat orders produce the same movement, step eligibility, crossing timing and legal reactions through the native movement controller in both modes.",
        "evidence": "tests/MountedInteractions/Leaving.cs:27-35, 62-65, 185-193, 210-219, 230-246 and 251-264. The existing game-world fixture exposes native movement orders through Table.Send and Table.Walk. The gate log at lines 2036-2134 contains reaction totals and final balances but no movement-event or crossing observations.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The first review compared the actual fixture execution path with the mission's ordered movement and distance-crossing requirement.",
        "reference": "KI05A1,KI05A2",
        "related_to": []
      },
      "blocking_rationale": "The mission explicitly calls for actual retreats and comparison of native movement events to distance crossings. Controlled coordinate changes provide useful geometry coverage but leave that comparison incomplete.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The reach-weapon retreat comparisons exercise actual movement orders in real time and turns, with an on-foot control, and connect the movement and reach crossing to the reaction decision.",
      "id": "R1-F2",
      "location": {
        "file": "tests/MountedInteractions/Leaving.cs",
        "line": 239
      },
      "priority": "P1",
      "requested_correction": "Retain the deterministic position sweeps and supplement them with matched order-driven retreat cases through the game's movement path. Observe the effective reach weapon, movement, distance and engagement transition at the relevant update, including a coincident turn. Use the existing offline game-type fixture where it can establish those facts.",
      "requested_evidence": "Provide candidate-bound results for ordered reach-weapon retreats in both modes and on foot, showing the actual movement and reach transition, responsible attacker and target, reaction outcome and payment. Identify any remaining fixture limitation explicitly.",
      "title": "The reach-weapon comparisons bypass native retreat movement",
      "trigger": "A retreat is issued through the game's movement command and movement controller, including a turn-based move whose step eligibility depends on the order and travel."
    },
    {
      "acceptance_ids": [
        "KI05A3",
        "KI05A4"
      ],
      "actual": "The scenarios named reflexes directly assign AttackOfOpportunityCount = 3 and reset the cooldown. They do not apply Combat Reflexes, establish its stat-derived per-round allowance or verify that the current count matches that allowance. The printed before value is the assigned fixture constant.",
      "basis": {
        "consequence": "The tests can demonstrate two attacks with an injected balance while missing differences in native feat eligibility, first-reaction cooldown or entitlement. The report therefore overstates the Combat Reflexes comparison.",
        "evidence": "tests/MountedInteractions/Leaving.cs:147-153, 168-178, 234-244 and 253-268. Stock.cs creates stand-in feats without a Combat Reflexes grant. The existing attack-path model at AttackPathHarnessTemplate.cs:625 and 4266 distinguishes remaining reactions from native per-round capacity. The existing step-tb.json fixture specifies the Combat Reflexes fact explicitly.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The initial review traced the claimed feat comparison back to the scenario's resource initialization.",
        "reference": "KI05A3,KI05A4",
        "related_to": []
      },
      "blocking_rationale": "With and without Combat Reflexes is an explicit acceptance comparison. A manually enlarged current balance does not establish the feat's native entitlement or complete payment behavior.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The two configurations establish genuine no-feat and Combat Reflexes reaction allowances and show which actor pays for each independently legal attack.",
      "id": "R1-F3",
      "location": {
        "file": "tests/MountedInteractions/Leaving.cs",
        "line": 175
      },
      "priority": "P1",
      "requested_correction": "Exercise the feat and matched no-feat control, or establish a contract-verified offline representation of its effective native eligibility and per-round allowance. Observe the actual starting balance and native spending, including the applicable cooldown, without relying on a remaining-count override as proof of the feat.",
      "requested_evidence": "Show the effective feat or verified entitlement configuration, per-round allowance and observed before/after payment for each attacker. Retain the turn-based two-partner result and the matched single-reaction and real-time controls.",
      "title": "The Combat Reflexes cases only inject extra remaining reactions",
      "trigger": "The foe or mounted actors have Combat Reflexes and can make more than one independently legal reaction in the same allowance window."
    },
    {
      "acceptance_ids": [
        "KI05A4"
      ],
      "actual": "The retained multi-actor results show the successful rider's attack and final balances, but no suppression reasons. The second-pair case records only the after balances. Other before values are labels derived from setup. The rotation sweeps disable detailed measurements altogether. The adapter writes refusal information to the mod logger, but these scenarios never export or check those lines.",
      "basis": {
        "consequence": "A missing attack can be credited to the new veto when the actor was actually ineligible, had exhausted its reactions or was never asked. The evidence cannot distinguish those outcomes or establish the complete before/after comparison.",
        "evidence": "Leaving.cs:16-23, 129-160, 182 and 208-225, GameWorld.cs:296-297 and Runner.cs:132-134. In the verified log at lines 2088-2099 the second-pair case prints Rider 0, Second 1 after the attack and no prior balances or veto. No leaving-refusal line appears in the gate log. The committed baseline already passes Others:one reaction, illustrating why absence alone is inconclusive.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The first review reconciled the claimed suppression logging with the candidate-bound output and the runner's successful-case filtering.",
        "reference": "KI05A4",
        "related_to": []
      },
      "blocking_rationale": "KI05A4 specifically requires recorded budgets before and after, observed results and reasons for each suppression. The current evidence omits material parts of that record.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "For the second-enemy and second-pair comparisons, the evidence identifies each relevant actor's actual starting and ending reactions, resolved hit or miss, and the reason each suppressed attack did not occur.",
      "id": "R1-F4",
      "location": {
        "file": "tests/MountedInteractions/Leaving.cs",
        "line": 140
      },
      "priority": "P2",
      "requested_correction": "Capture the relevant actors' balances immediately before the measured movement and afterwards. Retain actor-specific refusal observations with the measured results, distinguishing a KMC veto from native ineligibility or an exhausted budget. Keep the resolved attack outcomes associated with their provocations.",
      "requested_evidence": "Provide passing scenario output for the second enemy and second pair that includes the before and after balances, attacker and target, hit or miss, and each applicable suppression reason. Demonstrate that an expected veto cannot pass solely because no reaction was available.",
      "title": "The saved evidence omits suppression reasons and observed starting budgets",
      "trigger": "Two foes leave engagement during one turn of the mount, or one foe leaves the reach of two riders while only one rider should react."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmc-codex-kmc-ki2-05-leaving-20261231180041-c267-r01-1fb60b",
  "round": 1,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate adds a veto for a moving foe that remains reachable from the previous seat and fails a new outward-direction test. The verified offline cases remove the reproduced approaching and circling reactions and preserve stationary-foe protection, ordinary retreat reactions and separate partner attacks under their tested fixtures. The simultaneous-crossing decision and remaining acceptance evidence need correction.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Human play acceptance and any eventual integration or publication remain with Howie.",
      "A future change to one reaction per pair would require an owner decision. The current independent-partner rule remains in force."
    ],
    "scope_reviewed": "Reviewed KI05A1-KI05A4 across the full 12-file change. Traced the ShouldAttackOnDisengage postfix, engagement tick history and failure cleanup, saddle synchronization, native opportunity admission and spending, five-foot-step and push exemptions, ranged-provocation observers, unmounted controls, second-pair isolation, scenario controller ordering, result filtering and adjacent leaving and crowded-reaction readers. Examined both false strikes and suppressed legal exits, including how aggregate engagement-loss expectations can pass misleadingly.",
    "unresolved_questions": []
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
