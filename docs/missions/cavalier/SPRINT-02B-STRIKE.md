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

## Second batch and stock comparisons

Source `d90da1ce6bc9672a63fd4221cb25f93ff1921111` passed independent source review and clean Candidate 20/20 (419 seconds, row 188). Package validation 12/12 and byte comparison took 51 seconds at row 189. Archive SHA-256 `26cbf2d7af2ddf1644fc9b6f497a38069ad141510d39f0d92ecd6408f5b5f9db`, DLL `123cac79ea96d7549c100de49e9101fbe04372b7deabbcc40168bd3e26aa1149`, combat reader blob `1b1d865575654630e5f9a70716b2df8d2e980eec`. Rider-01 remains a failed transaction with independent restoration. Every selection below had its own successful WhatIf, one isolated load, zero writes, raw PASS and final PASS.

| Rows | Selection | Evidence |
| --- | --- | --- |
| 190–191 | rider-02 | Native rider/Horse initiatives 58 and −21. Natural 20 confirmed critical with one stock +2, one rider +2 and a separate Challenge +3 modifier. Horse travel 6.931 m. |
| 192–193 | horse-01 | Initiatives −33 and 62. Natural 4 hit with the same contributions. Horse travel 6.906 m. Both turn-based cases retained the turn, rider standard 6 and move 3, Horse standard 0, zero additional preparations. Verified dismount, mode, callback, preferences and caches. |
| 194–195 | stop-01 | Real-time stop after 1.085 m of charged travel. No roll, terminal interruption and revocation, no buff handoff. Rider still had 5.810 s of standard cooldown. Subsequent input refused for the standard action with one matching notification. |
| 196–197 | pounce-01 | Real-time, 6.988 m, one path. After removal of the paid mark, the first roll (18, hit) had +2 stock and +2 Cavalier. Follow-up (3, miss) retained only stock +2. Neither received Challenge damage. Exact temporary Pounce count released. This miss was on the second attack. |

At every settlement the independent reread matched 1,057 Mods files, Params, PlayerPrefs, 316 protected profile entries including caches, 95 protected saves and the input Manual. No surviving process, authorization or lock. No changes to the display. Ledger through 197 charged 19,017 seconds, leaving 2,583 of 21,600. The windows returned to Gun Chemist before further qualification.

### Third batch declaration

Use separate ordinary copies of the same verified foundation Manual. Two real-time controls, each one load, zero writes, one paid Challenge by the original Cavalier 3 and one native charge. Admit only these first IDs. No second attempt without diagnosis, changed experiment, review and requalification.

* `cav02-strike-foot-01` uses the original Cavalier on foot. Native delivery 0600AB09 and 0600AB15 queue a separate UnitAttack. Bind the shell act, exact queued attack, its LastAttackRule, roll and terminal result. Require stock +2, stock −2 AC, the typed Challenge +3 and zero relationship counters.
* `cav02-strike-ranger-01` uses the native hire flow and four Ranger levels for a second actor and its own Horse. The original caster remains on foot. Wait for the Ranger's own initiative before its one mounted charge. Expect stock +2 and −2 AC without borrowed Challenge damage. Verify the native hand set and both distinct unmounted control rows. No changes to the original party's equipment.
* Each control observes RuleDealDamage on a hit through the same attack and roll. A miss must carry no damage event. Independent review prompted explicit queue-to-terminal custody for the on-foot order and a separate final holder check for the Ranger. Existing paths still require their original owner set.
* To preserve the package ceiling, seven private combat evidence types now use 125 public fields in place of automatic properties. The existing 28-type, 498-member serialized contract fingerprint must remain unchanged. No production rule or size limit changed.

## First stock comparison outcomes

Independent source review accepted `714b5c4ae99e64fe557d7b8f123a916153e7a71c`. The 1,555 synthetic checks at row 198 passed. Row 199 passed 54 native asset and 92 Sprint 7 reader checks. Clean Candidate 20/20 and package validation 12/12 plus byte comparison passed at rows 200–201. ZIP SHA-256 `6f3566f1e74261af49d0b18734d72f55d3eda6126f449c76655b0001bbfb7e61`, DLL `1a1953f92f392c1ca1dace58cea948a7fec0a8f350587a29de06b132225a6074`.

| Rows | Selection | Original observations |
| --- | --- | --- |
| 202–203 | foot-01 | Raw PASS and final FAIL. The foe settled at 10.6483345 m outside the 7–10 m fixture requirement. The stock shell and separate attack did settle. Natural 11 hit, +2 stock only, AC −2, Challenge +3, matched damage 11 at frame 1339, AC 0 at expiry. These partial observations do not qualify the run. |
| 204–205 | ranger-01 | Raw and final FAIL before combat. The last retained commit in the log is the fresh L1 hire. The grouped pre-level guard failed before L2. No individual failed predicate was captured. No charge credit. |

Both WhatIfs passed. Independent postflight matched all 1,057 Mods entries, 95 saves, 316 protected profile entries including caches, Params and PlayerPrefs, one isolated load and zero writes. Process exit and removal of authorization and locks verified. Ledger through 205 charged 19,888 seconds. The windows returned to Gun Chemist.

### Fourth bounded batch

One immutable input per run, with no campaign save authority. Stop on drift or incomplete restoration. Each route requires independent source review, the same clean Candidate, its own full package-matched WhatIf and current display and lane checks. The ledger's 600-second launcher reservation applies before every launch.

1. `cav02-strike-foot-02` is the final on-foot slot. Use a nearer walkable, clear point proposed on a 7.75 m ring first. Record the caster and target positions before and at creation and check the actual distance before attempting Challenge. Preserve the 7–10 m rule. The exact source of the first discrepancy is unknown.
2. `cav02-strike-ranger-02` is the final mounted Ranger slot. Wait for an update after the hire and require native state, view and unique party registration before each advance. Record the exact actor, XP, thresholds, levels and timing. The old immediate pre-L2 guard did not distinguish pending registration from other causes.
3. `cav02-strike-dual-01` uses the existing guarded private hire to observe two simultaneous paid L12 Challenge sources during a mounted charge. Only this exact additional scenario and run can request that temporary authorization. Require distinct caster-owned buffs at both the roll and handoff, one contribution and a separately attributed hit packet on a hit. The second caster remains on foot. This case adds the mounted roll to the earlier overlap observations. It does not repeat retraining.
4. `cav02-strike-company-01` brings the ordinary hire to the same L3 encounter. Verify a bystander attack while the handed-off buff is still active, then an unpaired guest attack on the same marked target with no borrowed damage or charge bonus. Check its completed order and unchanged action balances. Use only if the registration path is viable and the ledger admits a fourth launch.

The setup for both new hires pins the exact builder, controller and descriptor through fill, commit and cancellation. The private class publication remains bounded by the verified launch handle and original withdrawal checks. No ordinary class offer. Second-source proofs, original owner and guest controls, order settlement and negative tests stay separate from the first comparison results.

## Engineering closeout · 16 December 2026

