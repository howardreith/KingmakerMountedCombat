# Ranged rider: nearby mount follow-through

Owner mission, 2026-12-09: when a mounted ranged attacker attacks a target that is within the Horse's melee reach, the
Horse attacks that target as well, in real-time and turn-based combat, with its own actions; it never approaches to do so.
Draft PR #82, branch `codex/ranged-rider-mount-follow-through`, from main `dcee5748` (after release 0.2.17).

Status (2026-12-09, later): the owner accepted the change; PR #82 merged as `15e3e69d` and it is released in 0.2.18
(release commit `a481a837`, [notes](RELEASE-NOTES-0.2.18.md)). The earlier status follows.

Status (2026-12-09): reviewed candidate `fd1f7c5b`, ready for the owner's review and playtest. Windows Candidate gate PASS. Independent review: Codex ACCEPT in round 3 (at `889e48d5`; `fd1f7c5b` differs by one comment line and records). Guarded startup smoke of the candidate package PASS, installation restored. Native gameplay NOT RUN (no fixture on this machine). No merge, release, version change or installation.

## Cause and scope

Verified in the source and on Windows (below). Real-time stock dispatch already lets a ready mount attack a ranged
rider's target from melee reach (`UnifiedMountedStockAttackPolicy.DecideNext`: a ranged order's mount is ready only when
`mountAlreadyInMeleeRange`; `MountJoinsIntent` is true outside turn-based combat). Paired turn-based dispatch excluded ranged
orders on purpose: `MountJoinsIntent` required a melee order (PR-1 review R1-F4). Two related paths were melee-only too:
the partner attack cursor (`PartnerAttackCursor`) and the rider attempt that ends for the rider's own capability with nothing
delivered (`MountedRetainedOrderLedger.DecideTerminal`, `RiderEndedForHorse`). The owner's request changes that product
decision; the historical review remains an accurate record of its original scope.

The new behavior applies to an ordinary explicit rider weapon-attack order during paired activation. Once the rider's
routine ends, the mount takes its own eligible attack against the same target from where it stands. A rider whose own
action is unavailable does not make an otherwise eligible mount unavailable.

## Implementation (`8eda5c73` by Pro, then the corrections `34279783`, `ecd75400` and `db3c7f8d`)

- The dispatch policy accepts melee and ranged rider orders. It still requires the mount's own action admission, an
  addressable paired activation and the planned natural strike's own range and sight admission
  (`FollowThroughStrikeAdmissibleNow`). That admission is the paired follow-through's one range authority, for the
  dispatch and the cursor alike; the approximate primary-range reading (`IsMountAlreadyInPrimaryRange`) remains the rule
  for a ranged order in real time and under the legacy unified turn. An explicit mount order is unaffected and keeps
  its own approach.
- The mount's follow-through has no approach authority (`MountedDispatchPlanner.Plan`: `AllowApproach` is false). If the
  target is outside reach, or leaves reach before native start, nothing chases it.
- The partner attack cursor uses the same actor eligibility for either rider weapon kind. It keeps native's pointer
  when no click of the rider could reach the mod as an attack order: a rider under `CanNotAttack`, or one whose command
  container is not empty.
- An evidenced rider-only capability failure before any delivery leaves the order for the mount's one independent
  recheck where the mount can follow (paired activation or the legacy unified turn); with separate turns the refusal is
  answered at the rider's terminal. The ended rider attempt is not redispatched after its capability recovers. Existing
  refusal settlement and cancellation rules apply.
- The accepted order keeps its melee/ranged identity. A ranged order still gets no fallen-target handoff
  (`MountedOrderHandoffPolicy.MayCarry`). Automatic turn-based orders, separate turns, superseded orders and ended or
  ineligible mounts keep their exclusions.

The native engine still owns each actor's Standard, movement, attacks, initiative and reactions. The change adds no
resource grant, cooldown edit, preparation call, native hook, dependency, save-schema change or version change.
Real-time dispatch, the fallen-target handoff, the dropped-click override (melee only) and unmounted units are untouched.

## Validation

### Windows, installed game assemblies (2026-12-09, DATA)

All runs use the repository's own scripts with the installed Kingmaker 2.1.7b `Newtonsoft.Json`/Unity assemblies and the
pinned UMM 0.31.1 / Harmony12 compile references. Logs are in the lab under
`analysis-cache/mounted-alpha2-melee-pose-20261124/decomposition/ranged-follow-through/`; names and SHA-256 are in
[the Windows record](evidence/ranged-mount-follow-through/windows-validation.json).

