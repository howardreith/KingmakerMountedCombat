<!-- agent-review:v1 enrollment=kmc-codex-resized-riders-20261229081811-a6f9 key=r04-review part=1/1 sha256=edb73b28502f5839e81c9437abe31c31a0b45ebe151f934fe0fa115b063e7be7 -->
### Codex GPT-6.3 Astra — review — round 4 — candidate `0067d505d8`

**Decision:** `changes_required` — The timed native experiment demonstrates the walking defect and its successful repair. The remaining blockers concern required native coverage, the reduced-Bear transition observer, verification of one DATA recovery, and the accuracy of the handoff.

Continuation for Claude

Reconcile the outstanding DATA settings recovery before further live work. Preserve the failed transaction and obtain verifiable evidence of the owner's disposition of the changed settings. Do not overwrite newer settings or restore a historical installation snapshot. Complete the two-pair exploration restoration and missing native boundary observations. Strengthen the reduced-Bear experiment so it exercises and measures the simultaneous transition that previously caused a sudden drop. Obtain the required independent review before using changed diagnostics or product code live, then run the affected checks under the existing guards and allowance. Retain the successful walking evidence, the controlled turn-based refusal, all earlier failures and the separate primary and recovered laptop verdicts. Correct the handoff using the recorded run identities, durations and restoration outcomes. Keep the PR in draft and preserve the mission's scope and permissions.

#### Findings

**R4-F1** · P1 · evidence_gap · blocks readiness — Resolve the incomplete DATA settings restoration record
- Location: `CURRENT.md:304`; acceptance: exit:3, mission
- Basis: `required_evidence` — exit:3,mission; origin: first_review (This is the first final review of the live transactions and their restoration records.)
- Consequence: The owner cannot distinguish a verified, explicitly accepted settings change from an unresolved change to the actual installation. A later run restoring its own baseline cannot establish the earlier transaction's disposition.
- Evidence: The original runtime-result.json reports an unrelated UMM parameter change. orchestration.json records restoration-blocked and profile-cache-changes.json records false. The combined transaction subsequently reached restored at 17:37:31 UTC with matching Mods and save digests. The original Params.xml snapshot hash starts 777c6ac5 and the next DATA snapshot starts b3492fee. Recover-KingmakerRuntimeTransaction.ps1:118-125 verifies the combined transaction, while Invoke-KingmakerRuntimeScenario.ps1:1949-1958 separately verifies settings and writes the missing profile settlement marker.
- Trigger: Reviewing the first DATA horse-fades attempt and the subsequent recovery after the loader changed Params.xml.
- Expected: Every live attempt has verified restoration for each protected surface, with any owner-directed exception independently attributable and its accepted resulting state recorded accurately.
- Actual: The earlier DATA run cav08-plan-horse-fades-01 ended with restoration-blocked, saveProtectionPassed=false and profileBytesRestoredExactly=false. Its subsequent combined recovery verifies Mods and protected saves. The handoff says the owner chose to keep the current loader and game settings, but the supplied evidence does not establish that disposition or complete the separate settings verification. The developer report nevertheless declares restored_confirmed.
- Why it blocks / does not: The final checkpoint explicitly requires verified restoration after every attempt, including failures. The combined recovery covers only part of this failed transaction.
- Requested correction: Reconcile the failed settings settlement with the actual owner decision and the preserved transaction records. Distinguish the verified Mods and saves from the retained loader and game settings. Correct the overall restoration claim. If the disposition cannot be established, keep live work stopped for owner resolution. Preserve the current installation and the original failure evidence.
- Requested evidence: Supply a traceable owner disposition covering the retained settings and a per-surface reconciliation against the recorded before and accepted after state, or a guarded recovery receipt establishing verified restoration. Retain the original FAIL and the later combined recovery verdict separately.

**R4-F2** · P1 · evidence_gap · blocks readiness — Exercise one invalid pair during native exploration restoration
- Location: `CURRENT.md:63`; acceptance: exit:2, mission
- Basis: `required_evidence` — exit:2,mission; origin: first_review (The final native evidence makes the distinction between in-world invalidation and archive restoration observable for the first time.)
- Consequence: A failure in native PostLoad eligibility, pair retirement or presentation import could discard the valid exploration pair or revive the invalid one while all supplied native runs still pass.
- Evidence: OLD LAPTOP 52783866633 has saveRequestCount=0 and ends with invalidate, one-left, off-two and release. DATA cav07-bearboar-cold-bear-saveboth-01 has one presentation restoration. Both closing-save loads have zero. The cited six-pair adapter explicitly records nativeInvoked=false and tests/Chunk7Diagnostics/SixPairArchiveAdapterTemplate.cs:168-171 substitutes Resolve and OrdinarySizeExpiry using a TooSmall set. The native archive path invokes the actual resolver at MountedPersistenceService.World.cs:516-528.
- Trigger: Loading an exploration save containing two mounted pairs when only one pair no longer meets the current-size rule.
- Expected: A native exploration archive containing two mounted pairs restores the still-eligible pair once and leaves only the size-ineligible pair on foot. The combat all-pairs rule remains strict.
- Actual: The final two-pair run exercises an ordinary dismount in the running world. It never saves or reloads. The single-pair cold load restores a valid pair and waits another 90 game seconds for the mount to shrink. The paused and turn-based closing saves already have the rider on foot when committed.
- Why it blocks / does not: The mission expressly requires two exploration pairs with only one invalid at restoration. The existing simulated adapter and running-world control do not exercise that native boundary.
- Requested correction: Exercise the required two-pair restoration in a qualified disposable fixture on the final relevant build. Establish that both saved relationships are present and exactly one has lost its size gap when native restoration evaluates them. Preserve the strict combat controls.
- Requested evidence: Provide the producer and fresh-load records with the two saved identities, effective sizes at restoration, exact surviving pair and profile, retired rider on foot, retained action and control state, no new Mount execution or preparation, and verified transaction restoration.

