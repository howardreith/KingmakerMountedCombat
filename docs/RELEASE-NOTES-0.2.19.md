# Mr. Bard's Kingmaker Mounted Combat 0.2.19

Released by owner order on 2026-12-11. An update to [0.2.18](RELEASE-NOTES-0.2.18.md) with one correction to mounted
ranged attacks. The current support, limits, removal and rollback contract is
[CURRENT-SUPPORT.md](CURRENT-SUPPORT.md). Every issue's status is in the [current issue ledger](CURRENT-KNOWN-ISSUES.md).

## Fixed

- **A mounted archer's shot provokes attacks of opportunity, as the same shot does on foot.** A rider who fired a bow,
  crossbow or other ranged weapon with a melee enemy standing at the mount usually drew no attack of opportunity, where
  the same character on foot would have. The game measures an enemy's reach to the rider's own position, which is the
  saddle, inside the mount's larger body: an enemy that walked up to the pair and stopped at the Horse was within reach
  of the Horse and just short of the rider. Now an enemy that the game counts as engaging the mount, and that can see
  the rider, also threatens the rider's ranged attacks. This applies in turn-based and in real-time combat.
  - **The game still decides everything else.** Whether the shot provokes at all (Point-Blank Master and the game's
    other exemptions apply as on foot), whether the enemy may react (a reaction left, able to act, a melee threat) and
    the attack itself, with its roll, damage and the spending of the reaction, are the game's own. The mod makes no
    attack and spends nothing.
  - **The reaction is aimed at the rider,** never at the mount.
  - **Each shot counts, as on foot.** Every arrow of a full attack can provoke, and an enemy needs a reaction for each
    one it answers.
  - **Nothing else changes.** Melee, the mount's own attacks, movement, spell casting and the Horse's follow-through
    after the rider's shots ([0.2.18](RELEASE-NOTES-0.2.18.md#changed)) work as before. An enemy pressed close enough to
    reach the saddle already reacted in 0.2.18 and still does.

## Saves and rollback

0.2.19 reads and writes the same save data as 0.2.16, 0.2.17 and 0.2.18 (mounted-metadata schema 4), so saves move
freely among the four; the correction stores nothing in a save. Going back to 0.2.15 or earlier is as described in the
[0.2.16 notes](RELEASE-NOTES-0.2.16.md#saves-and-rollback): use the save you kept from before upgrading to 0.2.16.

## Known observations

The [0.2.16](RELEASE-NOTES-0.2.16.md#known-observations) and [0.2.18](RELEASE-NOTES-0.2.18.md#known-observations)
observations are unchanged. For this change:

- **Order among several enemies.** Enemies pressed close enough to reach the saddle react first, in the game's own
  order; enemies that reach only the mount's body react after them. On foot the game would use one order for all of
  them. Who reacts, how often and at whom is the same.
- **Spells are unchanged.** A mounted rider's ranged spell (a ray or other ranged touch) and the casting itself behave
  as in 0.2.18: with the enemy at the Horse and short of the saddle there is neither a defensive-casting check nor an
  attack of opportunity.
- **An enemy that cannot see the mount.** An enemy that sees the rider, reaches only the mount's body, and from which
  the mount alone is hidden does not react, as in 0.2.18.
- **Other mods that change engagement.** The correction reads engagement as the running game reports it, so a mod that
  changes who engages whom is followed as the game applies it to the mount; Call of the Wild 1.14.4c-2.1 was checked
  this way. Review found five sequences in which another mod's callback ends a unit's engagements, or fails, while this
  mod is reading the game's engagement refresh; they are recorded, not corrected, and none was found to arise with the
  mods installed on the build machine ([handoff](MOUNTED-RANGED-AOO-PROVOCATION.md#scope-limits-recorded)).
- **No log lines.** The playtest builds wrote one diagnostic log line for each affected shot. The release writes none.

## Install or upgrade

1. Unity Mod Manager 0.31.1 or later is required, as for 0.2.16.
2. Back up `%USERPROFILE%\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games`.
3. Close the game. Unzip the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.19-release-diagnostic.zip`
   into `<Kingmaker install>\Mods\`, replacing the earlier version.
4. Start the game. UMM lists **Mr. Bard's Kingmaker Mounted Combat** with version `0.2.19`.
