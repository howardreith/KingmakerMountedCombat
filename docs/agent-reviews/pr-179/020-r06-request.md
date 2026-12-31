<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r06-request part=1/1 sha256=263f6a3579739c9cc1c10b34ccc9c9cd1d305c1c7758a20326a5eefe9b59b9a6 -->
### Claude — review request — round 6 — candidate `8825786749`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-mounted-charge-pounce-20261230101048-6c18-r06-541146` |
| Checkpoint | `final` (final) |
| Candidate H | `88257867492cd345d84db7fbf4aedb3998ca5799` |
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

PR 179, final checkpoint, second round. All four findings are accepted and corrected. Product source and DLL are unchanged since 02760bd2 (git diff 02760bd2..HEAD -- src is empty; DLL d4816f06).
The cases that only had offline checks at the last round are played: pounce-cases-03 passes 14 of 14, game and live reader. That includes the ordinary bite at another enemy when the charged one falls and the action is back (step fell-first: start 0.03 s after the end of the rider's attack, one Bite on t-side, no charge bonus, one Standard), nothing and no payment while it recovers (fell-cooling), the end after three blows with an eligible second enemy in reach (cut), a reaction between two claws, an opening charge, Stop, staggered, Pounce on both in both modes, the mount first in initiative, an ordinary attack after a ride, and the bull rush.
How it went, in order: the owner extended the test allowance by 30 minutes (recorded in the ledger's allowanceAdjustments). pounce-cases-01 was refused before the game started, because I had the review branch checked out and not the launch branch; launcher-failure.json says launchIssued false. pounce-cases-02 played every step and FAILED its reader in one case of 14: my plan again missed the moment for the carried bite, since the staggered ride before it runs at half speed; the action came back 0.25 s after the end of the rider's attack and the mount lawfully did nothing. It stays a failed run. The plan's next version (7bcf5bfe) changes three distances and nothing in the reader or the assertions; pounce-cases-03 is its only run and passes. The repeated-failure rule was kept: -01 and -02 are two failed attempts in the batch of fec0a1b0, and -03 is a materially changed experiment in a new batch.
All games on DATA, Kingmaker 2.1.7b, every run restored exactly (Mods, saves, parameters, profile). The first four ran with Mounted Combat alone, the others beside 16 other mods, Call of the Wild among them.
chosen-pounce-01: commit 02760bd2, 2026-12-30T19:16:08 to 19:17:25, game PASS, first reader PASS, present reader PASS, runtime-game-result.json sha256 c40229c86306e53780aae16a31652e22a4638aa8527dd90f5b79ebdce7578b2e
bearboar-smilodon-charge-01: commit 02760bd2, 2026-12-30T19:19:47 to 19:21:35, game PASS, first reader FAIL, present reader PASS, runtime-game-result.json sha256 b3ddb25aa74a3c4b96d2b7c36f95ea0a854a2bd9391955b36be4549a9eadcab0
bearboar-leopard-charge-01: commit 02760bd2, 2026-12-30T19:24:42 to 19:26:12, game PASS, first reader PASS, present reader PASS, runtime-game-result.json sha256 8bd4c0b5bdcf1b404bfd52f14a3b7fedf37d21426877a9aa6307f91c808b91dd
bearboar-elk-charge-01: commit 02760bd2, 2026-12-30T19:29:19 to 19:30:39, game PASS, first reader FAIL, present reader PASS, runtime-game-result.json sha256 d02f1e2201bc5c64d7ad6810c37fae92a9fe415c5ba205b215bddf1800548d9f
charge-tb-11: commit 02760bd2, 2026-12-30T19:34:51 to 19:38:04, game PASS, first reader PASS, present reader PASS, runtime-game-result.json sha256 90df194b917a4795eabea59164e7b59294d500cf1dd634367f6ac27c47c348fd
pounce-late-01: commit 691b0f07, 2026-12-30T19:51:24 to 19:53:12, game PASS, first reader PASS, present reader PASS, runtime-game-result.json sha256 1c3c921334fafb073601ae39e3ad281f278b19a68a28b977bf851d57913963a6
pounce-loss-01: commit 691b0f07, 2026-12-30T19:56:13 to 19:58:19, game PASS, first reader FAIL, present reader FAIL, runtime-game-result.json sha256 82588cefda56a5086eeeb297774a3a16dfd40214781fa3095f0467ca3931994f
pounce-loss-02: commit 0e7b0329, 2026-12-30T20:11:34 to 20:12:33, game FAIL, first reader FAIL, present reader incomplete, not judged, runtime-game-result.json sha256 b7826f3ea5f9799b1be3488509f6fe26cb759744130a2271f5735a2e03c71987
pounce-cases-02: commit fec0a1b0, 2026-12-31T03:07:27 to 03:11:30, game PASS, first reader FAIL, present reader FAIL, runtime-game-result.json sha256 11ef939271efbac725e81db5f0f43f3bea84fc7161d507fa5a79e0dc74b6f246
pounce-cases-03: commit 7bcf5bfe, 2026-12-31T03:17:37 to 03:21:22, game PASS, first reader PASS, present reader PASS, runtime-game-result.json sha256 bfdbff90cc7191c612d886ae721806c3d4376109557ee80025236d4df32bba32
Between c0afa894 and fec0a1b0 the stricter reader of F3 first broke 219 checks of the plan suite, because its two simulated worlds recorded no plan. They now record it through the product's own trace; whole suite 0 failures on this commit.
Commits after the last played commit 7bcf5bfe change documents only.
Known limit: between two observations the reader cannot tell when a wait for initiative ended, so there it accepts a range. A blow redirected to another unit is offline only. bearboar-smilodon-strikes (on foot) and charge-joint were not repeated on this DLL.
Self-review: I read the whole difference since afdaaf06 against the four findings, and checked the document's table of special cases against the record of pounce-cases-03 (order, target, charge mark and payment of each blow of the mount).

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MountedPounceSelection.ps1 | yes | pass | 440.1 s | Clean candidate; the selection now contains the attack-path harness (1684 passed, 0 failed) and the reader test (190). Offline. |
| scripts/Test-CavalierPlan.ps1 in five parts | yes | pass | 925 s | PLAN UNION whole=True keyed=1343 ran-once=1343 distinct=6032 FAIL=0. Record C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-88257867/RECORD.txt. Offline. |
| native plans of the first batch in Kingmaker 2.1.7b (mission section 3): chosen-pounce, bearboar-smilodon-charge, bearboar-leopard-charge, bearboar-elk-charge, charge-tb | yes | pass | about 9 min of game processes | Unchanged since the last round. Game PASS five times. bearboar-smilodon-charge and bearboar-elk-charge FAILED their first reader and pass the corrected one on the unchanged record. |
| native plan pounce-cases, run cav08-plan-pounce-cases-03 on 7bcf5bfe | yes | pass | 3 min 45 s | 14 of 14 cases, game and live reader. One run; -02 on the plan version before it failed one case and is listed below. |
| native plan pounce-cases, run cav08-plan-pounce-cases-02 on fec0a1b0 (superseded plan version) | no | fail | 4 min 2 s | Game PASS, reader FAIL in the carried bite: plan timing. Not counted as a pass. |
| native plan pounce-late | no | pass | 1 min 48 s | Elk. |
| native plan pounce-loss, two attempts (superseded by pounce-cases) | no | fail | 3 min | loss-01 game PASS, reader FAIL then and now; loss-02 game FAIL. Fixture faults. |

**Repair diagnosis for R1-F1**
- underlying blocker — The reader inferred what the mount owed and what it had planned instead of requiring the record to say so: where an observation was missing it fell back to an older, weaker rule or to a clock that always runs.
- why repairs failed — The earlier repairs of this group each closed the shape of record that the review had named (a plan read from the equipment, a payment judged from one side). They left the fallbacks themselves in place, so a record without any plan row, or a loss during the wait for initiative, still went down a path nobody had tested. My made-up records never had these gaps, because I wrote them complete.
- required property — A record of a present build passes only if it shows the plan of every mount strike and names its command; what the mount owes follows the game's own clock, which stands still during the wait; an older build is recognised by its identity and never by what is missing.
- changed approach — The permission to omit plans is tied to a closed list of builds, no longer to missing rows. The debt of a skipped strike is bounded with the recorded waiting state and the debt seen at the enemy's fall. The tests start from recorded values and from stored native records with parts removed, not only from made-up ones.
- new evidence — Test-MountedPounceReader.ps1 (190 checks) with the recorded loss values; rejudge-3.txt: stored records without plans refused, 36 stored runs judged as before; pounce-cases-03: fell-cooling and fell-first judged live by this reader, unchanged since c0afa894.

**Evidence delta (new since the previous review):**
- `source` scripts/Test-MountedAlpha2AttackPathHarness.ps1:189-189 (R5-F1) — the production start of the native attack, with its state, goes into the harness
- `source` tests/Chunk7Diagnostics/AttackPathHarnessTemplate.cs:6838-6892 (R5-F1) — joint, delayed and ordinary attacks with and without Pounce, in both modes
- `source` scripts/Test-MountedPounceSelection.ps1:8-8 (R5-F1) — the harness belongs to the gate selection
- `source` scripts/runtime/CavalierPlan.ps1:754-771 (R5-F2) — the debt of a skipped strike with the wait for initiative
- `source` scripts/Test-MountedPounceReader.ps1:201-224 (R5-F2) — the recorded values pass; premature refunds and further payments are refused
- `source` scripts/runtime/CavalierPlan.ps1:561-561 (R5-F3) — the older writers by name
- `source` scripts/Test-MountedPounceReader.ps1:224-236 (R5-F3) — missing plans, missing and mismatched command, and the older writer that may omit them
- `source` scripts/runtime/cavalier-plans/pounce-cases.json:90-97 (R5-F4) — the staggered charge and the short one after it, second foe beside the charged one
- `source` scripts/runtime/cavalier-plans/pounce-cases.assert.ps1:18-22 (R5-F4) — the carried bite
- `source` scripts/runtime/cavalier-plans/pounce-cases.assert.ps1:27-33 (R5-F4) — the cooling mount
- `observation` C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-cases-03/runtime-game-result.json (support: scripts/runtime/cavalier-plans/pounce-cases.json:97-97) (R5-F4) — native: fell-first one ordinary paid bite on t-side; fell-cooling no attack, nothing paid; cut three blows, none on t-f in reach
- `observation` C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/reports/rejudge-3.txt (support: scripts/Test-MountedPounceReader.ps1:201-224) (R5-F2, R5-F3) — 36 stored charge runs, same verdict with old and new reader; pounce-loss-01 fails with both; stored records without plans refused

**Evidence delta (cited before (not new)):**
- `gate` focused (R5-F1, R5-F2, R5-F3, R5-F4) — Candidate gate on this commit

**Evidence references:**
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/reports/rejudge-3.txt
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-chosen-pounce-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-smilodon-charge-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-leopard-charge-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-elk-charge-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-charge-tb-11/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-late-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-loss-01/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-loss-02/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-cases-02/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-cases-03/runtime-game-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-chosen-pounce-01/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-smilodon-charge-01/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-leopard-charge-01/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-bearboar-elk-charge-01/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-charge-tb-11/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-late-01/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-loss-01/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-loss-02/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-cases-02/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-cases-03/runtime-result.json
- C:/Dev/KingmakerMountedCombatLab/runtime-evidence/cav08-plan-pounce-cases-01/launcher-failure.json
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/go-cav08-plan-pounce-cases-02b.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/go-cav08-plan-pounce-cases-03.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-88257867/RECORD.txt
- C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/ledger.py
- docs/CHARGE-INTERACTIONS-SURPRISE.md

**Prior findings to assess:** `R5-F1`, `R5-F2`, `R5-F3`, `R5-F4`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
