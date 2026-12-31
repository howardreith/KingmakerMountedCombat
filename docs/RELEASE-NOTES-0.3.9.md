# Mr. Bard's Kingmaker Mounted Combat 0.3.9

A rider made larger or smaller by a spell can ride, as long as the companion is larger. And a loaded turn-based mounted fight ends again when the last enemy falls.

## Riders under Enlarge Person or Reduce Person

- **The rule is now the current sizes of both:** the companion must be at least one size category larger than its rider at that moment. An enlarged human (Large) can ride a Horse or Mammoth under Animal Growth (Huge). Before, a rider under a size spell was refused until the spell ended.
- **When a spell ends during the ride:** if the companion is still larger, the ride goes on. If not, the rider gets off, unharmed and without spending an action.
- **When a spell ends on the way to the mount** (in real time), the rider comes closer and mounts. In turn-based combat the clock stands still during a walk, so this cannot happen there.
- **Seat and saddle** fit the size of the moment. The rider keeps the seat of their own natural body.
- **Unchanged:** the rider's natural size must be Small or Medium, it must be the rider's own companion, and nobody may be polymorphed. A Medium body reduced to Small gets no place on the Riding Dog.

## Repaired

- **After loading a save made in a turn-based mounted fight, the fight did not end when the last enemy died.** Earlier releases have this fault, 0.3.8 included.
- **Saving as a spell ends:** a save in combat now waits until the rider is off, and the game stays paused if it was. If one of several mounted pairs no longer fits when an exploration save is loaded, only that rider stands on foot; the others ride on.

## What we verified

- **In the game,** with test plans on two PCs and builds of the same change made before this release: the walk to a Huge Horse and Mammoth with the spell ending on the way; mounting, riding, attacks at the edge of reach and getting off with a Large rider; both spells ending during a ride; saves in and out of combat with their loads, also with two mounted pairs. Failed runs are listed too, with their causes ([all runs](../CURRENT.md)).
- **One more game on this release's own source** is a condition of publishing it; it is named in the checks below.
- **Only outside the game:** a Gargantuan rider on a Colossal mount, and riders several sizes too small for their Riding Dog. No ordinary spells are known to make such a pair. The legs of a rider far too small sink into the saddle.
- **Not tried:** the spells cast by hand. The test plans give the same timed effects directly.
- See [the checks of this release](evidence/release-0.3.9/INDEX.md).

## Known issues

- **A Medium rider on a Huge mount has nearly straight legs** and looks as if standing. This is as before. The boots of a **Large rider on a Huge Horse** sink up to 14 cm into the coat.
- **A Halfling's left boot can briefly clip into a Riding Dog's coat during an idle animation,** including when both are enlarged. The last test of this ride failed for it: the game run itself passed, but up to 34% of the boot was covered, and the test allows 25%. The owner accepted this as a cosmetic fault for this release; the repair will come separately.
- **If the rider or the mount takes another body during a ride** (a wild shape, for example), the ride ends as it should, but the rider stays in the air at seat height. Mount again and get off to set the rider down. Earlier releases do the same.
- The known issues of [0.3.7](RELEASE-NOTES-0.3.7.md#known-issues) still apply, except the one about riders whom a spell has made larger or smaller. In particular: **once a Cavalier has chosen one of the nine animals that 0.3.7 added, that save does not work in 0.3.6 or earlier.**
- With the Tabletop Rules Expansion, use its version 0.0.221 or later. This version of Mounted Combat was not run together with that one.

## Install and rollback

1. Close Kingmaker and back up your saves. **Keep a save from before the upgrade.**
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.3.9-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.3.9.

The mounted save format remains at schema 4. To go back to 0.3.8, first let every rider under a size spell get off and save, then close the game and put 0.3.8 in place again: 0.3.8 does not accept such a pair. Going back further has the limits named in the [0.3.7 notes](RELEASE-NOTES-0.3.7.md#install-and-rollback). See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
