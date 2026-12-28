# A dwarf on the Horse, saved and loaded

Test tooling only; nothing here changes play. It closes a gap of 0.2.30: the dwarf's seat on the Horse was never seen after a load.
**Both parts passed in the game on 26 December 2026.**

## Runs

OLD LAPTOP, Mounted Combat alone, both on `a4ae202a`.

| Run | Result |
| --- | --- |
| 51940070628 `dwarf-horse-save` | **PASS.** Saved while riding. Hips 13.5 cm over the back, shins and boots not in the skin, rule position 0.47 m |
| 51946470000 `cav08-dwarfhorse-cold-04b-wait0-restored-carry` | **PASS**, both steps. A fresh game restored the pair, carried it to another area, and the dwarf got off, on and off again |

I looked at the pictures of the save and of all three mounted looks after it: the dwarf sits in the Horse's own saddle in each. In the second area the two or three closest
pictures cut into whatever is nearest the camera (the dwarf's right leg, the Horse's neck). The pictures of the same moment from farther away show both whole, so
it is the test camera's near limit and not the seat.

## What it does

1. Plan `dwarf-horse-save` (base game and Mounted Combat alone): a dwarf Fighter gets on the Horse, the seat is measured once it has settled, and
   the game writes one save, `KMC_DWARFHORSE`, into the run's own disposable folder.
2. A fresh game (run `cav08-dwarfhorse-cold-0N`, scenario `bearboar-cold`) loads that save, looks at the pair, takes it to another area, looks again,
   gets off, on again and off, and looks each time.

## What must hold

- The same two units by ID, name, blueprint, own size and level, in every look, before and after its pictures.
- Nothing is spent, by the load, the journey or the three orders: outside combat the game charges nobody for getting on or off. Both are watched in
  every frame, from the one after the product gave them back their state to the last record. A missed frame, a late start or a record that shows more
  than the watch saw is refused.
- A settled dwarf's seat each time: hips within 1 cm of the saved place over the Horse's back, boots at most 8 cm in its skin, rider at its own size.
  The 1 cm is one distance, not one per direction. The place the game fights from is held as well: the declared place on the Horse (1.425 m up, 46.8 cm
  ahead), within 1 cm, after the load, after the area change and after the second mounting. Up to 0.3.3 each mounting put it anywhere from 22 to
  50 cm along the animal while the hips stayed within a millimetre (eight stored runs); this check used to print that and pass it.
- One pair carried to the other area once, nobody failed, nothing written. A load without the area change is refused before it starts.
- Each look names the pair it is of, and the second mounting is the pair its own order made, with pictures of its own:
  one from each of the eight places (five for a rider on foot), taken during that look, no two alike, each in the game's list of what the run left.
- On foot no pair is left in any state, and nothing a mounting puts on the two models: no pose, no carrying point, no rider under the animal.
  Three orders are accepted and none refused, and getting off or on restores nothing a second time.

The stock companions' loads get off, on again and off now too.

## Before the save and before the load

The save is written only while the rider is still mounted, on his own Horse, as the very pair that got on. The load begins only if the folder it is
to read from says that it was made for this run, this transaction, this save run, this file, this pair and this build.

## What it refuses

Its names belong to it alone: it takes no stock companion's save and none takes its save. Refused as well: another run or number, a stale or changed
file, another build, a third file in the folder, a folder outside the lab, a run that was not put back, another animal, any write.
`scripts/Test-DwarfHorseReload.ps1` tries each on made-up evidence; the game side's names, its one write and its question before the
load are in the component tests.

Left as before: the protected baseline and every human save. The route reads the same pinned disposable foundation as the other base-game plans.
