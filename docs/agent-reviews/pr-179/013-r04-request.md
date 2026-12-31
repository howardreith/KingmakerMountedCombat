<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r04-request part=1/1 sha256=257bb7527eb8a5f354cd7aaa58bb9319c2122eaf5f4275a9cfa8d0610a4be03d -->
### Claude — review request — round 4 — candidate `02760bd233`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-mounted-charge-pounce-20261230101048-6c18-r04-79b788` |
| Checkpoint | `before-native` (intermediate) |
| Candidate H | `02760bd233c46ba81240b95f325407fbda55807c` |
| Target B (`main`) | `39284f464fa522cbe220cf98a2e679eddf8932e4` |
| Merge base M | `b7e7052696f45aa133722322dc9a94d5fe618f5d` |
| Mission | `kmc-mounted-pounce` sha256 `164c3aa595` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `8e7a237e-c257-453b-8461-04d5e231c44e`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** Independently review the whole existing draft against its base, all subsequent edits, installed game contracts, focused tests, readers, safety and proposed live cases. In-game results are pending.

**Exit conditions:**
- The experiment can distinguish a native full routine from a single strike, extra command, transferred bonus or incorrect payment. The immediate and delayed paths are covered in the plan.
- The build, fixtures and guarded restoration are suitable for the first game runs. Resolve material product and safety findings before launch.

**Developer summary:**

PR 179, fourth round before its first game run. Both open findings are accepted and corrected. The product source is unchanged since round 3: only the reader of the recovery case and its test changed.
F7: what lies between the charge and its observation is now told by the order of the steps, so the step that begins in the observation's frame is outside. The test runs each plan to its last step, with the next step in the observation's frame: the whole Smilodon plan (charge, charged, calm, quiet, rested, clear, off, release), the delayed Elk plan and the Stop plan pass; an order in between, an observation before the charge, no observation, an early one, a foe that is gone, dead or out of reach, a stopped order, a second strike and another payment are refused.
F10: the whole plan suite ran again on this commit and on the gate's own DLL, which it left unchanged. Its record, its six complete outputs and the Test-Tiers -Plan output are files on this machine, outside Git, readable at the absolute paths in evidence_refs; the record names commit, DLL, commands, each part's outcome and file hash, and the proof that every split check ran in exactly one part. Its text:
RECORD of one whole run of scripts/Test-CavalierPlan.ps1 in 6 parts
commit 02760bd233c46ba81240b95f325407fbda55807c, changed files 0
DLL before d4816f064385ac16a9093ba13e49e9b8e8ddd47f6b46be4101b8f0d0c91003d4 *bin/Release/KingmakerMountedCombat.dll
DLL after  d4816f064385ac16a9093ba13e49e9b8e8ddd47f6b46be4101b8f0d0c91003d4 *bin/Release/KingmakerMountedCombat.dll
began 20261230T184141 UTC, 1058 s
command of a part: PlanShard.ps1 -KmcPart k -KmcOf 6, then PlanUnion.ps1 -Tag r4 -Parts 6
PLAN UNION whole=True keyed=1343 ran-once=1343 distinct=6070 FAIL=0
part 0: TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=27 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;  Cavalier native plans: PASS=1360 FAIL=0; engine contracts only=False, offline checks only;SHARD part=0 of=6 seen=1343 took=217;TOTAL PASS=1360 FAIL=0; sha256 4289cf6bd61eece1ad6ab0c5310b4f2ff175101e8c10370b8976359dd3cd6e2b C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/plan0.txt
part 1: TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=27 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;  Cavalier native plans: PASS=1456 FAIL=0; engine contracts only=False, offline checks only;SHARD part=1 of=6 seen=1343 took=221;TOTAL PASS=1456 FAIL=0; sha256 46cdf20ff2f9d09b2cd6a0f3c24d93e5a5d5250090583918aef3582d70d9968c C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/plan1.txt
part 2: TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=27 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;  Cavalier native plans: PASS=1268 FAIL=0; engine contracts only=False, offline checks only;SHARD part=2 of=6 seen=1343 took=211;TOTAL PASS=1268 FAIL=0; sha256 b312c465390fe150e4d6e2d17c0800176c864150f44d98d36aa6dc79bfaa82ee C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/plan2.txt
part 3: TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=27 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;  Cavalier native plans: PASS=1443 FAIL=0; engine contracts only=False, offline checks only;SHARD part=3 of=6 seen=1343 took=246;TOTAL PASS=1443 FAIL=0; sha256 27d74b3b6b35a03f5a90286c152bb1c46d4f97bcedf56198c872e5c167c0f581 C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/plan3.txt
part 4: TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=27 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;  Cavalier native plans: PASS=1164 FAIL=0; engine contracts only=False, offline checks only;SHARD part=4 of=6 seen=1343 took=218;TOTAL PASS=1164 FAIL=0; sha256 52029f85d1763238758b5fe61cf0ebe0157f9574aa19b8053ab14a5b2bae5b11 C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/plan4.txt
part 5: TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=27 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;TOTAL PASS=12 FAIL=0;  Cavalier native plans: PASS=1404 FAIL=0; engine contracts only=False, offline checks only;SHARD part=5 of=6 seen=1343 took=230;TOTAL PASS=1404 FAIL=0; sha256 614f9f598b6aa6289c2b39b139255ac944060e4b275e431a3cd2148946e597f8 C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/plan5.txt
checks by subject (PASS lines, repeated parts once):
  'its request is admitted': 218 pass, 0 fail
  'uses the same reviewed plan': 874 pass, 0 fail
  'same foundation': 1 pass, 0 fail
  'OFFLINE': 1288 pass, 0 fail
  'engine': 22 pass, 0 fail
  'charge': 556 pass, 0 fail
  'ounce': 124 pass, 0 fail
