<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-12-harness-20261231180125-e397 key=r02-dispositions-f3d5e533d6 part=1/1 sha256=f3d5e533d6efa61d9fd0386db513fa37e242c19feee4d51ae1d7247aa7834b2e -->
### Claude — finding dispositions — round 2

Candidate after corrections: `4a3be08908856709f7972577b33aba4a39992ac7`

- **R1-F1** — `fixed` — commits: `4a3be08908`
  The gate's own log now carries the exercise: Test-RepairedHarnesses.ps1 runs Test-CavalierDisplay.ps1 and prints its 79 checks, among them the refusal under a held lock, the preflight without a lock, the value of a wrong kind that is named, the foreign run, snapshot and token, values changed after the review, the unchanged preview, the restoration of every value and kind with Use Native, the released lock and the refused repetition. The new case keeps everything valid, with the actual current hash given rightly, and changes only the hash that the review expects: refused, nothing written. Without that comparison in the product the test fails. Only a throwaway registry key and folder are used.
- **R1-F4** — `fixed` — commits: `4a3be08908`
  RegisteredDisableContracts has its own row now: it asks for the package manifest of preview.43 and the DLL of that package, neither of which is on this machine, and no recording would help it; 20 scripts ask for recordings. The survey ran on the branch of 0.3.8, and those that failed there were run once more on 0.3.6. The bootstrap reader had 132 checks before and has 135, three more wrong lists. The collection script names 189 different children, counted in its source, not by a run. The sums of the table agree: 31, 1, 20, 1, 2, 6 and 1 are 62.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-RepairedHarnesses.ps1 | yes | pass | 548 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 1c9b8997436aec4f01ff4d2e43d98e2d5a17c9c878929a77c783a6fd59a66b78. Closing line: 49 pass, 0 fail, 2 not run because their recordings are not on this machine. The 79 checks of Test-CavalierDisplay.ps1 are printed one by one. |
| powershell.exe 5.1, one after another: scripts/Test-CityToolbarProneFocused.ps1 | yes | pass | 40 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-CavalierDisplay.ps1 with the comparison of the review's own hash taken out (throwaway change) | no | fail | about 15 s | Expected failure: the isolated refusal is caught by nothing else. |
| scripts/Validate-Source.ps1 | no | pass | half a minute | 163 checks, 0 failed. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
