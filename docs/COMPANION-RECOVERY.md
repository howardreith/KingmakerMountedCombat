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

### Before the repair

The unrepaired product runs the same plans first, on the same foundation save and with the same dice. If the suspicion is right:

- `recovery-horse`, `recovery-ridingdog` and `recovery-olegs` stop where the plan mounts the companion after the rest. Their record must then show the stock companion back and ridden, and Mounted Combat's own animal still finally dead, with no revival by the game, in the very same rest.
- `recovery-rise` passes, because nobody is finally dead there.
- the two `deadsave` plans pass: they only write what a player has. Their loading runs fail at the first rest.
- the two `wellsave` plans cannot write their save, because no rest brings the companion back.

If these runs pass instead, the suspicion is wrong, and nothing is repaired on its strength. The plans, the dice and the readers stay as they are between the two builds. A failed run keeps its evidence.

### Limits of the control

- The test driver is part of Mounted Combat, so no run without the mod exists. The control is a stock companion in the same party and the same rest. Mounted Combat changes nothing in the game's rest and life controllers; it only reads whether a unit is alive.
- The death settings are set in memory for the run, as the options menu would set them, and returned at the end. The player's stored settings are not written.
- The camp is given its rations and one night without a random encounter. The driver does not revive, heal or move anybody and does not write a death flag.
- `recovery-olegs` sets the one story flag that makes the rest button play the scene at Oleg's.
- At Oleg's and in the save plans the death comes from wounds dealt by the driver, not from a hostile's blow. The two field plans have the real blow.

### Safety

The runs use the existing guarded launcher and its isolated copy of the foundation save. Only the four save plans write, each one declared Manual in its own folder, and only in the area where the foundation save stands. A loading run writes nothing. The loading run checks the writer again before it starts: its evidence, its plan, its hash, its settled transaction and its one completed launch.
