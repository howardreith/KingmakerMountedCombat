# Recovery of a dead companion

Players report that the Horse of Mounted Combat stays dead after the party rests, while the game's own companions come back. This page says what the game does, what was wrong, what the repair changes and how both are tested. **Both the fault and the repair are shown in the game.**

## What the game does (2.1.7b, read from its code and data)

- With "dead companions rise after combat" off, a companion that dies is finally dead. The settings decide this, not the kind of companion.
- A party rest brings back each finally dead unit that carries the game's mark for it (`ResurrectOnRest`), with one hit point, in the evening of the camp. The night then heals it like everybody else. The rest scene at Oleg's uses the same code.
- The mark comes from the component `AddResurrectOnRest` on the unit's blueprint. All twelve stock companions have it. It is counted when the unit is created and is written into the save.

## The cause

The Horse and the Riding Dog of Mounted Combat were built without that component. A rest passes over them once they are finally dead, and a save keeps them without the mark. The stock animals that a Cavalier chooses, or another class takes, are the game's own units and have it.

## The repair

- Both animals get the game's own `AddResurrectOnRest`, as every stock companion has it. From then on the game's rest treats them like any other companion; Mounted Combat calls no revival, heals nothing and watches no rest.
- An animal that was created before has a save without the mark. `CompanionRestMark` is one of the game's own load fixers (`FixUnitOnPostLoad`): the game runs it once for such a unit and remembers that in the save. It gives the mark if there is none and does nothing else, so a dead companion loads as dead as it was saved and comes back at the next rest.
- Nothing else changes: no setting, no other unit, no stock blueprint, no death flag.

## Offline

`scripts/Test-CompanionRecovery.ps1` runs the readers on made-up records: a right one passes, and each fault is refused for its own reason. Among them are the wrong animal, a revival before the rest, a cancelled or unfinished rest, healing by other means, a missing animal, a look from the wrong time, a companion that falls again, and a replaced companion. A run that stopped early is read as well: each animal is judged for itself, and the run as a whole fails. The same test admits a synthetic save writer through every check of a plan run and refuses it for each single fault, in its evidence and in its ledger.

A companion that stays dead gets one of these answers from the game's own calls: the roster does not hold it, it was not finally dead, it carries no mark, it was due and never tried, or it was tried and stayed dead. The companion and its owner are looked at together at the start of the rest, in the game's choice, at the attempt, at the revival and in the night, and the reader names the first place where they do not know each other. Every call and look of a rest has to lie inside the frames of its own step. The game's revival returns with the final death ended and hit points, but with the life state still dead; the same recovery call then sets it awake with one hit point. So the reader judges the attempt by the first two and the life state at the end of the call.

`scripts/Test-CompanionRecoveryEngine.ps1` runs the compiled harness itself without a loaded world: the log, the die of a landing, the two setting leases, the area change, the start and the end of a rest, and the custody of a loading run. It also covers a load that fails before its first step: what the load showed, its saved identities and the receipt of its cleanup stand in the result. It shows how the harness judges and closes a run. One part runs the game's own recovery code on two made-up dead companions, one with the mark and one without: only the marked one comes back. That is code evidence; what a rest does in the game is shown by the game runs alone. `Test-CompanionRecovery.ps1` runs it as its last part and fails with it.

## The log of a run

From the first declared death settings, or from before the load of a recovery save, each run keeps one ordered log of the named units: every change of life, final death, revival attempt, revival and night's rest, together with the game's own recovery calls of a rest (`UseSpells`, `ApplyRestInterval`, `StartScripted`, `HealAndApplyRest`, `Resurrect`). These five methods are only watched, and the watching is removed at the end of the run. A row carries the frame, the game time, the step, and the state of the unit and of its owner or companion in that moment.

A revival counts for a rest only if it stands inside a recovery call of that rest, and it must be the only one between two declared deaths. A later death never hides it, and a revival outside a rest is a fault. The log is bounded; a full one fails the run.

## In the game

Every run plays the same steps on a stock companion or tells the two apart, so a rest that revives nobody cannot be mistaken for the defect.

| Plan | Death | Rest | Beside it |
| --- | --- | --- | --- |
| `recovery-horse` | a hostile's blow while ridden, after an earlier collapse; the rider falls | camp in the wild | stock Dog; the Horse that was already in the foundation save |
| `recovery-ridingdog` | a hostile's one blow while ridden; the rider lands safely | camp in the wild | the stock Dog of a second halfling |
| `recovery-olegs` | wounds, unridden | the rest scene at Oleg's | stock Dog; the Horse of the foundation save |
| `recovery-rise` | a hostile's blow, with the dead rising after combat | camp afterwards | stock Dog |
| `recovery-horse-deadsave`, `recovery-ridingdog-deadsave` | wounds; saved while finally dead | in the loading run | |
| `recovery-horse-wellsave`, `recovery-ridingdog-wellsave` | wounds, recovered by a camp, then saved | in the loading run | |

