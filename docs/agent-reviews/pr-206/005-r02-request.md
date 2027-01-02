<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-09-lion-20261231180107-e51d key=r02-request part=1/1 sha256=bfb671f81df6b40fd8dc5f93611d12803ce76055a406475775bba67dab2a460b -->
### Claude — review request — round 2 — candidate `8ec4edf5d3`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-kmc-ki2-09-lion-20261231180107-e51d-r02-895b61` |
| Checkpoint | `final` (final) |
| Candidate H | `8ec4edf5d3336af7e26863930c3cb11e6b983731` |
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

Correction round for R1-F1 to R1-F6. The checks now run Call of the Wild's own classes from the supported build, bound to its hash, beside matched controls without it. They showed that my description was wrong and the code right: in that build Unbreakable Heart does not hold fears down, Intellect Fortress does. A covered ally whose shield is both stripped and bypassed loses it once. The attack's log names what the Lion added to that very attack and nothing else. The records of the run on OLD LAPTOP are in the repository as an extract made by a script, its two verdicts kept apart. The reader of the foot plan can be checked alone in half a minute. The warning about a lost hook names Redirect Attack.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-CavalierLion.ps1 | yes | pass | 496 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 f9b1c5ebe504fa6e6773cd6af1ef77e49eaec48537daa6bb6a36cbc6e28af007. 52 checks, 151 in the Lion's probe and 84 in the redirect's. The log prints armor class, log lines, sheet, dice and Charisma of every case. |
| powershell.exe 5.1, one after another: scripts/Test-CavalierPlanReader.ps1, scripts/Test-MountedShieldNativeContract.ps1, scripts/Test-CavalierCotw.ps1 | yes | pass | 25 s, 6 s, 65 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-CavalierLion.ps1 on the version of round 1 (0a0fe9a41) | no | fail | about 15 s | Expected failure of the reviewed version: 17 checks of the probe; with the real classes 110 of 224 armor classes and 98 log cases were wrong. |
| scripts/Test-CavalierLion.ps1 on released main c24da019 | no | fail | about 15 s | Expected failure of the unrepaired build: 23 checks of the Lion's probe and 3 of the redirect's. Every number is in docs/evidence/known-issues-2/lion-checks.txt. |
| scripts/Validate-Source.ps1 | no | pass | half a minute | 167 checks, 0 failed. |

**Child acceptance evidence**
- KI09A1 — Five kinds of saves, with and without the real Call of the Wild and with both forms of suppression: a second die only where a fright can take hold, no die of this mod beside another reroll, the Charisma part apart.
- KI09A2 — 224 resolved armor classes, among them stripped, bypassed and both, with late shields that stack and that do not: one shield is lost once, and independent modifiers keep their value.
- KI09A3 — The attack's own log text, the sheet and the icons are compared with the resolved attack for full, partial, displaced and bypassed: the log names exactly what was added, sheet and icons never change.
- KI09A4 — The extract of run 53048810647 (OLD LAPTOP) shows the legal payments on foot in turns, one debt and its collection, a refusal without a resource, and the verified restoration. Removing each of the three hooks is noticed and named.

**Developer self-review**
Read the change with the game's armor-class rule, its modifier list and the other mod's code. Looked for a case in which the Lion costs the ally something or a shield is counted that nobody had: none in 224. No foreign list, buff or hook is written. A shield taken away by an effect of an unknown name is not guessed at. Not checked: the log window on a screen, and another version of Call of the Wild than the pinned one.

**Evidence delta (new since the previous review):**
- `source` scripts/cavalier/CavalierLionWild.cs:187 (R1-F1) — The crossed saves with the mod's own classes.
- `source` src/KingmakerMountedCombat/Domain/CavalierLionRules.cs:43 (R1-F2) — The shield is given back once, for the larger loss.
- `source` scripts/cavalier/CavalierLionWild.cs:101 (R1-F2, R1-F3) — Absolute armor class, log lines, sheet and icons.
- `source` src/KingmakerMountedCombat/Integration/CavalierLion.cs:732 (R1-F2, R1-F3) — Armor class and log settled on the finished calculation.
- `source` docs/evidence/known-issues-2/lion-checks.txt (R1-F1, R1-F2, R1-F3) — All measured lines for this branch, the version of round 1 and released main.
- `source` docs/evidence/known-issues-2/lion-foot-run.txt (R1-F4) — Identity, verdicts, restoration, attacks, payments and next turns of run 53048810647.
- `source` scripts/Test-CavalierPlanReader.ps1:25 (R1-F5) — The reader alone.
- `source` docs/missions/cavalier/SPRINT-05B-LION.md:203 (R1-F5) — Both deviations.
- `source` src/KingmakerMountedCombat/Integration/CavalierPatchPolicy.cs:24 (R1-F6) — The name in the warning.

**Evidence references:**
- docs/missions/cavalier/SPRINT-05B-LION.md
- docs/evidence/known-issues-2/lion-checks.txt
- docs/evidence/known-issues-2/lion-foot-run.txt
- scripts/runtime/cavalier-plans/liege-foot.json

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
