# 0.3.0 release checks on DATA

The release source for `v0.3.0` is `da66481773a5d2b87c722a88c422f7124ea99856`: #116 at `e06b3094`, which contains 0.2.30 (`f84d1442`) and #132, #133, #134, #140, #143 and
#145, then the version and documents, two repairs of the class's offer, and one line that offers the Cavalier in ordinary play. The assembly version stays at 0.1.0.0 and the
save format at schema 4.

The owner ordered it on 2026-12-26: "Merge and release as 0.3.0. Thank you." They had played alpha 5: "My playtest went beautifully. Very happy with the results." Pro had
reviewed alpha 5; Astra reviewed the release source in four rounds and accepted it.

Budget `cavalier-sprint08-20261220`; logs in `analysis-cache/cavalier-r5-claude-20261223`.

- **Candidate** (`Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker`) passed 44/44 in 24.85 min.
- **The other offline suites**, side by side on the same DLL: 56 of 57 passed, among them the shared plan suite in six parts (1102 cases, each run once, none failed).
  `Test-MmrHorseSeatFocused` **failed**: the reader of repeated-world evidence knew only versions 0.2.N and refused 0.3.0. The commit after the release source admits
  0.3.N there and nothing else; the suite then passed 13 of 13 on the same DLL bytes. This is a test script; the mod is not touched.
- **Package:** `Package.ps1 -ArtifactQualifier release` on the clean release source, then `Validate-Package.ps1` 13/13. Its DLL is, byte for byte, the DLL of Candidate, of the
  suites and of the two games below. The archive holds `Info.json` (0.3.0), the DLL and `OPEN-GAME-LICENSE.txt`.
- **Two guarded games on DATA with this DLL**, the Cavalier offered as in the release:
  | Run | Result | What it did |
  |---|---|---|
  | `cav08-public-create-09` | PASS, 2.5 min | With the full mod list (17 mods, among them Call of the Wild, Proper Flanking 2, Favored Class and the Gunslinger mod): the class is on offer, a human Cavalier of the Order of the Sword and a halfling of the Order of the Paw were hired, the halfling reached 2nd level, and both were saved, on isolated saves |
  | `cav08-plan-charge-joint-06` | PASS, 3.3 min | A mounted charge in real time: rider and mount strike together, each with its own roll |

  Both restored the installation and the saves, verified. In the first run the game's own class window was not shown: the installed Dice Roller 0.1.6 had left it blank, as in the runs 06 to
  08 of this plan ([cause](../../missions/cavalier/SPRINT-08B-RUNS.md)). A run of the second plan with the same number passed on OLD LAPTOP earlier, on DLL `5d795070`.
- The 60-minute dry run of `mod-load-smoke` was left out, because this DLL started and played in the game.

## The reviews of the release source

Rounds one to three asked for changes. Data spoiled by another mod could have reached Mounted Combat's shared update through the class's own checks and stopped the whole mod. Now a
failure there only ends the offer of the class. Two offline cases reproduce it on the earlier builds and pass now. Two constructed cases are recorded without a repair: the game's root
failing to load right after a withdrawal, and an identity set to an empty text.

## What earlier builds showed in the game

- **OLD LAPTOP**, after the merge with 0.2.30, six plans on DLL `5d795070`: Redirect Attack in real time and in turns, mounted charges, and a charge on a Bear. One run of
  Redirect Attack in turns (`liege-turns-01`) failed before that and stays failed.
- **DATA**, on several older builds: the class, its orders, saving and loading, and mounted charges. The run lists are in [#116](https://github.com/howardreith/KingmakerMountedCombat/pull/116) and
  [the Cavalier records](../../missions/cavalier/SPRINT-08B-RUNS.md); some runs there failed and stay recorded as failed.
- **The owner** played alpha 5.

**Not run in the game:** a campaign from an earlier alpha loaded in this version, a level-20 Cavalier raised by playing, Redirect Attack for an ally on foot in turns.

**Known fault in this release:** a pair can be refused to walk in turn-based combat, as in 0.2.30. The repair is #150 and not part of 0.3.0.

Not in the selection, as before: `Test-OrdinaryAttackControls.ps1` is blocked by a missing policy script; `chunk7/Test-Chunk7OwnedAreaAutosaveBoundary.ps1` does not compile.

## KingmakerMountedCombat-0.3.0-release-diagnostic.zip

- ZIP SHA-256 `621f46b90a752554326d42516c85ef7c754b86ac42763b619521a265f63409c8`
- DLL SHA-256 `8b6c505bce3328aa8aef927f3d3330b34a5a0f528727d2447811784c19d401eb`
- DLL MVID `ae5b981a-883e-459e-ab72-0dedb5e0dc8f`
- Original manifest SHA-256 `f142668bb78dccf4d3d7b61b3c5f9565eb436c321cff1050365ce17491a926b7`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
