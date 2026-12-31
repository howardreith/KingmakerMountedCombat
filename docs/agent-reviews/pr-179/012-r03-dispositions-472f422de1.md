<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r03-dispositions-472f422de1 part=1/1 sha256=472f422de191c591d8b4407cda41c213d320325ab037ee406422c8b1cd88b9f7 -->
### Claude — finding dispositions — round 3

Candidate after corrections: `02760bd233c46ba81240b95f325407fbda55807c`

- **R1-F7** — `fixed` — commits: `02760bd233`
  Assert-PounceQuiet bounds the interval by the positions of the steps; event window, readiness, reach and orderStopped as before. Test-MountedPounceReader.ps1 runs the plans to their last step.
- **R1-F10** — `fixed` — commits: `02760bd233`
  RECORD.txt (sha256 1cc463fbd151095bd12f07ba0c4fd3094b4e2b654e82ac6bdfa8a6821795da14), plan0.txt to plan5.txt and checks.txt in C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4, and C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/reports/tiers-plan-r4.txt (sha256 c9a1f2cecdf135e407d886e31202cba535de7709eb584f8676bfada4c3db36a6).

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MountedPounceSelection.ps1 | yes | pass | 359.5 s | Clean candidate; MountedPounceReader 141 checks. Offline. |
| scripts/Test-CavalierPlan.ps1 in six parts | yes | pass | 1058 s | PLAN UNION whole=True keyed=1343 ran-once=1343 distinct=6070 FAIL=0. Record C:/Dev/KingmakerMountedCombatLab/analysis-cache/pounce-20261230/suites/wave-r4/RECORD.txt. Offline. |
| native plans in Kingmaker 2.1.7b | no | not_run | none | Wait for this checkpoint. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
