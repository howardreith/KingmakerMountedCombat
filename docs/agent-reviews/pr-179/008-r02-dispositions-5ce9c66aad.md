<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r02-dispositions-5ce9c66aad part=1/1 sha256=5ce9c66aadba7f0b5ebd26c527d335ce185c007b6c851c220b668a736fdba8ac -->
### Claude — finding dispositions — round 2

Candidate after corrections: `75ec985759aeae1370db8663fb6080932fbef343`

- **R1-F1** — `fixed` — commits: `75ec985759`
  Slot ownership is a condition of the replan and is recorded; the decoded branches of IsFullAttackRestricted and InitAttacks; the stand-in with attack mode, displaced and absent slot, and equality with the game's own charge under 64 sets of restrictions. The nested, cancel, exception and ordinary-attack cases stay.
- **R1-F2** — `fixed` — commits: `75ec985759`
  PlanMountReach is the ordinary reach; only the charge's own strike at the charged foe adds the 5 cm. carried.admitted is the radius the command itself was admitted by. Tests at 2.39 and 2.43 m against 2.40 m, for the carried attack and for the foe at the moment of the loss, and a charged strike within its 5 cm.
- **R1-F4** — `fixed` — commits: `75ec985759`
  The end row of an interrupted attack holds cause, lost, life, able and asked. A death needs a lost, dead target at the end, and an end without a named cause needs in addition an able actor and nobody who had asked for the end; Stop needs its cause and a target that is not lost. Tests for the game's own ending, an unknown cause, a pending interruption, a death only afterwards and a Stop that finds the foe gone.
- **R1-F7** — `fixed` — commits: `75ec985759`
  Steps rested after rest, rest-2 and quiet; Assert-PounceQuiet reads that observation, the positions of both now against the measured reach, orderStopped, other orders of the plan, and every attack or payment of the mount from the charge to the observation.
- **R1-F9** — `fixed` — commits: `75ec985759`
  Assert-PounceTurns starts at the encounter's first turn after the last initiative and reads the ended turns of the plan's waits. Positive for both orders; refusals for a turn of the mount's own before the first charge, between and as passed by the plan, the rider's turn passed before the charge, a second preparation and a missing round.
- **R1-F10** — `fixed` — commits: `75ec985759`
  The plan suite with admission, foundation, compiled engine and mounted-charge reader controls ran on this candidate; see validation. Selection output: tiers-plan-r3.txt in the lab folder, the same nine stages as in the gate receipt.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MountedPounceSelection.ps1 | yes | pass | 349.9 s | Clean candidate; twelve focused checks with their whole output and the DLL hash in the receipt, MountedPounceReader 135, MountedPounceStart 78, orders contract 36. The -Plan output of this selection lists the same nine stages. Offline. |
| scripts/Test-CavalierPlan.ps1 in six parts, with the proof that the parts add up | yes | pass | 985 s | PLAN UNION whole=True keyed=1343 ran-once=1343 distinct=6070 FAIL=0 on commit 75ec9857. The parts ran before the gate on DLL 8b4045ca, built from exactly this source; the gate then built its own DLL d4816f06 from the same commit. Every check that several parts met ran in one of them; all other checks ran in all six. Includes the compiled engine probe, admission, foundation and Test-MountChargePlan. Offline. |
| native plans in Kingmaker 2.1.7b | no | not_run | none | Wait for this checkpoint. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