For the repaired build there are more, each with a camp in the wild after deaths by wounds, and with the Horse of the foundation save beside them:

| Plan | Companions |
| --- | --- |
| `recovery-mammoth-wolf`, `recovery-bear-boar`, `recovery-elk-smilodon`, `recovery-leopard-monitorlizard` | the eight other animals a Cavalier may choose, grown, on level 7 Cavaliers; all ridden afterwards |
| `recovery-druid-ranger` | a Ranger's Horse and a Druid's Riding Dog, each by the class's own choice; both ridden afterwards |
| `recovery-wolf-centipede` | Ekundayo's Wolf, ridden afterwards, and the Giant Centipede, which nobody can ride |
| `recovery-conditions` | Horse and stock Dog with the same curse, fatigue and carried disease; the living Horse and the main character cursed and tired. The game's rest frees every animal companion of a curse, a person only with the difficulty option for it |
| `recovery-turns` | Horse and Riding Dog, killed by a hostile in its own turns of a fight in turns; ridden afterwards, then both riders reach level 4 and both companions take the growth of that rank |
| `recovery-door` | Horse and stock Dog with the setting for Death's Door: up after the fight, dead for good by a second lethal wound, then the camp |
| `recovery-rider` | a rider knocked out beside a healthy Horse, with a finally dead stock Dog. Out of a fight the game puts the rider up at once, so no rest begins with a rider out cold; the camp heals the rider, revives the Dog and leaves the Horse alone |
| `recovery-spells` | Horse and stock Dog, finally dead: the game is asked whom Raise Dead and Resurrection would take, then the camp |

Raise Dead and Resurrection take only a member of the party, dead or at Death's Door (`AbilityTargetIsDeadCompanion`), and the game counts no animal companion among them. So a rest is the only way back for any companion that is finally dead, a stock one included, and Mounted Combat leaves that as it is.

Two more ask a separate question, a Horse that showed 15,000 experience after a retraining: `recovery-gendarme` and `recovery-gendarme-dead` retrain a level 3 Cavalier to Gendarme with the game's own retraining, once with a living Horse and once with a finally dead one, beside a Gendarme of the first level. They compare the owner's companion rank and the Horse's level and experience, after every level of both owners. They have no rest and no reload. `recovery-horse-redeadsave` and `recovery-horse-rewellsave` ask the same of a save, as described below.

Each save plan has a loading run, `cav08-recovery-cold-<animal>-<dead|well>save-0N`. In a fresh process it loads the save, checks that the load revived nobody, camps, rides, lets the companion die again, camps and rides once more. It may load a save that an earlier build wrote, because that is what a player's save is. No other loading run may.

A companion counts as recovered when the game's own rest revived that very animal once, it stands healed when the party wakes and six seconds later, it kept its name, level, experience, features and equipment, it is its owner's only companion, and its owner can ride it again.

A loading run goes on to play, so it stands under the launcher's revocable launch phase from before the load to the end of its cleanup, like a plan run. An area change that does not end at its declared place with the declared actors closes the run for good.

### Deaths in a fight, and what follows them

These plans add what the first ones leave open. In each a disposable hostile kills with its own blow in a real fight; the fight ends, and the animal still lies dead when the rest begins. "Ridden" means: a look finds the pair in the saddle before the blow, the death ends that very pair once, and the animal is mounted again after the rest as a new pair. The older plans whose animals die by wounds, with nobody on them, stay as controls.

