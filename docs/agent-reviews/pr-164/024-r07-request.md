<!-- agent-review:v1 enrollment=kmc-codex-resized-riders-20261229081811-a6f9 key=r07-request part=1/1 sha256=4eabdb69ffd4ae23ff4161ef18dec205d341d01d87a0e83299fa7de71a200827 -->
### Claude — review request — round 7 — candidate `6b0c3158fc`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-resized-riders-20261229081811-a6f9-r07-3a135a` |
| Checkpoint | `final` (final) |
| Candidate H | `6b0c3158fc12cfcfa8383e9b347471ecbe48ad4c` |
| Target B (`main`) | `39284f464fa522cbe220cf98a2e679eddf8932e4` |
| Merge base M | `39284f464fa522cbe220cf98a2e679eddf8932e4` |
| Mission | `kmc-164-resize` sha256 `628a9ae5a5` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `3d37677c-8306-416e-975f-7553be26faa9`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** Review the complete feature, native evidence, corrections, regression coverage and restoration.

**Exit conditions:**
- The movement question is answered by a timed native observation and controls. Confirmed defects have evidence of repair on the final relevant build.
- The required riding, transition, action and save checks are accounted for with their real verdicts. Missing required evidence remains open.
- Every live transaction has verified restoration. Findings, limitations and provenance are recorded for the owner.

**Developer summary:**

PR 164, final checkpoint, fourth submission, after round 6 (only R4-F5 open). Records only since 397bdf26; no code, plan, reader or test changed, no game played.
R4-F5: you were right, three DATA rows were runs of the releases 0.3.4 (horse-held-01, horse-rear-01) and 0.3.2 (small-saddles-04). They now stand in a table of their own with release, branch and date, count for nothing and are no longer in this report's validation. I checked every row against branch, commit and start time in its own runtime-result.json: 45 runs of this branch, 25 on OLD LAPTOP (18 recovered pass, 7 test-failed) and 20 on DATA (12 PASS, 8 FAIL, one of them refused before the start). A search of all kept runs by their branch field finds no other. The draft says the same.
WALKING QUESTION, unchanged answer: a real fault, corrected. Before (31ba5ffe, 52548734331) Enlarge Person ran out by its own timer on the walk to a Huge Horse: stopped at 3.4912 m, 3.3636 m allowed, refused. After (d13edc5f, 52694709862): stopped at 3.2447 m, mounted.
NEW GAMES. Two pairs in one exploration save, one ineligible during the load: only that rider on foot, the other pair whole. Reduce Person and the end of Animal Growth in one frame on the Bear, every drawn frame recorded. Native refusals: smaller mount, another owner, a size difference with no seat, changed bodies; each beside a pair that is accepted; for an animal that is no mount there is no control to click.
ONE GAME RESTS ON A REJUDGMENT: bearboar-bear-reduced-01 passed in the game, my reader refused it for two frames of 0.231 s. The reader was corrected (a55259f7) and accepts the unchanged record. The original FAIL stands beside it. The same plan on the laptop stays a recovered test-failed.
RECORDS. CURRENT.md has one table of all 45 runs with commit, DLL, seconds, plan, save and both verdicts, and the reconciliation of the first DATA run's settings. That run did not restore everything: the mod loader's Params.xml and the screen settings stayed changed, by the owner's decision. All other runs restored exactly. In this report restored_confirmed means: nothing is pending, with that one accepted exception.
OLDER FAULT, recorded and not repaired: after another body ends a ride, the rider stays in the air at seat height; the same in a record of 25 December (f5d5558e).
PROFILES. Game 2.1.7b. DATA has mod loader 0.33.0: games on save F ran beside the owner's 16 other mods, those on save M with Mounted Combat alone. OLD LAPTOP has 0.33.3; its recovered records do not list its mods.
NOT PLAYED: Gargantuan on Colossal (offline); a spell cast by hand (the plans give the timed buff).
Please judge the whole change against the native evidence, and whether the records say no more than it shows.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MountApproachRoute.ps1 | yes | pass | 356.0 s | Clean candidate, this commit. Includes Fast. |
| check-index.py on the run table of 6b0c3158 | yes | pass | seconds | All 45 rows equal the records of their runs and no run of the branch is missing. The two earlier versions of the table fail it. |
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
| DATA cav07-plan-bearboar-bear-saveboth-01 | yes | pass | 71.8 s | d13edc5f. |
| DATA cav07-bearboar-cold-bear-saveboth-01 | yes | pass | 141.0 s | d13edc5f. Animal Growth ends first: one ordinary dismount. |
| DATA cav08-plan-bearboar-bear-saveturns-01 | yes | pass | 131.1 s | 2fdb43d5, an earlier build; its load failed, see below. |
| DATA cav08-plan-bearboar-bear-saveturns-02 | yes | pass | 116.0 s | 1e810b46, an earlier build; its load failed, see below. |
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

