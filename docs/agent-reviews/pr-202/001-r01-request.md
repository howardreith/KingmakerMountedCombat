<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-05-leaving-20261231180041-c267 key=r01-request part=1/1 sha256=a70a2a401e2ea48a5897bba2d4524a522778643e14883b68e0a3ef9a50da924c -->
### Claude — review request — round 1 — candidate `4375bc17d6`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-kmc-ki2-05-leaving-20261231180041-c267-r01-1fb60b` |
| Checkpoint | `final` (final) |
| Candidate H | `4375bc17d69f3fc07af0f042a94839ac2630cb38` |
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

In real time an animal that turned on the spot carried its rider's reach away from a foe, and a foe that moved at all in that moment provoked, also when it came nearer or circled; the rider's reaction was spent. If the foe would still be in reach had the seat not swung, it now provokes only when it walks away. The mod only refuses here; it grants no attack.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-LeavingScenarios.ps1 | yes | pass | 384 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 4b3d59fa84969b55a64ed9e32b07dce0a49b124452475796e5c7291ef8493e33. No game was started. |
| powershell.exe 5.1, one after another: scripts/Test-LeavingReachPlan.ps1, scripts/Test-CrowdedReaction.ps1, scripts/Test-MountedAlpha2AttackPathHarness.ps1 | yes | pass | 2 s, 0 s, 159 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-LeavingScenarios.ps1 on released main (c24da019) | no | fail | not recorded | Expected failure of the unrepaired build. Only the scenarios of the fault fail there; real exits, stationary foes and controls pass. docs/evidence/known-issues-2/leaving-reach-scenarios.txt. |

**Child acceptance evidence**
- KI05A1 — 32 combinations each of turning speed, walking speed and distance, club and spear: a stationary, approaching or circling foe gives no attack; before, approaching gave 23/22 and circling 29/29.
- KI05A2 — A foe that walks away provokes once for every loss of reach, also while the animal turns, with club and spear, in both modes and on foot.
- KI05A3 — With one reaction and with three: rider and animal each get their own attack and each pays with its own reaction; when the pair rides off, a foe with Combat Reflexes may strike each once in turns. One attack against each partner is the current rule; one per pair is named as an owner decision.
- KI05A4 — With two foes and with a second pair turning as well only the foe that walks away provokes, and only the rider it leaves. Reactions before and after are compared, and the log names the reason of each refusal. The stationary-foe cases stay at 0.

**Developer self-review**
Read the diff with the game's engagement tick and attack-of-opportunity handlers. Checked that every new outcome is a refusal, that a loss of reach by the foe's own step still provokes, and that nothing is asked for a pair that moves. Judgement call named in the note: walking away means at least a quarter of the step leads outward.

**Evidence references:**
- docs/LEAVING-REACH.md
- docs/evidence/known-issues-2/leaving-reach-scenarios.txt
- tests/MountedInteractions/Leaving.cs

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
