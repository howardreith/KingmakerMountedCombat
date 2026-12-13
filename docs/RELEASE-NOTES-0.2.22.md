# Mr. Bard's Kingmaker Mounted Combat 0.2.22

Released by owner order on 2026-12-13. An update to [0.2.21](RELEASE-NOTES-0.2.21.md) with one correction: a mounted
rider who clicks a Mudleaf, or another ordinary skill-check object, from a distance is now carried to it. The current
support, limits, removal and rollback contract is [CURRENT-SUPPORT.md](CURRENT-SUPPORT.md). Every issue's status is in the
[current issue ledger](CURRENT-KNOWN-ISSUES.md).

## Fixed

- **A mounted rider's click on a Mudleaf now brings the pair to the plant.** Before, a rider who clicked a reachable
  Mudleaf from a distance stayed where they were. The game gave the walk to the rider, whose own movement the mount
  carries, so nothing moved and the click never finished.
  - **One click is enough.** The mount carries the rider to the object, and the game then resolves the original
    interaction once, with the rider still in the saddle. The message reads "Mounted skill check accepted: Horse approach,
    rider attempts."
  - **The roll is the game's own.** The check, its DC, its range and its outcome are the object's own. A failed Lore
    (Nature) roll is a normal result: on a Mudleaf it deals damage and the plant is spent, exactly as on foot. The mod
    makes no roll, moves no one closer by teleport, and never dismounts the rider.
  - **It covers ordinary checks, not only the Mudleaf.** It applies to an object whose skill check only gives or takes
    items, deals damage, grants experience, adds fatigue, shows or hides things, or plays an effect, sound or bark. The
    mod reads this from the object itself; no plant name, area, DC or object identity is listed.
  - **A newer order wins.** A ground click, a push of the stick or a new attack order given while the mount is still on
    its way cancels the pending check, as it would on foot. The abandoned object is not checked later.
  - **If the mount cannot reach the object,** the approach ends with "Mounted skill check cancelled: Horse cannot reach
    the target (...)", with no roll.
- **Unchanged:**
  - a skill check that moves the party, starts a dialog or a cutscene, runs a scripted command, carries a trap, or does
    anything else outside the ordinary set keeps 0.2.21's behaviour (the bridges and Candlemere's "Wade through" are
    examples);
  - with several companions selected, the game still chooses who makes the check; if it chooses someone other than the
    rider, that companion walks on foot and the pair stays where it is;
  - chests, corpses, doors and traps keep their existing mounted handling, and a dismounted character is unaffected.

## Saves and rollback

0.2.22 reads and writes the same save data as 0.2.16 to 0.2.21 (mounted-metadata schema 4), so saves move freely among
them. The correction stores nothing in a save. Going back to 0.2.15 or earlier is as described in the
[0.2.16 notes](RELEASE-NOTES-0.2.16.md#saves-and-rollback).

## Known observations

The [0.2.16](RELEASE-NOTES-0.2.16.md#known-observations), [0.2.18](RELEASE-NOTES-0.2.18.md#known-observations),
[0.2.19](RELEASE-NOTES-0.2.19.md#known-observations) and [0.2.21](RELEASE-NOTES-0.2.21.md#known-observations)
observations are unchanged. For this change:

- **Not played by automation, and not yet played by the owner.** The click path was read from the installed game code and
  the Mudleaf from the installed scene files. The correction was checked offline (component cases, and contract checks
  that run the mod's own reader on the game's own objects), not in a game: the build machine has no combat save to test
  with, and the owner's check with the playtest package had not been reported when the release was ordered.
- **Turn-based combat** uses the existing mounted approach rules. A Mudleaf can be used in combat, but no turn-based skill
  check was exercised.
- **Scripted skill checks** (the second "Unchanged" item above) still do not bring the pair over from a distance. Ride up
  to them first.
- **Log lines.** "Mounted carried approach bound" and "Mounted carried approach terminal" with
  `kind=SkillCheckInteraction` record a carried check. "Mounted skill check left to the native approach" (once per click,
  at most 32 a session) names an object the mod did not carry and why. "Mounted ground order ended the rider's pending
  order" (or "stick movement", "attack order") records a cancelled check.

## Install or upgrade

1. Unity Mod Manager 0.31.1 or later is required, as for 0.2.16.
2. Back up `%USERPROFILE%\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games`.
3. Close the game. Unzip the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.22-release-diagnostic.zip`
   into `<Kingmaker install>\Mods\`, replacing the earlier version.
4. Start the game. UMM lists **Mr. Bard's Kingmaker Mounted Combat** with version `0.2.22`.