**R4-F3** · P1 · evidence_gap · blocks readiness — Measure the simultaneous Bear resize through saddle removal
- Location: `src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.BarebackPlan.cs:625`; acceptance: exit:2, mission
- Basis: `required_evidence` — exit:2,mission; origin: first_review (The first final review can compare the actual native event ordering and sample counts with the simultaneous resize regression and reader.)
- Consequence: The previously demonstrated one-frame saddle-loss drop, transient crossed legs or a discontinuous rule position can escape the passing reader. Settled screenshots and legal extrema do not establish continuity.
- Evidence: OLD LAPTOP 52775189793 applies Reduce Person at frame 4355 and removes Animal Growth at 4357, then repeats at 4917 and 4919. The less interval records 32 samples, zero framesResizing, hip heights from 0.0401 to 0.2495 m and maximum rule distance 0.1515 m. PlanSeatSampling.cs:41 enables every-frame resize sampling only for small-enlarged. RuntimeAutomationHost.BarebackPlan.cs:625-626 otherwise samples every sixth frame. BarebackSeatChecks.ps1:203-214 checks bounds without consecutive deltas. CURRENT.md:355-358 identifies a prior 22.4 cm drop specifically when both changes precede model movement.
- Trigger: Reduce Person begins as Animal Growth ends, before the rider and Bear models have moved toward their new scales.
- Expected: The native experiment demonstrates a reduced human remaining seated as the Bear shrinks and loses its saddle, with a continuous seat and rule position and correctly separated legs through the change.
- Actual: The reduced-Bear plan changes the two facts in separate steps two frames apart. Its interval observer samples every sixth frame and records extrema. The reader describes every-frame verification but cannot distinguish a smooth transition from a sudden change between two otherwise legal poses.
- Why it blocks / does not: The required observation concerns the transition itself. The present experiment can pass without exercising or detecting the documented failure mode.
- Requested correction: Make the bounded experiment exercise both size changes before the relevant model update, preserving legal ordering. Capture consecutive drawn frames or equivalent continuous measurements across saddle removal and assess the change in seat and rule position as well as leg placement. Add reader regressions for a sudden drop, a transient crossing or reach jump, and missing transition coverage.
- Requested evidence: Show the native event and pose ordering, the saddle disappearance, uninterrupted observations across the change, evaluated seat and rule-position deltas, leg separation, retained pair identity and dismounted models. Demonstrate that a discontinuous trace with individually legal endpoints fails the reader.

**R4-F4** · P2 · evidence_gap · blocks readiness — Complete native ownership, rig, polymorph and smaller-mount checks
- Location: `CURRENT.md:63`; acceptance: exit:2, mission
- Basis: `required_evidence` — exit:2,mission; origin: first_review (These native boundary observations are due at the final checkpoint and were absent from the submitted run set.)
- Consequence: A mistake in the live target, ownership, model or polymorph adapters could admit an invalid pair or report a misleading eligibility result despite the passing policy tests.
- Evidence: CURRENT.md:63 and the developer report identify the unplayed boundaries. The final native seat and refusal records include Medium/Medium and Large/Large, along with legal gaps. SmallProfilePolicyTests.cs:351-356 supplies the size predicate to the action context. SupportedMountedProfile.cs:193-245 obtains effective sizes, active polymorph state and the original Small rig from native objects.
- Trigger: A player considers Mount with a strictly smaller companion or an otherwise sufficiently large but ineligible target or body.
- Expected: Native controls reject a strictly smaller mount, another owner's companion, an unsupported rig and a polymorphed participant. The nearest valid owned companion remains usable.
- Actual: The final evidence establishes equal-size refusal and larger gaps. Wrong owner, unsupported body and polymorph are explicitly listed as offline only. I found no final native observation of a companion strictly smaller than its rider. The simulated policy matrix supplies the ownership, rig and size inputs that the live adapters must derive.
- Why it blocks / does not: The mission requests these boundaries in Kingmaker and separately permits policy coverage for sizes the fixtures cannot create. The supported extreme-size policy tests do not close the remaining native boundary cases.
- Requested correction: Complete the missing native refusal observations using bounded, declared scenarios and qualified disposable fixtures. Isolate each non-size refusal with an otherwise legal gap and preserve nearby positive controls. Keep the genuine policy-only extreme-size results separately identified.
- Requested evidence: Supply final relevant native records showing the participants and effective sizes, relevant ownership, rig or polymorph state, control or command refusal, no resulting pair or inappropriate debit, and a valid neighboring case. Record machine, build and restoration for each run.

