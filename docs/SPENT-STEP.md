# The refusal once the mount's movement is spent

Status: corrected on `codex/mounted-combat-spent-step` for the version after 0.3.5. Proven offline; not released.

## What happened

In turn-based combat an order to ride after the mount's last step should be refused: "The mount has no movement available in this paired activation." In a release game of 0.3.5 (`turnwalk-controls`, run 52415120180, OLD LAPTOP) the order was
admitted instead and broke off at once: "Mounted ground movement ended: Interrupt." Nobody moved and nothing was spent.

## Cause

`HasGrantedMovement` asked whether the exact remainder was above zero. A walked step is counted in floats, and its travel is read from positions that are floats too, so its end can miss the limit by a hair. In that game 0.0064 mm of
2.286 m were left. The order was admitted, no legal tick is that short, the hook granted no time, and the game's own denial branch ended the order. The rule is the same in 0.3.1 to 0.3.5.

Measured with the class itself, on walks at 30 frames a second, 200,000 per case: 14 to 25% of the finished steps left a remnant. The largest was 0.042 mm, up to 1000 m from the map's origin. None lay between 0.1 mm and a real distance.

## Rule

A new order needs more than 0.1 mm of movement (`MountedMovementState.HasUsableMovement`). Everything that asks goes through `HasGrantedMovement`: the order to ride, the click on an enemy with its later re-check, and the first-tick decision of an approach.

- **Only this question has the tolerance.** `Remaining`, `Advance` and `RemainingAcrossOrder` stay exact: a running walk still gets its last tick, costs are counted as before, and saves hold the same numbers.
- **The same remnant at the end of a single move** is treated alike. In front of the lawful second move (the Standard's conversion) it ends nothing: what counts is what follows it.

## Check

`tests/Finalize3MovementEconomyTests.cs` holds the numbers of that game, 12,000 walks on float positions, the end of a single and of a double move, and 34,560 real amounts that must be judged as before. The lifecycle contract test checks in the
built DLL that new orders ask this question and that the running walk does not.

The remnant depends on the lengths of the frames, so a game cannot be made to show it on demand. A pass of `turnwalk-controls` shows that the refusal and the movement are intact, not that a remnant occurred.
