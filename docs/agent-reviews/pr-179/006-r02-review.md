<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r02-review part=1/1 sha256=e915bda7cc15482a26b767d4b41b5b87f0f019ce834c808b237027879751d366 -->
### Codex GPT-6.3 Astra — review — round 2 — candidate `28751b54ab`

**Decision:** `changes_required` — The offline Candidate gate passed on DATA. Four prior repairs are verified. Six obligations remain open, including three recovery assertions that cannot read the states produced by their actual plans. The experiment is not yet suitable for launch.

Continuation for Claude
Establish the exact native restrictions and Standard-slot ownership at the mount's replan. Correct the ordinary replacement-target reach measurement, distinguish effective target loss from unrelated interruption, and make the recovery and first-turn observations match the runtime records. Exercise the repaired readers with production-shaped positive and negative records. Supply candidate-bound results for the applicable Cavalier plan checks alongside the focused gate.

Keep the command-local isolation and verified reader repairs. Stay within the enrolled budget, existing safety guards and focused validation scope. Obtain the required independent review before launching Kingmaker. Gameplay measurements and actual restoration evidence remain for the later phase.

#### Findings

**R1-F1** · P1 · required_gap · blocks readiness — The command-local override still lacks proof of exact native entitlement
- Location: `src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs:3015`; acceptance: exit:2, mission
- Basis: `requirement` — mission,exit:2,evidence:source:src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs:2991-3024,evidence:source:scripts/Test-MmrAttackOrdersNativeContract.ps1:163-188,evidence:source:scripts/Test-MountedPounceStart.ps1:61-85; origin: new_evidence (The replacement command-local implementation and its newly supplied installed-contract and planner evidence resolve the ambient permission issue but leave the original entitlement and active-slot obligation unverified.)
- Consequence: The command can request an unconditional full plan without establishing that the ride is the only restriction being disregarded. The experiment cannot distinguish the intended exception from overriding another native limitation.
- Evidence: MountedPairAttackCommand.cs lines 2995–3024 set and clear the switch. The Standard check in MountedCombatController.ChargeFollowThrough.cs line 168 follows Run, and the charge revalidation at lines 1208–1214 of MountedPairAttackCommand.cs is conditional on chargeMode. Test-MmrAttackOrdersNativeContract.ps1 lines 77–85 identify the separate EnabledFullAttack input. PairedActivationControls.cs lines 206–236 and PairedMovementInputPolicy.cs lines 8–22 preserve independent attack-mode choices. The new contract and model tests do not establish equivalence for that input.
- Trigger: A Pouncing mount has a separate attack-mode restriction when its turn-based strike replans, or its Standard slot changes before that planning boundary.
- Expected: The exact charging mount command may disregard its forced ride during native planning while preserving independent native restrictions and command ownership.
- Actual: StartNativeAttack now scopes ForceFullAttack to this command and clears it in finally. However, its turn-based permission depends only on combat mode and IsMoveActionRestricted once Pounce is selected. It neither establishes current Standard-slot ownership at that boundary nor distinguishes the ride from an independently selected attack mode. The installed-contract checks establish call sites and relative call order without establishing the relevant conditional branches in InitAttacks. The stand-in planner omits the separate EnabledFullAttack input and Standard-slot ownership.
- Why it blocks / does not: The mission expressly requires the active Standard slot and exact reason for disregarding the movement restriction to be verified before trusting this engine change.
- Requested correction: Establish ownership and the full native eligibility decision at the planning boundary. Preserve independent restrictions or supply specific installed control-flow evidence establishing which restrictions stock Pounce legitimately ignores and why ownership is guaranteed. Keep the command-local cleanup.
- Requested evidence: Focused evidence for an owning eligible charge, a displaced or non-owning command, a separate attack-mode restriction and a lost move action. Establish the installed planner branches governing ForceFullAttack and the native charge comparison. Retain the nested, cancellation, exception and ordinary-attack regressions.

**R1-F2** · P2 · defect · blocks readiness — The replacement-target observer still grants charge-only reach
- Location: `src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierPlanSteps.cs:1761`; acceptance: exit:1, exit:2, mission
- Basis: `requirement` — mission,exit:1,exit:2,evidence:source:scripts/runtime/CavalierPlan.ps1:746-758,evidence:source:scripts/Test-MountedPounceReader.ps1:141-154; origin: new_evidence (The newly supplied ordinary-carry measurement and reader tests expose a remaining mismatch with the original requirement to establish ordinary reach without transferring the charge allowance.)
- Consequence: The experiment can classify a replacement just outside ordinary reach as eligible. In particular, the interrupted case can claim a reachable second enemy without ever attempting an ordinary strike that would expose the discrepancy.
- Evidence: RuntimeAutomationHost.CavalierPlanSteps.cs lines 1757–1761 and 1886–1889 use the same tolerance-inclusive helper for alternate foes. MountedPairSingleAttack.cs lines 214–221 add that tolerance only for a matching MountChargeTarget. MountedCombatController.ChargeFollowThrough.cs lines 63–69 exclude the other foe from that identity. CavalierPlan.ps1 lines 741–758 accept the reported reach, and the new negative tests use distances well beyond the tolerance boundary.
- Trigger: The second enemy stands, for example, 2.43 m away when the ordinary attack reaches 2.40 m and the charged attack reaches 2.45 m.
- Expected: The original charged enemy receives the documented charge tolerance. An ordinary replacement is evaluated with its own native weapon reach at loss and admission.
- Actual: The repair correctly separates the original charge measurement from the carried command and validates its roll and position. However, PlanMountReach adds the 0.05 m charge tolerance to every foe. Both meanwhile.others and carried.reach use that inflated value for the ordinary replacement. Test-KmcPlanReached and Assert-KmcPlanOtherStrike accept those numbers directly.
- Why it blocks / does not: The target-loss control must establish that its alternate enemy was eligible under the ordinary attack rules. The reader currently gives that enemy the charge-only reach allowance.
- Requested correction: Separate the charged and ordinary reach measurements, or record the actual ordinary admission radius. Apply the ordinary measurement to the alternate foe at the loss boundary and to the carried strike. Preserve the repaired command, roll, payment and stationary-position checks.
- Requested evidence: A boundary regression accepting an ordinary foe inside its own radius and rejecting one just outside it but within the additional 5 cm, including the second-foe control during an interrupted routine. Retain a positive charged-target tolerance case.

