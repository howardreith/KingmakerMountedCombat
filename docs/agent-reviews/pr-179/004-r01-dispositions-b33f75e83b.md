<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r01-dispositions-b33f75e83b part=1/1 sha256=b33f75e83bdc7914ea230aff2c8bf15e6f25775a39eed8d3eb5890bc0a0f3ade -->
### Claude — finding dispositions — round 1

Candidate after corrections: `28751b54abea8dc536af3b80d712d0cc569ecd00`

- **R1-F1** — `fixed` — commits: `38b60a95fe`, `eeda968278`, `28751b54ab`
  StartNativeAttack; RiderFullAttackRestrictionPostfix restored to base. Test-MountedPounceStart.ps1 compiles the actual method and rules against a stand-in planner: eligible replan, nested attack of the same mount, a reaction and another actor inside the start, an independent restriction, a throwing start, a cancelled start, the next ordinary attack and the same command started again; four broken variants of the method were refused in a trial. Test-MmrAttackOrdersNativeContract.ps1 binds the installed getter, planner order, AbilityCustomCharge and the UnitMoveTo exception, and that only StartNativeAttack writes the switch. Test-Harness.ps1 pins the structure.
- **R1-F2** — `fixed` — commits: `38b60a95fe`, `eeda968278`, `28751b54ab`
  Trace follow.command, follow.carried, follow.others and meanwhile.others; Assert-KmcPlanOtherStrike and Test-KmcPlanReached. The charge's allowance check stays for its own strikes; an attack carried on is judged by its own numbers. Reader tests: the positive record with allowance, measured, command and roll identity, and refusals for a fresh order, another command, another roll, a walk, an unreachable foe, the bonus and a second swing.
- **R1-F3** — `fixed` — commits: `38b60a95fe`, `eeda968278`, `28751b54ab`
  Every count is over @(Get-PounceSwings ...). The reader test runs the real assertion files of the plans under StrictMode with zero, one, two and three rows; one or two delivered blows of a rider with a plan of three are refused.
- **R1-F4** — `fixed` — commits: `38b60a95fe`, `eeda968278`, `28751b54ab`
  Exactly the blows seen at the change; the terminal must be Interrupt, after the change, with the cause of that change; Stop may name itself, a death may not; the foe must be dead. The two plans now change after three blows. Tests with two, three, four and five blows, another cause, a success, an ineffective change and a replacement attack, for both ways.
- **R1-F5** — `fixed` — commits: `38b60a95fe`, `eeda968278`, `28751b54ab`
  owed at the native start must be 0; Assert-KmcPlanStrikeDebt checks the debt at each later blow and at the end from both sides; Assert-PounceCooling compares the native start with the end of the earlier payment; a strike not made must leave the old debt to its ordinary decay. Tests in real time and on a turn.
- **R1-F6** — `fixed` — commits: `38b60a95fe`, `eeda968278`, `28751b54ab`
  meanwhile.command is the reaction's own command id; Assert-PounceReaction binds command, attack and roll, the place between the second blow and the last, and refuses the charge flag or its rows. Four refusals.
- **R1-F7** — `fixed` — commits: `38b60a95fe`, `eeda968278`, `28751b54ab`
  bearboar-smilodon-charge now waits 8 s beside the living foe before it removes it; pounce-late and pounce-open wait as well. Assert-PounceQuiet wants the action back for half a second or more, a conscious foe in reach and in combat, and no attack command. In 38 stored waits of 3 s or more a pair beside a living foe began nothing by itself.
- **R1-F8** — `fixed` — commits: `38b60a95fe`, `eeda968278`, `28751b54ab`
  plan.weapons and plan.admitted; delivery is compared with that list blow by blow, a cut strike with its beginning. Fixtures keep the species expectations and the Elk must gore. Tests: an added native bite passes; a duplicate, a substitute, a short routine and a hoof for the gore are refused.
- **R1-F9** — `fixed` — commits: `38b60a95fe`, `eeda968278`, `28751b54ab`
  Assert-PounceInitiative and Assert-PounceTurns on the recorded rolls and turn starts, for both orders; the opening strike must still wait for its initiative at its start, be exempt there and pay at its blow. Negative cases for each.
- **R1-F10** — `fixed` — commits: `38b60a95fe`, `eeda968278`, `28751b54ab`
  Test-MountedPounceSelection.ps1 is one name for the gate; its whole output is in the receipt. The plan suite is outstanding, as stated above.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MountedPounceSelection.ps1 | yes | pass | 575 s | Clean candidate. The focused script runs twelve checks in their own processes and prints their whole output and the hash of the DLL they read, so the receipt binds them: MountedPounceStart, MountedPounceReader (112), CompanionAttackReader, ChargeUseReader, ChargeReachReader, PlanStepUnits, ChosenCompanionReader, MountedRiderFullAttack, OpeningChargeCallbacks, CavalierPlanTraceBinding, ChargeInteractionNativeBindings, MmrAttackOrdersNativeContract. Offline. |
| scripts/Test-CavalierPlan.ps1 in four parts with a proof that the parts add up | no | not_run | unfinished | Not run on this candidate and no result is claimed. The PC is shared and another session has it first; the parts run on this gate build before any game. A failure there comes back to this review. cavalier/Test-MountChargePlan.ps1 is a part of that suite and does not run alone. |
| native plans in Kingmaker 2.1.7b | no | not_run | none | Wait for this checkpoint and for the plan suite. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