**R4-F5** · P2 · required_gap · blocks readiness — Reconcile the final handoff with actual run provenance and costs
- Location: `CURRENT.md:11`; acceptance: exit:3, mission
- Basis: `requirement` — exit:3,mission; origin: first_review (The final owner handoff and its reported durations can now be compared with the actual native outputs.)
- Consequence: The owner cannot reliably reconstruct which artifacts and readers support each verdict or distinguish movement cost from the ordinary attack cost. Several recorded durations are inaccurate.
- Evidence: OLD LAPTOP 52690198734 records elapsedSeconds=382.7065, 52725795912 records 260.0909 and 52733373865 records 263.8990. The first used DLL aa15c7c4 on 55b52ba2. The final plans use two source fixtures, cav02-foundation-horse-01 with hash prefix eb4e8342 and cav08-minimal-horse-02 with hash prefix 4ba19ddc. DATA cav07-plan-mammoth-rear-large-01 shows the rider's Standard cost changing from 0 to 6 in each turn-based attack. CURRENT.md:11-65 omits the corresponding run-level provenance and describes nothing paid at line 39.
- Trigger: An owner attempts to reproduce the reported final results or audit the machine-specific evidence and action expenditure.
- Expected: The handoff and draft provide an accurate, traceable index of the tested builds and runs, including the requested provenance, elapsed times, evidence locations, restoration and limitations.
- Actual: The final handoff identifies most runs and several build prefixes, but lacks a usable mapping of the final runs to durations, fixture and reader identities, and retained logs and images. The developer report gives the same 100–240 second range for all final laptop runs, which conflicts with several actual game records. The Mammoth attack row also describes nothing being paid despite the ordinary Standard action debit.
- Why it blocks / does not: The owner explicitly requires accurate durations, artifact identities, fixture and reader provenance, evidence locations and real verdicts in the final handoff.
- Requested correction: Add or link a compact run index derived from the preserved evidence. Include machine and profile, source and package/DLL identities, fixture and reader identities, named duration measures, log and image locations, and restoration outcomes. Correct the duration estimates and clarify that the edge attacks spent the normal attack action with no movement cost. Preserve earlier failures and both laptop verdicts without committing private raw data.
- Requested evidence: Provide the corrected handoff and corresponding draft update with traceable references that reconcile against the retained runner and game records, including the exceptional DATA recovery.

#### Evidence assessment

