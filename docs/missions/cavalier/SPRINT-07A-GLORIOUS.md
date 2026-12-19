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
| C07A-1 | Native announces each `RuleDealDamage` through `IDamageHandler` right after applying it. The blow of his own `AttackRoll` that takes his live mark from positive to 0 or fewer hit points decides once, there: the mark closes, the foes are captured, the offer stands. Captured and taken are only foes that are hostile, visible, in combat, natively targetable (`UnitCommand.CommandTargetUntargetable`), staying conscious at the next life tick (Ferocity included) and within 15 feet plus both bodies, measured from him or from the mount he rides. Real time: six seconds of `Player.GameTime` (native buff end time). Turn-based: `ITurnBasedModeHandler.HandleTurnStarted`, read against `CombatController.CurrentTurn`, because a native buff would end at the start of his turn. | capture set and its edges, unconscious and ferocious foes, nested damage in both orders, appearing summon, mounted body, own and off-turn kills, pause, every turn step, delay, both mode switches | the native distance on a large mount; turn events in a real fight |
| C07A-2 | `CavalierChallengeService.Begin`, the engine's swift cooldown, no resource component. +2n morale is added to `AdditionalDamage` inside `RuleCalculateWeaponStats` of the one attack on the mark; `RuleCalculateAC` adds -2n. | L5 and n = 0 to 5: +5/+7/+9/+11/+13/+15, Armor Class -2n against the mark and -2-2n against others; ranged and bystander; morale overlap; an attack nested in the felling strike gets none of it and no penalty is left | the cast, the action bar, the combat log totals, a real Cleaving Finish |
| C07A-3 | Mount, ally, second cavalier, lingering areas and damage, the splash of a thrown weapon (direct hit, splash of a hit, splash of a miss, an ally's splash), scripted death, no alternative, the damage and life announcements replayed before and after the continuation; failed cast; decline, expiry, paid restart, combat end, area change, respec. `UnitUseAbility.ShouldBeInterrupted` now also covers the continuation, so a target lost before the act costs no swift action. | one case each | the same in play |
| C07A-4 | The saved fields and the native end time, written and read with the game's own save settings and native `Fact.PreSave` / `PostLoad` order. | both modes, then the remaining window; an active chain discarded; an offer without targets discarded; a save during the turn and one after a delay, each followed by the delay | a real save and cold load in both modes |

## Decisions

- **Personal** means damage that carries an attack roll of his own, melee or ranged. The splash of his own attack is included: the engine hands the roll of a thrown flask to the damage on every creature around the target, after a miss too (`AbilityExecutionProcess.ApplyEffect`, `ContextActionDealDamage`), so a mark felled that way is his. Damage over time and effects without an attack roll, lingering areas among them, are treated as the charter's ambiguous source. Whatever is dealt after his blow, by him or anyone else, changes nothing; damage nested in it counts first.
- **Ferocity.** A marked foe that fights on below 0 hit points was still brought from positive to 0 or below: that blow closes the mark and gives the offer. The foe itself is never an alternative, finishing it is no second drop, and he may challenge it again with a daily use.
- **Window modes.** A window captured in real time is always six seconds, whatever the mode later. One captured in turn-based play falls back to six seconds from the drop when that mode is left, and never becomes turn-based again.
- **Delay.** A turn he delays has not ended; the window closes after the resumed turn.
- A foe hidden, out of range or not in the fight at the drop never becomes eligible later.
- -2n applies to Armor Class against everyone, himself excepted.

## Places where native timing could differ

1. The mark closes at the blow, one life tick before the foe is dead or unconscious. `CavalierChallengeLedger.MarkedTargetKilled` therefore no longer names him as a marking killer for a foe of the Flame; nothing in the product reads it.
2. `CurrentTurn` at `HandleTurnStarted`: the mount's preparation must still report the rider's turn (read in `CompletePairedPreparation`, not observed).
3. A delayed turn must keep `TurnStatus.Delayed` on the turn object seen at its start. `NativeCombatTurnPersistence.Restore` hands the rebuilt object to an entered window; a delay already taken is saved as a flag.
4. The party-combat-ended event must not be raised while a fight is being restored, or the saved offer is lost (safe, but worth observing).

## Review round 1 (Codex)

A1 later or nested damage, A2 leak into nested attacks, A3 untargetable foes, A4 reload before a delay, and the vacuous duplicate test: all confirmed against the native code and corrected as described above. The shared reach test now also serves Order of the Shroud's adjacency (`CavalierShroud.FromSpaceOf`). The ordinary Challenge bonus has the same nested-attack leak; it is corrected separately on the Cockatrice branch.

## Review round 2 (Codex)

Accepted. The earlier claim that areas never count was wrong for the splash of his own attack. The lead decided to keep that behavior (the charter allows it); the record, the rule's comment and the description now say so, and the splash cases run the engine's own effect step with one shared roll.

## Evidence that the gate bites

Each of these fails named checks: the attack-roll condition, the mode-change deadline, the clearing on a new mark, a saved turn flag, the hit points kept between nested rules, closing the mark at the blow, excluding the fallen foe, native targetability, the mount's body, the statistics scope of the damage, the rebuilt turn, the saved delay, and each narrower reading of the shared roll (only a hit, only its main target, anyone's).

## A patch that does not fit

This order has no Harmony patch of its own, so nothing here can stop Mounted Combat or be left out. The rule for the patches of the class and the other orders is in `SPRINT-04B-SUPREME.md`.
