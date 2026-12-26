# Mr. Bard's Kingmaker Mounted Combat 0.2.30

## Ride the Bear and the Boar

- **New mounts.** If your character's own animal companion is the game's Bear or Boar, you get the usual Mount / Dismount control. Companions in existing campaigns work as they are.
- **The size rule.** The rider must be at least one size category smaller than the animal is right now. A Medium dwarf or human cannot mount a Medium Boar and can mount a Large one. A Halfling or Gnome can ride a Medium one. If the animal is too small, the control says so and names both sizes.
- **Only the two current sizes count for this rule**, whichever mods are installed. The other rules still apply: the companion must be the rider's own, the rider needs a supported body, and neither may be in another form.
- **If the sizes stop fitting while you ride**, for example when a growth spell ends, the rider is put on foot beside the animal, unhurt and without spending an action.

When the animals are large enough:

| | Without Call of the Wild | With Call of the Wild |
| --- | --- | --- |
| Bear | Medium at first, Large from Druid level 7 | the same |
| Boar | Medium at first, Large from Druid level 7 | Small at first, Medium from Druid level 4, Large only under a growth spell |

Call of the Wild removes both animals from the Ranger's list. The Druid's list still has them.

## Saddles

- **Bears and Boars wear a saddle** with saddlebags and a bedroll, mounted or not, and the rider sits in it.
- **The Riding Dog** wears the same saddle in place of its old pad.
- The saddle is made from the game's own Horse tack while the game runs. The ZIP contains nothing from the game.
- **A saddle does not promise that you can mount.** It is drawn from the animal's current size and its owner's natural size. An owner who is enlarged or transformed can still see the saddle while the control refuses.
- The Mammoth has no saddle.

## Riders sit better on the older mounts

- **Dwarves** sit on the Horse and the Mammoth with a leg on each side. Before, they sank into the animal.
- **Left-handed riders** sit in the middle of the Horse and the Mammoth, as the mirror image of right-handed ones. Before, both legs hung on one side of the Horse.
- **Medium women** no longer lose their right leg on the Horse and the Mammoth.

These are changes to the picture only. Reach, positions for the rules and existing saves stay as they were.

## What we verified

- **Played:** the owner played Bear and Boar alpha 2, which has the same mod code apart from the version number, and accepted how the riders and saddles look.
- **Run in the game on a second PC, with Mounted Combat alone:** nine test plans passed on the same mod code. They cover riders of different races on the Bear and the Boar at rest, riding, in real-time fights and charges, while the animal changes size, a Halfling on the Riding Dog and the Horse, and a mounted Bear pair saved and loaded in a freshly started game. The Riding Dog's plan passed after two faulty limits in its check were corrected.
- **Before the saddles were added**, the Bear and the Boar also passed turn-based fights, a change of area and rides with Call of the Wild, on earlier builds.
- **All offline checks passed on this release. This exact file has not been started in the game.**

**Not tried with the saddles:** turn-based fights, changing area, Call of the Wild, and Low or Medium texture quality. A changed automatic test of companion names has not been run in the game.

**Not tried in the game at all:** random encounters while riding a Bear or Boar, a prone animal, and a mounted dwarf on the Horse through saving, loading and changing area.

## Known limits

- When a ridden animal changes size, the rider's legs shift quickly and the seat dips by a few centimetres for about a second.
- If you switch the mod off during play, the saddles stay until you restart the game.
- Boots, scabbards, skirt flaps and carried gear can still pass into the animals. On the Mammoth a boot can go about 20 cm deep at the end of a sword strike, with either hand, as before.
- On the Mammoth a left-handed human's shin goes deeper into the fur during a sword strike than a right-handed one's, about 9 cm against 6 on average. Single test runs of left-handed riders went over our limits for this comparison, also on the last build tested.

**Carried over from 0.2.29.** If a scene puts the party in place a second time, a rider more than 3 metres from the mount can still come off for a moment. If the First World's fog reloads the area during a fight, the pair is still dismounted.

**With the Gunslinger mod:** it recognises Mounted Combat by its exact build. Until Gunslinger is updated for this one, its automatic escape for a mount held by Black Tentacles may stay switched off, as it does with 0.2.29.

**The Cavalier class is not in this release.** Do not use it on a campaign from the Cavalier alphas.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.30-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.2.30. The two Bear and Boar alphas showed 0.2.29.

The mounted save format remains at schema 4. **Older versions cannot restore a pair that was saved while riding a Bear or Boar.** Dismount before any save you want to load in an older version. To roll back, close the game, restore 0.2.29 and load your pre-upgrade save. See [current support](https://github.com/howardreith/KingmakerMountedCombat/blob/v0.2.30/docs/CURRENT-SUPPORT.md) and [known issues](https://github.com/howardreith/KingmakerMountedCombat/blob/v0.2.30/docs/CURRENT-KNOWN-ISSUES.md).
