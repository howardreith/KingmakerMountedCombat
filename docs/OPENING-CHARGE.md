# Opening Charge on a mounted pair

Later change, 25 December 2026: in real time the pair no longer waits for initiative after the Charge has acted. The ordinary
Charge on foot does not wait either: its ability moves the character at once and queues the attack without a cooldown check. So
`OpeningInitiativePending` is now an allowed state of the paid opener, and only a game pause (`OpeningPaused`) still holds it.
A Charge ordered inside a battle before the rider's initiative still waits for native to start the ability, exactly as on foot.
The turn-based opening is unchanged. The sections below about both initiatives describe the older behavior.

Later change, 23 December 2026: the surprise-round restriction described below is lifted and the mount attacks once after the
rider's strike. See [CHARGE-INTERACTIONS-SURPRISE.md](CHARGE-INTERACTIONS-SURPRISE.md). Its section 4 replaces the refusal of a
turn-based opener below: the charge now opens the battle. Not released and not run in the game.

## Completion decision, 22 December 2026 UTC

**#119 READY WITH DOCUMENTED LIMITATIONS.** The repaired opener survived combat entry in running and paused real time. Qualify this change independently of [the blocked melee draft](https://github.com/howardreith/KingmakerMountedCombat/pull/118). Keep both drafts open pending the owner's decision.

### Native result

The two small guarded plans use the same 9 m lane, horse, longsword, target and ability handler. Each starts from the disposable isolated foundation. The fixture establishes hostile combat memory immediately after the ability input so initiative can arrive in the order frame. Dice are unforced. Input is assigned, with the paused case holding Pause for the input and resuming once.

| Plan and build | Observed result |
| --- | --- |
| `opening-rt-01` on `658f68d7` | FAIL. Available, accepted before combat, command 2. Initiative at frame 503 before native Start. No act, payment, travel or strike. |
| `opening-rt-02` on `c9e2016b` | PASS. Running. Initiative 11 rider and 9 horse. Ability 2 acted at frame 625, attack 16 at frame 702. Standard fell from 5.969 to 3.566 s over 2.399 s. |
| `opening-paused-01` on `c9e2016b` | PASS. Paused on input. Initiative 14 rider and 22 horse. Ability 2 acted at frame 649, attack 16 at 694. Standard fell from 5.970 to 4.567 s over 1.401 s. |
| `opening-paused-02` on `b8f94471` | PASS with Charge alone. Initiative 10 rider and 19 horse. Ability 2 acted at frame 686, attack 16 at frame 728. Standard fell from 5.968 to 4.569 s over 1.400 s. Command 16 completed at frame 743. |

The two combined successes show one admission, 25 travel samples, one charged rider hit on the assigned enemy and successful completion. The standalone run showed 23 travel samples, one admission and the same single charged rider hit. No mount swing, opportunity attack or second Standard reset in any success. The observed cooldowns support a single payment. They do not quantify a separate full-round Move price. The running orders before and after the correction used the same plan hash. Display mode and natural initiative differed. The callback case with both actors waiting also failed when entry was moved before Start, then all 213 checks passed with the repair.

The native command already occupied Standard when the encounter could begin. Keep only that exact unfinished slot across first entry, excluding queued orders. The game still owns Start, initiative, movement, payment and delivery. The earlier fix preserving an existing queued follower during child insertion remains in place. Player-queued follower execution after retirement has callback coverage only. Precombat turn-based and surprise restrictions remain.

### Independent delivery

