<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-09-lion-20261231180107-e51d key=r03-request part=1/1 sha256=0da81eadd8bc5f1b67c9abaf289e187ff1afa20995e167e0e2f68b2ed0f2f6b2 -->
### Claude — review request — round 3 — candidate `10e534dcf9`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-kmc-ki2-09-lion-20261231180107-e51d-r03-282e95` |
| Checkpoint | `final` (final) |
| Candidate H | `10e534dcf97fc1aa12c59b3581d91710d0cdd851` |
| Target B (`main`) | `14d107288d52ba445afd621429c94b8dfbd3716e` |
| Merge base M | `c24da019bf86d30ce720c542eb220b54a1e83ce2` |
| Mission | `lion` sha256 `f7554baf22` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `c57e687a-eed3-422a-bc7d-d1f5d579a4cf`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Review allowance | Shared foreground sprint `kmc-ki2-09` |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Correction round for R1-F2, R1-F3 and R1-F5. The review was right about the armor class: the effects that take a shield away add up every shield, also two that do not stack, and the one loss that stayed still contained points that had never raised the armor class. A +1 shield with a late +4 gave 9 and a +5 shield with a late +4 gave 6; both give 10 now. My matrix hid it, because it compared with one effect alone, which has the same fault in the game. It now expects whole numbers from the stacking rules. The icons are read from the game's own list, run on the ally, with controls for a hidden effect, one without a picture and a class feature. The whole output of the plan reader is in the repository, bound to its commit and built mod, with the sprint's test budget.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-CavalierLion.ps1 | yes | pass | 688 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 ef487d70ba6be639fbf9a79b3cadaadf260e89a2e035f90bfe0cfd9d4db571f5. 54 checks, 178 in the Lion's probe and 84 in the redirect's. The log prints armor class, the attack's own sources, log lines, sheet and icons of every example. |
| powershell.exe 5.1, one after another: scripts/Test-CavalierPlanReader.ps1, scripts/Test-MountedShieldNativeContract.ps1, scripts/Test-CavalierCotw.ps1 | yes | pass | 44 s, 11 s, 72 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-CavalierLion.ps1 on the version of review 2 (8ec4edf5d, mod f9b1c5eb...) | no | fail | about 15 s | Expected failure: 14 checks of the probe. With the real classes 36 of 224 armor classes were wrong, among them 9 for +1 with a late +4 and 6 for +5 with a late +4; 48 of 108 beside the Mounted Shield; 18 of 512 in the older matrix. |
| scripts/Test-CavalierLion.ps1 on released main c24da019 | no | fail | about 15 s | Expected failure of the unrepaired build: 44 checks of the Lion's probe and 3 of the redirect's. |
| scripts/cavalier/New-LionReaderRecord.ps1 on b3f912fee | no | pass | 37.7 s | 4 sound worlds accepted, 19 altered ones refused, 0 failed, exit code 0. Run directly, so the controller has no entry for it. The commits after it change records only. |
| scripts/Validate-Source.ps1 | no | pass | under a minute | 167 checks, 0 failed. |
| bin/Tests/Release/KingmakerMountedCombat.Tests.exe | no | pass | under a minute | 1842 checks, 0 failed. |

**Child acceptance evidence**
- KI09A1 — Unchanged since the last review: five kinds of saves with and without the real Call of the Wild, 50 cases, all as expected.
- KI09A2 — 224 resolved armor classes with the real classes against whole numbers, among them stripped, bypassed and both, with late shields that stack and that do not: the shield is lost once and costs no more than it gave; independent modifiers keep their value.
- KI09A3 — The attack's own log entries, the sheet and the game's icon list are compared with the resolved attack for full, partial, displaced and bypassed: the log names exactly what was added, sheet and icons never change.
- KI09A4 — The extract of run 53048810647 (OLD LAPTOP) is unchanged; the reader that judged it is shown to accept four sound worlds and to refuse 19 altered ones.

**Developer self-review**
Read the change against the game's armor-class rule, its stacking and what both effects of the other mod add up. One effect alone still costs an ally with two shields more than they gave, with and without the Lion: that is the game's own sum and stays. A shield that another mod adds after these effects have run is not part of what they took. Not checked: the log window and the icons on a screen, and another version of Call of the Wild than the pinned one.

**Evidence delta (new since the previous review):**
- `source` docs/evidence/known-issues-2/lion-checks.txt (R1-F2, R1-F3) — Every measured line for this branch, the version of review 2 and released main; the record of round 1 kept.
- `source` docs/evidence/known-issues-2/lion-foot-reader.txt (R1-F5) — Complete output, exit code, seconds, commit and budget.
- `source` scripts/cavalier/New-LionReaderRecord.ps1 (R1-F5) — How the record is made.

**Evidence delta (cited before (not new)):**
- `source` src/KingmakerMountedCombat/Integration/CavalierLion.cs:752 (R1-F2) — The shield points that never raised the armor class, and the Mounted Shield's left to its own correction.
- `source` src/KingmakerMountedCombat/Domain/CavalierLionRules.cs:52 (R1-F2) — One loss stays, no more than the shields had given.
- `source` scripts/cavalier/CavalierLionWild.cs:205 (R1-F2) — The absolute expectation, with and without the Lion.
- `source` scripts/cavalier/CavalierLionWild.cs:90 (R1-F3) — The game's own icon list, run.
- `source` scripts/cavalier/CavalierLionWild.cs:119 (R1-F3) — Visible, hidden, pictureless and class feature told apart.

**Evidence references:**
- docs/missions/cavalier/SPRINT-05B-LION.md
- docs/evidence/known-issues-2/lion-checks.txt
- docs/evidence/known-issues-2/lion-foot-reader.txt
- docs/evidence/known-issues-2/lion-foot-run.txt
- scripts/runtime/cavalier-plans/liege-foot.json

**Prior findings to assess:** `R1-F2`, `R1-F3`, `R1-F5`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
