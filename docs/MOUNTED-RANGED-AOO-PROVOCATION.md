# Mounted ranged attacks: attack-of-opportunity provocation

Owner report, 2026-12-09: Royon, mounted, fires a bow next to a melee enemy and no attack of opportunity follows; unmounted, the
same shot provokes. Required behavior: the mounted shot provokes exactly when, and exactly as, the installed game makes the same
unmounted shot provoke, and the reaction is aimed at the rider. Draft PR #84, branch `codex/mounted-ranged-aoo-provocation` from
main `c7073746` (release 0.2.18).

Status (2026-12-10): implementation, reproduction and offline checks done on Windows; see [Validation](#validation) and
[Independent review](#independent-review) for the gate and review state. Native gameplay NOT RUN (no fixture on this machine). No merge,
release, tag, version change or installation.

## Cause (read from the installed assembly, reproduced offline)

Installed Kingmaker 2.1.7b, `Assembly-CSharp.dll` SHA-256 `3b6450ff…5afb`, MVID `07fa1e4d-8618-41b3-9b8d-faa17d3b26f7`.

1. **Who provokes.** `UnitCombatEngagementController.OnEventDidTrigger(RuleAttackRoll)` (06009352) queues the roll's initiator when
   the roll's `AttackType` is `Ranged` (2) or `RangedTouch` (3) and `RuleAttackRoll.DoNotProvokeAttacksOfOpportunity` is false, by its
   one call of `ProvokeAttackOfOpportunity` (06009353). That flag is the native exemption: `PointBlankMaster` and
   `PointBlankMasterParametrized` set it in `OnEventAboutToTrigger`. The queue is a set: one entry per shooter per tick.
2. **Who is asked.** `UnitCombatEngagementController.Tick` (0600934C) first refreshes the engagement of every living unit in combat
   (`TickUnit`), then for each queued unit enumerates that unit's own `CombatState.EngagedBy`, one read, and calls each member's
   `UnitCombatState.AttackOfOpportunity(unit)` (060093A1); then it clears the queue. No other collection is consulted.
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

Native keeps the whole chain. The mod is reached from three exact call sites and adds candidates only.

- **Roll site** (`OnEventDidTrigger(RuleAttackRoll)`): the one `call ProvokeAttackOfOpportunity` becomes a call of
  `PatchMethods.NativeRangedRollProvocation(controller, unit, rule)`, which makes native's own call first and then tells the bridge that
  native queued this unit for this roll. The mod never evaluates the attack type or the exemption flag; it only learns native's
  decision. A roll without a `RuleAttackWithWeapon` (a spell's ranged touch) is not recorded. A record is made only for the exact
  rider of a mounted pair who is seated inside the mount's body, and it names that mount and the pair's generation.
- **Tick site** (`Tick`): the one `callvirt get_EngagedBy` becomes `ldarg.0; call PatchMethods.NativeProvocationCandidates(state, controller)`,
  which makes native's own read first. For any unit without a record it returns that same collection object. For a recorded rider,
  still seated in the same pair, it returns native's units, in native's order, followed by the units the rider remembers (native's
  request needs the target's memory of its attacker) that are missing from native's list and that **threaten the rider at the pair's body**: native's own engagement terms for the
  rider (the unit is alive and in combat, remembers the conscious rider as an enemy, can act, has a threat hand, sees the rider, the
  rider is not totally concealed from it) with one substitution, reach measured to the mount's body by native's own
  `IsReach(unit, mount, hand)`. Native's delegate then calls each candidate's `AttackOfOpportunity(rider)`.
- **Clear site** (`Tick`): the one `Clear` of native's provocation queue becomes `ldarg.0; call
  PatchMethods.NativeProvocationQueueCleared(queue, controller)`, which clears native's queue and then ends the records of that queue.
- **One observation**: a postfix on `AttackOfOpportunity` reads native's answer to each request for the trace line.

`MountedRangedProvocationPolicy` (Domain) decides when the contribution applies and which units are added;
`MountedRangedProvocationBridge` (Integration) holds the records and reads the game; `MountedRangedProvocationSeam` rewrites the
two methods.

What the repair does not do: it builds no attack rule or command, writes no engagement collection, reaction counter or cooldown,
reads no feat, grants or spends no action, and changes nothing for an unmounted unit, a melee or natural attack, an exempt roll, a
spell, a stand-up, a manoeuvre, movement, flanking (`EngagedBy` itself is unchanged), defensive casting, reach, targeting or AI.

**Binding is exact, joint and soft.** The roll handler must be the installed method instruction for instruction (the ranged guard,
the exemption branch, every branch target); the tick must contain the installed loop body (one closure local holding the queue
enumerator's current unit, that unit's `EngagedBy`, native's own delegate and `ForEach`) and the installed queue clear after it.
Anything else (another mod's transpiler ran first) leaves the method exactly as found, the mod logs one warning (`Mounted ranged
provocation is not bound; …`) and everything else loads. The helpers do nothing unless both methods are bound, so no half of the
seam acts alone; unbound, the game behaves as 0.2.18. The exact method tokens are still required, as for every other patch.

**Record lifetime.** A record is added only inside native's own queueing call and removed only where native clears that queue. A tick
that throws before its clear keeps its queue, and the records with it, for native's retry; a tick that throws after its clear leaves
nothing; a tick another mod skips clears neither. Records belong to one native controller (a load starts a new one) and to one pair:
the pair is read again at the tick, and a dismount, another mount, a new pair generation or a rider placed away from the saddle
ends the contribution. A failure inside the bridge returns native's collection and is reported (at most three times); nothing the
log does can reach native's loop.

**Trace.** One `Info` line for each provoking mounted shot the repair added candidates to; none otherwise (a shot nobody threatens, or
one whose only threateners native already asks, logs nothing). At most 200 lines a session, then one notice.

```text
Mounted ranged provocation: rider=<id>; mount=<id>; weapon=<blueprint>; frame=<n>; reactionTarget=rider;
  riderThreateners=[<id>:accepted|refused|not-requested,…]; mountBodyThreateners=[<id>:accepted|refused|not-requested,…]
```

`riderThreateners` are the units native already asked; `mountBodyThreateners` are the ones the pair's body added; `accepted` means
native ran the reaction, `refused` means a native gate said no. Only answers given in the shot's own frame are recorded. The product
has no player diagnostics switch (`DiagnosticSettings` is a lab object), so this follows the existing per-command `Info` lines.

### Scope limits, recorded

- A mounted rider's **spell** rolls (rays, ranged touch) and the cast itself keep native's unpatched answer: with the enemy in the
  band, neither the defensive-casting check (`UnitUseAbility` reads the rider's own `IsEngaged`) nor the roll's provocation
  happens. The mission excludes spell casting; bridging the roll alone would give an attack of opportunity without the
  concentration check that precedes it natively.
- Other native provocations of the rider (standing up, unarmed strikes, manoeuvres) are unchanged.
- The pair's body is the mount's own body radius around the mount's position, and the contribution requires the rider's position to
  be inside it. The saddle anchor's horizontal offset from the Horse's centre was not measured here; a mount whose saddle point
  lay outside its own body radius would get no contribution (the playtest's trace line shows whether it applies).
- Native's queue is a set drained once per tick, so several arrows resolved in one tick are one provocation, on foot and mounted
  alike.

## Reproduction and mutation evidence

`Test-MountedAlpha2AttackPathHarness.ps1` compiles the ACTUAL production bridge, helpers, click route, dispatch and pair commands
against a facade that mirrors the installed engagement controller's `Tick` (refresh, forced requests, provocation loop, queue
clear), `TickUnit`, ranged roll handler, `UnitCombatState.AttackOfOpportunity` (gates and spending) and `UnitAttackOfOpportunity`.
Its switch `-WithoutRangedProvocationBridge` leaves every native call site unbound: the installed game without the repair. Both
builds run the same assertions; native's requests are recorded in order at the entry of `AttackOfOpportunity`.

| Run | Source | Result |
| --- | --- | --- |
| Baseline, sites unbound | main `c7073746` (detached worktree), this branch's template | 1,171 passed, 36 failed: main's 1,130 existing checks pass; of the 77 new behavior checks 41 pass and 36 fail |
| Repair bound | this branch | 1,223 passed, 0 failed (the 77 behavior checks and 16 checks of the bridge's own contract) |
| Mutation, sites unbound | this branch | 1,171 passed, 36 failed: the same 36 lines as the baseline; no other check fails |

The 36 failures are exactly the mounted cases whose enemy stands 0.5 m from the Horse's body (the band): the single shot (requests,
reaction count, the enemy's native spend), an enemy that is asked and refuses (spent, disabled, waiting on initiative), an immune
rider, three threateners, the three-arrow routine, coalesced rolls and two shooters in one tick, the rider struck down or disabled by
the reaction, real time, Stop and a new order after the first arrow, a native tick that throws before and after its queue clear,
a concealed Horse under a visible rider, and an enemy the rider remembers without counting it an enemy. The 41 that pass on main are the controls: every unmounted case, out of reach, an enemy
that cannot act, Point-Blank Master, an enemy pressed against the Horse, melee and Horse-only attacks, dismount, deaths and a
displaced rider before the tick, and the two other native provocations.

Lab files (`analysis-cache/mounted-ranged-aoo-20261209/`), final template: `r1-baseline-main-c7073746.log`,
`r1-mutation-unbound-worktree.log`, `r1-harness-bound.log`, each with its output directory and receipt; hashes are in
[the validation record](evidence/mounted-ranged-aoo-provocation/windows-validation.json). The first reproduction, before the review
corrections (62 behavior checks: 41 passed and 21 failed on main; `baseline-main-c7073746.log` `0cabfd16…f979`,
`mutation-unbound-worktree.log` `913c1bbf…fea0`), is kept beside them.

### Behaviors the mission lists

`MountedRangedProvocation` (MP) and `MountedRangedProvocationBinding` (MB) in the harness; `MountedRangedProvocationPolicyTests`
(PT) in the component tests; `Test-MountedRangedProvocationNativeContract.ps1` (NC) on the installed assembly.

| # | Behavior | Where |
| --- | --- | --- |
| 1 | Matched adjacent control, same result and cadence | MP: unmounted archer one request and reaction; mounted, both arrangements, the same requests for the same shot |
| 2 | The reaction targets the rider, never the Horse | MP: every request and reaction is the enemy's own, at the rider; Horse 0 |
| 3 | Out of reach | MP: 0.9 m and 5.6 m from the body, no request; the Horse's longer reach still follows through at 0.9 m; a rider placed 6 m from the saddle borrows nothing |
| 4 | Reaction unavailable | MP: spent, disabled, waiting on initiative (asked, refused by native's gate), unable to act (not asked); counter and cooldown unchanged; both arrangements and unmounted |
| 5 | Native exemption | MP: Point-Blank Master (never queued) and `ImmuneToAttackOfOpportunity` (asked, refused inside native), both arrangements and unmounted; a concealed Horse does not exempt a visible rider; MB: no sight, no memory, total concealment of the rider; NC: the flag's native writers |
| 6 | Deduplication | MP: pressed enemy, with one and with three reactions, one request and one reaction; PT |
| 7 | Multiple threateners | MP: three on foot, and two at the body plus one pressed mounted: same count, one request each, order asserted from native's requests; PT |
| 8 | Full or iterative routine | MP: three arrows on separate ticks (enemy with one reaction reacts once, with three reacts per arrow); two rolls in one tick; two shooters in one tick; each equal to its unmounted control |
| 9 | Rider survives | MP: rider's shot and one Horse follow-through complete, two Standards, no movement, warning or retired order |
| 10 | Rider disabled or killed by the reaction | MP: outcome identical to the same strike from an enemy native already asks (existing policy, not a new rule) |
| 11 | Mounted melee | MP control: no roll queued, no request |
| 12 | Horse natural attack | MP control (rider spent, Horse attacks alone); MP 2 |
| 13 | Unmounted controls | MP ranged and melee; MB: native's own collection object is returned |
| 14 | Both combat modes | MP real time: adjacent requests and reaction equal the unmounted real-time control, out of reach none, the Horse's own attacks unchanged |
| 15 | Both initiative arrangements | every mounted turn-based MP case |
| 16 | Cancellation and lifecycle | MP: Stop, new order, a native tick that throws inside its loop (native's retry, equal to the unmounted control) and after its queue clear (nothing inherited by a later provocation), dismount, enemy death, rider death, displaced rider; MB: lookup failure, replaced controller, new pair generation, reset, seam not wholly bound, failing log sink |
| 17 | PR #82 regressions | the 1,130 existing harness checks; MP 2 and 9 (adjacent: provoke, then follow-through); MP 3 (distant: no approach or attack) |

Limits: the harness and component tests run production members against a facade. Attack delivery, spending, death and movement
there are the facade's; they show the mod's decisions and the modelled native rules, not the game. The facade's attack command
keeps acting after its executor dies, so case 10 compares outcomes and does not show native interruption. The facade does not
model Confusion, the before-initiative exception, force-move, the Mobility check, untargetable units or the native reaction event,
and it advances an enemy's reaction command right after the engagement tick.

## Validation

See [the validation record](evidence/mounted-ranged-aoo-provocation/windows-validation.json) for commands, durations, counts and
log hashes. Budget `mounted-ranged-aoo-20261209`. Windows, installed Kingmaker 2.1.7b assemblies, pinned UMM 0.31.1 / Harmony12
compile references.

| Check | Source | Result |
| --- | --- | --- |
| `Test-Tiers.ps1 -Plan -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `b65d2100` | 4 steps selected: build, components, Validate-Source, the focused selection |
| `Test-Tiers.ps1 -Tier Fast -Focused Test-MmrAttackOrdersFocused.ps1` | `b65d2100` (first implementation) | `TIER FAST PASS=4 FAIL=0` in 4.84 min: build; components 1,610/0; Validate-Source 154/0; 15 of 15 focused children (attack-path harness 1,201/0; mounted ranged provocation native contract 31/0; lifecycle contract 116/0; presentation, Mounted Shield, Mounted Archery, selection, subscriber, localization and loader contracts) |
| Attack-path harness, after three assertions were tightened in self-review (test template only) | `11febee8` | bound 1,201/0; sites unbound 1,171/21 |

## Independent review

Developer self-review first, then a direct read-only Codex review of the pushed head (the owner's pattern since 2026-12-09; the
agent-review controller is not used). Briefs, results and event streams are in the lab under
`analysis-cache/mounted-ranged-aoo-20261209/codex-rNN/`.

Self-review before round 1 tightened three harness assertions (native's requests where an enemy cannot react or the shooter is
immune; no engagement written) and restored two unrelated lines of a planning document that a documentation edit had re-encoded.

### Round 1 (`ac9c4743`, codex-cli 0.174.0, gpt-6.2-astra, max effort, 16.2 min): CHANGES REQUIRED

All nine findings were accepted and corrected.

| Finding | Disposition |
| --- | --- |
| F1 (blocking). Native clears its queue before its last pass; a tick that throws there ran no postfix, so the record survived and a later non-ranged provocation of the rider would inherit the arrow's contribution. A skipped tick's postfix, or another controller's, cleared records wrongly | **Fixed.** The record now ends at native's own queue `Clear`, a third bound call site (`NativeProvocationQueueCleared`), for that controller only; the tick postfix is gone. Harness: a tick that throws after its clear, then another native provocation of the rider (nothing inherited); a tick that throws inside its loop (native's retry kept, equal to the unmounted control) |
| F2 (blocking). A rider the relationship still holds but a scene placed metres from the saddle could be struck from the Horse's location | **Fixed.** The contribution requires the rider's position inside the mount's body radius, at the roll and at the tick (`MountedRangedProvocationPolicy.Applies`). Harness: rider placed 6 m away between the arrow and the tick |
| F3 (blocking). A totally concealed Horse exempted a visible rider (the supplement was native's engagement of the mount) | **Fixed.** Candidates are the rider's remembered enemies that satisfy native's engagement terms for the rider, with reach measured to the mount's body by native's own `IsReach`; the mount's concealment plays no part. Harness: the Horse alone concealed, matched with the unmounted control |
| F4 (blocking). An earlier transpiler could change the cause (admit melee rolls) or the target (another closure local) and the seam still reported bound; a half-bound seam kept recording | **Fixed.** The roll handler must be the installed method whole (16 instructions, both guards, every branch target, no extra label or exception marker). The tick's loop body is verified from the closure's construction to native's `ForEach` (one local throughout, filled from the queue enumerator, the exact delegate, constructor and `ForEach`) with no label or exception boundary inside it, and the queue clear after it. The helpers act only when both methods are bound. Contract script: eighteen refused shapes, the joint rule, and the real transpile now compares labels and exception markers too |
| F5 (should-fix). A record could follow the rider into a replacement pair | **Fixed.** The record names the mount and the pair generation (`MountedPairGeneration`); both must match at the tick (`SamePair`). Dispose resets the bridge. Harness: a new generation, a reset |
| F6 (should-fix). Logging one rider's line could lose another rider's contribution, and a throwing exception logger could escape into native's loop | **Fixed.** Line formatting and both logger calls are contained and never throw; the line is closed before candidates are chosen. Harness: every logger call throws |
| F7 (should-fix). A later request for another cause could be credited to the shot's line; lines were unbounded and logged shots the repair added nobody to | **Fixed.** Only answers in the shot's own frame are recorded and a stale line is closed first; a line is logged only when the repair added candidates; at most 200 lines a session. Harness: a forced reaction in the frame after a faulted tick; the cap; no line for a pressed-only threatener |
| F8 (should-fix). The harness could not detect a reversed request order; the handoff promised a refusal line per later arrow although native coalesces rolls within a tick | **Fixed.** The facade records every request at `AttackOfOpportunity` entry; the three-threatener case asserts that order with the pressed enemy last in the fixture; new cases for two rolls in one tick and two shooters in one tick against unmounted controls. The playtest wording is corrected |
| F9 (should-fix). The unbound build skipped the request assertions; the unbound script could exit 0 after a crash | **Fixed.** The same assertions run in both builds (the unbound failures rose from 21 to 36); the unbound run requires a non-empty run, the program's own total line and an exit code consistent with its failures |

Developer review of the corrections before round 2 found one more exactness gap and closed it: the candidates are drawn from every
unit the rider remembers (`Memory.UnitsList`), not only those its group counts as enemies, because native's request requires only the
target's memory of its attacker. Harness: an enemy with one-sided hostility, matched with the unmounted control.

Codex's coverage notes are answered by the same cases: displaced rider, Horse-only concealment, request order, same-tick rolls, both
arrangements for the unavailable and exempt cases, the real-time Horse's attacks, a tick fault after the clear, a new pair
generation and a reset. Its remarks on what the facade omits are in the limits above.

## Native gameplay evidence: BLOCKED (no fixture on this machine)

Every combat scenario of the guarded launcher needs the qualified disposable Working fixture
(`runtime-state/fixture-qualification.json`). This machine has none, no `KMC_AUTOMATION_BASELINE` and no KMC Working save; the saves
present belong to other projects and to the owner. Nothing was done to work around it. A startup smoke proves loading only.

Native rows this change needs when a fixture exists, none run: turn-based and real-time bow shot with a melee enemy holding a
reaction at the Horse's body (reaction on the rider, then the Horse's follow-through), capturing the enemy's actual attack rule,
executor, target and reaction spend; the same pressed against the Horse (one reaction); outside the enemy's reach; enemy's reaction
spent; a rider with Point-Blank Master; a full attack and Manyshot against an enemy with one and with several reactions (rolls,
requests and reactions in order); a rider interrupted or killed by the reaction; mounted sword and Horse-only controls; unmounted
archer control.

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
5. **Reaction spent.** With a full attack of two or more arrows, an enemy with one reaction answers once, as in step 1. A trace line
   for a later arrow, when there is one, reads `refused` for that enemy (arrows that resolve in the same instant share one line).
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
| Threat discovery, the request, the target and native's answer | `Mounted ranged provocation: rider=…; mount=…; weapon=…; reactionTarget=rider; riderThreateners=[…]; mountBodyThreateners=[<enemy>:accepted]` |
| Reaction refused by native (step 5) | the same line with `<enemy>:refused` |
| Native exemption, nobody in reach, or only an enemy native already asks (steps 6, 7; an enemy pressed against the Horse) | no `Mounted ranged provocation:` line between the RiderRanged lines: the repair added nobody. The game's combat log still shows any reaction native made by itself |
| The Horse's follow-through | `Mounted combat command terminal: action=MountPrimaryNatural …` after the rider's terminal |

Please send the log if step 2 differs from step 1 in either direction, or if the Horse stops following through.
