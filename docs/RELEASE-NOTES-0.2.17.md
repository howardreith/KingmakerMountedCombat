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

- **Package:** `KingmakerMountedCombat-0.2.17-release-diagnostic.zip`, SHA-256
  `a634c75d587c39891720362dd911da819c463be7054a4afab516a01f376720ca` (DLL
  `dcaa6cf017f531f64faf56c4667ce6f2bc358d0efb22f84ace1fa81762da222b`), validator 12/0. Its members are exactly
  `KingmakerMountedCombat/Info.json` and `KingmakerMountedCombat/KingmakerMountedCombat.dll`, and Python's `zipfile`
  extracts the folder with both files. The release tag points to the commit that built it.
- **Candidate checks (Windows, Kingmaker), all passed on the packaged commit:** build; 1,601 component checks; 154 source
  checks; the turn-based approach suite; the runtime harness 287/0; the paired-activation contracts; the runtime-artifact
  manifest contract; 844 Kingmaker assembly contracts; the attack-orders suite (attack-path harness 1,064/0, including the
  new mounted-archer click check); Horse seat; Horse Trip; Horse Bite; Mounted Shield; package admission and reuse;
  qualification packaging; base-game isolation 121/0; and the startup-smoke rewrite check. They ran in two blocks of
  20.7 and 12.6 minutes.
- **In the game: startup.** A guarded startup run on the exact ZIP passed on both sides: the game loaded 0.2.17 with no
  errors, and the launcher restored the Mods folder and saves exactly. ZFavoredClass's own blueprint-list rewrite was
  verified and recorded, as for 0.2.16.
- **Not played.** The change itself was not exercised in the game; its offline click check is in the attack-path harness.
- Records: `docs/evidence/release-0.2.17/` and the first section of `CURRENT.md`.
