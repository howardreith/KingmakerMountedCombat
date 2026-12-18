# Sprint 07B · Foolhardy Rush, Daunting Success, Blaze of Glory

Order of the Flame, levels 2, 8 and 15. Offline draft; nothing here has run in the game. Sources: `Domain/CavalierFlameRules.cs`, `Integration/CavalierBlaze.cs`, blueprints in `Integration/CavalierFlame.cs`; `MountedCombatDefensePolicy` / `MountedCombatDefenseService` gained the shared immediate action. Gate: `Test-CavalierBlaze.ps1`. No Harmony patch was added.

## Once per combat

One hidden permanent buff on the cavalier holds three saved flags: initiative rolled, Daunting Success used, Blaze of Glory used. The party-combat-ended event removes it. A load, a mode change, reinforcements or his own death and revival leave it.

## Contract map

| ID | Behavior and native contract | Offline evidence | Needs the game |
| --- | --- | --- | --- |
| C07B-1 die | `IUnitInitiativeHandler` delivers `RuleInitiativeRoll`; the natural die is `D20`, the total is never read. `IsOverriden` marks a repeated known result. Only the first roll of a fight counts. | natural 10 with total 30, natural 11 with total 6, rejoin, repeated callback, new enemy, mode change, death, next fight | the roll in a paired fight, both initiative arrangements |
| C07B-1 defense | `RuleCheckTargetFlatFooted` joins its causes with "or". `IgnoreVisibility` waives two of them together: waiting to act, and not having noticed the attacker. It is set only while he waits and has noticed the attacker, so exactly the waiting goes. | the genuine rule with each other cause: unseen attacker, total concealment, stunned, helpless, lost Dexterity, forced, surprised | sneak attack and Armor Class in the log |
| C07B-1 speed | +10 on the native `Speed` stat of the unit that moves. A native command walks its unit first and starts afterwards, so the first move is recognized by displacement at the next `IUnitCommandStartHandler` / `IUnitCommandEndHandler` event of that unit. | on foot, mounted once on the mount, dismount, unused window in both modes | the length of the first move and the predicted path |
| C07B-2 | `RuleAttackWithWeapon` after it is complete: confirmed, hit, melee, his own. `TrySpendImmediate` charges this turn's swift, borrows the next (the same "owed" buff) or starts the real-time cooldown; the Mounted Combat feat's own once-per-round use is untouched. The action is the native `Demoralize` of the Persuasion ability, run once per foe. | 128 budget combinations; toggle off, no foe, spent swift, owed swift, off-turn debt charged at the next preparation, failed check, immunity, mount, mirror image, ranged, the same blow felling the mark | the skill checks, the log, real fear immunity |
| C07B-3 use and speed | Standard action, `max(1, C)` rounds of native buff duration, +10 on the mover, followed every frame while the pair changes. The modifier is off the mount while a save is written. | Charisma 6, 10, 12, 18; once per fight; mount, dismount, expiry, death, mid-buff reload | a real save mid-buff |
| C07B-3 charge | `RuleCalculateAttackBonus` inside the first melee `IsCharge` roll: +2 beside the stock +2. Cavalier's Charge has already decided before that rule is triggered; when it raised the roll, Blaze adds nothing. | +4 on foot, +4 mounted, follow-up, ordinary attack, attack of opportunity, morale beside it | one charge on foot and one mounted in the log |
| C07B-3 terrain | see below | range 100 / 50 / 120 feet, ordinary speed still halved, another animal, dismount | a real difficult-terrain area |

## Difficult terrain in this engine

- It is a unit condition (`UnitCondition.DifficultTerrain`), applied by area effects. Its one mechanical effect is that `UnitEntityData.CalculateSpeedModifier` halves the unit's speed. There is no path or navmesh cost.
- **Mounted charge.** Range, pace and time allowance come from the mount's `CombatSpeedMps`, so a mount standing in it charges half as far and half as fast, and its range is read again before every repath. With Blaze of Glory that one halving is undone at those three places and nowhere else. The straight line, footprint, landing and minimum range checks are untouched.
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
2. A real-time approach broken off by a new order counts as the first move if the unit has moved more than 0.3 m.
3. The frame between mounting or dismounting and the next update still shows the bonus on the previous mover.
4. The party-combat-ended event must not be raised while a fight is being restored; it would give the three uses back.
5. Line of sight for "can see him" is the native cached `HasLOS` of the foe.

## Evidence that the gate bites

Dropping the noticed-attacker condition, the Cavalier's Charge exclusion, or the saved Blaze flag each fails named checks.