| Plan | What dies and how | What else it shows |
| --- | --- | --- |
| `recovery-mammoth-ridden`, `recovery-bear-ridden`, `recovery-elk-ridden`, `recovery-leopard-ridden` | Mammoth and Wolf, Bear and Boar, Elk and Smilodon, Leopard and Monitor Lizard, all ridden at level 7 | the lasting growth of each before the death and after the rest |
| `recovery-dog-ridden` | the stock Dog ridden at level 7; a level 3 Horse with nobody on it | |
| `recovery-olegs-fight` | Riding Dog and stock Dog ridden, the saved Horse alone, in the wild | the journey to Oleg's with three dead, and the scene's rest there |
| `recovery-druid-fight` | a Ranger's Horse and a Druid's Riding Dog, ridden | owners who never were Cavaliers since their retraining |
| `recovery-door-fight` | Horse and stock Dog, twice, in two fights | the first death leaves Death's Door, the second is final |
| `recovery-next-fight` | Horse and Riding Dog, ridden | Mount on a dead animal is refused; a camp whose window is closed again revives nobody; after the full camp each pair fights in turns, with the order of the turns and what its ride, the rider's attack and the animal's own attack after it cost |
| `recovery-former-summon` | Horse, stock Dog and a creature called up by a spell | both owners then lose the feature that gave the animal; the rest must treat the former Horse as the game's own former Dog. The creature is called up after the fight and dies by wounds: the test driver admits nobody new to the party while a hostile is there |
| `recovery-wolf-fight` | Ekundayo's Wolf ridden, the Giant Centipede with nobody on it, on disposable Fighters | the Centipede has no seat and is never offered for riding |
| `recovery-conditions-fight` | Horse and stock Dog, nobody on them, with the same curse, fatigue and carried disease | whom Raise Dead and Resurrection would take; what the living lose and keep |
| `recovery-rider-fight` | stock Dog, nobody on it | the rider knocked out beside a healthy Horse |
| `recovery-horse-newsave` | nobody | a save right after the retraining to a Gendarme, for the companion rank over a restart |
| `recovery-horse-redeadsave`, `recovery-horse-rewellsave` | nobody in them | they begin from the save that the `deadsave` or `wellsave` plan of the same number wrote, retrain its rider to a Gendarme, and write a third save; a further process loads that one |

The four `deadsave` and `wellsave` plans now have such a fight too; earlier runs of them had wounds. The engine writes a save after one only if the hostile, its group, its faction and its memory are gone and every unit of the world stands in a faction of the game's own library.

A loading run now also gives the player's ground orders on foot. The game has no rule that sends a companion after its owner: when the owner alone is ordered, a companion stays where it is. Then both are ordered together, and the companion comes along by its own move. Its second death is damage of a hostile in a fight.

What counts as a hostile's kill: the last damage to the animal in that step comes from an attack the hostile was ordered to make and that hit; it took the animal from alive to below the game's threshold (its constitution below zero); the game called it dead in the same frame; both were in combat; and the roll met the animal under exactly the rider the plan names, or under nobody.

A plan over a save takes the pair as the save holds it: nobody is hired and nobody gains a level first. The save must be the one of the same number, checked on disk again before the launch and in the verdict. The first look at rider and Horse, alive or finally dead, and the companion rank must be what the earlier run recorded at its save. The run may load that one save once and write one new one beside it. Only the plan run opens the temporary publication of the Cavalier class that its retraining needs; the loading run after it has none.

The driver keeps every unit's own mind still during a plan, and the game writes that switch into its saves. A save plan therefore gives each unit its own value back for the write. The saves written before this change hold the animals with their mind off.

### Which plan answers which question

| Question | Plans with a hostile's kill | Older plans with wounds, kept as controls |
| --- | --- | --- |
| Horse, dead while ridden and on its own, camp | `recovery-horse`, `recovery-turns`, `recovery-next-fight`; alone: `recovery-dog-ridden`, `recovery-conditions-fight` | `recovery-door` |
| Riding Dog, dead while ridden and on its own, camp | `recovery-ridingdog`, `recovery-next-fight`; alone, in turns: `recovery-turns` | |
| Oleg's, reached with the dead | `recovery-olegs-fight` | `recovery-olegs` |
| Owners who are no Cavaliers | `recovery-druid-fight` | `recovery-druid-ranger` |
| Each stock mount | the four `...-ridden` plans, `recovery-dog-ridden` | the four pair plans |
| Ekundayo's Wolf, Giant Centipede | `recovery-wolf-fight` | `recovery-wolf-centipede` |
| A save with a dead or a recovered animal, cold load, second death and rest | the four save plans with their loading runs | earlier runs of the same plans |
| Collapse, Death's Door, rising after combat | `recovery-horse`, `recovery-door-fight`, `recovery-rise` | `recovery-door` |
| Refused Mount, closed camp, the next fight | `recovery-next-fight` | |
| Ailments, Raise Dead and Resurrection, knocked-out rider | `recovery-conditions-fight`, `recovery-rider-fight` | `recovery-conditions`, `recovery-spells`, `recovery-rider` |
| Former companion, summoned creature | `recovery-former-summon` | |
| The companion rank and experience of a retrained Cavalier | from a save: `recovery-horse-redeadsave`, `recovery-horse-rewellsave` and their loading runs | in one process: `recovery-gendarme`, `recovery-gendarme-dead`, `recovery-horse-newsave` |