| Check | Source | Result |
| --- | --- | --- |
| Attack-path harness, baseline plus only the 22 original new cases (the reproduction) | main `dcee5748` | 1,076 passed, 10 failed: the 1,064 existing checks pass; 12 of the new pass and 10 fail |
| Attack-path harness | `8eda5c73` (the repair) | 1,086 passed, 0 failed |
| Attack-path harness | `08698f06` (30 more lifecycle checks) | 1,116 passed, 0 failed |
| Fast tier with `Test-MmrAttackOrdersFocused.ps1` | `08698f06` | FAIL at one focused child, the lifecycle contract's signature pin (corrected, below). Build, components 1,603/0, Validate-Source 154/0 and the other 13 children passed |
| Fast tier with `Test-MmrAttackOrdersFocused.ps1` | `34279783` | `TIER FAST PASS=4 FAIL=0` in 9.08 min: build; components 1,603/0; Validate-Source 154/0; 14 of 14 focused children (lifecycle contract 116/0, attack-path harness 1,117/0, presentation, Mounted Shield, Mounted Archery, selection, subscriber, localization and loader contracts) |
| Fast tier with `Test-MmrAttackOrdersFocused.ps1` | `ecd75400` (Codex round 1 corrections) | `TIER FAST PASS=4 FAIL=0` in 4.7 min: build; components 1,603/0; Validate-Source 154/0; 14 of 14 focused children (attack-path harness 1,122/0) |
| Fast tier with `Test-MmrAttackOrdersFocused.ps1` | `db3c7f8d` (Codex round 2 corrections) | `TIER FAST PASS=4 FAIL=0` in 6.83 min: build; components 1,603/0; Validate-Source 154/0; 14 of 14 focused children (attack-path harness 1,130/0) |
| Candidate tier, `-AssemblyTarget Kingmaker -Focused Test-MmrAttackOrdersFocused.ps1` | `fd1f7c5b` (the reviewed candidate) | `TIER CANDIDATE PASS=8 FAIL=0` in 11.85 min: build; components 1,603/0; Validate-Source 154/0; 14 of 14 focused children (attack-path harness 1,130/0); `Test-Harness.ps1` 287/0; paired-activation contracts; runtime-artifact manifest contract; assembly contracts Kingmaker 844/0 |

The ten baseline failures are exactly the cases that need the Horse to act: the four in-reach rows of both initiative
arrangements, the spent rider, the rider capability failure before delivery, and the target leaving reach after the Horse's
dispatch (on baseline the Horse is never dispatched). The baseline template is main's with only `RangedPairFollowThrough`
and its entry inserted, as in Pro's reproduction.

Pro's Linux run reported three failures on both revisions (`R34/R35 non-final ordinary beyond grant`, `arrival stripe`,
`all covered`). They do not occur on Windows: the same harness passes with no failure here on the repair, and the release
gate recorded 1,064/0 on main's source at `4ae39745`. They are a property of the Linux adapter, not of either revision;
no movement code was changed.

