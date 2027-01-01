<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-12-harness-20261231180125-e397 key=r03-request part=1/1 sha256=edbc27a5070e2a6f266a1d7cb29896c1072a50053659c211f30d27b967237a9c -->
### Claude — review request — round 3 — candidate `4a3be08908`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-kmc-ki2-12-harness-20261231180125-e397-r03-77b938` |
| Checkpoint | `final` (final) |
| Candidate H | `4a3be08908856709f7972577b33aba4a39992ac7` |
| Target B (`main`) | `14d107288d52ba445afd621429c94b8dfbd3716e` |
| Merge base M | `c24da019bf86d30ce720c542eb220b54a1e83ce2` |
| Mission | `harness` sha256 `523b5153c2` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `c57e687a-eed3-422a-bc7d-d1f5d579a4cf`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Review allowance | Shared foreground sprint `kmc-ki2-12` |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Third round, for the two findings still open. R1-F1: the settlement and recovery test of K07 is now part of the focused list and prints each of its 79 checks, so this candidate's own gate log shows the refusal, the held and the missing lock, the foreign and stale reviews, the preview, the exact recovery with Use Native and the released lock. The refusal for a review of other values is now isolated: only the review's own expected hash differs, and taking that comparison out makes the test fail. R1-F4: the page names the frozen build that one script needs, the branch on which the survey ran, the three additional checks of the bootstrap reader and the 189 children of the collection script. No code of the mod changed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-RepairedHarnesses.ps1 | yes | pass | 548 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 1c9b8997436aec4f01ff4d2e43d98e2d5a17c9c878929a77c783a6fd59a66b78. Closing line: 49 pass, 0 fail, 2 not run because their recordings are not on this machine. The 79 checks of Test-CavalierDisplay.ps1 are printed one by one. |
| powershell.exe 5.1, one after another: scripts/Test-CityToolbarProneFocused.ps1 | yes | pass | 40 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-CavalierDisplay.ps1 with the comparison of the review's own hash taken out (throwaway change) | no | fail | about 15 s | Expected failure: the isolated refusal is caught by nothing else. |
| scripts/Validate-Source.ps1 | no | pass | half a minute | 163 checks, 0 failed. |

**Child acceptance evidence**
- KI12A1 — RepeatedWorldProtocol runs 12 checks and refuses a reader without the line that sets the count; AreaRestorePreflightAdapter runs 15 and refuses four wrong restore methods. Both stopped before their checks on released main.
- KI12A2 — The r05 script ends with MISSING INPUT and exit code 2 after 92 checks; the c6a eligibility script says the same for its own five runs. Neither counts as a pass. The city, toolbar and prone script runs its eight children.
- KI12A3 — Attack policies 42, owned-area autosave 46, observation lifetime 76 and the bootstrap reader 135 checks, the last with the fourteen options by identity. The 62 older failures are sorted by name.
- KI12A4 — The scripts of T04, T05 and T08 still pass and stay in the list with their own closing lines. K07 is exercised offline through refusal, review, preview and recovery on a throwaway key; no real disconnect, no lock bypassed, #71 untouched.

**Developer self-review**
Compared the page's numbers with the logs of both surveys and corrected two counts. Looked for a row that could pass without its closing line, for a script that reads another checkout (one did), and for a place where the recovery exercise helps itself. Not checked: the recordings that are not here, a real remote desktop interruption, and the collection script to its end.

**Evidence delta (new since the previous review):**
- `source` scripts/Test-RepairedHarnesses.ps1:60 (R1-F1) — The exercise in the focused list, with every check shown.
- `source` scripts/Test-CavalierDisplay.ps1:114 (R1-F1) — The refusal in which only the review's expected hash differs.
- `source` docs/evidence/known-issues-2/older-scripts.md:95 (R1-F4) — The row of its own.
- `source` docs/evidence/known-issues-2/older-scripts.md:73 (R1-F4) — Where the survey ran, and all 62 by name.
- `source` docs/evidence/known-issues-2/older-scripts.md:103 (R1-F4) — The collection script's children, counted in its source.

**Evidence delta (cited before (not new)):**
- `source` scripts/Test-CavalierDisplay.ps1:54 (R1-F1) — The whole way from the interruption to the restored values.

**Evidence references:**
- docs/evidence/known-issues-2/older-scripts.md
- scripts/Test-RepairedHarnesses.ps1
- scripts/Test-CavalierDisplay.ps1
- scripts/runtime/PersistenceProfileProtection.ps1

**Prior findings to assess:** `R1-F1`, `R1-F4`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
