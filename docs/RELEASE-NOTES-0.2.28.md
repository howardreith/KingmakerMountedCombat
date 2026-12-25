# Mr. Bard's Kingmaker Mounted Combat 0.2.28

## Riding through the First World's fog

- **Riders stay mounted.** Walking through the fog into the other version of the map used to dismount every rider, each time. The pair now stays in the saddle through the change and the scenes that follow.
- **Turn-based mode.** The game switches turn-based mode off and on again during that change. This no longer cancels what the pair was doing.

If a scene itself moves the rider, the scene still comes first, and the rider mounts again afterwards without using an action.

## What we verified

This change passed offline tests. **It has not been run in the game.** If a rider is on foot after the fog, please send your whole `output_log.txt`.

**Known limit.** If the area reloads like this during a fight, the pair is still dismounted.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.28-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.2.28.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.2.27 and load your pre-upgrade save. See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
