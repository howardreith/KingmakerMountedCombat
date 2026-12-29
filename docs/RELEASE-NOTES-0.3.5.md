# Mr. Bard's Kingmaker Mounted Combat 0.3.5

One repair for turn-based combat. Nothing new to learn, and no change to your saves.

## Attack from the saddle after a scene interrupts a fight

If a scene ended a turn-based fight and the enemies attacked again at once, the rider stayed in the saddle but could not attack in the new fight without dismounting first. It was reported from the fight against Irovetti in Pitax, and any scene of that kind could cause it.

- **Cause:** a rider and mount share one turn only if the mod knows the pair before a fight begins. After such a scene the game ends the old fight and begins the next in the same instant, too fast for the mod. The mount then got a turn of its own, and every attack from the saddle was refused.
- **Now:** the pair is ready in time. In the new fight the two share their turn, and the rider can attack from the saddle at the usual cost. Nobody gets an extra action or turn out of it.
- **Also:** if a rider drops out of a fight or dismounts, the mount waits for the next round. A scene in the same fight no longer cuts that short, and a scene that ends the fight no longer carries the wait into the next one.

## What we verified

- **In the game, on the second PC:** a scene ended a fight in the rider's own turn and the next one began at once. The rider struck from the saddle in the first shared turn, then rode up to the enemy and struck again in the next round. The mount got no turn of its own. A second game with eight mounted charges on the Bear passed too.
- **One check of a third game failed:** the unclear message listed first under the known issues. We publish 0.3.5 with it.
- **Not run in the game:** the fight against Irovetti itself, and a Mounted Charge right after such a scene.
- **Not run in a game:** the released file itself. The second PC builds its own copy from the same source.
- See [cause and rule](ENCOUNTER-RESTART.md) and [the checks of this release](evidence/release-0.3.5/INDEX.md).

## Known issues

- **Unclear message when the mount has no movement left:** in turn-based combat, an order to ride after the mount's last step can end with "Mounted ground movement ended: Interrupt." instead of "The mount has no movement available in this paired activation." Nobody moves and it costs nothing; end the turn as usual. The code behind it has not changed since 0.3.1. We plan to correct it in the next version.
- **Rare:** if a Mounted Charge is still being finished when the scene ends the fight and the next one begins, that rider may still have to dismount to attack in the new fight. The fight after it is normal again.
- A rider or mount who alone leaves a fight that goes on, and then returns, shares no turn for the rest of that fight, as before.
- The known issues of [0.3.4](https://github.com/howardreith/KingmakerMountedCombat/blob/v0.3.5/docs/RELEASE-NOTES-0.3.4.md#known-issues) still apply. With the Tabletop Rules Expansion, use its version 0.0.221 or later. This version of Mounted Combat was not run together with it.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.3.5-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.3.5.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.3.4 and load your save from before the upgrade. **A campaign with a Cavalier, or where a character has chosen Cavalier as the favored class, cannot go back further than 0.3.0.** See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
