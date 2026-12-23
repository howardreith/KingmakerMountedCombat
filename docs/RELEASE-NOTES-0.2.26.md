# Mr. Bard's Kingmaker Mounted Combat 0.2.26

## Mounted Charge and interactions

- **The mount attacks after a charge.** After the rider's attack at the end of a Mounted Charge, the mount now makes one natural attack with its own Standard action. If the target has fallen, the mount attacks another enemy within its reach. If the target is out of the mount's reach, a short message says so. This attack does not get the charge bonus.
- **Mounted Charge in the surprise round.** In turn-based combat, Mounted Charge can be used on a surprise turn, like the ordinary Charge, and with the same distance.
- **Every object is within reach while mounted.** The mount now carries the rider to levers, buttons, devices and scripted skill checks, not only to those with an ordinary result. An order that nobody can carry out is cancelled with a message instead of waiting without an end.
- **Clearer log.** `output_log.txt` now records why a charge, an attack or an interaction was accepted, refused or skipped.

## What we verified

These changes passed offline tests and two reviews. **They have not been run in the game.** The surprise-round change is the least certain, because its patch has never met a real surprise turn. If something still fails, please send your whole `output_log.txt`.

You still cannot open a turn-based fight from exploration with Mounted Charge. Wait for the rider's turn.

**Known limit.** If the rider gets an attack of opportunity while the charge attack is still finishing, the mount may skip its attack. A critical hit with Outflank or Seize the Moment can cause this. In 0.2.25 the mount never attacked after a charge.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.26-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.2.26.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.2.25 and load your pre-upgrade save. See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
