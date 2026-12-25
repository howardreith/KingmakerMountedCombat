# Crowded mounted attacks

> **Before the turn-based plans are run again (24 December 2026).** Release 0.2.27 lets the horse take a five-foot step up to a hovered enemy
> instead of riding. By reading, the foe of `hit-beyond` in `ordinary-tb` and `crowded-tb` now lies within that step, and `CrowdedTrajectory.ps1`
> refuses a step's debit. Place it at about lane 5, in all matching plans, or teach the reader the step. The longspear retreat of `hit-near` in
> `crowded-tb` and `reach-tb` may become a step as well. Not run; the results below are from earlier code.

## Two-slope gameplay result, 22 December 2026 UTC

**#118 is ready with documented limitations for the reproduced real-time PF2 interruption.** Keep the draft open for the owner's decision. [The gameplay change](https://github.com/howardreith/KingmakerMountedCombat/commit/31491d7c5df4761311ccf270ae1ccc9df74afc35) let the rider finish the original ordinary attack from the exact failing pose. A second ordinary attack turned safely. The game recorded PASS. The **launcher verdict remains FAIL** because the second saddle pose missed the specified height tolerance and the settings guard required recovery.

### What changed in the game

The two-slope run `cav08-plan-reach-slopes-01` used the same isolated Horse foundation, a level 3 rider, a longspear and PF2's enabled 2.1144 m minimum. Each target was 2.55 m from the horse horizontally at a 75° angle. The rider dismounted at peace between placements and remounted. The fixture waited for native readiness. Each assigned-target click went through the game's ordinary handler.

| Observation | Earlier failure, `reach-rt-02` | Corrected first slope | Corrected second slope |
| --- | --- | --- | --- |
| Initial rider distance, 3D | 2.4758 m | 2.4758 m | 2.6012 m |
| Rider distance if the horse turns | 2.0832 m | 2.0832 m | 2.3837 m |
| Horse yaw | 0° to 285° | Held at 0° | 0° to 285° |
| Attack rule | Free reaction 15 | Ordinary 14 | Ordinary 33 |
| Native action at Act | No ordinary Act | Standard 5.259 s | Standard 5.154 s |
| Outcome | 14 interrupted before release | 2 + 9 vs AC 14, miss | 8 + 9 vs AC 16, hit for 18 |

* **Exact failure pose corrected.** The initial horse, target and rider positions and heading matched frame 601 of the failure at recorded precision. The new order was admitted at frame 969, started at 970 and released at 992. All 25 samples held the horse and saddle stationary. Both rider and mount threatened at the swing. The rider missed normally and the target remained at 3,000 HP. The attack's `deal` field is an event identifier. Damage is taken from the linked damage event and HP change.
* **Safe turn observed, exact height comparison inconclusive.** The second horse and target positions matched the control in `reach-rt-01`. After remounting, the rider's horizontal offset also differed and the vertical gap was 0.4994 m instead of 0.4378 m, outside the 0.01 m tolerance. The measured pose stayed legal through the turn. Order 33 was admitted at 1314, started at 1315 and released at 1340. All 28 samples belonged to that order. Target HP fell from 3,000 to 2,982. This demonstrates that safe turns still occur. It does not isolate height alone or retest the old 2.1221 m boundary. The assertion is unchanged.
* **Ownership and cost.** Each click produced one rider dispatch, no mount dispatch, one ordinary attack against the assigned enemy, no opportunity request or swing, and no horse or target translation. Both native Acts succeeded. Attack age plus remaining Standard cooldown was 6.000 s each time, with zero Move debit. The fixture then stopped the maintained order, accounting for the end events at 993 and 1341. Neither interruption preceded the paid attack.

The evidence supports preventing an optional turn across PF2's minimum. It does not identify the original reaction caller from a live stack. The original physical crowd click without PF2, a complete live retreat after movement and the earlier turn-based reach failure remain separate limitations. No broader claim about these cases, no changed failure labels and no further launch requested.

### Qualification and settlement

The prospective merge of `cd0194d6` and main `8ac19fa9` had identical gameplay code to private commit `7b2c17ce5a7a798083b7404ec1ee498a8d560769`. Differences under source, scripts and tests were confined to the diagnostic arena and existing sampling selection, the private plan and reader, and their manifest. The private DLL is distinct from a release build.

* `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker` passed 9/9 in 631 s, including `Test-ProperFlankingCoverCompatibility.ps1` 129/129, `Test-CrowdedAttackPlans.ps1` 286/286, components 1,706/1,706 and assembly 844/844. An initial 6 s stop for missing local references is retained. Both compiler inputs were verified against repository pins.
* `Package.ps1 -ArtifactQualifier slopes-7b2c17ce` passed source 159/159 and package 12/12 in 82 s. The ZIP contained the tested 10,513,408-byte DLL, MVID `6e062268-471b-4ec0-8305-e577cfca8fdb`. SHA-256 values follow.
  * DLL `b7d107e31a283a50a6e67bb548bcc063b4912680365f94d5e01a95d6b14f872d`
  * Private ZIP `966b580f3a2c27eeaab11fa73e379bf2d5604a4e446b77c27b34589d0ab6ec3c`
  * Plan `b9431b5c48de279641bdfdc54f804b4f8bba73bb904e93134675f0194c5f8331`
  * Game result `7fecf57a55a7803b5513ad86773fab108293c8a5149fce0185165f6d86207a4d`
* `Invoke-KingmakerRuntimeScenario.ps1 -Scenario cavalier-plan` ran in the approved two-slope batch. The remote preview took 28 s. A display mismatch stopped before transaction admission. A fresh console preview took 43 s, followed by one guarded run charged 211 s. The run used a read-only isolated copy of `cav02-foundation-horse-01` and made zero save requests. Entries 198–203 on `crowded-attacks-20261221` total 1,001 s. The authorized ceiling increased to 320 minutes. At release the ledger was idle at 312 min 14 s, with 7 min 46 s remaining.
* The console session left four changed Unity preferences, including resolution height and Use Native. The launcher retained its lock. The original failed receipt did not certify save protection. Independent no-save evidence, transaction records and live digests verified the protected saves, baseline, Working and Mods. A separately reviewed private recovery at `9f7470d104ffa7e8ae76e1d5e8fbc1340ed7fd08` was confined to the exact run, snapshot, settings and launch evidence. Its 14 read-only checks passed. `Recover-KingmakerRuntimeTransaction.ps1` and then `Recover-KmcPersistenceProfile.ps1` each passed WhatIf and guarded recovery. Independent readback verified exact preferences, UMM parameters, profile, Mods, saves and all 11 original evidence hashes. No game, lock, journal or unsettled ledger remained. The shared reservation was released at 04:59 UTC. Recovery code stays outside the PR.

**Proposed release note.** Fixed a real-time mounted attack that could turn a rider with a reach weapon too close to the target under Proper Flanking 2, interrupting the ordinary swing. The horse can still turn when the rider stays in reach.

Earlier checkpoints follow in reverse order. Their decisions reflect the evidence available at the time.

## Stationary PF2 comparison, 22 December 2026 UTC

**Keep #118 in draft. Gameplay was not run.** Both attempts to start the private comparison failed before Kingmaker launched. The correction in `31491d7c` still has the four passing offline replays and 1,533 passing attack-path checks below. Neither transaction tells us whether the rider now delivers the ordinary strike in game. #119 remains merged independently.

The intended comparison used a read-only copy of `cav02-foundation-horse-01`, a mounted longspear, two assigned targets at 2.55 and 2.85 m on the recorded slope and a 75° turn. The first turn was expected to cross the PF2 minimum and the second to remain legal. Each required one ordinary rider strike and one native Standard payment without a reaction or movement. No attack was dispatched.

### Private build and attempts

The combined source at `260d7abd` matched the prospective merge of `76d86f4a` with main `8ac19fa9` under `src`, `scripts` and `tests`. Only the private fixture, plan, reader and manifest differed for this experiment. The fixture restricted placement to the recorded slope and enabled existing sampling for this plan. The resulting DLL differs from the draft's standalone build. No private test code or artifacts were added to the PR.

* Two early Candidate invocations stopped on local reference configuration (5 s and 3 s). With the pinned paths restored locally, `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker` at `6b1dca40d4ba2680df26a5f59b58ca3d4baedd44` passed 9/9 in 399 s. This included `Test-ProperFlankingCoverCompatibility.ps1` 129/129, `Test-CrowdedAttackPlans.ps1` 286/286, components 1,706/1,706 and assembly 844/844.
* `Package.ps1` with qualifiers `stationary-6b1dca40` and `stationary-5f82e730` passed source 159/159 and package 12/12 (59 s and 64 s). The second source `5f82e73099bee60a9d9141b1b7102ea76dde108b` changed only the manifest to register attempt 02. Both ZIPs contained the exact tested 10,513,408-byte DLL under the 16 MiB limit. DLL SHA-256 `8e28fd4e109f1516c65d45338f2092d08cf903c3fe5b5f8d980aee37ab914765`, MVID `f6c3e90a-714a-4e2a-96a9-8bc0afddb670`. Plan SHA-256 `24400f858af32aca3cd1469fe647d3767ed22b38c3eb6038e512b3d26e3c5cb9`.
* `Invoke-KingmakerRuntimeScenario.ps1 -Scenario cavalier-plan` used a matching `-WhatIf -DevelopmentScopedAudit` before each guarded transaction. A display transition required a new preview each time. The final matched display was 1920×1200 remote. Both `launcher-failure.json` files record `launchIssued=false`. Both `runtime-result.json` verdicts remain FAIL with no game result.

| Run | Preview times | Transaction | Cause | Private ZIP SHA-256 |
| --- | --- | --- | --- | --- |
| `cav08-plan-stationary-reach-01` | 24 s, 29 s | 46 s | My private branch name lacked the required `codex/mounted-combat-` prefix. | `bac91326dd095d30045e822e7551bec0dbc1dc85df38e362e6f635b341a8746d` |
| `cav08-plan-stationary-reach-02` | 27 s, 29 s | 57 s | The corrected branch passed. Admission began with 624 s. At the final game check about 568 s remained against a required 600 s. | `82076cd26231559effc60ec4a211537cf884ce6cf2b6e8692b36cb188a1933aa` |

Independent readback matched the pre-transaction Mods and protected saves, baseline, Working and profile for both attempts. The game was absent, the seven locks and journal were clear, and both ledgers were idle. The shared reservation was released at 04:22 UTC. Entries 187–197 charged 742 s to `crowded-attacks-20261221`. The owner increased the allowance from 300 to 305 minutes. Total 295 min 33 s, remaining 9 min 27 s. The two-failure limit closes this selection. All earlier failed selections stay closed.

### Remaining decision

A different comparison would hold horizontal distance at 2.55 m and turn angle at 75° across the two recorded slopes. The measured vertical gaps of 0.1671 and 0.4378 m put the projected rider on opposite sides of the 2.1144 m minimum. The horse should hold its heading only on the first slope. Both ordinary orders must remain engaged and spend Standard once. This separates a height-sensitive correction from simply suppressing the turn at short range. A free substitution despite a prevented crossing would challenge the proposed cause. An unmatched slope is inconclusive. This comparison is **not authorized or queued**.

Estimated cost for one such guarded comparison is 12–15 metered minutes including a focused Candidate, package, preview and launch. A 15-minute extension of the existing ledger would leave room for the 10-minute minimum at game start after staging. It would also need explicit approval for a new selection and batch, a fresh reservation and normal restoration. Neither the current allowance nor a time extension alone reopens the failed selection.

## Real-time longspear correction, 22 December 2026 UTC

**Hold #118 for one focused native check.** [Source 31491d7c](https://github.com/howardreith/KingmakerMountedCombat/commit/31491d7c5df4761311ccf270ae1ccc9df74afc35) prevents an optional horse turn from carrying a legally positioned rider inside Proper Flanking 2's minimum. The old failures remain recorded. #119 merged independently in [8ac19fa9](https://github.com/howardreith/KingmakerMountedCombat/commit/8ac19fa9e9a9659b35e3f70d1b1de808e9177209).

### Ordinary order 14 and reaction 15

The `cav08-plan-reach-rt-02` samples give actual 3D positions in metres. Horse position stayed at (−16.7373, 2.0234, 8.1253), target at (−19.2004, 3.6292, 8.7853). Both had zero translation. The rider's eye was 1 m above the sampled rider position. PF2's first unshifted gate was admitted with direct sight, minimum 2.1144 m and command radius 3.4288 m.

| Frame | Horse yaw | Rider (X, Y, Z) | Rider to target, 3D | Observed command or rule |
| --- | ---: | --- | ---: | --- |
| 601 | 0° | −16.7373, 3.4621, 8.5989 | 2.4758 | Click accepted, Standard 14 |
| 602 | 0° | −16.7373, 3.4621, 8.5989 | 2.4758 | 14 starts |
| 603 | 285° | −16.8551, 3.4621, 8.5840 | 2.3599 | 14 still owns Standard |
| 604 | 285° | −17.1947, 3.4621, 8.2479 | 2.0832 | Free 15 starts, deals 20, acts and ends successfully. Then 14 ends interrupted with no ordinary act. |

Rotating the initial saddle offset around the horse by −75° predicts the last position to within 0.1 mm. The same horizontal spacing, offset and turn in `reach-rt-01` produced a different outcome. Its vertical gap was 0.4378 m instead of 0.1671 m. At frame 692 the rider was still 2.1221 m away. The frame 715 ordinary hit recorded both rider and horse as threats, with one Standard payment. The failed frame 604 reaction recorded only the horse as a threat.

### What the installed code explains

The event log records the reaction, the strike-time threat query and the end sequence. It has no caller stack, engagement dictionary history or second measurement of the shifted point at frame 604. The following is the reconstruction from those samples and installed code. The frame 604 sample shows the last admission before the terminal event. It cannot establish what the next target check returned.