**Hold Sprint 02 for Pro.** [Draft #98](https://github.com/howardreith/KingmakerMountedCombat/pull/98) implements the feature. Nine of thirteen original Charge transactions passed final validation. The ordinary mounted comparison remains unproved. No integration, release or ordinary class offer.

The final tested source H is `341d25622a83cb31b680b652d4427b1cf3b40e1f`. Its direct records-only child contains this packet. Since `3b3b4558` all further changes under src were in Diagnostics. Each native result stays with its own tested candidate. The [evidence index](SPRINT-02B-EVIDENCE.json) maps entries 165–217 to check logs, four source and package sets, reader blobs, 13 full WhatIfs and their 13 launches, including original request, game, final, display, snapshot and settlement hashes. Raw receipts, packages, logs and saves remain in the lab.

The [frozen 02A contract map](https://github.com/howardreith/KingmakerMountedCombat/blob/92003b1a32bf9749ade3121b15ab751d2a6583f0/docs/missions/cavalier/SPRINT-02A-ACCEPTANCE.md) records the full Types-07 pass. The one actual secondary point, distinct paid marks, living combat-end expiry, intact control, 0/7 at L19 and same 15 HD Horse were observed together. Six earlier Types failures stand. No Types-08 or miss exception. The earlier cold reload covers a post-combat balance of 1/2 with no mark. Active-mark load remains unobserved.

### Final qualification and runs

Independent local source review accepted the fourth batch and the subsequent publication assertion correction. Entries 206–207 were development checks only. Entry 208 at `2a6e7bb5` failed publication 67/68 because the test omitted the Dual branch of the existing withdrawal retry. The correction matched that branch without a runtime change.

Entry 209 ran `scripts/Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker` with the 13 focused checks on clean H. It passed 20/20 in 397 s, including publication 68/68, chassis 189/189, 1,769 fixture checks, 66 detached hook checks and the 172 offline cases. Entry 210 passed diagnostic qualification 12/12 in 50 s. The tested DLL matched the ZIP member byte for byte.

| Identity | Value |
| --- | --- |
| ZIP SHA-256 | `d05661193eb80867c05e119b4ca86705ebe17e4f106e38443d8aed849f99eec4` |
| DLL SHA-256 | `96e0704918e649d6d44814d76125d3d6151f9d176bab380fea6e816e99c93cf3` |
| MVID | `8b7f261b-39ff-4728-950a-40a07dcd4c34` |
| Uncompressed DLL | 10,483,200 bytes, 2,560 bytes below 10 MiB |

Each pair below gives the full package-matched WhatIf followed by its live selection. The first verdict is the game result and the second is the final result.

| Rows | Selection | Outcome and observation |
| --- | --- | --- |
| 211–212 | foot-02 | PASS/PASS. The proposed 7.75 m point settled 5.114 m lower at the same horizontal coordinates, giving 9.285 m separation. This does not establish the cause of Foot-01. The stock on-foot L3 charge travelled 7.275 m. Natural 1 missed at frame 1350 with only stock +2 and the typed Challenge +3 modifier. No damage event. Stock AC −2 returned to 0 at frame 1666. |
| 213–214 | ranger-02 | FAIL/FAIL. L1 commit at frame 578, BringToField at 579. One active registered actor with a view at each of 580, 582 and 584. XP advanced from 0 to 2,000, 5,000 and 9,000 at 100%. The driver reached L4 and linked companion settlement, then failed the grouped Ranger collateral check before combat. No Ranger charge. |
| 215–216 | dual-01 | PASS/PASS. Two L12 casters each spent from 4 to 3. Exact separate buffs survived through the roll and handoff. The second caster remained unpaired. One mounted real-time attack at frame 742, natural 2 hit, stock +2 and feature +2, one +12 Challenge modifier. The linked damage event reports 19 before and after difficulty. One Horse path of 7.055 m, zero additional preparations and no stock charge AC penalty. This does not establish both casters threatening during the roll. |

The retained Ranger-02 log shows four native commit messages for the hire (lines 4814, 4824, 4825 and 4827). That supports the advancement sequence without disclosing the values at the later check. A Dice Roller skills presentation exception follows the L1 commit in both Ranger-02 and the passing Dual-01 (lines 4816 and 4807 respectively). Its presence alone does not explain the failure.

Entry 217 took 3 s. The final fixture reader checked all ten complete raw successes against their pinned requests and original final verdicts. Nine still passed. Foot-01 still failed its placement check. Three raw failures remained incomplete and were skipped. This replay issued no new transaction verdict.

### Contract disposition

| Contract | Evidence that stands | Limits for integration |
| --- | --- | --- |
| C02B-1 | L2 and L3 comparison at 182 and 180, handed buff and two incoming sources at 184, on-foot stock miss at 212, independent paid sources at 216. The qualifying rider keeps stock +2, adds +2 and omits only stock charge AC −2. Challenge still penalizes the rider against the bystander. | Ordinary non-Cavalier mounted behavior lacks a completed comparison. Neither failed Ranger setup supplies that evidence. |
| C02B-2 | The existing charge owner and command bind the first rider roll. Entries 191, 195 and 197 cover a confirmed critical without a second contribution, interrupted approach without a roll and a Pounce follow-up miss with stock only. The separate armor effect lasted with the handed buff. | No native missed first eligible mounted Cavalier roll. The miss at 212 was on foot. Target switch, intervening opportunity and pet exclusions have focused controls without a full native interaction trace. The additional guest attack is unobserved. |
| C02B-3 | Real-time and both initiative orders at 180, 191 and 193 establish one native expenditure and Horse path without separate rider travel, duplicate attack, extra preparation or refunded turn. Entry 195 retained the cost on interruption and observed the unavailable-action refusal. | This covers the declared refusal and initiative cases. It cannot establish every illegal order, ordinary party combination or optional graph in live play. |

### Restoration, spend and next decision

All thirteen launches used fresh isolated ordinary copies of the same pinned foundation Manual. Each admitted one load and zero writes. Independent postflight matched 1,057 Mods files, 95 protected saves, 316 protected profile entries including caches, Params and PlayerPrefs. The final group used the matched 1920 × 1200 display with 1536 × 960 logical coordinates. No display changes or new recovery exception. Process exit, authorization and lock clearance were verified at settlement before both DATA windows returned to Gun Chemist. Rider-01 still lacks full in-game teardown proof.

Ledger `cavalier-sprint02-20261214` through 217 has **21,046 of 21,600 seconds charged**. The 360-minute limit applied at the accepted 02A handoff with all 15,830 prior seconds retained. Charge used 5,216 seconds including 1,362 in launches. **554 seconds remain**, below the 600-second launcher reservation. Deadline 16 December 2026 at 19:00 UTC.

Both Ranger slots are exhausted. Company-01 was withheld because it shares the failing setup. The retained failure does not identify which of four predicates differed. A changed experiment should record each predicate before throwing, including the level history count, before and after rider XP, main XP, money and sorted inventory, private class visibility and automatic leveling. Identify the first difference around hiring and companion settlement before changing any expectation. Keep the existing refusals. Further native work requires an additional Ranger slot, sufficient validation allowance, independent review and fresh qualification. Keep both drafts open pending Pro’s decision.

### Independent packet review

The local reviewer accepted the hold recommendation on H and the four working records. The read-only review matched both branches, the Types-07 verdict, all 217 terminal ledger entries, 53 Charge log hashes, four package sets, 12 reader blobs, 13 matched WhatIfs and 143 receipt and settlement files. It confirmed the Ranger and Dual log distinction and the missing controls. It did not repeat builds, reader execution or game runs. Integration remains open for Pro.

## Pro correction batch · 16 December 2026

The owner’s Sprint 02B review accepts #96 and closes PRO-02A-06 and -07. #96 stays frozen. The #98 starting point is H `341d2562`, A `0d99c1b7`. At 05:44:05 UTC the exclusive budget writer recorded 360 → 480 minutes on the same ledger, preserving 21,046 seconds and all 217 existing entries. The 30-minute block ceiling, 600-second launcher reservation and 19:00 UTC deadline remain. Entry 218 failed the first synthetic hire sample. Explicit null for the absent pre-hire actor and distinct predicates gave 1,932 checks at 219. Local review identified the native miss labels and the control ID comparison. The corrected suite passed 1,942 checks at 220.

One five-selection batch, `cavalier-sprint02-20261214:strike5-20261216`. Admit each selection only after its own reviewed source, clean qualification, exact package, full WhatIf, lane and display checks. The first three use separate read-only foundation copies with one load and zero writes.

1. `cav02-strike-ranger-03` observes hire, field entry, each advance, companion settlement and ordinary stock mounted charge. Preserve all original collateral checks. Use 04 only after diagnosis, changed experiment and requalification.
2. `cav02-strike-miss-01` uses L6, unmarked target, temporary Pounce and one removable +80 defense modifier on the target. Keep all native rolls. The first eligible attack must miss, with no linked damage. No later contribution. No fishing for a different die.
3. `cav02-strike-company-01` depends on verified Ranger setup. It adds incoming and ordinary guest attacks.
4. `cav02-strike-save-01` is the only new producer allowed to write. Keep a single run-owned Manual beside the immutable input. Use a durable native opponent, a committed mounted charge and a still-active handed-off native buff.
5. `cav02-strike-cold-01` may load one verified fresh copy of that output with zero writes. Observe the same rider, mount, buff, stock armor descriptor, remaining cost, expiration and next action.

The final two require separate checkpoint custody review. Every second attempt is conditional on a diagnosed failure, a materially different experiment, independent review and fresh qualification. Never repeat a completed case. Preserve all earlier results. A full 02A/02B integration decision is still outstanding. The Sprint 03 clock may start only after both are integrated on origin/main.

The early disposable working tree `84f5b4818ee2e46ca0e23e1885d93fc07f201379` combines `90aab3af` with both frozen drafts for measurement only. Both project files preserved every include (757 product, 348 test) and the patch registration file combined cleanly. CURRENT required ordering the 02B handoff above 02A and the Mounted Archery update. The first build was blocked before execution. Entry 221 fingerprinted the unchanged 341d2562 DLL, covering default and populated JSON for 28 combat, 14 lifecycle and 13 boundary records. Entry 222 checked ten complete raw successes with the stronger calculation reader, nine passes and the same Foot-01 placement refusal. Three incomplete game results were skipped. No new native credit.

The miss experiment uses the installed attack calculation including the non-True-Death player floor. The selector at 06007F2D distinguishes ordinary miss, dodge, armor and shield. A qualifying miss must still be below the observed defense with neither automatic flag, confirmation nor linked damage. The initial evidence checker treats a stock descriptor 0 independently of the contextual descriptor 25. The hire record samples exact item references, slot, owner, quantities and reward identity at all seven boundaries. No equipment exemption has been granted.

### Qualification handoff for 2423e9b8

**Hold integration.** The latest reviewed source for [draft #98](https://github.com/howardreith/KingmakerMountedCombat/pull/98) is `2423e9b83e3950860592f88183244923ba914ab9`. It supersedes the earlier stop after row 217 for the five experiments declared above. The last qualified standalone H remains `341d25622a83cb31b680b652d4427b1cf3b40e1f`. Its archive and all earlier candidate identities remain in [the evidence index](SPRINT-02B-EVIDENCE.json). No validation result from those DLLs transfers to the new source. Domain and integration files on the Charge branch have no changes since that H.

| Contract | Reviewed change and focused evidence | Remaining decision |
| --- | --- | --- |
| C02B-1 | `29bfeeee` records the Ranger’s seven setup boundaries and verifies actual owner, slot, quantities, XP, money, publication and level history. The reader counts descriptor 0 independently of descriptor 25 and Challenge. | Ranger-01 and -02 never established an ordinary mounted charge. Verify stock +2 and −2, the distinct Horse, payment and cleanup in Ranger-03. Company depends on successful setup. |
| C02B-2 | `29bfeeee` binds native totals to the applicable attack calculation, weapon, target AC and linked damage. Miss-01 observes a reversible +80 target defense and both genuine Pounce rolls. It requires the first rider roll to miss, with one stock and one feature contribution, no confirmation and no damage. | No first qualifying mounted miss is proved. The on-foot miss and missed Pounce follow-up remain separate. Switch, intervening opportunity and pet controls still lack complete live interaction evidence. |
| C02B-3 | `7101d329` adds the isolated checkpoint. Independent review identified partial refunds and a missing Dismount cost in its success predicate. `2423e9b8` binds both actors’ Standard, Move and Swift values to the actual archive and requires Move expenditure on the next command. Reader tests include premature readiness, free dismount and extra expenditure. | Verify the full committed-charge save, then load the verified output in a fresh process. Existing #96 spent-use reload evidence concerns a post-combat save with zero marks. No cross-process armor or active-mark result is credited here. |

#### Why use a checkpoint

The stock buff can be reactivated through installed restoration and fact activation, including the `AddStatBonus.OnTurnOn` call at `0600254E`. The original in-memory buff key cannot establish cross-process ownership. This is a risk to measure. Production armor handling has not been changed. A restored charged rider must lose only the stock penalty, and an on-foot or stock buff must remain ordinary. If the problem reproduces, review an ownership-specific correction before any retest.

Save-01 alone may reserve `Manual_2_KMC_CAV_CHARGE.zks` in its own root after exactly one load of the pinned foundation. The real-time fixture uses a durable native opponent. It requires a paid mark, a committed rider order, a live handed-off native buff, a clear command boundary and native save permission before writing. The authority checks the original and the new archive at completion. Cold-01 must use a separate ordinary copy of that exact Manual with the identical candidate, one load and zero writes. The consumer verifies the rider, Horse, pair, foe, saved combat membership, control identity and root deadline. It checks the stock armor contribution on return and after expiry. The engine controls expiry and recovery of actions.

The writer reads the current mounted archive through `NativeMountedSaveStorage.ReadArchive`. The consumer independently observes `LoadedArchive`. The archive may precede the producer’s callback. Compare the serialized clock separately to the callback and to the loaded state. Native real-time cooldowns tick by game delta at `0600934A`. The reader bounds the decline by elapsed game time plus the existing RT rounding margin, capped at 50 ms, and checks the next in-combat Dismount against the three-second Move charge at `06009120`. The armor deadline is independent of these action clocks.

#### Checks and inventory

- Exact source review accepted `29bfeeee` and, after the debt correction, `2423e9b8` for qualification. These verdicts cover source. The 538 diagnostic property-to-field conversions retain names, types and order. Compare the compiled serializer against all three reference fingerprints before any launch.
- Entries 223–225 are failed synthetic checks. Windows PowerShell returned Decimal fractions and serialized implicit nulls as empty objects. A duplicate-write mutation then exposed an early return before the mounted checkpoint reader. The corrected reader ran 2,038 cases at 228 and 2,052 at 231 after adding the debt controls. Entry 226 failed in the analysis harness while reading project XML. Entries 227 and 230 found zero product source errors with non-emitting Roslyn analysis. The latter also checked the detached probe. Entry 229 ran the offline publication, isolated creation and profile protection scripts with 68, 241 and 46 passes.
- Row 232 replayed all ten complete game results. Nine passed and Foot-01 still failed placement. The reader skipped three incomplete raw failures. The four original packages, thirteen WhatIf links and thirteen launch records agree with the private receipts, including 143 indexed receipt hashes. Preserve all nine original final passes and four failures. No launch in this correction batch.
- The second local rehearsal `1dbba5b3b40245f9064116c7b780c26272583174` combines the reviewed code, #96 records and main `90aab3afde0cc071ea60070942e645e69a3ad5a1`. Only the ordering in CURRENT needed resolution. Both project files retain the union of 757 product and 348 test source paths. The movement hooks from #97 coexist with the composed rider-roll and defense hook, the armor prefix and Challenge. The ranged calculation excludes melee. Forced charge movement still needs the combined behavior checks. At 233, non-emitting analysis covered all 757 product files and the detached probe without errors, and 17 scripts parsed.

Independent static review reconciled all 3,142 combined paths and accepted this checkout for qualification. The mounted travel member is optional and bound to its archive, pair and generation. It cannot restore the charge exemption. Include `Test-MountedRangedMovementContracts.ps1`, `Test-MountedRangedMovementBehavior.ps1` and `chunk7/Test-Chunk7SixPairArchiveAdapter.ps1` with the combined checks.

#### Remaining gates

Automatic approval review declined the detached Release build before execution on the basis of the earlier build stop. The later owner assignment requires fresh qualification. The local build decision is pending. No new package, DLL size, byte equivalence, launcher WhatIf or gameplay result exists. The earlier 2,560-byte margin applies only to `341d2562`. Keep the uncompressed 10 MiB limit.

After approval, reacquire both DATA windows, with Waking Rune priority. Measure the detached DLL, run clean Windows Candidate and the focused tests on the exact source, validate the diagnostic package and verify byte identity. Require the full matching launcher WhatIf and independent display, host, snapshot, process and lock checks for each attempt. Verify exact restoration before the next selection. Withhold the cold plan until the producer is verified. Run the final combined gate and package, including movement, charge, paired activation and persistence neighbors, then obtain independent review of the combined evidence. Recheck main and records ordering before that final rehearsal. No merge is authorized.

Through row 233, `cavalier-sprint02-20261214` has **21,399 of 28,800 seconds charged**, including 5,569 seconds for Charge and 1,362 seconds in Charge launches. **7,401 seconds remain**. All entries are settled. Retain the 600-second reservation, 30-minute block ceiling and 16 December 2026 19:00 UTC deadline. Sprint 03 requires both accepted Charge and Challenge source and records on origin/main. Its clock has not started.

### Guarded results and the last Ranger experiment · 16 December 2026

Owner approval reopened local qualification. PRO-02B-04 at `a1127a6e` binds the saved generation to the mounted load, expiry and readiness boundaries. The coordinated 31 → 41 mutation reproduced the original defect at row 235 and now fails on both reader paths. Generation may change on dismount. The original harness failure at 237 counted three stock buff reads. The new descriptor inventory is the fourth. The combined failure at 242 assumed the party-end sequence predated #97. Both test fixes were independently reviewed. Each requires the exact appropriate operations. Neither changes runtime ownership.

The corrected standalone at `185e724c0889e684c2fc9953e2abe3486c76930f` passed clean Windows Candidate 20/20, compiled fingerprint comparison and diagnostic packaging 12/12. The combined rehearsal at `515c8f43f1ee04daec49692de5f7032253dd0932` passed 23/23 plus the same comparisons and package checks. The two ZIP members matched their respective DLLs. The combined checks include #97 movement behavior 79, compiled contracts 6 and six-pair archive 43. Independent review matched the union and qualification receipts. Use the evidence index for hashes and individual entries.

| Rows | Selection | Original game and final result | Observations |
| --- | --- | --- | --- |
| 250–251 | Ranger-03 | FAIL / FAIL | The free hire added six bound items at frame 949. All 11 original rows survived with the same identity, count and slot. No change in rider XP 5,000, main XP 0 or money 1,841. All 17 items remained identical through field registration, L2–4 and companion settlement. No charge. |
| 252–253 | Miss-01 | PASS / PASS | The first eligible roll was a natural 13, attack bonus 15, stock +2 and feature +2. It missed with no linked damage. The natural 5 follow-up had bonus 8 and stock +2 only. Both native outcomes stand. |
| 254–255 | Save-01 | PASS / PASS | One Manual, generation 1, stock armor penalty 0, charge lifetime 4.195 s and standard cooldown 4.10870552 s across the save. SHA-256 `dcdffa447d4a791c988a62b97469a6306b29954812a252316c8494da82ea9711`. |
| 256–257 | Cold-01 | FAIL / FAIL | Fresh process loaded the exact Manual. The log records restored attachment and participation. The stage 3 ordinary-state wait expired before the first boundary sample. The final receipt records Default and a loaded area. It cannot identify the failed predicate or establish saved generation, armor, remaining cost, expiry or dismount. |

All four used the identical standalone ZIP and their own successful full WhatIf. Independent settlement matched 1,057 Mods files, 95 protected saves, both settings and 316 profile entries including caches, no accepted cache changes, no remaining process, lock or authority. Each loaded once. Only Save-01 wrote once. No changes to the original foundation or charge input.

**Retry declaration.** Use the existing batch key for `cav02-strike-ranger-04` after independent review and fresh qualification. This last slot accounts only for the three hand items, armor and two usable items observed on the new hire. Verify all six exact blueprint, quantity, slot and actor bindings. Preserve all earlier items and compare the full post-hire inventory again after hand restoration. The reader requires registration, placement, armor, first-roll outcome and both owners. Company-01 depends on successful Ranger setup. No extra writer or cold ID is included.

### Matched checkpoint retry · 16 December 2026

Ranger-04 at `cce93c6e` retained all 11 original records and the six exactly attributed hire items. The L4 Ranger and its own Horse mounted at frame 581 and dismounted at 584, with all equipment and selection restored. The order stopped at the corridor search. No target, charge shell or Ranger charge roll was observed. This final Ranger allowance is spent. The receipt does not identify the rejected point predicate. The successful setup enabled Company-01 on the same package. The Cavalier’s natural 8 hit had stock +2 and feature +2, Challenge +3 and 9 damage. Guest isolation passed. This does not demonstrate stock mounted Ranger charge.

The owner authorized one additional `cav02-strike-save-02` solely for `cav02-strike-cold-02` on identical qualified bytes. Keep the existing batch, budget, deadline, foundation hash, one fresh disposable copy, one load per process, exactly one additional Manual for the producer and zero writes for the consumer. No 03 IDs. Both receipt readers keep their placement, roll, armor, authority, generation and lineage checks. Re-prove the exact producer before admission and again under lock. No continuation if the producer fails.

The first cold driver asked for a pause on the first Default sample but needed 29 more Default frames. The installed setter (06000C9B) starts mode 4 through 06000CBD. The start implementation (06000CBF) pushes that mode, and CurrentMode (06000C9E) reads the top. The cleanup path restores the prior pause before the final receipt. The earlier Default snapshot cannot distinguish a mid-wait pause from a different blocker. This is a demonstrated conflict in the driver, with the exact firing sequence unobserved.

Cold-02 leaves the clock alone, retains the 240-second bound and requires 30 consecutive unpaused Default frames ending at the first loaded sample. Preserve the last blocked observation and the successful sequence. Require the loader idle, main actor and area present and no cutscene on every sample. All six saved cooldowns, the absolute native buff deadline, exact participants and generation, hostile target identity and absence of replay still apply. No cooldown edits or synthetic ownership. Independent review, fresh clean qualification and the separate guarded checks precede launch.

## Qualification and native decision through row 277

**Hold integration.** The approved compiler work is complete. Keep [#96](https://github.com/howardreith/KingmakerMountedCombat/pull/96) frozen and [#98](https://github.com/howardreith/KingmakerMountedCombat/pull/98) in draft. The ordinary mounted Ranger comparison and the cold charge armor check lack native proof. The [Save-02 incident](SPRINT-02B-SAVE-02.md) also blocks protected machine use pending verified recovery.

### Standalone and combined qualification

The approved local Release builds used clean detached inputs and dedicated qualification checkouts. Both passed the three compiled serialization comparisons to row 221. Each ZIP passed 12/12. Tested DLL bytes and packaged bytes matched. The uncompressed limit remained 10,485,760 bytes.

| Input | Candidate | DLL bytes | Margin | Archive SHA-256 |
| --- | --- | ---: | ---: | --- |
| #98 `e3fa19c8512e22ce9678c4642cb9fb7df6396758` | 20/20 | 10,418,176 | 67,584 | `843224ca2d712b7b8aaa943ed1d03c8556e337bbe42a4c0a2f2f94314889b82e` |
| Disposable combined `9236fcb8e3cf7fc244e08a5e7a5e140c8be9f392` | 23/23 | 10,426,880 | 58,880 | `d7abc1196e4582d87941366e1f25e00efc97a26f25610c2c62fd401d1f21d541` |

The rehearsal adds #96 records `92003b1a32bf9749ade3121b15ab751d2a6583f0` and main `90aab3afde0cc071ea60070942e645e69a3ad5a1` to the draft source. Only the CURRENT ordering needed resolution. The 757 product and 348 test includes are the exact union. The standalone tree supplied the live package. No native credit applies to the combined DLL. The [index](SPRINT-02B-EVIDENCE.json) pins the request, launcher, reader blobs, raw and final receipts, package, transaction, isolated inventory, display and profile checks for each run. Earlier results keep their original candidates, including the historical placement and serialization failures.

Ran `scripts/Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused ...` in each checkout. The 13 focused scripts cover publication and profile safety, chassis, Challenge and Strike, ownership, Sprint 7 admission, isolated saves, casting, display, Sprint 4 and withdrawal. The combined gate adds the mounted ranged behavior and contract checks and the six-pair archive adapter. Results include 2,307 fixture checks, 14 Charge metadata contracts and 172 offline expectations. Both gates include paired activation. Packaging used the repository diagnostic packager, followed by member hashing. Every new live case used the full guarded launcher WhatIf, a separate matched display check and independent postflight. The original row 237 and 242 harness failures, two PowerShell replay conversion failures and the row 241 imported package duration remain in the ledger.

Final standalone rows 270–272 took 407, 2 and 48 seconds. The combined checks at 273–275 took 426, 2 and 58 seconds. These timings include the compiled fingerprint comparisons. Local independent review accepted the standalone experiment, both qualified packages and the combined rehearsal for offline evidence. The #97 movement and archive checks passed with 79 behavior, six contract and 43 archive checks. The final production Integration and Domain trees match the reviewed `2423e9b8`. The compiled changes since that review affect diagnostics.

### Final attempts in the authorized batch

| WhatIf and launch | Package source | Selection | Raw / final | Evidence |
| --- | --- | --- | --- | --- |
| 265–266 | `cce93c6e` | Ranger-04 | FAIL / FAIL | Exact new-hire equipment verified. No admissible corridor. No charge attack or AC result. |
| 267–268 | `cce93c6e` | Company-01 | PASS / PASS | Successful Ranger setup enabled the guest control. The Cavalier alone received its class modifiers. |
| 276–277 | `e3fa19c8` | Save-02 | PASS / FAIL | One Manual. Generation 1, stock penalty 0, remaining native duration 4.145 s and standard debt 4.06456661 s. The final profile check refused a saved-height change. |
| — | `e3fa19c8` | Cold-02 | Unused | No eligible producer on these bytes. No consumer WhatIf or game launch. |

The seven new launches used 1,001 seconds and their WhatIf checks 686 seconds. The first six had independent, exact settlement checks. Save-02 preserved the input and produced a single isolated output. No later restoration can retroactively make that output admissible. Save-01 remains PASS on a different candidate. The two saves cannot be exchanged. All 20 original Charge outcomes stand, with 12 final passes and eight final failures. No unreached step receives credit.

### Disposition for Pro

- **PRO-02B-01 remains open.** Ranger-03 localized the extra items. Ranger-04 accounted for exactly six and completed the setup. The corridor search found no admissible point. The failure receipt lacks per-point rejection reasons. This exhausts the authorized Ranger slots. Any new experiment would need its own approval and evidence of a traversable charge corridor, followed by an actual Ranger charge, stock +2 attack, stock −2 AC, expiry and cleanup.
- **PRO-02B-02 demonstrated.** Miss-01 recorded a natural 13 with +15 against AC 96. The native miss consumed the feature bonus without confirmation, damage or refund. The natural 5 second roll retained only the stock contribution. The temporary defense was removed.
- **PRO-02B-03 remains open for reload.** Descriptor 0 and contextual descriptor 25 have separate checks. Challenge stays independent. The verified live checkpoint does not establish the armor exemption after load, the absolute expiry, the remaining action debt or the next legal action. Cold-01 failed before the sample. There is no evidence here of an actual production reload defect.
- **PRO-02B-04 corrected and regression tested.** Both readers reject a changed first mounted generation even when expiry and readiness match the same incorrect generation. The saved generation is valid through the mounted samples. Dismount can change it. Native boundary evidence remains pending.

| Contract | Production and focused evidence | Native proof and limits |
| --- | --- | --- |
| C02B-1 | Hidden level 3 grant. `CavalierChargeEffects` scopes the stock descriptor-0 exemption to a qualifying pair buff. The reader checks contextual and Challenge sources independently. | Rows 180/182/184 show +4 at L3, stock +2 and AC −2 at L2, and the independent bystander −2 at L12. Foot-02 retained ordinary stock effects. Ranger-04 mounted its own Horse but did not get a corridor. Company-01 proves guest isolation only. |
| C02B-2 | The existing paired controller and exact delivery bind the feature to the first eligible melee roll. The Charge adapter covers calculation, ownership, confirmation and revocation. | Rider-02 confirmed a natural 20 with a single contribution. Pounce-01’s second roll had stock +2 only. Dual-01 showed a single +12 Challenge contribution. Miss-01 proved consumption on a missed first roll and a stock-only follow-up. The Company bystander and guest attacks both missed, so they establish modifier controls only. Switch, opportunity and pet exclusion lack a complete live sequence. |
| C02B-3 | The original command, native scheduler, lease and cleanup own movement and actions. Paired activation and #97 travel and archive tests passed in the rehearsal. | Real time and both turn orders showed one payment, one Horse path and no added rider movement or preparation. Stop-01 retained the debt after interruption, with no attack or refund. Later input was refused. |

The accepted 02A Types-07 result and original failures remain at #96. The spent-use load there is post-combat only. No active-mark cold persistence claim. Neither PR is merged, the class stays hidden and Sprint 03 remains unstarted.

**Ledger at row 277.** `cavalier-sprint02-20261214` has charged 27,131.2 of 28,800 seconds, including 11,301.2 for Charge and 2,363 for Charge launches. The remaining 1,668.8 seconds are subject to the 600-second launch reservation, 30-minute block limit and 16 December 2026 19:00 UTC deadline. A terminal failed ledger entry does not imply a released machine. Restoration takes priority.

## Ranger and cold closeout batch

The [guarded recovery](SPRINT-02B-SAVE-02.md) passed. Pro accepts the qualified work through row 277. PRO-02B-02 and the reader correction PRO-02B-04 are closed. PRO-02B-01 and -03 remain open. PRO-02B-05 requires the strengthened controls on each new ID.

Declare `cavalier-sprint02-20261214:strike6-20261216` with three selections. Use Ranger-05, Save-03 and the matching Cold-03 only after a raw and final producer PASS with verified settlement. Reserve Ranger-06 or the matched Save-04 and Cold-04 exclusively for diagnosed failures and changed, reviewed and requalified experiments. Never reuse another candidate's Manual or repeat a completed demonstration. Recheck a stable display, lane, matched WhatIf, fresh foundation, single load and zero writes except one isolated writer Manual. Preserve 30-minute blocks and the 600-second admission reserve. The owner increased the cumulative ceiling to 600 minutes at 21:51:42 UTC under lock, preserving 277 entries. The deadline is 17 December 2026 at 19:00 UTC.

## Ranger and cold verification

### Candidate and custody

Pro accepted the earlier qualification through row 277 and authorized three selections in the same ledger. [Save-02 recovery](SPRINT-02B-SAVE-02.md) finished at 21:51 UTC on 16 December with the reviewed separate procedure. The original and rewritten transaction hashes, guarded dry runs and confirmations, verified inventories and receipt are in that record and the [index](SPRINT-02B-EVIDENCE.json). Recovery changed neither the historical verdict nor the checkpoint's eligibility. Save-02 remains raw PASS and final FAIL. No Cold-02.

Source `e2794a05a5d6120bf508817cdc232d1f55bb9d2e` was reviewed against `205651336b12a08897c90f4473219642f7452ed6`. It changes diagnostics, admission and verification. Hidden publication, action accounting, persistence and restoration policy are unchanged.

- **Ranger.** The fixture retains the original Cavalier and Horse origins, rider, nearby bodies, radii, every attempted point, native projection and trace, distances, closest body and rejection counts. It checks the lane again against the actual spawn. A new hire can use initial placement only before either registration or state flag. An existing registration takes the native movement route. Earlier Ranger-04 has no per-point evidence identifying its blocker.
- **PRO-02B-05.** Both runtime stages share the explicit unpaused ID set. Each result path enforces the uninterrupted 30-frame barrier, initial clock sample, start of the completing streak, exact generation, stock versus contextual armor, and the six cooldowns. An interruption restarts the count. Both earlier historical shapes remain reproducible. The Ranger readers require equipment, registration, corridor, first-roll and expiry evidence for the new ID. The producer and consumer must match the exact paired IDs, source, DLL, MVID, package and Manual hash. The consumer rechecks producer success and custody under the lock.
- **Independent review.** The first review led to stricter fresh-hire registration and separate earliest and uninterrupted-start evidence. The revised admission, diagnostic and reader changes were accepted before qualification. The focused Windows PowerShell runs at rows 278 and 279 exercised 2,535 and 2,567 checks. The latter includes both result entry paths and the mismatched producer, generation, timing, placement, armor and inventory controls. The Windows gate also exercised the compiled protocol and geometry.

### Disposable stack

Current main `90aab3afde0cc071ea60070942e645e69a3ad5a1` includes #97. Stack #98 on frozen #96 records `92003b1a32bf9749ade3121b15ab751d2a6583f0`. The detached rehearsal for `e2794a05` is `c83e2d6fb68431c3a7082fb9492ddd185c6ba577`, tree `6b6b655a1c57cea706070abb80778fe7f6cc2ee4`. A fresh three-way comparison differed only in the ordering of CURRENT.md. Retain the Charge update, #96 history, #97 mounted archery and inherited records. Independent inspection verified the complete tree, all 26 unshared deltas, the five shared files, both project unions (757 product, 348 test entries), the movement hooks and identical changes in the 13 diagnostic and reader files. The combined binaries have offline coverage only.

| Verification | Standalone #98 | Combined rehearsal |
| --- | --- | --- |
| Windows Release Candidate | Row 280, 20/20 in 448 s | Row 283, 23/23 in 426 s |
| DLL size and margin | 10,425,856 B and 59,904 B | 10,434,048 B and 51,712 B |
| Compiled serialization against row 221 | Row 281, 3/3 | Row 284, 3/3 |
| ZIP validation and byte comparison | Row 282, 12/12 and identical DLL | Row 285, 12/12 and identical DLL |
| DLL SHA-256 | `10a7e19c7553a96bcf9216222e0e6be505f702389cd4861f5f7bef9ad95f6124` | `1e4868f82d3575594e45032265632f2bc47875153e379671708400828b71d788` |
| Diagnostic ZIP SHA-256 | `4966eb3b98ac8a3c01f43e277f0ed04fb3f28f5ad25cead55ffece0563f02122` | `712231e631a68059cf6795afc7270c687b5a00b469e9e7d624575f2d06a58bd2` |

Both gates ran `scripts/Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker` with the Charge and neighboring checks. The rehearsal adds the two mounted ranged movement checks and six-pair persistence adapter (43 checks). Both gates cover paired activation. The diagnostic packages use the exact frozen commit and the unchanged 10 MiB member limit. Row 286 verified all 20 earlier game and final receipt pairs and original ZIPs. The fixture reader rechecked the 14 raw passes. Foot-01 still fails placement. Save-02 retains its separate transaction failure. The six raw failures supply no new success evidence. The historical count stays 12 final passes and eight failures.

### First attempts and the conditional slots

Ranger-05 (WhatIf 287, launch 288) used one foundation load and zero writes. **FAIL / FAIL.** The new hire had no party or area registration but already had a state flag. The driver registered it without moving it by assignment. A native move finished at frame 780. The fixture reached Ranger 4 and mounted before the placement refusal at frame 792. The first five proposals failed the caster range. The sixth had 9 m travel, 3.639 m minimum body clearance and a clear trace. The x and z coordinates held through spawn. The height changed from 6.155 to 1.774 m and the distance from the original Cavalier rose from 7.861 to 9.288 m. The post-spawn check refused it. This explains this attempt only. There was no Ranger roll. Settings, 1,057 Mods files, 95 saves and 316 profile entries were independently verified after exit.

Save-03 (WhatIf 289, launch 290) used one foundation load and one isolated Manual. **Raw PASS / final FAIL.** The committed checkpoint had 4.173 s of charge time left. The display receipt recorded console 1920×1080 physical and 1280×720 logical. The transaction ran from 22:55:52 to 22:57:32 UTC on 16 December. Windows reported a session transition at 22:56:12–13 and a later read showed a remote 1920×1200 display. The receipt does not establish the precise instant Unity wrote its settings. The protected delta included Use Native, outside the ordinary console rule. Save-03 cannot supply Cold-03. No Cold-03 attempt.

The owner explicitly authorized one Save-03-only recovery. Independent review accepted local-only `1a1d39a4899c22b14d2e92a63b8c1dcc40251024` after 32 isolated checks. We preserved 22 original files and held both windows through the lock handoff. Original registry names and types matched across all 66 entries. Only the height DWORD (1200 to 1080), Use Native DWORD (1 to 0) and both Unity session binaries differed. Width held at 1920. Only LastUpdateCheck differed in parsed UMM XML.

| Guarded stage on 16 December | UTC | Result |
| --- | --- | --- |
| Transaction WhatIf | 23:02:39–51 | PASS, original state and lock unchanged |
| Transaction confirmation | 23:03:00–12 | PASS, inventories reverified, only the two restoration timestamps changed |
| Profile WhatIf | 23:03:20–33 | PASS, pinned post-transaction review, no writes |
| Profile confirmation | 23:03:41–55 | PASS under a fresh lock, followed by a separate read of actual owner state |

Original transaction `759ed21789e4faf6564448f5104b68d404446d7b324657874c65897062276b43` became `15f73e0c9f88dfc3c95e2db19801759be3113d85ed80bea99df3c2326cc4077c`. Profile recovery receipt `1ad348e50032e84327c1378446f495663d44f12dd45ad69cc429a56c39d490a0` retains native scenario status FAIL. The independent reread verified exact UMM bytes, original PlayerPrefs, Mods, saves and profile including caches, no accepted cache changes, and absence of game, lock and runtime authorization. The recovery procedure stays off both drafts.

The conditional slots remain in the original batch. No successful scenario repeats.

- **Ranger-06** samples both arcs of the Horse's travel rings against the original Cavalier's distance band. It uses the installed ground projection before checking the navigation node, trace, clearance and caster distance. `GeometryUtils.ProjectToGround` (06001c6a) uses the same ground mask as `UnitEntityView.ForcePlaceAboveGround` (06001848). Their query origins differ, so the post-spawn check remains decisive. The sampler includes horizontal radii of 5.95–7.35 m for a nearly five-metre drop. The full 7.5–9 m three-dimensional range and minimum 7 m travel still apply. No registered actor is teleported.
- **Save-04 and Cold-04** replace the interrupted session experiment. Use a settled overnight window. For these two IDs and Ranger-06, require 45 minutes without a Windows session transition. Recheck at preflight, under the runtime lock and before launch. Record the session identity and event in the start receipt. This reduces risk without guaranteeing that the session cannot change. Ordinary profile and display restoration rules remain intact. Only the new qualified producer with raw and final PASS and verified settlement may feed its matching fresh consumer. All 30 consecutive clean frames and the first eligible and uninterrupted-start samples remain mandatory.

### Qualification for the overnight attempts

Independent review accepted `159319bda3abab73d4bfb82c416ce43e8503df00` and the detached rehearsal `007e6834a2430f6d3e200b047430f97b5859f469` (tree `6420662bbfe42f9afd6ccc99a3ecd825dcc3dcb8`). The rehearsal’s nine-file change has the exact same modes and blob identities as the delta on #98. The main and #96 inputs, project unions and ordered conflict resolution are unchanged. The steeper slope control tests a 6.65 m horizontal offset on both sides, or about 8.31 m in three dimensions at the observed height difference.

| Windows gate | Standalone | Combined |
| --- | --- | --- |
| Candidate with focused tests | 293, 20/20, 433 s | 296, 23/23, 421 s |
| DLL size and remaining capacity | 10,426,880 B and 58,880 B | 10,435,072 B and 50,688 B |
| Compiled serialization | 294, 3/3 | 297, 3/3 |
| Package and DLL byte comparison | 295, 12/12, identical | 298, 12/12, identical |
| DLL SHA-256 | `f5931d429ed3fb10e588d65142a959ab4e173a7e239e618b9f0540a9b27f5209` | `3dce967fbda0f3373ac15910cef44d97ec52f79c95f9f3b57a8429cb5c39d42b` |
| ZIP SHA-256 | `06583f6089392155fdabf2f3a10dc237d833f815280e8a9da22347e3b9d50294` | `974df67760456f5a2b5f75a924099682350f10f68a1fb9deba12fe738c5d5232` |

Rows 291 and 292 passed 2,860 and 2,864 scripted checks. The clean Candidate gates include the compiled controls, 14 Charge contract checks, all 172 offline expectations, paired activation and the 2,864-check suite. Combined includes the mounted ranged movement tests and 43 six-pair adapter checks. No combined DLL was launched. Row 299 retained all 22 prior results and rechecked the 15 successful raw fixtures. Foot-01 still fails placement. A successful fixture replay confers no transaction or cold-load credit.

### Overnight native observations · 17 December 2026

The last authorized runs used standalone `159319bda3abab73d4bfb82c416ce43e8503df00`. Gun Chemist returned both windows and Waking Rune had no outstanding reservation. After 45 quiet minutes, each selection had a separate display and identity check, a full package-matched launcher WhatIf (159 and 12 checks, purity PASS) and a guarded live run. All three saw the same console session and event, 1920×1080 physical and 1280×720 logical. Separate monitoring recorded 29, 26 and 23 samples, respectively, with zero observed session or display changes. There was no display adjustment.

Each transaction finished restored. Independent postflight compared original PlayerPrefs and UMM settings, 1,057 Mods files, 95 protected saves and 316 profile and cache entries. Zero accepted cache changes. The foundation and isolated inputs retained their exact SHA-256 values. No game process, authorization or transaction lock remained. Both DATA windows were released after the final settlement. Only offline qualification followed.

#### Ordinary mounted Ranger · PRO-02B-01 open

Ranger-06 (WhatIf 300, launch 301) **FAIL / FAIL**. One foundation load, zero writes. The native field move settled at frame 853. Ranger 4 mounted its own Horse. The 11 original inventory entries remained intact. All six new items were bound to the hire, with three hand, two usable and one armor slot. The 17 entries matched after hand restoration. Rider XP, main XP and money held at 5,000, 0 and 1,841 through the settled setup.

At frame 865, 14 proposals failed the caster distance. The fifteenth matched the actual spawn, including the ground height. Both samples recorded a walkable projected point, straight centerline, 8.000 m horizontal travel, 8.779 m three-dimensional caster distance and 3.504 m minimum body clearance. This resolves the height issue on this run. At frame 1049, `ObserveMountedChargeTarget` returned “The charge line to the target is obstructed.” The `click` field is stamped **before** that refusal guard. No charge click, payment, rider roll or charge armor sample followed. The cleanup receipt records restored hands and selection, both riders unmounted, target and memory removal, and no cleanup errors.

`MountedCombatController.Charge.cs` requires a successful centerline trace **and** `MountedChargeGeometry.FootprintClear` for `StraightRoute` when both views exist. A missing view also clears that flag. The spawn screen measures other bodies and the centerline. It does not trace the two terrain flanks of the Horse through landing. Nor is it the readiness-frame observation 184 frames later. The receipt establishes the policy refusal. It does not isolate an individual failed probe or demonstrate a product defect.

Both slots are spent. A future authorized experiment should screen the same candidate endpoints with the production flank sampler before spawning, using the verified target radius and actual rider reach. Recheck both views, exact positions, centerline endpoint, flank offsets and first obstructed sample at spawn and at readiness. Keep the native policy decisive. The actual stock +2 roll, −2 AC, absence of borrowed bonuses, payment, expiry and cleanup remain required together. Company-01 establishes a different character's isolation during a Cavalier charge.

#### Matched save and cold observation · PRO-02B-03 open

Save-04 (WhatIf 302, launch 303) **PASS / PASS**. The writer loaded the unchanged foundation once in process 51264. The only write was `Manual_2_KMC_CAV_CHARGE.zks`, SHA-256 `10f085511c7faf771e2224652ef5bd75853645d96bb68a7ab2d7ebdb22147b93`. The save and committed frames were 629 and 637. The six cooldowns, pair, rider, Horse, target and game tick agree with the archive. The charge had already been admitted once. Its contextual AC entry was zero and its stock penalty was absent.

Cold-04 (WhatIf 304, launch 305) **FAIL / FAIL** in fresh process 33628. It loaded a fresh copy of exactly that Manual once and saved nothing. Both processes used `159319bda3abab73d4bfb82c416ce43e8503df00`, the same diagnostic ZIP, DLL and MVID `c491922d-2f63-464f-8fde-63b6fad4814c`. The first observation and the start of the uninterrupted 30-frame run coincide. Every frame from 455 through 484 was idle, in Default mode, unpaused, with the main character and area present and no cutscene.

| Boundary | Game ticks | Buff seconds remaining | Stock charge AC | Rider standard / swift seconds |
| --- | ---: | ---: | ---: | ---: |
| Producer, committed | 432060180000 | 4.176 | 0 | 4.090195 / 3.981590 |
| Consumer, first eligible | 432060180000 | 4.176 by deadline | **−2** | 4.090195 / unsampled |
| Loaded, frame 484 | 432068950000 | 3.299 | **−2** | 3.215752 / 3.107146 |
| Expired and ready, frame 583 | 432101950000 | expired | 0 | 0 / 0 |
| Dismounted, frame 584 | 432102280000 | expired | 0 | 0 / 0 |

The deadline stayed at 432101940000. At the saved tick the exact active root supplied both descriptor 0 with −2 and contextual descriptor 25 with 0. Both were still present at frame 484. Waiting did not consume the charge before observation. The returned stock penalty alone is enough to fail the combined end assertion. That assertion short-circuits, so it cannot confirm all its other terms.

The other recorded observations stand separately. The same rider, Horse, hostile living target, pair and generation 1 persisted through mounted expiry and readiness. Target HP and damage held at 256 and 9. The rider's Move and all three Horse cooldowns were zero through readiness. There was no new charge admission. The one accepted Dismount dispatch at frame 583 left the pair unmounted, with 2.966822 seconds of rider Move debt. Challenge was spent at 0/1 with zero marks before and after Dismount. This is evidence of the charge buff and spent resource. It supplies no active Challenge mark reload claim.

#### Diagnosis and correction

The in-process armor association uses a weak key on the exact native buff. The fresh process has new objects. An in-memory inspection of the verified Save-04 copy found the stock Charge blueprint on both the buff context and its direct parent. Both had the same rider descriptor and caster, with no further parent. Neither provided an origin specific to the mounted Cavalier feature. The raw controls show the resulting stock modifier. They did not instrument the precise native reactivation callback.

Source `2e9cf27ad091bd80d05094287d5de427e3cf491a` changes `MountedChargeLease` and `CavalierChargeEffects`. A current qualified rider's native acquisition context now names the existing component-free Cavalier’s Charge feature. The root remains the original stock Charge buff. The installed mechanics context constructor (060021BA) retains its owner, associated blueprint and parent. The existing prefix on `AddStatBonus.OnTurnOn` (0600254E) uses those identities for a rebuilt fact.

- Only the exact unscaled AC −2, descriptor 0, on the stock root is eligible. The immediate parent must be the registered Charge feature and have no further parent. Both owner and caster links must resolve to that same rider. The live source must match, including the class threshold. A live-issued parent cannot bypass the capture check. A restored parent can bind just one root.
- No new charge command, strike entitlement, movement, payment or expiry timer. The mounted archive schema, general load rules and launcher admissions are unchanged. Old checkpoints have no such proof and deliberately retain stock behavior.
- Independent review requested an explicit check of the registered graph before progression access and tests of incomplete first calls. The detached probe seeds resolved native references and stubs the feature lookup. It tests unavailable owner, progression and feature, then a bound call, foreign and nested contexts, ordinary and legacy roots, reactivation and duplicate custody. A later prefix call cannot undo an already installed penalty. Availability on the first real activation, the new context's native serialization and the correction's gameplay outcome still require a newly authorized matched pair. No remaining ID permits testing this DLL in game.

### Offline correction and final rehearsal

Independent local review accepted the four-file correction `2e9cf27ad091bd80d05094287d5de427e3cf491a`, final source and tests `70b95ab3dab5a11d2be2357f87e3cd6201b4387e` and detached rehearsal `a49f8b35923fe1ee8a75807863d47a53b12253f9` for offline qualification. The main reference was `90aab3afde0cc071ea60070942e645e69a3ad5a1`, including #97. Draft #96 remained at `92003b1a32bf9749ade3121b15ab751d2a6583f0`. The combined tree `dc4cf78f20af6a922609069d700dc71903580793` contains the #96 records and ordered CURRENT resolution. Both project unions were exact, with 757 product files and 348 test files. The five-file delta from the last native candidate’s rehearsal matches the draft's exact paths, modes and blob identities.

Rows 306–312 cover the correction and detached tests. PowerShell first treated progress output from Git as failure before compilation. The detached checkout was verified separately. Row 307 passed 84 effect checks. A first negative-control wrapper refused the modified draft at 308. The next used the frozen old DLL with the working files verified against their tested copies. The same-root and live-origin cases brought the count to 87 at 310. The reviewed graph and progression guards passed 89 checks at 311. Both 309 and 312 detected the expected failure on the pre-correction DLL. The final source passed the original 14 contracts, four additional origin contracts, 60 surface checks, 2,616 reader mutations and 172 offline Charge expectations.

Row 313 failed the standalone Candidate. One of 287 harness checks rejected the new reference to `MountedChargeBuffSurface.RootGuid` in the armor adapter. The harness-only correction requires exactly one reference in the exact stock root guard. All prior charging-state and buff inventory checks remain. The local extractor failed on a nonliteral test name at 314. Row 315 reproduced the original refusal and passed the corrected block with four controls for a missing, inverted, extra or incorrectly handled comparison.

| Windows Release | Standalone, offline | Combined, offline |
| --- | --- | --- |
| Candidate | 316, 20/20, 398 s | 319, 23/23, 404 s |
| Compiled serialization | 317, all three row 221 baselines matched | 320, all three matched |
| Diagnostic ZIP | 318, 12/12 and identical DLL | 321, 12/12 and identical DLL |
| DLL and spare bytes under 10 MiB | 10,427,392 and 58,368 | 10,436,096 and 49,664 |
| DLL SHA-256 | `dcaaa4e93a500b9085a546990b9a7e26a1c87779406af2aa0a2b18f0d59e3805` | `5e2769aa197ad1556742bb9f13ccff40e214011e7281ad61876be8b09030a948` |
| ZIP SHA-256 | `e4919aa98cfb15ee72c5348e636f1aa9d454d2758da4317e6c9eb58319df64ff` | `20baebf248c8ba16d83d5f02455b0938e98f7f15e43c28be527a08625718eac9` |

The combined gate included mounted ranged movement, paired activation and six-pair persistence. No corrected candidate was launched. The [evidence index](SPRINT-02B-EVIDENCE.json) binds all 25 native transactions to their own requests, packages, reader blobs, preceding WhatIf and original raw and final receipts. It keeps the two separate recoveries and the offline correction distinct. Private archives, packages, logs and backups remain in the lab.

### Contract disposition at the final source

| Contract | Implementation and automated checks | Native evidence, by ledger row | Remaining limit |
| --- | --- | --- | --- |
| C02B-1 | Hidden L3 grant, `MountedChargeLease` and `CavalierChargeEffects`. Charge adapter, native metadata, stock and optional surface, armor component and restored origin controls. | 180/182/184 compare L3 +4 with L2 +2, stock −2 AC and the separate L12 Challenge bystander penalty. 212 is ordinary on-foot. 268 isolates a guest while a Cavalier charges. 303 preserves the exemption at save. 305 shows its loss on reload. | PRO-02B-01 lacks an executed ordinary mounted Ranger comparison. PRO-02B-03 requires a fresh matched pair after the correction. No native result transfers to the new DLL. |
| C02B-2 | `CavalierStrike`, `CavalierChargeEffects.Contribute` and the paired command bind the first eligible roll. Focused identity, duplicate, cancellation, critical and miss tests. No new attack state on armor recovery. | 191 confirmed a natural 20 once. 195 interrupted before the first roll. 197 retained stock on follow-up. 216 isolated Challenge +12. 253 closed PRO-02B-02 with a missed first roll and stock-only Pounce follow-up. | The full target-switch, pet and intervening opportunity sequences remain focused evidence. A missed attack can show modifier selection without establishing delivered damage. |
| C02B-3 | Existing charge owner, scheduler, Horse movement and native controls. Admission, cleanup, paired activation, #97 movement and six-pair checks. | 180/191/193 cover real time and both turn orders with one payment, one Horse path and no independent rider movement or extra preparation. 195 retained the cost. 305 shows the original mounted generation through readiness and one new paid Dismount. | The latter is a partial observation in a failed run. The source correction and combined rehearsal have no live coverage. |

PRO-02B-04 remains accepted at the reader. The matched generation was observed through readiness on Cold-04. PRO-02B-05 is addressed in the runtime, attempt mapping and result checks. Cold-04 reached all 30 consecutive clean frames. The older failed producers remain ineligible and no new attempt identifiers were added by the armor correction. Challenge's earlier cold reload tested post-combat spent uses. Active-mark cold behavior remains outside that claim.

### Decision and validation balance

**HOLD integration.** Pro has two outstanding gameplay checks. Ranger-06 failed at the mounted route check before the ordinary charge. Save-04 passed. Cold-04 found a real −2 AC regression on the first eligible frame after loading. The armor correction passed offline qualification. Both authorized Ranger attempts and both writer slots are spent. Cold-03 was withheld after the final Save-03 failure. A new ordinary Ranger experiment and a new matched writer and consumer require separate authorization. No previous Manual can establish behavior on the corrected candidate.

Ledger `cavalier-sprint02-20261214` retained the first 277 entries and all subsequent charges. Through row 321, 31,838.2 s of 36,000 s were charged and 4,161.8 s remained. The work after row 277 cost 4,707.0 s. Charge since row 165 accounts for 16,008.2 s, including 2,870.0 s for native launches. The 25 Charge transactions ended with 13 final passes and 12 final failures. All entries are terminal. The block ceiling remains 30 minutes, with a 600-second launch reservation. The deadline is 17 December 2026 at 19:00 UTC. Restoration was completed independently of the allowance.

Keep #96 frozen and #98 in draft for Pro. No public Cavalier offer, installation, merge, release, tag, version bump or Sprint 03.

## Armor and Ranger verification batch | 17 December 2026

At 13:03:40 UTC the owner extension raised the same cavalier-sprint02-20261214 ledger from 600 to 690 minutes. Rows 1–321 retain 31,838.2 s charged, leaving 9,561.8 s. Blocks remain limited to 30 minutes with 600 s reserved per launch. Deadline 18 December 19:00 UTC. Restoration always finishes.

| Selection | First | Conditional | Input and authority |
| --- | --- | --- | --- |
| Charged Cavalier | cav02-strike-save-05 | cav02-strike-save-06 | One fresh foundation load, one new isolated Manual |
| Matching consumer | cav02-strike-cold-05 | cav02-strike-cold-06 | One fresh copy and load of only the corresponding successful producer on identical bytes, zero writes |
| Ordinary comparison | cav02-strike-ranger-07 | cav02-strike-ranger-08 | One fresh foundation load, zero writes |

The foundation is cav02-foundation-horse-01 at eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba. Require independent review, standalone and combined gates, matching WhatIf and stable session throughout. Require exact settlement before proceeding. Conditional slots require a diagnosed failure, changed experiment, fresh review and requalification. A failed writer withholds its consumer. A failed cold experiment can require a new writer. Stop each route on success. Earlier saves are ineligible. The historical recovery exceptions cannot apply.

## Armor and ordinary mounted verification | 17 December 2026

The candidate is [`c38e9a1e`](https://github.com/howardreith/KingmakerMountedCombat/commit/c38e9a1e65ac23220e7953b9a010fac7fc9d9df1), directly above records `ccf174ac6351235c43f319d0716887b728247e58`. Its parent records preserve the results on `159319bd` and the subsequent armor correction through `70b95ab3`. #96 remains frozen at `92003b1a32bf9749ade3121b15ab751d2a6583f0`.

### Corrections and review

- **PRO-02B-06**. The exact mappings pair Save-05 with Cold-05 and Save-06 with Cold-06. All six IDs require the 45-minute settled session and both Rangers retain the corridor and terrain projection. Tests exercise the launch wrapper with changed and missing stamps and both evidence paths with incomplete observations. The existing transaction, profile and display safeguards are unchanged.
- **PRO-02B-07**. The load observer starts before the menu invokes the native loader. It keeps the first restoration decision on the stock root and the values already read by its guards. No second invocation or independent caster resolution is needed. If no callback runs, that absence is explicit. World readiness, first rider and the final uninterrupted streak have separate observations. The terminal checks retain armor, pair, marks, ledger and controller state independently.
- **PRO-02B-08**. The checks compare presence and integer value of the stock root’s descriptor 25 at save, commit, first restored rider and loaded boundary. Each process must retain its own exact root. Descriptor 0’s −2 and any offsetting bonus still fail. The synthetic controls include valid absence, a nonzero context, loss, addition, duplication, change, an actor resolving late and an early penalty disappearing by the later frame.
- **PRO-02B-01**. The diagnostic measures the body and weapon, projects both arcs, reads the centerline and uses `MountedChargeLane.Clear` at each proposal with a traversable center, at spawn and again when targeting. It retains the first obstruction and distinguishes the policy decision, dispatch and shell. Review tightened the sample-index and lateral-position proof, checked the native minimum for both settings and tied targeting to the current actor position. The production movement and eligibility rules are unchanged.

The first synthetic run (322) failed when a local flag shadowed the simulated display. Row 323 passed 3,661 checks after renaming that flag. Independent local source review accepted the exact standalone and combined trees. The detached Charge tests cover 14 metadata contracts plus four armor-origin contracts, 144 modifier expectations and 28 sequences with 2,616 negative reader mutations. The [evidence index](SPRINT-02B-EVIDENCE.json) retains the log digests and ledger durations. Row 330 verified all 25 historical request, game, result and ZIP identities. It replayed the 16 successful raw fixtures, kept the original row 203 refusal and rejected the Cold-04 penalty. All 13 historical final passes and 12 failures stand. Save-02 and Save-03 remain ineligible after their separate recoveries.

### Windows qualification

| Evidence | Standalone on #98 | Combined local rehearsal |
| --- | --- | --- |
| Commit | `c38e9a1e65ac23220e7953b9a010fac7fc9d9df1` | `ff4053bacd1720a7215f5987086ee1d4d2007f0c` |
| Ledger | 324–326 | 327–329 |
| Candidate / package / fingerprints | 20/20 · 12/12 · 3/3 | 23/23 · 12/12 · 3/3 |
| DLL bytes / headroom | 10,434,048 / 51,712 | 10,442,240 / 43,520 |
| MVID | `d9dc140c-6dfb-422f-a693-b62aaf0ab9db` | `17fd93e9-f20f-4f73-a6df-87bf4b6ea79b` |
| DLL SHA-256 | `13a3ddcc5d600ac77a0d79e23f4ee779f455bff9920e1f419ea2b839aa2a0059` | `fe2da7265bd58c670cdf7fc3e114ffd0c9d3ad94e26ae6527986e965065145db` |
| Diagnostic ZIP SHA-256 | `9317815f5c22c4447eef910e1b1e34a033aac3389af18aee11c5a93fe73baa75` | `f34862c8de8dfe245886a3da80d62c8202cecefbb52b0ecb74eb808050fde741` |

Each packaged member equals the tested DLL. Combat, Lifecycle and Boundary compiled serialization matched the row 221 baselines. The disposable combined tree `39f14e81ac5d31e62bf72c52bbec41c8c1a3ac96` includes main `90aab3afde0cc071ea60070942e645e69a3ad5a1`, #97 and frozen #96 records. Only CURRENT.md required ordered reconciliation. Project compile entries are unique at 757 product and 348 test files. The combined checks include mounted ranged movement, paired activation and six-pair archive behavior. The combined DLL has offline coverage only.

### Matched armor result · PRO-02B-03, -04, -06, -07 and -08

Save-05 and Cold-05 both passed in game and in their final transaction readers on `c38e9a1e`. Rows 331 and 333 are the matching full launcher WhatIf passes. No further armor pair is needed.

| Boundary | Observation |
| --- | --- |
| Save-05 · row 332 | Process 31756 loaded the pinned foundation once. One isolated Manual committed in frames 1300–1306. SHA-256 `cfd5bc72141d899ad6a8c2abf93b00f93604a4273d26dcd3306fc9529ca09eed`. Generation 1, tick 432072060000, expiry 432114020000. The buff retained 4.196 s. Standard and swift had 4.11669827 and 4.03411436 s left. |
| Immutable Manual | SHA-256 verified before and after inspecting a read-only in-memory copy. The unique stock root `f36da144a379d534cad8e21667079066` belonged to the exact rider. Its immediate parent was the active `41015fdb0353c510c32210b0f3c52db9` feature with no further parent. Both contexts referred to the rider’s descriptor and caster identity. Deadline matched the live root. |
| Cold-05 · row 334 | Fresh process 35820 loaded a fresh copy of precisely that Manual once, with zero writes. The first stock AC callback on the root accepted the matching graph, active L3 grant, descriptor and both owner/caster links. It suppressed the stock penalty. |
| Frame 527 | First eligible world, first rider and uninterrupted streak all began at the saved tick. The actor, expiry and standard debt matched. |
| Frame 556 | After 30 consecutive unpaused Default frames the same root had 3.886 s left. Standard and swift had 3.8070035 and 3.72441959 s left. Rider move and all three Horse debts were zero. The same pair and generation remained mounted against the living hostile target. No replay, mark or Challenge refill. |
| Frames 993–994 | Expiry and readiness coincided at tick 432114040000. No root, no stock penalty, no outstanding debt before Dismount. One accepted ordinary Dismount left 2.985498 s on Move and no pair, pending activation, partner, poison, mark or ledger entry. |

Descriptor 25 appeared once at value zero at save, commit, first rider and loaded boundary. Descriptor 0’s −2 was absent at each. Handles matched within each process. Clock, actor availability and world readiness were sampled over the full streak. Modifier inventories were compared at the stated boundaries. Save-05 recorded one Challenge mark and 0/1 uses immediately before and after writing. Cold-05 recorded zero marks and 0/1 uses in the settled world. This documents the live boundaries only. It does not establish whether the mark itself was serialized or when it cleared. The separate 02A post-combat reload began with zero marks. No retroactive exemption for legacy charge buffs is claimed.

### Ordinary Ranger result · PRO-02B-01

Ranger-07 passed raw and final on `c38e9a1e` in process 30168. Full WhatIf row 335 preceded launch row 336. One isolated foundation load, zero writes.

- The level-4 Ranger used its own Horse. At frame 1068, 12 proposals were rejected on caster range. The next projected point had 8.995 m caster range and 8 m horizontal Horse travel. The Horse and target radii were 0.9 and 0.7 m and weapon reach was 0.6096 m. Each of proposal, spawn and targeting showed a clear center and 24 side samples through the 5.7904 m landing distance. Minimum body clearance was 1.234 m. This establishes a usable route. The earlier Ranger-06 obstruction remains unattributed.
- At frame 1167 the policy allowed the charge and one real click dispatched the shell. One standard act followed at 1168 with peak standard debt 5.96 s. One admitted order, Horse movement, zero rider movement commands, no extra preparation. At 1210 the Ranger rolled a natural 2 with +11 total including stock +2. The roll missed. No Cavalier contribution or Challenge damage modifier appeared. This is direct modifier evidence only.
- The command completed at 1227. AC contribution was 0 before charging, −2 on the roll and at handoff, then 0 at expiry on 1366. Both pairs ended unmounted. The original eleven inventory entries and six hire-bound entries were accounted for, hands restored, control identity unchanged, money 1,841 and main and original rider XP unchanged at 0 and 5,000. Target, group, temporary faction and memory cleanup succeeded. The fixture restored AI and pause state. Company-01 remains separate evidence.

### Contract map for integration review

The ledger rows below resolve to the actual source, package, request, display plan, raw and final hashes, reader blobs and acquisition logs in [SPRINT-02B-EVIDENCE.json](SPRINT-02B-EVIDENCE.json). Each historical result belongs to its own package.

| Contract | Implementation and focused evidence | Native result | Limits |
| --- | --- | --- | --- |
| C02B-1 | Hidden L3 grant, `MountedChargeLease`, `CavalierChargeEffects`, stock component and restored owner controls. | 180/182/184 compare L3 +4, L2 stock +2 and the separate L12 Challenge penalty. 212 on foot, 268 isolation. 332/334 prove the active mounted exemption after a fresh load. 336 supplies ordinary mounted +2 and −2. | New qualified origin only. One mark around the write, zero at settled load. |
| C02B-2 | `CavalierStrike`, `Contribute`, command, roll and generation matching. Focused duplicate, cancellation, critical and miss controls. | 191 natural 20 and single confirmation handling, 195 interruption, 197 Pounce, 216 Challenge +12, 253 missed first attack consumes +2 with stock-only follow-up. 336 excludes transfer. | Target switch, pet and intervening opportunity sequences retain focused coverage. Neither miss proves damage delivery. |
| C02B-3 | Existing charge owner, native budgets, scheduler, Horse movement, handoff and cleanup. Paired activation, #97 and six-pair tests in the rehearsal. | 180/191/193 cover real time and both initiative orders. 195 retains cost. 332/334 retain generation and debt with no replay, then one paid Dismount. 336 records one admission and a single Horse path. | Prior timing cases were not repeated on this DLL. No combined native launch. |

### Settlement and recommendation

The original session changed before native work. Cavalier waited for the new session to settle. All three launches used the same supported 1920×1200 remote display and stable session stamp. The independent monitors retained 27, 23 and 29 samples respectively, with no drift through exit. Each settlement independently verified 1,057 Mods files, 95 protected saves, 316 profile and cache entries, exact UMM and PlayerPrefs, no cache exception, no game, authorization or surviving lock. Both DATA windows were released. No display or recovery exception was needed.

| Ledger rows | Work | Charged seconds |
| --- | --- | ---: |
| 322–323 | Initial synthetic refusal and corrected pass | 107 |
| 324–326 | Standalone Candidate, fingerprints and package | 521 |
| 327–329 | Combined Candidate, fingerprints and package | 658 |
| 330 | Prior evidence replay | 4 |
| 331–332 | Save-05 WhatIf and live | 219 + 106 |
| 333–334 | Cold-05 WhatIf and live | 81 + 86 |
| 335–336 | Ranger-07 WhatIf and live | 86 + 113 |

This batch charged 1,981 s. The same ledger through row 336 has charged 33,819.2 of 41,400 s and retains 7,580.8 s. All 28 Charge launches have package-matched preflights. Final results are 16 passes and 12 failures. All three conditional slots remain unused. Deadline 18 December 2026 at 19:00 UTC.

Independent local review accepted the exact source, combined rehearsal, package identities, receipts, ledger, restoration and contract map for referral to Pro. The 28 game and final pairs break down into 16 PASS/PASS, nine FAIL/FAIL and three PASS/FAIL.

**Recommendation to Pro** — accept these two demonstrations and review Sprint 02 for integration. Both drafts remain open. This packet does not start integration or the next sprint.
