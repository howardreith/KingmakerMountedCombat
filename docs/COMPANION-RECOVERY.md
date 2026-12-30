# Recovery of a dead companion

Players report that the Horse of Mounted Combat stays dead after the party rests, while the game's own companions come back. This page says what the game does, what was wrong, what the repair changes and how both are tested. **The fault is shown in the game. The repair is shown offline only; no game has run with it yet.**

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
| `recovery-druid-ranger` | a Druid's Horse and a Ranger's Riding Dog, each by the class's own choice; both ridden afterwards |
| `recovery-wolf-centipede` | Ekundayo's Wolf, ridden afterwards, and the Giant Centipede, which nobody can ride |
| `recovery-conditions` | Horse and stock Dog with the same curse, fatigue and carried disease; the living Horse and the main character cursed and tired. The game's rest frees every animal companion of a curse, a person only with the difficulty option for it |
| `recovery-turns` | Horse and Riding Dog, killed by a hostile in its own turns of a fight in turns; ridden afterwards, then both riders reach level 4 and both companions take the growth of that rank |
| `recovery-door` | Horse and stock Dog with the setting for Death's Door: up after the fight, dead for good by a second lethal wound, then the camp |
| `recovery-rider` | a rider out cold beside a healthy Horse, with a finally dead stock Dog: the camp heals the one, revives the other and leaves the Horse alone |
| `recovery-spells` | Horse and stock Dog, finally dead: the game is asked whom Raise Dead and Resurrection would take, then the camp |

Raise Dead and Resurrection take only a member of the party, dead or at Death's Door (`AbilityTargetIsDeadCompanion`), and the game counts no animal companion among them. So a rest is the only way back for any companion that is finally dead, a stock one included, and Mounted Combat leaves that as it is.

Two more ask a separate question, a Horse that showed 15,000 experience after a retraining: `recovery-gendarme` and `recovery-gendarme-dead` retrain a level 3 Cavalier to Gendarme with the game's own retraining, once with a living Horse and once with a finally dead one, beside a Gendarme of the first level. They compare the owner's companion rank and the Horse's level and experience. They have no rest and no reload.

Each save plan has a loading run, `cav08-recovery-cold-<animal>-<dead|well>save-0N`. In a fresh process it loads the save, checks that the load revived nobody, camps, rides, lets the companion die again, camps and rides once more. It may load a save that an earlier build wrote, because that is what a player's save is. No other loading run may.

A companion counts as recovered when the game's own rest revived that very animal once, it stands healed when the party wakes and six seconds later, it kept its name, level, experience, features and equipment, it is its owner's only companion, and its owner can ride it again.

A loading run goes on to play, so it stands under the launcher's revocable launch phase from before the load to the end of its cleanup, like a plan run. An area change that does not end at its declared place with the declared actors closes the run for good.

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

### Limits of the control

- The test driver is part of Mounted Combat, so no run without the mod exists. The control is a stock companion in the same party and the same rest. Mounted Combat changes nothing in the game's rest and life controllers; it only reads whether a unit is alive.
- The death settings are set in memory for the run, as the options menu would set them, and returned at the end. The player's stored settings are not written.
- The camp is given its rations and one night without a random encounter. The driver does not revive, heal or move anybody and does not write a death flag.
- `recovery-olegs` sets the one story flag that makes the rest button play the scene at Oleg's.
- At Oleg's and in the save plans the death comes from wounds dealt by the driver, not from a hostile's blow. The two field plans have the real blow.

### Safety

The runs use the existing guarded launcher and its isolated copy of the foundation save. Only the four save plans write, each one declared Manual in its own folder, and only in the area where the foundation save stands. A loading run writes nothing. The loading run checks the writer again before it starts, with every check of a plan run, on the list of plans the writer itself was built with: its evidence, its plan, its hash, its settled transaction and its one completed launch, which must stand in exactly one ledger.
