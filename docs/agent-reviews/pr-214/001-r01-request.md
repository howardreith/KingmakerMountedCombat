<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-05-casting-20270101101751-3845 key=r01-request part=1/1 sha256=1e6848daae6dbeff8de744f62abc58c9fc161f53b107a611e3b7db7c23290077 -->
### Claude — review request — round 1 — candidate `3987dd1495`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-kmc-ki2-05-casting-20270101101751-3845-r01-cc6bc5` |
| Checkpoint | `final` (final) |
| Candidate H | `3987dd1495b06a0ab7c6cf9e52942d7d71b5c8e0` |
| Target B (`codex/kmc-ki2-05-leaving`) | `84c12fd7097cddd2014f451934cd50ddc9bfc819` |
| Merge base M | `671e158a0aa1322b24ce83955e0705aa36983e3a` |
| Mission | `casting` sha256 `e7d2138943` |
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

A rider who casts beside an enemy that reaches only the animal now makes the game's own defensive-casting check, as on foot, and a failed one provokes that enemy once. One question of the game's cast command is answered; the roll, its difficulty, the exemptions, each reaction and its cost stay the game's. Three differences remain and are documented: a ray's own roll provokes no second time from such an enemy, an enemy that cannot see the animal is not counted, and such an enemy gets no attack for a cast that was defended with success (Counterstrike, Call of the Wild's Spellbreaker). Offline evidence only.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-CastingScenarios.ps1 | yes | pass | 708 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 ac7b3cbf5e8e01962d390597a2981ce4c4e24030c91964bb048faf85f9388002. No game was started. |
| powershell.exe 5.1, one after another: scripts/Test-LeavingScenarios.ps1, scripts/Test-MountedRangedProvocationNativeContract.ps1, scripts/Test-CastingItemObserver.ps1, scripts/Test-MountedAlpha2AttackPathHarness.ps1, scripts/Test-PatchOrder.ps1 | yes | pass | 35 s, 5 s, 3 s, 267 s, 4 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-CastingScenarios.ps1 on released main (c24da019) | no | fail | not recorded | Expected failure of the unrepaired build. 15 of 65 fail there, all with an enemy at the animal only. docs/evidence/known-issues-2/casting-scenarios.txt. |

**Child acceptance evidence**
- KI05B1 — AllThree: a shot, a ray that is cast and then rolled, and a spell without a ray, each with an enemy that reaches the saddle, the animal, both or neither, in real time and in turns, against the same on foot. Sight to the rider and to the animal is taken away separately. An enemy that reaches only an animal it cannot see is not counted; that is documented as unsupported.
- KI05B2 — InReach, AllThree and Exceptions: one defensive roll, one reaction paid, one concentration roll, won and lost; the finished attack rolls; the spellbook slot, the rider's and the animal's actions and the reactions left, against fixed values that are the same on foot. Supernatural and swift abilities are exempt. Counterstrike and Spellbreaker after a defended cast are the precise case that is not supported for an enemy at the animal only.
- KI05B3 — Three: each request in its order with its answer, a first foe that cannot react beside eligible ones at the saddle and at the animal, and three reactions for each enemy, so that one asked twice would strike twice. An arrow in the same moment as the failed roll gives one attack for both. On foot nothing changes.
- KI05B4 — A fault thrown inside the game's engagement refresh during a cast: the game's answer stands and the next refresh works again. The five callback sequences stay hypothetical; no installed mod does that.

**Developer self-review**
Read the diff with UnitUseAbility.OnTick, IsEngaged, the opportunity requests and the older bow repair. Checked that both call sites bind together or neither, that no engagement list is written, and that a fault inside the game's refresh leaves the game's own answer. Two independent reviews before this one: the first found cases that proved less than they claimed, a name read before the mod's own handler and a record that could outlive another mod's veto; all are corrected. Not played: potions, scrolls and wands, spell animations, Call of the Wild's change of the roll. An outside read-only review of this commit found no P1 or P2. Its four remarks are left as they are: if some other mod refuses the rider's bow order before the game queues it, an enemy may be counted once for the next request (older than this branch; no installed mod does it); two comparisons of the scenarios could be stricter; and one sentence of docs/MOUNTED-RANGED-AOO-PROVOCATION.md says that all slots and actions are compared, which holds for 149 of the 173 recorded casts.

**Evidence references:**
- docs/MOUNTED-RANGED-AOO-PROVOCATION.md
- docs/evidence/known-issues-2/casting-scenarios-now.txt
- docs/evidence/known-issues-2/casting-scenarios.txt
- tests/MountedInteractions/Casting.cs
- src/KingmakerMountedCombat/Integration/MountedCastingProvocationSeam.cs

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
