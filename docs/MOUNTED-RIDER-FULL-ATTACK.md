# The mounted rider's full attack (turn-based)

Repair for a player's report against 0.2.24, "While mounted the player doesn't use all their melee attacks". Branch
`codex/rider-full-attack`, from main `0633c8f3`. **Proven offline only. None of this has been run in the game.** The checklist is
at the end.

## The rule

The owner decided on 23 December 2026 to follow the tabletop rule:

> The rider makes one melee attack after the horse moves more than 5 feet, including when you move it separately.

Otherwise the rider makes its full attack by default. A rider with only one action, as in a surprise round, makes one attack.
Archers keep their full attack while the horse moves. The horse's own attacks do not change.

**"5 feet" is the game's own five-foot step, which is 7.5 feet (2.286 m).** On foot the game lets a character step that far and
still make a full attack, so the mounted rider gets the same distance.

| Situation, with a full round and more than one attack | Cursor on hover | Rider's attack |
| --- | --- | --- |
| A. Enemy in the rider's own reach, measured from the horse; horse has not moved | Full | Full. Already so before. |
| B. Enemy in the pair's reach but outside the rider's own | Full | Full. **Was one attack.** |
| C. Enemy within a step of the pair's reach | Full | Full. **Was one attack.** |
| D. Enemy farther away | Single | One attack. A right-click cannot select Full here, as on foot. |
| Horse moved more than a step earlier in the turn | Single | One attack. **Was full.** |
| Horse stepped, or moved no more than a step in all | Full | Full |
| Player chose Single with a right-click | Single | One attack |
| Player chose Full with a right-click, then hovers an enemy as in D | Single, and Full again on an enemy near enough | One attack in D, full on the near one. **The choice was lost when the pointer left the enemy.** |
| Rider's Move is spent, a surprise round, or one attack by right | Single | One attack |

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
- **A second possible cause, not seen and not changed.** The game notes which actions a character has just before it clears the last
  round's cooldowns. A character still on cooldown when its first turn starts could then get one attack, on foot too. The log would show
  `mode=SingleAttack; cursorVariant=3; manual=False; hasFullRound=True; restrictedByHorseTravel=False`.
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
- KMC sets the mode itself in one place only, for a Full that the player chose with a right-click. It becomes Single over an enemy that
  is too far and Full again over one that is near enough. The game alone forgets the choice when the pointer leaves the enemy.

## Unchanged

A character on foot; ranged riders; touch attacks; the attack after a Spell Combat spell, which the game always plans in full; the Primary Attack command; Mounted Charge and the
horse's single attack after it; the horse's default attack mode; the horse's unused Move after the rider's full attack; and real
time, where the game does not limit a full attack after walking.

## Limits and open questions

- **Spellstrike** with a charge already held is an ordinary melee attack, so the rule applies to it.
- **The cost of the ride is not shown while an enemy is hovered.** The panel shows the rider's actions then. It used to show the ride as
  the rider's own Move, which was wrong and caused the bug. The path line on the ground is still drawn.
- **A plain cursor in case B when the horse has no movement left**, for example after a whole five-foot step. The game treats the enemy as
  out of range and shows no attack cursor. The click still works and the attack is full. This was so before.
- **Riding on after a full attack.** The tabletop rule also covers movement after the attack. The horse can still use its unused
  Move after the rider's full attack, as F3 accepted. This is a question for the owner.
- **The horse in case C.** Its short approach is an ordinary move, not a five-foot step, so it spends the horse's Move and the
  horse then makes one attack. Making it a step means changing how the horse takes the rider's movement limit
  (`Integration/PairedActivationControls.cs`), which this change leaves alone.
- **A detour.** If the approach has to go around something the preview did not show and rides more than a step, the cursor can show
  Full and the rider makes one attack. The log line names the reason.
- **Reach weapons and Lunge** use the same distances as before.

## Log lines

When the game plans the rider's attack:

```
Mounted rider attack planned: action=RiderMelee; riderId=<id>; targetId=<id>; fullAttack=<True|False>; singleAttackOrder=<True|False>; charge=<True|False>; planned=<n>; approached=<True|False>; mode=<SingleAttack|FullAttack>; cursorVariant=<index>; manual=<True|False>; enabledFullAttack=<..>; hasFullRound=<..>; usedOneMove=<..>; moveRestricted=<..>; estimate=<n>; riderStandard=<s>; riderMove=<s>; ranged=<..>; horseTravel=<metres>; travelLimit=2.29; restrictedByHorseTravel=<True|False>.
```

Cursor index 3 is a step with a full attack, 4 a step with one attack, 7 a move with one attack, and -1 means the pointer had left the
enemy. Read one attack this way:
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

## Checks

- `tests/MountedRiderFullAttackPolicyTests.cs`: the rule.
- `scripts/Test-MountedRiderFullAttack.ps1`: the real hooks and the real travel reader inside a small model of the game's hover loop.
  Without the hooks the model shows the reported single attack. Each case also checks that the cursor and the attack agree.
- `scripts/Test-MmrAttackOrdersNativeContract.ps1`: the installed game's facts named above, read from its assembly.
- `scripts/Test-PairedActivationContracts.ps1`: the patches build against the installed game.
- The in-game scenarios F3 and paired play record the rider's mode before any right-click (`defaultFullAttack`). The F3 reader requires
  Full when the field is present, and the paired-play scenario stops if it is not Full. Neither has been run since.

**Not covered by any test:** dismounting or mounting in mid-turn, reach weapons, a detour, an enemy the game calls out of range, and a real
save and load in mid-turn.

The rider is the principal of the pair's turn whichever of the two has the higher initiative, so both arrangements use this code.

## Checklist for a build with this change

Turn-based, mounted, a melee rider with at least two attacks, the rider selected. Do not right-click unless told to.

1. Start the turn next to an enemy and attack it. Do this in the first round of a fight as well as later. All attacks. Log: `fullAttack=True`, `attacks=n/n` with n above 1 (fewer if it dies).
2. Start about one step away and attack. The horse steps up and the rider makes all attacks. `horseTravel` is at most 2.79.
3. Attack an enemy far away. One attack. `restrictedByHorseTravel=True`.
4. Select the horse, move it well over a step to an enemy, select the rider and attack. One attack, and the cursor shows one.
5. Next to an enemy, right-click until the cursor shows a single attack, then attack. One attack, `manual=True`.
   Next turn, right-click until it shows the full attack, move the pointer to the ground and back, then attack. All attacks.
6. Dismount and repeat 1 to 3 on foot. The same results.
7. Mounted Charge. One rider attack, then one horse attack.
8. With a bow, move the horse and shoot. All shots.
