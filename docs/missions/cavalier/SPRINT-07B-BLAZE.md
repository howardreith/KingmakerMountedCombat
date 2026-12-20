# Sprint 07B · Foolhardy Rush, Daunting Success, Blaze of Glory

Order of the Flame, levels 2, 8 and 15. Offline draft; nothing here has run in the game. Sources: `Domain/CavalierFlameRules.cs`, `Integration/CavalierBlaze.cs`, blueprints in `Integration/CavalierFlame.cs`; `MountedCombatDefensePolicy` / `MountedCombatDefenseService` gained the shared immediate action. Gate: `Test-CavalierBlaze.ps1`. No Harmony patch was added.

## Once per combat

Each of the three abilities holds one native ability resource of one use, renewed by `CavalierCombatUse`, the same component as For the King of Order of the Lion: at the end of the party's combat, and when the owner joins a combat the party was not yet in. The second case covers a cavalier who was inactive when the fight ended. The engine saves the amounts. A load, a mode change, reinforcements, a late or repeated join or his own death and revival renew nothing.

Foolhardy Rush's use is spent by the first initiative roll, whatever the die. The Rush itself ends with the party's combat, and the first roll of a new fight removes a Rush left from an earlier one.

## Contract map

| ID | Behavior and native contract | Offline evidence | Needs the game |
| --- | --- | --- | --- |
| C07B-1 die | `IUnitInitiativeHandler` delivers `RuleInitiativeRoll`; the natural die is `D20`, the total is never read. `IsOverriden` marks a repeated known result. Only the first roll of a fight counts. | natural 10 with total 30, natural 11 with total 6, rejoin, repeated callback, new enemy, mode change, death, next fight | the roll in a paired fight, both initiative arrangements |
| C07B-1 defense | `RuleCheckTargetFlatFooted` joins its causes with "or". `IgnoreVisibility` waives two of them together: waiting to act, and not having noticed the attacker. It is set only while he waits and has noticed the attacker, so exactly the waiting goes. | the genuine rule with each other cause: unseen attacker, total concealment, stunned, helpless, lost Dexterity, forced, surprised | sneak attack and Armor Class in the log |
| C07B-1 speed | +10 on the native `Speed` stat of the unit that moves. The first move is the first walk along a path of the mover's own (`UnitMovementAgent.IsReallyMoving`), read every frame; it is over when the mover stops, more than 0.3 m on. No command event is needed, since a mounted approach is stopped silently at striking distance. A push (`UnitPartForceMove`) moves the unit without a path and does not count. Movement he does not choose has an ordinary path, so it is read from the engine's own marks on the cavalier or his mover: `State.IsPanicked` (flight from fear) and `PreventDirectControl` (confusion, attack the nearest, a changed side). While either stands, the Rush's bonus is off, nothing counts as its first move and forced commands do not end its defense in real time; the deadline runs on and Blaze stays. | on foot, mounted once on the mount, push, approach without any event, second move in the turn, fear and confusion on foot, on the mount and on the rider in both modes with recovery, the deadline and Blaze, dismount before and during the move, unused window in both modes, save during the move | the length of the first move and the predicted path |
| C07B-2 | `RuleAttackWithWeapon` after it is complete: confirmed, hit, melee, his own. A touch spell rolls without a weapon attack (`AbilityDeliverTouch`); its roll is read from the delivery's attack data when the engine has applied the ability's effect (`IApplyAbilityEffectHandler.OnAbilityEffectApplied`). A roll that belongs to a weapon attack is left to that attack, and a projectile is no melee attack. `TrySpendImmediate` charges this turn's swift, borrows the next (the same "owed" buff) or starts the real-time cooldown and the saved six-second window. A running window or debt refuses another immediate action, and a window still running at the first turn-based preparation is charged there. So while a real-time window runs, the Mounted Combat feat is refused as well; in turn-based play its once-per-round use is untouched. The action is the native `Demoralize` of the Persuasion ability, run once per foe. | 128 budget combinations; touch: confirmed, unconfirmed, ranged, shot, an ally's, carried by a weapon attack, off his turn, felling the mark; real time to turn-based with a running window; a ferocious foe at -2; mounted and dismounted reach with unequal bodies; toggle off, no foe, spent swift, owed swift, off-turn debt charged at the next preparation, failed check, immunity, mount, mirror image, ranged, the same blow felling the mark | the skill checks, the log, real fear immunity |
| C07B-3 use and speed | Standard action, `max(1, C)` rounds of native buff duration, +10 on the mover, followed every frame while the pair changes. The modifier is off the mount while a save is written. | Charisma 6, 10, 12, 18; once per fight; mount, dismount, expiry, death, mid-buff reload | a real save mid-buff |
| C07B-3 charge | `RuleCalculateAttackBonus` inside the first melee `IsCharge` roll: +2 beside the stock +2. Cavalier's Charge has already decided before that rule is triggered; when it raised the roll, Blaze adds nothing. | +4 on foot without a mount; +4 mounted, where the real Cavalier's Charge scope and call site qualify the attack first; follow-up, ordinary attack, attack of opportunity, morale beside it | one charge on foot and one mounted in the log |
| C07B-3 terrain | see below | range 100 / 50 / 120 feet, 15 feet at 7.5 feet of speed, the 5-foot floor, ordinary speed still halved, another animal, dismount | a real difficult-terrain area |