- **Inspected:** Fixed snapshot, full feature diff, changed-file list, mission, developer report, foreground transcript, prior-finding ledger, AGENTS.md, validation policy, CURRENT.md, AUTONOMOUS-RESUME.md and relevant support and architecture records.; Controller gate receipt and log, native game and runner results, plan identities and manifests, OLD LAPTOP summaries, DATA orchestration and transaction records, profile restoration receipts and relevant snapshot digests.; Retained Horse, Mammoth, Bear, Boar, Riding Dog and Small-rider images, including earlier failed-run evidence where available.
- **Executed verification:** Verified the controller's focused Candidate receipt on DATA for 0067d505d82813d1bf88ce2d2ebc62dd328b1406, including its log SHA-256, unchanged worktree and exit code 0. All nine offline stages passed in 344.9 seconds, including 1,838 component tests, 31 Mount approach route checks and 853 Kingmaker assembly checks.; Matched the retained game-result hashes against runtime-result records for 37 launches of Kingmaker 2.1.7b. Verified the recorded source, DLL and transaction identities. The 19 final plan runs matched the candidate's registered plan hashes and run IDs.; OLD LAPTOP, UMM 0.33.3, runs 52548734331 and 52694709862 demonstrate natural Enlarge Person expiry during movement after one accepted click. The original order stopped at 3.4912 m against 3.3636 m allowed. The corrected order shortened its radius from 3.5712 to 3.3136 m and mounted at 3.2447 m. The Medium, held Large, shrinking companion and fresh-order controls support the diagnosis.; OLD LAPTOP runs 52699136246, 52703444996, 52710169222 and 52718083123 establish the frozen turn timer, separate controlled removal, Mammoth approach, unmounted and mounted movement controls, and the existing Dog refusal. The controlled turn-based removal still refused at 3.4959 m against 3.3636 m allowed, with 4.462 seconds of Move expenditure recorded.; OLD LAPTOP runs 52725795912, 52733373865, 52748558067, 52757516949, 52766289378 and 52690198734 support the Large and native Small riding cases, retained profiles, legal remounts and settled model scales. Examined retained images alongside the measurements. Run 52775189793 supports the reduced Bear's settled states and dismount, subject to R4-F3.; DATA, UMM 0.33.0, cav08-plan-horse-rear-large-01 and cav07-plan-mammoth-rear-large-01 recorded eight matched front and rear attacks in real time and turns, 0.045 m beyond the calculated reach, without movement or five-foot steps. The rider incurred the ordinary attack cost.; DATA saveboth-01, savepaused-03 with cold load -03b, and saveturns-03 with its cold load establish the single-pair restoration, ordinary size dismount, pause preservation, retained action debt and repaired combat termination. The final loaded fight ended three frames after its last enemy. The earlier failed loads and the prelaunch timeout refusal remain distinguishable.; Checked 22 OLD LAPTOP recovery summaries. The reported primary verdicts were unknown, with 16 recovered passes and six recovered test failures. Installation, loader and turn-setting restoration were verified. Checked 16 DATA transaction records, including the prelaunch refusal. Mods and protected-save restoration matched throughout. Fifteen DATA profile records confirm exact restoration, with the remaining exception detailed in R4-F1.
- **Source inspection only:** Inspected the real-time buff callback, pending and queued Mount orders, former-path interruption handling, cancellation guards, delivery legality and native spending boundaries.; Inspected original-body profile selection, Small rig matching, ownership and polymorph checks, pose and saddle interpolation, attachment release, view replacement and rollback.; Inspected archive retirement, combat all-pair preservation, deferred saving, pause restoration, native group membership, retained action debt and the associated simulated adapter tests.; Compared the instrumented baseline with the prior product and the tested 55b52ba2, d13edc5f and 7ac0b6eb builds with the records-only candidate. The later strike recorder change is confined to the affected plans.
- **Required gaps:** R4-F1 needs verified disposition of the DATA loader and game settings after the blocked restoration.; R4-F2 needs actual exploration restoration with two saved pairs and exactly one size-ineligible pair.; R4-F3 needs a native simultaneous resize observation capable of detecting a sudden drop, crossed legs and a reach jump.; R4-F4 needs the missing native refusal boundaries.; R4-F5 needs accurate, traceable run provenance and durations in the handoff.
- **Limitations:** This was a read-only review. I did not run builds, launch Kingmaker, change installation state, access the live PR or publish anything.; The foreground developer transcript withholds the whole-session command log. The reported full plan suite, additional focused scripts and supplemental direct reviews lack independent execution receipts in the controller inputs. The focused Candidate gate is independently confirmed.; The laptop retained only a subset of the requested images. Some far-side views are obscured. The earlier DATA enlarged-Halfling Horse images and final laptop structured observations have different build identities.; The injected timed effect establishes natural expiry after injection. A manual spell cast was not exercised. The controlled turn-based removal remains a documented refusal with no natural timer progression.; No independent owner instruction or completed profile settlement receipt was supplied for the exceptional DATA recovery.

#### Summary

- **Delivered behavior:** The original mid-walk expiry fault is reproduced and repaired in real time. The evidence supports Large-on-Huge mounting, stable original-body seating, rider shrink while mounted, ordinary size-loss dismount, edge attacks, Small-rider seating and the repaired single-pair save and combat-load paths. The two-pair running-world control preserves the unaffected pair. Native verification remains incomplete for the specific restoration, transition and refusal cases identified above.
- **Scope reviewed:** Reviewed the complete feature against the final contract, including the native Mount initialization and delivery path, target and size eligibility, queued and interrupted movement, real-time and turn-based control spending, seat attachment and rollback, saddle and leg transitions, movement and attack reach, archive filtering and owner import, combat group restoration, deferred saving and pause handling, diagnostic observers and readers, adjacent native controls, failed runs and transaction recovery.
- **Pending later-phase work:** none
- **Unresolved questions:** What independently verifiable owner disposition covers the loader and game settings retained after DATA cav08-plan-horse-fades-01?
- **Remaining owner review:** Confirm the disposition of the exceptional DATA settings change if an independent record cannot be recovered.; Judge visual and play acceptance, including the documented existing straight-legged Medium-on-Huge pose and views obscured by terrain.; Decide the draft PR's disposition after required corrections and final review. No merge, release or permanent installation was performed.

#### Provenance (controller-recorded)

| | Requested | Observed |
|---|---|---|
| Model | `gpt-6.3-astra` | `gpt-6.3-astra` (turns ['gpt-6.3-astra']) |
| Reasoning effort | `max` | `max` (turns ['max']) |
| Sandbox / approvals | read-only / never | `read-only` / `never` |

Owner guidance bound to this review: none.

Owner amendments bound to this review: none.

Codex CLI `0.179.0`, thread `01a2c7e5-c974-7e03-85f8-0953ada1f835`, duration 834.7s, response sha256 `79d5a2bff068da8b0f53ccd017a45be88e12541e2d096db1de04574dc1bb0d04`, request `kmc-codex-resized-riders-20261229081811-a6f9-r04-e27c93`. Observed values come from the Codex session rollout's recorded thread settings, not from the model's own statements; the serving backend's model identity is not separately exposed.

<details><summary>Complete structured review (agent-review.review.v1)</summary>

