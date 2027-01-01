<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-05-leaving-20261231180041-c267 key=r01-dispositions-c6b37a5e76 part=1/1 sha256=c6b37a5e767deb2bdb858fa494a8d6b4de2e1c9d2d5ed8c3753e3a84bc3b5ea9 -->
### Claude — finding dispositions — round 1

Candidate after corrections: `0634e6281df7f4de8815bdc6c0ecb22741cb5e02`

- **R1-F1** — `fixed` — commits: `0634e6281d`
  Both moments of the finding are reproduced with its numbers, and the reviewed version fails both. OnlyTheSeatLeft now refuses only when neither order makes the foe cross: with the seat where it was, its step would have stayed in reach, and after the turn alone it was already out of reach. Reach is the game's own question for each of the four pairs of places. The expectation in the sweeps comes from that crossing, worked out from the places by the test itself, and no longer from a direction. Consequence, said in the note: a foe that the turn lost before its step did gets off free.
- **R1-F2** — `fixed` — commits: `0634e6281d`
  Ordered retreats through the game's own move command, movement and engagement check: club and spear, real time and turns, mounted and on foot, and with the spear also while the animal turns. Each prints the deciding update: seat and foe before and after, the distance before, after the turn alone, after the step alone and after both, the reach, and that the game moved the foe. The fixed sweeps are kept. Limit: the table turns the animal by its heading, not by a command in a crowd.
- **R1-F3** — `fixed` — commits: `0634e6281d`
  The number is no longer assigned. Combat Reflexes is the game's own component that adds Dexterity's bonus to the reactions of a round; the unit without it is the matched control. Both allowances are read from the game, and the game gives reactions back itself, in real time after their time and in turns at each one's own turn. Starting balance, allowance and payment are printed for each attacker. Limit, said in the note: the blueprint of the shipped feat was not read and not played. The handed-out numbers remain only in the sweeps of 32 places, which ask for the rule and not for the budget.
- **R1-F4** — `fixed` — commits: `0634e6281d`
  Every case prints the reactions of all concerned directly before the measured movement and afterwards, each attack with attacker, target, and hit or miss, and the mod's refusal lines. The two-foe and two-pair cases demand both: the refused rider still had a reaction, and the log names the reason. An empty budget can therefore not pass as a refusal.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-LeavingScenarios.ps1 | yes | pass | 468 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 bea53cdfbc3b3bc877d03e756464c9af0233a764886a4a0dafb85552f8c7a5fa. 40 scenarios. The log shows every place, reaction, blow and refusal. |
| powershell.exe 5.1, one after another: scripts/Test-LeavingReachPlan.ps1, scripts/Test-CrowdedReaction.ps1, scripts/Test-MountedAlpha2AttackPathHarness.ps1 | yes | pass | 2 s, 0 s, 218 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-LeavingScenarios.ps1 -DllPath <the candidate of round 1, 4375bc17> | no | fail | about 16 s | Expected failure of the reviewed rule: 4 of 40, both moments described in R1-F1 and the foe walking away with club and with spear, 10 of 32 places wrong in each. |
| scripts/Test-LeavingScenarios.ps1 -DllPath <released main c24da019> | no | fail | about 16 s | Expected failure of the unrepaired build: 11 of 40. Every number is in docs/evidence/known-issues-2/leaving-reach-scenarios.txt. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
