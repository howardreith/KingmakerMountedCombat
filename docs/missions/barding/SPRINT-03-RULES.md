# Barding, Sprint 03: who can wear it, and what it does

Two changes on top of [Sprint 02](SPRINT-02-OWNERSHIP.md). `training`: which animal is trained for which armor. `combat`: protection, speed and the comparison
in the list. (Ordinary play offers suits since Sprint 06.)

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

## Combat

Armor class, the limit on dexterity and the check penalty are the game's own work on its own armor slot. Three things are the mod's:

- **Speed.** The game takes 10 feet for medium and heavy armor from everybody. The rules take 15 from 50 feet and 20 from 60. The one penalty the game
  gives for a suit is set to the right number and stays the game's own (`BardingNumbers.CorrectSpeed`, after `ItemEntityArmor.RecalculateStats`): it goes with the suit, also when somebody takes it off
  at that very moment, and a load does not add to it. When the animal's own speed changes while it wears the suit, that one penalty is set anew and nothing else is
  counted again, because the game would take an equal penalty of another item along. No other armor is touched. This stays so while the mod is switched off
  in the mod manager: a saved suit keeps its numbers as it keeps its name, and nothing changes on the animal by that switch.
- **The comparison.** Each suit in the list says what it changes on this animal now: "AC +4, speed -15", or "no AC gain, speed -15" for plate on an animal
  that is quicker than plate allows. The question before an exchange gives the totals. It is worked out, never tried on; where the sum over what is there now does not
  give the present numbers, or where the animal has a trait that waits for armor or eases it (Armor Focus, for example, or one of another mod), the list says "effect shown once worn". The open list follows
  the animal: the game counts a new load a moment after the suit is on, and the rows change with it, also for a spell or a trait that shows nothing on the sheet now but would count in another suit. A suit weighs on the animal that wears it: where that makes a burden (a chain shirt on a weak animal), the list counts it.
- **The text** of a suit names its limit on dexterity, its check penalty with the number, the skills it touches and what it does to speed.

`FullPlate` is registered here so that heavy armor can be tested. The rest of the catalog comes with Sprint 04.

| Suit | Armor | Dexterity up to | Check | 40 ft. | 50 ft. | 60 ft. |
|---|---|---|---|---|---|---|
| Leather | +2 | 6 | 0 | 40 | 50 | 60 |
| Breastplate | +6 | 3 | -4 | 30 | 35 | 40 |
| Full plate | +9 | 1 | -6 | 30 | 35 | 40 |

Known and left alone, because it is the game's rule for people as well: a brilliant weapon passes every armor bonus on the sheet, also one that does not count
beside a larger one. Mage Armor under plate then costs its wearer the smaller of the two bonuses against such a weapon. And Magical Vestment adds its bonus to the
magic a suit has of its own, where the rules take the larger of the two. An animal has no slot for bracers; a bonus of their kind (armor) behaves like Mage Armor.

### How it is tested

- `barding-combat` (native plan, real time): the three suits on a Horse, quick, slow, with Mage Armor, Barkskin and Haste; a real blow; the pace of a ride; a charge just inside
  and just outside the shorter range.
- `barding-wards` (native plan): a suit of +1 under Magical Vestment, on a grown Horse and after the growth, on a weak one, beside its rider's Mounted Shield; a five-foot step
  and an attack from a few metres away in turns.
- `barding-turns` (native plan, turn-based): the same fight bare and in a breastplate, the rider first and the mount first in initiative.
- `scripts/Test-BardingCombat.ps1` (the three readers against made-up faults, and the sums with the installed game's own classes).

Not shown by any of these, and open for the playable build or a later one: a full table of dexterity by suit; real touch and brilliant attacks (the sheet's numbers are read instead); heavy armor on an
animal of 50 or 60 feet over a real distance; walking while growth or a spell ends; a saved and loaded penalty of 15 or 20; a second defense in one round; a dismount in the fight; the same fights in real
time and by an unmounted animal.

Commit, machine and result of every run are in the pull requests.

`barding-combat-02` (DATA, commit 1016398b) ran to its end, and its first reader refused two of its own readings: it took the dexterity score for the part of it that counts in plate, and it
wanted both foes to meet the Horse on the same footing, while the first blow found it flat-footed. The recorded numbers are 27 in plate, 26 in a breastplate and 27 bare at dexterity 30, and 25
flat-footed in plate. The reader corrected for that accepted the same record; both verdicts are kept. The reader of today asks for more than that run recorded.
