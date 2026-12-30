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
- The feat is offered only to the owner of an animal that barding fits, and only while there is something left to teach.
- What a feat or bond taught is remembered on the owner, for each animal. Only that is taken away again, and only when nothing else gives it. A new companion is taught
  what the owner's feats teach; the former one is left alone.
- **Without the training** a suit is refused, with the reason in the list, and nothing moves. There is no silent penalty for the animal or the rider.

With Call of the Wild the game's question has another answer: that mod lets an untrained animal wear body armor and takes the check penalty from its attacks. The list
follows the game's answer and says "untrained". Animals choose their own feats there; what one learned by itself costs no rank of Barding Training.

The rules are in `BardingTrainingPolicy`, `BardingTraining` and `CavalierBondBlueprints`. The feat's identity is in the list the removal check looks for.

### How it is tested

- `barding-training` (native plan): a cavalier's mount without the feat and with it twice, a refusal, a retraining given up, a Druid's wolf in leather without
  training, the feat at an ordinary level once and twice, a new animal, and another owner's animal at the end.
- `barding-classes`: a Gendarme's Riding Dog, a Ranger's wolf, and the same wolf once a first level of Cavalier continues it.
- `bearboar-bear-savetrain` and its loading run: a Fighter's Bear, taught light and medium by two feats, in a breastplate over a save and a new process.
- `scripts/Test-BardingTraining.ps1` (the readers against made-up faults) and `scripts/Test-CavalierBond.ps1` (feat and bond with the installed game's own classes).

## Combat

Armor class, the limit on dexterity and the check penalty are the game's own work on its own armor slot. Three things are the mod's:

- **Speed.** The game takes 10 feet for medium and heavy armor from everybody. The rules take 15 from 50 feet and 20 from 60. A worn suit's own penalty is exchanged for
  the right one where the game keeps it (`BardingNumbers.CorrectSpeed`, after `ItemEntityArmor.RecalculateStats`). It is still one armor penalty, so a load
  does not add to it, and it goes with the suit. No other armor is touched.
- **The comparison.** Each suit in the list says what it changes on this animal now: "AC +4, speed -15", or "no AC gain, speed -15" for plate on an animal
  that is quicker than plate allows. The question before an exchange gives the totals. It is worked out, never tried on; where the sum over what is there now does not
  give the present numbers, the list says "effect shown once worn". A suit weighs on the animal that wears it: where that makes a burden (a chain shirt on a weak animal), the list counts it.
- **The text** of a suit names its limit on dexterity, its check penalty and what it does to speed.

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
- `scripts/Test-BardingCombat.ps1` (both readers against made-up faults, and the sums with the installed game's own classes).

Commit, machine and result of every run are in the pull requests.

`barding-combat-02` (DATA, commit 1016398b) ran to its end, and its first reader refused two of its own readings: it took the dexterity score for the part of it that counts in plate, and it
wanted both foes to meet the Horse on the same footing, while the first blow found it flat-footed. The recorded numbers are 27 in plate, 26 in a breastplate and 27 bare at dexterity 30, and 25
flat-footed in plate. The corrected reader accepts the same record; both verdicts are kept.
