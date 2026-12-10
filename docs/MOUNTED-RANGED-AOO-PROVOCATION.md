# Mounted ranged attacks: attack-of-opportunity provocation

Owner report, 2026-12-09: Royon, mounted, fires a bow next to a melee enemy and no attack of opportunity follows; unmounted, the
same shot provokes. Required behavior: the mounted shot provokes exactly when, and exactly as, the installed game makes the same
unmounted shot provoke, and the reaction is aimed at the rider. Branch `codex/mounted-ranged-aoo-provocation` from main `c7073746`
(release 0.2.18).

Status (2026-12-09): implementation, reproduction and offline checks done on Windows; see [Validation](#validation) and
[Independent review](#independent-review) for the gate and review state. Native gameplay NOT RUN (no fixture on this machine). No merge,
release, tag, version change or installation.

## Cause (read from the installed assembly, reproduced offline)

Installed Kingmaker 2.1.7b, `Assembly-CSharp.dll` SHA-256 `3b6450ff…5afb`, MVID `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`.

1. **Who provokes.** `UnitCombatEngagementController.OnEventDidTrigger(RuleAttackRoll)` (06009352) queues the roll's initiator when
   the roll's `AttackType` is `Ranged` (2) or `RangedTouch` (3) and `RuleAttackRoll.DoNotProvokeAttacksOfOpportunity` is false, by its
   one call of `ProvokeAttackOfOpportunity` (06009353). That flag is the native exemption: `PointBlankMaster` and
   `PointBlankMasterParametrized` set it in `OnEventAboutToTrigger`. The provocation is per roll, so per arrow.
2. **Who is asked.** `UnitCombatEngagementController.Tick` (0600934C) first refreshes every unit's engagement (`TickUnit`), then for
   each queued unit enumerates that unit's own `CombatState.EngagedBy`, one read, and calls each member's
   `UnitCombatState.AttackOfOpportunity(unit)` (060093A1). No other collection is consulted.
3. **Who answers.** `AttackOfOpportunity` owns eligibility (able to act in combat, `CanAttackOfOpportunity`, a threat hand, a reaction
   left, no motion this tick, the target's memory of the attacker, `ImmuneToAttackOfOpportunity`, the Mobility check), runs
   `UnitAttackOfOpportunity(target)`, sets the 5.4 s reaction cooldown on the round's first reaction and spends one reaction. The
   command triggers `RuleAttackWithWeapon(executor, target, threat weapon)` with `IsAttackOfOpportunity`.
4. **Who is in `EngagedBy`.** `UnitEngagementExtension.IsEngage(enemy, unit)`: the enemy can act, has a threat hand, sees the unit, the
   unit is not totally concealed from it, and `enemy.DistanceTo(unit) < enemy corpulence + unit corpulence + threat weapon range`.
   The distance is to the unit's **own position**, the radius is the unit's **own body**.
5. **What mounting changes.** The pair's `RiderMovementAgent` writes the rider's position to its saddle anchor on the mount every
   frame. The rider's body radius is 0.5 m; the Horse's is 0.9 m. A Medium enemy with a 2 ft weapon therefore threatens the Horse out
   to 0.5 + 0.9 + 0.61 = 2.01 m but the rider's saddle point only out to 1.61 m. An enemy that walked up to the pair and attacks the
   Horse stops inside the first and outside the second: it is in the Horse's `EngagedBy` and absent from the rider's. Step 2 then
   asks nobody. The mod's own `AttackOfOpportunity` prefix is not involved: it only suppresses attacks made *by* the pair under the
   retired unified turn, and it is never reached here.

The mission's leading hypothesis is confirmed in all five points. One refinement: the log is also consistent with native behavior in
one geometry. An enemy pressed against the Horse (within 1.61 m of the saddle point) is in the rider's own collection and reacts
today; the reproduction's "pressed" cases pass on main. The defect is the band between the two radii. That is also why the
Phase 3D real-time "native ranged AoO" row passed: its readiness gate required the target to engage the rider itself
(`Phase3dHorseScenarioTranche.IsRangedOpportunityControlReady`: `target.IsEngage(rider)` and `rider.CombatState.EngagedBy.Contains(target)`).

The owner's log `output_log(20261209-232131).txt` was not on this machine (searched both drives by name), so it is not hashed or
quoted here; the investigation rests on the installed assembly and the controlled reproduction.

## Repair

Native keeps the whole chain. The mod is bound at the two call sites of step 1 and step 2 and adds candidates only.

- **Roll site** (`OnEventDidTrigger(RuleAttackRoll)`): the one `call ProvokeAttackOfOpportunity` becomes a call of
  `PatchMethods.NativeRangedRollProvocation(controller, unit, rule)`, which makes native's own call first and then tells the bridge that
  native queued this unit for this roll. The mod never evaluates the attack type or the exemption flag; it only learns native's
  decision. A roll without a `RuleAttackWithWeapon` (a spell's ranged touch) is not recorded.
- **Tick site** (`Tick`): the one `callvirt get_EngagedBy` becomes `ldarg.0; call PatchMethods.NativeProvocationCandidates(state, controller)`,
  which makes native's own read first. For any unit that is not a recorded mounted rider it returns that same collection object. For
  the exact rider of a mounted pair recorded on this controller it returns native's units, in native's order, followed by the units
  in the **mount's** `EngagedBy` that native's list lacks and that satisfy the rider's own engagement terms (the rider is conscious,
  the unit remembers the rider as an enemy, it sees the rider, the rider is not totally concealed from it). Native's delegate then
  calls each candidate's `AttackOfOpportunity(rider)`.
- **Two observations**: a postfix on `Tick` ends the record when native clears its queue; a postfix on `AttackOfOpportunity`
  reads native's answer to each request for one trace line.

`MountedRangedProvocationPolicy` (Domain) decides the supplement; `MountedRangedProvocationBridge` (Integration) holds the record
and reads the game; `MountedRangedProvocationSeam` rewrites the two sites.

What the repair does not do: it builds no attack rule or command, writes no engagement collection, reaction counter or cooldown,
reads no feat, grants or spends no action, and changes nothing for an unmounted unit, a melee or natural attack, an exempt roll, a
spell, a stand-up, a manoeuvre, movement, flanking (`EngagedBy` itself is unchanged), defensive casting, reach, targeting or AI.

**Binding is soft.** The repair is additive: unbound, the game behaves as 0.2.18. A site whose shape is not exactly the installed
one (another mod's transpiler ran first) is left exactly as found, the mod logs one warning (`Mounted ranged provocation is not
bound; …`) and everything else loads. The exact tokens are still required, as for every other patch.

**Record lifetime.** The bridge shadows native's queue for ranged weapon rolls of mounted riders: an entry is added only inside
native's own queueing call and dropped when a native tick completes (a tick that throws keeps its queue, and the entry with it). A
new native controller (a load) invalidates everything recorded for the old one. The pair is read again at the tick, so a dismount
between the arrow and the tick ends the contribution. A failure inside the bridge returns native's collection and is reported (at
most three times).

**Trace.** One `Info` line per provoking mounted shot that has at least one threatener; none otherwise:

```text
Mounted ranged provocation: rider=<id>; mount=<id>; weapon=<blueprint>; frame=<n>; reactionTarget=rider;
  riderThreateners=[<id>:accepted|refused|not-requested,…]; mountOnlyThreateners=[<id>:accepted|refused|not-requested,…]
```

`riderThreateners` are the units native already asked; `mountOnlyThreateners` are the ones the Horse's body added; `accepted` means
native ran the reaction, `refused` means a native gate said no. The product has no player diagnostics switch (`DiagnosticSettings` is a
lab object), so this follows the existing per-command `Info` lines; a shot with nobody in reach logs nothing.

### Scope limits, recorded

- A mounted rider's **spell** rolls (rays, ranged touch) and the cast itself keep native's unpatched answer: with the enemy in the
  band, neither the defensive-casting check (`UnitUseAbility` reads the rider's own `IsEngaged`) nor the roll's provocation
  happens. The mission excludes spell casting; bridging the roll alone would give an attack of opportunity without the
  concentration check that precedes it natively.
- Other native provocations of the rider (standing up, unarmed strikes, manoeuvres) are unchanged.
- The supplement is native's engagement of the mount, so it includes the mount's own sight and concealment terms: an enemy that
  cannot engage the mount adds nothing.
- The saddle anchor's horizontal offset from the Horse's centre was not measured here; it moves the band by side, not the mechanism.

## Reproduction and mutation evidence

`Test-MountedAlpha2AttackPathHarness.ps1` compiles the ACTUAL production bridge, helpers, click route, dispatch and pair commands
against a facade that mirrors the installed engagement controller's `Tick`, `TickUnit`, ranged roll handler,
`UnitCombatState.AttackOfOpportunity` (gates and spending) and `UnitAttackOfOpportunity`. Its new switch
`-WithoutRangedProvocationBridge` leaves both native call sites unbound: the installed game without the repair.

| Run | Source | Result |
| --- | --- | --- |
| Baseline, sites unbound | main `c7073746` (detached worktree), this branch's template | 1,171 passed, 21 failed: main's 1,130 existing checks pass; of the 62 new behavior checks 41 pass and 21 fail |
| Repair bound | this branch | 1,201 passed, 0 failed (the 62 behavior checks and 9 checks of the bridge's own contract) |
| Mutation, sites unbound | this branch | 1,171 passed, 21 failed: the same 21 lines as the baseline; no other check fails |

The 21 failures are exactly the mounted cases whose enemy stands 0.5 m from the Horse's body (the band): the single shot in both
initiative arrangements (reaction count and the enemy's native spend), three threateners (one reaction instead of three), the
three-arrow routine for an enemy with one and with three reactions, the rider struck down or disabled by the reaction, real time,
and Stop / a new order / a faulted native tick after the first arrow. The 41 that pass on main are the controls: every unmounted
case, out of reach, an enemy that cannot react, Point-Blank Master and immunity, an enemy pressed against the Horse, melee and
Horse-only attacks, dismount and deaths before the tick, and the two other native provocations.

Lab files (`analysis-cache/mounted-ranged-aoo-20261209/`): `baseline-main-c7073746.log` SHA-256 `0cabfd16…f979`,
`mutation-unbound-worktree.log` `913c1bbf…fea0`, each with its output directory and receipt.

### Behaviors the mission lists

`MountedRangedProvocation` (MP) and `MountedRangedProvocationBinding` (MB) in the harness; `MountedRangedProvocationPolicyTests`
(PT) in the component tests; `Test-MountedRangedProvocationNativeContract.ps1` (NC) on the installed assembly.

| # | Behavior | Where |
| --- | --- | --- |
| 1 | Matched adjacent control, same result and cadence | MP: unmounted archer 1 reaction; mounted, both arrangements, the same count for the same shot |
| 2 | The reaction targets the rider, never the Horse | MP: every reaction is the enemy's own, at the rider; Horse 0 |
| 3 | Out of reach | MP: 0.9 m and 5.6 m from the body, no request; the Horse's longer reach still follows through at 0.9 m |
| 4 | Reaction unavailable | MP: spent, disabled, waiting on initiative, unable to act; counter and cooldown unchanged, mounted and unmounted |
| 5 | Native exemption | MP: Point-Blank Master (never queued) and `ImmuneToAttackOfOpportunity` (refused inside native), mounted and unmounted; NC: the flag's native writers |
| 6 | Deduplication | MP: pressed enemy, with one and with three reactions, one request and one reaction; PT |
| 7 | Multiple threateners | MP: three on foot, and one pressed plus two at the body mounted: same count, native's unit first; PT order |
| 8 | Full or iterative routine | MP: three arrows; enemy with one reaction reacts once, with three reacts per arrow; equal to the unmounted control |
| 9 | Rider survives | MP: rider's shot and one Horse follow-through complete, two Standards, no movement, warning or retired order |
| 10 | Rider disabled or killed by the reaction | MP: outcome identical to the same strike from an enemy native already asks (existing policy, not a new rule) |
| 11 | Mounted melee | MP control: no roll queued, no request |
| 12 | Horse natural attack | MP control (rider spent, Horse attacks alone); MP 2 |
| 13 | Unmounted controls | MP ranged and melee; MB: native's own collection object is returned |
| 14 | Both combat modes | MP real time: adjacent 1 (control 1), out of reach 0 |
| 15 | Both initiative arrangements | every mounted turn-based MP case |
| 16 | Cancellation and lifecycle | MP: Stop, new order, faulted native tick, dismount, enemy death, rider death; MB: lookup failure, replaced controller |
| 17 | PR #82 regressions | the 1,130 existing harness checks; MP 2 and 9 (adjacent: provoke, then follow-through); MP 3 (distant: no approach or attack) |

Limits: the harness and component tests run production members against a facade. Attack delivery, spending, death and movement
there are the facade's; they show the mod's decisions and the modelled native rules, not the game. In particular the facade's
attack command keeps acting after its executor dies, so case 10 compares outcomes and does not show native interruption.

## Validation

See [the validation record](evidence/mounted-ranged-aoo-provocation/windows-validation.json) for commands, durations, counts and
log hashes. Budget `mounted-ranged-aoo-20261209`. Windows, installed Kingmaker 2.1.7b assemblies, pinned UMM 0.31.1 / Harmony12
compile references.

| Check | Source | Result |
| --- | --- | --- |
| `Test-Tiers.ps1 -Plan -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `b65d2100` | 4 steps selected: build, components, Validate-Source, the focused selection |
| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `b65d2100` | `TIER FAST PASS=4 FAIL=0` in 4.84 min: build; components 1,610/0 (7 new); Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,201/0; mounted ranged provocation native contract 31/0, with the rewrites applied through installed Harmony12 1.2.0.1 over HarmonyLib 2.3.6.0 to the real methods; lifecycle contract 116/0; presentation, Mounted Shield, Mounted Archery, selection, subscriber, localization and loader contracts) |
| Attack-path harness, after three assertions were tightened in self-review (test template only) | the commit that records this | bound 1,201/0; sites unbound 1,171/21, the same 21 |

## Independent review

Developer self-review first, then a direct read-only Codex review of the pushed head (the owner's pattern since 2026-12-09; the
agent-review controller is not used). Rounds and dispositions are added below as they happen.

## Native gameplay evidence: BLOCKED (no fixture on this machine)

Every combat scenario of the guarded launcher needs the qualified disposable Working fixture
(`runtime-state/fixture-qualification.json`). This machine has none, no `KMC_AUTOMATION_BASELINE` and no KMC Working save; the saves
present belong to other projects and to the owner. Nothing was done to work around it. A startup smoke proves loading only.

Native rows this change needs when a fixture exists, none run: turn-based and real-time bow shot with a melee enemy holding a
reaction at the Horse's body (reaction on the rider, then the Horse's follow-through); the same pressed against the Horse (one
reaction); outside the enemy's reach; enemy's reaction spent; a rider with Point-Blank Master; mounted sword and Horse-only
controls; unmounted archer control.

## Owner playtest

The package and its hashes are recorded here once the candidate is frozen. Keep a copy of your current `KingmakerMountedCombat`
mod folder to put back afterwards. Use a save you can throw away.

Setup: one enemy with a melee weapon that has not acted on its reaction this round and is not surprised or waiting on initiative;
Royon with the longbow and **without** Point-Blank Master for the positive cases; turn-based mode first.

1. **Unmounted control.** Dismount. Let the enemy walk up to Royon. Shoot it. Note in the game's combat log whether the enemy makes
   an attack of opportunity before the arrow resolves, and how many for a full attack. This is the result to match.
2. **Mounted, same enemy, fresh reaction.** Mount, end the round so the enemy's reaction is back, leave the enemy next to the Horse
   (do not move away). Shoot it with one click.
3. Expected: the same number of attacks of opportunity as step 1, each against **Royon** (the combat log names the target), at the
   same point relative to each arrow.
4. Expected: if Royon is still up, his attack finishes and the Horse then attacks the enemy once with its own action, as in 0.2.18,
   without moving.
5. **Reaction spent.** With a full attack of two or more arrows, an enemy with one reaction answers the first arrow only, as in
   step 1; the trace line for each later arrow reads `refused`.
6. **Out of reach.** Stand the pair more than one step from the enemy (inside bow range) and shoot: no attack of opportunity.
7. **Exemption.** With a character or respec that has Point-Blank Master for the weapon, repeat steps 1 and 2: no attack of
   opportunity in either.
8. **Controls.** A mounted sword attack and a Horse attack on its own (Royon's Standard spent) next to the enemy: no attack of
   opportunity from the attack itself.
9. **Real time.** Repeat steps 1, 2 and 6 with the game unpaused.

Log lines (`output_log.txt` or the UMM log):

| To show | Line |
| --- | --- |
| The seam is installed | the line `Installed exact-token Harmony12 …` is present and no line `Mounted ranged provocation is not bound` precedes it |
| The rider's attack | `Mounted combat command accepted: action=RiderRanged …` and `Mounted combat command terminal: action=RiderRanged …` |
| Threat discovery, the request, the target and native's answer | `Mounted ranged provocation: rider=…; mount=…; weapon=…; reactionTarget=rider; riderThreateners=[…]; mountOnlyThreateners=[<enemy>:accepted]` |
| Reaction refused by native (step 5) | the same line with `<enemy>:refused` |
| Native exemption or nobody in reach (steps 6, 7) | no `Mounted ranged provocation:` line between the RiderRanged lines; native did not queue the roll, or nobody threatens the pair |
| An enemy native already asked (pressed against the Horse) | `riderThreateners=[<enemy>:accepted]; mountOnlyThreateners=[]` |
| The Horse's follow-through | `Mounted combat command terminal: action=MountPrimaryNatural …` after the rider's terminal |

Please send the log if step 2 differs from step 1 in either direction, or if the Horse stops following through.
