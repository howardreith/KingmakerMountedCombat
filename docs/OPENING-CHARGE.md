# Opening Charge on a mounted pair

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
