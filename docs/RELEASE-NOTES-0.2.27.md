# Mr. Bard's Kingmaker Mounted Combat 0.2.27

## The mounted rider's full attack

- **Full attack by default in turn-based combat.** A melee rider now makes all attacks beside an enemy, or when the mount only has to take a five-foot step to reach one. Before, the cursor often fell back to a single attack.
- **The tabletop rule for movement.** If the mount has moved more than a five-foot step this turn, the rider makes one melee attack. This includes a separate move before the attack, which used to allow a full attack. The game's five-foot step is 7.5 feet long. Archers keep their full attack.
- **The short approach is a five-foot step.** No enemy may attack the mount or the rider for leaving its reach during the step, and the mount keeps its own full attack. After a step the mount cannot ride on that turn. To ride instead, right-click to the single attack with a move.
- **Riding on.** If the mount did not step, it can still move after the rider's full attack.
- **Your right-click choice of a full or a single attack stays** when the pointer leaves the enemy and returns. For a single attack from a distance the mount then rides instead of stepping.

## Mounted Charge

- **Mounted Charge can open a turn-based fight** from exploration, like the ordinary Charge. Select the rider alone. The battle starts, the rider acts first in most cases, and the mount attacks once after the charge.
- **The mount no longer skips its attack** after a charge when the rider makes an attack of opportunity at the same moment.

## What we verified

These changes passed offline tests and reviews. **They have not been run in the game.** Opening a turn-based fight with Mounted Charge is the least certain, because only the game can show the real start of a battle. If something fails, please send your whole `output_log.txt`.

**Known limits.** While you hover an enemy, the action panel no longer shows the cost of the ride. At the far edge of a step the mount rides instead of stepping, so it makes one attack; the rider still makes all of theirs.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.27-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.2.27.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.2.26 and load your pre-upgrade save. See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
