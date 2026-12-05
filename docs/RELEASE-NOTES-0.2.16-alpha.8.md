# Mr. Bard's Kingmaker Mounted Combat 0.2.16-alpha.8 (alpha)

**Alpha prerelease.** 0.2.15 remains the latest stable release. **No combat, AI toggle, seat or Bite behaviour in this
alpha was run in the game before release.** The only game run was a startup check; see the release record below. Use a separate save
(see Install).

This alpha answers the owner's playtest of
[0.2.16-alpha.7](https://github.com/howardreith/KingmakerMountedCombat/releases/tag/v0.2.16-alpha.7) (PR #73). It
includes alpha.7 unchanged apart from the items below.

## Release record (correction, 2026-12-05)

- **Game startup: passed.** A guarded startup run (`alpha8-smoke-1`) started Kingmaker 2.1.7b with this exact package
  beside the installed mods (Unity Mod Manager 0.33.0). The mod loaded with no errors.
- **Launcher verdict: FAIL.** During startup another installed mod, ZFavoredClass, rewrote its own
  `loaded_blueprints.txt`. The launcher quarantined that write, returned the Mods folder to its pre-run snapshot and
  returned FAIL (`restoration-blocked`) because it could not prove a clean restoration with the write present.
- **Afterwards the Mods and save digests matched the pre-run digests** (Mods `d3ba94b1…`, saves `6a8a8ad1…`), checked by the
  launcher and recomputed independently. The owner reviewed the quarantined write and authorized clearing the lab lock it
  left; that approval covered the lock only.
- **Incomplete Candidate checks** are listed separately under Testing below.
- **Publication occurred before the stated conditions were met.** The owner's conditions for publishing were a passing
  Windows Candidate gate, ZIP validation and guarded startup smoke. ZIP validation passed; the Candidate gate did not
  complete and the smoke returned FAIL. The owner did not authorize publication despite those results. The prerelease
  stays available for the owner's playtest; its tag and ZIP are unchanged.

## Changed

- **Real-time melee: the rider's attack is queued earlier.** You reported that a mounted rider approached and then
  seemed to wait before attacking. The alpha.7 log recorded six completed automatic rider melee attacks but did not
  timestamp when the rider reached the target, so it could not show the wait itself; an offline reproduction showed the
  mounted AI holding back the attack command. Now, when the pair is given (or its AI picks) a melee target, the rider's
  first attack command is queued at once, even while the rider is still cooling down, as an unmounted character's is.
  The game still decides when the swing may start: cooldown, the Standard action and busy hands are the game's own.
  Once either member of the pair has attacked, the Horse and rider alternate as before.
- **Real-time ranged: a mounted archer stops to shoot.** With a legal shot the pair stays where it is. Out of range, the
  Horse carries the rider to firing range and stops there. Hold, explicit movement orders and the game's own readiness
  still take precedence.
- **Turning AI on no longer dismounts the rider.** In real time, when group AI (or another source) turns on the Horse's
  own AI while it is mounted, the mod keeps the pair mounted and turns the Horse's AI back off, because the pair steers
  the Horse. The rider's own AI setting is kept. Dismounting restores the Horse's AI setting from before mounting.
- **Rider seat on area entry.** After an area transfer or dungeon entry, the rider's seat is corrected as soon as two
  resting frames agree (and the change is more than 2 cm), instead of showing a too-high pose until the final
  calibration a few seconds later.
- **Horse Bite animation.** In the alpha.7 log, all seven Horse Bites had no animation clip playing at the moment of
  impact (clip weight 0), while every hoof strike had its clip playing at full weight. The log does not show whether a
  Bite clip played earlier in the windup; this alpha adds that trace. When a Bite lands without any clip having played, the Horse
  now shows one hoof strike right after it, as a visual only. The Bite itself is unchanged: it lands when the game lands
  it, with the same weapon, attack roll, damage and action spending, and the following hoof strikes play as before. A Bite
  whose own animation plays, or that is interrupted before it lands, shows no hoof. The visual hoof cancels none of the
  Horse's animations, and the Horse's next real strike replaces it at once instead of waiting for it.
- **Diagnostics.** Each Horse strike line in the log now also records the Bite's windup (which clip played and at what
  weight before the hit) and the animation's authored clips; a `Horse Bite presentation` line records each silent Bite
  and whether the hoof was shown.

## Known limitations (alpha)