**R1-F4** · P1 · defect · blocks readiness — An unexplained native interrupt can satisfy the target-loss case
- Location: `scripts/runtime/CavalierPlan.ps1:701`; acceptance: exit:1, mission
- Basis: `requirement` — mission,exit:1,evidence:source:scripts/Test-MountedPounceReader.ps1:127-139; origin: new_evidence (The new exact-count and cause tests confirm the repaired swing boundary but leave the originally requested causal distinction unresolved for native interruptions.)
- Consequence: An unrelated native interruption followed by the requested death can pass as proof that target loss terminated the remaining Pounce swings.
- Evidence: CavalierPlan.ps1 lines 698–704 accept Unrecorded. RuntimeAutomationHost.CavalierPlanSteps.cs lines 1770–1777 record the requested intervention. CavalierPlanTrace.cs line 1080 emits ObservedEndCause. MountedPairAttackCommand.cs lines 267–293 maintain the native terminal branch separately, and MountedAttackExecutionPolicy.cs lines 107–149 and 207–235 distinguish target, capability and other native interruptions. The new tests swap explicit TargetInvalid and Cancelled causes without exercising ambiguous native termination.
- Trigger: After the third swing a native interruption ends the attack before the requested death becomes effective, and the target is dead by the end of the step.
- Expected: The effective death or Stop and the command's terminal disposition establish the same cause, with no subsequent swing or replacement.
- Actual: The repaired cut branch now requires exactly the observed three swings and an Interrupt after the intervention request. For death it accepts either TargetInvalid or Unrecorded, then checks for a dead target at step end. The trace captures the general end cause without the separate native terminal branch. The kill intervention records completion when ForceKill is requested.
- Why it blocks / does not: The target-loss experiment must distinguish termination due to the effective loss from a coincidental cancellation or actor restriction.
- Requested correction: Correlate effective target invalidation with the command terminal and expose the applicable native branch or equivalent causal evidence. Accept legitimate native target-loss endings and the drained Stop path. Treat unexplained termination as inconclusive or failed.
- Requested evidence: Production-shaped positive records for explicit and native target-loss endings and Stop. Reject an unrelated native capability or pending interruption, death effective only after termination, an unexplained cause and additional attacks.

**R1-F7** · P1 · defect · blocks readiness — The three recovery assertions require states their waits never record
- Location: `scripts/runtime/MountedPounceChecks.ps1:83`; acceptance: exit:1, exit:2, mission
- Basis: `requirement` — mission,exit:1,exit:2,evidence:source:scripts/runtime/MountedPounceChecks.ps1:82-88,evidence:source:scripts/runtime/cavalier-plans/bearboar-smilodon-charge.json:38-40; origin: new_evidence (The new recovery waits and reader establish a longer interval but introduce a deterministic disagreement between the fixture output and the asserted states.)
- Consequence: A legitimate quiet recovery cannot pass the real reader in the first-batch Smilodon case or the delayed and Stop controls. An earlier cancellation or loss of reach can also invalidate the intended opportunity to repeat.
- Evidence: MountedPounceChecks.ps1 lines 82–88 read the wait states. The unnamed waits occur at bearboar-smilodon-charge.json line 39, pounce-late.json line 39 and pounce-open.json line 53. PlanStepUnits.cs lines 11–18 and RuntimeAutomationHost.CavalierPlan.cs lines 197–210 determine the recorded units. RuntimeAutomationHost.CavalierPlanSteps.cs lines 102–107 and 2107 distinguish observation from elapsed-time waiting. Get-KmcPlanState throws at CavalierPlan.ps1 line 534. Test-MountedPounceReader.ps1 lines 57–60 invent the missing after states.
- Trigger: The real-time Smilodon completes its first charge and the eight-second quiet wait completes normally, or the equivalent delayed or Stop wait completes.
- Expected: The actual fixture records a recovered mount beside the same available enemy through the observation window, with no repeat attack or payment and any fixture cancellation explicitly accounted for.
- Actual: Assert-PounceQuiet requires mount and enemy state from the wait step. The quiet, rest and rest-2 steps are unnamed eight-second waits. PlanStepUnits.Named returns no units for any of them, so their after arrays contain neither state. PlanAwait records elapsed time without result.units. The synthetic Add-Wait helper supplies both missing states manually. The reach check also uses the earlier charge record, and fixture cancellation through PlanSettleOrder is unaccounted for.
- Why it blocks / does not: The mission specifically requires the first-batch real-time Smilodon to establish no second routine after recovery. The current plan cannot produce the record its reader requires.
- Requested correction: Provide an actual state observation after each timed wait and bind the reader to it. Establish current reach and readiness, account for orderStopped or equivalent fixture intervention, and check the entire interval for repeat commands, attacks and spending. Refresh affected plan hashes.
- Requested evidence: An offline positive using the state shape actually emitted for the declared wait and observation steps. Reject missing state, early recovery checks, unavailable or out-of-reach targets, a repeat routine or payment and fixture cancellation that masks the behavior under test.

