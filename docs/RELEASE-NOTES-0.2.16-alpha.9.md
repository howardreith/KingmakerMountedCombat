# Mr. Bard's Kingmaker Mounted Combat 0.2.16-alpha.9 (alpha)

**Alpha prerelease.** 0.2.15 remains the latest stable release. **No behaviour changed in this alpha was run in the game
before release.** The only game run was a startup check; see the release record below. Use a separate save (see Install).

This alpha answers the owner's playtest of
[0.2.16-alpha.8](https://github.com/howardreith/KingmakerMountedCombat/releases/tag/v0.2.16-alpha.8) (PR #75, approved by the
owner on 2026-12-07 after five review rounds). It includes alpha.8 unchanged apart from the items below.

## Release record

Before release the owner set two conditions for publishing, in session on 2026-12-07:

- **Known Candidate environment failures.** Asked whether to publish if the Candidate checks fail only on the two
  `Test-Harness.ps1` cases that read the archived 0.1.0 package and on `Test-RuntimeArtifactManifestContract.ps1`, which
  reads the archived run record `final105-p08-mammoth-tb` (neither archive exists on the build machine), the owner answered
  **"Yes, if only those three"**. Every other Candidate check, ZIP validation and the startup smoke had to pass.
- **Startup smoke.** Asked whether to publish if the game side passes and the launcher's only failure is a quarantined
  runtime write by another mod (as ZFavoredClass did for alpha.8) with matching Mods and save digests, the owner answered
  **"Yes, if exactly that"**.

Results:

- **Candidate: only those three failed.** Everything else passed (see Testing).
- **Game startup: passed.** A guarded startup run (`alpha9-smoke-1`) started Kingmaker 2.1.7b with this exact package beside
  the installed mods (Unity Mod Manager 0.33.0, Harmony12 1.2.0.1). The mod loaded with no errors.
- **Launcher verdict: FAIL, for exactly that reason.** During startup ZFavoredClass rewrote its own `loaded_blueprints.txt`
  (the same three Gunslinger archetype lines missing as for alpha.8). The launcher quarantined that write, returned the Mods
  folder to its pre-run snapshot and returned FAIL because it could not prove a clean restoration with the write present.
  That was its only error.
- **Afterwards the Mods and save digests matched the pre-run digests** (Mods `d3ba94b1…`, saves `6a8a8ad1…`), checked by the
  launcher and recomputed independently after the guarded recovery attempt.
- **The run's lab lock was cleared separately.** The owner answered a separate question about the lock: "Clear it
  (Recommended)". That approval covered the lock only, not publication.

## Changed

- **Horse Bite animation.** In the alpha.8 log every Horse Bite started without an animation clip while every hoof played.
  The game's animation code adds nothing, silently, when the attack's animation masks admit no clip. A Bite in exactly that
  situation now starts its own selected clip on its own animation handle, the way the game plays a clip without masks. The
  game's Bite keeps its timing, attack roll, damage and action spending. Each Horse strike line in the log now records
  `biteClip=` with the facts that decide this, so the next log settles it either way.
- **AI switch while mounted.** The party AI button and the quick-bar AI toggle treat a mounted Horse as its rider: with the
  Horse selected (for example as the paired turn-based partner) the button shows and changes the rider's AI. The Horse's own
  AI stays held off by the mod and its setting from before mounting is kept.
- **Real time: the pair faces its target before striking.** When the pair arrives at its first legal position and waits for
  the strike, the Horse now turns toward the target at its normal turning speed instead of waiting side-on. It does not turn
  while travelling. A `Mounted pair strike facing` log line records the heading before and after.
- **Turn-based: attack cursor for the Horse's follow-through.** With the rider's actions spent and the Horse ready, able to
  act this turn and within reach, hovering an enemy now shows the attack cursor, because a click makes the Horse attack.
  With both spent the cursor stays the game's unavailable pointer.
- **Turn-based: no repeated "no Standard action left" banner.** Clicking an enemy again after the pair's attacks are used
  no longer raises a banner and a combat-log line for every click. Other refusals are still shown, once.
- **Turn-based: the Horse makes its full attack.** In the alpha.8 log every turn-based Horse strike was a single attack. The
  Horse's own turn context now takes the game's default attack mode, so a Horse that has not moved and has several natural
  attacks makes its full routine.
- **Full attacks across kills.** When the target of your melee click dies:
  - an attack routine that still has swings left continues on the next enemy within reach, as the game does (unchanged);
  - the partner (rider or Horse) gets one attack routine on the nearest enemy it can strike **without moving**, if it can
    attack at that moment (in real time: its Standard action is ready; in turn-based: the game would let it attack now)
    and has not already had one since the first kill;
  - the actor whose routine is finished never starts a fresh one, and after the partner's routine nothing more starts
    until you click again.

  This applies to your own melee clicks only: AI-chosen targets, ranged attacks and charges end with their target as before,
  as does a click on an enemy that someone else kills before the pair strikes it.

## Known limitations (alpha)

