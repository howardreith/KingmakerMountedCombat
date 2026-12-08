# Mr. Bard's Kingmaker Mounted Combat 0.2.17

Released by owner order on 2026-12-07. A small update to [0.2.16](RELEASE-NOTES-0.2.16.md) with one change to turn-based
mounted ranged attacks. The current support, limits, removal and rollback contract is
[CURRENT-SUPPORT.md](CURRENT-SUPPORT.md). Every issue's status is in the [current issue ledger](CURRENT-KNOWN-ISSUES.md).

## Changed

- **Turn-based: no repeated warning for a mounted archer without a Standard action.** A mounted archer whose Standard
  action is unavailable (spent, or blocked, for example by nausea) no longer raises the "no Standard action left" banner
  and combat-log line on every attack click. 0.2.16 already did this for melee. The action bar already shows that the
  action is unavailable. The attack is still refused and nothing is spent: neither the rider nor the Horse attacks or
  loses an action. A refusal with a specific reason still shows its warning once.

## Saves and rollback

0.2.17 reads and writes the same save data as 0.2.16 (mounted-metadata schema 4), so saves move freely between the two.
Going back to 0.2.15 or earlier is as described in the
[0.2.16 notes](RELEASE-NOTES-0.2.16.md#saves-and-rollback): use the save you kept from before upgrading to 0.2.16.

## Known observations

Unchanged from [0.2.16](RELEASE-NOTES-0.2.16.md#known-observations). This change has not been played in the game.

## Install or upgrade

1. Unity Mod Manager 0.31.1 or later is required, as for 0.2.16.
2. Back up `%USERPROFILE%\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games`.
3. Close the game. Unzip the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.17-release-diagnostic.zip`
   into `<Kingmaker install>\Mods\`, replacing the earlier version.
4. Start the game. UMM lists **Mr. Bard's Kingmaker Mounted Combat** with version `0.2.17`.

## Testing

Recorded after qualification of the packaged commit.