Apply the [approved 16 MiB DLL policy](https://github.com/howardreith/KingmakerMountedCombat/commit/56479efc6fbdb613680542226b1b06c0482bd3ce) once on main `6bf83cbc`, then #119 source `4b5e37f0be2a8a509daae72237b6702fa215cc62`. ZIP and metadata limits are unchanged. Neither #118 nor the Cavalier feature branch is required. Running and paused modes passed on the corrected combined code. The paused mode also passed after isolating #119. Only the combined build ran the unpaused comparison.

* Frozen standalone commit `b8f944719d3c88eeb6e9aeeb894b7ea6e9de9e51`, tree `c4ff685268860fa2b900ad8bf53790ae84a8e5c1`.
* `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -BudgetId crowded-attacks-20261221` passed all 11 stages once in 316 s. The focused scripts were `Test-OpeningChargeCallbacks.ps1` (213), `Test-Sprint7ChargeAdmission.ps1` (11), `Test-ChargeOwnershipContracts.ps1` (178) and `Test-WorldBoundaryChargeContracts.ps1` (8). Components passed 1,706 and assembly 844.
* `Package.ps1 -ArtifactQualifier charge-only-b8f94471` ran once in 59 s, source 159/159 and package 12/12. The private diagnostic 0.2.23 package contains the identical Candidate DLL. DLL 10,473,472 bytes, MVID `84ec88f5-e864-4ef4-85f3-084c6d238f99`, SHA-256 `d6d4888a41ced654b70af948d9ecd3ec48c8d72b38048ae1b9305bba39e333a1`. ZIP 4,442,521 bytes, SHA-256 `280c70eb04720663475fa3766d6fcded371f1b585cd9e0044e5652c1593efb3c`.
* Combined builds before and after the fix, in the same table order as the gameplay comparison, passed Candidate 12/12 and package validation 12/12 on each frozen version.

| Frozen commit | Tree | DLL SHA-256 | Diagnostic ZIP SHA-256 | Candidate and package seconds |
| --- | --- | --- | --- | --- |
| `658f68d74fcc0cdee04dbe8b5c907bae1500686f` | `49c540966f4a16e1fb10ce8aeba25f3a93402121` | `1f0123ca1fade8d3c841218b2084206e078aef62895c591be468aab1f107fb63` | `f016c71897139bc02539f73a3a8953704fd4df9beb87c5daa467d6400f72d2c3` | 479 + 58 |
| `c9e2016b5f285ae76098387165e3f71842888232` | `af30424c7efa9edc71d2d243b9a9cc51a9b08c0f` | `a1d0cdce0854b5c3ac0e9381f5df0e75590457c80ffcb4ed7aa8d22ae4d11ed2` | `3c15c79747934359cc690a848d2a2827cdcc5c2d86bc4e0b2a0393f13cbedea4` | 492 + 59 |

### Release scope

**Proposed release note.** Fixed an opening mounted Charge that could disappear when combat began before the rider started moving. This includes orders issued while real time is paused.

**Optional owner check.** In a disposable precombat encounter with a ready mounted rider, choose an enemy roughly 9 m down an unobstructed lane. Click Mounted Charge and the target once. Confirm travel and one charged rider attack, hit or miss. Reload, pause before ordering and resume once. Check for a single action cost in each case. The automated input exercised the assigned ability handler. Physical cursor behavior and execution of a manually queued follow-up remain unverified. Neither is necessary to reproduce the corrected loss of the opening command.

### Guarded runs and restoration

Run names above have the prefix `cav08-plan-`. Each used `Invoke-KingmakerRuntimeScenario.ps1 -Scenario cavalier-plan` with a matching `-WhatIf -DevelopmentScopedAudit` before the guarded launch. This audit scopes the historical archive comparison. Live safeguards stayed in force. The isolated foundation was `cav02-foundation-horse-01` with installed mods, or `cav08-minimal-horse-02` for the ordinary base-game comparison. No human saves were used. The private diagnostic ZIPs were never installed permanently.

The existing `crowded-attacks-20261221` ledger retained all failures. The owner added 90 minutes to 210. Entries 147–182 used 68 min 45 s. The total is 278 min 41 s out of 300, with 21 min 19 s remaining and zero active, interrupted or unreconciled entries. No new batch for exhausted selections.

All nine launches had independent restoration checks. The installed Mods tree, protected saves, baseline, Working fixture, profile and preferences were verified. One failed reach test required guarded recovery as described in [the melee record](https://github.com/howardreith/KingmakerMountedCombat/pull/118). At handoff on 22 December at 03:19 UTC the game was absent, seven locks and the journal were clear, both ledgers were idle and the neighboring lease was complete. Cavalier was notified. No merge, release or permanent installation.

The dry run and launch took 21 and 93 seconds for `opening-rt-01`, 22 and 104 for `opening-rt-02`, 20 and 99 for `opening-paused-01`, and 20 and 104 for `opening-paused-02`. The records below retain their original verdicts.

## Fourth review, 21 December 2026

**Source repair retained. Keep this draft open for gameplay evidence.** The supplied independent review repeated the callback comparison. With `29bcc69f`, 210 passed and three failed on preserving, settling and promoting the waiting follower. With [the repaired insertion](https://github.com/howardreith/KingmakerMountedCombat/commit/88a0e69b4b0676ca15f9894262cdb3e95ceddbf5), all 213 passed in that model. No Charge source or test changes in this round. Combined Windows working-file SHA-256 for `MountedCombatController.ChargeCleanup.cs` is `4ae4a1af1e3615cf58ecfd8e2ed2061bf3c55c47ca3a8930f0c561cc8f3dff90`.

### What would establish the result in Kingmaker

1. Use a normal player-accessible queued command from the stock UI. Record the exact input, actor, command identity, target and cost before the opening Charge. A directly injected rider attack has previously promoted and stalled. Do not score queue residence or promotion as execution.
2. In separately reset comparisons, retain the opener in its slot or observe its natural retirement before child insertion. Trace the same follower through the queue, promotion, actual start, rule on the intended target, native debit and terminal cleanup exactly once. Account separately for the opener, its child and the follower. Preserve deliberate Stop and replacement.
3. Compare the same stock Charge slot mounted and on foot in paused and unpaused real time. Stagger initiative, capture first displacement independently of Start, and preserve unsupported precombat turn-based and surprise behavior. Do not infer payment or first travel from the callback fixture. Human reproduction remains open.

### Source identity and validation boundary

On the shared size change `56479efc6fbdb613680542226b1b06c0482bd3ce` once, apply the full `scripts`, `src` and `tests` diffs from `6bf83cbc` to #118 `76655d15bf548c973386e32fa287f948a38ec7b1` then #119 `b41eeed5f3c068ec6d2142c235c6bd13dc8e22f6`. Both `git apply --check` and `git apply --index` steps succeeded in a new detached worktree. `git diff --cached --check` was clean. `git write-tree` returned `05a54e243a8b5d0b5d562cf6cf82468246397c99` with 59 changed files. Documentation is separate. The 16 MiB DLL, 5 MiB ZIP and 4 MiB metadata limits remain. Prior artifacts apply only to their own inputs. #116 at `12a6e790` is excluded. Its eight known conflicts still need deliberate integration if selected.

No tests, build, Candidate, package, game or deployment ran this round. The original ledger has 146 settled entries, 209 min 56 s used of 210 min and four seconds left. No new ledger entry, delayed writer, reservation or runtime change. Keep the two exhausted selections closed and preserve the failed 16.7-minute Cavalier Paw WhatIf invalidated by delayed entry 140. A local cutoff alone cannot reserve the shared lane. Before future admission verify the exclusive reservation again inside the writer. Drain delayed tasks, finish accounting and verify settlement before releasing. Any later game comparison needs a fresh matched guarded WhatIf, a qualified disposable fixture and independent restoration.

Estimate 20–30 additional validation minutes for one combined offline pass including the changed focused cases, observer compilation, applicable Candidate and private package checks. Prior Candidate took 783 s including the build and prior packaging 131 s. The estimate allows a margin for the focused cases. A second full qualification would need a separate estimate. Allow roughly 10–15 minutes per future guarded game transaction including preflight and restoration, subject to re-estimation after the operator and fixture are ready. Neither estimate grants capacity.

## Third review, 21 December 2026

**Keep the draft open.** The installed queue contract and a paired callback test reproduce loss of a rider's queued follow-up. The source repair passes that model. Native payment, first travel and the reported opening failure remain unverified.

### Exact handoff

Installed Kingmaker 2.1.7b, Assembly-CSharp MVID `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`. With Standard free, `AddToQueueFirst` enters `AddToQueueOrRun` (060026B9), then public Run (060026B2), then internal Run (060026B3) with both fromQueue and doNotClearQueue false. That path clears the queue. An occupied Standard takes the insertion branch (060026B8). Ordinary promotion (060026BD) removes the head and enters internal Run with true and false. The fixture models an unlocked slot with no mergeable previous command.

The correction handles the exact committed opener's child on its own rider with Standard free, a first insertion and a nonempty queue. It uses the existing guarded initialization and front insertion. The displaced shell stays retired and the original follower waits behind the child. With an occupied slot or no follower the native handoff remains in charge. No synthetic action, payment, initiative or preparation.

### Offline reproduction

`scripts/Test-OpeningChargeCallbacks.ps1` now extracts the production AddToQueueFirst call. The facade distinguishes the installed immediate, insertion and promotion paths and observes a follower's identity, position, executor, target and act. Both participants wait on the original process before the delivery check. The resident shell is the paired control.

| Ledger entry | Source | Result | Seconds |
| --- | --- | --- | ---: |
| 141 | `29bcc69f` with only the updated fixture and extractor | 210 pass, 3 fail. Immediate Run lost the follower, settlement and promotion failed | 2 |
| 142 | Combined tree below | 213 pass, no failures, both shell states retained the follower | 1 |

The callback suite retains Stop, replacement before commitment, owner cleanup, pre-poll protection, partial clock reversal, the stock opportunity prefix, post-retirement request and a child already started before displacement. Independent source review found no further queue blocker. The modeled ordinary act proves no native spending. Integrated fixture SHA-256 `90c397996d7a25d32cce4074338971c1cc16831b6243f643f762a7ef0249bd34`, extractor `189b5c8bb4e622e24ba93760eed50c699b40571204f7fb831c6d103871c5a75d`.

### Matched native comparison still required

Use the identical stock Charge slot, actor, hostile, weapon, distance, visibility and clear straight lane on foot and mounted. Reset each to a separate qualified disposable scene. For each actor configuration compare running RT with initiation paused and one ordinary unpause. Record game time and real frame separately. Compare encounter entry before delivery, after delivery before child Start, after Start before the first significant displacement and during actual travel. Stagger rider and horse initiative in both orders. Include simultaneous readiness and party-only entry.

Trace the exact shell, process, full-round commitment and first waiting frame. With Standard empty after shell retirement, queue one ordinary rider order with its own identity and intended target. Repeat with the shell resident. Confirm no premature promotion, one child, one movement carrier and one native attack routine. Observe actual slot and queue membership at delivery and on each promotion. Bind the follower's single execution and native cost after retirement. Measure the first physical displacement separately from child Start. Compare intentional Stop, cancellation and post-retirement reaction against their own controls. Require exact cleanup and unchanged unrelated actors. Retain precombat turn-based and surprise refusal pending stock parity.

### Combined source and remaining work

The detached integration index starts at `56479efc6fbdb613680542226b1b06c0482bd3ce`. From base `6bf83cbc` apply the complete `src`, `scripts` and `tests` diffs of [#118](https://github.com/howardreith/KingmakerMountedCombat/commit/fa88614d69cea7ad4833dec1bb70b677e5a77bea) then [#119](https://github.com/howardreith/KingmakerMountedCombat/commit/88a0e69b4b0676ca15f9894262cdb3e95ceddbf5). Both passed `git apply --check` and applied without conflict. `git diff --cached --check` passed. Tree `0f713c3a0091baf70131af9392f7c1699345b450` includes 59 changed files over the packaging base. The added #119 delta excluding the three shared size files matches the original stable patch ID `3e00cd647cdde020d64589e469dfed805dbac290`. Keep the two handoff documents separate until integration.

Use the shared size approval once. The limits are 16 MiB for the DLL, 5 MiB compressed and 4 MiB for metadata. Both gameplay drafts still carry their original size policy. The previous 10,490,368-byte failure and the later private packaging pass on different bytes stand. No new product DLL, Candidate, packaging or launch. At #116 `12a6e790` the read-only comparison with #118 still finds eight conflicts in the plan, manifest, cold source, request, admission and protocol code. Resolve those deliberately before building a wider integration.

Original ledger `crowded-attacks-20261221`, entries 139–146, used 29 of the remaining 33 seconds. Total 209 min 56 s of 210 min, 4 s left, no running or unsettled entries at handoff. Entry 140 started late at 23:29:48 UTC and invalidated Cavalier's concurrent 16.7-minute Paw WhatIf. No live transaction occurred. The final interval used an in-process time cutoff. Final settlement confirmed to Cavalier with no further shared writes. Preserve exhausted selections and every failure. The private worksheet now has 228 rows, SHA-256 `23428b55f503c97a14c8b13835bf871ae8a4cedb06a9e893510e223648b352dd`.

The last production build alone took 46 seconds. Obtain new validation capacity and a fresh estimate before further tests. Independently review the final inputs, build and run the applicable Candidate and affected checks again before any native claim. Require declared disposable fixtures, exclusive access, matched guarded WhatIf and independent restoration. No entitlement, release or installation changes.

## Second review, 21 December 2026

**Keep the draft open.** No physical opening Charge attempt is established in the report. These changes cover the interval after commitment and before an attack starts. The historical records below retain their original scope.

### Ownership and interruption

At `55380386`, a committed shell with an observed live process, no child and an empty rider slot accepted a competing Run and permitted the reaction policy before its first delivery poll. A simulated 0 → 9 → 2 second clock also allowed delivery. With the supplied regressions `Test-OpeningChargeCallbacks.ps1` had 77 passes and these three failures (1 s).

[The correction](https://github.com/howardreith/KingmakerMountedCombat/commit/bcd95c39082f489dd2e4abde78ae79af157a1fbf) follows the committed opening process independently of the wait timer. Before commitment a lawful replacement still passes. Once delivered the exact waiting child owns the interval. The wait checks the previous observation as well as the original 12-second deadline. A completed wait does not start the child's next wait with a stale timestamp.

The callback run passed 196 checks in 2 s. It covers shell present and cleared before polling, after a wait, child handoff, both entry orders, both waiting, pause, partial reversal, Stop before and during delivery, queue promotion, invalidation, cleanup and a single delivery at most. The facade supplies an acted shell. It cannot establish a particular native out-of-combat action price.

### Reaction and first travel

The installed Kingmaker 2.1.7b `UnitCombatState.AttackOfOpportunity` (060093A1) asks `UnitCommands.Run` before updating its opportunity cooldown and count. A refusal at Run alone comes too late. The existing stock prefix consults the initiator's controller. That controller now checks its own opening Charge before the stock request can spend. Step suppression and legacy isolation remain in place.

The harness extracts the production stock prefix, controller method, isolation policy and Charge admission. Its stock continuation models the Run call, allowance decrement and later rule outcome. Protected rider and mount requests reached neither Run nor debit. A ready hostile targeting the rider reached one modeled rule and spent 1 → 0. A second request did not spend. After retirement the queued follower and rider reaction could progress. This tests opposite directions. A natural threat exit and actual native rule chain remain unverified.

Entry after child Start with the mount waiting left the started child running in the callback fixture. This is a characterization. The fixture sets Start before any simulated travel and has no moving native carrier. The production command can already have admitted a Move and applied a forced path at this boundary. No post-Start suspension was added without stock evidence.

### Frozen inputs

* Source `bcd95c39082f489dd2e4abde78ae79af157a1fbf`, Release DLL 10,471,936 bytes, SHA-256 `a514a988334c804dbb814ef4023b1bc5df5ed45bdaa006386b493f895eb5906b`. Local callback fixture SHA-256 `2cfb011ec571a524241bbc5882c03e23d4361a92906d31ab1a7231155ed7c245`.
* The metered Release project build and `Test-Sprint7ChargeAdmission.ps1`, `Test-ChargeOwnershipContracts.ps1`, `Test-WorldBoundaryChargeContracts.ps1` passed in 54 s with 11, 178 and 8 checks respectively. The earlier Fast result applies to the earlier source.

### Shared packaging and validation

[Common packaging change](https://github.com/howardreith/KingmakerMountedCombat/commit/56479efc6fbdb613680542226b1b06c0482bd3ce) on `6bf83cbc` matches the three relevant files at Cavalier `4c622d93`, already in #116 at `9dd3b71d`. It is a separate review branch. Neither draft includes a second copy. Use the change once, skipping it if already present on the integration base. No Cavalier feature or evidence files were imported. Reconcile the eight reported #118 versus #116 conflicts before using that base, including plan, admission and protocol controls.

* The earlier 10,490,368-byte build **failed** under the 10 MiB rule. With the approved 16 MiB rule, both readers accepted those same bytes and a padded 16,777,216-byte fixture, and rejected 16,777,217. The validator accepted 4 MiB metadata and refused one byte over, a 5 MiB plus one byte ZIP, extra and duplicate members. The candidate reader also refused the duplicate DLL. Twelve decisions in 9 s.
* Local-only clean `7edcc312aa5900b45022df6e536c5227b5bd3cc8` used the shared branch plus the `src`, `scripts` and `tests` changes from #118 `1e6bd144` and seven #119 product files from `bcd95c39`. `Package.ps1 -ArtifactQualifier crowded-r4-7edcc312` and the second reader took 131 s. Source checks 159/159, package checks 12/12. The two permitted entries, pinned loader, hashes, assembly identity and manifest agreed.
* Private `KingmakerMountedCombat-0.2.23-crowded-r4-7edcc312-diagnostic.zip`, 4,450,419 bytes, SHA-256 `7ebb88290d123adbc1f7367a5e58309223a630b2724de1c1f968c5831eedc02c`. DLL 10,490,880 bytes, SHA-256 `62eec17225b87c84f0a5456b8f891e7cb75b286810331c44d69f75a87d1a5798`, MVID `6e89d7bd-37c8-4973-b5fa-98f29e61e9dc`. No release or deployment.
* Independent source review found no remaining blocker after timing and stationary-test corrections. Private `Regression-Worksheet-PR118-R4-PR119-R2.csv` retains 174 rows and appends 42, SHA-256 `20f8c078be20842a90cb2699f76b239a1829036a7f4ace5cc6853967a53a3bdb`. Logs and inputs remain in the lab's `analysis-cache/crowded-r4-20261221`.
* Original ledger `crowded-attacks-20261221` moved from 204.47 to 209.45 of 210 minutes. Entries 125–138 took 299 s together. All 138 are settled. The last comparable Candidate took 783 s, 750 s beyond the remaining 33 s for even one such run. No new full Fast, Candidate or native qualification. Both exhausted crowded selections remain closed. Cavalier retained its reservation. No game, save or live installation was touched in this review.

### Next comparison

After separate authorization, adequate budget, exclusive access, fresh Candidate checks and guarded WhatIf, use disposable fixtures and verify restoration independently. First capture the no-PF2 TB sword hover and physical press in the same crowd from two angles, with assigned and on-foot controls. Bind intended, highlighted, predicted, stored handler, IgnoreClick, order, target, movement, costs and strike. Include refusal, spent and wrong-target cases. Compare a ready hostile's actual threat exit with a step, no departure and a spent enemy. Record request, veto, counter, actor, victim, attack flag and ordinary follow-up. Separately compare paused and running RT Charge from the same stock slot on foot and mounted. Measure entry order, initiative, commitment, first displacement, one routine and cleanup. TB initiation and surprise remain refused. Reach work still needs a naturally rejected pose and matched side-opening control.

## First review, 21 December 2026

**Keep the draft open.** No Charge attempt appears in the two overlapping player logs. The following tests establish defects at specific callback boundaries. They cannot identify the reason for the report.

### Finding 3. Queue ownership

On installed 2.1.7b, AddToQueue and AddToQueueFirst share AddToQueueOrRun (060026B9). It runs a free slot immediately. With an occupied slot it inserts the command. RemoveFinishedAndUpdateQueue (060026BD) removes the head before asking the promotion route. An owner acquired on enqueue could therefore keep putting an older unrelated order back ahead of the Charge. In the detached reproduction the predecessor still had not started after three promotion attempts. Insert-first could bypass prior work.

A new Charge enqueue now refuses an occupied rider or mount or an older queue before acquiring the pair or interrupting anyone. A Run that native would queue behind uninterruptible work is also refused. Ordinary deliberate replacement by an interruptible Run retains the existing policy. Tests cover both insertion orders, free and busy slots, an active mount, cancellation and queued followers. While the paid process waits, a competing rider Run and a reaction are refused before commitment even if the original shell has finished. Explicit rider followers can wait behind it.

### Finding 4. Payment and initiative

The installed combat-state getter (0600938F) requires combat membership and completed initiative. Outside combat a false value is expected. On entry, the first rider-wait callback previously consumed the resolved intent without delivery. When only the mount was waiting, dispatch could instead proceed early. The test drives those orderings explicitly. The installed stock on-foot Charge has one moving caster and separate real-time and turn-based routines. Its real timing during party entry is still unmeasured.

The exact paid opener now keeps its original iterator pending across Pause or a joined participant's initiative wait. It rechecks both actors and the target, route, player, pair generation, process and mode. The 12-second bound uses simulation time. Expiry and a reversed clock retire the owner. A successful delivery clears that timer. The existing native Start and Tick checks also guard a resident child if combat begins after queuing. Re-evaluate eligibility before its first movement, including minimum range, weapon, mount costs and landing. A target closing from 10 m to 3 m during this wait cancels the start. No new cast, preparation, forced combat entry, resource writes or refund.

| State | Current scope |
| --- | --- |
| Real-time default or paused, eligible pre-aggro | Offline admission and callback coverage. Native payment, stock slot behavior, movement and bonuses need a paired comparison. |
| Party entry before or after delivery | Rider-first, mount-first, both waiting, paused, party-only entry, pre-entry child and lifecycle controls exercised offline. |
| Precombat with turn-based setting enabled | Safe refusal. No verified stock parity for initiation across the first native Prepare. |
| Surprise | Existing refusal retained. No established exception. |
| Eligible rider's established TB turn | Preparing and Acting are separate policy controls. Both require the rider's own open turn, whole entitlement and available partner. No new turn or action is granted. |

### Reproduction and validation

The callback harness extracts the production owner, queue decisions, native action and process callbacks, delivery iterator, entry checks and drain. Its engine facades supply slots, the paid action, intent dispatch and geometry. They do not run an in-game cast or establish real full-round spending. The compiled admission, ownership and world tests cover the separate detached native types.

* Reviewed `d8428597` produced 28 passes and 20 failures, including eight queue failures. Invalidation cases failed because dispatch was already consumed or early. The first correction passed 50 checks, then 52 with staggered readiness and pause.
* The intermediate build passed all eight Fast stages in 6.20 minutes. Counts were 1,706 components, 159 source checks, 52 callbacks, 11 admissions, 178 ownership checks, eight world boundaries and 502 synthetic reader checks.
* Independent review added four failing controls on that repair. The child could move while the mount waited, a successor could displace a still-live process, and readiness at the deadline or after a clock reversal could slip through. The added controls produced 66 passes and four failures. All 70 passed after correction. The intermediate build then exposed a missing game namespace qualification, corrected in the final code.
* Final `c7d0c748a135c59e28b5f2cda0d632913072f8ce` passed 75 callback checks, including the late target and 11.999-second delivery through child start. The metered focused rerun built the Release product and repeated all 11 admission, 178 ownership and eight world-boundary checks in 51 seconds total. Independent review found no remaining blocker in those changes. DLL SHA-256 `4c6aa327a4ac0fe67e487d160f8ea51d631d5fc945a10dcea4db5df86b956c88`, 10,471,936 bytes, 13,824 bytes below the limit. The earlier full Fast result belongs to its earlier inputs.

```powershell
./scripts/Test-Tiers.ps1 -Tier Fast -BudgetId crowded-attacks-20261221 -Focused Test-OpeningChargeCallbacks.ps1,Test-Sprint7ChargeAdmission.ps1,Test-ChargeOwnershipContracts.ps1,Test-WorldBoundaryChargeContracts.ps1,Test-Chunk6bCharge.ps1
```

The detached size check applied only the seven #119 production file changes to #118. The Release build succeeded at **10,490,368 bytes**, 4,608 over the existing 10 MiB DLL limit. SHA-256 `47f6f2da72136cf7d67803ae66657b033794b5d55242658fb9605e6864a6e9c1`. The size check failed. Neither branch changes the limit. Keep the drafts separate until a reviewed size solution and a fresh combined check. No merge, packaging or installation.

The original `crowded-attacks-20261221` ledger closed this checkpoint at **204.47 of 210 minutes** across 124 entries, with zero active, interrupted or unreconciled. No new game, WhatIf, save, deployment or restoration transaction. The isolated window was returned to Cavalier at 21:48 UTC. The earlier two-failure guard remains in force. No batch change or retry. The private worksheet retains the first 133 rows and appends 41 results.

**Next comparison requires authorization.** One estimate across both drafts is 150 additional validation minutes, allowing 60 for applicable Candidate builds, 10 for focused fixture checks and packaging, and 80 for up to eight distinct guarded observations. Reassess actual cost before each admission. This estimate grants no time or access. Freeze and independently review the changed observers, disposable fixtures, case identities and controls first. Require a new exclusive display and lab reservation, fresh sibling locks, journal, leases, game, baseline, Cloud and profile checks, matching guarded WhatIf and independent verification of restoration after each run. Stop on any unsafe boundary. No player saves.

Begin the shared plan with [#118](https://github.com/howardreith/KingmakerMountedCombat/pull/118)'s physical crowd and natural threat-exit comparisons. Keep Charge separate. Compare the same stock slot on foot and mounted in paused and running real time, including older queued work. Capture party, rider and mount entry before and after delivery, process identities, payment, first movement, one routine and cleanup. Repeat with a turn-based setting, surprise and separate Preparing and Acting controls. Record refusals and terminal state. Do not change unsupported initiation rules without observed parity.

## Earlier checkpoint at 2e536da3

**Draft, 21 December 2026.** An ordinary rider's stock Charge slot routes to the mounted shell. In 0.2.22 and 0.2.23 the policy deliberately rejected every precombat request. The unmounted transition control accepts a legal stock opener. This is a reproducible difference in the rules. The report has no cast, refusal, initiative or surprise record, so the player's actual failed gate is unknown.

## Behavior under review

* While the party and both participants are out of combat in default or paused real-time play, require the rider's active, exact stock Charge fact, the current mounted pair, capable actors, usable melee weapon and unspent actions. Use the same mounted path, minimum, maximum, reach, target, landing and lease checks as established combat. Normal native slot and cast restrictions still apply.
* Admission records the player and exact shell in the transient owner. An active paid follow-up can exist for several updates before aggro. Combat entry may retain the original command once, with the same generation, actors, command containers and living hostile target. Only a started shell in the active slot, an owned action or execution process, or the resident delivered attack qualifies. A queued, unstarted shell cannot acquire initiative through this exception.
* Revalidate the live delivery context and mount spending even if the rider joined first. The existing full-round shell pays once. Its own follow-up stays in the original queue and uses the existing cost and cleanup protocol. No recast, combat start, preparation, resource write or new scheduler. Other owners, delayed transitions, mode switches, combat end, actor removal, stop, load, serialization and cleanup retain their existing barriers. Stale unmounted commands are still refused.
* Turn-based initiation and surprise remain gaps. The engine reports no active turn-based combat before aggro even with the setting enabled. Party entry can reset the turn controller, and preparation can interrupt commands and account for already-acted commands. The slot exception in surprise names the native component. The pair shell lacks that component. The new reason tells the player to wait for their turn. Both Preparing and Acting still require the rider's actual turn, a full action and an addressable, unspent mount.

## Verification boundary

On Kingmaker 2.1.7b, inspected the local contracts for CanActInCombat (0600938F), IsInTurnBasedCombat (06000BF6), party state and reset (06000BED, 06000BDB), Prepare (06000C3C), command restriction (06009396), slot action type (06002F3C) and UnitUseAbility.OnAction (06002737). The unmounted comparator is Chunk4ChargeTransition. No game code or assets are distributed.

Independent review found two early cancellation risks. Update treated pre-aggro as combat end, and a party start could retain an unstarted queued request or lose the live execution after shell termination. Revisions restrict both decisions to the original owner. A native initiative wait can still refuse the paid ability before delivery. The one-shot iterator will not retry it. Verify the rider and mount's separate wait intervals before changing this behavior.

**Native comparison pending.** Use the same disposable pair and on-foot actor with a visible hostile before aggro. Compare running and paused real time, both joins, both orders of delivery versus party entry, surprise eligible and ineligible, and the first Preparing and Acting turns. Bind slot, click, native rule, context, process, owner and attack IDs. Require one payment, no motion before permission, actual distance and first motion tick, the correct routine and bonus, and exact cleanup after completion and interruption. Include blocked line, occupied landing, already in reach, invalid weapon and target, both range edges, spent and disabled actors, queued replacement, stop, dismount, world change and save. No native opener was exercised by the offline checks.

## Offline validation

Code and tests at `2e536da3c6a57002341932856729733270c2701e` on main `6bf83cbc`. The Release build from the same sources produced DLL SHA-256 `8a3e07ccf4dd2783cae7498c3354a65ff78a532ebb00f374e18fb97dd2fcdf57`. The original crowded-attacks-20261221 ledger records 3.56 minutes for nine of nine steps. Components passed 1,706 checks and source validation passed 159. Focused ownership, world boundary, admission, stock transition protocol, buff and charge readers passed, including 502 synthetic acceptance and rejection checks. These are policy and contract results only. The new owner tests exercise the permission and its inputs, without executing the in-game transition callback.

```powershell
./scripts/Test-Tiers.ps1 -Tier Fast -BudgetId crowded-attacks-20261221 -Focused Test-ChargeOwnershipContracts.ps1,Test-WorldBoundaryChargeContracts.ps1,Test-Sprint7ChargeAdmission.ps1,Test-Chunk4ChargeProtocol.ps1,Test-ChargeBuffContracts.ps1,Test-Chunk6bCharge.ps1
```

No package, installation or game transaction for this branch. Before any native comparison, require a reviewed disposable opener plan, fresh applicable Candidate, coordination, allowance, normal guarded WhatIf and independent settlement. Keep the draft separate from #118.