1. **Reaction.** Kingmaker `UnitCombatEngagementController.TickUnit` (0600934D) checks each existing engagement again. The three-argument `IsReach` (06009358) receives PF2's postfix (06000067), which rejects a reach target below the 3D minimum. Call of the Wild's `IsEngage` prefix checks this same reach predicate before any special threat alternative. Losing reach calls `Disengage` (0600939B). It asks `ShouldAttackOnDisengage` (060093A2) and can request `AttackOfOpportunity` (060093A1) before removing the engagement. The ordinary single-enemy path needs no enemy translation. No earlier enemy attack, spell, get-up event or forced trigger is evidenced. This is the best-supported initiator of 15. The trace alone cannot exclude a separate forced request.
2. **Interruption.** Free is slot 0. Standard is slot 1. Native `Run` (060026B3) does not evict an already started Standard when installing this Free command. `TickOnUnit` (0600911C) visits Free first. During Standard windup, `UnitAttack.OnTick` (06002680, IL offsets 199 and 208 decimal) calls `UpdateTarget` and interrupts on false. KMC's prefix delegates that check to `ValidateNativeSequenceTarget`. For this started order the native point includes PF2's `GetTargetPoint` postfix (0600006C). At the recorded pose the computed point is about (−13.8603, 3.1843, 7.3545), effective distance **3.4520 m > 3.4288 m**. The target was alive and stationary. This rejection suffices to end 14 independently of 15. No fixture Stop occurred between the two events.
3. **Turning.** Both `FaceTargetWhileWaiting` and `StartChildAttack` can request the same heading. The latter calls `ForceLookAt` (06008365), which sets horse orientation. The rider anchor is parented to the horse. The measured saddle displacement follows that turn. The log cannot separate how much rotation came from each request.
4. **Without PF2.** The native slots and disengagement behavior still exist. Neither this inner cutoff nor the steering shift applies. At frame 604 the ordinary unshifted mechanics distance is 2.0765 m. The same recorded poses stayed legal in the PF2-absent replay. The base-game sword comparison also delivered the four requested ordinary attacks. The player's physical click remains unverified.

Installed game SHA-256 `3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb` matches the run. PF2 SHA-256 `b12baf538f0568b51c3b0e26d8d061d0cc3ad61a18b3e63c8b008c439b8a2666` and the enabled dead-zone setting match the staged copy.

### Correction and verification

On ordinary real-time rider melee only, project the rider's current offset through the optional facing turn. Keep the horse heading if that turn would take the rider from outside to inside the enabled minimum. The rider still turns to aim, and the next real native target check still governs. No change to reaction requests, player cancellation, action budgets, pathing, Charge or turn-based routes.

A private one-off replay used the existing attack-path harness and the production command and admission methods. It modeled the measured saddle transform and the single-enemy disengagement branch, with the PF2 minimum supplied from the run. For order 33 the incoming orientation was inferred from the offset as the mount was turning. This isolates the release pose from its earlier retreat. It does not simulate the whole encounter.

* Before, `b19fd00d` passed the two absent controls and failed both enabled poses in 5 s. In both failures the reaction completed while the ordinary order retained Standard. The actual sequence predicate then returned false. For order 33 the distance fell from 2.2679 to 1.3367 m, giving 4.1626 m effective distance.
* After, `31491d7c` passed all four in 4 s. Both enabled poses kept engagement and made one paid rider attack. Both absent controls retained normal horse facing. No test inventory or observer changes.
* `Build-Local.ps1` passed in 85 s, source 159/159. Release DLL 10,506,240 bytes, MVID `a12fdfbd-0107-444f-b1c1-84ddff8e9c68`, SHA-256 `33f9dc1666e8f18d5ec3d36aee9c49d087e221103dcce2b8ab5de89e1ac44aeb`. Unmodified `Test-MountedAlpha2AttackPathHarness.ps1` passed 1,533/1,533 in 176 s. This is a focused branch build. No new package, live transaction or release.
* Entries 183–186 in `crowded-attacks-20261221` used 270 s. Total 283 min 11 s of 300, idle, 16 min 49 s left. Both earlier reach selections remain closed.

### Original native proposal before the two launch refusals

Authorize one new stationary comparison using the existing position and attack records, after a fresh shared reservation. Use the same isolated horse, longspear and PF2 profile. Qualify a sideways order with the 2.55 m lane, initially legal and facing projection below 2.1144 m. Compare with a second settled pose in which the same turn stays above the minimum. Wait for native readiness and keep both horse and enemy stationary. Require the first horse heading to hold, the safe turn to proceed, and one ordinary paid strike per order with no free substitution. A reaction or interruption with the crossing prevented would challenge the explanation. An unsuitable pose is inconclusive. Do not relabel either exhausted plan.

Allow about 12–15 metered minutes including focused Candidate, package, dry run and one launch. Preserve the 10-minute admission minimum after offline work. A 5-minute allowance increase would leave room to admit the launch at the expected timings. Do not launch if the actual remainder is insufficient. Earlier results follow.

## Completion decision, 22 December 2026 UTC

**#118 BLOCKED.** An accepted ordinary longspear attack was interrupted in the same frame as a rider opportunity attack in two guarded real-time PF2 runs. Keep this draft out of the release. The original crowded click without PF2 remains unconfirmed. [Opening Charge](https://github.com/howardreith/KingmakerMountedCombat/pull/119) qualified independently.

### Ordinary mounted melee without PF2

The base-game-only fixture used the assigned native attack handler. In `cav08-plan-ordinary-rt-02` on `658f68d7`, the game completed all 23 steps. The longsword hit the assigned enemy in each case. Rider orders 17, 38, 55 and 74 each produced one ordinary attack, no reaction and one Standard debit. The remaining Standard seconds plus attack age were respectively 5.151 + 0.849, 5.168 + 0.832, 5.165 + 0.835 and 5.206 + 0.794. In the crowd, the horse stayed in place with no Move debit. The rider's gate was admitted at frame 4229 with PF2 unbound and zero minimum. Order 38 released at frame 4254 against the intended target, never the bystander.

**Keep the outer FAIL.** The open and crowded cases passed. In the measured band and longer approach the reader could not confirm the final weapon pose from post-rule standing positions. Payment, movement, nominal and production distance passed. The run does not prove physical mouse targeting. The original report, the earlier TB result, the earlier 20.344 mm RT miss and failed selections remain recorded below. The remaining changes concern opening Charge, counting ordinary swings separately from reactions in the test, and a live PF2 retreat. No repeat of the exhausted ordinary selection.

### PF2 and the direction of travel

The installed adapter reported a 2.1144 m minimum and 3.4288 m weapon radius for the longspear in these runs. For the straight-slot regression the old three attempts failed before moving. The search now chooses a checked sample inside the first continuous legal straight segment, with the arrival edge checked too. A single short admissible sample remains usable. Both readiness states took the 2.60 m goal on the first attempt, stopped short on admission and spent one Standard. The mirrored side openings still worked in two and three attempts. Closed, late failure, narrow sight and bound-route controls passed. No additional route or agent query.

* `reach-tb-01` on `c9e2016b` had a first legal admission on 14 and a shifted distance rejection on 34. Carrier 35 moved outward. The enemy reacted against the rider on 36. Rider reactions 15 and 43 were free. The fixture counted those reactions and issued Stop without waiting for the ordinary strikes. The separate damage arithmetic check also failed. The fixture now excludes reactions when waiting for and counting the requested ordinary attack. The original FAIL and evidence are preserved.
* `reach-tb-02` on `f6ac3f09` placed the nominally legal control on different terrain. The adapter shifted the point and returned `OutsideNativeDistance` before movement. Bound lateral carrier 15 moved about 0.05 m, costing 0.009843 s of mount Move. Order 14 ended interrupted without a swing or Standard payment. This is a real unsuccessful order at a different pose. The setup did not establish a legal stationary control and stopped before the second target. The new real-time logic never changes this route. No turn-based retry or claim of a turn-based retreat fix.
* `reach-rt-01` on `f6ac3f09` gave the stationary rider an ordinary longspear strike on 14, Standard 5.148 s at Act. The near case had direct sight, an in-range true target and a shifted point rejected at frame 870. Carrier 34 received an outward goal 1 m away. Order 33 reached admission during the turn at frame 879. As the mount faced the enemy, the rider shifted forward. A free opportunity attack on 35 coincided with the interruption of 33 at frame 880. No ordinary release. The correction keeps only the exact unfinished real-time retreat moving while the projected target-facing rider still fails native distance. Actual admission and spending remain native.
* `reach-rt-02` on `100d30d8` failed before it reached the near case. At 2.55 m, the native click handler accepted ordinary rider order 14 on the intended enemy. PF2 was active, the target point was unshifted and admission passed at frame 601. Command 14 started at 602. The horse rotated from 0° to 285° without translation. The rider's saddle offset changed with yaw. Neither the horse nor the target displaced. At frame 604 the rider made free `UnitAttackOfOpportunity` 15 against that same enemy for 20 damage. Order 14 was interrupted in that frame, with no ordinary rule and no Standard or Move debit. No fixture Stop on that reaction.

**Block #118.** In two real-time encounters the accepted ordinary order ended in the frame of a free rider reaction. The source of that reaction is unresolved. It would be unsafe to suppress reactions or replay payment. The latest stationary case never created a retreat goal. Reverting only the straight search would leave that case untouched. The target-facing correction still needs a successful live retreat. Keep the entire melee change out of the Charge release. Both reach modes and the earlier exhausted selections stay closed.

**Likely source, 2026-12-24.** The free reaction in `reach-rt-02` fits a fault found since in the leaving rule: the horse turned, the seat left
the foe's reach (or came nearer than PF2's minimum), and the game gave the seated rider an attack of opportunity because a carried rider has no
motion of its own. `MountedLeavingPolicy` now refuses it. Neither the recorded frames nor this branch has been run again with it, so the block
stands until they are.

### Focused qualification

Latest source for #118 is `0265c1077285819ad174149592cd52ccade91128`. The corrected mismatched-horse example expects a paid rider strike and still rejects incomplete evidence. `Test-CrowdedEncounter.ps1` passed 99/99. A detached run exposed an unarmed Unity frame lookup. It now runs inside an active sample only. The harness counts and pins the existing tenth identity. Earlier failures are retained.

The combined build uses main `6bf83cbc`, shared policy `56479efc`, this branch and #119 source `4b5e37f0be2a8a509daae72237b6702fa215cc62`. `Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -BudgetId crowded-attacks-20261221` passed 12/12 in 477 s on the final source. Focused scripts were `Test-OpeningChargeCallbacks.ps1` (213), `Test-ProperFlankingCoverCompatibility.ps1` (129, installed assembly), `Test-MmrTbApproachNativeContract.ps1` (122), `Test-CrowdedAttackPlans.ps1` (278) and `Test-MountedAlpha2AttackPathHarness.ps1` (1,533). Components passed 1,706, harness 287 and assembly 844. `Package.ps1 -ArtifactQualifier combat-final-100d30d8` ran once in 57 s, source 159/159 and package 12/12. Private diagnostic 0.2.23 only. The DLL was 10,512,384 bytes, MVID `6ff32cbd-d193-4f2b-b40c-d1a6448e0ad1`. The ZIP was 4,458,364 bytes.

### Owner check for physical targeting

Use a disposable turn-based fight without PF2. With the mounted rider's longsword and Standard ready, stand in reach of two adjacent enemies. Hover one with the sword cursor, note the highlight and target name, then click once. Compare the name with the combat log. Expect one ordinary rider attack, hit or miss, one Standard spent and no horse movement if already legal. Reload and repeat from another angle. Record any different highlight, refusal, movement or free reaction separately. This checks a gap in the assigned-target evidence. It cannot clear the independent PF2 failure.

**Proposed note held with #118.** Improved mounted melee positioning for nearby enemies and short retreats with reach weapons. Do not include this claim in a release while ordinary reach attacks can still be interrupted.

### Private combined builds

| Frozen commit | Tree | DLL SHA-256 | Diagnostic ZIP SHA-256 | Candidate and package seconds |
| --- | --- | --- | --- | --- |
| `658f68d74fcc0cdee04dbe8b5c907bae1500686f` | `49c540966f4a16e1fb10ce8aeba25f3a93402121` | `1f0123ca1fade8d3c841218b2084206e078aef62895c591be468aab1f107fb63` | `f016c71897139bc02539f73a3a8953704fd4df9beb87c5daa467d6400f72d2c3` | 479 + 58 |
| `c9e2016b5f285ae76098387165e3f71842888232` | `af30424c7efa9edc71d2d243b9a9cc51a9b08c0f` | `a1d0cdce0854b5c3ac0e9381f5df0e75590457c80ffcb4ed7aa8d22ae4d11ed2` | `3c15c79747934359cc690a848d2a2827cdcc5c2d86bc4e0b2a0393f13cbedea4` | 492 + 59 |
| `f6ac3f097db0ac4a3737007486d0b8546d70b4f3` | `39534192e0d9d55ee928305d05b9026a3044bbfc` | `92e9cb8f86b8f77b924a76ebaa46bb036d5bfdc78c984fb58a10b6872922cf41` | `d74650efbb46eb5d5b8cb68dd0b593598231c0c850861862f2306255ed4002aa` | 483 + 48 |
| `100d30d8aa7ee0c151aadb13ad50e2cc510392a8` | `2ab157248133cbef5c67d183943474eaf4759c69` | `70c50658c9c8a14c86c464f2ce0e7d80790060ac9687574b8536921ff6663afa` | `9e4722c2f9399d7a43fd607035173ff3625bcec08ab65ebb5c91a72c0ae81c4f` | 477 + 57 |

### Guarded runs and restoration

Run names above have the prefix `cav08-plan-`. Each used `Invoke-KingmakerRuntimeScenario.ps1 -Scenario cavalier-plan` with a matching `-WhatIf -DevelopmentScopedAudit` before the guarded launch. This audit scopes the historical archive comparison. Live safeguards stayed in force. The isolated foundation was `cav02-foundation-horse-01` with installed mods, or `cav08-minimal-horse-02` for the ordinary base-game comparison. No human saves were used. The private diagnostic ZIPs were never installed permanently.

