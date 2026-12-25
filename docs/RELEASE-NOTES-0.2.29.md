# Mr. Bard's Kingmaker Mounted Combat 0.2.29

## Scenes that move the whole party keep riders mounted

- **The First World's fog.** In 0.2.28 the rider still came off in the scene after the fog and then mounted again. The scene moves the whole party, and the mod took that for moving the rider alone. The pair now stays in the saddle.
- **Other scenes.** The same applies to any scene that moves the whole party at once. The pair stands where the scene puts the mount.

If a scene moves the rider without the mount, the scene still comes first, and the rider mounts again afterwards without using an action.

## What we verified

The cause comes from a log of 0.2.28 played in the game. This change passed offline tests. **It has not been run in the game.** If a rider comes off after the fog, or the fog scene plays twice, please send your whole `output_log.txt`.

**Known limits.** If a scene puts the party in place a second time, a rider more than 3 metres from the mount can still come off for a moment. If the First World's fog reloads the area during a fight, the pair is still dismounted.

**With the Gunslinger mod:** it recognises Mounted Combat by its exact build. Until Gunslinger is updated for this one, its automatic escape for a mount held by Black Tentacles may stay switched off, as it does with 0.2.28.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.29-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.2.29.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.2.28 and load your pre-upgrade save. See [current support](https://github.com/howardreith/KingmakerMountedCombat/blob/v0.2.29/docs/CURRENT-SUPPORT.md) and [known issues](https://github.com/howardreith/KingmakerMountedCombat/blob/v0.2.29/docs/CURRENT-KNOWN-ISSUES.md).
