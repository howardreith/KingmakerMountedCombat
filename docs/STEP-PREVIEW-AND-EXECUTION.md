# The step and the attack: what the cursor promises and what is made

Remediation II, KI06A, 31 December 2026. Unreleased. **Checked offline in the game's own rules only; no game was started.** Rules of the rider's full attack: [MOUNTED-RIDER-FULL-ATTACK.md](MOUNTED-RIDER-FULL-ATTACK.md).
Scenarios: `tests/MountedInteractions/FiveFoot.cs`, run by `scripts/Test-FiveFootScenarios.ps1`, with [every measured number](evidence/known-issues-2/step-scenarios-now.txt), the [verdicts on released main](evidence/known-issues-2/step-scenarios.txt), and [what failed on this branch before its third review was answered](evidence/known-issues-2/step-scenarios-round2.txt), [before its fourth](evidence/known-issues-2/step-scenarios-round4.txt), and what failed when four later commits were reviewed: [20795a318](evidence/known-issues-2/step-scenarios-round5.txt), [da2f0eec0](evidence/known-issues-2/step-scenarios-round6.txt), [1cdab5566](evidence/known-issues-2/step-scenarios-round7.txt) and [1ae69f06e](evidence/known-issues-2/step-scenarios-round8.txt).

## Seven faults, repaired

**1. A step that never began.** When the next point of the path is exactly where the mount stands, for example because the search names its start twice, the game's first tick moves nobody and goes on to the next point. The mod's bound of a
step looked for movement in that tick, found none and ended the step at 0 m. It now grants the shortest tick there, which costs next to nothing. The game still spends part of such a step on coming up to speed, on foot as well: 2.0 m instead of 2.2 m for a nearly whole step on the ground. A step to an ordered attack no longer loses that (third fault).

**2. A step cursor that stayed after an attack.** During the rider's attack the limit in place is the attacked enemy's, often a step. If the pointer went to the ground, then across somebody, and back to the ground, the game kept that limit as
the player's choice, and the next ride ended after 2.3 m. This was known from reading; it is now reproduced. The game does the same on foot. It is repaired for the rider of a pair only: while the rider's order runs, the ground choice made before it
stays. After a dismount in the same turn the game's own limit applies, as for anybody on foot. A step that the player chose for the ground is still a step afterwards.

**3. A step spent on a way too long for it.** The cursor offers a step along the path it shows. If the way the mount is then given is longer, because something came in between, the mount walked its whole step along the detour, reached
nobody, and the rider made no attack. The way is now judged before the first tick, for everything the cursor can offer: a step, all attacks after a short ride, or one attack after a ride. Along the way the mod asks the same test that later admits
the blow (distance and sight, from the saddle), and it must be passed within what is left of the step, within the travel after which the game still allows a full attack, or within the mount's movement in this turn. If not, the order is refused: nobody
moves, strikes or pays, and the message says why, for example "Mounted attack not started: the way to the enemy is longer than the rest of the mount's step." The cursor is worked out again at once. After a detour it offers the ride with one attack, and a
second click makes exactly that if the mount gets there with the current movement limit. Without such a way it is refused again. While the mouse is on that enemy the mount's way is searched again for every new prediction, so a detour that is gone is forgotten and the step is offered again.
A longer way changes nothing for one attack after a ride, as long as the mount gets there: it is made, and costs the movement really used, as on foot.