The existing `crowded-attacks-20261221` ledger retained all failures. The owner added 90 minutes to 210. Entries 147–182 used 68 min 45 s. The total is 278 min 41 s out of 300, with 21 min 19 s remaining and zero active, interrupted or unreconciled entries. No new batch for exhausted selections.

All nine launches had independent restoration checks. The installed Mods tree, protected saves, baseline, Working fixture, profile and preferences were verified. One failed reach test required guarded recovery as described in the melee record. At handoff on 22 December at 03:19 UTC the game was absent, seven locks and the journal were clear, both ledgers were idle and the neighboring lease was complete. Cavalier was notified. No merge, release or permanent installation.

The failed `reach-tb-01` retained its lock after four preference values changed during a remote-to-console transition. The cause is unproven. The private incident fix `74b00007990497f6b7dbd1171e63b0e13e05ec89` was limited to that transaction. After independent review, 12/12 scoped checks and confirmation of no save operation, `Recover-KingmakerRuntimeTransaction.ps1` and then `Recover-KmcPersistenceProfile.ps1 -AfterTransactionRecovery` each passed their own WhatIf and guarded recovery. Independent readback matched all 66 preferences, Params, installed Mods, protected saves, baseline and Working. The eleven original evidence files were unchanged. The incident tooling is excluded from both PRs.

### Time spent on gameplay

Each row shows the ledger seconds for the dry run and launch. Status refers to the full scenario.

| Selection | Dry run | Launch | Result |
| --- | ---: | ---: | --- |
| ordinary-rt-02 | 21 | 136 | FAIL |
| opening-rt-01 | 21 | 93 | FAIL |
| opening-rt-02 | 22 | 104 | PASS |
| opening-paused-01 | 20 | 99 | PASS |
| reach-tb-01 | 19 | 122 | FAIL |
| reach-tb-02 | 20 | 98 | FAIL |
| reach-rt-01 | 19 | 103 | FAIL |
| reach-rt-02 | 20 | 95 | FAIL |
| opening-paused-02, Charge alone | 20 | 104 | PASS |

The records below retain their original verdicts.

## Sixth review, 21 December 2026

