# Barding, Sprint 03: who can wear it, and what it does

Two changes on top of [Sprint 02](SPRINT-02-OWNERSHIP.md). `training`: which animal is trained for which armor. `combat`: protection, speed and the comparison
in the list. Still nothing in ordinary play offers a suit.

## Training

The game asks one question before armor goes on: does the unit have the proficiency of the armor's group. An animal of the game has only the group "none".

| Wearer | Leather | Light armor | Medium | Heavy |
|---|---|---|---|---|
| Any companion that barding fits | Yes | By the feat | By the feat | By the feat |
| A cavalier's mount, whatever its order or archetype | Yes | From the bond | By the feat | By the feat |

- **Leather needs no training.** It is light armor without a check penalty, and by the rules an animal without the proficiency then wears it at no cost. The
  suit has the group "none", so nothing is unlocked and no rule of the game is changed.
- **A cavalier's mount** gets the game's own Light Armor Proficiency from the bond, in the same way as its other benefits. A Paladin's or Ranger's
  mount does not: their classes say nothing about it. A campaign saved with an older release gets it with its first load, once.
- **Barding Training** is a feat of the owner: an animal of this game chooses no feats. It stands in the same lists as Mounted Shield and can be taken up to three
  times. Each time teaches the current companion the next kind it does not know: light, then medium, then heavy. On a cavalier's mount the first one is medium.
- The feat is offered only to the owner of an animal that barding fits, and only while there is something left to teach. In a first level of Cavalier the light
  armor of the bond counts from the start, also before the order is chosen, so no rank is paid for nothing.
- What a feat or bond taught is remembered on the owner, for each animal. Only that is taken away again, and only when nothing else gives it. A new companion is taught
  what the owner's feats teach; the former one is left alone.
- **Without the training** a suit is refused, with the reason in the list, and nothing moves. There is no silent penalty for the animal or the rider.

With Call of the Wild the game's question has another answer: that mod lets an untrained animal wear body armor and takes the check penalty from its attacks. When the animal learns or loses a kind with the suit on, the
mod has the game count the suit again, so that the penalty comes and goes with the training. The list
follows the game's answer and says "untrained". Animals choose their own feats there; what one learned by itself costs no rank of Barding Training.

The rules are in `BardingTrainingPolicy`, `BardingTraining` and `CavalierBondBlueprints`. The feat's identity is in the list the removal check looks for.

### How it is tested

- `barding-training` (native plan): a cavalier's mount without the feat and with it twice, a refusal, a retraining given up, a Druid's wolf in leather without
  training, the feat at an ordinary level once and twice, a new animal, and another owner's animal at the end.
- `barding-classes`: a Cavalier's Horse that goes on as a Paladin's Divine Mount, with the feat once; a Gendarme's Riding Dog, a Ranger's wolf, and the same wolf once a first level of Cavalier continues it.
- `bearboar-bear-savetrain` and its loading run: a Fighter's Bear, taught light and medium by two feats, in a breastplate over a save and a new process.
- `barding-beside`: beside Call of the Wild, an untrained Horse in a breastplate, and its attacks once the feat is learned with the suit on.
- `scripts/Test-BardingTraining.ps1` (the readers against made-up faults) and `scripts/Test-CavalierBond.ps1` (feat and bond with the installed game's own classes).

Commit, machine and result of every run are in the pull requests.