**R1-F9** · P2 · required_gap · blocks readiness — The paired-turn reader discards turns before the first charge
- Location: `scripts/runtime/MountedPounceChecks.ps1:77`; acceptance: exit:1, mission
- Basis: `requirement` — mission,exit:1,evidence:source:scripts/runtime/MountedPounceChecks.ps1:66-79,evidence:source:scripts/Test-MountedPounceReader.ps1:199-207; origin: new_evidence (The supplied turn-sequence implementation and synthetic examples cover intervening turns but leave the original initial-activation and fixture-ended-turn obligation open.)
- Consequence: An independent mount turn consumed while seeking the first rider turn, or a skipped initial rider activation, can pass the supposed paired-turn control.
- Evidence: MountedPounceChecks.ps1 lines 74–79 search backwards for a rider start and skip all preceding starts. RuntimeAutomationHost.CavalierPlanSteps.cs lines 2035–2066 show that the fixture can end a controllable turn and logs it in result.ended. The pounce-turns plan waits for the rider after giving the mount higher initiative. Test-MountedPounceReader.ps1 lines 199–207 insert a rogue mount turn only after the first tested command.
- Trigger: With the mount first in initiative, the fixture passes a mount-owned turn before the rider starts, followed by otherwise correct paired turns and charge records.
- Expected: The first relevant initiative and turn events through subsequent tested activations establish exactly one rider-owned paired turn per expected round, with no independently consumed mount turn or stolen rider activation.
- Actual: Assert-PounceInitiative now verifies the rolled order and the opening assertion checks the mount's waiting and payment flags. Assert-PounceTurns starts its comparison at the last rider turn start before the first command. It discards earlier starts and never checks the fixture's ended-turn records.
- Why it blocks / does not: Both initiative arrangements must demonstrate that the paired turn preserves activation ownership from the start of the encounter.
- Requested correction: Anchor the first comparison to the encounter's initial activation history and inspect the relevant fixture-ended turns. Preserve the repaired initiative-score, opening-exemption and subsequent-round checks.
- Requested evidence: Positive records for both initiative arrangements. Reject a mount-owned turn before the first rider start, an initial rider turn consumed by the fixture, duplicate preparation and a missing activation. Include the actual ended-turn record shape.

**R1-F10** · P2 · evidence_gap · blocks readiness — The affected Cavalier plan validation remains outstanding
- Location: `scripts/Test-MountedPounceSelection.ps1:7`; acceptance: exit:2, mission
- Basis: `required_evidence` — mission,exit:2,evidence:gate:focused#ca83a59018=passed,evidence:source:scripts/Test-MountedPounceSelection.ps1:7-33; origin: new_evidence (The new receipt resolves most of the earlier execution-evidence gap and confirms the remaining omission from the mission's focused selection.)
- Consequence: The changed plan documents, reviewed request admission, compiled engine contracts and applicable shared charge-reader controls lack the required confirmed validation before launch.
- Evidence: The controller log lines 3745–3759 identify all twelve executed checks. Test-MountedPounceSelection.ps1 lines 3–8 exclude the plan suite. Test-CavalierPlan.ps1 lines 3–8, 54–65, 97–103, 291–293 and 717 cover distinct applicable checks, including the modified candidate run declarations and mounted-charge controls. The developer validation record explicitly marks that selection unfinished.
- Trigger: The candidate proceeds to its first game run using the successful twelve-script selection as evidence that all mission-selected offline checks are complete.
- Expected: The planned and executed selection supplies verifiable results for the affected Cavalier plan checks, including relevant compiled engine, fixture admission and mounted-charge reader controls.
- Actual: The exact-candidate receipt confirms the twelve focused scripts and the Candidate stages. Test-MountedPounceSelection explicitly excludes Test-CavalierPlan.ps1. The developer reports that its plan suite, including Test-MountChargePlan.ps1, was not run on this candidate. The supplied records also contain no Test-Tiers -Plan selection output.
- Why it blocks / does not: The controller gate passed. Mission section 4 additionally requires planning and confirming the applicable Cavalier plan checks before the first launch, and the modified fixture evidence contains material discrepancies.
- Requested correction: Supply the planned selection and execute the applicable Cavalier plan checks or demonstrably equivalent focused coverage on the reviewed inputs. Preserve the existing gate results, identify incomplete shards and stay within the assigned validation limits.
- Requested evidence: Candidate-bound selection output and actual pass/fail records for the applicable plan admission, foundation, compiled engine and mounted-charge checks, including the repaired reader regressions. Report any remaining failed or incomplete checks explicitly.

#### Prior finding assessments

- **R1-F1** — `fix_rejected` — The ambient postfix exception is removed, and the command-local switch and finally cleanup address nested-command leakage. The remaining active-slot and independent-restriction guarantees are not established by the supplied planner model or installed-contract checks.
- **R1-F2** — `fix_rejected` — The original measured-field mismatch is corrected. The carried command, roll, stationary position and ordinary payment are now checked. The alternate foe still receives the charge-only 5 cm in both reach observations, leaving the ordinary eligibility requirement unresolved.
- **R1-F3** — `fix_verified` — The affected counting sites materialize the swing pipeline as arrays. The recorded focused tests exercise the actual assertions under StrictMode with zero, one, two and three delivered rows, including refusals for truncated rider routines.
- **R1-F4** — `fix_rejected` — Exact interrupted-prefix counts, terminal ordering, replacement rejection and the drained Stop summary are corrected. An Unrecorded interruption still passes the death case without establishing effective target loss as its cause.
- **R1-F5** — `fix_verified` — The reader correlates the previous payment's expiration with the rider and mount strike starts, checks the observed initial debt, and bounds subsequent action debt from both directions through step completion. The focused regressions cover premature starts, refunds, duplicate debits and skipped-strike spending.
- **R1-F6** — `fix_verified` — The requested reaction command identity is retained. The assertion binds that command to the delivered opportunity, target and roll between Pounce swings and independently excludes charge flags and bonus sources. The recorded negative cases exercise timing, command and roll isolation.
- **R1-F7** — `fix_rejected` — The eight-second waits extend the observation window. Their actual runtime records lack both states required by the new assertion, while the synthetic positive supplies those fields manually. Current reach and the effect of fixture cancellation also remain unresolved.
- **R1-F8** — `fix_verified` — The trace records the admitted and rebuilt weapon lists. The reader compares delivery in native order, accepts an additional planned weapon use, checks interrupted prefixes and retains independent fixture expectations, including an explicit Elk gore requirement. Actual native rebuilding remains a later measurement.
- **R1-F9** — `fix_rejected` — The initiative comparison, opening waiting state, exemption expiry and intervening paired-turn checks are substantial repairs. The first activation history and fixture-ended turns are still excluded from the verdict.
- **R1-F10** — `fix_rejected` — The new controller receipt verifies the previously unconfirmed planner, reader, opening, rider, paired activation and native-binding checks on DATA. The applicable Cavalier plan selection remains expressly unrun and lacks candidate-bound execution evidence.