### Before the repair

The unrepaired product ran first, on the same foundation save and with the same dice, on the test laptop:

| Run | Build | Stock Dog | Mounted Combat's own animal |
| --- | --- | --- | --- |
| `recovery-olegs` (52625156798) | `86a867e8` | back, 23 of 23 hit points, ridden | Horse and Riding Dog without the mark, passed over, finally dead; the mount click is refused |
| `recovery-horse` (52645295740) | `3af91370` | back in the evening with 1 hit point, 23 of 23 after the night, ridden | the rider's Horse and the Horse of the foundation save: the same |
| `recovery-ridingdog` (52665998578) | `d1b542a4` | the same | Riding Dog: the same |
| `recovery-cold-horse-deadsave-02` (52662064783) | `dc084111` | not in this run | the Horse loads finally dead without the mark, a camp from hour 12 to hour 21 passes it over, the mount click is refused |
| `recovery-rise` (52670421320) | `d1b542a4` | up after the fight without a rest, 23 of 23 after the night | Horse: the same, and ridden; the run passes |

The rows of each run that say what its rest did, its hashes and its restoration are in [evidence/companion-recovery/baseline.json](evidence/companion-recovery/baseline.json), with the seven runs that the test driver stopped before their end. The loading run for the Riding Dog and the two `wellsave` plans were not played on the unrepaired build. What was expected of these runs beforehand:

- `recovery-horse`, `recovery-ridingdog` and `recovery-olegs` stop where the plan mounts the companion after the rest. Their record must then show the stock companion back and ridden, and Mounted Combat's own animal still finally dead, with no revival by the game, in the very same rest.
- `recovery-rise` passes, because nobody is finally dead there.
- the two `deadsave` plans pass: they only write what a player has. Their loading runs fail at the first rest.
- the two `wellsave` plans cannot write their save, because no rest brings the companion back.

The plans, the dice and the readers stay as they are between the two builds. A failed run keeps its evidence.

### After the repair

