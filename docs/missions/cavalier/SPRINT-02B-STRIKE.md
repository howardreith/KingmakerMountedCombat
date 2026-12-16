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