#### Evidence assessment

- **Inspected:** Mission, applicable repository instructions, validation policy, current handoff, developer report, transcript guide, prior findings ledger, changed-file inventory and controller receipt.; The full correction diff and the relevant original feature changes against b7e7052696f45aa133722322dc9a94d5fe618f5d, including adjacent command admission, movement, retargeting, terminal handling and paired-turn code.; Installed-contract inspection scripts and their recorded outputs, planner model, domain tests, shared and case-specific readers, trace producers, plan manifests, fixture admission and existing guarded transaction checks.
- **Executed verification:** Independently confirmed the detached HEAD, inspected the repair diff from fe46ee853a920b22438e9fb91f0b43d6b3241151 and checked both the repair and feature diffs for whitespace errors.; Recomputed the mission and controller gate log hashes. The log SHA-256 is ce5c265cecf7af24be94ed5c99bf6ce1588ec01e73988a9556c17325c567728e and matches the receipt for the exact candidate.; Confirmed the controller-recorded DATA offline Candidate gate completed in 575.2 seconds with nine stages passed, zero failed and an unchanged worktree. The Kingmaker assembly checks reported 853 passes and zero failures.; Confirmed all twelve focused scripts exited successfully on DATA, including 62 stand-in planner checks and 112 synthetic Pounce reader checks. The recorded product SHA-256 is 5dadfb750e6d5c0b98078b827a0d73532a64d7d0a3d22a587961b6d7c0734ae7.; Independently checked the eleven proposed case documents against their normalized manifest hashes, assertion files and save-step contents. The chosen-pounce hash is 30753c16f97f0ad766eb0585c36c7c8f267abeccf90203428dcbf644c3d1bdc2.
- **Source inspection only:** Command-local ForceFullAttack lifetime, immediate and delayed ownership, ordinary fallback admission, native terminal branch recording and the relationship between the runtime trace and the PowerShell assertions.; The recovery-state omission, charge-only reach tolerance on alternate foes, acceptance of an unrecorded interruption and skipped initial turn history were established by tracing the actual producers and consumers.; The existing guarded launcher and restoration design remain in place. Their operation during a live attempt belongs to the later checkpoint.
- **Required gaps:** The exact restriction and Standard-slot guarantees for the command-local full-attack override remain unverified.; The replacement-target reach, interruption cause, recovery observation and initial paired-turn checks still have material discrepancies.; The applicable Cavalier plan validation and planned selection record remain unconfirmed on this candidate.
- **Limitations:** The reviewer used read-only inspection. No builds, installation inspection, deployment, game launches or native tests were performed by the reviewer on DATA or OLD LAPTOP.; The foreground developer transcript was withheld. The controller receipt confirms the recorded offline gate. Separate archived-run comparisons, historical waits and trial mutations lack independently inspectable execution records.; Installed engine behavior was assessed through the supplied contract checks and their outputs. The actual native attack replan, timing, animation and restoration remain unobserved at this checkpoint.

#### Summary