**Repair diagnosis for R4-F5**
- underlying blocker — The handoff made statements about the whole set of runs (which runs belong to this branch, what each reader and launcher said) that nothing had compared with the records of the runs.
- why repairs failed — Both repairs corrected the rows that the finding named and I then reread the text. The run list itself came from name patterns of folders and a hand-kept list of laptop numbers. That list missed two runs in the first repair, and in the second it brought in three release runs whose folder names fit the pattern; I wrote "all runs of this branch" without looking at the branch field.
- required property — Every row equals the record of its run in machine, branch, commit, DLL, seconds, game, reader and verdict; every run of the branch on disk is in the table; no run of another branch is.
- changed approach — The property is now checked by a script over the committed table and all kept run records, in both directions, in place of rereading. It takes branch membership from the commit and branch in runtime-result.json, never from a folder name.
- new evidence — check-index.py on three commits (check-index-result.txt): 25a180b2 FAIL with 52 differences; 397bdf26 FAIL with exactly the three release runs you named; 6b0c3158 PASS, 45 rows, laptop 18 pass and 7 fail, DATA 12 pass and 8 fail. The validation list of this report was compared with the table run by run as well: 45 of 45 agree.

**Evidence delta (new since the previous review):**
- `source` CURRENT.md:79-127 (R4-F5) — The 45 runs of this branch, counted by machine and verdict
- `source` CURRENT.md:129-135 (R4-F5) — The three release runs apart, with release, branch and date

**Evidence references:**
- CURRENT.md
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/resized-riders-20261229/check-index.py
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/resized-riders-20261229/check-index-result.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/resized-riders-20261229/owner-disposition-20261229/README.md
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/resized-riders-20261229/owner-disposition-20261229/transcript-lines.jsonl
- C:/Dev/KingmakerMountedCombatLab/runtime-state/run-transactions/cav08-plan-horse-fades-01.json
- docs/CURRENT-KNOWN-ISSUES.md
- docs/GROWING-MOUNTS.md
- src/KingmakerMountedCombat/Integration/NativeMountedControlService.MountApproach.cs
- scripts/runtime/MountApproachChecks.ps1
- scripts/runtime/Assert-LargeEdge.ps1
- scripts/runtime/TogetherChecks.ps1
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-bear-savepairs-02/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-bearboar-cold-bear-savepairs-02/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-bear-reduced-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-horse-fades-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-horse-rear-large-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav07-plan-mammoth-rear-large-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav07-plan-bearboar-bear-saveboth-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav07-bearboar-cold-bear-saveboth-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-bearboar-cold-bear-saveturns-03/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-bearboar-cold-bear-savepaused-03b/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52548734331.laptop-b7718a56/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52694709862.laptop-e21df49d/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52699136246.laptop-b77fd5c0/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52703444996.laptop-1dbde449/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52725795912.laptop-d63d1214/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52733373865.laptop-b2c29f74/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52741502047.laptop-0d1e7c39/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52775189793.laptop-ecd12473/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52820485652.laptop-9ba6b17a/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52836907549.laptop-2653c844/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52828706903.laptop-0dce3aa2/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52572424412.laptop-629466b7/runtime-game-result.json
- ~/AppData/Local/kmtest/results/52581394866.laptop-f0f37350/runtime-game-result.json

**Prior findings to assess:** `R4-F5`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
