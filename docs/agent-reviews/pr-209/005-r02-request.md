<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-12-harness-20261231180125-e397 key=r02-request part=1/1 sha256=fad15bf8a306c2864a7245006e587065938f26643736d27e0198ec18b42c4920 -->
### Claude — review request — round 2 — candidate `69ee630025`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-kmc-ki2-12-harness-20261231180125-e397-r02-a781f6` |
| Checkpoint | `final` (final) |
| Candidate H | `69ee6300257fdb0910bf90a7d28a05cc7b5e0c8d` |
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

Correction round for R1-F1 to R1-F6. The interrupted settlement (K07) is now played through to a reviewed recovery that begins with the very values the interruption left. The refusal text says nothing about a lock any more and names every value it does not admit. The list of repaired scripts asks each script for its own closing line, takes the chosen configuration, and grew from 29 to 50 scripts; the owned-area autosave script is one of them. The 62 older failures are accounted for one by one: their names and logs were found again. On the way 20 more stale scripts were found and repaired, and one that compiled another checkout's source. This round changes no code of the mod itself; the guard added in RuntimeProtocol.cs is as reviewed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-RepairedHarnesses.ps1 | yes | pass | 670 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 1c9b8997436aec4f01ff4d2e43d98e2d5a17c9c878929a77c783a6fd59a66b78. Closing line: 48 pass, 0 fail, 2 not run because their recordings are not on this machine. |
| powershell.exe 5.1, one after another: scripts/Test-CityToolbarProneFocused.ps1, scripts/Test-CavalierDisplay.ps1 | yes | pass | 43 s, 14 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-RepairedHarnesses.ps1 -Configuration Debug | no | pass | about 2 min | Before the gate. Without a Debug build the scripts that read the built mod failed and named bin/Debug; with it they passed. |
| scripts/chunk7/Test-Chunk7OwnedPairsEvidence.ps1 | no | pass | 339 s | 1481 checks, 0 failed. Run alone, because it is too long for the list. |
| scripts/Validate-Source.ps1 | no | pass | a few seconds | 163 checks, 0 failed. |
| scripts/chunk7/Test-Chunk7NativeDiagnostics.ps1 | no | not_run | stopped by hand | Begun, and stopped by me at its tenth child. It calls 102 scripts and is no check for an ordinary change. It is not counted; the 15 of its children that were stale were each run by themselves. |

**Child acceptance evidence**
- KI12A1 — RepeatedWorldProtocol runs 12 checks and refuses a reader without the line that sets the count; AreaRestorePreflightAdapter runs 15 and refuses four wrong restore methods. Both stopped before their checks on released main.
- KI12A2 — The r05 script ends with MISSING INPUT and exit code 2 after 92 checks; the c6a eligibility script says the same for its own five runs. Neither counts as a pass. The city, toolbar and prone script runs its eight children.
- KI12A3 — Attack policies 42, owned-area autosave 46, observation lifetime 76 and the bootstrap reader 135 checks, the last with the fourteen options by identity. The 62 older failures are sorted by name.
- KI12A4 — The scripts of T04, T05 and T08 still pass and stay in the list with their own closing lines. K07 is exercised offline through refusal, review, preview and recovery on a throwaway key; no real disconnect, no lock bypassed, #71 untouched.

**Developer self-review**
Compared the page's numbers with the logs of both surveys and corrected two counts. Looked for a row that could pass without its closing line, for a script that reads another checkout (one did), and for a place where the recovery exercise helps itself. Not checked: the recordings that are not here, a real remote desktop interruption, and the collection script to its end.

**Evidence delta (new since the previous review):**
- `source` scripts/Test-CavalierDisplay.ps1:54 (R1-F1, R1-F2) — The whole way from the interruption through refusal and review to the restored values.
- `source` scripts/Test-CavalierDisplay.ps1:104 (R1-F1) — The recovery's own lock, the refused inputs, the preview and the recovery.
- `source` scripts/runtime/PersistenceProfileProtection.ps1:329 (R1-F2) — No lock in the text; a value of a kind that is not admitted is named.
- `source` scripts/Test-RepairedHarnesses.ps1:67 (R1-F5) — The verdict from the closing line.
- `source` scripts/Test-RepairedHarnesses.ps1:86 (R1-F6) — The configuration reaches the scripts that take it.
- `source` scripts/Test-RepairedHarnesses.ps1:13 (R1-F3) — The right script in the list, with its 46 checks.
- `source` docs/evidence/known-issues-2/older-scripts.md:73 (R1-F4) — All 62 by name.

**Evidence delta (cited before (not new)):**
- `source` docs/evidence/known-issues-2/older-scripts.md:40 (R1-F4, R1-F5) — The corrected base line.

**Evidence references:**
- docs/evidence/known-issues-2/older-scripts.md
- scripts/Test-RepairedHarnesses.ps1
- scripts/Test-CavalierDisplay.ps1
- scripts/runtime/PersistenceProfileProtection.ps1

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
