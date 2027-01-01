# The refusal once the mount's movement is spent

Status: released in 0.3.6 (#168). Proven offline; the ordinary refusal was seen in the game.

## What happened

In turn-based combat an order to ride after the mount's last step should be refused: "The mount has no movement available in this paired activation." In a release game of 0.3.5 (`turnwalk-controls`, run 52415120180, OLD LAPTOP) the order was
admitted instead and broke off at once: "Mounted ground movement ended: Interrupt." Nobody moved and nothing was spent.

## Cause

The exact cause in that game is likely, not recorded: its evidence holds the pair's way, not the mount's counters. The step ended 0.0064 mm short of its 2.286 m, more than in the four earlier runs that were refused properly.

`HasGrantedMovement` asks whether the exact remainder is above zero. A step is counted in floats, and its travel is read from positions that are floats too, so a step walked to its end can miss the limit by a hair. An order is then admitted,
but a step tick that moves the mount less than 0.01 mm counts as no movement (`StepMinimumDisplacementMetres`). The hook grants no time, and the game's own
denial branch ends the order. The remnant of that game lies below this floor. The rule is the same in 0.3.1 to 0.3.5.

A laboratory measurement with the class itself (30 frames a second, 200,000 walks per case, not kept in the repository) left a remnant after 14 to 25% of the steps, at most 0.042 mm within 1000 m of the map's origin. The component test repeats it
with 12,000 walks.

## Rule

`MountedMovementState.StepIsSpent`: when the mount can travel 0.1 mm or less, its step is used up. That is a choice, not a limit of the engine: the measured remnants reach four times the floor of 0.01 mm. Three places ask it:

- a new order to ride (`CanMovePairedMount`), which is then refused in its own words;
- the preview of that order while the rider is selected, which no longer shows the step as available. The question only reads; it settles no movement;
- the mount's own turn, which the game reads while the mount is selected (`CopyGrantedMovementToContext`, Remediation II). It is told that the step is used up. Before, a remnant of 0.0000002 m was enough for the game to keep the step cursor
  and show a step that no order could make. The mod's own count stays exact: the value shown is not read back when the order ends, and a save holds what was charged (`FiveFoot.Remnant`).

Nothing else has the tolerance. An order under way, the click on an enemy and its approach, costs, saves and ordinary moves are as before. An ordinary move needs none: it has no such floor and uses up its own remnant.

Farther out the positions are coarser: two neighbouring values are 0.12 mm apart at 1500 m and 0.49 mm at 8000 m, more than the 0.1 mm of this rule. No distance is claimed at which the old message becomes impossible or possible. What was
sampled, and how to repeat it, is in [the step's preview](STEP-PREVIEW-AND-EXECUTION.md#rounding-far-from-the-middle-of-a-map). Whether an area of the game reaches that far was not checked.

## Check

`tests/Finalize3MovementEconomyTests.cs` holds the numbers of that game, both sides of the limit for each counter, and 12,000 walks on float positions. The attack path harness runs the mod's own
admission with a used mount and a fresh rider, and asks during an unsettled step. The lifecycle contract test reads the built DLL: in the four classes that hold orders and movement, only the three places above ask.

The remnant depends on the lengths of the frames, so a game cannot be made to show it on demand. `turnwalk-controls` passed on `de3df031` (run 52434195428, OLD LAPTOP): the order after the step was refused in its own words with nobody moved,
and the pair rode 3.69 m in its next turn. That step ended at its limit without a remnant, so the run shows that the refusal and the movement are intact, not the corrected case itself.

Two read-only Codex reviews; their findings were corrected or are named above. The last correction (the question only reads) was not reviewed again. Candidate ran with the release source of 0.3.6 ([checks](evidence/release-0.3.6/INDEX.md)).
