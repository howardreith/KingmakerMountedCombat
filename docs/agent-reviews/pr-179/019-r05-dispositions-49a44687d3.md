<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r05-dispositions-49a44687d3 part=1/1 sha256=49a44687d3be12946082acfb72e0be8e41050ed81313d819453bb21cc6f4cd0e -->
### Claude — finding dispositions — round 5

Candidate after corrections: `88257867492cd345d84db7fbf4aedb3998ca5799`

- **R5-F1** — `fixed` — commits: `c0afa894f7`
  The harness takes the present StartNativeAttack with its state from the product source, compiles, and drives MountPounce beside the ordinary attack, handover, continuation and push checks. It is part of the gate selection now.
- **R5-F2** — `fixed` — commits: `c0afa894f7`
  Assert-KmcPlanSkippedDebt uses the waiting state and the debt seen at the enemy's fall. Both recorded losses of pounce-loss-01 pass the isolated check; an action given back, paid twice or too small a debt is refused; pounce-loss-01 keeps its original failed verdict.
- **R5-F3** — `fixed` — commits: `c0afa894f7`, `21400d609b`, `fec0a1b008`
  Every writer must show the plan, except the named older builds in KmcPlanUnplannedMounts. The stored Smilodon, Elk and chosen-companion records with their plans removed are refused (the old reader passed the first two).
- **R5-F4** — `fixed` — commits: `c0afa894f7`, `7bcf5bfef7`
  Two cases, fell-first (action back) and fell-cooling (still recovering). Both are played in the game in pounce-cases-03, and offline in the harness in both modes.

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

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
