<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r05-request part=1/1 sha256=61fb42cd1b0ec2d09b6da8810b4f73233f15ce939a4e144e0e34bc3ad9c257a1 -->
### Claude — review request — round 5 — candidate `afdaaf0684`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-mounted-charge-pounce-20261230101048-6c18-r05-1ea24c` |
| Checkpoint | `final` (final) |
| Candidate H | `afdaaf0684038cc5d35309b412ed043ebf62d9bf` |
| Target B (`main`) | `39284f464fa522cbe220cf98a2e679eddf8932e4` |
| Merge base M | `b7e7052696f45aa133722322dc9a94d5fe618f5d` |
| Mission | `kmc-mounted-pounce` sha256 `164c3aa595` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `8e7a237e-c257-453b-8461-04d5e231c44e`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** Review the complete PR, changes since the handoff, focused checks and final native evidence. Verify command identity, eligibility, spending, target loss, bonus isolation and restoration.

**Exit conditions:**
- Actual Kingmaker traces demonstrate ridden Smilodon Pounce in both combat modes. The second cat, non-Pounce and rider controls have measured results. Delayed delivery and interruption have direct evidence.
- Every material finding is resolved. Evidence is bound to the tested build and each run has a restoration disposition. No missing gameplay evidence is counted as a pass.

**Developer summary:**