**Draft. The reported turn-based refusal without PF2 remains open.** [Observer, readers and staged checks](https://github.com/howardreith/KingmakerMountedCombat/commit/76655d15bf548c973386e32fa287f948a38ec7b1) address how the experiment distinguishes input, attack and payment. Action rights, path search and reaction rules are unchanged. [Operator protocol and interpretation](CROWDED-INPUT-EXPERIMENT.md).

### Before and proposed after

The supplied R6 review ran synthetic streams on `74323610`. Its logs show 36 encounter PASS lines, the resolved reaction and 19 negatives, and 128 trajectory checks. The extra probes below exposed gaps despite those results. The right column describes unrun regression expectations in `scripts/Test-CrowdedEncounter.ps1`.

| Case | Supplied observation on the prior reader | New requirement |
| --- | --- | --- |
| P0–P1 | Ordinary paid swing succeeded. Accepted fresh spent intent threw a missing-attack error | Keep both. Bind actor, target, generation, reason, dispatch and queue settlement. Distinguish unknown, refused, admission failure, pending, continuation, automatic proposal, horse-only action and rider strike |
| P2–P3 | Paid despite a different release selection or a changed prediction | Retain the paid fact and report the mismatch, clear, missing selection or unverified paired override |
| P4–P5 | Paid despite stationary rider Move or unexplained horse Standard | Compare both balances and step counters, actual motion and a separately priced horse follow-up |
| R1–R2 | Rejected a valid first gate at Run. Accepted a vanished slot | Preserve first gate and exact terminal stop independently. Require continuous ownership even while stationary |
| D1–D2 | Credited unowned travel and a 5.6 m step | Require actual travel on the admitted carrier, selected mode and remaining step allowance through the final debit |
| D3–D4 | Credited inconsistent and corrected exit fixtures | Require distinct roster identities, an event between request entry and return, the real reaction rule, one debit and a separate ordinary follow-up |

Installed 2.1.7b metadata read only. Assembly-CSharp MVID `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`, interface `060093A9` and handler `060093ED` both end in `simulate, muteEvents`. The wrapper forwarded both in order but the observer treated mute as simulation. Retain that order and record both. The installed-contract test and extracted attack-path harness now cover the binding and unequal values, including refusal before handler entry. The prior-spending harness covers same and different foes under both initiative arrangements.

Independent source review led to checking both native opportunity collections, excluding earlier active orders, binding costs to the attack frame, allowing an empty in-range proof, checking the final step debit and matching hostile keys across camera angles. The host remains unarmed. A qualified operator, independent foreground and hardware evidence, trace-enabled reaction subscription and natural departure are still needed. No new native gameplay evidence.

### Remaining PF2 and range issues

Both ready and cooling straight-slot failures below remain. The identical first two failures do not tell us whether the third path should go straight or to the opposite side. The existing synchronous mount-agent path request waits for completion. Its latency and impact on the agent's pending path, owner and avoidance have no measured safe bound here. Do not add a speculative query or a fourth attempt. Require actual path completion, cost, first displacement and absence of agent changes before selecting a discriminator. Preserve both side controls, straight, blocked, deep, late and the bound turn-based route. Keep the historical eight missing final gates, 20.344 mm nominal RT miss and uncertainty at rounded post-rule positions.

### Reproducibility

The supplied kit SHA-256 is `70fbaf04f83adbdab711f44453da102b9d346329219389a77ae0e5440d8bc56b`. The separate review matches the archived copy. The private R6/R4 worksheet preserves all 228 previous rows and adds 17, SHA-256 `a352f6e39b3a1f5e0a441e20359a308cc3d7e9babf682962f7da57ee103b27f6`. Combined Windows working-file SHA-256 values follow.

| File | SHA-256 |
| --- | --- |
| `CrowdedEncounterObserver.cs` | `f467ae98fbb321a0f77d8d01749cbba51b60b98d98f07f0fcac9563030889e95` |
| `CrowdedEncounter.ps1` | `88215da982623f823f64bc35401ad8a05d90a2acdf25cb65d6136723e8c602e3` |
| `Test-CrowdedEncounter.ps1` | `9a9c32cb7a9b2eef37d81d4e217386ebb8faf84e2269e1e2ba706a5b872a39a3` |
| `CrowdedTrajectory.ps1` | `c2b442457aec219c847c3ba8f9073a1a960518d9cc3b2c23411d8e12da9fbc8e` |

### Source identity and validation boundary

On the shared size change `56479efc6fbdb613680542226b1b06c0482bd3ce` once, apply the full `scripts`, `src` and `tests` diffs from `6bf83cbc` to #118 `76655d15bf548c973386e32fa287f948a38ec7b1` then #119 `b41eeed5f3c068ec6d2142c235c6bd13dc8e22f6`. Both `git apply --check` and `git apply --index` steps succeeded in a new detached worktree. `git diff --cached --check` was clean. `git write-tree` returned `05a54e243a8b5d0b5d562cf6cf82468246397c99` with 59 changed files. Documentation is separate. The 16 MiB DLL, 5 MiB ZIP and 4 MiB metadata limits remain. Prior artifacts apply only to their own inputs. #116 at `12a6e790` is excluded. Its eight known conflicts still need deliberate integration if selected.

No tests, build, Candidate, package, game or deployment ran this round. The original ledger has 146 settled entries, 209 min 56 s used of 210 min and four seconds left. No new ledger entry, delayed writer, reservation or runtime change. Keep the two exhausted selections closed and preserve the failed 16.7-minute Cavalier Paw WhatIf invalidated by delayed entry 140. A local cutoff alone cannot reserve the shared lane. Before future admission verify the exclusive reservation again inside the writer. Drain delayed tasks, finish accounting and verify settlement before releasing. Any later game comparison needs a fresh matched guarded WhatIf, a qualified disposable fixture and independent restoration.

Estimate 20–30 additional validation minutes for one combined offline pass including the changed focused cases, observer compilation, applicable Candidate and private package checks. Prior Candidate took 783 s including the build and prior packaging 131 s. The estimate allows a margin for the focused cases. A second full qualification would need a separate estimate. Allow roughly 10–15 minutes per future guarded game transaction including preflight and restoration, subject to re-estimation after the operator and fixture are ready. Neither estimate grants capacity.

## Fifth review, 21 December 2026

**Keep the report open.** The original encounter was turn-based without PF2. A successful assigned-target click cannot explain what the player actually pointed at. The previous TB pass, RT failure, eight missing final weapon gates and 20.344 mm RT nominal miss retain their original scope.

### Physical targeting and reactions

[The observer and readings](CROWDED-INPUT-EXPERIMENT.md) are opt-in and unarmed. They bind a single pointer cycle, preview, stored handler, native and paired decisions, actor, target and command to movement, costs and the unforced event stream. A second scenario records enemy requests and decisions, counters, the crossing and the actual opportunity rule. The hostile attacking the rider can differ from the rider's own target. Keep both distinct from a rider asking to react during Charge.

Independent source review identified nested simulated previews, a guarded refusal before handler entry, different attacker and pursuit targets, and the need for a separate RT scope. Corrections and synthetic controls are included. No operator, approved host entry point or verified foreground and hardware witness was available in this round. The new C# observer and its hooks still need compilation and native validation. No physical click, positive override or natural enemy reaction is established.

### Range evidence and carrier recovery

The ordinary reader still demands one carrier. The dedicated recovery reader requires each Run, accepted slot and end, exact order and destination, stationary failures, actual travel, an admitted final gate and one paid rider attack. Partial failures are distinct. A missing transition cannot prove a retry.

The standing probe at `f1e0d1a3` credited both 2.214 m post-rule separations against 2.2096 m. The new reader reports independent sampled nominal, production and weapon checks and post-rule horizontal bounds. It allows 0.5 mm per coordinate at each endpoint. Conflicting or uncertain event bounds withhold strict credit. The record is after the rule and could reflect knockback. It cannot establish an illegal strike.

### Open PF2 regression

The kit's Python model and each matching C# straight-slot patch were run in their own revisions after applicability checks. With clear sight and refusal before motion at X below 2.50 m or absolute Z above 0.35 m, ready and cooling cases produced the same split.

| Revision | First two refused destinations (X, Z) | Third destination | Outcome |
| --- | --- | --- | --- |
| `901dc1c1` | (2.10, 0), (2.339, 0.627) | (3.20, 0) | Both reached a usable point, one eligible act and one Standard |
| `f1e0d1a3` | Same | (2.963, −0.794) | Both exhausted the bound |

The first two refusals also occur when only the negative side is usable. Visibility and endpoint geometry give the same evidence in both cases. Choosing straight by default loses that side. The installed turn-based route helper calls the mount agent's FindPath and waits synchronously in `PairedAttackClickProbe.Query`. No bounded nonblocking alternative with proven heading, route completion, cost and absence of agent side effects was established. Keep three attempts and the bound TB route. The search is unchanged. Native mesh reproduction and a safe discriminator are open.

### Focused checks

| Original entry | Selection | Result | Seconds |
| --- | --- | --- | ---: |
| 139 | Python 3 `compare.py` and `CrowdedAttackGeometry` on `901dc1c1` | Model witnesses confirmed, 188 pass | 6 |
| 140 | Same C# group on `f1e0d1a3` | 190 pass, 2 straight-slot failures retained | 6 |
| 141–142 | [Opening handoff](https://github.com/howardreith/KingmakerMountedCombat/commit/88a0e69b4b0676ca15f9894262cdb3e95ceddbf5) before and combined | 210 pass, 3 fail then 213 pass | 2 + 1 |
| 143 | Combined `Test-CrowdedEncounter.ps1` | 36 PASS lines for grouped synthetic controls and refusals | 4 |
| 144 | Combined `Test-CrowdedTrajectory.ps1` | 128 PASS lines including both event crossings and rounding | 7 |
| 145 | Same standing probe on the reviewed reader | Failed for rider and horse as predicted | 2 |
| 146 | Combined `Test-CrowdedReaction.ps1` | One resolved reaction and 19 negative controls passed | 1 |

The C# probes used `Test-MountedAlpha2AttackPathHarness.ps1` with the supplied straight-slot patches only in disposable copies. The regular gate is unchanged. Original synthetic controls for sides, depth, blocked, rear, late, arrival and bound movement remain. These probes do not run Kingmaker. Integrated working-file SHA-256 for the observer is `3bcc7bdc4c3524a012bc2873140a417f4c30599ee1a1fd534179e152c02ce50c`, encounter reader `bcfefc00a0f61ab4b32379edf74bc9c80410a98750c5ffe23152ec1345f053f5` and trajectory reader `c2b442457aec219c847c3ba8f9073a1a960518d9cc3b2c23411d8e12da9fbc8e`.

### Combined source and remaining work

The detached integration index starts at `56479efc6fbdb613680542226b1b06c0482bd3ce`. From base `6bf83cbc` apply the complete `src`, `scripts` and `tests` diffs of [#118](https://github.com/howardreith/KingmakerMountedCombat/commit/fa88614d69cea7ad4833dec1bb70b677e5a77bea) then [#119](https://github.com/howardreith/KingmakerMountedCombat/commit/88a0e69b4b0676ca15f9894262cdb3e95ceddbf5). Both passed `git apply --check` and applied without conflict. `git diff --cached --check` passed. Tree `0f713c3a0091baf70131af9392f7c1699345b450` includes 59 changed files over the packaging base. The added #119 delta excluding the three shared size files matches the original stable patch ID `3e00cd647cdde020d64589e469dfed805dbac290`. Keep the two handoff documents separate until integration.

Use the shared size approval once. The limits are 16 MiB for the DLL, 5 MiB compressed and 4 MiB for metadata. Both gameplay drafts still carry their original size policy. The previous 10,490,368-byte failure and the later private packaging pass on different bytes stand. No new product DLL, Candidate, packaging or launch. At #116 `12a6e790` the read-only comparison with #118 still finds eight conflicts in the plan, manifest, cold source, request, admission and protocol code. Resolve those deliberately before building a wider integration.

Original ledger `crowded-attacks-20261221`, entries 139–146, used 29 of the remaining 33 seconds. Total 209 min 56 s of 210 min, 4 s left, no running or unsettled entries at handoff. Entry 140 started late at 23:29:48 UTC and invalidated Cavalier's concurrent 16.7-minute Paw WhatIf. No live transaction occurred. The final interval used an in-process time cutoff. Final settlement confirmed to Cavalier with no further shared writes. Preserve exhausted selections and every failure. The private worksheet now has 228 rows, SHA-256 `23428b55f503c97a14c8b13835bf871ae8a4cedb06a9e893510e223648b352dd`.

The last production build alone took 46 seconds. Obtain new validation capacity and a fresh estimate before further tests. Independently review the final inputs, build and run the applicable Candidate and affected checks again before any native claim. Require declared disposable fixtures, exclusive access, matched guarded WhatIf and independent restoration. No entitlement, release or installation changes.

## Fourth review, 21 December 2026

**The report is still open.** The supplied encounter had no PF2. The retreat repair below addresses a separate minimum-reach problem. The player logs still cannot establish a second physical press or the actor responsible for a reaction. This checkpoint supersedes the earlier size and movement recommendations. Historical results stand.

### Retreat and input

The kit's Python 3 model reproduced both missed depth cutoffs on `9b4c1721` and the lost negative side on `901dc1c1`. We then ran the actual `CrowdedAttackGeometry` group through `Test-MountedAlpha2AttackPathHarness.ps1`, using the same refusal predicates in each revision's own template. The prior revision needed the depth and side cases ported together. The supplied test patches applied directly to the reviewed heads.

| Runtime surrogate | Prior | Reviewed | [Corrected](https://github.com/howardreith/KingmakerMountedCombat/commit/1e6bd144e140a2a286e0fdf14a1a54fe382b5907) |
| --- | --- | --- | --- |
| Depth 2.38 and 2.50 m, ready and cooling | Four failures | Passed | Passed |
| Negative opening, ready and cooling | Passed | Two failures | Passed |
| Mirrored positive opening, rear and late obstruction, masked corridor, sealed path | Passed | Passed | Passed |
| Focused group | 158 pass, 4 fail in 5 s | 188 pass, 2 fail in 7 s including model | 190 pass in 10 s |

The last trial ranks fresh headings first and then greatest outward progress. A deeper repeated heading remains available when sight excludes new ones. In the negative opening the goals were (2.100, 0), (2.339, 0.627), (2.963, −0.794) metres. Both arrival edge and endpoint still require native admission. No fourth attempt, new movement budget or change to a bound TB route. Sealed paths terminated without an attack. Openings produced one eligible attack and one Standard payment. The group retains both initiative arrangements, stored-handler mismatch, a foreign veto, matching override and the short bite controls. It supplies deterministic carrier refusals. No live navmesh or physical hit test was run.

### What the evidence now measures

Both installed 2.1.7b `UnitMoveTo` constructors (060026FE and 060026FF) call `IgnoreCooldown`. `UnitActionController.UpdateCooldowns` (06009120) checks that flag. Paired movement accounting requires turn-based combat. See [movement investigation](CHUNK6A-COMBAT-MOUNT.md#L405) and [earlier real-time controls](PHASE-2-QUALIFICATION.md#L237). The reader accepts zero, unchanged and decaying RT Move timers. It refuses increases. TB still requires observed mount Move for travel and preserves rider Move and both step counters. Both modes need the exact live carrier, its stop and the paid rider attack. An admitted near pose is priced as stationary and cannot qualify a mandatory retreat.

The reader compares each actor's Move in attack standing to the bracketing order samples, and the rider's flushed act to standing and release. Events round to three decimals. The first Standard at release must agree within rounding and remain positive. A delay without comparable observations is unqualified. The recorded windup and the sampled release are evaluated separately for all five adapter outcomes. A 9 mm change that leaves the unshifted rider 4.4 mm outside its recorded radius passed the old helper (2 s failing reproduction) and now fails the evidence check. The reader cannot determine the legality of a live strike from this crossing alone.

* `Test-CrowdedTrajectory.ps1` emitted 127 PASS lines in 7 s and again in 7 s after independent review tightened the stationary test. RT exercises actual attack age without a turn. Both stationary cases now require the specific explanation and valid payment.
* The full ordinary case reader compared 16 results in 6 s. On **synthetic copies only**, adding a matching final gate to TB order 72 allowed the original reader to accept a matching row and three contradictory rows. The corrected reader accepted only the match. Changes to standing alone, act alone and both together each failed on payment while movement, nominal range, production range and weapon passed.
* All eight untouched assigned orders on `694a05cd` pass the new payment and movement checks and **lack the final weapon gate**. Seven meet nominal distance. RT 74 still missed nominal by 20.344 mm and was inside the production allowance by 29.656 mm. Preserve the TB PASS, RT FAIL, prediction failure, and earlier D2 failures. No older observation qualifies a changed binary.

### Frozen inputs

* Source `1e6bd144e140a2a286e0fdf14a1a54fe382b5907`, Release project build 46 s, 10,485,760 bytes exactly at the old cap. SHA-256 `5b1e457525e1bc91a7973f8faa73e92dff10d4f8fca84a063f48881ba9f78a81`.
* Local SHA-256 for `CrowdedTrajectory.ps1` was `a1a4ac3514c3098ca9568596a9f7224f1aa1cf28dbcdb84b8ca494deccb641b4`. For `Assert-CrowdedAttacks.ps1` it was `478f5378a318775a1a418676c8d45809b5b6b50d93fd93c07904c4ecbcb9ca65`. Plan manifest `3035e53bf2ba44732ad8510c00a12dc50ae03b715fa8be9d1931151c1b93b0d3`. No observer or scenario control changes in this round.
* `Test-CrowdedReaction.ps1` separated the ordinary rider and horse from one modeled opportunity and rejected 19 negatives. Installed contract checks `Test-MmrTbApproachNativeContract.ps1` and `Test-MountedAlpha2LifecycleContract.ps1` passed 117 and 116 respectively. These three took 12 s together.

### Shared packaging and validation

[Common packaging change](https://github.com/howardreith/KingmakerMountedCombat/commit/56479efc6fbdb613680542226b1b06c0482bd3ce) on `6bf83cbc` matches the three relevant files at Cavalier `4c622d93`, already in #116 at `9dd3b71d`. It is a separate review branch. Neither draft includes a second copy. Use the change once, skipping it if already present on the integration base. No Cavalier feature or evidence files were imported. Reconcile the eight reported #118 versus #116 conflicts before using that base, including plan, admission and protocol controls.

* The earlier 10,490,368-byte build **failed** under the 10 MiB rule. With the approved 16 MiB rule, both readers accepted those same bytes and a padded 16,777,216-byte fixture, and rejected 16,777,217. The validator accepted 4 MiB metadata and refused one byte over, a 5 MiB plus one byte ZIP, extra and duplicate members. The candidate reader also refused the duplicate DLL. Twelve decisions in 9 s.
* Local-only clean `7edcc312aa5900b45022df6e536c5227b5bd3cc8` used the shared branch plus the `src`, `scripts` and `tests` changes from #118 `1e6bd144` and seven #119 product files from `bcd95c39`. `Package.ps1 -ArtifactQualifier crowded-r4-7edcc312` and the second reader took 131 s. Source checks 159/159, package checks 12/12. The two permitted entries, pinned loader, hashes, assembly identity and manifest agreed.
* Private `KingmakerMountedCombat-0.2.23-crowded-r4-7edcc312-diagnostic.zip`, 4,450,419 bytes, SHA-256 `7ebb88290d123adbc1f7367a5e58309223a630b2724de1c1f968c5831eedc02c`. DLL 10,490,880 bytes, SHA-256 `62eec17225b87c84f0a5456b8f891e7cb75b286810331c44d69f75a87d1a5798`, MVID `6e89d7bd-37c8-4973-b5fa-98f29e61e9dc`. No release or deployment.
* Independent source review found no remaining blocker after timing and stationary-test corrections. Private `Regression-Worksheet-PR118-R4-PR119-R2.csv` retains 174 rows and appends 42, SHA-256 `20f8c078be20842a90cb2699f76b239a1829036a7f4ace5cc6853967a53a3bdb`. Logs and inputs remain in the lab's `analysis-cache/crowded-r4-20261221`.
* Original ledger `crowded-attacks-20261221` moved from 204.47 to 209.45 of 210 minutes. Entries 125–138 took 299 s together. All 138 are settled. The last comparable Candidate took 783 s, 750 s beyond the remaining 33 s for even one such run. No new full Fast, Candidate or native qualification. Both exhausted crowded selections remain closed. Cavalier retained its reservation. No game, save or live installation was touched in this review.

### Next comparison

After separate authorization, adequate budget, exclusive access, fresh Candidate checks and guarded WhatIf, use disposable fixtures and verify restoration independently. First capture the no-PF2 TB sword hover and physical press in the same crowd from two angles, with assigned and on-foot controls. Bind intended, highlighted, predicted, stored handler, IgnoreClick, order, target, movement, costs and strike. Include refusal, spent and wrong-target cases. Compare a ready hostile's actual threat exit with a step, no departure and a spent enemy. Record request, veto, counter, actor, victim, attack flag and ordinary follow-up. Separately compare paused and running RT Charge from the same stock slot on foot and mounted. Measure entry order, initiative, commitment, first displacement, one routine and cleanup. TB initiation and surprise remain refused. Reach work still needs a naturally rejected pose and matched side-opening control.

## Third review, 21 December 2026

**Keep the report open.** The two 0.2.22 logs describe the same PF2-absent encounter. The extra six rows show an accepted rider attack and a later suppressed refusal. They cannot establish a second press, an opportunity attack or a Charge attempt. The fixes below address demonstrated failure modes. The historical results below this checkpoint retain their original scope.

### Findings 1, 2 and 5

| Test | Reviewed `9b4c1721` | Corrected `5d79420b` |
| --- | --- | --- |
| 1. Temporary prediction A, handler B on an unbound dispatch | B started despite native refusal for A in both initiative orders | Zero starts, target writes, generation changes or debits. Native acceptance still permits B. A matching override retains its own proof. |
| 2. Clear sight, reject destinations before X of 2.38 or 2.50 m | Both readiness states exhausted the same three goals at X of 2.10, 2.339 and 2.339 | Both cutoffs reached X of 3.20 on trial three and produced one eligible rider act and one Standard debit. |
| 5. Foreign short-circuit to the final return | Transpiler accepted the altered rejection | Refuses the short-circuit, linear veto, wrong branch and duplicate predicate. The original installed shape passes. |

Kingmaker's physical Tick calls the stored mouse-down handler after IgnoreClick. Its handler can differ from the simulation. Check that call's actual handler, unit, frame and turn when a successful override is pending. A late mismatch in Run also suppresses the rider's subsequent manual-target write. A new native decision and dispatch closure clear the constraint. Tests cover stale frames, changed turns, later accepted decisions, abandonment, retained intent, an occupied live wrapper and carrier, and both initiative orders. The installed call-site test and the simulated interleaving establish different facts. No physical press was observed.

For a verified retreat, retain the short legal first leg and alternate heading. Reserve the final trial for greater outward distance when a legal endpoint and its arrival edge exist. Rear and later obstruction still find a side route. The masked corridor still works, and a sealed path stops at three failed trials without payment. No increase to reach, retry count or movement entitlement.

**Short bite.** At 1.80 m with the artificial 0.10 m bite, the explicit Horse request issued no path with unforced pathfinding off. It remained interruptible through Stop. With pathfinding on, the requested path belonged to the horse's carrier, travel was 0.45 m, and Move rose from 2.056137 to 2.156137. There was one rider act followed by one explicit Horse act, each paid, in both initiative orders. This explains the fixture timeout. Automatic follow-up in the player's encounter remains unverified. Horse gameplay was unchanged.

### Findings 6 and 7

The old reader accepted copies with free travel, Move charged to the rider, a spurious step, a stationary real-time horse debit and a flat 1.77 m rider at release with matching standing data. All five now fail. The new observer associates step counters with the actors. The reader reconciles movement and debt, permits real-time cooldown decay and requires an observable increase on the mount during travel. Samples cannot prove a debit entirely hidden by concurrent decay. Missing evidence is unqualified.

The opt-in observer records the actual native weapon gate at strike start and stamps the first action frame. The reader checks the order, event, timing, rider, horse, target, eye, weapon, adapter, effective point, adjusted radius and sight. It recomputes the PF2 distance at the release pose, including drift across the minimum. The elevated control remains valid. Release distance uses the current target within the original 1 cm drift bound. Tests cover four 9 mm reversals, each boundary and just beyond it, and a nominal miss with a second standing error.

**Immutable supplemental replay.** All eight assigned orders on `694a05cd` retained their standing, movement, direction and production-distance checks. All eight lack the new final weapon record, so none qualifies under the new producer contract. No historical verdict was changed.

| Original receipt | Supplementary observations |
| --- | --- |
| `cav08-plan-ordinary-tb-02` PASS | Orders 17, 36, 55 and 72 within nominal radius. Order 72 shows mount Move +0.364918083, rider Move and both steps unchanged. |
| `cav08-plan-ordinary-rt-01` FAIL | Orders 17, 38 and 55 within nominal radius. Order 74 moved 1.791092 m with no measurable Move increase. At release 2.229944 m exceeded 2.209600 m by 0.020344 m, leaving 0.029656 m inside production tolerance. The nominal failure and missing payment evidence remain separate. |

Raw game-result SHA-256 values are `f8e6f250ff1a9bc7ec8a237be93077693faf3435e99d6fd9d65fb75384797c03` (TB) and `30f37e26269375dd9720f210e97428788fe94606655c8262015f1859d60e40a6` (RT). Both restorations were verified in the prior checkpoint. Preserve the missing-prediction failure and all three failed D2 records.

### Offline checkpoint

The kit's isolated Python geometry comparison matched the supplied model. The test patch applied cleanly. The focused `Test-MountedAlpha2AttackPathHarness.ps1` template ran the crowded group with real extracted controller members. The supplied probes produced 156 passes and six failures. After adding the path-service controls, 162 passed and the same six failed. The final focused group passed 186 with zero failures in 1.58 s of executable time. Its generated source SHA-256 is `8705e51e38828575171474d1eb4d38d5ea03f0ffb26c2e868389bb175321e924`. The full attack template was outside the remaining shared window. Keep the earlier Candidate tied to its original binary.

```powershell
./scripts/Test-Tiers.ps1 -Tier Fast -BudgetId crowded-attacks-20261221 -Focused Test-MmrTbApproachNativeContract.ps1,Test-MountedAlpha2LifecycleContract.ps1,Test-CrowdedTrajectory.ps1
```

All six stages passed in 2.03 minutes with 1,703 components, 159 source checks, 117 approach checks, 116 lifecycle checks and 84 reader pass lines. The R3 product and tests are at `5d79420b8a0be2a3113c3f950a67bee2ec6e97e0`, Release DLL SHA-256 `8bea6ffe45e79e32099da589e3a33d53fc01bb67ef78deea37134fd780cb9d10`, 10,485,248 bytes, 512 bytes below the limit. Independent review covered the stored handler, active predecessor, final gate timing, PF2 drift, mixed Longsword adapter and real-time counter types. Earlier failed runs, including the incomplete path fixture, initial transpiler build and synthetic reader setup, remain recorded.

The detached size check applied only the seven #119 production file changes to #118. The Release build succeeded at **10,490,368 bytes**, 4,608 over the existing 10 MiB DLL limit. SHA-256 `47f6f2da72136cf7d67803ae66657b033794b5d55242658fb9605e6864a6e9c1`. The size check failed. Neither branch changes the limit. Keep the drafts separate until a reviewed size solution and a fresh combined check. No merge, packaging or installation.

The original `crowded-attacks-20261221` ledger closed this checkpoint at **204.47 of 210 minutes** across 124 entries, with zero active, interrupted or unreconciled. No new game, WhatIf, save, deployment or restoration transaction. The isolated window was returned to Cavalier at 21:48 UTC. The earlier two-failure guard remains in force. No batch change or retry. The private worksheet retains the first 133 rows and appends 41 results.

**Next comparison requires authorization.** One estimate across both drafts is 150 additional validation minutes, allowing 60 for applicable Candidate builds, 10 for focused fixture checks and packaging, and 80 for up to eight distinct guarded observations. Reassess actual cost before each admission. This estimate grants no time or access. Freeze and independently review the changed observers, disposable fixtures, case identities and controls first. Require a new exclusive display and lab reservation, fresh sibling locks, journal, leases, game, baseline, Cloud and profile checks, matching guarded WhatIf and independent verification of restoration after each run. Stop on any unsafe boundary. No player saves.

Prioritize the [physical protocol](CROWDED-INPUT-EXPERIMENT.md) without PF2. Use two camera angles, a real native path refusal with a positive matched override, accepted, assigned and on-foot controls, mounted-only reach and exhausted movement. Trace the hardware press, highlight, prediction, stored handler, order, movement, actual victim, payments and terminal state. Separately test a natural threat exit against staying still, a legal step, a spent or vetoed enemy and a reverse crossing. Record threat, cover, request, veto, opportunity flag, initiator, victim, displayed names and reaction counters. An injected opportunity is insufficient. Reserve separate matched real-time and turn-based opening comparisons for [#119](https://github.com/howardreith/KingmakerMountedCombat/pull/119). The prior PF2 experiment stays closed.

## Reporter follow-up and second review, 21 December 2026

**Keep #118 in draft.** The repaired path refusal, optional reach behavior and assigned control evidence are distinct. The ordinary physical click and apparent reversed opportunity attack remain open. [Opening Charge is a separate draft](https://github.com/howardreith/KingmakerMountedCombat/pull/119). Earlier results and rejected attempts below are historical and unchanged.

### Guarded assigned attacks on 694a05cd

**Turn-based PASS. Real-time FAIL on the approach distance.** Keep the player report open. Neither run performed a physical click. The turn-based engine accepted every tested order, so the recovered path refusal is covered by the detached and controller tests only.

Both used the same KMC-only 0.2.23 package, Longsword, read-only disposable Horse foundation and original `crowded-attacks-20261221:one-mount` batch. The arena selected different settled locations. In both modes each of the four inputs produced one rider request, one rider dispatch, one intended ordinary attack, no horse dispatch and no opportunity event. The PF2 adapter was unbound. A swing is counted regardless of whether the roll hit.

| Assigned input | Turn-based order and outcome | Real-time order and outcome |
| --- | --- | --- |
| Open, 1.65 m | 17, miss | 17, hit |
| Second hostile nearby, 1.65 m | 36, hit | 38, miss |
| Mounted-only reach at dispatch | 55, armor stopped the hit | 55, hit |
| Approach from 4 m | 72, move 73, critical hit | 74, move 75, armor stopped the hit, unqualified release |

In both modes the first three orders left the horse stationary with no Move debit. The rider can turn during the attack. At band dispatch the rider was 2.16530 m away in turn-based and 2.13939 m in real time, outside 1.8096 m. The horse was at 1.94000 and 1.80868 m respectively, inside 2.2096 m.

* **Turn-based** `cav08-plan-ordinary-tb-02`, PID 64412, 27 steps, completed 19:04:06 UTC. Each selected prediction had one event, matching rider, highlighted, assigned, routed and struck target, no conflict and no paired override. In the band, the native approach point matched the intended target. A two-point path spanned 1.56785 m. The sampled Move and step predictions were both zero. Path length alone does not measure a debit. Each attack paid rider Standard 6. The last moved the horse a net 1.85378 m, paid 0.364918 s of horse Move, and released at 2.14746 m. No step spent. The carrier recorded an in-range interruption. The loader inventory qualified, SHA-256 `e6f9c9613a61400ce0edd666633863033f78b6701ca0fe3547760c4996c9a751`.
* **Real time** `cav08-plan-ordinary-rt-01`, PID 2104, 23 game steps, completed 19:07:47 UTC. The game reported PASS. The outer reader failed C1. The last carrier moved a net 1.79109 m, stopped with a recorded in-range interruption and released at 2.229944 m. The rider was at 1.75740 m with sight and native admission. The horse was 0.020344 m beyond the nominal radius, inside KMC's existing 0.05 m `MountedCombatSpatialPolicy.RangeTolerance`. The strict reader deliberately leaves this unqualified. No threshold changed and no retry. The original summary did not qualify native compatibility. A separate manifest-bound check verified 116 assemblies, only KMC active, inventory SHA-256 `a92744d160633c351dce0abbc28705b9a8bace464670413961ec88b79e6e7da0`. A supplemental print first assumed a TB-only preview field. Printing the measured RT release instead confirmed the same one failure.
* The sampled end cause was still unrecorded at release. The fixture stops after the first rider attack. There is no proof here of a physical hover, free-running follow-through, natural threat crossing, screen presentation, requested movement charge on a rejected path, or drop behavior in the reporter's other mods.

**Reproducibility and restoration.** `scripts/Package.ps1 -ArtifactQualifier ordinary-control-694a05cd` took 57 s, ZIP SHA-256 `9b0e935fe998d935d50e47946b9d4a43bf9b446bff5c2ade9eaba32c18dd27ff`. The repository's `Invoke-KingmakerRuntimeScenario.ps1` ran `cavalier-plan` with each listed ID, that package, `-BaseGameOnly`, `-PersistenceSourceRunId cav08-minimal-horse-02` and the exact source digest below. The manifest plan hashes appear under Builds and gates. Each matched development-scoped WhatIf consumed about 21 s before its controlled launch. Metered launch times were 148 s and 136 s excluding protected restoration. Display 1920 x 1080, logical 1280 x 720, on the console. The first diagnostic run used a different display. No pixel-matched or physical click comparison.

Both transactions restored at 19:04:03 and 19:07:44 UTC. Independently verified game exit, exact current Mods, profile, display, preferences, baseline, working fixture, protected save inventory and closed transactions. All seven neighboring locks and journal clear at handoff. Released to Cavalier at 19:09 UTC. No permanent deployment, save writes or merge. Preserve all prior failed records. The original ledger had 102 settled entries, 188.88 of 210 minutes used, 21.12 left. No outstanding Crowded reservation. The private 133-row worksheet and immutable receipts stay outside Git.

### What the player evidence supports

The excerpts describe one timeline on Kingmaker 2.1.7b, UMM 0.33.0.0 and KMC 0.2.22. The supplied comparison reports six extra rows in the longer file. We received excerpts and the comparison, not the original logs or a save. PF2 was absent. The earlier encounter's cancellation precedes a successful manual save. In the later encounter a rider melee click was accepted and one child sequence started successfully without repathing. Animation is not a movement measurement. There is no recorded Charge request, distance, hit, opportunity flag or second press.

The suppressed refusal shows Standard/Move cooldowns of 6/0 for the rider and 0/2.056137 for the mount. Completion and feedback code suggest an undispatched intent. Neither target identity nor a second input is established. A ready Standard alone does not give the Horse a legal follow-up. Existing stock-intent regressions distinguish continuation, a new spent request, replacement, target switch, automatic proposals, explicit mount selection and out-of-reach follow-through. No change to feedback or reaction entitlement. The KingdomEnter failure matches the pre-0.2.23 failure addressed by #115. ExplorationRepairTests retains failure and restoration controls. No new evidence reopens it.

Installed contract inspection found the matching Call of the Wild 1.14.4c-2.1 transpilations of opportunity threat-hand selection and KingmakerBugfixes 1.3.3 patches to path visualization and surprise timing at combat start. The older installed Gunslinger was 0.0.140 against the reporter's 0.0.201. These are candidate differences, with no evidence of a causal conflict or a matching runtime Harmony order.

**Controlled reproduction of the refusal.** The same 24 additional controller cases pass on the exact 0.2.22 tag and this draft, including both initiative orders. In the offline command facade use a sword of 0.6096 m, a stationary target 1.80 m away, a 0.10 m test bite outside reach or a 0.6096 m bite in reach, and a previously used 2.056137 seconds of mount Move. The fixture mirrors the native Standard debit as 6 seconds on delivery. These inputs were chosen to test the reported state. They do not recover the player's weapon, geometry or press history.

With the shorter bite a single accepted rider click and an immediate same-target repeat each produced just one intent, one rider strike and no refusal. A deliberate post-terminal request for **either** the same victim **or** a different victim also 1.80 m away produced a second intent, no second strike, no warning, and the identical rider 6/0, mount 0/2.056137 refusal. A new enemy at 1.45 m instead allowed the unspent horse's one attack. Explicit horse selection was checked independently. The command path can explain the recorded state but cannot identify an extra physical press, target or automatic input. These tests start at assigned dispatch with native input accepted. No live cooldowns changed.

**Explicit Horse follow-up.** A stricter probe assumed that every order would be terminal after 20 simulated frames. Two cases failed on each version. An explicit out-of-reach Horse request had started its own approach. Extending the diagnostic on the draft to 100 frames showed a carrier with no progress and a bounded approach timeout. This artificial short-bite case is unresolved, and is separate from the rider's exhausted-action refusal. The permanent test checks that the pending approach is interruptible, that Stop releases it and that it never grants an extra strike. The original 20-frame failure records remain private. The 24 cases including two additional Stop checks passed 26/26 on both sources. The first 147/0 integrated result preceded these two additional checks. Final integrated result 149/0. No change to the frozen DLL or runtime plan.

### Rejected turn-based clicks on a temporary prediction

**Reproduced and repaired offline.** Kingmaker can reject a path preview for a legal mounted attack. The former override could then lose the order. This affects ordinary melee without PF2. It also affects the legal side route when native refuses the direct approach. It cannot explain a click already recorded as accepted on its own.

In 2.1.7b, `TurnController.IgnoreClick` (06000C2F) selects an attack, obtains its approach point and radius, disposes the temporary commands, then asks `PathVisualizer.IsCurrentPathForPoint` (06007018). The temporary disposal (0600AA27) invokes `InterruptAll(false)` (060026C1), which can clear an interruptible unstarted attack from its slot. The old postfix reread that slot. The earlier 20-control result below used a simulated slot that was still populated.

1. On `7a59e516`, clear the temporary Standard slot in `ClickTick` after selection and before deciding a native path refusal. The isolated crowded harness went from 149/0 to 130 passes and 19 failures. Sixteen failures span both initiative orders, two weapon reaches, contact, the mounted-only band, approach and a spent mount. Two mounted-only checks and one connected side route failed as well. At 1.90 m, with 0.6096 m sword reach and the rider offset from the horse, an ignored click started no request despite a legal stationary strike. An accepted click still worked. The real detached path test also rejects the rider-only radius of 1.6096 m from 2.07 m on an empty path, accepts 2.071 m there, and accepts the rider radius with a suitable last waypoint.
2. `cbb931e7` keeps only the exact plain Standard attack in the active temporary container of this call. A local holds it across cleanup. The native result, turn, dispatch, target, actor, attack plan, sight and movement budget remain authoritative. Only a path refusal can enter the existing paired admission. A new decision clears pending evidence from an earlier decision in the same dispatch. An unrecognized path check leaves the original instructions intact.
3. The matching offline run passed 153/0 including four wrong-selection and ownership controls. After a same-dispatch stale-proof regression the total was 154/0. Both initiative orders now strike once from rest in the mounted-only band without a Move or step debit. The stopped carrier and sight checks remain in force. A harness build with a colliding test variable was corrected before these results.
4. The first Candidate for this change stopped on a Unity internal call in desktop CLR. `694a05cd` changed only the detached test. It keeps the game entry point disconnected, builds the real Harmony12 replacement, and reads back one capture before disposal and the decision after the native path check. The focused section passed 18 checks including a foreign veto, wrong branch and duplicated path call. This demonstrates replacement construction. A live control exercises the repaired override only when the per-click override delta is positive.

Independent review covered the captured selection, method shape, guard and detached reader. The earlier assigned-click diagnostic Candidate `7a59e516` passed 8/8 in 7.31 minutes before this gameplay change. No package or game for that intermediate build.

### First minimal assigned-click run

`cav08-plan-ordinary-tb-01` on `8573cfae` is **FAIL**. The game completed all 27 steps. The outer reader rejected each sword row because the predicted executor and target were missing. An independent inspection also found the serialized move end contained only a reference ID. The standalone isolation summary stopped before binding its inventory, leaving native compatibility unqualified. A separate reader verified the immutable manifest, process and admission against the actual loader inventory and verified just the three stationary trajectories. Its approach check correctly failed on the missing terminal identity. No receipt was rewritten.

* Package `7a519f4137b84c23b5feccfe73338c7a01011b03f68a62b01d58f5dfe938f9e0`. Private package 97 s, matched WhatIf 50 s, guarded attempt about 216 s including orchestration. PID 1596. Kingmaker 2.1.7b, UMM 0.33.0.0, Harmony 2.3.6.0 and only KMC active, no PF2. The independent manifest check bound 116 assemblies and the same DLL MVID. Disposable `cav08-minimal-horse-02` source SHA-256 `4ba19ddc1c85a4f4166a7e3e76e83465aeac048371000b5786dffeafb4ddb62a`. Physical display 1920 x 1200, logical 1536 x 960. No human save. The native input adapter assigns the target.
* Orders 17, 36 and 55 each produced one intended rider Longsword attack without travel, Move or step debit. Rider Standard reached 6. Order 72 showed a move with ID 73 and 1.831 m net displacement, mount Move 0.360385 s, one rider attack. No additional attack or opportunity request in those rows. This is partial evidence only.
* At the mounted-only band the rider was at 2.1323 m against 1.8096 m and the horse at 1.9179 m against 2.2096 m. The path visualizer held two points spanning 1.5691 m. A retained path alone cannot prove a prediction for this target or an owed movement cost.
* Independent restoration check after game exit verified the exact current installation, Mods, profile, protected saves, display and preferences, with no pending transaction, neighboring lock or journal. Restoration recorded at 18:16:40 UTC. The isolated comparison used the original ledger and batch.
* `7a59e516` listens only during the existing prediction for the selected command published by `ICombatUpdateActionPredictions.ActionPrediction`. It records the current approach point, radius, movement predictions and the paired override count change across the existing click. The reader requires the actual rider and matching target, highlight and route. The move end now writes its three fields explicitly through the game's JSON library. No inferred command from hover and no extra simulation.

### Qualifying build for the new comparison

`694a05cd98b0a451aeda7bec97826e4fd76b3a65` passed 11/11 Candidate stages in 13.06 minutes on the original ledger. KMC 0.2.23, Release, 10,483,200 bytes, SHA-256 `037688f0ddd18ae745e24eac7943e806f1b9fbe4abbcd80284c8e6673ee51fde`, MVID `88062806-f6ff-4960-8987-2e30c5540f32`. Same DLL as `cbb931e7`. The build leaves 2,560 bytes below this branch's existing 10 MiB ceiling. Components 1,703, source 159, installed approach 115, lifecycle 116, attack harness 1,485, plan checks 262 including 132 engine checks, harness 287, Kingmaker 844. The reader, paired activation and artifact checks also passed. These are focused checks, with no release qualification.

```powershell
./scripts/Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -BudgetId crowded-attacks-20261221 -Focused Test-MmrTbApproachNativeContract.ps1,Test-MountedAlpha2LifecycleContract.ps1,Test-MountedAlpha2AttackPathHarness.ps1,Test-CrowdedAttackPlans.ps1
```

### Reaction attribution in both directions

**Opposite direction and negative controls.** The same reader and the original hashed requests and results identify three Longsword reactions by the mounted rider against the marked enemy in `cav08-plan-shroud-l15-01` at `dbdcc2aa`. Orders 142, 157 and 172 correspond to rules 144, 159 and 174. In the first, enemy ordinary attack 136 preceded rider reaction 144. Rider order 65, rule 67 occurred before mounting in `cav07-plan-flame-turns-01` at `78b60d39`. Each reaction went from one to zero. The reader correctly rejected three ordinary Gore attacks on the horse in `cav08-plan-paw-reaction-01`. These are separate feature encounters including explicit reaction requests. They do not prove a natural threat exit. The original private archive checker stopped on an optional actor field. Restricting that read to mount and dismount steps preserved all identity and verdict checks.

The compiled step policy passed all 256 flag combinations at seven distances (1,792 checks), including a spent ordinary move, other victim, overshoot and invalid distances. The legacy summary can display the boundary actor's step flag and metres while the actual decision uses the movement input and partner context. Read both directly in a future crossing experiment. No reaction entitlement changed.

### Earlier reproduction and results

| Case | Reviewed input and earlier result | Revised result |
| --- | --- | --- |
| Ordinary assigned input | PF2 absent. Contact, mounted-only band, just beyond, blocked and spent mount, both initiative orders, weapon ranges 0.6096 and 1.8288 m. | All 20 controls pass on both trees. At rest one request pays the rider without travel or added movement debit, including a mount already at 6 seconds. Beyond contact, 0.45 m and 0.05 seconds of Move. No complete route gives zero requests and no new debit. This is the offline harness. |
| R2-1 | Horse (1.50, 0), rider X offset +0.17, minimum 1.9144, radius 3.2288 m. Refuse rear paths with X above 1.50 and absolute Z below 0.35. Goals 2.10, 2.40, 2.70 exhausted the attempts on one ray. | With no progress the second goal is (2.339, 0.627). The late obstruction also reaches the side. Sealed alternatives fail cleanly. A narrower corridor that rejects (2.097, 1.211) still admits (2.656, 1.534). Both ready and cooling. The bound turn-based route remains authoritative. |
| R2-2 | Same pose with rider Y 0.80. Block only point X above 3. Effective distance 2.97410 m passed, sight failed, the original goal was the origin and the first tick reduced separation to 1.25 m. | Recheck direct sight only as needed to distinguish a verified shift. First goal X 1.90, admissible arrival edge 1.80, first tick 1.75. One eligible paid strike. Actual obstruction and unrelated steering retain their native decision. |
| R2-3 | The prior reader rejected a successful stopped move 15 with either slot 15 or 0 and accepted a 4 m strike outside a 3.2288 m radius. | Actual delegated stop status, identity, settled pose, pair radius and attack-frame positions now bind release. Both terminal handoffs accepted. Impossible release, slot theft, early loss and later travel fail. Real serialized stop observation is exercised. |
| R2-4 | A 0.70 m rise blocked all arena setup. The supplied arithmetic gives a possible 3.59680 m shift for 0.40 m of rise. | Ordinary controls have their own arena. Optional reach cases rank terrain. The actual settled rider, active non-exempt rule, in-range and visible real target, shifted point and first OutsideNativeDistance decide qualification. An admitted control cannot pass mandatory retreat. |

The independent attribution reader is separate from the ordinary reader. The latter still refuses extra attacks. On archived build `dbdcc2aa` a different encounter had an enemy attacking the rider with Gore, accepted event 259, command 172, attack 174, roll 175 and one reaction spent (1 to 0). The rider's ordinary Longsword order 171 struck a different enemy. This proves the reader distinguishes actors on real events. It cannot establish the original provocation, presentation or a crossing in the player's encounter. The reader also accepted a synthetic miss alongside rider and horse swings and rejected 19 mutations.

See the [reviewed physical and reaction design](CROWDED-INPUT-EXPERIMENT.md). Physical input is unobserved. The assigned control explicitly supplies the pointer target. The native comparison still needs matched camera angles, true mixed crowds, foot, step, threat crossing and veto controls, and an independent reset at the projected side pose with matched eye, heading and budget.

### Builds and gates

* Baseline `abab2e71`, code `0125b6ce`, split experiments `66cc0dad`, narrow corridor and observation `6690bf43`, reader and source assertions `8573cfae`. The focused movement comparison went from 108 passes and 10 failures to 120 passes and zero failures. The narrow corridor went from 121/2 to 123/0. The supplied check_evidence.py geometry passed without original files.
* The first Candidate stopped on missing diagnostic stub fields (99 s). The next ran the complete attack harness (1,454/0), PF2 compatibility (129/0) and focused plans, then stopped on stale literal source checks (285/2, 918 s total). Both pinned checks now assert the captured point, native distance and native sight sequence. Both passed individually. Independent review checked those pins, the production changes, narrow fallback and the strict disposable profile. The secondary reader now binds the weapon and roll back to the same attack.
* Fresh Candidate at `8573cfae0d0c304a3504fe1eef98be85c9a6230b`, 8/8 in 5.84 minutes with `scripts/Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -BudgetId crowded-attacks-20261221 -Focused Test-CrowdedAttackPlans.ps1`. Components 1,703, source 159, harness 287, Kingmaker contracts 844. Release DLL 0.2.23, 10,480,128 bytes, SHA-256 `175abf6dc394d859438fb6fc3cb9b5f0ba2fede532f983950f9b751fd0c48830`, MVID `b3a07a1f-fe7e-49d6-b056-55d2e458a70f`. Identical DLL to the previous focused run. Only scripts changed between those revisions.
* The minimal loader exception is confined to four ordinary comparison IDs and the verified disposable Horse producer. The original mixed-profile failures and the exhausted equivalent attempts remain closed. No fresh ledger. Owner allowance 210 cumulative minutes. Guarded game evidence is reported separately from these offline checks.

| Plan | SHA-256 |
| --- | --- |
| ordinary-tb | `bf9ef5a560ee0aedc057ef3227f5973df671dae45555f6465390e189e8bd4d82` |
| ordinary-rt | `d413a365a3669836e39d9185f70fae4a2d4ff5386d8dcdb37de46dfbf5440679` |
| reach-tb | `b86a56bac7359fbd5c1370c99fe6aa4090bbb7214b981b65ee5008b91c39dfc7` |
| reach-rt | `e0eb9fb9ce4e8a327ff2f9f63b7bc0651441070f0b2febaaa74b65be2b288437` |

## Independent review corrections · 21 December 2026

**Offline checkpoint after [23699beb](https://github.com/howardreith/KingmakerMountedCombat/commit/23699beb85d8ce8e38ea02427eaa4765ac571411).** The original investigation below describes that revision and its frozen runs. Their verdicts stand. No game, package, new batch, allowance change or new reservation was used for these corrections. The reported crowded click remains unresolved.

### Retreat search and ownership

A confirmed minimum-range rejection now checks outward from the mount in 0.10 m increments, bounded by the current reach and 32 increments. The first candidate must clear the existing minimum-travel threshold. Each candidate and the point one arrival radius short must pass the rider's projected weapon and sight tests with the travel heading. The existing three rings remain available for side openings. A proposed retreat whose straight first leg heads inward is excluded. Native pathing chooses the actual route. This bounded geometric search cannot prove that an obstacle-free path exists or guarantee that a detour starts outward.

A live contact move can become obsolete when only the rider changes pose. The waiting coordinator reissues through its existing ownership policy. The running command uses the bounded repath and termination checks. A bound turn-based route keeps its own revalidation. A trapped started order ends with `ApproachFailed`, without a move or standard spend.

The attack harness gave **52 passes and 16 failures** on the reviewed logic, then **68 passes and no failures** with the identical scenarios after repair. Adding checks for admission at the arrival edge, readiness before the act and the trapped terminal cause gave **83 passes and no failures**. The first two test drafts omitted the facade's animation act or armed it after delivery. The retained comparison supplies the act only after a native attack start, with one eligible rider swing. Each case ran ready and cooling down.

| Case | Reviewed logic | Corrected behavior in the harness |
| --- | --- | --- |
| Narrow sight lane | Goal x = −2.422 m. Separation fell from 1.50 to 1.25 m. | Goal x = 2.10 m. First step to 1.75 m. |
| Short visible retreat | No destination or attack. | Same outward goal and first step. |
| Pose change during contact approach | Continued to enemy centre without reconsidering the stationary target. | Released the old move and selected 2.10 m. |
| Side, clear and trapped controls | Side and clear routes admitted. Trapped order stopped. | Each available route led to one paid rider swing. Trapped order remained stationary and unspent. |

### Native evidence contract for a future experiment

* The crowded arena now searches for a natural rise under the disposable target and a clear rear segment. The rise is a fixture filter only. No vertical coordinate is forced and no modeled height cutoff changes gameplay. With the old assumed minimum and radius, maximizing the shifted mechanics distance across horizontal spacings at the measured heights gives about 2.9514, 2.9527 and 3.0498 m. Each is below 3.4288 m. Changing spacing alone at those heights would be inconclusive.
* The plan records the pose and independent visibility immediately before dispatch. The actual attack records its first exact weapon gate, effective point, unshifted target, weapon and native radii, rider body and eye, mount, resolved minimum and adapter outcome. The outcome distinguishes disabled, exempt, unknown or unreadable inputs. A first admission at rest can establish a stationary control only. It leaves the mandatory retreat **UNQUALIFIED**. A qualifying attempt needs the active non-exempt shift, the direct target in range, and an observed initial `OutsideNativeDistance`. The reader checks the measured point using the 3D PF2 shift and the installed game's mechanics distance.
* The trace retains order, carrier, actual Move slot, first gate, first movement and release transitions beyond the first 96 samples. An overflow at 128 samples fails. The reader requires the assigned target and exact paying order through release. It checks both the first goal and first significant displacement for an outward component, rejects early inward travel, foreign movement, travel after the carrier stops, moving targets and extra attacks or reaction requests. A lateral opening needs its own control.
* The existing plan files and manifest have not been reassigned to new runs. These diagnostics change the DLL and the evidence contract. Earlier samples lack the required pre-dispatch and first-gate observations. No old verdict is promoted. Before any future native run, review the changed experiment, obtain sufficient budget and authorization, reserve the shared surfaces and repeat guarded preflight.

### Validation of `d26e8afa6e53288e13afd0cecef0c2fc01db81d2`

The same `crowded-attacks-20261221` ledger now records 125.93 of 135 minutes spent, 9.07 left, and 52 entries with none active or unsettled. This is below the native admission reserve. Neither the failure limit nor the rejected batch proposal was revisited. All new work was offline. The Cavalier job retained its reservation.

* The [regression harness](../tests/Chunk7Diagnostics/AttackPathHarnessTemplate.cs) uses the existing runner. The private `review118-original/only.log`, `review118-search/only.log` and `review118-observed/only.log` hold the 52/16, 68/0 and 83/0 results. The harness still substitutes the minimum, so the separate installed adapter test matters.
* After inspecting `-Plan`, ran `scripts/Test-Tiers.ps1 -Tier Fast -BudgetId crowded-attacks-20261221 -Focused Test-ProperFlankingCoverCompatibility.ps1,Test-MountedAlpha2AttackPathHarness.ps1,Test-CrowdedAttackPlans.ps1`. The first run stopped on missing worktree-local compiler paths. After restoring those ignored paths, source validation caught a separate re-path call without the shared termination checks. The correction shares the guarded call. No validator was relaxed. Both failure logs remain in the private analysis cache.
* `review118-fast3.log` records 6/6 in 4.09 min. Release build 32.5 s, components 1,703/0 in 3.5 s, source 159/0 in 18.3 s, PF2 compatibility 127/0 in 7.7 s, attack harness 1,399 counted and 1,414 printed with zero failures in 150.2 s, crowded plans in 32.6 s including 230/0 contracts and 132/0 engine probe. [Trajectory tests](../scripts/Test-CrowdedTrajectory.ps1) include the 1.60 → 1.50 → 1.61 m counterexample, a smaller inward step, a lateral step with inward component, inconsistent height and point claims, long traces, missing transitions, lost ownership and foreign orders. These synthetic reader tests do not exercise the live sampler.
* The [installed compatibility test](../scripts/Test-ProperFlankingCoverCompatibility.ps1) now builds a detached reach weapon and synthetic actors. Early fixture attempts exposed PowerShell field resolution, a missing UMM settings root and Unity's detached asset null check. With the real PF2 postfix registered in the test process, the product resolved 0 m disabled and 1.9144 m enabled for two 0.5 m bodies and a Medium rider. The fixture uses a temporary UMM path, restores it and removes the test files. No installed settings change. After another plan check, the same Fast command with `-SkipBuild -Focused Test-ProperFlankingCoverCompatibility.ps1` passed 4/4 in 0.52 min (`review118-pf-final.log`). Reuse 1.1 s, components 3.6 s, source 18.4 s and PF2 129/0 in 7.6 s.
* Release DLL SHA-256 `bfe6f9a6d7eea2ff9ab11ec0c175f7eaa2a31ba592aff48a5d0c6515219d3152`, MVID `179e4ac3-593e-4492-ba05-be6f6e1f27ca`. A separate read-only reviewer identified missing trajectory and gate checks. The corrected reader verifies the first order identity, actual slot, displacement through release, effective point and admission geometry. The reviewer found no remaining critical defect and separately checked fixture isolation. The previous Candidate and native results do not qualify this DLL.

### Remaining gameplay evidence

Prove the initial reach rejection and actual first leg in a matched before/after game comparison. Independently reset a legal projected side opening and compare the same settled pose, heading, eye and action eligibility. Verify the real pointer at two camera angles against the assigned-target control, including measured mounted-only range and exhausted mount movement. Test a legal step and an uncovered ready enemy's threat exit with attributed request, veto, rule and reaction count. The original evidence, failed experiments and limits follow.

## Original investigation at 23699beb

**Draft [PR #118](https://github.com/howardreith/KingmakerMountedCombat/pull/118).** The attack harness reproduced three reach failures and passed after correction. In the game, the original and repaired builds both attacked from rest in the crowded sword control. Neither retreated in the near longspear control. The final reader rejected both runs. Real-time evidence covers the original logic only. The player's exact failure and the effect of the repair in game are unresolved.

Working branch `codex/kmc-crowded-attacks` from `6bf83cbc3e464e26f9d213eab76ec578c01579a9` (main, 0.2.23). This is an investigation of a 0.2.22 report with unknown weapon, profile, turn mode and attacker. An assigned target cannot establish which object a physical click hit. The report does not establish that a reaction fired or identify its source.

## What changed

* The live attack point can be a steering instruction. With Proper Flanking 2 (PF2) and its minimum enabled, the point shifts away from a target inside minimum reach. The old route walker took the future rider body and eye but the **current** steering point. This rejected valid openings and could accept invalid ones. The final strike still has its own native gate.
* On this one verified configuration the planner now computes the point for the projected pose, directed offset and adjusted native radius. PF2's minimum uses 3D distance. The command then evaluates mechanics distance and sight against that point with the original blocker identity. No live actor is moved to test a pose.
* Even if the route was accepted, the engine's start predicate could leave the order idle. The unstarted coordinator uses a radius of 1,000,000 m without a sight requirement. PF2's steering point could lie outside even that radius. Only the coordinator in that exact state unwraps the recognized offset. The pre-start strike check, started order and release use weapon range and native sight. No native preparation, additional strike, resource adjustment or action refund was added.
* Without a bound turn-based route the mount used to aim for contact when already too close for a reach weapon. The normal approach and the approach during cooldown now use the existing bounded search for a position from which the rider can attack. Failure to find one does not issue an inward move. A bound turn-based click still needs revalidation, an affordable route and first-tick approval.
* The optional adapter checks the loaded cover binding, the exact PF2 module, an unambiguous registered target-point postfix, the live setting, a melee weapon of greater than minimum base range and the active exemption part. It calls the registered build's own size rule. Unknown or conflicting providers keep their own points. Facts are refreshed per search. No PF2 assembly reference, new patch on the base command, UI redirection, reaction suppression, movement entitlement or save change.

Compared with `v0.2.22`, the projection and click probe were unchanged at the base. Intervening changes included Cavalier charge delivery, ranged behavior and merchant handling. They did not correct these three decisions. The older release was not installed for this comparison.

## Reproduction and controls

The final `CrowdedAttackGeometry` cases use a shifting attack point over stand-ins and the real pair command, admission, route, movement and strike code. Running the same isolated entry point with `Test-MountedAlpha2AttackPathHarness.ps1 -RepositoryRoot` pointed at unchanged main produced **22 passes and 15 failures**. On the repaired code all **37** passed. This removal control compares logic in the harness.

| Observation | Before | After |
| --- | --- | --- |
| D3 side endpoint, horse (1.50, 1.65), projected from (1.50, 0), offset +0.17 m, 1.9144 m minimum | Old point at x=5.16764 caused distance rejection. A fresh attack at the endpoint was admitted. | Projection agrees with independent placement. Blocking sight to the actual target rejects it. |
| D5 converse, projecting back into the minimum | Some too-close endpoints were admitted. | Inside, boundary, outside, modeled larger minimum, exemption, changed minimum, slope and unrelated-point controls agree with the live gate. |
| D3 one complete side path, sight from z ≥ 1.55 | Six lateral queries left a provisional stop. No movement or strike on the connected attempt. Correcting projection alone still left the order unscheduled. | Four queries found a 1.60 m route. Revalidation and first-tick approval preceded movement. One standard spend at release, 0.1778 s of simulated mount movement, no step. Step-only control had no delivery or debit. |
| Real-time approach from just outside body contact, with and without readiness | First goal was the enemy. | First goal is outward. One release after range and readiness. When no goal is legal, the order ends without moving inward. |
| B2 sword, 1.90 m horse distance, 2.07 m rider distance | Four stationary deliveries, crossing both initiative arrangements with native acceptance or a supplied drop. | Same target and one standard action in each case. No mount movement or step. |

The detached test executes installed `PathVisualizer.IsCurrentPathForPoint` (06007018), the last path test in `IgnoreClick` (06000C2F). With no waypoints the supplied position failed at 1.6096 m and passed at a supported 2.071 m executor radius. An endpoint at 1.50 m passed at the smaller radius. Only the Unity diagnostic sink was stubbed for this detached call. The connected harness separately supplies acceptance or rejection. Neither proves a wrong arrow, a wrong camera hit or the full native pointer decision.

## Runtime contracts

Kingmaker 2.1.7b, .NET Framework 4.7, C# 7.3, installed Harmony12. The command scheduler (0600911F) consults proximity (06002784), which reads the virtual target point through 06002781 and 060027A8. PF2's postfix is 0600006C and its size rule is 06000068. Its setting is internal. The compatibility test verifies the installed reflection contract and refusal of a second provider. Source comparison used [PF2 ReachWeapons at c17aca70](https://github.com/Holic75/KingmakerProperFlanking/blob/c17aca70bac75a8eb2c1778b5d7469b8d48935ae/ProperFlanking20/ReachWeapons.cs#L129-L176). No external game or mod binary is in the PR.

| File | SHA-256 |
| --- | --- |
| Assembly-CSharp.dll | `3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb` |
| ProperFlanking20.dll | `b12baf538f0568b51c3b0e26d8d061d0cc3ad61a18b3e63c8b008c439b8a2666` |
| UnityModManager.dll | `63e5baf7b1738e4091b5fd17ccb738ecdb4d1dbf246061dfd55dc52835d52691` |
| 0Harmony12.dll | `aa1cd48317254985d8b700cc74953477d1b40c3022ce9aa4c95ed2b8327e1292` |

The preflight inventory contained 16 foreign mod directories. PF2 1.2.3-2.1 MVID `980f03cb-a29f-4ed1-9903-086f5ab23328` had reach dead zone enabled and soft cover bonuses 4 and 2. Historical loader evidence placed Call of the Wild 1.14.4c-2.1 before KMC 0.2.22 before PF2. That older log is not the identity of the current installation or proof of this run's activation.

## Validation and review

The mission ledger is `crowded-attacks-20261221`. Private logs, frozen builds and worksheet are under the lab's `analysis-cache/crowded-attacks-20261221`, `worktrees` and `artifacts` directories. The initial missing pin failure is retained. `Get-PinnedLoaderReferences.ps1` restored the compiler inputs. The requested `scripts/Test-Tiers.ps1 -Plan -Tier Fast -Focused Test-MmrTbApproachFocused.ps1` plan expanded to a much larger overlapping selection, so the focused Fast tier selected its relevant children once. No Full or release campaign.

* `baseline3.log` on main retained 1,351 printed passes and ten failures in the new checks (189.2 s). Its DLL SHA-256 is `acbca5698f029d8c1cf4f84e3867a62407f19d3ed642b177d158b7e8f52a7ae4`. The first repair still failed two checks. One test paired slightly different floating-point offsets. The corrected comparison preserves the exact represented offset. The other failure was the scheduler stall. `rtbefore` then reproduced two inward goals. `removal1` and `rtafter` hold the final identical-case comparison.
* The independent read-only reviewer first stopped progression on the internal setting lookup, reach freshness, unrelated approach points and slope semantics. Corrections were reviewed again along with scheduler and steering behavior, plan safety, payment and bystander assertions, sibling locks, registry and Cloud preflight. No remaining code or safety blocker was identified. The reviewer did not run the game.
* Only the two declared crowded plans collect these diagnostic samples. They record the assigned target, prediction inputs, carrier, actor and eye positions, order identity, heading, admission state and route. The plan's native rule trace attributes attacks and reactions. At most the first 96 updates and completion are sampled. The plan reader checks the rider's one ordinary swing at level three, order, start, act, payment, weapon, target, measured movement and nearby second hostile on the crowded row. The game receives one admission-aware click per order. This remains an exact-target diagnostic control.

### Focused results on `d36ce5c8`

| Check | Passed | Seconds |
| --- | ---: | ---: |
| Release build | 1 | 52.6 |
| Components | 1703 | 5.8 |
| Validate-Source | 159 | 33.9 |
| ProperFlankingCoverCompatibility | 127 | 12.1 |
| MountedAlpha2AttackPathHarness | 1353 counted, 1368 printed | 247.8 |
| MmrTbApproachNativeContract | 109 | 6.6 |
| MmrAttackOrdersNativeContract | 9 | 0.5 |
| MountedPresentationContracts | 239 | 2.5 |
| MountedRangedProvocationNativeContract | 93 | 3.6 |
| MarkerOwnershipContracts | 18 | 13.4 |

The Fast run used `scripts/Test-Tiers.ps1 -Tier Fast -BudgetId crowded-attacks-20261221 -Focused` with the seven `Test-*.ps1` scripts named by the last seven rows. `repair1.log` records that selection. The isolated comparison uses the same `CrowdedAttackGeometry()` entry and template on both source roots. `removal1/only.log` and `rtafter/only.log` preserve the verdicts.


### Matched native test builds

The first broader plan suite in each worktree finished with 793 passes and five failures (827.3 s baseline, 971 s repair). Two new sample IDs required the trace inventory to change from five to seven. Directly reading the Unity clock in a detached iterator failed. The older synthetic envelope supplied a stale version that blocked its success case and two later refusal tests. Diagnostic code now uses the injected plan clock, which is still Unity's frame counter in the game. Only the temporary offline envelope was updated to use the current product version. A new negative control requires rejection of a stale version. Runtime validators and the historical receipt are unchanged.

The focused rerun used `scripts/Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -BudgetId crowded-attacks-20261221 -Focused Test-CrowdedAttackPlans.ps1` after the corresponding `-Plan`. The narrower check covers paired plan inputs, the manifest and negative cases, the envelope, and the compiled plan engine. It does not repeat the class-feature sample worlds. No full Cavalier suite pass is claimed. The independent reviewer also checked these corrections.

| Gate stage, seconds | Baseline | Repair |
| --- | ---: | ---: |
| Build | 104.1 | 64.4 |
| Components | 12.3 | 5.0 |
| Source | 98.0 | 64.0 |
| Crowded plans (230/0, engine probe 132/0) | 57.5 | 53.6 |
| Harness | 381.1 | 392.7 |
| Paired activation | 1.8 | 2.8 |
| Runtime artifact manifest | 2.0 | 3.7 |
| Kingmaker assembly (844/0) | 7.7 | 17.1 |
| Candidate | 8/8 in 11.13 min | 8/8 in 10.09 min |

* Baseline with diagnostics and original gameplay, `86e056661346ed842ff47f4c45bdd99e692a3240`, DLL `56af38035f6f413ba2135741c34a4a938cbaa0f3ace49796f68ceddb9b44c593`, MVID `5eb476ad-d66f-4efc-89c2-b7b6c5d8e788`. Package `KingmakerMountedCombat-0.2.23-crowded-stock-86e05666-diagnostic.zip`, SHA-256 `a2248a1500d76e2dc85fcaceb509c1a32ad958999ccbc6a6b66b73086bc2d5fa`.
* Repair with the same diagnostics, `cacbeaa11b956fe8d0e759ac70c53b945d375844`, DLL `b444a514ad8f7b3a7360ead81752584bc01b42072a07c4e57cf6d9bf59ceb777`. Its MVID is `c0aaa500-6ab8-4696-9565-cfbab2775f23`.

### Native qualification and setup

Every attempt used the shared reservation, Steam and Cloud checks and the repository's `scripts/runtime/Invoke-KingmakerRuntimeScenario.ps1` with `-Scenario cavalier-plan`, explicit run ID, package, display plan and isolated source `cav02-foundation-horse-01` (SHA-256 `eb4e83428de0823f0651944251b9f606344b12bf1c233134c98a59c7e92654ba`). No mod update, direct game launch or modification of a player save. Fresh checks included sibling locks and journal, the Gunslinger lease, game absence and the session display. Each transaction required its own matching `-WhatIf -DevelopmentScopedAudit` pass. This compares runtime state, live Mods and save metadata. Historical archive checks cover run-owned paths and new top-level entries only.

All run IDs below have prefix `cav08-plan-crowded-`. Times are UTC on 21 December 2026.

* **tb-01** Full WhatIf failed as two budget records changed during the historical audit (12:14:25–12:35:12). After a quiet handoff and scoped WhatIf, the live request refused the review branch name before launch. Transaction restored at 12:56:49. Frozen `codex/mounted-combat-crowded-baseline` and `codex/mounted-combat-crowded-attacks` names satisfy the existing launch policy. No branch check changed.
* **tb-02** Baseline `86e05666` with the first plan delivered one paid sword attack at rest. The fixture then timed out after 40 seconds waiting for a ready rider on its second mount (14/49, game and reader FAIL, PID 7156, restored 13:03:25). Private native ZIP hashes for that pair were `b8522b1352614237f339a273c9ddd2d0d0ee9bee6c772f319e832fd0ef612b56` and `92898375a950c94ec671ca0ec9cf2285d686aacb9e16a5031b74c879636c2618`.
* The revised fixture keeps one mounted pair in the arena. Each encounter uses new disposable hostiles. The sword movement control runs last. The cases share an arena and are not independent cold resets. The reader retains the retreat assertion. The reviewed plan change passed `scripts/Test-Tiers.ps1 -Tier Fast -SkipBuild -Focused Test-CrowdedAttackPlans.ps1` with existing Candidate bytes (4/4, 0.93 min, 230 plan and 132 probe checks). No production or tracing bytes changed.
* **rt-01** Scoped WhatIf passed in the remote session. The primary display became unavailable during live preflight as the session switched to console. No transaction, evidence directory or game process was created. Used fresh IDs and matching dry runs after the console was stable. No session was manipulated.

| Frozen private test package (0.2.23) | Commit | ZIP SHA-256 |
| --- | --- | --- |
| `KingmakerMountedCombat-0.2.23-crowded-native-stock-ed945ec0-diagnostic.zip` | `ed945ec03a2abb4a0f3be3b048bedd46f700cf27` | `4e2b065e1bb719609e94ca19a1163efbd9624ba529a6615d0557340a5dedb43a` |
| `KingmakerMountedCombat-0.2.23-crowded-native-repair-20d4d8dd-diagnostic.zip` | `20d4d8ddb5ea6669582b473609eeb2cd7bf4d621` | `5c63856ba288e59f375d1e1fc9015bcfa4ca1297413de8789fc7160db53bc071` |

The final plans, hashed as UTF-8 with LF line endings, are [turn-based](../scripts/runtime/cavalier-plans/crowded-tb.json) (`9ade6bb89283351577ea570f38710cec17efe038762612a8693122a6e16a5630`) and [real-time](../scripts/runtime/cavalier-plans/crowded-rt.json) (`5e648a4ce171f347800a71221037764931d53d519a8c619070b89fad6a721214`). Each ZIP's DLL matched its Candidate DLL above. The [case reader](../scripts/runtime/Assert-CrowdedAttacks.ps1) runs in addition to the plan validator.

### Observations in Kingmaker

Kingmaker 2.1.7b loaded UMM 0.33.0.0 and Harmony12 1.2.0.1. In-process inventory showed active Call of the Wild, KMC and PF2 in that order. Staged PF2 settings retained the reach dead zone. The level-three Medium Order of the Sword rider used a Large Horse against a Medium enemy. Measured radii for rider, horse and enemy were 0.50, 0.90 and 0.70 m. The encounter locations differed slightly across loads. These comparisons match relative lanes, weapons and orders. They do not hold exact world coordinates or camera pose fixed.

| Run | Source | PID | Steps | Events | Reader | Restored |
| --- | --- | ---: | ---: | ---: | --- | --- |
| tb-03 | Baseline | 58820 | 34/34 | 198 | FAIL D2 | 13:13:20 |
| tb-04 | Repair | 11056 | 34/34 | 181 | FAIL D2 | 13:17:04 |
| rt-02 | Baseline | 62384 | 29/29 | 148 | FAIL D2 | 13:27:03 |
| rt-03 | Repair | — | — | — | Not run | No transaction |

The three completed plans each returned in-game PASS. Each overall result remains **FAIL** under the unchanged physical retreat assertion. The narrower controls below describe what was observed before that verdict. A delivered attack can miss.

| Plan step | TB baseline roll | TB repair roll | RT baseline roll |
| --- | --- | --- | --- |
| Open sword | Hit | Hit | Hit |
| Crowded sword | Miss | Hit | Hit |
| Legal longspear | Hit | ArmorAC | Hit |
| Near longspear | Hit | Miss | Hit |
| Distant sword | ArmorAC | Miss | ArmorAC |

**Turn-based.** Both game scripts finished. In each, the only failed reader case was D2 near. The horse and target stayed put on the open and crowded sword at 1.65 m, legal longspear at 2.55 m and near longspear at 1.60 m. The assigned victim was stationary and the second hostile in A2 was within three metres at impact. On C1, from 4.00 m, the horse displaced 1.8206 m and 1.8180 m respectively, ending 2.1868 m and 2.1831 m from the intended victim. Its movement cooldown changed from zero to 0.358 s in each run. Displacement is not priced path length. The step toggle differed on this row. A toggle alone does not prove step consumption.

Each of the five orders per build produced one ordinary rider attack against its intended victim with a 6/0/0 rider cooldown record. Baseline order IDs in plan order were 14, 35, 52, 71 and 90. The candidate recorded 14, 35, 54, 71 and 88. None of those strikes was an attack of opportunity. The diagnostic prediction radii were 1.8096 and 3.0288 m against paired radii of 2.2096 and 3.4288 m. At 1.65 m the close sword control was already within both. These observations cannot establish a displayed arrow, predicted price or real click handling.

Both turn-based runs recorded rider and mount turn starts. Rider/horse initiative results in plan order were 16/20, 7/15, 9/22, 8/6, 1/9 on the baseline and 16/6, 4/6, 15/16, 16/21, 3/6 on the repair. Each build therefore saw both roll orders, but they were not controlled repeats of every case. D2 near changed from rider-higher to mount-higher. In-process assembly hashes matched the expected KMC DLL and the same qualified PF2 module in all three completed plans.

**Why D2 remains red.** The expected retreat was absent. The rider was 1.1265 m away horizontally, and 1.1266 / 1.1257 m above the target. That gives 3D separations of 1.5932 / 1.5925 m. Assuming the non-exempt PF2 rule and a 0.9144 m size component, the modeled minimum here is 2.1144 m. The predicted shifted distance is about 4.00 m in 3D. Kingmaker's mechanics distance uses horizontal distance and a reduced vertical contribution, yielding about 2.8297 / 2.8314 m for the shifted point. Both are **inside** the recorded 3.4288 m radius. The final gate was admitted. The run did not capture the effective PF2 point or live exemption, so this calculation explains how a stationary strike could be legal without establishing that the patched branch ran. The level arithmetic in the kit does not transfer directly to this saddle pose. No retreat threshold or reader verdict was changed.

**Real time.** On the baseline the same five assigned, unpaused orders (14, 35, 54, 73, 92) each produced a single ordinary swing. The two sword controls from rest took 26 frames from click to rule. Both spear orders were stationary. For the near pose the same conditional calculation gives 2.9506 m of mechanics distance with 1.0606 m of vertical separation. The 4 m sword control moved 1.8659 m and finished 2.1356 m away. No attack was flagged as an opportunity attack in any completed plan. Each observed order started the next frame. The only delegated moves sampled were on the three direct sword approaches, one each, with no outward reversal over 1 mm between samples.

The repair passed its RT dry run. The native batch counted the rt-01 display failure and rt-02 D2 failure against the same scenario, so it refused rt-03 at admission. Automated approval review declined a separate batch for the candidate because that would risk bypassing the failure limit. No guard change was made. There is no live real-time repair verdict.

**Mod context.** The 17 active entries in the TB baseline loader, with versions from the staged manifests in order, were BagOfTricks 1.16.4, BetterVendors 2.0.8, CallOfTheWild 1.14.4c-2.1, CheatMenu 1.2.3, CraftMagicItems 2.1.0, EddicKingmakerRespec 1.0, KingmakerBuffPlanner 0.1.1-rc3, KingmakerBugfixes 1.3.3, KingmakerDiceRoller 0.1.6, KingmakerGunslinger 0.0.140, KingmakerLastAzlantiPreserver 0.1.1, KingmakerMountedCombat 0.2.23, ProperFlanking2 1.2.3-2.1, RacesUnleashed 1.0.11, SkipIntro 1.3.1, TweakOrTreat 1.1.0 and ZFavoredClass 1.3.1. Loader order alone does not prove execution order of every Harmony patch or that a particular command took the optional branch.

### Restoration and cost

Run-specific records stay private. In the lab, see `runtime-state/run-transactions/<run>.json` and `runtime-evidence/<run>/` for `runtime-request.json`, `orchestration.json`, `runtime-loader-inventory.json`, `runtime-game-result.json`, `runtime-result.json`, `cavalier-display-start.json` and `cavalier-profile-settled.json` where launched. Quarantined staged writes remain with each transaction. Logs, profiles, game files, the seed and saves are excluded from Git.

For each launched run the independent settlement check compared actual Mods content, protected save metadata, player preferences and physical/logical display against the pre-launch snapshot. It required matching transaction identity, verified profile restoration, baseline immutability, working-copy restoration, the save write allowlist, clean game exit and no outstanding transaction. Turn-based display was 1920×1200 (1536×960 logical, remote). The real-time baseline used 1920×1080 (1280×720 logical, console). All receipts matched the original Mods digest `d3ba94b1426495638984aef7f1cb09b523088af5cc6abb336206b5a23d00befb`, save inventory `6a8a8ad183999ba1a62a3a6494026ad6c4a72654524ab8f390b918240aaeda29` and preferences `819224c99986016f06aeebb837c3f1ef5b3af4bc3124c7f73de7119e0adefe05`.

The recorded allowance was raised from 90 to 135 minutes with owner authorization. The mission used 119.47 minutes, with 36 entries, no active, interrupted or unreconciled entry and 15.53 minutes left. Remaining time does not override the batch limit. Final game, lease, journal and sibling lock checks were clear at 13:30 UTC. The reservation was released to Cavalier. No release or permanent installation.

### Scope of the evidence

The private `Regression-Worksheet-final.csv` covers the 26 kit comparisons, with eleven additional rows distinguishing the native observations by mode. The assigned-target path sets `PointerOn` itself.

| Cases | What remains open |
| --- | --- |
| A1–A3 | Hover, camera rotation, occlusion by allies and enemies, actual hit testing, native drop, late changes and preservation of prior orders. No real pointer was used. AI and auto-cast state were not independently audited. |
| B1–B4 | B1 is a close sword control. The narrow reach band and initiative permutations have model coverage. Still need the band in game, exhausted movement, spent standard and a live preview and cost comparison. |
| C1–C5 | Direct approach sampled. Need real side opening, sight obstruction, all exits blocked, independent path and price proof and prior-order controls. |
| D1–D5 | Only the staged PF2-on mounted comparison ran. Need foot, clean and disabled-rule comparisons, size or exemption changes, mandatory retreat, legal step and an independently reset attack at the exact projected endpoint. |
| E1–E2 | Need paused input, an obstructed real-time situation, cooldown transitions, cancellation, replacement and a moving target. |
| F1–F4 | Observed ordinary attacks only in the cited rider orders. No positive threatened exit or legal step control, available reaction, veto, or covered versus uncovered comparison. No reaction code change. |
| G1–G3 | Need matched live foot and party controls, another mount, controlled repeats under both initiative orders, full routine, kill handoff and interruption. Harness coverage does not close these rows. |

The isolated plan disallows the base-game-only option. The older Working fixture lacked `runtime-state/fixture-qualification.json`. No approved physical hover/camera plan or matched clean profile was available. No installed mod or setting was disabled for a control.

**Next experiment.** Record the already evaluated steering point, effective minimum, active exemption and native distance on a demonstrably level or lower-offset pose. Require an actual initial distance rejection before classifying D2 as a retreat. Then compare the projected side opening and an independently placed eligible attack from the identical heading and eye position, with route cost and ordinary movement funds verified. Repeat the original and repaired command with the same inputs. The physical selection hypothesis needs a separate physical hover and click control. Until then the three code differences are verified in the harness only. Leave the PR in draft.
