# The step and the attack: what the cursor promises and what is made

Remediation II, KI06A, 31 December 2026. Unreleased. **Checked offline in the game's own rules only; no game was started.** Rules of the rider's full attack: [MOUNTED-RIDER-FULL-ATTACK.md](MOUNTED-RIDER-FULL-ATTACK.md).
Scenarios: `tests/MountedInteractions/FiveFoot.cs`, run by `scripts/Test-FiveFootScenarios.ps1`, with the [verdicts on released main](evidence/known-issues-2/step-scenarios.txt).

## Three faults, repaired

**1. A step that never began.** When the next point of the path is exactly where the mount stands, for example because the search names its start twice, the game's first tick moves nobody and goes on to the next point. The mod's bound of a
step looked for movement in that tick, found none and ended the step at 0 m. It now grants the shortest tick there. The game still spends part of the step on coming up to speed, on foot as well: 2.0 m instead of 2.2 m for a nearly whole step.

**2. A step cursor that stayed after an attack.** During the rider's attack the limit in place is the attacked enemy's, often a step. If the pointer went to the ground, then across somebody, and back to the ground, the game kept that limit as
the player's choice, and the next ride ended after 2.3 m. This was known from reading; it is now reproduced. The game does the same on foot. It is repaired for the rider of a pair only: while the rider's order runs, the ground choice made before it
stays. A step that the player chose for the ground is still a step afterwards.

**3. A step spent on a way too long for it.** The cursor offers a step along the path it shows. If the way the mount is then given is longer, because something came in between, the mount walked its whole step along the detour, reached
nobody, and the rider made no attack. The way is now judged before the first tick. If it needs more than is left of the step, the mount rides instead, as it already did when there was no way to show. It pays for the ride, and the attack follows
the usual rule: more than a step walked, one attack.

## Promise and result

In every case of the table the cursor's promise is what the rider makes. Attacks were counted by their rolls.

| Before the click | Rider | Animal with two natural attacks |
| --- | --- | --- |
| In reach, or after a step | full attack | both |
| Up to about 1.6 m from the pair's reach | the animal steps; full attack | both |
| About 1.9 to 2.1 m | the animal rides; full attack | **one** |
| Farther, or after a ride | one attack | one |

A click whose shown way no longer leads into reach, because the enemy moved away, is dropped. Nobody moves or pays. With a wall and no way around, nobody strikes or pays; the mount stops at the wall.

**The third row stays.** The path on the ground is drawn to the rider's own reach, which is shorter than the pair's. In the last 0.4 m or so that path is longer than a step although the pair's way is not, so the animal rides and loses its second
attack. A step could be offered there only against the game's own cursor, which would show the enemy as out of range. A step ordered on the ground first, and the attack after it, keeps both. Whether that is worth it is an owner decision.

## What else was looked at

- **Stop in the middle of a step** leaves no order. The rest of the step can be used, and then no more. The same holds with the animal selected.
- **A spent step** is not walked again, whichever of the two is selected. With the animal selected the game draws its own preview, which can still show a rounding remnant of the step ([SPENT-STEP.md](SPENT-STEP.md)). The order is refused.
- **Rounding far from the middle of a map.** Measured with the production class, 20,000 walks per case: up to 2000 m from the origin no walked step is left open. At 4000 m 3 to 9 % are, by at most 0.17 mm; at 8000 m 11 to 27 %, by at most
  0.34 mm. So the old message is possible only beyond 2 km. The component test now covers 2000 m. No rule was changed.
- **M04, the extra green marker,** and the one interrupted step of an earlier run (`cav08-plan-step-tb-01`) stay unresolved. The first fault above ends a step the same way, but that run recorded no grants, so it is not shown to be the cause.

## Not covered

The table has no navigation mesh: it answers with straight lines, one way around, or a path cut short. The path's drawing and colour, a physical pointer, and the 0.05 m by which the game's path ends inside a reach are not judged here. No
pointer trace from a game was made, so nothing is claimed about how the cursor looks.
