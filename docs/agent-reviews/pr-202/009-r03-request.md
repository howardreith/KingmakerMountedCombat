<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-05-leaving-20261231180041-c267 key=r03-request part=1/1 sha256=e169c8277f3e2313d78ba494156c29c6d93a7290f7cadc2d8cff721ed1f4c5f5 -->
### Claude — review request — round 3 — candidate `671e158a0a`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-kmc-ki2-05-leaving-20261231180041-c267-r03-e4634a` |
| Checkpoint | `final` (final) |
| Candidate H | `671e158a0aa1322b24ce83955e0705aa36983e3a` |
| Target B (`main`) | `14d107288d52ba445afd621429c94b8dfbd3716e` |
| Merge base M | `c24da019bf86d30ce720c542eb220b54a1e83ce2` |
| Mission | `leaving` sha256 `9438801fca` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `c57e687a-eed3-422a-bc7d-d1f5d579a4cf`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Review allowance | Shared foreground sprint `kmc-ki2-05` |

**Scope:** The complete mission as written.

**Exit conditions:**
- Every requirement of the mission is implemented, with evidence appropriate to each claim; no requirement is weakened or silently dropped.
- Validation follows the repository's own instructions; commands, results and limits are reported honestly.
- Deviations, limitations and deferred optional items are stated explicitly, separate from required work.

**Developer summary:**

Correction round for R1-F3 and R2-F1. The shipped Combat Reflexes was read from the installed game: its four parts with their values are on record, and the offline feat is now built with the same parts and values. All results stayed the same. The note and the list now say which cases have every detail, which are totals, and that the case with one reaction is a control for a spent budget. No product code changed.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-LeavingScenarios.ps1 | yes | pass | 449 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 bea53cdfbc3b3bc877d03e756464c9af0233a764886a4a0dafb85552f8c7a5fa. 40 scenarios. The log shows every place, reaction, blow and refusal. |
| powershell.exe 5.1, one after another: scripts/Test-LeavingReachPlan.ps1, scripts/Test-CrowdedReaction.ps1, scripts/Test-MountedAlpha2AttackPathHarness.ps1 | yes | pass | 2 s, 1 s, 221 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-LeavingScenarios.ps1 -DllPath <the candidate of round 1, 4375bc17> | no | fail | about 16 s | Expected failure of the reviewed rule: 4 of 40, both moments described in R1-F1 and the foe walking away with club and with spear, 10 of 32 places wrong in each. |
| scripts/Test-LeavingScenarios.ps1 -DllPath <released main c24da019> | no | fail | about 16 s | Expected failure of the unrepaired build: 11 of 40. Every number is in docs/evidence/known-issues-2/leaving-reach-scenarios.txt. |

**Child acceptance evidence**
- KI05A1 — 32 combinations each of turning speed, walking speed and distance, club and spear: a stationary, approaching or circling foe gives no attack although reach is lost in 30/30, 23/22 and 29/29 of them. A small outward step that the turn had already outrun gives none either.
- KI05A2 — A foe whose own step crosses the edge provokes once: 22 of 32 places during a turn, a flat step over the new edge, and every ordered retreat by the game's movement, club and spear, both modes, on foot too.
- KI05A3 — With and without Combat Reflexes, built like the shipped feat, each with the budget that the game computes and gives back: rider and animal each get their own attack and each pays with its own reaction. When the pair rides off, a foe with the feat may strike each once in turns. One attack against each partner is the current rule; one for the pair is an owner decision.
- KI05A4 — With two foes and with a second pair turning as well only the foe whose step crosses the edge provokes, and only the rider it leaves. Balances before and after, hit or miss, and the reason of each refusal are recorded, and in the three-reaction case and with the second pair the refused rider is shown to have had a reaction.

**Developer self-review**
This round: compared the feat's parts with the classes that the installed assembly declares; the added condition is asked only for a unit that may not act yet, and no unit of these cases is one. Earlier: read the change with the game's engagement tick, its two questions of reach and the reaction budget. Found during it: with the reviewed rule not only the two moments of the finding were wrong but ten of the 32 places of a foe walking away. The adapter still only refuses; it grants nothing. Not checked: which command turns an animal in a crowd, and anything in a running game.

**Evidence delta (new since the previous review):**
- `source` docs/evidence/known-issues-2/combat-reflexes-contract.txt (R1-F3) — The shipped feat, part by part, with its source, hash and what each part does.
- `source` docs/evidence/known-issues-2/leaving-reach-now.txt (R1-F3, R2-F1) — The results with it, and the corrected introduction.
- `source` docs/LEAVING-REACH.md:38 (R2-F1) — The narrowed description.

**Evidence delta (cited before (not new)):**
- `source` tests/MountedInteractions/Leaving.cs:78 (R1-F3) — The offline feat with the same parts and values.

**Evidence references:**
- docs/LEAVING-REACH.md
- docs/evidence/known-issues-2/leaving-reach-now.txt
- docs/evidence/known-issues-2/leaving-reach-scenarios.txt
- tests/MountedInteractions/Leaving.cs
- docs/evidence/known-issues-2/combat-reflexes-contract.txt
- tests/MountedLeavingTests.cs

**Prior findings to assess:** `R1-F3`, `R2-F1`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
