<!-- agent-review:v1 enrollment=kmc-codex-kmc-ki2-05-leaving-20261231180041-c267 key=r02-dispositions-352b62cba5 part=1/1 sha256=352b62cba5d4d0b0c077e87f6260a9ceaf43a03c99f44f015feb3decaaae4bb2 -->
### Claude — finding dispositions — round 2

Candidate after corrections: `671e158a0aa1322b24ce83955e0705aa36983e3a`

- **R1-F3** — `fixed` — commits: `671e158a0a`
  Combat Reflexes was read from the installed game's own asset file, bound by object, length and hash: a DerivativeStatBonus from Dexterity to AttackOfOpportunityCount, its recalculation when Dexterity changes, the condition that lets a unit react before its first turn, and a hint for the level-up window. It has no other part, so nothing else decides who is eligible. The offline feat had only the first part; it now has the three that act, with the shipped values, on units with Dexterity 14: 1 + 2 = 3 reactions. The comparisons were run again. The starting allowance, the payment and the controls with one reaction, in real time and for the two partners in turns are unchanged. The feat was not played in a running game.
- **R2-F1** — `fixed` — commits: `671e158a0a`
  The note and the introduction of the list now tell single cases with every detail from the sweeps, which give totals, and from the pair that rides off, which has attacks and payments without places. The two-foe case with one reaction is named as a control for a spent reaction; the three-reaction case and the second pair are the ones that show a refusal with a reaction left.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-LeavingScenarios.ps1 | yes | pass | 449 s | Exact candidate, clean worktree, passed:true in the controller receipt. DLL SHA-256 bea53cdfbc3b3bc877d03e756464c9af0233a764886a4a0dafb85552f8c7a5fa. 40 scenarios. The log shows every place, reaction, blow and refusal. |
| powershell.exe 5.1, one after another: scripts/Test-LeavingReachPlan.ps1, scripts/Test-CrowdedReaction.ps1, scripts/Test-MountedAlpha2AttackPathHarness.ps1 | yes | pass | 2 s, 1 s, 221 s | Run directly after the gate, on its build and the same clean commit; the controller's gate takes only one focused script, so these have no controller receipt. Each ended with exit code 0. |
| scripts/Test-LeavingScenarios.ps1 -DllPath <the candidate of round 1, 4375bc17> | no | fail | about 16 s | Expected failure of the reviewed rule: 4 of 40, both moments described in R1-F1 and the foe walking away with club and with spear, 10 of 32 places wrong in each. |
| scripts/Test-LeavingScenarios.ps1 -DllPath <released main c24da019> | no | fail | about 16 s | Expected failure of the unrepaired build: 11 of 40. Every number is in docs/evidence/known-issues-2/leaving-reach-scenarios.txt. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