- **None of the changes above has been observed in the game.** The project's guarded game runs need a disposable test
  save, and none is available on the build machine, so every row of the [checklist](#owner-playtest-checklist) is an
  owner playtest row.
- The Bite repair is based on the game's code; the Bite's own animation settings could not be read here. If the Bite is
  still invisible, the log's `biteClip=` entry shows why.
- In real time, after the rider's first attack is queued, a Horse that becomes ready first still waits for the rider's
  swing (at most the rider's remaining cooldown). Changing this needs matched timing measurements first.
- The apparent extra turn in the alpha.8 report was not reproduced from the log (each activation logged one preparation and
  one end).
- The full-attack handoff never moves the pair: an enemy out of reach is not attacked.
- Everything listed as open for 0.2.16-alpha.8 still applies.

## Owner playtest checklist

| ID | Check | Also confirm |
| --- | --- | --- |
| R01 | Horse attack routine (real time and turn-based): the Bite shows a visible strike, then the hooves. | The log's Horse strike lines carry `biteClip=`; please send the log either way. |
| R02 | Toggle AI with the party AI button and the quick bar while mounted, with the rider, the Horse, or both selected, in real time and turn-based. | The rider stays mounted; the button shows the rider's AI setting; after dismounting, the Horse's AI is what it was before mounting. |
| R03 | Real time, melee from a diagonal or a corner: the pair turns to face the target before the swing. | No turning while travelling. |
| R04 | Turn-based, rider's actions spent, Horse ready and in reach: hovering an enemy shows the attack cursor and a click makes the Horse attack. | Both spent: the unavailable pointer; Horse out of reach: no attack cursor. |
| R05 | Turn-based, click an enemy several times after the pair's attacks are used. | No banner or combat-log line for each click. |
| R06 | Turn-based, a Horse that has not moved: its full routine (for example Bite and two hooves). | One roll and one damage entry per strike. |
| R07 | Three enemies close together, real time and turn-based: click one; when it dies, the partner attacks the next enemy within reach without moving, then the pair stops. | A target that survives several rounds and then dies; a rider whose last swing kills the target (nothing new starts); enemies out of reach (nothing is attacked). |

Please send Unity Mod Manager's log after the session:
`<Kingmaker>\Kingmaker_Data\Managed\UnityModManager\Log.txt`.

## Install

1. Back up `%USERPROFILE%\AppData\LocalLow\Owlcat Games\Pathfinder Kingmaker\Saved Games` and your current
   `<Kingmaker>\Mods\KingmakerMountedCombat` folder.
2. Use a **separate save** (or a copy) for alpha testing. Saves made with this alpha may not load cleanly in 0.2.15.
3. Close the game. Unzip the `KingmakerMountedCombat` folder from
   `KingmakerMountedCombat-0.2.16-alpha.9-release-diagnostic.zip` into `<Kingmaker>\Mods\`, replacing the earlier version.
4. UMM lists **Mr. Bard's Kingmaker Mounted Combat** with version `0.2.16-alpha.9`.

The second asset, `KmcRemovalObserver-0.1.0-observer.8-release-diagnostic.zip`, is the separately shipped **KMC Removal
Observer** (unchanged since 0.2.16-alpha.2). You do not need it to play.

## Roll back

Close the game, restore your backed-up `KingmakerMountedCombat` folder (for example 0.2.16-alpha.8 or 0.2.15), and use
saves made before this alpha.

## Testing

- **Package:** `KingmakerMountedCombat-0.2.16-alpha.9-release-diagnostic.zip`, SHA-256
  `cf226621153cfddaebf5a1225391e367451364aefe5b74690fd1c8e42cfcea88`, validator 12/0. The release tag points to the commit
  that built it. The observer ZIP (`2c0fe382…`) is reused unchanged, validator 8/0.
- **Candidate checks that passed (Windows, Kingmaker, all on the packaged commit):**
  - build, 1,601 component checks, 154 source checks;
  - the five Mounted Melee Repair suites (attack orders, with the attack-path harness at 1,058/0; turn-based approach; Horse
    seat; Horse Trip; Horse Bite) and Mounted Shield;
  - package admission, the paired-activation contracts and 844 Kingmaker assembly contracts.
- **Candidate checks that failed, environment only (the three the owner allowed):**
  - Runtime harness: 281 of 283 passed. The two failing cases read an archived 0.1.0 package that no longer exists on this
    machine.
  - Runtime-artifact manifest contract: FAIL. It reads an archived run record (`final105-p08-mammoth-tb`) that no longer
    exists on this machine, and stops at that read.
- **How the Candidate checks ran.** The Candidate tier was split across several runs:
  - the first run was stopped by the workflow budget's per-block time limit after Mounted Shield, not by a failure;
  - the tier stops at its first failure, so the steps that were expected to fail were run last, in separate runs;
  - one run was invalidated because another lab's game started partway through it, and those suites were run again;
  - the assembly contracts were run directly for Kingmaker, because the focused runs cannot select Kingmaker only and
    this machine has no Wrath assemblies.

  Details, logs and package identities are in the first section of `CURRENT.md` on `main` and in
  `docs/evidence/release-0.2.16-alpha.9/`.
- **In the game: startup only.** See the release record above. No save, area, unit or combat was exercised, so every row
  of the playtest checklist is untested.
