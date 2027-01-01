# The step and the attack: what the cursor promises and what is made

Remediation II, KI06A, 31 December 2026. Unreleased. **Checked offline in the game's own rules only; no game was started.** Rules of the rider's full attack: [MOUNTED-RIDER-FULL-ATTACK.md](MOUNTED-RIDER-FULL-ATTACK.md).
Scenarios: `tests/MountedInteractions/FiveFoot.cs`, run by `scripts/Test-FiveFootScenarios.ps1`, with [every measured number](evidence/known-issues-2/step-scenarios-now.txt) and the [verdicts on released main](evidence/known-issues-2/step-scenarios.txt).

## Four faults, repaired

**1. A step that never began.** When the next point of the path is exactly where the mount stands, for example because the search names its start twice, the game's first tick moves nobody and goes on to the next point. The mod's bound of a
step looked for movement in that tick, found none and ended the step at 0 m. It now grants the shortest tick there. The game still spends part of the step on coming up to speed, on foot as well: 2.0 m instead of 2.2 m for a nearly whole step.

**2. A step cursor that stayed after an attack.** During the rider's attack the limit in place is the attacked enemy's, often a step. If the pointer went to the ground, then across somebody, and back to the ground, the game kept that limit as
the player's choice, and the next ride ended after 2.3 m. This was known from reading; it is now reproduced. The game does the same on foot. It is repaired for the rider of a pair only: while the rider's order runs, the ground choice made before it
stays. After a dismount in the same turn the game's own limit applies, as for anybody on foot. A step that the player chose for the ground is still a step afterwards.

**3. A step spent on a way too long for it.** The cursor offers a step along the path it shows. If the way the mount is then given is longer, because something came in between, the mount walked its whole step along the detour, reached
nobody, and the rider made no attack. The way is now judged before the first tick. If it needs more than is left of the step, or leads nowhere, the order is refused: nobody moves, strikes or pays, and the message says why.
"Mounted attack not started: the way to the enemy is longer than the rest of the mount's step." The cursor is worked out again at once. It now offers the ride with one attack, and a second click makes exactly that. Without a way it stays refused.

**4. A full attack that was no longer offered.** When the rider's attack was stopped before its first blow, nothing was paid, yet the cursor offered one attack at most for the rest of the turn. The game marks an attack as used when its order starts.
The pair's order starts with the approach; that of a character on foot starts later. Found while the third fault was repaired; released main has it, and the game on foot has not. The marks are now worked out again from what was really paid. They are only
what the player sees: no action is given back.

## Promise and result

The cursor's promise was compared with both outcomes in 25 cases: the rider or the animal selected, each of them first in the initiative; in reach, a step away, at the end of a step, a ride away, after a step and after a ride. In each case the rolls of
the one who was ordered are those the cursor offered, and the pair's other half strikes as this table says. Step, ride and payment agree too. With the animal selected it strikes alone, and its own reach counts.

| Before the click, the rider selected | Rider | Animal with two natural attacks |
| --- | --- | --- |
| In reach, or after a step | full attack | both |
| Up to about 1.6 m from the pair's reach | the animal steps; full attack | both |
| About 1.9 to 2.1 m | the animal rides; full attack | **one** |
| Farther, or after a ride | one attack | one |

A click whose shown way no longer leads into reach, because the enemy moved away, is dropped. Nobody moves or pays. A way that changes after the click's promise is refused (third fault).

**The third row stays.** The path on the ground is drawn to the rider's own reach, which is shorter than the pair's. In the last 0.4 m or so that path is longer than a step although the pair's way is not, so the animal rides and loses its second
attack. A step could be offered there only against the game's own cursor, which would show the enemy as out of range. A step ordered on the ground first, and the attack after it, keeps both. Whether that is worth it is an owner decision.

## What else was looked at

- **What an order that is broken off leaves.** Stop, the enemy's death and a released step key, at once and on the way, and a change of the selected one during the order: the limit on the ground is again what it was, no order and no destination
  mark of the pair stays, and nothing is paid twice. The next order is the whole ride, or the free rest of a step already begun. Another member of the party keeps their own walk, destination and mark throughout.
- **Stop in the middle of a step** leaves no order. The rest of the step can be used, and then no more. The same holds with the animal selected.
- **A spent step** is not walked again, whichever of the two is selected. With the animal selected the game draws its own preview, which can still show a rounding remnant of the step ([SPENT-STEP.md](SPENT-STEP.md)). The order is refused.
- **M04, the extra green marker,** and the one interrupted step of an earlier run (`cav08-plan-step-tb-01`) stay unresolved. The first fault above ends a step the same way, but that run recorded no grants, so it is not shown to be the cause.

## Rounding far from the middle of a map

Positions are floats, so a walked step can miss its end by a hair, the more the farther out. `FiveFoot.Far` walks 60 whole steps in as many directions with the game's own movement and the mod's own bound, at each of nine distances, and orders another ride.

| Distance | Largest remainder by the counter / by the places | Largest remainder a new order could use | Next order |
| --- | --- | --- | --- |
| 0 m | 0.023 / 0.025 mm | 0.007 mm | 60 refused |
| 500 m | 0.202 / 0.269 mm | 0.059 mm | 60 refused |
| 1000 m | 0.349 / 0.408 mm | 0.086 mm | 60 refused |
| 1500 m | 0.349 / 0.408 mm | 0.086 mm | 60 refused |
| 2000 m | 0.664 / 0.879 mm | 0.040 mm | 60 refused |
| 3000 m | 0.664 / 0.879 mm | 0.046 mm | 60 refused |
| 4000 m | 0.664 / 1.331 mm | 0.046 mm | 60 refused |
| 6000 m | 1.037 / 2.055 mm | 0.095 mm | 60 refused |
| 8000 m | 1.037 / 2.055 mm | 0.095 mm | 60 refused |

An order can use only the smaller of the two remainders. Every one of these 540 orders was refused properly; none was begun and ended without a move. That is a sample, not a limit: at 1000 m and from 6000 m on the largest value is close to the 0.1 mm at
which the refusal stops. Two neighbouring values of a position are 0.12 mm apart at 1500 m. So the old message stays possible far out, and no distance is named. The rates given here before (4 and 8 km) came from a laboratory run that was not kept, and are
withdrawn. No rule was changed.

## Not covered

The table has no navigation mesh: it answers with straight lines, one way around, or a path cut short. The path's drawing and colour, and the 0.05 m by which the game's path ends inside a reach, are not judged here.

**No pointer trace from a game exists for this change.** "The cursor offers" means in this note: the attack and movement limit that the game's own turn holds after its own hover, and that its own click then uses. It does not mean that the picture under a real
mouse was seen. Changed code may run in a game only after its independent review, so the trace could not be made before. It stays owed: a real pointer on the enemy, the shown cursor and path, the click and the result, for a step, for a ride, and for a refused step.
