# Mr. Bard's Kingmaker Mounted Combat 0.3.1

## Riding in turn-based combat works again

In turn-based combat a mounted pair could be refused every walk, with "The mount has no movement available in this paired activation." Now the mount has its movement in each of the pair's turns.

- **Who had the fault:** we saw it with Mounted Combat alone and with Mounted Combat beside Tabletop Expansion. With Bag of Tricks installed it did not appear. It was in 0.3.0 and 0.2.30, and very likely in earlier versions.
- **What stays the same:** once the mount has used its movement, a further walk is refused, as the rules ask. Real-time play, walking on foot, rules and saves are unchanged.
- **What you may notice:** if you click an enemy that is out of reach, the mount can now walk there and spend its movement.

## What we verified

- **Run in the game** on a second PC, built from exactly this release's source: three automatic games passed. A mounted pair walked in turns with Mounted Combat alone and beside Tabletop Expansion. Walking on foot, riding in real time and the refusal after the movement is spent behaved as they should. The old version had refused the same walks.
- **All offline checks passed**, one of them after its own test setup was completed ([details](evidence/release-0.3.1/INDEX.md)). The exact file in the ZIP was not started in the game.

**Not tried in the game:** switching the mod off and on in one session.

## Known issues

The [known issues of 0.3.0](RELEASE-NOTES-0.3.0.md#known-issues) still apply, except the one repaired here. With the Gunslinger mod (Tabletop Expansion), the automatic escape for a mount held by Black Tentacles stays switched off until that mod is updated for this version.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.3.1-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.3.1.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.3.0 and load your save from before the upgrade. **A campaign with a Cavalier, or where a character has chosen Cavalier as the favored class, cannot go back further than 0.3.0.** See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
