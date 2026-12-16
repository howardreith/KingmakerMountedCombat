# Sprint 02B · Cavalier’s Charge

Working branch `codex/kmc-cav-02-strike` starts at #96 source `55998bac3fd65c82667825aef8a6e011fc60d6c7` (H). The target is `codex/kmc-cav-02-challenge` at its records-only child `92003b1a32bf9749ade3121b15ab751d2a6583f0` (A). Read the final 02A records at A. The historical records inherited here predate that last handoff. Both changes remain private drafts. No ordinary class offer.

## Implementation and evidence boundaries

| Contract | Production control | Focused check | Native check |
| --- | --- | --- | --- |
| C02B-1 | The reserved Charge feature is granted at Cavalier 3. Only the exact paired charge buff omits its own stock AC modifier. The stock attack modifier and Challenge retain their own sources. | Progression table, stock and extended buff shapes, detached hook and contribution probes. | Compare L2 with L3, then sample incoming marked and bystander attacks at L12 while the same native buff is still active. |
| C02B-2 | The controller arms the command after admission. The scoped delivery and exact weapon backlink identify the first committed rider melee roll. Consuming or revoking the roll leaves the armor lifetime with the native buff. | Ownership, target and generation, nested calculations, critical confirmation, miss, opportunity, pet, Pounce, invalidation and later attacks. | Bind the live pair and command to the actual roll. Keep hit and miss distinct. Typed damage modifiers on the roll alone do not establish delivered damage. |
| C02B-3 | Original native shell, paired scheduler, path and cleanup. No new payment or movement path. | Existing ownership, paired activation, Sprint 7 admission and calculation contracts. | Reconcile shell act and cooldowns, both actors’ preparation counts, one Horse path, rider commands, terminal lease and ownership. Observe real time and both native initiative orders. |

### First bounded batch

Use only a fresh isolated copy of `cav02-foundation-horse-01` (Manual SHA-256 `eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba`). One load and zero writes. Each scenario requires the exact clean diagnostic DLL, ZIP, display plan, full launcher WhatIf and current guards. Verify every restoration separately. The Sprint 02 ledger remains `cavalier-sprint02-20261214` with the authorized 360-minute total through 16 December 19:00 UTC. No workflow reset.

| Selection | Scenario | Purpose |
| --- | --- | --- |
| cav02-strike-base-01 | cavalier-strike-base | L3 real-time charge and natural expiry |
| cav02-strike-low-01 | cavalier-strike-low | L2 stock attack and armor control |
| cav02-strike-high-01 | cavalier-strike-high | L12 Challenge with two incoming sources |
| cav02-strike-rider-01 | cavalier-strike-rider | L3 turn-based, rider first |
| cav02-strike-horse-01 | cavalier-strike-horse | L3 turn-based, Horse first |

All five selections use a paid mark. The native ability must reject the rider and Horse as targets and allow the foe before the one click. This tests target selection, leaving a refused second order as a separate question. Turn-based cases use the existing temporary mode callback and pre-combat initiative fixture on the disposable pair. The engine orders the actual turns. The fixture restores the original raw caches and initiative values and checks the persisted mode. It grants no action. Ordinary riders, on-foot attacks, no-mark delivery, interruption, illegal requests, Pounce and an intervening opportunity require distinct evidence. Do not credit them from this batch.

### Focused qualification

`Test-CavalierStrike.ps1` resolves 14 metadata contracts, exercises stock and extended charge shapes and invokes the compiled hooks and command domain. The 144 contribution cases and 28 sequences use detached actors or identity tokens. Mode and outcome inputs in that adapter are controlled data. The 2,616 adapter mutations test rejection. Detached hook probes use game rule types and substitute inaccessible engine boundaries such as consciousness and weapon classification. These checks do not simulate movement or produce live dice evidence.

Ledger rows 165–170 include a compile failure from a missing extension namespace, two rejected instruction scans (nullable construction), and the subsequent successful combined driver check. Preserve these entries. Private diagnostic storage uses fields in place of auto-properties for three existing receipts. The 28-type, 498-member serializer comparison and the 10 MiB package limit remain in force.

Installed module for the following event map is `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`.

## Native and paired order