What the mount can still do is the movement the order really gets, not the 2.286 m of the rule. A step is counted at the mount's nominal speed and walked at its mover's own. At half the speed it carries the pair 1.143 m, and the order used to spend all of it
on a way of 1.55 m without a blow. Such an order is now refused before the first tick, also if the speed changed only after the cursor was shown, and the cursor then offers the ride. A ride counts the same way, with the limit chosen on the ground ("one
action") and with a mount that has one action only. Nothing is added to what the order gets: a mount at 0.675 of its speed comes 1.543 m, 7 mm less than the 1.55 m to the blow, and is refused; at 0.680 it has 4 mm to spare and strikes.

The same holds for the animal's own attack, with the animal selected. Its blow is judged by its own reach, without the 5 cm that the rider's has. It normally walks the very way the cursor showed, as a character on foot does, so a wall that appears in
between does not change that way. If the way has to be searched again, for example because the mouse went to a window after the click, the new way is judged, and one that is too long is refused. For a blow of its own after a ride the animal may use one Move and no more, because the second takes the Standard action that the blow needs (seventh fault). The refusal then says that the mount would have no action left to attack. The end of the way could still cost it that action. The game lends the last few centimetres of a way a
whole frame; a frame that would end beyond the first Move now ends with it, but only where the rest of that Move brings the animal to a place for the blow. Elsewhere the loan stays and is paid. The game also sets a walker who comes within 5 cm of the end of its way on that end for nothing. So an enemy a few centimetres beyond one Move is sometimes still struck, on foot as in the saddle, and that depends on the length of a frame. That is the game's own rule and stays: twenty-two cases let a person on foot and the animal, both at the same speed, go to a blow 3, 20, 60 and 300 mm behind the end of one Move, and both come equally far, pay the same before the blow and strike or do not strike alike. That includes the game's option to stop after one Move: the mod used to stop the animal also where the lent frame had already gone beyond that Move, up to a few centimetres before the end of its way, and the game does not. One difference stays on purpose. Where the blow lies within one Move and the way ends about 5 to 10 cm beyond the last whole frame, the lent frame takes the action for the blow from a person on foot, although the cursor promised it; the game itself writes that loan to its error log as borrowed time. The animal makes the promised attack and pays every metre it goes. Two cases show both sides. A way that names its start twice used to cost a ride up to two frames: one standing still, and as much again to come up to speed. At a corner the game's mover runs on to the end of its frame and then comes round by halves, which costs about as much again. The offer counts neither. So on the way to an ordered attack, step or ride, the mount is kept to its way: it passes the repeated start at once, as the game's own mover can when it is forced along a line, the frame before a corner ends at the corner, and there it turns at once, as the game does at the start of a way. An animal that is granted one single frame (staggered, with "one action" chosen) is refused beforehand if that frame would end at a corner short of the blow. And where the rider keeps all attacks after a short ride, a long frame ends at the first place for the blow, or up to 2 cm behind it, if it would otherwise carry the pair past the length of a step. Each metre costs what it always costs. Every other movement turns as before.
The check also holds after a load in the middle of a turn, when what was ridden before is worked out from its time and from the speed of the moment.

**4. A full attack that was no longer offered.** When the rider's attack was stopped before its first blow, nothing was paid, yet the cursor offered one attack at most for the rest of the turn. The game marks an attack as used when its order starts.
The pair's order starts with the approach; that of a character on foot starts later. Found while the third fault was repaired; released main has it, and the game on foot has not. The marks are now worked out again from what was really paid. They are only
what the player sees: no action is given back.

**5. One bite less after a change of selection.** If the animal was selected while it stepped up for the rider's attack, it made one attack in place of two, for the same price. The game chooses between one and all attacks when the mouse is on an enemy; for the
animal's own turn nothing had been chosen, and its first value is "one". Now the game's default applies until the game itself or the player chooses something for the animal. With and without the change the animal makes two attacks and pays a full turn.

**6. A used-up step still shown with the animal selected.** A rounding remnant was enough for the game to keep the step cursor there ([SPENT-STEP.md](SPENT-STEP.md)). It now shows none, and the order is refused as before. The mod's own count
keeps the distance that was really charged, also after the order, in the next question and in a save: the value shown to the game is not read back.

**7. A blow the animal had no action for.** An animal that is ordered to attack an enemy farther off than one Move rode there and struck. The second Move takes its Standard action, and on foot the game asks for that action on arrival and ends the order without a blow.
The pair's order starts before the ride, so nobody asked again. Now it asks as well: the animal rides there, pays for the way, and does not strike. Found while the fourth review was answered; released main has it. The rider's blow after such a ride stays: the rider
has paid nothing for the way. Within one Move the payment for the blow changes only in a last frame that the game would lend, as said above; repeated starts and corners are kept to the way as described there. In real time nothing changes, and a charge has its own payment.

## Promise and result

The cursor's promise was compared with both outcomes in 41 cases: the rider or the animal selected, each of them first in the initiative; in reach, around a corner (here the animal's place is read in every frame: it goes to the corner and turns there), a step away, at the end of a step, a ride away, after a step and after a ride. In each case the rolls of
the one who was ordered are those the cursor offered, and the pair's other half strikes as this table says. Step, ride and payment agree too. With the animal selected it strikes alone, and its own reach counts.

