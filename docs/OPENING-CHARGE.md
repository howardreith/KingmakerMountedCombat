# Opening Charge on a mounted pair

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
