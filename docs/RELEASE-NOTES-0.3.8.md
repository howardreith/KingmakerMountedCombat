# Mr. Bard's Kingmaker Mounted Combat 0.3.8

Mounted Combat does less work while nothing changes. Nothing about play is meant to change: controls, rules, messages and saves are those of 0.3.7.

## Less work in the background

Up to 0.3.7 the mod rebuilt its lists many times a second, for the action bar, for the search which rider belongs to which mount, and for Mounted Shield, even while nobody was mounted. The game has to clear such garbage away again. The mod now looks whether anything has changed and builds a list only then.

- **Measured outside the game:** one update used 40,838 to 52,911 bytes of memory while nothing changed, and now uses 2,760 to 5,048. The Cavalier class is not in these numbers, so the complete figure is not known.
- **Does the game stutter less?** We do not know. A hitch every few seconds while walking was reported. Its cause is not known, no run has measured it, and this release does not claim to cure it.

## What we verified

- **Outside the game:** the new code in the game's own program files, with one and two mounted pairs, mounting and dismounting, walking and attacking, a shield put on and taken off, an area that unloads and the mod switched off. These checks were repeated on this version, which also holds the eleven Cavalier companions of 0.3.7.
- **In the game, on the second PC, before 0.3.7 was merged in:** a start beside eleven other mods; and with Mounted Combat alone a loot bag used from the saddle, charges on the Bear, turns on the Elk, and a save on the Dog that was loaded again in a new game.
- **Not run in a game:** this version. Neither the released file nor another build of the same source has been started in the game, and no game has been played with this change and the companions of 0.3.7 together. If something about the action bar, Mounted Shield or mounting looks wrong, please report it; 0.3.7 stays available.
- See [what changed and the numbers](LOWER-OVERHEAD.md), [the checks of the change](evidence/lower-overhead/INDEX.md) and [the checks of this release](evidence/release-0.3.8/INDEX.md).

## Known issues

- **After loading a save made in the middle of a turn-based mounted fight, the fight may not end when the last enemy dies.** Seen twice in test games. It is not new in 0.3.8: 0.3.7 and earlier have the same code. A repair is being worked on (#164). Until then, save before or after such a fight, not during it.
- The known issues of [0.3.7](RELEASE-NOTES-0.3.7.md#known-issues) still apply. In particular: **once a Cavalier has chosen one of the nine animals that 0.3.7 added, that save does not work in 0.3.6 or earlier.**
- With the Tabletop Rules Expansion, use its version 0.0.221 or later. This version of Mounted Combat was not run together with that one.

## Install and rollback

1. Close Kingmaker and back up your saves. **Keep a save from before the upgrade.**
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.3.8-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.3.8.

The mounted save format remains at schema 4 and is the one of 0.3.7, so you can go back: close the game and put 0.3.7 in place again. Going back further has the limits named in the [0.3.7 notes](RELEASE-NOTES-0.3.7.md#install-and-rollback). See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