- **None of the changes above has been observed in the game.** The project's guarded game runs need a disposable test
  save, and none is available on the build machine, so every row of the [checklist](#owner-playtest-checklist) is an
  owner playtest row.
- In real time, after the rider's first attack is queued, a Horse that becomes ready first waits for the rider's swing
  (at most the rider's remaining cooldown) and then follows it.
- In turn-based combat, turning on the Horse's own AI while mounted still dismounts the rider, as in alpha.7. A Horse AI
  setting you change by hand while mounted is turned back off in real time.
- The hoof shown for a silent Bite is always the first hoof clip, and it appears just after the Bite lands rather than
  before it. In a Bite-and-hooves routine it can be cut short by the routine's next real hoof. While it plays (under a
  second), the Horse skips idle flourishes such as a dodge animation; the dodge itself and any attack still happen.
- Everything listed as open for 0.2.16-alpha.7 still applies, including turn-based rows N02 and N03.

## Owner playtest checklist

| ID | Check | Also confirm |
| --- | --- | --- |
| P01 | Real time, mounted melee: the rider swings about as soon as an unmounted character with the same weapon would. | Compare with the same character unmounted; the Horse still follows the rider's target. |
| P02 | Real time, mounted bow in range: the pair stays put and shoots. | No step toward the target before the shot. |
| P03 | Real time, mounted bow out of range: the Horse closes to firing range and stops; the rider shoots. | An explicit move order still wins. |
| P04 | Turn AI on and off (party AI button and the Horse's portrait) in play and while paused: the rider stays mounted. | The rider's own AI setting stays as you set it. |
| P05 | Enter a dungeon or another area mounted: the rider sits normally from the first moments. | No float or sink of more than a moment. |
| P06 | Horse attack routine: the first strike (Bite) shows a visible strike, then the two hooves. | One roll and one damage entry per strike; the log's `Horse Bite presentation` line reads `silentBite=Presented`, or there is none when the Bite played itself. |
| P07 | Mounted save/reload and dismount/remount after the above. | The Horse's AI setting after dismount is what it was before mounting. |

Please send Unity Mod Manager's log after the session:
`<Kingmaker>\Kingmaker_Data\Managed\UnityModManager\Log.txt` (the same kind of file as the alpha.7 log you sent). Its Horse
strike, windup and presentation lines are the evidence for P06.

## Install

1. Back up `%USERPROFILE%\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games` and your current
   `<Kingmaker>\Mods\KingmakerMountedCombat` folder.
2. Use a **separate save** (or a copy) for alpha testing. Saves made with this alpha may not load cleanly in 0.2.15.
3. Close the game. Unzip the `KingmakerMountedCombat` folder from
   `KingmakerMountedCombat-0.2.16-alpha.8-release-diagnostic.zip` into `<Kingmaker>\Mods\`, replacing the earlier version.
4. UMM lists **Mr. Bard's Kingmaker Mounted Combat** with version `0.2.16-alpha.8`.

The second asset, `KmcRemovalObserver-0.1.0-observer.8-release-diagnostic.zip`, is the separately shipped **KMC Removal
Observer** (unchanged since 0.2.16-alpha.2). You do not need it to play.

## Roll back

Close the game, restore your backed-up `KingmakerMountedCombat` folder (for example 0.2.16-alpha.7 or 0.2.15), and use
saves made before this alpha.

## Testing

- **Package:** `KingmakerMountedCombat-0.2.16-alpha.8-release-diagnostic.zip`, SHA-256
  `d59535f88a4e674c168d83cfac7302528118318e40e0a3855a84783786eadbc4`, validator 12/0. The release tag points to the commit
  that built it.
- **Offline checks that passed (Windows, Kingmaker):** build, 1,596 component checks, 154 source checks, the five Mounted
  Melee Repair suites (attack orders, turn-based approach, Horse seat, Horse Trip, Horse Bite), Mounted Shield, package
  admission, the paired-activation contracts and 837 Kingmaker assembly contracts.
- **Candidate checks that did not complete:**
  - The Candidate tier itself did not pass as one run. It stopped at the runtime harness, so its later steps were run
    afterwards as separate focused runs on commits that differ only in that test script.
  - Runtime harness: 281 of 283 passed after two stale assertions were corrected. The two failing cases read an archived
    0.1.0 package that no longer exists on this machine (the same two failures recorded as baseline for the UMM 0.31.1
    milestone).
  - Runtime-artifact manifest contract: FAIL. It reads an archived run record (`final105-p08-mammoth-tb`) that no longer
    exists on this machine, and stops at that read.
  - Details, logs and package identities are in the first section of `CURRENT.md` on `main` and in
    `docs/evidence/release-0.2.16-alpha.8/`.
- **In the game: startup only.** Game startup passed; the launcher returned FAIL on the quarantined ZFavoredClass write; the
  Mods and save digests matched afterwards (see Release record above). No save, area, unit or combat was exercised, so every
  row of the playtest checklist is untested.