all: 6105 pass, 0 fail; list C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/checks.txt

Self-review: I read the correction against the step order of all plans that use it and found nothing further. Open, stated as predictions as before: the timing of the delayed Elk fixture and of the change after the third blow; the reader refuses a run in which they do not come true.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MountedPounceSelection.ps1 | yes | pass | 359.5 s | Clean candidate; MountedPounceReader 141 checks. Offline. |
| scripts/Test-CavalierPlan.ps1 in six parts | yes | pass | 1058 s | PLAN UNION whole=True keyed=1343 ran-once=1343 distinct=6070 FAIL=0. Record C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/RECORD.txt. Offline. |
| native plans in Kingmaker 2.1.7b | no | not_run | none | Wait for this checkpoint. |

**Repair diagnosis for R1-F7**
- underlying blocker — The recovery case, and with it the evidence of the whole suite, was judged against records I had written by hand, not against the sequence of records the engine writes for the declared plan.
- why repairs failed — Round 2: the made-up wait carried unit states, which a real wait does not record, so the check passed offline and would have failed in the game. Round 3: the wait was right, but the record ended at the observation, so nothing showed that the next step of the plan begins in the same frame and fell inside an interval bounded by time. The suite result was in the same way told and not shown: its records were not named where a reviewer could open them.
- required property — A sound run of a declared plan, to its last step, is accepted; any order of the plan, attack or payment of the mount between the charge and the observation is refused; and the result of every offline check on which the launch rests can be opened and tied to commit and DLL.
- changed approach — The interval is bounded by the positions of the steps in the run and no longer by times or event counts. The test derives all later steps from the plan file and from the engine's own list of the units a step names, up to the last step of the plan. The suite runner writes a record with commit, DLL, commands, the outcome and hash of every part and the reconciliation.
- new evidence — Test-MountedPounceReader.ps1 with 141 checks: the complete Smilodon, delayed Elk and Stop plans pass with a successor in the frame of the observation, which the round-3 reader refuses with "the plan gave another order"; moving that same successor before the observation is refused. RECORD.txt of the whole suite on this commit and the gate DLL.

**Evidence delta (new since the previous review):**
- `source` scripts/runtime/MountedPounceChecks.ps1:99-102 (R1-F7) — the interval by the order of the steps
- `source` scripts/Test-MountedPounceReader.ps1:57-68 (R1-F7) — records to the last step of the plan, the next step in the observation's frame
- `source` scripts/Test-MountedPounceReader.ps1:196-198 (R1-F7) — the refusals of the interval
- `source` scripts/Test-MountedPounceReader.ps1:204-209 (R1-F7) — the complete Smilodon plan
- `observation` C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/RECORD.txt (support: scripts/Test-CavalierPlan.ps1:30-33) (R1-F10) — PLAN UNION whole=True keyed=1343 ran-once=1343 distinct=6070 FAIL=0 on this commit and the gate DLL

**Evidence delta (cited before (not new)):**
- `source` scripts/Test-CavalierPlan.ps1:142-147 (R1-F10) — the suite's own check of the identities this change records, passed in the run
- `observation` C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/reports/tiers-plan-r4.txt (support: scripts/Test-MountedPounceSelection.ps1:2-7) (R1-F10) — Test-Tiers -Plan selection, nine stages
- `gate` focused (R1-F7, R1-F10) — Candidate gate on this commit

**Evidence references:**
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/RECORD.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/checks.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/plan0.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/plan1.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/plan2.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/plan3.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/plan4.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/plan5.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/reports/tiers-plan-r4.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/PlanShard.ps1
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/PlanUnion.ps1
- scripts/runtime/MountedPounceChecks.ps1
- scripts/Test-MountedPounceReader.ps1

**Prior findings to assess:** `R1-F10`, `R1-F7`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
