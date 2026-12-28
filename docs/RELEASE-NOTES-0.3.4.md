# Mr. Bard's Kingmaker Mounted Combat 0.3.4

Six more animals to ride, and four repairs for riders on every mount.

## Ride the Dog, Wolf, Elk, Smilodon, Leopard and Monitor Lizard

- **New mounts.** If your character's own animal companion is one of these, you get the usual Mount / Dismount control. The animal wears the fitted saddle while it is larger than its owner's own size. Companions in existing campaigns work as they are. There is no new class choice, feat or setting.
- **The size rule is the same.** The rider must be at least one size category smaller than the animal is right now. If the animal is too small, the control says how large it is now and, where growing would help, which size it needs.

| Animal | Without Call of the Wild | With Call of the Wild |
| --- | --- | --- |
| Wolf, Elk, Smilodon | Medium at first: Halflings and Gnomes. Large from companion rank 7: everyone | the same |
| Dog | the same as the Wolf | Small at first: nobody. Medium from rank 4: Halflings and Gnomes |
| Monitor Lizard | the same as the Wolf | Medium for good: Halflings and Gnomes |
| Leopard | Small at first: nobody. Medium from rank 4: Halflings and Gnomes | the same |

The companion's rank equals a Druid's level and is three behind a Ranger's. It is not the level on the animal's own sheet. A growth spell counts while it lasts.

- **The Dog and the Riding Dog stay two different animals.** The Giant Centipede cannot be ridden.
- **Ekundayo's own wolf** is meant to work like the Wolf. We could not test it with Ekundayo.

## Repairs

- **Dismounting under a roof** no longer puts the rider on top of it. The rider now comes down on the ground beside the mount. If the mod cannot be sure which height is right, for example under a very low roof, the game's own place stands, as before.
- **Horse and Riding Dog: one place for the rules.** The game measures a rider's line of sight, and which enemies the rider threatens, from one point on the animal. That point could be up to 34 cm off for a whole ride, depending on the moment of mounting. It is now the same after every mounting. After some mountings you will threaten a little farther ahead than before, and as much less behind.
- **Growing Horse and Mammoth.** When the animal grew during the ride, a Medium rider was drawn half again too large; mounted on a Huge one, the rider sat too low and shrank when the growth ended. Riders now keep their own size and seat, whatever the animal does.
- **Huge Horse: attacks to the rear.** With an enemy straight behind a Huge Horse, at the very end of the rider's reach, an ordered attack was not accepted from where the pair stood. The Horse first turned and took a small step, which in turn-based combat costs movement. The attack is now made at once.

## What we verified

- **On the first PC, with the released file itself:** three games passed. In one, an enemy stood straight behind a Huge Horse at the edge of the rider's reach and was struck at once, in real time and in the rider's turn. In another, a rider stayed on through growth and shrinking, beside 16 other installed mods. In the third a dwarf rode the Large Wolf.
- **On the second PC:** both Horse rides passed as well, and so did growing and shrinking on the Mammoth, a dwarf on the Dog, small riders on the Wolf and charges on the Bear. A dwarf on the Horse kept the same place through a save, a fresh start, another area and a second mounting. Under a test roof the rider landed on the ground.
- **The six animals** were ridden there earlier, by riders from Halfling to human, in fights, charges, over a save and into another area. [Each animal's list](COMPANION-MOUNTS.md) says what was seen.
- See [the checks of this release](evidence/release-0.3.4/INDEX.md).

## Known issues

- **Tall riders in long armour on a Dog:** the Dog's neck can brush the front of the mail skirt for a moment.
- **Left-handed riders** on the Horse and Mammoth can have the near boot a few centimetres deeper in the coat than right-handed ones.
- **Not tried in the game:** Half-Orcs on the six new animals, tall riders on the Wolf and the Leopard, a random encounter while riding one of them, a real roof with the repair (the test put an invisible one over the pair), and Ekundayo.
- The [known issues of 0.3.0](https://github.com/howardreith/KingmakerMountedCombat/blob/v0.3.4/docs/RELEASE-NOTES-0.3.0.md#known-issues) still apply, except the riding in turns repaired in 0.3.1. With the Tabletop Rules Expansion, use its version 0.0.221 or later. This version of Mounted Combat was not run together with it.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.3.4-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.3.4.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.3.3 and load your save from before the upgrade: 0.3.3 cannot restore a rider on one of the six new animals. **A campaign with a Cavalier, or where a character has chosen Cavalier as the favored class, cannot go back further than 0.3.0.** See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
