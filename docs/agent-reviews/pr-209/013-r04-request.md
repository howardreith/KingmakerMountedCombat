<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-12-harness-20261231180125-e397 key=r04-request part=1/1 sha256=becac0d05a597015f854eaca23cd67cc68ffe3ad702c94e92e425c03158b1a9a -->
### Claude — review request — round 4 — candidate `8f8934d38b`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-kmc-ki2-12-harness-20261231180125-e397-r04-a887ab` |
| Checkpoint | `final` (final) |
| Candidate H | `8f8934d38bfe622a673de1cd3e8017b28813f906` |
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

Fourth round, for the one finding still open, R1-F1. The earlier exercise called single functions with made-up transaction records, and it wrote the receipt itself. That part is gone. A new test, Test-ReviewedScreenRecovery.ps1 (57 checks), runs the two recovery scripts themselves, each call a process of its own, from a copy in a temporary lab with valid Mods, saves and transaction records. The sums of the review are taken once. The recovery looks at everything again under its own lock, writes its own receipt, releases its lock and refuses a second run. No code of the mod and no recovery script changed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-RepairedHarnesses.ps1 | yes | pass | 966 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 1c9b8997436aec4f01ff4d2e43d98e2d5a17c9c878929a77c783a6fd59a66b78. Closing line: 50 pass, 0 fail, 2 not run because their recordings are not on this machine. The 57 checks of Test-ReviewedScreenRecovery.ps1 and the 66 of Test-CavalierDisplay.ps1 are printed one by one. |
| powershell.exe 5.1, one after another: scripts/Test-CityToolbarProneFocused.ps1 | yes | pass | 43 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-ReviewedScreenRecovery.ps1 against seven copies of the scripts, each with one check of the recovery taken out (throwaway changes) | no | fail | one to three minutes each | Expected failures, each at its own check: the second look at Mods and saves under the lock; the restore's own comparison with the reviewed sums; the preflight's comparison of Params.xml with its reviewed sum; the refusal of a replay; the preflight's comparison of Mods and saves; the release of the lock; the second admission of the transaction's record under the lock. In these copies, and in the same copy unweakened (57 passed), the check for a running game was taken out, because another session had one open. |
| scripts/Validate-Source.ps1 | no | pass | half a minute | 163 checks, 0 failed. |

**Child acceptance evidence**
- KI12A1 — RepeatedWorldProtocol runs 12 checks and refuses a reader without the line that sets the count; AreaRestorePreflightAdapter runs 15 and refuses four wrong restore methods. Both stopped before their checks on released main.
- KI12A2 — The r05 script ends with MISSING INPUT and exit code 2 after 92 checks; the c6a eligibility script says the same for its own five runs. Neither counts as a pass. The city, toolbar and prone script runs its eight children.
- KI12A3 — Attack policies 42, owned-area autosave 46, observation lifetime 76 and the bootstrap reader 135 checks, the last with the fourteen options by identity. The 62 older failures are sorted by name.
- KI12A4 — The scripts of T04, T05 and T08 still pass and stay in the list with their own closing lines. K07: the refused settlement (66 checks) and the reviewed recovery by the recovery scripts themselves (57 checks), offline in a temporary lab; no real disconnect, no guard loosened, #71 untouched.

**Developer self-review**
Looked for places where the exercise helps itself: every change that a case makes is undone by the case and the lab is compared with its state before the recovery begins. Compared the scripts of the copy with the repository's. Taken out of Test-CavalierDisplay.ps1: the 13 checks of the made-up recovery. Limits: no real game or remote desktop session; the review's line stands in for a second reader; the test refuses to run beside an open game, as the recovery scripts do.

**Repair diagnosis for R1-F1**
- underlying blocker — The exercise stood beside the recovery script, not in it. It called Restore-KmcPersistenceStartupSettings and the admission function directly, so the script's own preflight of Mods, saves and settings, its second look under the lock and its receipt were never reached.
- why repairs failed — Both repairs added cases to the same in-process exercise. Its transaction record held made-up sums (rows of d and e) for Mods and saves that did not exist, so the real preflight could only have refused it. Its helper hashed Params.xml anew for every call, so a later change could never be stale. It wrote the receipt itself, so the refusal of a replay proved only that a file was there.
- required property — One reviewed recovery, run by the script that an operator runs, over inventories that really match the transaction's records, with sums fixed at the review, a second look under the lock, and a receipt, a released lock and a refused replay that come from the script.
- changed approach — No function of the recovery is called by the test any more. The unchanged scripts run as processes in a disposable lab; the lab's records come from the ordinary transaction functions and the transaction's own recovery script; and after each refusal and preview the whole lab is compared, file by file with bytes and times.
- new evidence — The 57 checks in this candidate's gate log. They fail when a single check of the recovery scripts is taken out: the preflight of Mods and saves, the reviewed sum of Params.xml, each of the three second looks under the lock, the release of the lock, the refusal of a replay.

**Evidence delta (new since the previous review):**
- `source` scripts/Test-ReviewedScreenRecovery.ps1:179 (R1-F1) — From the review to the receipt, with each refusal before the lock.
- `source` scripts/Test-ReviewedScreenRecovery.ps1:170 (R1-F1) — The sums of the review, taken once as constants.
- `source` scripts/Test-ReviewedScreenRecovery.ps1:193 (R1-F1) — A Params.xml changed after the review in an otherwise admissible way: refused without writes, admitted only by a preview with a fresh sum.
- `source` scripts/Test-ReviewedScreenRecovery.ps1:207 (R1-F1) — The second look under the recovery's lock, and the lock left behind and taken over.
- `source` scripts/Test-ReviewedScreenRecovery.ps1:148 (R1-F1) — Exact restoration, the script's own receipt and the released lock.
- `source` scripts/Test-ReviewedScreenRecovery.ps1:6 (R1-F1) — The five simulated stages.
- `source` scripts/Test-RepairedHarnesses.ps1:12 (R1-F1) — The test in the focused list, with every check shown.
- `source` docs/evidence/known-issues-2/older-scripts.md:131 (R1-F1) — The page's account of it, stage by stage.

**Evidence references:**
- scripts/Test-ReviewedScreenRecovery.ps1
- scripts/Test-CavalierDisplay.ps1
- scripts/Test-RepairedHarnesses.ps1
- docs/evidence/known-issues-2/older-scripts.md
- scripts/runtime/Recover-KmcPersistenceProfile.ps1
- scripts/runtime/Recover-KingmakerRuntimeTransaction.ps1

**Prior findings to assess:** `R1-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
