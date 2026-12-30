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
- **During a retraining** the game brings the new animal with the first level, but puts it into the world only after the last one. The feat is offered at every level in
  between, by the animal that the levelled character's own companion feature holds, as long as that animal is not in the world yet. A game found this: up to then a Druid retrained to level 3 was refused the feat until
  the level-up window had been closed. (The Cavalier's own choice "go on with the companion" still waits for the window; see the known issues.)
- What a feat or bond taught is remembered on the owner, for each animal. Only that is taken away again, and only when nothing else gives it. A new companion is taught
  what the owner's feats teach; the former one is left alone.
- **Whom it reaches.** Bond and feat teach armor only to an animal that barding fits, and only to the very one a companion feature of this owner brought: not to a
  Giant Centipede a Cavalier's bond goes on with, nor to an animal that stands in for the owner's own. What else a bond gives is not limited.
- **Other sources.** The game counts every source of a proficiency. If something else gives a kind the feat already taught, the feat's rank teaches the next kind; if
  the other source goes, the rank teaches the first kind again.
- **Without the training** a suit is refused, with the reason in the list, and nothing moves. There is no silent penalty for the animal or the rider.
- **Training lost with the suit on.** The game asks only when armor goes on. An animal that can no longer wear its suit (a feat retrained, a bond given up, another
  mod's grant withdrawn) gives it back to the party's inventory after a moment, with a message, but not during a fight, in another shape or while it is away.
  Only suits of this mod are taken off.

With Call of the Wild the game's question has another answer: that mod lets an untrained animal wear body armor and takes the check penalty from its attacks. When the animal learns or loses a kind with the suit on, by
this mod or by anything else, the mod has the game count the suit again, so that the penalty comes and goes with the training. The suit stays on there. The same count is made
once when an animal comes back from anywhere the party was not, because that mod leaves its penalty out for whoever is away. It is made only where that penalty is missing or no longer due (and again if it failed halfway), because a count of the whole suit is not free of side effects: the game takes two equal penalties without a source for one, so another item's equal penalty can go with it, as when the suit is put on. The list
follows the game's answer and says "untrained". Animals choose their own feats there; what one learned by itself costs no rank of Barding Training.

The rules are in `BardingTrainingPolicy`, `BardingTraining`, `BardingWatch` (what is worn already) and `CavalierBondBlueprints`. The feat's identity is in the list the removal check looks for. A companion that was on another side for a while carries its suit in a bag of its own; if a lock on the slot kept the game from bringing that bag's contents back, the suit comes to the party's bags, still worn, as soon as the lock is gone, and until then it stays on.

### How it is tested

- `barding-training` (native plan): a cavalier's mount without the feat and with it twice, a refusal, a retraining given up, a Druid's wolf in leather without
  training, the feat at an ordinary level once and twice, a new animal, and another owner's animal at the end.
- `barding-classes`: a Cavalier's Horse that goes on as a Paladin's Divine Mount, with the feat once; a Gendarme's Riding Dog, a Ranger's wolf, and the same wolf once a first level of Cavalier continues it.
- `bearboar-bear-savetrain` and its loading run: a Fighter's Bear, taught light and medium by two feats, in a breastplate over a save and a new process.
- `barding-beside`: beside Call of the Wild, an untrained Horse in a breastplate, and its attacks once the feat is learned with the suit on; one full attack of the bite and both hooves in each state, roll by roll.
- `scripts/Test-BardingTraining.ps1` (the readers against made-up faults) and `scripts/Test-CavalierBond.ps1` (feat and bond with the installed game's own classes).
- The behavior scenario "A suit that is on follows what its wearer can wear" (the game's own items, slots and numbers, without its engine).

Not run in the game: the loss of training with the suit on, a grant of another mod that overlaps the feat, a third rank of the feat, and a level-up given up after the
feat was already chosen. These rest on the tests above.

Commit, machine and result of every run are in the pull requests.
