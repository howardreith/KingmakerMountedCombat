# Crowded mounted attacks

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