PR 179, final checkpoint. Product source and DLL are those the last review passed (02760bd2, DLL d4816f06). Since then only plans, readers, tests and documents changed: git diff 02760bd2..HEAD -- src is empty.
Eight games on DATA, Kingmaker 2.1.7b. The first four ran with Mounted Combat alone, the other four beside 16 other mods, Call of the Wild among them.
chosen-pounce-01: commit 02760bd2, 2026-12-30T19:16:08 to 19:17:25, game PASS, first reader PASS, present reader PASS, runtime-game-result.json sha256 c40229c86306e53780aae16a31652e22a4638aa8527dd90f5b79ebdce7578b2e
bearboar-smilodon-charge-01: commit 02760bd2, 2026-12-30T19:19:47 to 19:21:35, game PASS, first reader FAIL, present reader PASS, runtime-game-result.json sha256 b3ddb25aa74a3c4b96d2b7c36f95ea0a854a2bd9391955b36be4549a9eadcab0
bearboar-leopard-charge-01: commit 02760bd2, 2026-12-30T19:24:42 to 19:26:12, game PASS, first reader PASS, present reader PASS, runtime-game-result.json sha256 8bd4c0b5bdcf1b404bfd52f14a3b7fedf37d21426877a9aa6307f91c808b91dd
bearboar-elk-charge-01: commit 02760bd2, 2026-12-30T19:29:19 to 19:30:39, game PASS, first reader FAIL, present reader PASS, runtime-game-result.json sha256 d02f1e2201bc5c64d7ad6810c37fae92a9fe415c5ba205b215bddf1800548d9f
charge-tb-11: commit 02760bd2, 2026-12-30T19:34:51 to 19:38:04, game PASS, first reader PASS, present reader PASS, runtime-game-result.json sha256 90df194b917a4795eabea59164e7b59294d500cf1dd634367f6ac27c47c348fd
pounce-late-01: commit 691b0f07, 2026-12-30T19:51:24 to 19:53:12, game PASS, first reader PASS, present reader PASS, runtime-game-result.json sha256 1c3c921334fafb073601ae39e3ad281f278b19a68a28b977bf851d57913963a6
pounce-loss-01: commit 691b0f07, 2026-12-30T19:56:13 to 19:58:19, game PASS, first reader FAIL, present reader FAIL, runtime-game-result.json sha256 82588cefda56a5086eeeb297774a3a16dfd40214781fa3095f0467ca3931994f
pounce-loss-02: commit 0e7b0329, 2026-12-30T20:11:34 to 20:12:33, game FAIL, first reader FAIL, present reader incomplete, not judged, runtime-game-result.json sha256 b7826f3ea5f9799b1be3488509f6fe26cb759744130a2271f5735a2e03c71987
Shown by passing runs: the ridden Smilodon's bite and four claws on one command and one Standard in both modes; Leopard; Elk without Pounce; Horse, also with Pounce on the rider only; delayed delivery with Pounce absent, lent, lost and gained (Elk).
Interruption: the direct evidence is step cut of pounce-loss-01 (target dead after three blows, last two claws lost, command Interrupt) and its steps fell-first and fell-alone (target dead before the first blow, nobody in reach, nothing paid). That run is a FAILED run and is not counted as a pass: its second foe stood outside the reach, so three cases were not what the plan declares. pounce-loss-02 stopped at a charge refused for distance (4.70 m, 4.81 m needed), a fixture fault; its first charge is complete with a second foe in reach.
Not played, no pass claimed: everything listed under "Not seen in the game" in docs/CHARGE-INTERACTIONS-SURPRISE.md. The combined plan pounce-cases was refused by the workflow budget before launch (13 min needed, 11.97 left); the budget was not extended.
Reader changes after games: cba3757b (two clocks, found by smilodon-charge-01 and elk-charge-01), 691b0f07 and 0e7b0329 (what the mount owes while it waits for its initiative; second foe). All complete records were judged again with the present reader, both verdicts are kept.
How the validation list is labelled: a first version of this report had all eight runs in one required entry with result fail, and the controller refused it. The mission requires evidence for the five plans of its first batch and asks for each follow-up case to be marked observed, offline or outstanding, so the follow-up plans now have entries of their own that are not marked required. The failed runs stay marked fail. Please object if you hold target loss to be required for this checkpoint: its only direct evidence is a run that failed.
Self-review: I read the whole diff against the base again. My earlier note that all games ran on the base game alone was wrong and is corrected in the documents.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MountedPounceSelection.ps1 | yes | pass | 368.7 s | Clean candidate. Offline. |
| scripts/Test-CavalierPlan.ps1 in six parts | yes | pass | 932 s | PLAN UNION whole=True keyed=1341 ran-once=1341 distinct=6030 FAIL=0. Record C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-afdaaf06/RECORD.txt. Offline. |
| native plans of the first batch in Kingmaker 2.1.7b (mission section 3, "Evidence required on the tested build"): chosen-pounce, bearboar-smilodon-charge, bearboar-leopard-charge, bearboar-elk-charge, charge-tb | yes | pass | about 9 min of game processes | Game PASS five times. bearboar-smilodon-charge and bearboar-elk-charge FAILED their first reader and pass the corrected one on the unchanged record; both verdicts in C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/reports/rejudge-2.txt. |
| native plan pounce-late (follow-up batch) | no | pass | 1 min 48 s | Elk, not the Smilodon. |
| native plan pounce-loss, two attempts (follow-up batch) | no | fail | 3 min | loss-01 game PASS, reader FAIL then and now; loss-02 game FAIL. Fixture faults. No pass is claimed. |
| native plan pounce-cases | no | not_run | none | Refused by the budget before launch. |

**Evidence references:**
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/reports/rejudge-2.txt
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-chosen-pounce-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-smilodon-charge-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-leopard-charge-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-elk-charge-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-charge-tb-11/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-late-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-loss-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-loss-02/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-chosen-pounce-01/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-smilodon-charge-01/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-leopard-charge-01/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-elk-charge-01/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-charge-tb-11/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-late-01/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-loss-01/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-loss-02/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/go-cav08-plan-bearboar-smilodon-charge-01.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/go-cav08-plan-bearboar-leopard-charge-01.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/go-cav08-plan-bearboar-elk-charge-01.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/go-cav08-plan-charge-tb-11.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/go-cav08-plan-pounce-late-01.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/go-cav08-plan-pounce-loss-01.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/go-cav08-plan-pounce-loss-02.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-afdaaf06/RECORD.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/ledger.py
- docs/CHARGE-INTERACTIONS-SURPRISE.md

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