Mutation check of the added cases (scratch edit, restored): with the turn-based supersession rule removed and the ranged
handoff exclusion removed, exactly the four cases that depend on them fail (newer player move while the follow-through is
pending; target falls to the rider's shot), in both arrangements; everything else still passes.

### Behaviours the mission lists

`RangedPairFollowThrough` (RF) and `RangedPairFollowThroughLifecycle` (RL) drive the production click route, dispatch
plan, paired preparation, wrapper and terminal settlement in both initiative arrangements. `RangedPairedDispatch`,
`FollowThroughEligibility`, `FollowThroughNeedsReach`, `RiderAttackTerminalFollowThrough`, `AttackKindAtAcceptance` and
`PartnerAttackCursor` are the component tests.

| # | Behaviour | Where |
| --- | --- | --- |
| 1 | Stationary ranged rider and eligible mount attack the same nearby enemy | RF in reach (one routine each, two Standards, no movement) |
| 2 | Distant enemy: no mount attack or movement | RF out of reach; `RangedPairedDispatch` (planned-strike term; real-time and legacy primary range) |
| 3 | Several rider attacks, one mount routine | RF rider attacks 1 and 3; RL rider 3 / Horse 1 |
| 4 | The mount's own full routine | RL rider 1 / Horse 3: the Horse plays its three planned attacks once |
| 5 | Mount already spent its Standard | RL "Standard spent before the click" |
| 6 | Rider already spent, mount eligible | RF "spent before click" (with the cursor); RL thirty clicks, rider spent |
| 7 | Rider incapable before its first delivery | RF "capability failure before delivery"; `RiderAttackTerminalFollowThrough` |
| 8 | Mount incapable before its follow-up | RL "unable to attack before the click" and "during the rider's routine" |
| 9 | Target leaves reach between dispatch and execution | RF "target leaving reach before start" |
| 10 | Target dies before the follow-up | RL: the ranged order retires with no handoff; the melee control still hands on |
| 11 | Repeated clicks | RF second click while live; RL a click on each of 30 frames |
| 12 | Stop or a replacement order cancels the pending follow-through | RL Stop, newer player move, new attack order, dismount (pending); Stop in the Horse's windup |
| 13 | Both initiative arrangements | every RF and RL case |
| 14 | Mounted melee unchanged | the 1,064 existing harness checks and the existing component tests; RL melee control |
| 15 | Unmounted controls unchanged | RL unmounted control (the click passes to native; nothing is dispatched) |

Limits of this evidence: the harness and component tests run production members against an engine facade. Attack
delivery, action spending and movement there are the facade's; they show the mod's decisions, not the game's behavior.

### Pro's offline Linux record (2026-12-09, before the Windows runs)

| Check | Baseline | Changed source |
| --- | --- | --- |
| Three selected component groups | 90 passed, 0 failed | 92 passed, 0 failed |
| Complete existing attack-path harness | 1,061 passed, 3 failed | 1,083 passed, 3 failed |
| New ranged follow-through cases | 12 passed, 10 failed | 22 passed, 0 failed |

C# 7.3 on .NET 10 with the SDK's Newtonsoft.Json and a portable adapter around the repository's extraction functions;
[summary](evidence/ranged-mount-follow-through/offline-validation.json). Kept as recorded; the Windows table supersedes it.

## Native click admission (read from the installed assembly, not run)

The mission asks whether the real UI admits an attack click from a rider whose Standard is spent. Installed
`TurnController.IgnoreClick` (06000C2F) refuses a click only when the unit's commands are not empty, the predictions need
refreshing, or the visualized path is not current for the predicted approach point and radius. It reads no action state.
A spent rider's click on an enemy already in bow range therefore reaches `ClickUnitHandler` and the mod's routing, which
agrees with the report behind PR #79 (every bow click of a nauseated rider raised the old banner). The dropped-click
override (`AdmitPairedAttackClick`) stays melee-only: it exists for clicks native drops for their path, which a rider
already in bow range does not have. This is a reading of the IL; the click itself has not been observed in the game.

One native branch does differ by condition. Installed `ClickUnitHandler.OnClick` (060093ED) replaces the attack order of a
unit under the `CanNotAttack` condition with an approach move; the pair already routes that move as its ground order
(`RouteRiderClickApproach`). No attack order reaches the mod from such a rider, for a sword or a bow, so no click of that
rider can route the Horse. The partner cursor therefore keeps native's pointer for a rider under `CanNotAttack`
(`PartnerAttackCursorAvailable`; before this correction it showed the attack cursor for a melee rider in that state, and
the repair would have extended that to archers). A rider that is merely spent, nauseated, stunned or otherwise unable
still issues the attack order, and the Horse follows through. To attack with the Horse while the rider is under
`CanNotAttack`, select the Horse; that is unchanged.

## Candidate package and startup smoke (2026-12-09)

- Package: `scripts/Package.ps1 -ArtifactQualifier ranged-follow-through` at `fd1f7c5b` (clean worktree, local alias branch
  `codex/mounted-combat-ranged-follow-native`, 1.12 min). Lab file
  `artifacts/KingmakerMountedCombat-0.2.17-ranged-follow-through-diagnostic.zip`, SHA-256
  `aa8dc7a77992989f167443cd247f0dc1bc835268708fc52a725ce0d0d4bf6c5b`; DLL
  `471f7c425d8cf2b0299af62c56ac9f5dc2c22bb5a5e722b32cd46884a89d64aa`, MVID `db17bfcc-3495-407a-aeee-67df671635dd`;
  validator 12/0. The DLL is byte-identical to the Fast build of `db3c7f8d` (the later commits change a comment and
  records). The version number is still 0.2.17; this is a diagnostic package of a development branch, not a release.
  A first attempt built nothing: the wrapper ran the packaging script under PowerShell 7, which it does not support.
- Startup smoke `rangedfollow-smoke-1` (`Invoke-KingmakerRuntimeScenario.ps1 -Scenario mod-load-smoke` on that ZIP):
  WhatIf purity PASS, then game side PASS (Kingmaker 2.1.7b, UMM 0.33.0, Harmony12 1.2.0.1, mod 0.2.17 with the exact
  DLL, no errors) and launcher PASS (stage `restored`, `modsRestored` true, save protection passed). Mods digest
  `d3ba94b1…` and save inventory digest `6a8a8ad1…` were identical before and after; the ZFavoredClass listing rewrite
  was verified and accepted as in the 0.2.17 release smoke; no Kingmaker process and no lock were left. The lane was
  taken from and returned to the Flight and Gunslinger sessions by message.
- Startup only: the mod loads in the installed game. No save, area, unit or combat was exercised.
- Redacted copies of the package manifest and the launcher's records are in
  [the evidence folder](evidence/ranged-mount-follow-through/); hashes of the raw files are in the Windows record.

## Native gameplay evidence: BLOCKED (no fixture on this machine)

Every combat scenario of the guarded launcher is save-backed: it needs the qualified disposable Working fixture recorded in
`runtime-state/fixture-qualification.json`, a qualification suite snapshot and `-SaveAccessAllowed`. This machine has no
`fixture-qualification.json`, no `KMC_AUTOMATION_BASELINE` and no KMC Working save (the save folder holds only other
projects' automation saves, which are not ours to use). CURRENT.md records the same blocker for earlier work (the
alpha.8 repairs, Mounted Archery). Nothing was done to work around it.

What would unblock it (owner decision, [validation policy](VALIDATION-POLICY.md#development-acceleration-owner-directives-of-october-16-17-2026)):
an owner-identified, owner-supplied disposable save with a mounted archer pair, admitted by archive validation and one
isolated cold load, then a new turn-based case set (below). Until then the gameplay claims are offline evidence plus the
owner playtest.

Native rows this change needs, none run: turn-based adjacent bow click with both actors fresh (rider-first and
mount-first); the same with the Horse's Standard spent; the same with the rider's Standard spent (does the real click
arrive, does the Horse attack, which cursor shows); turn-based distant target (no Horse movement or attack, Horse actions
intact); real-time adjacent and distant bow targets; unmounted archer and unmounted Horse controls.

Existing native scenario assertions that describe the old turn-based rule and must be revised when a fixture exists
(they were not run and are not changed here; changing them blind would be untested observer code):

- `ordinary-attack-controls-tb`, mounted rows (`C01-C`, `C01-D`, `C03-*-C`): the product requires
  `MountNonOpportunityAttackRuleCount == 0` and unchanged Horse Standard and Move at the rider command's end
  (`Diagnostics/OrdinaryAttackControls.cs`), and the reader repeats it (`scripts/runtime/OrdinaryAttackControlsEvidence.ps1`).
  Whether the Horse is inside its own reach after the setup move depends on the fixture's geometry.
- `phase3d-unified-combat-tb-suite` rows `mounted-bow-shared-turn-tb` and `mounted-ranged-does-not-force-melee`
  (`Diagnostics/Phase3dHorseScenarioTranche.cs`), which require zero Horse dispatch and zero Horse attack rules.
- `phase3g-native-controls-tb` / `phase3h-combat-loop-tb` Longbow rows and the `C6D-double-move-ranged` and owner-seed
  staged rows, which require an unchanged Horse Standard (the 6D row's Horse has already double-moved, so it stays right).

Real-time rows are unaffected (real-time behavior is unchanged).

## Corrections made on Windows after Pro's checkpoint

- `scripts/Test-MountedAlpha2LifecycleContract.ps1` pinned `MountJoinsIntent` at nine parameters; the repair removed the
  melee-order term, so the first Fast run failed there (that script needs the Windows build, which Pro could not run). The
  pin now states eight. Nothing else in the check changed: the drive still must reach the planner once, and the planner
  `MountJoinsIntent` and the planned-strike probe once each.
- The partner cursor keeps native's pointer for a rider under `CanNotAttack` (above), with a harness case that fails
  without the correction.
- Thirty more connected harness checks (`RangedPairFollowThroughLifecycle`) for the behaviours the first set did not reach.
- Codex round 1 corrections (`ecd75400`, table below): one range authority for the cursor and the paired dispatch, no cursor
  while the rider's commands are not empty, the separate-turns terminal, and two test assertions.
- Codex round 2 corrections (`db3c7f8d`, table below): the separate-turns refusal is answered for an interrupt as well as a
  force-finish, the cursor cache follows both bodies' size, and the Stop-in-windup case cancels a started attack.

## Independent review

The owner's pattern for this mission: the developer (Claude) self-reviews first, then runs the frozen, pushed head by Codex
(direct read-only `codex exec` on a detached snapshot; the agent-review controller is not used). Briefs, results and event
streams are in the lab under `decomposition/ranged-follow-through/codex-rNN/`.

Self-review before round 1 found and corrected the lifecycle-contract pin and the `CanNotAttack` cursor case, and added the
lifecycle cases (above).

### Round 1 (`09d0d6bb`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 21.3 min): CHANGES REQUIRED

| Finding | Disposition |
| --- | --- |
| F1 (blocking). The partner cursor offered a Horse strike (planned-strike admission) that the ranged dispatch then refused, because dispatch also required the approximate primary-range reading (distance tolerance, cached sight) | **Fixed, `ecd75400`.** A paired turn-based follow-through has one range authority, the planned Horse strike's own admission, for the cursor and the dispatch (`MountedDispatchPlanner.Plan`). Real time, an explicit mount order and the legacy unified turn keep the primary-range rule. Component cases and a connected case with the two readings disagreeing |
| F2 (blocking). A rider that becomes nauseated after its dispatch and before its first shot ends the whole order; the Horse is not rechecked (nausea is not one of the named capability blocks) | **Not changed; owner decision.** This is the existing rule for which rider endings leave an order to the Horse (named block only, known issues Sprint 6 R18), and it is the same for melee orders on main. A rider already nauseated when clicked is not dispatched and the Horse attacks at once; in this narrower timing the next click dispatches the Horse. Widening the rule changes accepted melee behavior too |
| F3 (blocking). A rider routine that delivered something and then ended for the rider (stunned after one shot; or a turn-based bow routine whose appended natural attack is out of reach) retires the order; the Horse does not follow | **Not changed; owner decision.** The same existing rule (zero delivery, PR-1 R1-F3) as melee orders on main. The next click dispatches the Horse |
| F4 (should-fix). The cursor could offer the Horse's attack while the spent rider's command container is not empty; native drops that click | **Fixed, `ecd75400`.** No partner cursor while `rider.Commands` is not empty; harness case |
| F5 (should-fix). With separate turns the rider's refusal now waited for a Horse recheck that cannot dispatch, and a turn end before the next drive could drop the message | **Fixed, `ecd75400`.** The deferred recheck requires a configuration where the Horse can follow (`MountMayFollow`: paired activation or the legacy unified turn); otherwise the refusal is answered at the rider's terminal, as on main. Component case |
| F6 (should-fix, exists on main). Real time: when the dispatched Horse misses its stationary opportunity (the target left bite reach but stays in bow range), its terminal ends the player's continuing ranged order | **Not changed.** Real-time behavior is unchanged by this work and outside it. Recorded as a known-issue candidate for the owner. **Repaired later** by [KI06B](ORDINARY-ATTACKS-AND-TARGETS.md), unreleased |
| F7 (should-fix, exists on main). Real time: after a weapon change on a retained bow order the drive reads the current weapon and can give the Horse an approach | **Not changed**, for the same reason; known-issue candidate. **Repaired later** by [KI06B](ORDINARY-ATTACKS-AND-TARGETS.md), unreleased |
| F8 (should-fix). The harness required a zero Horse Move cooldown after a multi-attack; the facade charges no Move, the game charges a full attack's Move | **Fixed, `ecd75400`.** Stationarity is asserted by displacement, carrier and approach activity. The Horse's full-attack entitlement is native's; the mode default for the partner is existing code with its own test (`PanelSlotOwnership`). It needs the native observation |
| F9 (should-fix). Native observer rows would reject the correct adjacent behavior | **Not changed here.** The rows are listed under the native blocker above. They cannot run on this machine, and an observer changed without its native run would be unverified code in the product |
| F10 (note). The accepted-kind assertion read the ledger after retirement | **Fixed, `ecd75400`.** Read from the live order right after the click |

Codex's coverage table marks behaviours 4, 7 and 15 partial (full-round entitlement, nausea timing, the unmounted actors'
own native attacks): those are the facade's limits and are in the native list.

### Round 2 (`4ce8e804`, focused re-review, 17.2 min): CHANGES REQUIRED

Codex found F1, F4, F5, F8 and F10 resolved and verified the claims behind F2, F3, F6 and F7 (the same scenarios behave the
same way for melee orders on main; the real-time paths are identical on both revisions). F9 stays as recorded.

| Finding | Disposition |
| --- | --- |
| G1 (blocking, introduced by the F5 correction). Separate turns: a melee rider that gains `CanNotAttack` during its first windup is interrupted (not force-finished); with the Horse unable to follow the order was retired silently, where main presented the refusal | **Fixed, `db3c7f8d`.** Where the Horse cannot follow, the evidenced zero-delivery rider refusal is `RetireUnexecuted` (answered once) whatever native result ended the attempt. Component case and a connected case for sword and bow, force-finish and interrupt, separate turns and paired activation |
| G2 (should-fix; on main for melee riders). The cursor's cached reach ignored a body changing size in place for up to 14 frames | **Fixed, `db3c7f8d`.** Both corpulences are cache inputs (`PartnerCursorFacts`); component case |
| G3 (should-fix, test). The Stop-in-windup case cancelled before the Horse's attack had started | **Fixed, `db3c7f8d`.** The case advances until the Horse's native attack has started and nothing is released, then cancels |
| G4 (note). The implementation summary still described two range checks | **Fixed** in this document |

### Round 3 (`889e48d5`, focused re-review, 14.1 min): ACCEPT

G1 to G4 resolved. Two remarks with the acceptance:

| Finding | Disposition |
| --- | --- |
| H1 (should-fix; on main for melee riders). The cursor's cached reach can stay for up to 14 frames after a blocker enters the Horse's sight line while both bodies stay still; the click rechecks and refuses | **Not changed.** The 15-frame reach cache is the accepted PR #75 design (the probe builds a native attack command), every other input is decided on each hover, and the click always rechecks. The cursor exists only during the pair's own turn-based activation, when no other unit moves. Recorded for the owner |
| H2 (note). The summary said the primary-range reading governs an explicit mount order | **Fixed** in this document and in the planner's comment (comment only) |

The accepted head is `889e48d5`. The head after it differs by that one comment line and by records.

## Owner playtest

Use the candidate package above (lab `artifacts/KingmakerMountedCombat-0.2.17-ranged-follow-through-diagnostic.zip`; the
version number stays 0.2.17, so identify it by its DLL hash `471f7c42…`; it is not a release). Keep a
copy of your current `KingmakerMountedCombat` mod folder to put back afterwards. Turn-based mode, paired activation on
(the default), a mounted character with a bow or crossbow, the rider selected.

1. Adjacent enemy, both fresh: click the enemy once. Expected: the rider shoots its normal routine, then the Horse bites
   with its own routine, with no second click. Each spends only its own actions. The pair does not move.
2. Same, after the Horse has used its Standard this turn (for example a double move): only the rider shoots. No banner.
3. Same, after the rider has used its Standard (for example a spell): hovering the adjacent enemy shows the sword cursor
   and one click makes the Horse attack. No "no Standard action left" banner.
4. Enemy in bow range but out of the Horse's reach: the rider shoots, the pair stays where it is and the Horse does not
   attack; the Horse can still move afterwards.
5. The rider's arrows kill the adjacent enemy while another enemy stands next to the Horse: the Horse does not turn on
   the second enemy by itself.
6. Click the same enemy several times quickly during step 1: still one routine from each actor.
7. Stop or move the pair right after the rider's shots: the Horse does not attack late.
8. Real time: an adjacent enemy is shot by the rider and bitten by the Horse as before; a distant one is only shot and
   the pair does not close in.
9. Controls: a mounted melee attack, an unmounted archer and an unmounted Horse behave as in 0.2.17.

In the UMM log each attack ends with a line `Mounted combat command terminal: action=RiderRanged ...`; in steps 1 and 3 a
line with `action=MountPrimaryNatural` for the same target follows it. Please send the log if anything differs.
