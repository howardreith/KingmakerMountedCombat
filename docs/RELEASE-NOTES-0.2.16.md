# Mr. Bard's Kingmaker Mounted Combat 0.2.16

Released by owner order on 2026-12-07. This update to [0.2.15](RELEASE-NOTES-0.2.15.md) collects the 0.2.16 alphas:
the Mounted Shield feat, the Unity Mod Manager 0.31.1 baseline and the Mounted Melee Repair with its two rounds of
playtest fixes. The owner playtested
[0.2.16-alpha.9](https://github.com/howardreith/KingmakerMountedCombat/releases/tag/v0.2.16-alpha.9) and accepted it
on 2026-12-07 ("This passes my playtest"). This release has the same game code as alpha.9. Only the version label and
the package's ZIP layout changed (see [Testing](#testing)). The current support, limits, removal and rollback contract is
[CURRENT-SUPPORT.md](CURRENT-SUPPORT.md). Every issue's status is in the [current issue ledger](CURRENT-KNOWN-ISSUES.md).

**Before you upgrade:** update Unity Mod Manager to **0.31.1 or later**, and keep a save from before the upgrade. Saves
made with 0.2.16 cannot go back to 0.2.15 with their mounted pairs (see [Saves and rollback](#saves-and-rollback)).

## Added

- **Mounted Shield** (feat; requires Mounted Combat and Shield Focus). While mounted with an effective physical shield,
  your mount gains a Shield bonus to AC equal to the shield's base shield bonus + 1 (Shield Focus), + 1 more with Greater
  Shield Focus. Enhancement does not count. The same amount is added once to your Mounted Combat check to negate a hit
  on the mount.

## Changed

- **Unity Mod Manager minimum is now 0.31.1** (0.2.15 declared 0.28.2).
- **The Horse joins the pair's attack.** After the rider strikes, a ready Horse makes its own attack on the same target
  in the same activation, with no separate order. A Horse that has already acted, ended its turn, is delaying or is not
  yet prepared does not attack, and a ranged order never spends the Horse.
- **Turn-based attack approach.** An attack on a target just out of reach moves the pair into reach with the mount's
  legal movement, then attacks. A route that is blocked, too long or without a clear line is refused cleanly: nothing
  is spent and the previous order stays.
- **Turn-based: the Horse makes its full attack.** A Horse that has not moved and has several natural attacks makes its
  full routine.
- **Full attacks across kills.** When the target of your melee click dies, a routine with swings left continues on the
  next enemy within reach, as the game does. The partner (rider or Horse) then gets one routine on the nearest enemy it
  can strike without moving, if it can attack at that moment and has not had one since the first kill. Nothing more
  starts until you click again. AI-chosen targets, ranged attacks and charges end with their target as before.
- **Real-time melee.** An idle mounted melee pair with AI on engages the nearest enemy when combat begins. An explicit
  attack order starts moving at once, and the rider's first attack is queued at once; the game still decides when the
  swing may start. The pair turns to face its target while it waits at its first legal position, and does not turn
  while travelling.
- **Real-time ranged.** With a legal shot, a mounted archer stays where it is. Out of range, the Horse carries the rider
  to firing range and stops there.
- **AI switch while mounted.** In real time, turning on the Horse's own AI no longer dismounts the rider. The party AI
  button and the quick-bar AI toggle treat a mounted Horse as its rider: with the Horse selected they show and change the
  rider's AI. Dismounting restores the Horse's AI setting from before mounting.
- **Turn-based controls.** With the rider's actions spent and the Horse ready and in reach, hovering an enemy shows the
  attack cursor, because a click makes the Horse attack. Clicking again after the pair's attacks are used no longer
  raises a "no Standard action left" banner and combat-log line each time.
- **Rider seat.** The seat is calibrated from the Horse's settled idle pose, and after an area transfer it is corrected
  as soon as two resting frames agree.
- **Horse Bite.** The Bite plays its own animation, then the hooves. Each Horse strike is written to the log with a
  `biteClip=` entry.
- **Horse Trip.** New Horses no longer get the stock "Tripping Bite" fact, so an ordinary bite no longer trips by itself.
  Wolves, dogs, the Riding Dog and any trip you granted yourself are unchanged. A Horse made by an older version may still
  carry the fact: open Unity Mod Manager (**Ctrl+F10**), find **Mr. Bard's Kingmaker Mounted Combat**, and use its
  **Horse Trip repair** section. It lists each affected party Horse and removes exactly that fact from the Horse you
  choose, after you confirm. Back up your save first.
- **Package.** The ZIP now names its folder with `/`, so every unzip tool produces the `KingmakerMountedCombat` folder.
  The 0.2.16 alpha ZIPs used `\`, which some tools outside Windows turned into one oddly named file instead of the
  folder.

## Saves and rollback

- **Upgrading:** saves made with 0.2.0–0.2.15 load in 0.2.16. Their mounted metadata is upgraded when the game is next
  saved.
- **Going back to 0.2.15:** 0.2.16 writes a newer mounted-metadata format (schema 4). 0.2.15 does not read it: it reports
  "Mounted metadata uses an unsupported schema; original data is preserved." and restores no mounted pair from that save.
  A character with the Mounted Shield feat also needs 0.2.16 or a later version. To roll back, use the save you kept from
  before the upgrade with the 0.2.15 package.
- **Removing the mod:** the Mounted Shield feat makes a campaign depend on the mod, like the Mounted Combat and Mounted
  Archery feats ([README](../README.md#before-removing-the-mod)).

## Known observations

- In real time, after the rider's first attack is queued, a Horse that becomes ready first can wait for the rider's swing,
  at most the rider's remaining cooldown.
- An extra turn reported in the alpha.8 playtest was not reproduced from its log.
- The full-attack handoff never moves the pair: an enemy out of reach is not attacked.
- In turn-based combat, the Horse's own AI being turned on while mounted by anything other than the party AI button or the
  quick-bar toggle still dismounts the rider. In real time, a Horse AI setting changed by hand while mounted is turned
  back off.
- The post-combat save and door lock (X05) is still not repaired; 0.2.15's diagnostics remain. Every other open item is
  in the [issue ledger](CURRENT-KNOWN-ISSUES.md).

## Install or upgrade

1. Update Unity Mod Manager to 0.31.1 or later.
2. Back up `%USERPROFILE%\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games`, and keep a save from before the
   upgrade for rollback.
3. Close the game. Unzip the `KingmakerMountedCombat` folder from `KingmakerMountedCombat-0.2.16-release-diagnostic.zip`
   into `<Kingmaker install>\Mods\`, replacing the earlier version.
4. Start the game. UMM lists **Mr. Bard's Kingmaker Mounted Combat** with version `0.2.16`.

## Testing

- **Owner playtest: passed.** The owner playtested 0.2.16-alpha.9 and accepted it on 2026-12-07. Its log shows every Horse
  Bite starting its own animation (`biteClip=Started`, 5 of 5), the follow-through across kills (three partner routines
  and one continuation), the pair turning to face its target before the swing, and no exception from the mod. 0.2.16's
  game code is identical to alpha.9's: only the version label (`version.json`, `Info.json`, `BuildIdentity.cs`) differs.
- **Package:** `KingmakerMountedCombat-0.2.16-release-diagnostic.zip`, SHA-256
  `61d477f12eb7f284d5d35c27127615339a46aa3617787cb14ccbd8e9b500f4ed` (DLL
  `f84fbff146ed8368a1f45e39e21aad2a310e77b576342346778b4e04db252ef9`), validator 12/0. Its members are exactly
  `KingmakerMountedCombat/Info.json` and `KingmakerMountedCombat/KingmakerMountedCombat.dll`, and Python's `zipfile`
  extracts the folder with both files. The release tag points to the commit that built it.
- **Candidate checks (Windows, Kingmaker), all passed on the packaged commit:** build; 1,601 component checks; 154 source
  checks; the turn-based approach suite; the runtime harness 287/0, including four new package cases; the
  paired-activation contracts; the runtime-artifact manifest contract; 844 Kingmaker assembly contracts; the attack-orders
  suite (attack-path harness 1,058/0); Horse seat; Horse Trip; Horse Bite; Mounted Shield; package admission and reuse;
  qualification packaging (22 cases); base-game isolation 121/0; and the startup-smoke rewrite check. They ran in three
  blocks because one validation block may last at most 30 minutes. Base-game isolation first refused to start beside
  another project's game and passed when run again.
- **In the game: startup.** A guarded startup run on the exact ZIP passed on both sides: the game loaded 0.2.16 with no
  errors, and the launcher restored the Mods folder and saves exactly. The one startup rewrite by another mod
  (ZFavoredClass's own blueprint list) was verified and recorded, as the launcher now allows.
- Records: `docs/evidence/release-0.2.16/` and the first section of `CURRENT.md`.
