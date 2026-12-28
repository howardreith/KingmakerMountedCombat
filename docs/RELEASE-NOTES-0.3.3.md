# Mr. Bard's Kingmaker Mounted Combat 0.3.3

Two repairs. Nothing new to learn, and no change to your saves.

## Your mount no longer stops just short of its own attack in a charge

In a Mounted Charge, now and then only the rider struck. A Bear or Boar stood next to the enemy and did nothing, and a message said it could not reach the target.

- **Cause:** a charge ends as soon as the rider can strike, and the rider is allowed 5 cm beyond the normal reach. The mount was not. A charge that ended inside those 5 cm left the mount just short.
- **Now:** the mount's one attack in the charge has the same 5 cm. It costs what it did before, and all its other attacks keep the game's own reach.
- **Still so:** a mount left farther away, for example because the rider charges with a reach weapon, does not attack, and the message says so. A mount whose own reaction is still waiting does not attack either.

## Medium riders sit at the same place on the Mammoth every time

A Medium rider could sit up to 26 cm too far forward for a whole ride, with the boots deep in the coat.

- **Cause:** the seat was taken from the Mammoth's back in the one moment of mounting. If the animal was swinging its back just then, the seat stayed wrong until dismounting.
- **Now:** the seat has one fixed place.
- **It also matters in combat:** the game uses that place for the rider's line of sight and for which enemies the rider threatens. Both could be off by the same distance; they no longer are. The reach of a melee attack you order is measured from the mount and was right all along.

## What we verified

- **On the first PC, with the released file itself:** three games passed. In one the Bear struck in eight charges, three of them 1 to 4 cm beyond its ordinary reach. In the other two, riders of several builds sat right on the Mammoth and the Horse, once alone and once beside 16 other installed mods.
- **On the second PC:** the same tests passed. One charge run there does not count: by chance none of its charges ended in the last 5 cm.
- **Not run in the game:** the charge in turn-based combat and with a Boar. Offline checks cover both.
- See [the checks of this release](evidence/release-0.3.3/INDEX.md).

## Known issues

- On the **Horse** and the **Riding Dog** the rider is drawn in the right place, but the point used for line of sight and for the enemies the rider threatens can still be off after mounting. In our recorded test rides on the Horse it was more than 10 cm off in about one of nine, 34 cm at most.
- **Dismounting under a roof** can put the rider on top of it. We saw it once.
- The [known issues of 0.3.0](RELEASE-NOTES-0.3.0.md#known-issues) still apply, except the riding in turns repaired in 0.3.1. With the Tabletop Rules Expansion, use its version 0.0.221 or later: with 0.0.220 the automatic escape for a mount held by Black Tentacles stays switched off. This version of Mounted Combat was not run together with 0.0.221.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.3.3-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.3.3.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.3.2 and load your save from before the upgrade. **A campaign with a Cavalier, or where a character has chosen Cavalier as the favored class, cannot go back further than 0.3.0.** See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
