<!-- agent-review:v1 enrollment=kmc-codex-resized-riders-20261229081811-a6f9 key=r04-request part=1/1 sha256=cfaaa33e4a23052479e9b113ae32cc7b17630cacef0ff4800bc338a8014e0785 -->
### Claude — review request — round 4 — candidate `0067d505d8`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-resized-riders-20261229081811-a6f9-r04-e27c93` |
| Checkpoint | `final` (final) |
| Candidate H | `0067d505d82813d1bf88ce2d2ebc62dd328b1406` |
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

PR 164, final checkpoint. This commit holds records only; the product is that of 7ac0b6eb.
WALKING QUESTION, answered by the game: a real fault. A Mount order kept the stopping distance of its click. In 52548734331 (31ba5ffe, mounting unchanged) Enlarge Person ran out by its own timer on the walk to a Huge Horse: stopped at 3.4912 m, 3.3636 m allowed, refused. Corrected (NativeMountedControlService.MountApproach.cs, NativeMountedApproachInterruption.cs: a pending order in real time gets the shorter distance when a body shrinks): on d13edc5f stopped at 3.2447 m, mounted. Controls Medium throughout, Large throughout, Horse shrinking and a fresh order after it behave as before. In turns the clock of effects stands still, so the timer cannot expire on a walk; a made-up removal there is still refused, on purpose.
BUILDS. Most games ran on d13edc5f, the two strike plans on 7ac0b6eb. In src they differ by the one condition that writes the edge record for these two plans; no other plan reaches it, so I did not repeat the others. Against 55b52ba2 (your round 21) d13edc5f is the merge of main 0.3.8, version and documents.
OTHER CORRECTIONS since before-game: loaded turn-based fights counted each fighter twice and did not end; saves and loads as the size gap closes; one lost pair in an exploration save no longer keeps the others on foot; the leg fit of an outgrown Riding Dog.
REVIEWS. 23 direct rounds of walk-fix, passed at 13, 19, 21 and 23; all findings corrected, none open.
NOT PLAYED: two pairs in one exploration save with only one invalid (offline with the product's methods, 51 of 51); Gargantuan on Colossal, wrong owner, unsupported body, polymorph (offline); a spell cast by hand (the plans give the timed buff). The laptop keeps about 17 pictures a run and some far sides are hidden by rock.
FAILURES are listed below and in CURRENT.md: 9 entries with result fail are earlier attempts or older commits. They are marked not required because a later run of the same plan replaced each; none is a check of this candidate, and none was turned into a pass. Older and unchanged: a Medium rider on a Huge mount has nearly straight legs.
Please judge the whole change against the native evidence, and whether the records say no more than it shows.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MountApproachRoute.ps1 | yes | pass | 345 s | Clean candidate, this commit. Includes Fast. Evidence focused#82e1542dba. |
| scripts/Test-CavalierPlan.ps1, whole plan suite in six parts | yes | pass | 3,053 s | 30,543 of 30,543 on 7ac0b6eb, every keyed case once; later commits change records only. |
| Thirteen related scripts on 7ac0b6eb | yes | pass | side by side | Saddles 136, seat attachment 42, growing mounts 146, walk reader 148, walk route 31, resized riders 253, closing saves 385, closing mode lease, deferred save wait, left-handed 160, dwarf reload 164, plan steps 6,323, and interaction 629. The interaction test first gave 7 failures (no end after 60 s) while it ran at low priority beside the plan suite in 430 s; alone the same binary passed 14 of 14 of these groups and then 629 of 629 in 176 s. |
| scripts/chunk7/Test-Chunk7SixPairArchiveAdapter.ps1 | yes | pass | 4 s | 51 of 51 on d13edc5f. One invalid pair of an exploration save, all invalid, and the strict rule of a fight. Native boundaries substituted. |
| DATA cav08-plan-horse-rear-large-01; cav07-plan-mammoth-rear-large-01 | yes | pass | 2.8 and 2.9 min | 7ac0b6eb, package 1ae97f6d, DLL 96b13957. Eight attacks of a Large rider 0.045 m beyond a reach of 3.892 and 4.136 m, behind and ahead, real time and turns, nothing walked or paid. Restored. |
| DATA cav07-plan-bearboar-bear-saveboth-01 and its load cav07-bearboar-cold-bear-saveboth-01 | yes | pass | 2.6 and 3.6 min | d13edc5f. Saved and loaded Large on Huge with both effects; Animal Growth ends first: one ordinary dismount. Restored. |
| DATA cav08 saveturns-03, savepaused-03 and their loads (saveturns-03, savepaused-03b) | yes | pass | 2.5 to 3.5 min each | d13edc5f. The gap closes as the save is asked for, in a turn and in the pause. The loaded fight ends 3 frames after its last enemy. Restored. |
| OLD LAPTOP 52694709862 horse-fades | yes | pass | 100-240 s | d13edc5f, the walk above. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52699136246 horse-fades-tb | yes | pass | 100-240 s | d13edc5f, turns. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52703444996 mammoth-fades | yes | pass | 100-240 s | d13edc5f. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52710169222 turnwalk-controls | yes | pass | 100-240 s | d13edc5f, unmounted and mounted walking. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52718083123 bearboar-dog-late | yes | pass | 100-240 s | d13edc5f, the old negative control. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52725795912 horse-grows | yes | pass | 100-240 s | d13edc5f. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52733373865 mammoth-grows | yes | pass | 100-240 s | d13edc5f. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52741502047 horse-rear | yes | pass | 100-240 s | d13edc5f, Medium rider. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52748558067 bearboar-bear-small | yes | pass | 100-240 s | d13edc5f. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52757516949 bearboar-boar-small | yes | pass | 100-240 s | d13edc5f. The first reading ran into a copy limit; played once. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52766289378 small-saddles | yes | pass | 100-240 s | d13edc5f. One GitHub request timed out while waiting; played once. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52775189793 bearboar-bear-reduced | yes | pass | 100-240 s | d13edc5f, simultaneous resize. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52783866633 bearboar-bear-party | yes | pass | 100-240 s | d13edc5f, two mounted pairs, only the one that lost its size ends. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52690198734 small-enlarged | yes | pass | 100-240 s | 55b52ba2, enlarged Halfling with a sufficient gap. Primary verdict unknown (GitHub kept no copy), recovered from the laptop: pass, by game and reader; installation, mod loader and turn setting verified. |
| OLD LAPTOP 52548734331 horse-fades | no | fail | about 170 s | Earlier attempt, a real FAIL, kept for the record; the required run is 52694709862, passed. 31ba5ffe, the baseline: the fault itself, recovered test-failed. |
| OLD LAPTOP 52551929663, 52563603264 horse-fades-tb | no | fail | about 170 s each | Earlier attempt, a real FAIL, kept for the record; the required run is 52699136246, passed. Mistakes of the plan (surprise round; model not placed); no word on sizes. |
| OLD LAPTOP 52575800955 mammoth-fades | no | fail | about 170 s | Earlier attempt, a real FAIL, kept for the record; the required run is 52703444996, passed. Game part passed, the reader asked for more than 3.9 m; the same record is accepted by the corrected assertion. |
| OLD LAPTOP 52587019042 small-enlarged | no | fail | about 170 s | Earlier attempt, a real FAIL, kept for the record; the required run is 52690198734, passed. 3cb5f2ad, game part passed; the reader judged the Dog's seat wrongly in two points (corrected after your rounds 6 to 18). |
| DATA cav08-plan-bearboar-bear-savepaused-01 | no | fail | about 170 s | Earlier attempt, a real FAIL, kept for the record; the required run is cav08-plan-bearboar-bear-savepaused-03, passed. Game passed, the reader refused; the unchanged record is accepted by the corrected reader. Played again as -03. |
| OLD LAPTOP 52676898056 small-enlarged | no | fail | 168 s | Earlier attempt, a real FAIL, kept for the record; the required run is 52690198734, passed. 1e810b46, time limit of the test. |
| DATA cav08-plan-horse-fades-01 | no | fail | about 170 s | Earlier attempt, a real FAIL, kept for the record; the required run is 52694709862 (OLD LAPTOP), passed. 8630e04f, game and plan passed; the launcher could not prove the mod loader settings, which another project had cut down. The lock was released on the owner's order. |
| DATA cav08-bearboar-cold-bear-saveturns-01 and -02 | no | fail | about 170 s each | Earlier attempt, a real FAIL, kept for the record; the required run is cav08-bearboar-cold-bear-saveturns-03, passed. The loaded fight did not end; cause found and corrected, passed as -03. |
| DATA cav08-bearboar-cold-bear-savepaused-03 | no | fail | 0 | Earlier attempt, a real FAIL, kept for the record; the required run is cav08-bearboar-cold-bear-savepaused-03b, passed. Refused by the time budget before launch: my wrapper asked for 780 s instead of 600 s. |

**Evidence references:**
- CURRENT.md
- docs/CURRENT-KNOWN-ISSUES.md
- docs/GROWING-MOUNTS.md
- src/KingmakerMountedCombat/Integration/NativeMountedControlService.MountApproach.cs
- scripts/runtime/MountApproachChecks.ps1
- scripts/runtime/Assert-LargeEdge.ps1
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

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