- **Delivered behavior:** The candidate replaces the shared planning exception with a command-local native switch, retains live Pounce selection and adds detailed command, weapon, reaction, action and turn observations. The DATA offline build and focused gate passed. Swing cardinality, payment tracking, reaction identity and native weapon-plan comparison repairs are verified at the offline checkpoint. Actual mounted Pounce behavior remains unmeasured.
- **Scope reviewed:** Reviewed the 28-file correction and relevant full feature changes, including StrikeWithRider, TryExecuteAction, StartNativeAttack, RiderFullAttackRestrictionPostfix, paired actor attack-mode selection, OnAction, MountedChargeMountService, TryContinueRoutineOnNextTarget, TryCarryOrderPastFallenTarget, AfterMountStrike, SettleChargePush, Stop and drained-charge cleanup. Inspected adjacent native admission and terminal branches, PlanSettleOrder, PlanStepUnits, PlanNextTurn, CavalierPlanTrace, shared readers, individual plan assertions, focused test selection, manifest admission and guarded restoration contracts.
- **Pending later-phase work:** After the pre-launch findings are resolved and independently reviewed, execute the authorized guarded cases beginning with chosen-pounce on the machine selected by the required availability check.; Collect the immediate and delayed native attack sequences, changing eligibility, both initiative arrangements, target-loss and reaction isolation, Mighty Charge ordering, ordinary and unmounted controls, and recovery evidence.; Preserve build, package, fixture and reader identities, per-run logs, failed evidence and exact restoration dispositions for the final independent review.
- **Unresolved questions:** Which exact installed planner branches establish equivalence between the paid command-local override and stock Pounce when a separate attack-mode restriction is present?; Whether the game rebuilds the admitted weapon list as expected, and whether the delayed and three-swing interventions occur at their predicted times, remains for native observation.
- **Remaining owner review:** Howie retains visual and gameplay acceptance, final review of the measured behavior and the merge decision for draft PR #179.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c7da-e2d0-77f3-bb09-ab22488076c9`, duration 693.2s, response sha256 `74f5be490cc2e8b63fab03d6fa3d632d0f5a434e180d560ceea8cd377fb92940`, request `kmc-codex-mounted-charge-pounce-20261230101048-6c18-r02-1dd0eb`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "28751b54abea8dc536af3b80d712d0cc569ecd00",
  "checkpoint_id": "before-native",
  "checkpoint_type": "intermediate",
  "decision": "changes_required",
  "decision_rationale": "The offline Candidate gate passed on DATA. Four prior repairs are verified. Six obligations remain open, including three recovery assertions that cannot read the states produced by their actual plans. The experiment is not yet suitable for launch.\n\nContinuation for Claude\nEstablish the exact native restrictions and Standard-slot ownership at the mount's replan. Correct the ordinary replacement-target reach measurement, distinguish effective target loss from unrelated interruption, and make the recovery and first-turn observations match the runtime records. Exercise the repaired readers with production-shaped positive and negative records. Supply candidate-bound results for the applicable Cavalier plan checks alongside the focused gate.\n\nKeep the command-local isolation and verified reader repairs. Stay within the enrolled budget, existing safety guards and focused validation scope. Obtain the required independent review before launching Kingmaker. Gameplay measurements and actual restoration evidence remain for the later phase.",
  "evidence_assessment": {
    "executed_verification": [
      "Independently confirmed the detached HEAD, inspected the repair diff from fe46ee853a920b22438e9fb91f0b43d6b3241151 and checked both the repair and feature diffs for whitespace errors.",
      "Recomputed the mission and controller gate log hashes. The log SHA-256 is ce5c265cecf7af24be94ed5c99bf6ce1588ec01e73988a9556c17325c567728e and matches the receipt for the exact candidate.",
      "Confirmed the controller-recorded DATA offline Candidate gate completed in 575.2 seconds with nine stages passed, zero failed and an unchanged worktree. The Kingmaker assembly checks reported 853 passes and zero failures.",
      "Confirmed all twelve focused scripts exited successfully on DATA, including 62 stand-in planner checks and 112 synthetic Pounce reader checks. The recorded product SHA-256 is 5dadfb750e6d5c0b98078b827a0d73532a64d7d0a3d22a587961b6d7c0734ae7.",
      "Independently checked the eleven proposed case documents against their normalized manifest hashes, assertion files and save-step contents. The chosen-pounce hash is 30753c16f97f0ad766eb0585c36c7c8f267abeccf90203428dcbf644c3d1bdc2."
    ],
    "inspected": [
      "Mission, applicable repository instructions, validation policy, current handoff, developer report, transcript guide, prior findings ledger, changed-file inventory and controller receipt.",
      "The full correction diff and the relevant original feature changes against b7e7052696f45aa133722322dc9a94d5fe618f5d, including adjacent command admission, movement, retargeting, terminal handling and paired-turn code.",
      "Installed-contract inspection scripts and their recorded outputs, planner model, domain tests, shared and case-specific readers, trace producers, plan manifests, fixture admission and existing guarded transaction checks."
    ],
    "limitations": [
      "The reviewer used read-only inspection. No builds, installation inspection, deployment, game launches or native tests were performed by the reviewer on DATA or OLD LAPTOP.",
      "The foreground developer transcript was withheld. The controller receipt confirms the recorded offline gate. Separate archived-run comparisons, historical waits and trial mutations lack independently inspectable execution records.",
      "Installed engine behavior was assessed through the supplied contract checks and their outputs. The actual native attack replan, timing, animation and restoration remain unobserved at this checkpoint."
    ],
    "required_gaps": [
      "The exact restriction and Standard-slot guarantees for the command-local full-attack override remain unverified.",
      "The replacement-target reach, interruption cause, recovery observation and initial paired-turn checks still have material discrepancies.",
      "The applicable Cavalier plan validation and planned selection record remain unconfirmed on this candidate."
    ],
    "source_inspection_only": [
      "Command-local ForceFullAttack lifetime, immediate and delayed ownership, ordinary fallback admission, native terminal branch recording and the relationship between the runtime trace and the PowerShell assertions.",
      "The recovery-state omission, charge-only reach tolerance on alternate foes, acceptance of an unrecorded interruption and skipped initial turn history were established by tracing the actual producers and consumers.",
      "The existing guarded launcher and restoration design remain in place. Their operation during a live attempt belongs to the later checkpoint."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "exit:2",
        "mission"
      ],
      "actual": "StartNativeAttack now scopes ForceFullAttack to this command and clears it in finally. However, its turn-based permission depends only on combat mode and IsMoveActionRestricted once Pounce is selected. It neither establishes current Standard-slot ownership at that boundary nor distinguishes the ride from an independently selected attack mode. The installed-contract checks establish call sites and relative call order without establishing the relevant conditional branches in InitAttacks. The stand-in planner omits the separate EnabledFullAttack input and Standard-slot ownership.",
      "basis": {
        "consequence": "The command can request an unconditional full plan without establishing that the ride is the only restriction being disregarded. The experiment cannot distinguish the intended exception from overriding another native limitation.",
        "evidence": "MountedPairAttackCommand.cs lines 2995\u20133024 set and clear the switch. The Standard check in MountedCombatController.ChargeFollowThrough.cs line 168 follows Run, and the charge revalidation at lines 1208\u20131214 of MountedPairAttackCommand.cs is conditional on chargeMode. Test-MmrAttackOrdersNativeContract.ps1 lines 77\u201385 identify the separate EnabledFullAttack input. PairedActivationControls.cs lines 206\u2013236 and PairedMovementInputPolicy.cs lines 8\u201322 preserve independent attack-mode choices. The new contract and model tests do not establish equivalence for that input.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The replacement command-local implementation and its newly supplied installed-contract and planner evidence resolve the ambient permission issue but leave the original entitlement and active-slot obligation unverified.",
        "reference": "mission,exit:2,evidence:source:src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs:2991-3024,evidence:source:scripts/Test-MmrAttackOrdersNativeContract.ps1:163-188,evidence:source:scripts/Test-MountedPounceStart.ps1:61-85",
        "related_to": []
      },
      "blocking_rationale": "The mission expressly requires the active Standard slot and exact reason for disregarding the movement restriction to be verified before trusting this engine change.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The exact charging mount command may disregard its forced ride during native planning while preserving independent native restrictions and command ownership.",
      "id": "R1-F1",
      "location": {
        "file": "src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs",
        "line": 3015
      },
      "priority": "P1",
      "requested_correction": "Establish ownership and the full native eligibility decision at the planning boundary. Preserve independent restrictions or supply specific installed control-flow evidence establishing which restrictions stock Pounce legitimately ignores and why ownership is guaranteed. Keep the command-local cleanup.",
      "requested_evidence": "Focused evidence for an owning eligible charge, a displaced or non-owning command, a separate attack-mode restriction and a lost move action. Establish the installed planner branches governing ForceFullAttack and the native charge comparison. Retain the nested, cancellation, exception and ordinary-attack regressions.",
      "title": "The command-local override still lacks proof of exact native entitlement",
      "trigger": "A Pouncing mount has a separate attack-mode restriction when its turn-based strike replans, or its Standard slot changes before that planning boundary."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "exit:2",
        "mission"
      ],
      "actual": "The repair correctly separates the original charge measurement from the carried command and validates its roll and position. However, PlanMountReach adds the 0.05 m charge tolerance to every foe. Both meanwhile.others and carried.reach use that inflated value for the ordinary replacement. Test-KmcPlanReached and Assert-KmcPlanOtherStrike accept those numbers directly.",
      "basis": {
        "consequence": "The experiment can classify a replacement just outside ordinary reach as eligible. In particular, the interrupted case can claim a reachable second enemy without ever attempting an ordinary strike that would expose the discrepancy.",
        "evidence": "RuntimeAutomationHost.CavalierPlanSteps.cs lines 1757\u20131761 and 1886\u20131889 use the same tolerance-inclusive helper for alternate foes. MountedPairSingleAttack.cs lines 214\u2013221 add that tolerance only for a matching MountChargeTarget. MountedCombatController.ChargeFollowThrough.cs lines 63\u201369 exclude the other foe from that identity. CavalierPlan.ps1 lines 741\u2013758 accept the reported reach, and the new negative tests use distances well beyond the tolerance boundary.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The newly supplied ordinary-carry measurement and reader tests expose a remaining mismatch with the original requirement to establish ordinary reach without transferring the charge allowance.",
        "reference": "mission,exit:1,exit:2,evidence:source:scripts/runtime/CavalierPlan.ps1:746-758,evidence:source:scripts/Test-MountedPounceReader.ps1:141-154",
        "related_to": []
      },
      "blocking_rationale": "The target-loss control must establish that its alternate enemy was eligible under the ordinary attack rules. The reader currently gives that enemy the charge-only reach allowance.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The original charged enemy receives the documented charge tolerance. An ordinary replacement is evaluated with its own native weapon reach at loss and admission.",
      "id": "R1-F2",
      "location": {
        "file": "src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierPlanSteps.cs",
        "line": 1761
      },
      "priority": "P2",
      "requested_correction": "Separate the charged and ordinary reach measurements, or record the actual ordinary admission radius. Apply the ordinary measurement to the alternate foe at the loss boundary and to the carried strike. Preserve the repaired command, roll, payment and stationary-position checks.",
      "requested_evidence": "A boundary regression accepting an ordinary foe inside its own radius and rejecting one just outside it but within the additional 5 cm, including the second-foe control during an interrupted routine. Retain a positive charged-target tolerance case.",
      "title": "The replacement-target observer still grants charge-only reach",
      "trigger": "The second enemy stands, for example, 2.43 m away when the ordinary attack reaches 2.40 m and the charged attack reaches 2.45 m."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "mission"
      ],
      "actual": "The repaired cut branch now requires exactly the observed three swings and an Interrupt after the intervention request. For death it accepts either TargetInvalid or Unrecorded, then checks for a dead target at step end. The trace captures the general end cause without the separate native terminal branch. The kill intervention records completion when ForceKill is requested.",
      "basis": {
        "consequence": "An unrelated native interruption followed by the requested death can pass as proof that target loss terminated the remaining Pounce swings.",
        "evidence": "CavalierPlan.ps1 lines 698\u2013704 accept Unrecorded. RuntimeAutomationHost.CavalierPlanSteps.cs lines 1770\u20131777 record the requested intervention. CavalierPlanTrace.cs line 1080 emits ObservedEndCause. MountedPairAttackCommand.cs lines 267\u2013293 maintain the native terminal branch separately, and MountedAttackExecutionPolicy.cs lines 107\u2013149 and 207\u2013235 distinguish target, capability and other native interruptions. The new tests swap explicit TargetInvalid and Cancelled causes without exercising ambiguous native termination.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new exact-count and cause tests confirm the repaired swing boundary but leave the originally requested causal distinction unresolved for native interruptions.",
        "reference": "mission,exit:1,evidence:source:scripts/Test-MountedPounceReader.ps1:127-139",
        "related_to": []
      },
      "blocking_rationale": "The target-loss experiment must distinguish termination due to the effective loss from a coincidental cancellation or actor restriction.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The effective death or Stop and the command's terminal disposition establish the same cause, with no subsequent swing or replacement.",
      "id": "R1-F4",
      "location": {
        "file": "scripts/runtime/CavalierPlan.ps1",
        "line": 701
      },
      "priority": "P1",
      "requested_correction": "Correlate effective target invalidation with the command terminal and expose the applicable native branch or equivalent causal evidence. Accept legitimate native target-loss endings and the drained Stop path. Treat unexplained termination as inconclusive or failed.",
      "requested_evidence": "Production-shaped positive records for explicit and native target-loss endings and Stop. Reject an unrelated native capability or pending interruption, death effective only after termination, an unexplained cause and additional attacks.",
      "title": "An unexplained native interrupt can satisfy the target-loss case",
      "trigger": "After the third swing a native interruption ends the attack before the requested death becomes effective, and the target is dead by the end of the step."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "exit:2",
        "mission"
      ],
      "actual": "Assert-PounceQuiet requires mount and enemy state from the wait step. The quiet, rest and rest-2 steps are unnamed eight-second waits. PlanStepUnits.Named returns no units for any of them, so their after arrays contain neither state. PlanAwait records elapsed time without result.units. The synthetic Add-Wait helper supplies both missing states manually. The reach check also uses the earlier charge record, and fixture cancellation through PlanSettleOrder is unaccounted for.",
      "basis": {
        "consequence": "A legitimate quiet recovery cannot pass the real reader in the first-batch Smilodon case or the delayed and Stop controls. An earlier cancellation or loss of reach can also invalidate the intended opportunity to repeat.",
        "evidence": "MountedPounceChecks.ps1 lines 82\u201388 read the wait states. The unnamed waits occur at bearboar-smilodon-charge.json line 39, pounce-late.json line 39 and pounce-open.json line 53. PlanStepUnits.cs lines 11\u201318 and RuntimeAutomationHost.CavalierPlan.cs lines 197\u2013210 determine the recorded units. RuntimeAutomationHost.CavalierPlanSteps.cs lines 102\u2013107 and 2107 distinguish observation from elapsed-time waiting. Get-KmcPlanState throws at CavalierPlan.ps1 line 534. Test-MountedPounceReader.ps1 lines 57\u201360 invent the missing after states.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The new recovery waits and reader establish a longer interval but introduce a deterministic disagreement between the fixture output and the asserted states.",
        "reference": "mission,exit:1,exit:2,evidence:source:scripts/runtime/MountedPounceChecks.ps1:82-88,evidence:source:scripts/runtime/cavalier-plans/bearboar-smilodon-charge.json:38-40",
        "related_to": []
      },
      "blocking_rationale": "The mission specifically requires the first-batch real-time Smilodon to establish no second routine after recovery. The current plan cannot produce the record its reader requires.",
      "blocks_readiness": true,
      "category": "defect",
      "expected": "The actual fixture records a recovered mount beside the same available enemy through the observation window, with no repeat attack or payment and any fixture cancellation explicitly accounted for.",
      "id": "R1-F7",
      "location": {
        "file": "scripts/runtime/MountedPounceChecks.ps1",
        "line": 83
      },
      "priority": "P1",
      "requested_correction": "Provide an actual state observation after each timed wait and bind the reader to it. Establish current reach and readiness, account for orderStopped or equivalent fixture intervention, and check the entire interval for repeat commands, attacks and spending. Refresh affected plan hashes.",
      "requested_evidence": "An offline positive using the state shape actually emitted for the declared wait and observation steps. Reject missing state, early recovery checks, unavailable or out-of-reach targets, a repeat routine or payment and fixture cancellation that masks the behavior under test.",
      "title": "The three recovery assertions require states their waits never record",
      "trigger": "The real-time Smilodon completes its first charge and the eight-second quiet wait completes normally, or the equivalent delayed or Stop wait completes."
    },
    {
      "acceptance_ids": [
        "exit:1",
        "mission"
      ],
      "actual": "Assert-PounceInitiative now verifies the rolled order and the opening assertion checks the mount's waiting and payment flags. Assert-PounceTurns starts its comparison at the last rider turn start before the first command. It discards earlier starts and never checks the fixture's ended-turn records.",
      "basis": {
        "consequence": "An independent mount turn consumed while seeking the first rider turn, or a skipped initial rider activation, can pass the supposed paired-turn control.",
        "evidence": "MountedPounceChecks.ps1 lines 74\u201379 search backwards for a rider start and skip all preceding starts. RuntimeAutomationHost.CavalierPlanSteps.cs lines 2035\u20132066 show that the fixture can end a controllable turn and logs it in result.ended. The pounce-turns plan waits for the rider after giving the mount higher initiative. Test-MountedPounceReader.ps1 lines 199\u2013207 insert a rogue mount turn only after the first tested command.",
        "kind": "requirement",
        "origin": "new_evidence",
        "origin_rationale": "The supplied turn-sequence implementation and synthetic examples cover intervening turns but leave the original initial-activation and fixture-ended-turn obligation open.",
        "reference": "mission,exit:1,evidence:source:scripts/runtime/MountedPounceChecks.ps1:66-79,evidence:source:scripts/Test-MountedPounceReader.ps1:199-207",
        "related_to": []
      },
      "blocking_rationale": "Both initiative arrangements must demonstrate that the paired turn preserves activation ownership from the start of the encounter.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The first relevant initiative and turn events through subsequent tested activations establish exactly one rider-owned paired turn per expected round, with no independently consumed mount turn or stolen rider activation.",
      "id": "R1-F9",
      "location": {
        "file": "scripts/runtime/MountedPounceChecks.ps1",
        "line": 77
      },
      "priority": "P2",
      "requested_correction": "Anchor the first comparison to the encounter's initial activation history and inspect the relevant fixture-ended turns. Preserve the repaired initiative-score, opening-exemption and subsequent-round checks.",
      "requested_evidence": "Positive records for both initiative arrangements. Reject a mount-owned turn before the first rider start, an initial rider turn consumed by the fixture, duplicate preparation and a missing activation. Include the actual ended-turn record shape.",
      "title": "The paired-turn reader discards turns before the first charge",
      "trigger": "With the mount first in initiative, the fixture passes a mount-owned turn before the rider starts, followed by otherwise correct paired turns and charge records."
    },
    {
      "acceptance_ids": [
        "exit:2",
        "mission"
      ],
      "actual": "The exact-candidate receipt confirms the twelve focused scripts and the Candidate stages. Test-MountedPounceSelection explicitly excludes Test-CavalierPlan.ps1. The developer reports that its plan suite, including Test-MountChargePlan.ps1, was not run on this candidate. The supplied records also contain no Test-Tiers -Plan selection output.",
      "basis": {
        "consequence": "The changed plan documents, reviewed request admission, compiled engine contracts and applicable shared charge-reader controls lack the required confirmed validation before launch.",
        "evidence": "The controller log lines 3745\u20133759 identify all twelve executed checks. Test-MountedPounceSelection.ps1 lines 3\u20138 exclude the plan suite. Test-CavalierPlan.ps1 lines 3\u20138, 54\u201365, 97\u2013103, 291\u2013293 and 717 cover distinct applicable checks, including the modified candidate run declarations and mounted-charge controls. The developer validation record explicitly marks that selection unfinished.",
        "kind": "required_evidence",
        "origin": "new_evidence",
        "origin_rationale": "The new receipt resolves most of the earlier execution-evidence gap and confirms the remaining omission from the mission's focused selection.",
        "reference": "mission,exit:2,evidence:gate:focused#ca83a59018=passed,evidence:source:scripts/Test-MountedPounceSelection.ps1:7-33",
        "related_to": []
      },
      "blocking_rationale": "The controller gate passed. Mission section 4 additionally requires planning and confirming the applicable Cavalier plan checks before the first launch, and the modified fixture evidence contains material discrepancies.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The planned and executed selection supplies verifiable results for the affected Cavalier plan checks, including relevant compiled engine, fixture admission and mounted-charge reader controls.",
      "id": "R1-F10",
      "location": {
        "file": "scripts/Test-MountedPounceSelection.ps1",
        "line": 7
      },
      "priority": "P2",
      "requested_correction": "Supply the planned selection and execute the applicable Cavalier plan checks or demonstrably equivalent focused coverage on the reviewed inputs. Preserve the existing gate results, identify incomplete shards and stay within the assigned validation limits.",
      "requested_evidence": "Candidate-bound selection output and actual pass/fail records for the applicable plan admission, foundation, compiled engine and mounted-charge checks, including the repaired reader regressions. Report any remaining failed or incomplete checks explicitly.",
      "title": "The affected Cavalier plan validation remains outstanding",
      "trigger": "The candidate proceeds to its first game run using the successful twelve-script selection as evidence that all mission-selected offline checks are complete."
    }
  ],
  "prior_finding_assessments": [
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F1",
      "rationale": "The ambient postfix exception is removed, and the command-local switch and finally cleanup address nested-command leakage. The remaining active-slot and independent-restriction guarantees are not established by the supplied planner model or installed-contract checks."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F2",
      "rationale": "The original measured-field mismatch is corrected. The carried command, roll, stationary position and ordinary payment are now checked. The alternate foe still receives the charge-only 5 cm in both reach observations, leaving the ordinary eligibility requirement unresolved."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F3",
      "rationale": "The affected counting sites materialize the swing pipeline as arrays. The recorded focused tests exercise the actual assertions under StrictMode with zero, one, two and three delivered rows, including refusals for truncated rider routines."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F4",
      "rationale": "Exact interrupted-prefix counts, terminal ordering, replacement rejection and the drained Stop summary are corrected. An Unrecorded interruption still passes the death case without establishing effective target loss as its cause."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F5",
      "rationale": "The reader correlates the previous payment's expiration with the rider and mount strike starts, checks the observed initial debt, and bounds subsequent action debt from both directions through step completion. The focused regressions cover premature starts, refunds, duplicate debits and skipped-strike spending."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F6",
      "rationale": "The requested reaction command identity is retained. The assertion binds that command to the delivered opportunity, target and roll between Pounce swings and independently excludes charge flags and bonus sources. The recorded negative cases exercise timing, command and roll isolation."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F7",
      "rationale": "The eight-second waits extend the observation window. Their actual runtime records lack both states required by the new assertion, while the synthetic positive supplies those fields manually. Current reach and the effect of fixture cancellation also remain unresolved."
    },
    {
      "assessment": "fix_verified",
      "finding_id": "R1-F8",
      "rationale": "The trace records the admitted and rebuilt weapon lists. The reader compares delivery in native order, accepts an additional planned weapon use, checks interrupted prefixes and retains independent fixture expectations, including an explicit Elk gore requirement. Actual native rebuilding remains a later measurement."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F9",
      "rationale": "The initiative comparison, opening waiting state, exemption expiry and intervening paired-turn checks are substantial repairs. The first activation history and fixture-ended turns are still excluded from the verdict."
    },
    {
      "assessment": "fix_rejected",
      "finding_id": "R1-F10",
      "rationale": "The new controller receipt verifies the previously unconfirmed planner, reader, opening, rider, paired activation and native-binding checks on DATA. The applicable Cavalier plan selection remains expressly unrun and lacks candidate-bound execution evidence."
    }
  ],
  "request_id": "kmc-codex-mounted-charge-pounce-20261230101048-6c18-r02-1dd0eb",
  "round": 2,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The candidate replaces the shared planning exception with a command-local native switch, retains live Pounce selection and adds detailed command, weapon, reaction, action and turn observations. The DATA offline build and focused gate passed. Swing cardinality, payment tracking, reaction identity and native weapon-plan comparison repairs are verified at the offline checkpoint. Actual mounted Pounce behavior remains unmeasured.",
    "pending_later_phase_work": [
      "After the pre-launch findings are resolved and independently reviewed, execute the authorized guarded cases beginning with chosen-pounce on the machine selected by the required availability check.",
      "Collect the immediate and delayed native attack sequences, changing eligibility, both initiative arrangements, target-loss and reaction isolation, Mighty Charge ordering, ordinary and unmounted controls, and recovery evidence.",
      "Preserve build, package, fixture and reader identities, per-run logs, failed evidence and exact restoration dispositions for the final independent review."
    ],
    "remaining_owner_review": [
      "Howie retains visual and gameplay acceptance, final review of the measured behavior and the merge decision for draft PR #179."
    ],
    "scope_reviewed": "Reviewed the 28-file correction and relevant full feature changes, including StrikeWithRider, TryExecuteAction, StartNativeAttack, RiderFullAttackRestrictionPostfix, paired actor attack-mode selection, OnAction, MountedChargeMountService, TryContinueRoutineOnNextTarget, TryCarryOrderPastFallenTarget, AfterMountStrike, SettleChargePush, Stop and drained-charge cleanup. Inspected adjacent native admission and terminal branches, PlanSettleOrder, PlanStepUnits, PlanNextTurn, CavalierPlanTrace, shared readers, individual plan assertions, focused test selection, manifest admission and guarded restoration contracts.",
    "unresolved_questions": [
      "Which exact installed planner branches establish equivalence between the paid command-local override and stock Pounce when a separate attack-mode restriction is present?",
      "Whether the game rebuilds the admitted weapon list as expected, and whether the delayed and three-swing interventions occur at their predicted times, remains for native observation."
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