- The native full-round shell remains the payment owner. MountedCombatController.TryExecuteMountedCharge binds the exact paired command to ChargeOwner before it queues. Late queue and scheduler failures still call CompensateMountedChargeAdmission. Admit the one-roll association only past those sites. Preserve the normal manual-target and terminal paths.
- MountedPairAttackCommand obtains a MountedChargeLease during approach and calls its Apply. The lease captures the precise fact while AddBuff is active via the native collection and parent mechanics context. A temporary matching fact on a different collection cannot qualify. Preserve all lease cleanup and optional graph children.
- Reuse the stock charge component check for AddStatBonus on AC. On the base graph this is component 0. On the optional extended graph this is component 1 and the context AC component at index 4 is unrelated. OnTurnOn 0600254E installs the stock modifier. OnTurnOff 0600254F tolerates an absent modifier and clears its own handle. Limit any omission to this exact charge fact and eligible rider. Test a second activation, native handoff on a miss, removal, interruption and rejection, including the absence of a spurious +2 after expiry.
- OnAction is the scope for one attack delegation. LastAttackRule is set before the native trigger. The roll's weapon-rule backlink is available before that rule's AttackRoll property. RuleAttackRoll.OnTrigger 06007173 constructs the calculation via 060071DD, dispatches through 2B000C9B, then stores it via 0600715A. That direct call is distinct from preview and nested calculations. Use the exact roll and exact calculation, including rider, intended target, weapon, command, pair ownership, generation and current mode. The confirmation reuses the attack bonus. A new confirmation contribution would double-count it.
- Keep the existing defense hook and attack resolution. The bonus may use RuleCalculateAttackBonus.AddBonus with a feature source. It must never become a persistent attack stat or affect a second roll. Require the ready command to retire at the first committed rider strike even on a miss. Preserve later Pounce attacks, opportunities and ordinary attacks, including any stock charge modifiers, without inheritance.
- OnEnded can hand off a delivered charge to native duration. Its armor outcome must live on that exact buff through native expiry. A failed handoff retains cleanup responsibility with the lease.

## First results and corrected batch

Independent local review accepted source `23b876dd1ca4d735f3fe4722d834690dee7c3a77` for the first five IDs. The original gate at `ba15866d` stopped on a stale reflected call. The route must be the compiled Run default and the stock graph must resolve through the current surface reader. The next gate at `da5ca9c9` exposed two stale harness assumptions. The harness now checks the three additional read-only stock comparisons, one base attack inside one try and a single cleanup finally with no catch. The first two gates remain failed. The subsequent clean Candidate passed 20/20 and package validation passed 12/12. Tested DLL SHA-256 `ab4a589f765ec4409cd8f7936ec049e6797c8a1673e0c326713b7c9c73e92291`. Archive SHA-256 `53ec87180bab26a7fd19e1ec0853d4f3f24fbf0f8226b1fdba34ac56f45989f7`.

| Ledger | Selection | Original outcomes and limits |
| --- | --- | --- |
| 179–180 | base-01 | PASS/PASS, natural 14 hit, +2 stock and +2 rider, stock AC 0, one Horse path. |
| 181–182 | low-01 | PASS/PASS, natural 7 hit, only +2 stock and −2 AC, then 0 on expiry. |
| 183–184 | high-01 | PASS/PASS, natural 11 hit. The exact handed-off buff still had 3.223 s and 0.039 s on the incoming marked and unrelated attacks. No stock charge AC penalty and only the second retained Challenge −2. |
| 185–186 | rider-01 | FAIL/FAIL, native initiatives 52 and −29. The Challenge completed. The charge click was never reached. Serializing the retained movement origin entered Vector3.normalized recursively. In-game teardown exceeded its bound. The failure receipt has target, faction, group, memory, AI and pause cleanup, and mode restoration, but lacks dismount and selection proof. External restoration verified independently. |

Each transaction used one load and zero writes. Independent comparison matched all 1,057 Mods entries, 95 protected saves, Params, PlayerPrefs and 316 protected profile entries with zero accepted cache deltas. No previous success will be rerun. The first launcher's generic action text said “main menu only” despite the validated isolated copy. The corrected action description names the actual scope, preserving all guards.

### Second bounded batch

Retain the original deployment restrictions, reviewed foundation input, reservations, matching WhatIf and display guards, and verify each restoration before the next launch. Every changed selection requires exact independent source review and qualification. These are four distinct planned claims.

* `cav02-strike-rider-02` and the unused `cav02-strike-horse-01` use the actual retained allocation with an explicit xyz array for StepTickStart. The detached check populates the same record with both zero and nonzero origins. Observe native Dismount readiness and wait for the action to become available. On failed exits resume only the isolated clock outside dialogs. No cooldown, initiative turn or preparation is granted.
* `cav02-strike-stop-01` issues Stop while the Horse is charging and moving, after at least one metre, a real payment and before any roll. Require removal, revocation, no attack or handoff, no refund, and denial of another click for the specific standard-action reason. Require the matching native refusal notification. A false click without an event is insufficient.
* `cav02-strike-pounce-01` advances to Cavalier 6, pays for and removes the exact mark as in the L11 control. It uses the disposable Sprint 7 rider-only Pounce lease. Verify the entire native attack plan, +2 rider only on the first roll, stock contribution throughout, no Challenge damage without a mark, and release of the temporary count. Pounce is a diagnostic control only.
