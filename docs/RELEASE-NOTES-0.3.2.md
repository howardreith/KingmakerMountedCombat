# Mr. Bard's Kingmaker Mounted Combat 0.3.2

## The Cavalier no longer disappears beside Evocation Plus

With Call of the Wild and Evocation Plus installed, the Cavalier was missing from character creation, and so were the Horse and the Riding Dog. Now all three are there.

- **Cause:** Evocation Plus adds its companion Sir Maximus to the Ranger's list. Mounted Combat accepted only two exact versions of that list and switched its own mounts off when it found another entry.
- **Now:** Mounted Combat keeps valid companions that other mods add at the end of the list and puts the Horse and the Riding Dog behind them. This also helps with other mods that add a Ranger companion in the same way.
- **What stays the same:** Rangers keep Sir Maximus. He cannot be ridden and is not a Cavalier's mount. Rules and saves are unchanged.

## What we verified

- **Run in the game** with exactly this file: two automatic games passed, one with Call of the Wild and 15 other mods, one with Mounted Combat alone. The Cavalier was registered in both, and Halfling Cavaliers rode the Horse and the Riding Dog.
- **Checked outside the game:** the list with Sir Maximus in it, on the game's own data types. All offline checks passed ([details](evidence/release-0.3.2/INDEX.md)).

**Not tried in the game:** Evocation Plus itself together with this version. If the Cavalier is still missing for you, please send us Unity Mod Manager's log, `Kingmaker_Data\Managed\UnityModManager\Log.txt` in the game's folder, before you start the game again. It gives the reason and the place in the list.

## Known issues

A mod that removes or reorders the Ranger's own companions, or that adds one in an unusual way, still makes the Horse, the Riding Dog and the Cavalier unavailable ([details](RANGER-LIST-OTHER-MODS.md)).

The [known issues of 0.3.0](RELEASE-NOTES-0.3.0.md#known-issues) still apply, except the riding in turns repaired in 0.3.1. With the Gunslinger mod (Tabletop Expansion), the automatic escape for a mount held by Black Tentacles stays switched off until that mod is updated for this version.

## Install and rollback

1. Close Kingmaker and back up your saves. Keep a save from before the upgrade.
2. With Unity Mod Manager 0.31.1 or later installed, extract the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.3.2-release-diagnostic.zip` into the game's `Mods` folder, replacing the previous copy.
3. Start the game and confirm that Unity Mod Manager shows version 0.3.2.

The mounted save format remains at schema 4. To roll back, close the game, restore 0.3.1 **together with the other mods you had then**, and load your save from before the upgrade: 0.3.1 beside Evocation Plus loses the Horse, the Riding Dog and the Cavalier again. **A campaign with a Cavalier, or where a character has chosen Cavalier as the favored class, cannot go back further than 0.3.0.** See [current support](CURRENT-SUPPORT.md) and [known issues](CURRENT-KNOWN-ISSUES.md).
