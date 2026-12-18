# Sprint 07A · Glorious Challenge

Order of the Flame, level 1. Offline draft; nothing here has run in the game. Sources: `Domain/CavalierFlameRules.cs` (pure rules), `Integration/CavalierGlorious.cs` (behavior), `Integration/CavalierFlame.cs` (blueprints). Gate: `Test-CavalierGlorious.ps1`.

## States

| State | Where it is held | Saved |
| --- | --- | --- |
| Idle | nothing | - |
| Active, n = 0 | the ordinary Challenge mark alone | the mark is invalidated by a load, as since 02A |
| Active, n of 1 or more | the mark, and a buff on the cavalier holding n and bound to that exact mark | not saved; a load discards it with the mark |
| Pending | one buff on the cavalier: prior count, identities of the captured foes, mode, whether his next turn has begun; the native end time | yes, as native saved component fields |

The continuation is its own native swift ability without a resource. It is hidden and unavailable unless an offer stands.

**A load during an active mark ends the chain.** The 02A contract invalidates every restored mark at `PostLoad`. The count and its Armor Class penalty go with it; the spent daily use is not refunded. A pending offer has no mark and is restored with its remaining time.

## Contract map

| ID | Behavior and native contract | Offline evidence | Needs the game |
| --- | --- | --- | --- |
| C07A-1 | `RuleDealDamage` (initiator handler) with his own `AttackRoll` took his live mark from positive to 0 or fewer hit points. The foes are captured there: `IsEnemy`, `IsVisibleForPlayer`, conscious, in combat, `DistanceTo` at most 15 feet plus both `Corpulence`. The offer follows at `IUnitLifeStateChanged` of the same foe, dead or unconscious. Real time: six seconds of `Player.GameTime` (native buff end time). Turn-based: `ITurnBasedModeHandler.HandleTurnStarted`, read against `CombatController.CurrentTurn`, because a native buff would end at the start of his turn. | capture set and its edges, unconscious foe, own and off-turn kills, pause, every turn step, delay, both mode switches | the real order of damage, life tick and turn events; the native distance on a large mount |
| C07A-2 | `CavalierChallengeService.Begin`, the engine's swift cooldown, no resource component. `RuleAttackWithWeapon` adds 2n morale to `AdditionalDamage`; `RuleCalculateAC` adds -2n. | L5 and n = 0 to 5: +5/+7/+9/+11/+13/+15, Armor Class -2n against the mark and -2-2n against others; ranged and bystander; morale overlap | the cast, the action bar, the combat log totals |
| C07A-3 | Mount, ally, second cavalier, areas, lingering damage, scripted death, no alternative, duplicate events; failed cast; decline, expiry, paid restart, combat end, area change, respec. `UnitUseAbility.ShouldBeInterrupted` now also covers the continuation, so a target lost before the act costs no swift action. | one case each | the same in play |
| C07A-4 | The four saved fields and the native end time, written and read with the game's own save settings and native `Fact.PreSave` / `PostLoad` order. | both modes, then the remaining window; an active chain discarded; an offer without targets discarded | a real save and cold load in both modes |

## Decisions

- **Personal** means an attack roll of his own, melee or ranged. Damage over time, areas and effects without an attack roll are treated as the charter's ambiguous source. His own extra damage after the blow keeps the offer; anyone else's damage before the foe falls voids it.
- **Ferocity.** A foe that fights on below 0 hit points has not fallen: the mark stays and no offer appears until it falls, and only if he dealt the last damage.
- **Window modes.** A window captured in real time is always six seconds, whatever the mode later. One captured in turn-based play falls back to six seconds from the drop when that mode is left, and never becomes turn-based again.
- **Delay.** A turn he delays has not ended; the window closes after the resumed turn.
- A foe hidden, out of range or not in the fight at the drop never becomes eligible later.
- -2n applies to Armor Class against everyone, himself excepted.

## Places where native timing could differ

1. The life state follows the damage at the next `UnitLifeController` tick. For that frame the old mark and its adjustments still stand.
2. `CurrentTurn` at `HandleTurnStarted`: the mount's preparation must still report the rider's turn (read in `CompletePairedPreparation`, not observed).
3. A delayed turn must keep `TurnStatus.Delayed` on the turn object seen at its start.
4. The party-combat-ended event must not be raised while a fight is being restored, or the saved offer is lost (safe, but worth observing).

## Evidence that the gate bites

Dropping the attack-roll condition, the mode-change deadline, the clearing on a new mark, or the saved turn flag each fails named checks.
