# 0.3.8 release checks

The release source for `v0.3.8` is `0f59728360588ca0dfcec2341fce4e39c4b4f9d9`: main at `b7e70526`, that is 0.3.7 (`42275382`), its record and [less work while nothing changes](../../LOWER-OVERHEAD.md) (#172), with the version and documents.
The assembly version stays at 0.1.0.0 and the save format at schema 4. Not part of it: resized riders (#164), companion recovery (#174), barding (#176, #177).

The owner ordered it on 29 December 2026: "Do whatever pro recommends then merge and cut a release."

Budget and logs: `release-0.3.8`; the integration below ran on the budget `lower-overhead-20261228`.

## Reviews

The owner's outside reviewer accepted the implementation at `68df1ebd`. Nine read-only Codex reviews of the whole change never accepted: they found no fault in the mod, and the last four ideas for tests were put off by the owner ([record](../lower-overhead/INDEX.md#offline-on-data)).
Merging 0.3.7 in had one conflict, in `CURRENT.md`. In `src`, `scripts` and `tests` the difference to 0.3.7 is line for line the difference reviewed before to 0.3.6. Between main and the release source only the version number and documents differ.

## Offline, on DATA

**The merged change, before the version was raised** (`09bdf29197c879e431306bd5cd914d409d04c4f8`, DLL `f2b3f162a7e7e2454ff912834629b18d9fc519d629d1f9f21f1e08dfc226dd09`): Candidate 13 of 13 steps in 10.63 minutes, and the 19 `Overhead` cases on exactly that DLL, none failed. Its build receipt matches.

**The release source, all on the DLL of the package:**

- **Candidate** with the seat, ownership, action bar, Paw and Sword scripts: 13 of 13 steps in 8.07 minutes; no Kingmaker ran on the PC meanwhile.
- **Plan suite** in six parts: 1,125 cases, each run once; 5,970 different checks, none failed.
- **Crowded attack plans:** 4,476 passed, 0 failed.
- **Further scripts:** 121: the release selection of 0.3.7 and those that read the changed code. 119 passed; the others are named below. Among them is the interaction suite: 627 scenarios, none failed, and 846 with every scenario also played on foot as the measure.
- A first start of the plan, crowded and further suites was stopped by hand after four minutes, because another session needed the PC for its games; all of them then ran again from the beginning. The results above are those of the second start.
- **Package:** `Package.ps1 -ArtifactQualifier release` on the clean release source, then `Validate-Package.ps1`: 13 of 13. Its DLL is, byte for byte, the DLL of Candidate and of the suites.

### Scripts that fail, as in 0.3.7

They fail in the same place as in 0.3.7 and earlier; neither shows a fault of the mod.

| Script | First failure |
|---|---|
| `Test-Chunk6aEligibilityEvidence.ps1` | an archived game record, `phase3d-horse-scenario-evidence.json` of the run `c6a-envelope-a-obstruction`, is not on this PC; no assertion was reached |
| `Test-CityToolbarProneFocused.ps1` | one of its children, `Test-CityAreaAdapterBaseline.ps1`, compiles a test facade that never compiled |

## Not run in the game

- **This version.** Neither the packaged file nor another build of the same source was started in a game, and no game has been played with #172 and the companions of 0.3.7 together. The reviewer's instruction for this step was to launch no game. The games of #172 ran on its first candidate on top of 0.3.6 ([record](../lower-overhead/INDEX.md#games-on-old-laptop)), those of 0.3.7 on 0.3.7 ([record](../release-0.3.7/INDEX.md)).
- The reported hitch: its cause is unknown, and neither its frequency nor any improvement was measured.
- What [0.3.7](../release-0.3.7/INDEX.md#not-run-in-the-game) left open.

## KingmakerMountedCombat-0.3.8-release-diagnostic.zip

- ZIP SHA-256 `749dd8440d48ff933469944f808983571321e1f66c71420b40e71e1b983991c1`
- DLL SHA-256 `b6d4443de4a4b3f949c5c00101fd38221eb99585983777f699c5a38032894525`
- DLL MVID `700627e1-6959-4a23-b0cc-32092e28e831`
- Original manifest SHA-256 `4ce2d23729562e7ed84a08959ccec9a3a8eae5bc424e879479af6d7a1e363563`

The tracked manifest and validator output use LF and replace the lab root with `<lab>`.
