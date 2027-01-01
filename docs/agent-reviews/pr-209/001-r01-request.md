<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-12-harness-20261231180125-e397 key=r01-request part=1/1 sha256=2183da099308acc752dd42c62683b8ecdb8f596c63e613680d9110d42e5fc609 -->
### Claude — review request — round 1 — candidate `e2571672bf`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-kmc-ki2-12-harness-20261231180125-e397-r01-014771` |
| Checkpoint | `final` (final) |
| Candidate H | `e2571672bfa70e2db89d7efdc93f411517a0253a` |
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

Older test programs reach their checks again. 26 of 29 stopped before their checks on main; 27 pass now, each held to its exact count of checks, and two end with MISSING INPUT (exit 2) because their recordings are absent. One fault in test-only code: a save-backed test request with a Cavalier or Bear and Boar selection is now refused. A refused settlement after a remote desktop interruption names the changed settings. No player behaviour changes.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-RepairedHarnesses.ps1 | yes | pass | 591 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 1c9b8997436aec4f01ff4d2e43d98e2d5a17c9c878929a77c783a6fd59a66b78. No game was started. |
| powershell.exe 5.1, one after another: scripts/Test-CityToolbarProneFocused.ps1, scripts/Test-CavalierDisplay.ps1 | yes | pass | 39 s, 9 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-RepairedHarnesses.ps1 on released main (c24da019) | no | fail | not recorded | Expected failure of the unrepaired build. 3 pass, 26 fail there. docs/evidence/known-issues-2/older-scripts.md. |

**Child acceptance evidence**
- KI12A1 — T06: the count comes from the reader's own lines, 12 checks, three on a broken reader. T07: the actual restore with the product's rows, copy rule and policies, 15 checks, four wrong methods refused.
- KI12A2 — T09: run r05 is not on this machine and was not found elsewhere; the script ends with MISSING INPUT. The c6a-envelope-a-obstruction gap is recorded apart. The city/toolbar/prone script calls the real harness again. No synthetic pass stands in for a recording.
- KI12A3 — Attack policies 42 checks, owned-area autosave 2, observation lifetime 76, bootstrap reader 135 with fourteen options by identity. The older count of 62 is separated into missing arguments (13), missing recordings, the machine at that moment (2) and stale scripts.
- KI12A4 — T04, T05 and T08 stay in the list. K07: Test-CavalierDisplay.ps1 plays the interruption with throwaway files: the refusal writes nothing and keeps the lock, and the reviewed repair succeeds afterwards. No session was disconnected and #71 is untouched.

**Developer self-review**
Read every changed script against the member it stands in for; where possible the mod's own member is compiled in. Checked that no assertion was loosened or dropped, that each repaired script refuses a wrong case where the table says so, and that a missing recording can never end with 0. Test-CityAreaAdapterBaseline.ps1 is removed: it only compared compile errors of two versions of a harness that compiles again.

**Evidence references:**
- docs/evidence/known-issues-2/older-scripts.md
- scripts/Test-RepairedHarnesses.ps1

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
