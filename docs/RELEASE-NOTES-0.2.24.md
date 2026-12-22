# Mr. Bard's Kingmaker Mounted Combat 0.2.24

## Mounted attacks and opening Charge

- **Real-time reach weapons with Proper Flanking 2.** Turning the horse in place could swing the rider too close to an enemy and interrupt an ordinary attack. When a turn would cross the weapon's minimum range, the horse now holds its heading and the rider aims at the enemy. Safe turns still work.
- **Turn-based melee.** A rejected path preview could cause the game to discard an otherwise legal mounted attack. The mod now keeps the selected attack long enough to check whether the rider can strike in place or reach the target by a legal route. This fix also applies without Proper Flanking 2.
- **Opening Mounted Charge.** A Charge ordered before combat could disappear if combat started before the rider moved. The rider now keeps that order in real time, including when you issue it while paused and then resume.

## What we verified

In Kingmaker 2.1.7b, the [previously interrupted longspear attack](CROWDED-ATTACKS.md) completed with one standard action and missed on the roll. A second attack turned safely and hit. The second rider position differed from the planned position, so the exact minimum-range comparison remains open. [Opening Charge](OPENING-CHARGE.md) delivered one charged rider attack in both real-time tests.

The turn-based path fix passed offline tests. The original report of a crowded mouse click and an unexpected opportunity attack remains open. A full retreat with a reach weapon and an earlier turn-based reach failure still need in-game verification. Turn-based and surprise-round Charge restrictions are unchanged.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.24-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.2.24.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.2.23 and load your pre-upgrade save. See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
