# Mr. Bard's Kingmaker Mounted Combat 0.2.18

Released by owner order on 2026-12-09. An update to [0.2.17](RELEASE-NOTES-0.2.17.md) with one change to turn-based
mounted ranged attacks. The current support, limits, removal and rollback contract is
[CURRENT-SUPPORT.md](CURRENT-SUPPORT.md). Every issue's status is in the [current issue ledger](CURRENT-KNOWN-ISSUES.md).

## Changed

- **Turn-based: the Horse joins a mounted archer's attack on an enemy within its reach.** When a mounted rider attacks
  with a ranged weapon and the target is already within the mount's melee reach, the rider makes its normal attacks and
  then the mount makes its own natural attacks on the same target, in the same activation, with no second click. Until
  now a turn-based ranged order never used the Horse ([0.2.16](RELEASE-NOTES-0.2.16.md#changed)); real-time combat
  already worked this way. This applies with paired activation, the default.
  - **Each uses only its own actions.** The mount makes its full routine when it is entitled to one. A mount that has
    already used its Standard action, ended its turn, is delaying or cannot attack does not join, and no warning
    appears.
  - **The mount never moves to join.** If the target is in bow range but outside the mount's reach, only the rider
    shoots, the pair stays where it is, and the mount keeps its actions and movement.
  - **A rider without a Standard action can still send the mount.** When the rider's Standard action is spent and the
    mount's is not, an enemy within the mount's reach shows the attack cursor and one click makes the mount attack, as
    for melee. The "no Standard action left" warning stays quiet, as in 0.2.17.
  - **One order, one routine each.** Repeated clicks do not add attacks. If the rider's shots kill the target, the mount
    does not pick another enemy by itself. Stop, a new order or a dismount before the mount's attack cancels it.
- **Attack cursor.** The mounted attack cursor no longer appears while the rider is under a condition that prevents
  attacking, or while the rider's previous command is still running; the game would not take that click as an attack.

## Saves and rollback

0.2.18 reads and writes the same save data as 0.2.16 and 0.2.17 (mounted-metadata schema 4), so saves move freely among
the three. Going back to 0.2.15 or earlier is as described in the
[0.2.16 notes](RELEASE-NOTES-0.2.16.md#saves-and-rollback): use the save you kept from before upgrading to 0.2.16.

## Known observations

The [0.2.16 observations](RELEASE-NOTES-0.2.16.md#known-observations) are unchanged. For this change:

- **An interrupted rider ends the order.** If the rider is stopped after its ranged order has started (for example by
  nausea, or by a stun after its first shot), the order ends and the mount does not attack; click again to send the
  mount. Melee orders behave the same way.
- **Real time, as in 0.2.17 and earlier.** If the target steps out of the mount's reach after the mount has been sent,
  the archer's continuing order ends too. A rider who switches from a ranged to a melee weapon during an order can cause
  the mount to approach.
- **Cursor delay.** The attack cursor can take a fraction of a second (up to 14 frames) to follow a change in the
  mount's line of sight when nobody moves. The click itself always checks again.

## Install or upgrade

1. Unity Mod Manager 0.31.1 or later is required, as for 0.2.16.
2. Back up `%USERPROFILE%\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games`.
3. Close the game. Unzip the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.18-release-diagnostic.zip`
   into `<Kingmaker install>\Mods\`, replacing the earlier version.
4. Start the game. UMM lists **Mr. Bard's Kingmaker Mounted Combat** with version `0.2.18`.

## Testing

- **Package:** `KingmakerMountedCombat-0.2.18-release-diagnostic.zip`, SHA-256
  `aed74b45cda2580bb999c7ff6746ed8fce9bc02943f5b1b1b14be214669c44ed` (DLL
  `457c2d25abdc8b8c1fe52d266e26a3bc2a6a4a61d1c692ee04cb38aa97eb4edf`), validator 12/0. Its members are exactly
  `KingmakerMountedCombat/Info.json` and `KingmakerMountedCombat/KingmakerMountedCombat.dll`, and Python's `zipfile`
  extracts the folder with both files. The release tag points to the commit that built it.
- **Candidate checks (Windows, Kingmaker), all passed on the packaged commit:** build; 1,603 component checks; 154 source
  checks; the turn-based approach suite; the runtime harness 287/0; the paired-activation contracts; the runtime-artifact
  manifest contract; 844 Kingmaker assembly contracts; the attack-orders suite (attack-path harness 1,130/0, including
  the new mounted-archer follow-through checks); Horse seat; Horse Trip; Horse Bite; Mounted Shield; package admission
  and reuse; qualification packaging; base-game isolation 121/0; and the startup-smoke rewrite check. They ran in two
  blocks of 15.0 and 12.1 minutes.
- **The change itself, offline.** On 0.2.17's code the new mounted-archer checks fail exactly where the Horse should
  join (10 of 22) and pass with the change. It was reviewed independently three times before acceptance
  ([handoff](RANGED-MOUNT-FOLLOW-THROUGH.md)).
- **In the game: startup.** A guarded startup run on the exact ZIP passed on both sides: the game loaded 0.2.18 with no
  errors, and the launcher restored the Mods folder and saves exactly. ZFavoredClass's own blueprint-list rewrite was
  verified and recorded, as for 0.2.16.
- **In the game: combat.** No automated combat check was run: the build machine has no combat fixture for this mod.
  The owner accepted the change on 2026-12-09. The mod's own in-game test rows that still expect the earlier rule (no
  Horse attack after an adjacent bow shot) are not yet revised; they are test code and do not affect play.
- Records: `docs/evidence/release-0.2.18/` and the first section of `CURRENT.md`.