```json
{
  "candidate_commit": "0067d505d82813d1bf88ce2d2ebc62dd328b1406",
  "checkpoint_id": "final",
  "checkpoint_type": "final",
  "decision": "changes_required",
  "decision_rationale": "The timed native experiment demonstrates the walking defect and its successful repair. The remaining blockers concern required native coverage, the reduced-Bear transition observer, verification of one DATA recovery, and the accuracy of the handoff.\n\nContinuation for Claude\n\nReconcile the outstanding DATA settings recovery before further live work. Preserve the failed transaction and obtain verifiable evidence of the owner's disposition of the changed settings. Do not overwrite newer settings or restore a historical installation snapshot. Complete the two-pair exploration restoration and missing native boundary observations. Strengthen the reduced-Bear experiment so it exercises and measures the simultaneous transition that previously caused a sudden drop. Obtain the required independent review before using changed diagnostics or product code live, then run the affected checks under the existing guards and allowance. Retain the successful walking evidence, the controlled turn-based refusal, all earlier failures and the separate primary and recovered laptop verdicts. Correct the handoff using the recorded run identities, durations and restoration outcomes. Keep the PR in draft and preserve the mission's scope and permissions.",
  "evidence_assessment": {
    "executed_verification": [
      "Verified the controller's focused Candidate receipt on DATA for 0067d505d82813d1bf88ce2d2ebc62dd328b1406, including its log SHA-256, unchanged worktree and exit code 0. All nine offline stages passed in 344.9 seconds, including 1,838 component tests, 31 Mount approach route checks and 853 Kingmaker assembly checks.",
      "Matched the retained game-result hashes against runtime-result records for 37 launches of Kingmaker 2.1.7b. Verified the recorded source, DLL and transaction identities. The 19 final plan runs matched the candidate's registered plan hashes and run IDs.",
      "OLD LAPTOP, UMM 0.33.3, runs 52548734331 and 52694709862 demonstrate natural Enlarge Person expiry during movement after one accepted click. The original order stopped at 3.4912 m against 3.3636 m allowed. The corrected order shortened its radius from 3.5712 to 3.3136 m and mounted at 3.2447 m. The Medium, held Large, shrinking companion and fresh-order controls support the diagnosis.",
      "OLD LAPTOP runs 52699136246, 52703444996, 52710169222 and 52718083123 establish the frozen turn timer, separate controlled removal, Mammoth approach, unmounted and mounted movement controls, and the existing Dog refusal. The controlled turn-based removal still refused at 3.4959 m against 3.3636 m allowed, with 4.462 seconds of Move expenditure recorded.",
      "OLD LAPTOP runs 52725795912, 52733373865, 52748558067, 52757516949, 52766289378 and 52690198734 support the Large and native Small riding cases, retained profiles, legal remounts and settled model scales. Examined retained images alongside the measurements. Run 52775189793 supports the reduced Bear's settled states and dismount, subject to R4-F3.",
      "DATA, UMM 0.33.0, cav08-plan-horse-rear-large-01 and cav07-plan-mammoth-rear-large-01 recorded eight matched front and rear attacks in real time and turns, 0.045 m beyond the calculated reach, without movement or five-foot steps. The rider incurred the ordinary attack cost.",
      "DATA saveboth-01, savepaused-03 with cold load -03b, and saveturns-03 with its cold load establish the single-pair restoration, ordinary size dismount, pause preservation, retained action debt and repaired combat termination. The final loaded fight ended three frames after its last enemy. The earlier failed loads and the prelaunch timeout refusal remain distinguishable.",
      "Checked 22 OLD LAPTOP recovery summaries. The reported primary verdicts were unknown, with 16 recovered passes and six recovered test failures. Installation, loader and turn-setting restoration were verified. Checked 16 DATA transaction records, including the prelaunch refusal. Mods and protected-save restoration matched throughout. Fifteen DATA profile records confirm exact restoration, with the remaining exception detailed in R4-F1."
    ],
    "inspected": [
      "Fixed snapshot, full feature diff, changed-file list, mission, developer report, foreground transcript, prior-finding ledger, AGENTS.md, validation policy, CURRENT.md, AUTONOMOUS-RESUME.md and relevant support and architecture records.",
      "Controller gate receipt and log, native game and runner results, plan identities and manifests, OLD LAPTOP summaries, DATA orchestration and transaction records, profile restoration receipts and relevant snapshot digests.",
      "Retained Horse, Mammoth, Bear, Boar, Riding Dog and Small-rider images, including earlier failed-run evidence where available."
    ],
    "limitations": [
      "This was a read-only review. I did not run builds, launch Kingmaker, change installation state, access the live PR or publish anything.",
      "The foreground developer transcript withholds the whole-session command log. The reported full plan suite, additional focused scripts and supplemental direct reviews lack independent execution receipts in the controller inputs. The focused Candidate gate is independently confirmed.",
      "The laptop retained only a subset of the requested images. Some far-side views are obscured. The earlier DATA enlarged-Halfling Horse images and final laptop structured observations have different build identities.",
      "The injected timed effect establishes natural expiry after injection. A manual spell cast was not exercised. The controlled turn-based removal remains a documented refusal with no natural timer progression.",
      "No independent owner instruction or completed profile settlement receipt was supplied for the exceptional DATA recovery."
    ],
    "required_gaps": [
      "R4-F1 needs verified disposition of the DATA loader and game settings after the blocked restoration.",
      "R4-F2 needs actual exploration restoration with two saved pairs and exactly one size-ineligible pair.",
      "R4-F3 needs a native simultaneous resize observation capable of detecting a sudden drop, crossed legs and a reach jump.",
      "R4-F4 needs the missing native refusal boundaries.",
      "R4-F5 needs accurate, traceable run provenance and durations in the handoff."
    ],
    "source_inspection_only": [
      "Inspected the real-time buff callback, pending and queued Mount orders, former-path interruption handling, cancellation guards, delivery legality and native spending boundaries.",
      "Inspected original-body profile selection, Small rig matching, ownership and polymorph checks, pose and saddle interpolation, attachment release, view replacement and rollback.",
      "Inspected archive retirement, combat all-pair preservation, deferred saving, pause restoration, native group membership, retained action debt and the associated simulated adapter tests.",
      "Compared the instrumented baseline with the prior product and the tested 55b52ba2, d13edc5f and 7ac0b6eb builds with the records-only candidate. The later strike recorder change is confined to the affected plans."
    ]
  },
  "findings": [
    {
      "acceptance_ids": [
        "exit:3",
        "mission"
      ],
      "actual": "The earlier DATA run cav08-plan-horse-fades-01 ended with restoration-blocked, saveProtectionPassed=false and profileBytesRestoredExactly=false. Its subsequent combined recovery verifies Mods and protected saves. The handoff says the owner chose to keep the current loader and game settings, but the supplied evidence does not establish that disposition or complete the separate settings verification. The developer report nevertheless declares restored_confirmed.",
      "basis": {
        "consequence": "The owner cannot distinguish a verified, explicitly accepted settings change from an unresolved change to the actual installation. A later run restoring its own baseline cannot establish the earlier transaction's disposition.",
        "evidence": "The original runtime-result.json reports an unrelated UMM parameter change. orchestration.json records restoration-blocked and profile-cache-changes.json records false. The combined transaction subsequently reached restored at 17:37:31 UTC with matching Mods and save digests. The original Params.xml snapshot hash starts 777c6ac5 and the next DATA snapshot starts b3492fee. Recover-KingmakerRuntimeTransaction.ps1:118-125 verifies the combined transaction, while Invoke-KingmakerRuntimeScenario.ps1:1949-1958 separately verifies settings and writes the missing profile settlement marker.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "This is the first final review of the live transactions and their restoration records.",
        "reference": "exit:3,mission",
        "related_to": []
      },
      "blocking_rationale": "The final checkpoint explicitly requires verified restoration after every attempt, including failures. The combined recovery covers only part of this failed transaction.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Every live attempt has verified restoration for each protected surface, with any owner-directed exception independently attributable and its accepted resulting state recorded accurately.",
      "id": "R4-F1",
      "location": {
        "file": "CURRENT.md",
        "line": 304
      },
      "priority": "P1",
      "requested_correction": "Reconcile the failed settings settlement with the actual owner decision and the preserved transaction records. Distinguish the verified Mods and saves from the retained loader and game settings. Correct the overall restoration claim. If the disposition cannot be established, keep live work stopped for owner resolution. Preserve the current installation and the original failure evidence.",
      "requested_evidence": "Supply a traceable owner disposition covering the retained settings and a per-surface reconciliation against the recorded before and accepted after state, or a guarded recovery receipt establishing verified restoration. Retain the original FAIL and the later combined recovery verdict separately.",
      "title": "Resolve the incomplete DATA settings restoration record",
      "trigger": "Reviewing the first DATA horse-fades attempt and the subsequent recovery after the loader changed Params.xml."
    },
    {
      "acceptance_ids": [
        "exit:2",
        "mission"
      ],
      "actual": "The final two-pair run exercises an ordinary dismount in the running world. It never saves or reloads. The single-pair cold load restores a valid pair and waits another 90 game seconds for the mount to shrink. The paused and turn-based closing saves already have the rider on foot when committed.",
      "basis": {
        "consequence": "A failure in native PostLoad eligibility, pair retirement or presentation import could discard the valid exploration pair or revive the invalid one while all supplied native runs still pass.",
        "evidence": "OLD LAPTOP 52783866633 has saveRequestCount=0 and ends with invalidate, one-left, off-two and release. DATA cav07-bearboar-cold-bear-saveboth-01 has one presentation restoration. Both closing-save loads have zero. The cited six-pair adapter explicitly records nativeInvoked=false and tests/Chunk7Diagnostics/SixPairArchiveAdapterTemplate.cs:168-171 substitutes Resolve and OrdinarySizeExpiry using a TooSmall set. The native archive path invokes the actual resolver at MountedPersistenceService.World.cs:516-528.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The final native evidence makes the distinction between in-world invalidation and archive restoration observable for the first time.",
        "reference": "exit:2,mission",
        "related_to": []
      },
      "blocking_rationale": "The mission expressly requires two exploration pairs with only one invalid at restoration. The existing simulated adapter and running-world control do not exercise that native boundary.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "A native exploration archive containing two mounted pairs restores the still-eligible pair once and leaves only the size-ineligible pair on foot. The combat all-pairs rule remains strict.",
      "id": "R4-F2",
      "location": {
        "file": "CURRENT.md",
        "line": 63
      },
      "priority": "P1",
      "requested_correction": "Exercise the required two-pair restoration in a qualified disposable fixture on the final relevant build. Establish that both saved relationships are present and exactly one has lost its size gap when native restoration evaluates them. Preserve the strict combat controls.",
      "requested_evidence": "Provide the producer and fresh-load records with the two saved identities, effective sizes at restoration, exact surviving pair and profile, retired rider on foot, retained action and control state, no new Mount execution or preparation, and verified transaction restoration.",
      "title": "Exercise one invalid pair during native exploration restoration",
      "trigger": "Loading an exploration save containing two mounted pairs when only one pair no longer meets the current-size rule."
    },
    {
      "acceptance_ids": [
        "exit:2",
        "mission"
      ],
      "actual": "The reduced-Bear plan changes the two facts in separate steps two frames apart. Its interval observer samples every sixth frame and records extrema. The reader describes every-frame verification but cannot distinguish a smooth transition from a sudden change between two otherwise legal poses.",
      "basis": {
        "consequence": "The previously demonstrated one-frame saddle-loss drop, transient crossed legs or a discontinuous rule position can escape the passing reader. Settled screenshots and legal extrema do not establish continuity.",
        "evidence": "OLD LAPTOP 52775189793 applies Reduce Person at frame 4355 and removes Animal Growth at 4357, then repeats at 4917 and 4919. The less interval records 32 samples, zero framesResizing, hip heights from 0.0401 to 0.2495 m and maximum rule distance 0.1515 m. PlanSeatSampling.cs:41 enables every-frame resize sampling only for small-enlarged. RuntimeAutomationHost.BarebackPlan.cs:625-626 otherwise samples every sixth frame. BarebackSeatChecks.ps1:203-214 checks bounds without consecutive deltas. CURRENT.md:355-358 identifies a prior 22.4 cm drop specifically when both changes precede model movement.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "The first final review can compare the actual native event ordering and sample counts with the simultaneous resize regression and reader.",
        "reference": "exit:2,mission",
        "related_to": []
      },
      "blocking_rationale": "The required observation concerns the transition itself. The present experiment can pass without exercising or detecting the documented failure mode.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "The native experiment demonstrates a reduced human remaining seated as the Bear shrinks and loses its saddle, with a continuous seat and rule position and correctly separated legs through the change.",
      "id": "R4-F3",
      "location": {
        "file": "src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.BarebackPlan.cs",
        "line": 625
      },
      "priority": "P1",
      "requested_correction": "Make the bounded experiment exercise both size changes before the relevant model update, preserving legal ordering. Capture consecutive drawn frames or equivalent continuous measurements across saddle removal and assess the change in seat and rule position as well as leg placement. Add reader regressions for a sudden drop, a transient crossing or reach jump, and missing transition coverage.",
      "requested_evidence": "Show the native event and pose ordering, the saddle disappearance, uninterrupted observations across the change, evaluated seat and rule-position deltas, leg separation, retained pair identity and dismounted models. Demonstrate that a discontinuous trace with individually legal endpoints fails the reader.",
      "title": "Measure the simultaneous Bear resize through saddle removal",
      "trigger": "Reduce Person begins as Animal Growth ends, before the rider and Bear models have moved toward their new scales."
    },
    {
      "acceptance_ids": [
        "exit:2",
        "mission"
      ],
      "actual": "The final evidence establishes equal-size refusal and larger gaps. Wrong owner, unsupported body and polymorph are explicitly listed as offline only. I found no final native observation of a companion strictly smaller than its rider. The simulated policy matrix supplies the ownership, rig and size inputs that the live adapters must derive.",
      "basis": {
        "consequence": "A mistake in the live target, ownership, model or polymorph adapters could admit an invalid pair or report a misleading eligibility result despite the passing policy tests.",
        "evidence": "CURRENT.md:63 and the developer report identify the unplayed boundaries. The final native seat and refusal records include Medium/Medium and Large/Large, along with legal gaps. SmallProfilePolicyTests.cs:351-356 supplies the size predicate to the action context. SupportedMountedProfile.cs:193-245 obtains effective sizes, active polymorph state and the original Small rig from native objects.",
        "kind": "required_evidence",
        "origin": "first_review",
        "origin_rationale": "These native boundary observations are due at the final checkpoint and were absent from the submitted run set.",
        "reference": "exit:2,mission",
        "related_to": []
      },
      "blocking_rationale": "The mission requests these boundaries in Kingmaker and separately permits policy coverage for sizes the fixtures cannot create. The supported extreme-size policy tests do not close the remaining native boundary cases.",
      "blocks_readiness": true,
      "category": "evidence_gap",
      "expected": "Native controls reject a strictly smaller mount, another owner's companion, an unsupported rig and a polymorphed participant. The nearest valid owned companion remains usable.",
      "id": "R4-F4",
      "location": {
        "file": "CURRENT.md",
        "line": 63
      },
      "priority": "P2",
      "requested_correction": "Complete the missing native refusal observations using bounded, declared scenarios and qualified disposable fixtures. Isolate each non-size refusal with an otherwise legal gap and preserve nearby positive controls. Keep the genuine policy-only extreme-size results separately identified.",
      "requested_evidence": "Supply final relevant native records showing the participants and effective sizes, relevant ownership, rig or polymorph state, control or command refusal, no resulting pair or inappropriate debit, and a valid neighboring case. Record machine, build and restoration for each run.",
      "title": "Complete native ownership, rig, polymorph and smaller-mount checks",
      "trigger": "A player considers Mount with a strictly smaller companion or an otherwise sufficiently large but ineligible target or body."
    },
    {
      "acceptance_ids": [
        "exit:3",
        "mission"
      ],
      "actual": "The final handoff identifies most runs and several build prefixes, but lacks a usable mapping of the final runs to durations, fixture and reader identities, and retained logs and images. The developer report gives the same 100\u2013240 second range for all final laptop runs, which conflicts with several actual game records. The Mammoth attack row also describes nothing being paid despite the ordinary Standard action debit.",
      "basis": {
        "consequence": "The owner cannot reliably reconstruct which artifacts and readers support each verdict or distinguish movement cost from the ordinary attack cost. Several recorded durations are inaccurate.",
        "evidence": "OLD LAPTOP 52690198734 records elapsedSeconds=382.7065, 52725795912 records 260.0909 and 52733373865 records 263.8990. The first used DLL aa15c7c4 on 55b52ba2. The final plans use two source fixtures, cav02-foundation-horse-01 with hash prefix eb4e8342 and cav08-minimal-horse-02 with hash prefix 4ba19ddc. DATA cav07-plan-mammoth-rear-large-01 shows the rider's Standard cost changing from 0 to 6 in each turn-based attack. CURRENT.md:11-65 omits the corresponding run-level provenance and describes nothing paid at line 39.",
        "kind": "requirement",
        "origin": "first_review",
        "origin_rationale": "The final owner handoff and its reported durations can now be compared with the actual native outputs.",
        "reference": "exit:3,mission",
        "related_to": []
      },
      "blocking_rationale": "The owner explicitly requires accurate durations, artifact identities, fixture and reader provenance, evidence locations and real verdicts in the final handoff.",
      "blocks_readiness": true,
      "category": "required_gap",
      "expected": "The handoff and draft provide an accurate, traceable index of the tested builds and runs, including the requested provenance, elapsed times, evidence locations, restoration and limitations.",
      "id": "R4-F5",
      "location": {
        "file": "CURRENT.md",
        "line": 11
      },
      "priority": "P2",
      "requested_correction": "Add or link a compact run index derived from the preserved evidence. Include machine and profile, source and package/DLL identities, fixture and reader identities, named duration measures, log and image locations, and restoration outcomes. Correct the duration estimates and clarify that the edge attacks spent the normal attack action with no movement cost. Preserve earlier failures and both laptop verdicts without committing private raw data.",
      "requested_evidence": "Provide the corrected handoff and corresponding draft update with traceable references that reconcile against the retained runner and game records, including the exceptional DATA recovery.",
      "title": "Reconcile the final handoff with actual run provenance and costs",
      "trigger": "An owner attempts to reproduce the reported final results or audit the machine-specific evidence and action expenditure."
    }
  ],
  "prior_finding_assessments": [],
  "request_id": "kmc-codex-resized-riders-20261229081811-a6f9-r04-e27c93",
  "round": 4,
  "schema_version": "agent-review.review.v1",
  "summary": {
    "delivered_behavior": "The original mid-walk expiry fault is reproduced and repaired in real time. The evidence supports Large-on-Huge mounting, stable original-body seating, rider shrink while mounted, ordinary size-loss dismount, edge attacks, Small-rider seating and the repaired single-pair save and combat-load paths. The two-pair running-world control preserves the unaffected pair. Native verification remains incomplete for the specific restoration, transition and refusal cases identified above.",
    "pending_later_phase_work": [],
    "remaining_owner_review": [
      "Confirm the disposition of the exceptional DATA settings change if an independent record cannot be recovered.",
      "Judge visual and play acceptance, including the documented existing straight-legged Medium-on-Huge pose and views obscured by terrain.",
      "Decide the draft PR's disposition after required corrections and final review. No merge, release or permanent installation was performed."
    ],
    "scope_reviewed": "Reviewed the complete feature against the final contract, including the native Mount initialization and delivery path, target and size eligibility, queued and interrupted movement, real-time and turn-based control spending, seat attachment and rollback, saddle and leg transitions, movement and attack reach, archive filtering and owner import, combat group restoration, deferred saving and pause handling, diagnostic observers and readers, adjacent native controls, failed runs and transaction recovery.",
    "unresolved_questions": [
      "What independently verifiable owner disposition covers the loader and game settings retained after DATA cav08-plan-horse-fades-01?"
    ]
  }
}
```
</details>

_Model-generated review by Codex using the requested model, posted by the agent-review controller through the owner's GitHub account. Not a human review or approval._
