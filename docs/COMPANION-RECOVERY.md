# Recovery of a dead companion

Players report that the Horse of Mounted Combat stays dead after the party rests, while the game's own companions come back. This page says what the game does, what is suspected, and how it is tested. **Nothing on this page is a result yet.**

## What the game does (2.1.7b, read from its code and data)

- With "dead companions rise after combat" off, a companion that dies is finally dead. The settings decide this, not the kind of companion.
- A party rest brings back each finally dead unit that carries the game's mark for it (`ResurrectOnRest`), with one hit point, in the evening of the camp. The night then heals it like everybody else. The rest scene at Oleg's uses the same code.
- The mark comes from the component `AddResurrectOnRest` on the unit's blueprint. All twelve stock companions have it. It is counted when the unit is created and is written into the save.

## What is suspected

The Horse and the Riding Dog of Mounted Combat are built without that component. A rest would pass over them once they are finally dead, and a save would keep them without the mark.

## Offline

`scripts/Test-CompanionRecovery.ps1` runs the readers on made-up records: a right one passes, and each fault is refused for its own reason. Among them are the wrong animal, a revival before the rest, a cancelled or unfinished rest, healing by other means, a missing animal, a look from the wrong time, a companion that falls again, and a replaced companion.

## In the game

Every run plays the same steps on a stock companion or tells the two apart, so a rest that revives nobody cannot be mistaken for the defect.

| Plan | Death | Rest | Beside it |
| --- | --- | --- | --- |
| `recovery-horse` | a hostile's blow while ridden, after an earlier collapse; the rider falls | camp in the wild | stock Dog; the Horse that was already in the foundation save |
| `recovery-ridingdog` | a hostile's one blow while ridden; the rider lands safely | camp in the wild | stock Mammoth |
| `recovery-olegs` | wounds, unridden | the rest scene at Oleg's | stock Dog; the Horse of the foundation save |
| `recovery-rise` | a hostile's blow, with the dead rising after combat | camp afterwards | stock Dog |
| `recovery-horse-deadsave`, `recovery-ridingdog-deadsave` | wounds; saved while finally dead | in the loading run | |
| `recovery-horse-wellsave`, `recovery-ridingdog-wellsave` | wounds, recovered by a camp, then saved | in the loading run | |

Each save plan has a loading run, `cav08-recovery-cold-<animal>-<dead|well>save-0N`. In a fresh process it loads the save, checks that the load revived nobody, camps, rides, lets the companion die again, camps and rides once more. It may load a save that an earlier build wrote, because that is what a player's save is. No other loading run may.

A companion counts as recovered when the game's own rest revived that very animal once, it stands healed when the party wakes and six seconds later, it kept its name, level, experience, features and equipment, it is its owner's only companion, and its owner can ride it again.
