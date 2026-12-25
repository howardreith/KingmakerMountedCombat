# Mr. Bard's Kingmaker Mounted Combat 0.2.28

> **Correction, 25 December 2026.** Played in the game, this release does not keep riders in the saddle: the scene after the fog takes the
> rider off, and the rider then mounts again without using an action. The area change itself is repaired. A further repair is being prepared.

## Riding through the First World's fog

- **Riders are no longer left on foot.** Walking through the fog into the other version of the map used to dismount every rider, each time. The pair now stays together through the change; the scene that follows still parts it for a moment.
- **Turn-based mode.** The game switches turn-based mode off and on again during that change. This no longer cancels what the pair was doing.

If a scene itself moves the rider, the scene still comes first, and the rider mounts again afterwards without using an action.

## What we verified

This change passed offline tests before release. It was first played in the game afterwards, with the result above. If a rider is on foot after the fog, please send your whole `output_log.txt`.

**Known limit.** If the area reloads like this during a fight, the pair is still dismounted.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.28-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.2.28.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.2.27 and load your pre-upgrade save. See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