## Difficult terrain in this engine

- It is a unit condition (`UnitCondition.DifficultTerrain`), applied by area effects. Its one mechanical effect is that `UnitEntityData.CalculateSpeedModifier` halves the unit's speed. There is no path or navmesh cost.
- **Mounted charge.** Range and pace come from the mount's `CombatSpeedMps`, so a mount standing in it charges half as far and half as fast, and its range is read again before every repath. With Blaze of Glory that one halving is left out at those two places and nowhere else: the speed is recomputed from the stat and the native modifier, and the native 5-foot floor is applied last. An ordinary chase keeps its native speed and time allowance. The straight line, footprint, landing and minimum range checks are untouched.
- **Charge on foot.** The stock Charge ability refuses to start while its user has the condition (`AbilityRequirementHasCondition`), and a charge that merely crosses it already keeps its full pace. No movement cost is left to ignore. The refusal to start is a native admission rule, not a cost; it stays, and the description says so. **Lifting it would be an owner decision.**
- Weather slows everyone and is not difficult terrain; it stays.

## Decisions

- **Surprised** is its own cause of being flat-footed, not "waiting to act"; the Rush does not cover it.
- An attack of opportunity is not the first action. In real time the rider's first own command ends the defense; in turn-based combat his first turn does.
- Daunting Success includes the struck foe while it still stands. A foe the same blow brought to 0 is not asked.
- Follow-up attacks of a charge keep the stock +2, as for Cavalier's Charge.
- Rush and Blaze are different abilities; on the same first move both +10 apply.
- With a Charisma modifier of 0 or 1 in turn-based combat, Blaze ends at the start of his next turn, as native one-round buffs do. The standard action excludes a charge in the same turn, so such a cavalier gets only the speed. This follows from the charter's numbers.

## Places where native timing could differ

1. Mounted in turn-based combat, the mount's allowance must be read from its speed during its own activation, with the bonus already on it.
2. A real-time approach broken off by a new order counts as the first move if the unit has moved more than 0.3 m and stands for a frame. A new order given while it walks continues the same move.
3. The frame between mounting or dismounting and the next update still shows the bonus on the previous mover.
4. Neither the party-combat-ended event nor a join before the party is in combat may be raised while a fight is being restored; either would renew the three uses (the same condition as For the King).
5. Panic and withheld control are read once a frame, so the first frame of a flight can still have the Rush's speed.
6. Line of sight for "can see him" is the native cached `HasLOS` of the foe.

## Review round 1 (Codex)

B1 was corrected before this round; its proof now runs the real qualification decision. B2 (pushes and silent approach stops), B3 (stale Rush and missed combat end), B4 (a real-time reaction paid again in turn-based play), B6 (the 5-foot floor) and B7 (the ordinary chase) are confirmed and corrected as described above. B5 came with the shared target test of 07A and has its own tests here. `MountedCombatDefensePolicy` and `MountedCombatDefenseService` are exactly the Order of the Paw branch's version (`6c826a0a`), which owns them. Open there: in turn-based combat an expired native buff stays until its owner's turn, so a real-time window whose six seconds are over is still charged at that turn.

## Review round 2 (Codex)

B2 was incomplete: flight from fear had the bonus and used it up. Corrected as described above, for every loss of control the engine marks. Two tests were strengthened: a reload now also writes and reads the native resource collection, and the charge on foot has no mount.

## Review round 3 (Codex)

The turn-based runs of the interrupted and mounted forced-movement cases had fallen back to real time. Each now sets its mode after the reset, runs in the cavalier's own turn and checks the mode and turn held by the window, then the recovered move. No product change was needed. The unpaid swift window across a mode change is corrected in the shared budget on the Order of the Paw branch.

## Review round 4 (Codex)

Confirmed: a touch spell's critical hit did nothing. Corrected as described above, through the same conditions and costs as a weapon attack. The other Flame conditions were read for the same gap. The personal kill uses the damage rule's roll and includes touch spells; the Armor Class penalty and the flat-footed check apply to every attack roll. Glorious damage is part of weapon damage, as the ordinary Challenge's, and the charge bonus needs a charge's weapon attack. Nothing else was changed.

## Evidence that the gate bites

Each of these fails named checks: the noticed-attacker condition, the walking test, the end of the first move, its state in a save, its one use across a dismount, the end of the Rush with the fight, the removal of a stale Rush, the renewal on joining, the real-time window in the immediate action (setting it, refusing on it), the 5-foot floor, the ordinary chase allowance, the Cavalier's Charge exclusion, ferocious foes and the mount's body; and for forced movement its speed, its distance, each of the two marks, the rider, the mount, the defense and Blaze's exemption, and ignoring it in turn-based play alone or in real time alone; and for touch spells the reaction itself, its timing after the damage, whose roll it is, the carrying weapon attack and the projectile.

## A patch that does not fit

This order has no Harmony patch of its own, so nothing here can stop Mounted Combat or be left out. The rule for the patches of the class and the other orders is in `SPRINT-04B-SUPREME.md`.
