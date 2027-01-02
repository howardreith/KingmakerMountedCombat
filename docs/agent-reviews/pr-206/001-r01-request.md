<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-09-lion-20261231180107-e51d key=r01-request part=1/1 sha256=6fcebf5bc5a890afa53647c1bda95af86f3bbff7258815b4d3f0b682b44c4081 -->
### Claude — review request — round 1 — candidate `0a0fe9a41d`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-kmc-ki2-09-lion-20261231180107-e51d-r01-9aafe0` |
| Checkpoint | `final` (final) |
| Candidate H | `0a0fe9a41da7aab867b96409dd8070ce09e96d34` |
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

Order of the Lion, three known limits repaired (K05). Under Call of the Wild's own Unbreakable Heart an ally gets one die and no bonus from a fright that cannot take hold; the other mod's part is found by name, with no dependency. Shield of the Liege settles its part when the armor class is finished, so a later foreign shield is counted and Brilliant Energy takes the Lion's part once. A missing Redirect Attack hook is noticed before payment: nothing is redirected or paid and the log says it once. Redirect Attack for an ally on foot in turns has passed in the game.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-CavalierLion.ps1 | yes | pass | 492 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 31395e8e82a998ee315762447a74de40fb16cd8b4570631bf79f327ef5bff38d. No game was started. |
| powershell.exe 5.1, one after another: scripts/Test-CavalierPaw.ps1, scripts/Test-CavalierCotw.ps1, scripts/Test-CavalierCockatrice.ps1, scripts/Test-PatchOrder.ps1 | yes | pass | 6 s, 49 s, 6 s, 2 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-CavalierPlan.ps1 (its broad default: every native plan and its reader, offline) | no | pass | 4244 s | Cavalier native plans: PASS=6203 FAIL=0; engine contracts only=False, offline checks only. On the gate's build and the same commit. A deviation: the rules allow at most 30 minutes for ordinary checks, and this ran much longer. Its time is entered in this sprint's budget. The focused form, -EngineContracts, is used from now on. |
| Test-CavalierLion.ps1 with released main's product (c24da019) | no | fail | not recorded | Expected failure of the unrepaired build. The new checks fail there (4 of the Lion's, 3 of Redirect Attack): docs/evidence/known-issues-2/lion-checks.txt. |
| kmtest cavalier-plan liege-foot @ 1e7af96b, run 53048810647, OLD LAPTOP | no | pass | 17 min | GitHub's own verdict is "unknown": the upload of the result was refused. The result recovered from the laptop is a pass, with the installation restored and verified. scripts/runtime/Read-CavalierPlanRun.ps1 on that result: 16 general checks and all 4 cases pass. Only documents changed since that commit. This run came before any independent review of the branch, which the plan asks for first: a deviation, recorded here. |

**Child acceptance evidence**
- KI09A1 — A fear save by descriptor, by school and by the buff itself, an unrelated save and an ambiguous effect, with and without Unbreakable Heart in both forms: one die there and two once it ends; the Charisma part is tested apart.
- KI09A2 — 512 combinations of shields, late foreign modifiers, the shield-stripping penalty and Brilliant Energy: the Lion gives what +2 adds and never costs the ally anything; the foreign modifier keeps its value.
- KI09A3 — Compared in the probe: the armor class of the very attack holds the bonus, and the attack's list of sources, from which the log line is made, names the part the Lion added with the right amount. By design the ally has no icon and the sheet shows nothing, because the bonus exists only within one calculation; the document says so. How the log looks on screen is not shown.
- KI09A4 — Run 53048810647 (OLD LAPTOP) shows it on foot in turns: in the Lion's own turn for that turn's swift action, in the enemy's turn as one debt paid at the next turn, and nothing redirected or paid without one. Removing each of the three hooks by name is noticed; no foreign hook is replaced.

**Developer self-review**
Read the diff with the game's armor-class rule, buff activation and patch chain. Checked that no foreign list, buff or hook is written, that unreadable lists count as holding down, and 512 combinations against the same attack without the Lion. A shield taken away by an effect of another name is not guessed at.

**Evidence references:**
- docs/missions/cavalier/SPRINT-05B-LION.md
- docs/evidence/known-issues-2/lion-checks.txt
- scripts/runtime/cavalier-plans/liege-foot.json

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