| Before the click, the rider selected | Rider | Animal with two natural attacks |
| --- | --- | --- |
| In reach, or after a step | full attack | both |
| Up to about 1.6 m from the pair's reach | the animal steps; full attack | both |
| About 1.9 to 2.1 m | the animal rides; full attack | **one** |
| Farther, or after a ride, within one Move of the animal | one attack | one |
| A ride of more than one Move | one attack | none |

A click whose shown way no longer leads into reach, because the enemy moved away, is dropped. Nobody moves or pays. A way that changes after the click's promise is refused if the order cannot carry the pair along it (third fault); one that it can is ridden.

**The third row stays.** The path on the ground is drawn to the rider's own reach, which is shorter than the pair's. In the last 0.4 m or so that path is longer than a step although the pair's way is not, so the animal rides and loses its second
attack. A step could be offered there only against the game's own cursor, which would show the enemy as out of range. A step ordered on the ground first, and the attack after it, keeps both. Whether that is worth it is an owner decision.

## What else was looked at

- **What an order that is broken off leaves.** Stop, the enemy's death and a released step key, at once and on the way, and a change of the selected one during the order: the limit on the ground is again what it was, no order and no destination
  mark of the pair stays (read from the game's own pointer manager after its own update: which pointers are visible, and whether each is where its owner is going), and nothing is paid twice. The next order is the whole ride, or the free rest of a step already begun. A mark counts as right only if the game placed it for the walk that now runs, and it stands at that walk's goal,
  also before the walk has begun to move; a mark left from an earlier walk, or moved, is reported as a fault (shown by three cases of its own). Another member of the party keeps their own walk, destination and mark throughout.
- **Stop in the middle of a step** leaves no order. The rest of the step can be used, and then no more. The same holds with the animal selected.
- **A spent step** is not walked again, whichever of the two is selected: the animal has 0.0000 m to go, and the order is refused. With the animal selected, the game's own turn has no step left either. With the rider selected, the rider's own turn still
  says that a step is left. That step is the rider's, who has not moved; the pair's order does not use it. Which cursor the game draws from it was not measured.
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

Measured on 1 January 2027 on the repaired build and again on released main: both gave these same numbers. The state of this branch before (review round 3) gave 0.000 mm by the counter everywhere. That was wrong: the value shown to the game had
replaced the count, so the table did not match its own log.

An order can use only the smaller of the two remainders. Every one of these 540 orders was refused properly; none was begun and ended without a move. That is a sample, not a limit: at 1000 m and from 6000 m on the largest value is close to the 0.1 mm at
which the refusal stops. Two neighbouring values of a position are 0.12 mm apart at 1500 m. So the old message stays possible far out, and no distance is named. The rates given here before (4 and 8 km) came from a laboratory run that was not kept, and are
withdrawn. No rule was changed.

The same rounding can cost a promised blow. If the blow lies in the last two or three millimetres that the rest of a Move brings, and the game's stop after one Move ends the ride there, the pair can stop that much short and not strike. The independent
review worked out one such case (130 m from the middle, 7 ms a frame, 2.8 mm). It was not played. It is left as it is: the mod neither lengthens the reach nor gives time for it.

## Not covered

The table has no navigation mesh: it answers with straight lines, one way around, or a path cut short. The path's drawing and colour are not judged here. That the cursor's way ends 0.05 m inside the reach is the table's own choice and not a rule of the game: the game ends it where it crosses the reach, or at a place that the way names. Twenty-six cases therefore play a way that ends one centimetre behind the first place for the blow.

**No pointer trace from a game exists for this change.** "The cursor offers" means in this note: the attack and movement limit that the game's own turn holds after its own hover, and that its own click then uses. It does not mean that the picture under a real
mouse was seen. Changed code may run in a game only after its independent review, so the trace could not be made before. It stays owed, and a person has to make it, because no test here can move the real mouse. About five minutes on a build of this branch, turn-based, mounted, the rider with more than one attack, an enemy about 1 m beyond reach: rest the mouse on the
enemy and take a screenshot of the cursor and the path; click; then the same with the enemy a ride away; then order an attack, select the animal while it walks, and move the mouse back to the ground. The log of that game names for each attack the
cursor's choice, the travel, the planned attacks and the payment ("Mounted rider attack planned", and the line of the attack's end), and a refusal with both lengths.
