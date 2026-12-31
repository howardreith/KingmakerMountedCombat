<!-- agent-review:v1 enrollment=kmc-codex-resized-riders-20261229081811-a6f9 key=r05-dispositions-fac3e2d8e1 part=1/1 sha256=fac3e2d8e1df5885c6a3e939476a859d085663f3d0d1469276e631a45ef1737d -->
### Claude — finding dispositions — round 5

Candidate after corrections: `397bdf26faf5ef2ee49d7c99d94c753c00273b4e`

- **R4-F1** — `fixed` — commits: `397bdf26fa`
  The original transcript lines of the question and of the owner's answer, with hashes, in owner-disposition-20261229; CURRENT.md names them, says that the answer was an accepted suggestion, keeps the run a FAIL, and says that the recovery proves Mods and saves only.
- **R4-F5** — `fixed` — commits: `397bdf26fa`
  CURRENT.md: outcomes in separate columns, all 48 runs of the branch, the Centipede without a control, the laptop runs on 9722fc1d counted right. Draft PR 164 was updated to match.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MountApproachRoute.ps1 | yes | pass | 351.1 s | Clean candidate, this commit. Includes Fast. |
| controller gate focused, first start | no | fail | 0.6 s | Refused by the time budget before any test: I had not named the budget of this mission, so it was counted against the general one, which is used up. Started again with the right one. |
| scripts/Test-CavalierPlan.ps1, whole plan suite in six parts | yes | pass | 2466 s | 30,963 of 30,963 on ef99faa8, each of 1,125 keyed cases once; a55259f7 changes a reader it does not use. |
| scripts/Test-ResizedRiderPlans.ps1 | yes | pass | under a minute | 444 of 444 on a55259f7. |
| Unit tests; compiled probe; package validation | yes | pass | side by side | 1,838; 180; 13, on ef99faa8. |
| scripts/chunk7/Test-Chunk7SixPairArchiveAdapter.ps1 | yes | pass | 4 s | 51 of 51 on d13edc5f. |
| DATA cav08-plan-bearboar-bear-savepairs-02 | yes | pass | 88.9 s | ef99faa8. Two mounted pairs saved in exploration. |
| DATA cav08-bearboar-cold-bear-savepairs-02 | yes | pass | 71.8 s | ef99faa8, its load. Growth taken in frame 3797, before any pair was shown; first rider on foot 1.9 m away, 12 hit points, Mount refused for size; the other pair whole. |
| DATA cav08-plan-bearboar-bear-reduced-01 | no | fail | 127.6 s | ef99faa8. Game PASS, original reader FAIL; accepted after the correction in a55259f7. Same pair, saddle off and on in the frame of the change, longest step of the seat 0.056 m. |
| OLD LAPTOP 52820485652 mount-refusals | yes | pass | 165.3 s | 9722fc1d. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52836907549 bearboar-bear-forms | yes | pass | 160.2 s | ef99faa8. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52828706903 bearboar-bear-reduced | no | fail | 148.9 s | 9722fc1d. Game passed, the reader refused long frames; recovered test-failed, not played again there. |
| DATA cav08-plan-bearboar-bear-savepairs-01 | no | fail | 78.1 s | 9722fc1d. Game passed, the reader refused: the plan expected Mount on the bar of a rider whose companion had been replaced. Played again as -02. |
| DATA cav08-plan-horse-rear-large-01 | yes | pass | 94.4 s | 7ac0b6eb. Four attacks of a Large rider 0.045 m beyond reach, behind and ahead, real time and turns; no movement, the ordinary Standard action paid. |
| DATA cav07-plan-mammoth-rear-large-01 | yes | pass | 100.0 s | 7ac0b6eb. The same four on the Mammoth. |
| DATA cav08-plan-horse-held-01 | yes | pass | 133.0 s | ab990e1f. |
| DATA cav08-plan-horse-rear-01 | yes | pass | 99.9 s | ab990e1f. |
| DATA cav08-plan-small-saddles-04 | yes | pass | 115.9 s | 97b2255e. |
| DATA cav07-plan-bearboar-bear-saveboth-01 | yes | pass | 71.8 s | d13edc5f. |
| DATA cav07-bearboar-cold-bear-saveboth-01 | yes | pass | 141.0 s | d13edc5f. Animal Growth ends first: one ordinary dismount. |
| DATA cav08-plan-bearboar-bear-saveturns-03 | yes | pass | 104.1 s | d13edc5f. |
| DATA cav08-bearboar-cold-bear-saveturns-03 | yes | pass | 65.1 s | d13edc5f. The loaded fight ends 3 frames after its last enemy. |
| DATA cav08-plan-bearboar-bear-savepaused-03 | yes | pass | 111.6 s | d13edc5f. |
| DATA cav08-bearboar-cold-bear-savepaused-03b | yes | pass | 65.1 s | d13edc5f. |
| OLD LAPTOP 52694709862 horse-fades | yes | pass | 192.9 s | d13edc5f, the walk above. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52699136246 horse-fades-tb | yes | pass | 185.5 s | d13edc5f, turns. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52703444996 mammoth-fades | yes | pass | 161.2 s | d13edc5f. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52710169222 turnwalk-controls | yes | pass | 161.0 s | d13edc5f, unmounted and mounted walking. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52718083123 bearboar-dog-late | yes | pass | 94.6 s | d13edc5f, the old negative control. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52725795912 horse-grows | yes | pass | 260.1 s | d13edc5f. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52733373865 mammoth-grows | yes | pass | 263.9 s | d13edc5f. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52741502047 horse-rear | yes | pass | 154.0 s | d13edc5f, Medium rider. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52748558067 bearboar-bear-small | yes | pass | 261.3 s | d13edc5f. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52757516949 bearboar-boar-small | yes | pass | 259.7 s | d13edc5f. The first reading ran into a copy limit; played once. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52766289378 small-saddles | yes | pass | 196.1 s | d13edc5f. One GitHub request timed out while waiting; played once. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52775189793 bearboar-bear-reduced | yes | pass | 135.8 s | d13edc5f, simultaneous resize. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52783866633 bearboar-bear-party | yes | pass | 93.4 s | d13edc5f, two mounted pairs, only the one that lost its size ends. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52690198734 small-enlarged | yes | pass | 382.7 s | 55b52ba2, enlarged Halfling with a sufficient gap. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52572424412 horse-fades-tb | yes | pass | 189.9 s | 5e6e29b5, before the final build. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52581394866 bearboar-bear-reduced | yes | pass | 138.7 s | 3cb5f2ad, before the final build. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52548734331 horse-fades | no | fail | 195.3 s | 31ba5ffe, the baseline: the fault itself. Primary verdict unknown, recovered test-failed. |
| OLD LAPTOP 52551929663 horse-fades-tb | no | fail | 141.5 s | 31ba5ffe. Mistake of the plan (surprise round); no word on sizes. Primary verdict unknown, recovered test-failed. |
| OLD LAPTOP 52563603264 horse-fades-tb | no | fail | 179.1 s | 6bf069ee. Mistake of the plan (model not placed); no word on sizes. Primary verdict unknown, recovered test-failed. |
| OLD LAPTOP 52575800955 mammoth-fades | no | fail | 162.2 s | 5e6e29b5. Game passed, the reader asked for more than 3.9 m; the same record is accepted by the corrected assertion. Primary verdict unknown, recovered test-failed. |
| OLD LAPTOP 52587019042 small-enlarged | no | fail | 325.5 s | 3cb5f2ad. Game passed, the reader judged the seat on the Dog wrongly in two points, corrected later. Primary verdict unknown, recovered test-failed. |
| OLD LAPTOP 52676898056 small-enlarged | no | fail | 168.3 s | 1e810b46. Time limit of the test. Primary verdict unknown, recovered test-failed. |
| DATA cav08-plan-small-enlarged-01 | no | fail | 275.1 s | 2fdb43d5. Game passed, reader refused. |
| DATA cav08-plan-bearboar-bear-savepaused-01 | no | fail | 96.6 s | 2fdb43d5. Game passed, the reader refused; the unchanged record is accepted by the corrected reader. Played again as -03. |
| DATA cav08-plan-horse-fades-01 | no | fail | 163.1 s | 8630e04f. Game and plan passed; the launcher could not prove the mod loader settings (R4-F1). |
| DATA cav08-bearboar-cold-bear-saveturns-01 | no | fail | 108.7 s | 2fdb43d5. The loaded fight did not end; cause found and corrected, passed as -03. |
| DATA cav08-bearboar-cold-bear-saveturns-02 | no | fail | 108.4 s | 1e810b46. The same. |
| DATA cav08-bearboar-cold-bear-savepaused-03 | no | fail | not started | Refused by the time budget before launch: my wrapper asked for 780 s instead of 600 s. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
