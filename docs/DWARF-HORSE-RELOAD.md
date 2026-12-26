# A dwarf on the Horse, saved and loaded

Test tooling only; nothing here changes play. It closes a gap of 0.2.30: the dwarf's seat on the Horse was never seen after a load.
**Not run in the game yet.**

## What it does

1. Plan `dwarf-horse-save` (base game and Mounted Combat alone): a dwarf Fighter gets on the Horse, the seat is measured once it has settled, and
   the game writes one save, `KMC_DWARFHORSE`, into the run's own disposable folder.
2. A fresh game (run `cav08-dwarfhorse-cold-0N`, scenario `bearboar-cold`) loads that save, looks at the pair, takes it to another area, looks again,
   gets off, on again and off, and looks each time.

## What must hold

- The same two units by ID, name, blueprint, own size and level, in every look. The load takes no action from either.
- A settled dwarf's seat each time: hips within 1 cm of the saved place over the Horse's back, boots at most 8 cm in its skin, rider at its own size.
  The seat as a whole may lie up to 2.5 cm away: it settles once per mounting on the pose of the moment, as the stored runs show.
- One pair carried to the other area once, nobody failed, nothing written.
- On foot at the end, with three accepted orders and none refused.

The stock companions' loads get off, on again and off now too.

## What it refuses

Its names belong to it alone: it takes no stock companion's save and none takes its save. Refused as well: another run or number, a stale or changed
file, another build, a third file in the folder, a folder outside the lab, a run that was not put back, another animal, any write.
`scripts/Test-DwarfHorseReload.ps1` tries each on made-up evidence; the game side's names are in the component tests.

Left as before: the protected baseline and every human save. The route reads the same pinned disposable foundation as the other base-game plans.
