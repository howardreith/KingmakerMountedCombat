# The mounted rider's full attack (turn-based)

Repair for a player's report against 0.2.24, "While mounted the player doesn't use all their melee attacks". Branch
`codex/rider-full-attack`, from main `0633c8f3`. **Proven offline only. None of this has been run in the game.** The checklist is
at the end.

## The rule

The owner decided on 23 December 2026 to follow the tabletop rule:

> The rider makes one melee attack after the horse moves more than 5 feet, including when you move it separately.

Otherwise the rider makes its full attack by default. A rider with only one action, as in a surprise round, makes one attack.
Archers keep their full attack while the horse moves.

Two further decisions of 24 December 2026, both following Wrath of the Righteous ([basis](#what-wrath-does)):

- **The horse's short ride up to the enemy is a five-foot step**, as for a character on foot. It costs no Move, nobody may attack the horse
  or the rider for leaving their reach, and the horse keeps its own full attack. After a step the horse cannot ride on that turn.
- **The horse may still ride on after the rider's full attack**, if it did not step.

**"5 feet" is the game's own five-foot step, which is 7.5 feet (2.286 m).** On foot the game lets a character step that far and
still make a full attack, so the mounted rider gets the same distance.

| Situation, with a full round and more than one attack | Cursor on hover | Rider's attack | The horse |
| --- | --- | --- | --- |
| A. Enemy in the rider's own reach, measured from the horse; horse has not moved | Full | Full. Already so before. | Stands |
| B. Enemy in the pair's reach but outside the rider's own | Full | Full. **Was one attack.** | Stands |
| C. Enemy within a step of the rider's own reach | Full | Full. **Was one attack.** | Steps, and keeps its full attack. **Was a ride.** |
| C at its far edge: the last 0.4 m or so of a step from the pair's reach | Full | Full. **Was one attack.** | Rides, and makes one attack |
| D. Enemy farther away | Single | One attack. A right-click cannot select Full here, as on foot. | Rides, and makes one attack |
| Horse moved more than a step earlier in the turn | Single | One attack. **Was full.** | As it moved |
| Horse stepped, or moved no more than a step in all | Full | Full | As it moved |
| Player chose Single with a right-click | Single | One attack | Steps or rides, as the player chose. If the pointer leaves the enemy and returns, it rides: the game forgets the step, on foot too. |
| Player chose Full with a right-click, then hovers an enemy as in D | Single, and Full again on an enemy near enough | One attack in D, full on the near one. **The choice was lost when the pointer left the enemy.** | As in C or D |
| Rider's Move is spent, a surprise round, or one attack by right | Single | One attack | Steps when near enough, otherwise rides |

Travel already made and travel still needed are added together. A charge keeps its own single attack.

## Cause

Read from the installed game's assembly. The sequence is an inference from that reading; the player's log cannot show it.

- **The game's rule.** On hover, `TurnController.UpdateSmartCursorVariants` picks the first allowed entry of a fixed list. A full
  attack is in that list only together with a five-foot step, ahead of every single attack. It is allowed when the unit has a
  full round, more than one attack, and a path no longer than a step. So the default for a character on foot is the full attack
  in reach or within a step, and one attack beyond that. `m_SmartCursorChangedManually`, set only by the player's right-click,
  stops this choice for the rest of the turn.
- **What went wrong for a rider.** Full was chosen first, and then withdrawn. After the choice,
  `PathVisualizer.UpdateActionStatesFromPath` writes the cost of the hovered path into the *rider's* actions, although the horse
  pays it. The game finds the rider unable to afford both a Move and a full attack and lowers the mode to a single attack. The
  entry in the list stays the same, so the game sees no change and never raises the mode again.
- **Why it happened next to the enemy too.** The game measures the path to the rider's own reach, 2.5096 m in the report. The pair
  strikes from the horse's size, 2.9096 m. Between the two, the game saw a path the horse never needs to ride.
- **Was Full ever the default?** Yes, inside the rider's own reach. In cases B and C no released version was found in which it was.
- **The F3 game run of 6 November fits this.** There Full came only after two right-clicks, with the rider 1.53 m from the enemy. The
  scenario puts the horse at both bodies' size plus 0.4 m, about 1.8 m, and the game measures the path from the horse. The rider's own
  reach was about 1.6 m, so this was case B. The horse's distance was not recorded, so this is an inference.
- **The two turns quoted from the player's log are different cases.** At line 11489 the game accepted the click itself, so its hover had
  chosen an attack: the withdrawal above explains the single attack. At line 11505 the game dropped the click (`AdmitInRange`,
  `mountGrantedMetres=30.48`) and KMC accepted it.
- **A second cause, for dropped clicks.** The game drops a click when it has no completed path to the enemy, or when the path ends
  outside the rider's reach. Without any path its hover code fails before it chooses an attack, and a turn starts on a single attack. So an
  accepted click then made one attack beside the enemy. A path that merely ends short does not do this: an entry is chosen from the
  distances. Whether line 11505 had no path cannot be read from the log.
- **If one attack is still made in reach**, a log line with `mode=SingleAttack; manual=False; hasFullRound=True;
  restrictedByHorseTravel=False` and an estimate above 1 would mean a cause not found here. Please report it.
- **The other gate.** `UnitCombatState.IsFullAttackRestrictedBecauseOfMoveAction` also gives one attack when the rider's own Move is
  spent or restricted. The horse's travel never counted there, so a separate move followed by an attack allowed a full attack.

## Change

The game still plans every attack and pays every cost. No cooldown, attack list or restriction is written.

- `Domain/MountedRiderFullAttackPolicy.cs` holds the rule. `Integration/PairedRiderFullAttack.cs` reads the live values.
- `IsFullAttackRestrictedBecauseOfMoveAction` also answers yes for the mounted melee rider once the horse has moved farther than a
  step in the pair's turn. The game asks this when the strike starts, after the approach, so the travel is complete by then. The
  rule covers an automatic rider too.
- `UpdateSmartCursorVariants` receives the distance the *pair* must travel, plus the travel already made when the sum is more than
  a step.
- The hovered path's cost is no longer written into the rider's actions while the rider previews a melee attack.
- The horse's travel is measured as the distance it really moved. After a load in mid-turn it is estimated from the time it moved.
- Up to 0.25 m beyond the step is accepted for travel already made, because the horse stops slightly inside its reach. At a low frame
  rate or a higher turn speed this is the length of the last movement tick, 0.5 m at most.
- KMC sets the mode itself in two places. For a Full that the player chose with a right-click, it becomes Single over an enemy that
  is too far and Full again over one that is near enough; the game alone forgets the choice when the pointer leaves the enemy. And when
  KMC accepts a click for which the game had chosen no attack, it sets the game's own default by the same rule. A Single that the
  player chose is never replaced.
- When the game offers the attack with a five-foot step, its path ends in the rider's reach of that enemy (the game's own question before
  it accepts a click) and fits in what is left of the horse's step, the horse takes the step limit until the order ends. The game's own
  step rules then apply to the horse. The path on the ground is drawn again to match. When the way is blocked the game keeps an older
  path, which leads elsewhere: then the cursor offers no step. If the way the horse is really given needs more than the step that was offered,
  the order is refused before anybody moves or pays, and the cursor offers the ride ([details](STEP-PREVIEW-AND-EXECUTION.md)).
- During any five-foot step of the horse, ordered in whichever way, the rider's turn carries the game's own mark that a step does not
  provoke for leaving reach, and for one tick more, because the seat follows the horse a tick later. Before, only the horse was covered:
  an enemy that lost reach of the rider could attack the rider.
- While the rider has an attack or ability order, the limit that the hovered enemy left on the rider's turn is not taken for the player's
  choice of movement on the ground.

## Unchanged

A character on foot; ranged riders; touch attacks; the attack after a Spell Combat spell, which the game plans in full for the mounted order; the Primary Attack command; Mounted Charge and the
horse's single attack after it; the horse's default attack mode; attacks ordered with the horse selected; the horse's unused Move after
the rider's full attack; and real time, where the game does not limit a full attack after walking.

## What Wrath does

Read from this repository's notes on Wrath 2.7.0 ([comparison](FINALIZE-F3-RULES-COMPARISON.md), `planning/WOTR-SHARED-TURN-MAP.md`). Wrath
itself is not installed on this computer, so it was not read again.

- Rider and mount have separate action budgets, and a rider's full attack uses none of the mount's movement. So riding on afterwards is allowed.
- Wrath counts five-foot-step distance and time for each unit, evaluates it on the mount, and allows no ordinary movement after a step.
- **Wrath is looser than the owner's rule in one respect:** it also offers a full attack after the mount has *ridden* to the enemy. The owner's
  rule of 23 December stands for movement before the attack.

## Limits and open questions

- **Spellstrike** with a charge already held is an ordinary melee attack, so the rule applies to it.
- **The cost of the ride is not shown while an enemy is hovered.** The panel shows the rider's actions then. It used to show the ride as
  the rider's own Move, which was wrong and caused the bug. The path line on the ground is still drawn.
- **An unhelpful cursor in case B when the horse has no movement left**, for example after a whole five-foot step. The game treats the enemy
  as out of range and marks the cursor so. The click still works and the attack is full. This was so before.
- **No path yet.** If a click comes before the game has any path, the cursor may still show one attack although the rider makes all of them.
  A horse that must still approach then rides instead of stepping.
- **To ride on after a short approach**, right-click to the move with one attack before clicking. A step ends the horse's movement.
- **The far edge of case C.** The game draws the path to the rider's own, shorter reach, so in the last 0.4 m or so that path is longer than a
  step and the horse rides. The rider's attack is still full.
- **A detour.** If the approach has to go around something the preview did not show and rides more than a step, the cursor can show
  Full and the rider makes one attack. The log line names the reason.
- **A step may stay on the ground cursor after a single attack.** *Reproduced and repaired after 0.3.9 ([details](STEP-PREVIEW-AND-EXECUTION.md)).* Found by reading: if the pointer crosses another unit during
  the attack and then returns to the ground, the horse's preview may offer only a step. Right-click changes it.
- **Reach weapons and Lunge** use the same distances as before.

## Log lines

When the game plans the rider's attack:

```
Mounted rider attack planned: action=RiderMelee; riderId=<id>; targetId=<id>; fullAttack=<True|False>; singleAttackOrder=<True|False>; charge=<True|False>; planned=<n>; approached=<True|False>; mode=<SingleAttack|FullAttack>; cursorVariant=<index>; manual=<True|False>; enabledFullAttack=<..>; hasFullRound=<..>; usedOneMove=<..>; moveRestricted=<..>; estimate=<n>; riderStandard=<s>; riderMove=<s>; ranged=<..>; horseTravel=<metres>; travelLimit=2.29; restrictedByHorseTravel=<True|False>; horseStep=<metres>.
```

Cursor index 3 is a step with a full attack, 4 a step with one attack, 7 a move with one attack. -1 means that the pointer had left the
enemy or that the game had not chosen an attack in this turn. `horseStep` above 0 means the horse stepped. Read one attack this way:
`restrictedByHorseTravel=True` means the horse moved too far; `usedOneMove=True` means the rider's own Move is spent or restricted;
`enabledFullAttack=False` alone means the cursor was on one attack; `estimate=1` means the rider has only one.

Every `Mounted combat command terminal` line, for rider and horse, now has after `childAttacks=`:

```
attacks=<delivered>/<planned>; fullAttack=<True|False>; singleAttackOrder=<True|False>
```

When a manually chosen mode is changed:

```
Mounted rider attack mode follows the horse's travel: rider=<id>; mode=<SingleAttack|FullAttack>; chosen=manual; travel=<metres>.
```

When KMC accepts a click for which the game had chosen no attack:

```
Mounted rider attack mode set for an accepted click without a native choice: rider=<id>; mode=FullAttack; travel=<metres>.
```

## Checks

- `tests/MountedRiderFullAttackPolicyTests.cs`: the rule.
- `scripts/Test-MountedRiderFullAttack.ps1`: the real hooks and the real travel reader inside a small model of the game's hover loop.
  Without the hooks the model shows the reported single attack. Each case also checks that the cursor and the attack agree. It covers no
  path, a path that ends short and a horse without movement, each on a fresh turn, after a short ride and after a whole step, and the
  tick order of the step's mark on the rider's turn.
- `scripts/Test-MountedAlpha2AttackPathHarness.ps1`: the real approach code takes the step, spends no Move, and keeps the step when the
  pointer leaves the enemy.
- `scripts/Test-MmrAttackOrdersNativeContract.ps1`: the installed game's facts named above, read from its assembly.
- `scripts/Test-PairedActivationContracts.ps1`: the patches build against the installed game.
- The in-game scenarios F3 and paired play record the rider's mode before any right-click (`defaultFullAttack`). The F3 reader requires
  Full for every run under contract v3, which starts with this change, and still reads older v2 runs. The paired-play scenario stops if it
  is not Full. Neither has been run since.

**Not covered by any test:** dismounting or mounting in mid-turn, reach weapons, a detour, an enemy the game calls out of range, and a real
save and load in mid-turn.

The rider is the principal of the pair's turn whichever of the two has the higher initiative, so both arrangements use this code.

| Run | Commit | Result |
| --- | --- | --- |
| Candidate | `35256619` | Failed: the attack-path harness did not compile without the new travel record. Repaired in `2efdebf0`. |
| Candidate | `2efdebf0` | 15 of 15 stages in 8 min, game closed |
| Attack-path harness | `895216d8` | 1572/0 |
| Candidate, release 0.2.27, with #125 and #126 | `c25e97cd` | 30 of 30 stages in 15.88 min, game closed |

Command: `scripts/Test-Tiers.ps1 -Tier Candidate -BudgetId rider-full-attack-20261223` with the focused scripts for these files. Two independent
Claude reviewers, one reading against the game's code and one the mod's code and tests, agreed on `b95cd3ce`; the first also read
`2efdebf0`. Pro reviewed `2efdebf0`, and the changes of 24 December answer that review. The two Claude reviewers then read `4bb8b702` and
found the blocked way, the attack against the rider during a step and the leftover limit; all three are corrected. Both then read
`895216d8` and agreed that it is ready for the owner's own test, once the release checks passed.

## Proposal for the owner

`AGENTS.md` tells every agent to keep "the accepted CRPG transport preset". The rule above is an exception to it. Proposed addition there, not
made: "Exception by owner decision of 2026-12-23: in turn-based combat a mounted melee rider follows the tabletop limit in
docs/MOUNTED-RIDER-FULL-ATTACK.md."

## Checklist for a build with this change

Turn-based, mounted, a melee rider with at least two attacks, the rider selected. Do not right-click unless told to.

1. Start the turn next to an enemy and attack it. All attacks. Log: `fullAttack=True`, `attacks=n/n` with n above 1 (fewer if it dies).
   Then ride on with the horse. It still can.
2. Start a little under one step away and attack. The horse steps up and the rider makes all attacks. `horseTravel` is at most 2.79 and
   `horseStep` is above 0. Do it once with a second enemy that stands against the horse on the other side: it makes no attack of
   opportunity against the horse or the rider. Then attack with the horse: all its attacks, `fullAttack=True` on the terminal line with
   the horse's id. The horse cannot ride on this turn.
   - Move the horse less than a step over the ground, then attack beside the enemy. All rider attacks.
   - Attack an enemy the horse cannot get closer to, in a crowd or by a wall, from a standing start. All attacks, `attacks=n/n`. If the log
     says the game's click was dropped (`AdmitInRange`), the planned line must still say `fullAttack=True`.
3. Attack an enemy far away. One attack. `restrictedByHorseTravel=True`.
4. Select the horse, move it well over a step to an enemy, select the rider and attack. One attack, and the cursor shows one.
5. Next to an enemy, right-click until the cursor shows a single attack, then attack. One attack, `manual=True`.
   Next turn, right-click until it shows the full attack, move the pointer to the ground and back. The cursor shows the full attack again.
   Attack. All attacks. `Mounted rider attack mode follows the horse's travel` appears once for that return, with `mode=FullAttack`.
6. Dismount and repeat 1 to 3 on foot. The same results.
7. Mounted Charge. One rider attack, then one horse attack.
8. With a bow, move the horse and shoot. All shots.
