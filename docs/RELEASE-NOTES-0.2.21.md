# Mr. Bard's Kingmaker Mounted Combat 0.2.21

Released by owner order on 2026-12-12. An update to [0.2.20](RELEASE-NOTES-0.2.20.md) with one correction: riders caught
by an encounter while travelling on the world map now start the fight mounted. The current support, limits, removal and
rollback contract is [CURRENT-SUPPORT.md](CURRENT-SUPPORT.md). Every issue's status is in the
[current issue ledger](CURRENT-KNOWN-ISSUES.md).

## Fixed

- **A mounted party caught by a random encounter on the world map no longer loses its saddles.** Before, a pair that rode
  onto the world map arrived in the encounter dismounted ("Automatic remount cancelled because combat began"), whether the
  avoidance check failed or the encounter was accepted. On arrival the game wakes the party and enrols it in the fight in
  the same moment; the mod's remount was still waiting for play to settle, and the fight cancelled it.
  - **Each pair that was riding while travelling now starts the encounter mounted.** The mod restores it just before the
    game enrols anyone in the fight, after the party wakes, with every one of its usual checks except that wait. The
    message reads "N mounted relationship(s) restored on arrival from the world map, before the encounter began, without
    Mount or preparation."
  - **The fight begins as it would for a party that was already mounted.** Surprise, initiative, actions and reactions stay
    the game's own. In turn-based combat the rider's turn carries the Horse, and the Horse has no turn of its own. The mod
    cancels no enrolment, rerolls no initiative, uses no Mount ability, and grants or refunds no action or preparation.
  - **Unchanged:**
    - a companion travelling on foot stays on foot, and a pair dismounted by hand stays dismounted;
    - a camp attacked while resting keeps its established rules: the sleepers stay dismounted;
    - an arrival through a door, a peaceful arrival from the world map and a scripted scene keep the ordinary remount once
      play settles;
    - with several riders, a pair that cannot be restored keeps its ordinary outcome and the others still restore.

## Saves and rollback

0.2.21 reads and writes the same save data as 0.2.16 to 0.2.20 (mounted-metadata schema 4), so saves move freely among
them. The correction stores nothing in a save. Going back to 0.2.15 or earlier is as described in the
[0.2.16 notes](RELEASE-NOTES-0.2.16.md#saves-and-rollback).

## Known observations

The [0.2.16](RELEASE-NOTES-0.2.16.md#known-observations), [0.2.18](RELEASE-NOTES-0.2.18.md#known-observations) and
[0.2.19](RELEASE-NOTES-0.2.19.md#known-observations) observations are unchanged. For this change:

- **Not played by automation.** The game's own order of waking and enrolment was read from the installed game code, and the
  correction was checked offline (component cases and contract checks against that code), not in a game: the build machine
  has no combat save to test with.
- **Loading the encounter's own arrival autosave is not covered.** The autosave the game writes on arrival in the encounter
  area loads with the fight about to start; its pairs follow the ordinary remount, which the fight still cancels, so they
  start that fight dismounted. Unresolved; recorded in the issue ledger.
- **After loading a world-map save,** a pair that a cutscene was holding when the party left for the world map counts as a
  rider in the next encounter (a world-map save keeps one kind for all of its pairs). The earlier releases already remount
  such a pair at any peaceful arrival.
- **Log lines.** "Mounted travel departure" (at most 64 per session) records whether each departure from the world map
  qualified for this restore and, if not, why; the "Mounted travel arrival" lines record each pair's decision at arrival.

## Install or upgrade

1. Unity Mod Manager 0.31.1 or later is required, as for 0.2.16.
2. Back up `%USERPROFILE%\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games`.
3. Close the game. Unzip the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.21-release-diagnostic.zip`
   into `<Kingmaker install>\Mods\`, replacing the earlier version.
4. Start the game. UMM lists **Mr. Bard's Kingmaker Mounted Combat** with version `0.2.21`.
