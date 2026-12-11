# Mr. Bard's Kingmaker Mounted Combat 0.2.20

Released by owner order on 2026-12-11. An update to [0.2.19](RELEASE-NOTES-0.2.19.md) with one compatibility correction for
players who also run the Proper Flanking 2 mod. The current support, limits, removal and rollback contract is
[CURRENT-SUPPORT.md](CURRENT-SUPPORT.md). Every issue's status is in the [current issue ledger](CURRENT-KNOWN-ISSUES.md).

## Fixed

- **With Proper Flanking 2 installed, a mounted pair no longer counts as cover for itself.** Proper Flanking 2 refuses an
  attack of opportunity whenever any creature stands between the attacker and the target, and a seated rider stands inside
  the Horse's body, so the Horse was always "in the way" of the rider and the rider of the Horse. Every attack of
  opportunity against or by either member of a mounted pair was refused: a mounted archer next to wolves drew none (the
  report behind this release), and the Horse and its rider never made one. Now, when Proper Flanking 2 asks who gives cover,
  a mounted rider and their own mount do not count for each other.
  - **Attacks of opportunity** against the rider, against the mount, and by either of them reach the game's own rules again.
    The game still decides whether an action provokes, whether an enemy may react, and the attack itself; the mod makes no
    attack and spends nothing.
  - **Soft cover from the pair itself is gone.** Proper Flanking 2 used the same check for its +2/+4 soft-cover armour
    class, so the Horse gave the rider (and the rider gave the Horse) cover against some attacks, and gave the rider's
    targets cover against the rider's arrows. Those bonuses no longer come from the pair's own partner.
  - **All other cover stays exactly as Proper Flanking 2 decides it:** cover from any other creature, alone or beside the
    partner; a mounted pair standing between two other units; another pair's rider or mount; a riderless horse.
  - **Proper Flanking 2 is not required, and its files and settings are not touched.** The correction attaches to it while
    the game runs, whichever of the two mods loads first. A version of Proper Flanking that differs from the one this was
    built against (1.2.3-2.1) is left alone, and the log says so in one line.

## Changed, with Proper Flanking 2 installed

- **Royon and his Horse now make attacks of opportunity of their own**, and spend their reactions on them, as any other
  unit does. Before, each partner's presence refused them.
- **Coordinated Shot is unchanged.** Proper Flanking 2's Coordinated Shot checks cover by its own route, which this
  release leaves as it was: the Horse can still block the rider's Coordinated Shot bonus when it is actually in the line of
  fire.
- **Genuine cover still refuses attacks of opportunity outright,** as Proper Flanking 2 intends, even when it adds no armour
  class.

## Saves and rollback

0.2.20 reads and writes the same save data as 0.2.16 to 0.2.19 (mounted-metadata schema 4), so saves move freely among
them; the correction stores nothing in a save and adds no fact, buff or setting. Going back to 0.2.15 or earlier is as
described in the [0.2.16 notes](RELEASE-NOTES-0.2.16.md#saves-and-rollback).

## Known observations

The [0.2.16](RELEASE-NOTES-0.2.16.md#known-observations), [0.2.18](RELEASE-NOTES-0.2.18.md#known-observations) and
[0.2.19](RELEASE-NOTES-0.2.19.md#known-observations) observations are unchanged. For this change:

- **Not played by automation.** The correction was checked by running Proper Flanking 2's own installed cover code with and
  without it, not in a game: the build machine has no combat save to test with.
- **One log line.** At start the log says `Proper Flanking 2 compatibility bound (...)`, or why it was not. The playtest
  build's per-attack diagnostic lines are off in this release.
- **Another mod that rewrites the same Proper Flanking method later** could hide the correction; the log then says it was
  lost. None is known.

## Install or upgrade

1. Unity Mod Manager 0.31.1 or later is required, as for 0.2.16.
2. Back up `%USERPROFILE%\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games`.
3. Close the game. Unzip the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.20-release-diagnostic.zip`
   into `<Kingmaker install>\Mods\`, replacing the earlier version.
4. Start the game. UMM lists **Mr. Bard's Kingmaker Mounted Combat** with version `0.2.20`.
