# Play sheet for the second round of known issues

31 December 2026. For a build that holds the drafts of [the closeout](KNOWN-ISSUES-2-CLOSEOUT.md). The most useful checks come first; stop whenever you like. **Use a copy of a save.** For anything odd, keep the save and the game's log (`output_log.txt`) and note the time.

Every item was checked outside the game. None of it counts as played until somebody has done it.

## First half hour, your usual mods

1. **Ride, fight, save.** Mount, walk through a door into another area, fight in turns with rider and animal, quicksave in the fight, load it, finish the fight. *Expected:* one shared turn a round, the fight ends, both take orders after it.
2. **A step and a full attack.** In turns, hover an enemy about one step away with the rider selected, then click. *Expected:* the attacks that the cursor announced. Afterwards click the ground far away: a ride of full length, not a step.
3. **A spell in the saddle.** Cast a standard spell while an enemy stands beside the animal. *Expected:* a roll for casting defensively, as on foot. This is new and makes such spells riskier.
4. **Turning on the spot.** In real time, stand among enemies and let the pair turn. *Expected:* no attack of opportunity on an enemy that only stepped closer.
5. **A small rider on the Riding Dog.** Watch a Halfling or Gnome for a minute at rest, then ride. *Expected:* the boots stay on the coat, also when the Dog looks round. **Judge the look:** the feet sit a little wider than before.
6. **A click in a crowd.** One enemy partly behind another: click the far one, once in real time and once in turns, then ride away. *Expected:* the one you clicked is struck. This needs a hand on the mouse; no test can replace it.

## If you have the character for it

| Who | What to do | Expected |
| --- | --- | --- |
| Retrained character | Retrain into a class with an animal, take Cavalier at the very next level without closing the window | Cavalier can be chosen; the Mount button is where it was |
| Paladin with Divine Mount, without Call of the Wild | Use the animal's smite, then let it gain a level | The smite stays spent until a rest |
| Anyone with a wild shape or a polymorph | Change shape in the saddle | The rider stands on the ground a moment later |
| Order of the Lion | An ally beside you is attacked, Shield of the Liege switched on, on foot and mounted | The attack comes to you, for one swift or immediate action |
| Rider of a grown Elk | Charge | The gore does about three times its ordinary dice |
| Mounted archer | Shoot a prone enemy, and one that is knocked out by the first arrow | All arrows are shot |

## Scenes and travel

- **A random encounter, mounted.** Arrive mounted, fight, then load the autosave that the game wrote on arrival. *Expected:* mounted both times.
- **Named places that nobody has replayed:** Irovetti's palace fight, the door at Ratnook Hill, the Hunting Grounds after a fight, Candlemere Tower's crossing, the First World's fog. Please keep a save from just before each.
- **Ekundayo on their own wolf,** before and after the wolf has its story name.

## With a pad

Never tried with a real one. Select the rider, attack an enemy, press Stop, hold the stick while a companion follows, push the stick during a charge. *Expected:* the pair attacks and stops; the charge is ridden to its end.

## Screens

Other resolutions than yours; the tooltips of Mount / Dismount, of Mounted Charge and of the Divine Bond levels; the character screen of the pad's interface.

## Saves and removing the mod

- **An older save:** load a copy of a save from before 0.3.0 with a mounted pair in it. *Expected:* both are there, and Mount works.
- **The cleanup shortcut** (Ctrl+Shift+F11) has never been pressed by hand in a test. On a copy without any of the mod's classes, animals or feats: press it, confirm, load `KMC_CLEANUP`. The mod may be removed only if the message says "Prepared".
- A save with one of the nine Cavalier animals added in 0.3.7 needs 0.3.7 or later. Do not go back below it.

## With which mods

| Setup | What is known | What to do |
| --- | --- | --- |
| Mounted Combat alone | Single test runs of the class at low levels | Items 1, 2 and 5 |
| With Tabletop Rules Expansion | 0.0.221 or later is asked for. The present version was not run with it | Item 1, and mounting in turns |
| Your own set of mods | The old laptop has Bag of Tricks, Call of the Wild, Races Unleashed, Tweak or Treat, Favored Class, Craft Magic Items and your own mods; test runs there passed | The first half hour |
| Rare combinations | Evocation Plus (the Ranger's list), Proper Flanking 2 (cover), Dice Roller 0.1.6 (a blank level-up window, its own fault) | Only if you use them |

## What a machine can still do

Ready plans that have not run: the eight seat plans for Half-Orcs, left-handed and tall riders (`bearboar-*-halforc`, `bearboar-wolf-tall`, `bearboar-leopard-tall`).

Not ready: a fight with three or more pairs, a save and load of a rider lying on the ground, a level 20 cavalier from a real campaign, a Paladin of level 11 without Call of the Wild.
