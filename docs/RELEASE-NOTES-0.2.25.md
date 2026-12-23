# Mr. Bard's Kingmaker Mounted Combat 0.2.25

## Saving and new battles

- **Saves that never finished.** After some scripted fights, such as the wyvern scene in the Hunting Grounds, every save could keep waiting ("Saving after current actions and projectiles finish") and then fail, and new orders such as opening a door were held meanwhile. The most likely cause is an attack left running by a unit that was killed between two hits. Such an attack no longer holds a save.
- **A waiting save no longer holds a new battle.** If combat begins while a save made outside combat is waiting, the save is cancelled with a message and everyone can act at once. This includes a battle you open yourself with an attack or a hostile spell. Healing does not cancel the save. Save again when you are ready.
- **No return to the main menu.** If Mounted Combat has to refuse a save that had already started, you now see a message and keep playing. The previous save stays listed. In 0.2.24 this could return you to the main menu, with the mod switched off in the mod manager.

## What we verified

These changes passed offline tests that recreate the stuck attack. **They have not been run in the game**, so the report behind them (X05) stays open. The cause is inferred: the log of the reported session did not record whether the wyvern was dead for good. If a save still waits or fails, please send your `output_log.txt`: the log now shows what the save is waiting for and why.

While a save waits, for up to 30 seconds, a harmful burst around the caster and a spell aimed at a neutral creature are still held, and a Mounted Charge is refused. An ordinary attack ends the wait.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.25-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.2.25.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.2.24 and load your pre-upgrade save. See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