The same plans, foundation save and dice, with the repaired product. "Back" means: up in the evening of the camp with 1 hit point (at Oleg's the scene does both at once), all hit points after the night, still so six seconds later, the same animal with the same name, level, experience, features and equipment, and its owner's only companion.

| Run | Rest | What the game did |
| --- | --- | --- |
| `recovery-horse` (52702109970) | camp | the rider's Horse, the Horse of the foundation save and the stock Dog are back; Horse and Dog ridden |
| `recovery-ridingdog` (52715890357) | camp | Riding Dog and stock Dog are back and ridden |
| `recovery-olegs` (52723645717) | the scene at Oleg's | Riding Dog, the Horse of the foundation save and the stock Dog are back; both Dogs ridden |
| `recovery-cold-horse-deadsave-03` (52708017620), `recovery-cold-ridingdog-deadsave-01` (52730717285) | camp after the load, twice | saved dead, still dead after the load; back after the camp, ridden, killed again, back after the next camp, ridden again |
| `recovery-cold-horse-deadsave-02` (DATA) | camp after the load, twice | the same with a save that version 0.3.6 wrote, whose Horse has no mark. It loads finally dead and gets the mark |
| `recovery-cold-horse-wellsave-01` (52763138322) | camp after the load, twice | a recovered Horse loads well, a camp leaves it as it is; then it dies and is back after the second camp |
| `recovery-cold-ridingdog-wellsave-01` (52839278247) | camp after the load, twice | the same for the Riding Dog |
| `recovery-turns` (52738912142) | camp after a fight in turns | Horse and Riding Dog are back and ridden; then both riders reach level 4, both companions grow, and are ridden again |
| `recovery-door` (52746806034) | camp | up from Death's Door after the fight, dead for good by a second wound, then back; Horse and stock Dog alike |
| `recovery-spells` (52754760609) | camp | the game refuses Raise Dead and Resurrection for the Horse and for the stock Dog; then both are back |
| `recovery-rise` (52831189637) | camp | with the setting that companions rise after combat, Horse and stock Dog fall in a fight and are up after it with 3 hit points. The camp heals both and revives neither; the Horse is ridden |
| `recovery-rider` (52853548585) | camp | the rider is knocked out at -8 hit points and on their feet in the same frame with 3, by the game's own rule outside a fight. The camp heals the rider and revives the stock Dog; the healthy Horse is not revived and is ridden |
| `recovery-conditions` (52772443054, 52822180361) | camp | Horse and stock Dog are back with the same conditions as each other; the second run passed at once |
| `recovery-mammoth-wolf` (52781255909), `recovery-bear-boar` (52789755808), `recovery-elk-smilodon` (52797954694), `recovery-leopard-monitorlizard` (52804288201) | camp | each of the eight at level 7 is back and ridden; the Horse of the foundation save is back too |
| `recovery-druid-ranger` (52869360126) | camp | the Horse that a level 5 Ranger chose and the Riding Dog that a level 5 Druid chose are back and ridden; the Horse of the foundation save is back too |
| `recovery-wolf-centipede` (52874729524) | camp | Ekundayo's Wolf and the Giant Centipede, both at level 3, are back; the Wolf is ridden, the Centipede is offered to nobody |

Three of these runs, and the first run about experience below, first failed on a fault of the test, not of the game:

- `recovery-turns`: the reader took the rest that belongs to gaining a level for a second camp.
- `recovery-conditions`: the expectation was that a living companion keeps its curse. The game frees every companion of it at a rest. A second run passed at once.
- `recovery-rider` (also the earlier run 52816103450): the expectation was that a rider can lie out cold when a rest begins. Outside a fight the game never leaves anybody out cold.
- `recovery-gendarme-dead`: the first look came in the frame that created the new Horse, before the game had listed it as awake.

These records were judged again unchanged, and both verdicts are kept. Two more runs proved less than they were meant to, so their plans were corrected and played again; the table names the second runs. In `recovery-wolf-centipede` (first run, 52859345707) the Wolf and the Centipede did come back, but the plan had given them no level, and the game revives with one hit point or the level, whichever is less. `recovery-druid-ranger` (first run, 52848593753) stopped before any death, because the plan asked a Druid's list for the Horse, which only a Ranger's list offers.

The rows of each run, its hashes and its restoration are in [evidence/companion-recovery/candidate.json](evidence/companion-recovery/candidate.json).

### The 15,000 experience

A player reported a Horse with 15,000 experience after a retraining to Gendarme. That is the threshold of level 5; a level 3 Cavalier's Horse has level 3 and 5,000.

`recovery-gendarme-dead` (52810331471) retrained a level 3 Cavalier with a finally dead Horse by the game's own retraining. The game destroyed the dead Horse and granted a new one. The rider kept companion rank 3, and the new Horse had level 3 and 5,000 experience at once, seven seconds later and in another area, exactly like the Horse of a Gendarme of the first level beside it. `recovery-gendarme` (52864348225) did the same with a living Horse, with the same numbers. So the game's own retraining does not explain the number, and a living Horse after it is a new animal, not a recovery. No reload was played after a retraining, and no retraining by another mod.

### Not played

- **A camp broken off by a night encounter.** The game's code revives in the evening, before it rolls for an encounter, and an encounter ends the camp in the night. So a dead companion is then already up, with 1 hit point and without the night's healing. This is one loop for all companions; the mark is its only input that differs from animal to animal. The readers refuse a cancelled camp as proof of a recovery.
- **A former companion.** A rest asks every character the game still keeps, those who have left the party included, for final death and the mark, and nobody else. So a marked animal of somebody who has left is treated as a stock one in the same place is, and Mounted Combat makes no exception. An animal that a retraining replaces is destroyed by the game, and no rest finds it.
- **A summoned animal.** The mark sits on the two animals' own blueprints, and no summon uses them.
- **Other mods.** The runs have Mounted Combat alone.

### Limits of the control

- The test driver is part of Mounted Combat, so no run without the mod exists. The control is a stock companion in the same party and the same rest. Mounted Combat changes nothing in the game's rest and life controllers; it only reads whether a unit is alive.
- The death settings are set in memory for the run, as the options menu would set them, and returned at the end. The player's stored settings are not written.
- The camp is given its rations and one night without a random encounter. The driver does not revive, heal or move anybody and does not write a death flag.
- `recovery-olegs` sets the one story flag that makes the rest button play the scene at Oleg's.
- The second death of a loading run is damage that the driver deals in a hostile's name inside a fight, with the game's own damage rule, not a swing of its weapon.
- Ekundayo's Wolf is the game's own unit and upgrade on a disposable Fighter, not on Ekundayo.

### Safety

The runs use the existing guarded launcher and its isolated copy of the foundation save. Only the four save plans write, each one declared Manual in its own folder, and only in the area where the foundation save stands. A loading run writes nothing. The loading run checks the writer again before it starts, with every check of a plan run, on the list of plans the writer itself was built with: its evidence, its plan, its hash, its settled transaction and its one completed launch, which must stand in exactly one ledger.
