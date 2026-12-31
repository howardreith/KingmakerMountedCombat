<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r02-request part=1/1 sha256=49300dcef6d361cbe56648274df8f5a672b47e429cc69f0f1224e021f9745291 -->
### Claude — review request — round 2 — candidate `28751b54ab`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-mounted-charge-pounce-20261230101048-6c18-r02-1dd0eb` |
| Checkpoint | `before-native` (intermediate) |
| Candidate H | `28751b54abea8dc536af3b80d712d0cc569ecd00` |
| Target B (`main`) | `39284f464fa522cbe220cf98a2e679eddf8932e4` |
| Merge base M | `b7e7052696f45aa133722322dc9a94d5fe618f5d` |
| Mission | `kmc-mounted-pounce` sha256 `164c3aa595` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `8e7a237e-c257-453b-8461-04d5e231c44e`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** Independently review the whole existing draft against its base, all subsequent edits, installed game contracts, focused tests, readers, safety and proposed live cases. In-game results are pending.

**Exit conditions:**
- The experiment can distinguish a native full routine from a single strike, extra command, transferred bonus or incorrect payment. The immediate and delayed paths are covered in the plan.
- The build, fixtures and guarded restoration are suitable for the first game runs. Resolve material product and safety findings before launch.

**Developer summary:**

PR 179, second round before its first game run. All ten findings of round 1 are accepted and corrected; none is rebutted.
Product change since round 1 (F1): the exception in the shared movement check is gone and MountedPatchController.cs is again identical to base b7e70526. MountedPairAttackCommand.StartNativeAttack now sets the game's own per-command ForceFullAttack for its one native start, on a turn only and only if the mount has not lost its move action, and clears it with the charge flag in the same finally. Reason: the installed AbilityCustomCharge ignores cooldowns for its attack, so on a turn the installed planner ignores its actor's travel and refuses only for a lost move action; this command must pay and cannot ignore cooldowns. In real time a ride never sets the native restriction (only a Move command that is not UnitMoveTo does), so nothing is set there and an independent restriction stands. After the start the native plan has the last word (mountPounce && IsFullAttack).
Everything else is trace, reader, plans, tests and documents. The trace adds observers only: the plan by weapon before and after the replan, the Standard still owed and the initiative wait at the start of a paired attack, its end cause, the reaction's command id, the charge's own late or joint command, the attack carried to another foe with its distance, reach and place, and which living hostiles the mount reaches. New read-only product members: MountPlanBeforeStart, LastChargeMountCommand.
Self-review: I read the whole diff from b7e70526 again. The new reader and the reader of the base gave the same answer on ten stored game runs (comparison only, with the request's plan-list hash replaced in memory; six fail on that hash alone, four older ones are refused by both for the same reasons).
Open, stated as predictions: pounce-late's delay rests on times measured on Horses; how long a five-blow Pounce lasts in real time has not been measured, so the changes after three blows in pounce-loss and pounce-open may need another moment. Assert-PounceCooling and the exact blow count refuse a run where that went wrong. A blow redirected to another unit is covered offline only.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MountedPounceSelection.ps1 | yes | pass | 575 s | Clean candidate. The focused script runs twelve checks in their own processes and prints their whole output and the hash of the DLL they read, so the receipt binds them: MountedPounceStart, MountedPounceReader (112), CompanionAttackReader, ChargeUseReader, ChargeReachReader, PlanStepUnits, ChosenCompanionReader, MountedRiderFullAttack, OpeningChargeCallbacks, CavalierPlanTraceBinding, ChargeInteractionNativeBindings, MmrAttackOrdersNativeContract. Offline. |
| scripts/Test-CavalierPlan.ps1 in four parts with a proof that the parts add up | no | not_run | unfinished | Not run on this candidate and no result is claimed. The PC is shared and another session has it first; the parts run on this gate build before any game. A failure there comes back to this review. cavalier/Test-MountChargePlan.ps1 is a part of that suite and does not run alone. |
| native plans in Kingmaker 2.1.7b | no | not_run | none | Wait for this checkpoint and for the plan suite. |

**Evidence delta (new since the previous review):**
- `source` src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs:2991-3024 (R1-F1) — the full attack is asked for on this one command, on a turn only, cleared in the same finally
- `source` scripts/Test-MountedPounceStart.ps1:61-85 (R1-F1) — the actual method against a stand-in planner: nested attacks, another actor, an independent restriction, a fault, a cancel and the attacks after it
- `source` scripts/Test-MmrAttackOrdersNativeContract.ps1:163-188 (R1-F1) — the installed planner, getter, own charge and UnitMoveTo exception this rests on
- `source` scripts/runtime/CavalierPlan.ps1:746-758 (R1-F2) — the carried command, its foe in reach at the fall, and no movement
- `source` scripts/Test-MountedPounceReader.ps1:141-154 (R1-F2) — the positive record and the refusals asked for
- `source` scripts/Test-MountedPounceReader.ps1:161-167 (R1-F3) — the real plan assertions under StrictMode with no, one, two and three rows
- `source` scripts/Test-MountedPounceReader.ps1:127-139 (R1-F4) — both ways to cut a strike short: exact blow count, cause, success, replacement and reasons
- `source` scripts/runtime/CavalierPlan.ps1:731-737 (R1-F5) — the debt from the start to the end of the step, from both sides
- `source` scripts/Test-MountedPounceReader.ps1:107-117 (R1-F5) — refund, second payment, early start; valid records in real time and on a turn
- `source` scripts/runtime/MountedPounceChecks.ps1:57-64 (R1-F6) — command, attack, roll and place of the one reaction
- `source` scripts/Test-MountedPounceReader.ps1:187-192 (R1-F6) — the interleaved reaction and its refusals
- `source` scripts/runtime/MountedPounceChecks.ps1:82-88 (R1-F7) — an interval that outlasts the recovery beside a living foe in reach
- `source` scripts/runtime/cavalier-plans/bearboar-smilodon-charge.json:38-40 (R1-F7) — the wait before the target is removed
- `source` scripts/Test-MountedPounceReader.ps1:92-97 (R1-F8) — the native plan by weapon: an added attack passes, duplicate, substitute, truncation and hoof do not
- `source` scripts/runtime/Assert-BarebackArms.ps1:175-176 (R1-F8) — the Elk must gore
- `source` scripts/runtime/MountedPounceChecks.ps1:66-79 (R1-F9) — initiative rolls and turn starts as recorded
- `source` scripts/Test-MountedPounceReader.ps1:169-170 (R1-F9) — the opening strike must still wait for its initiative
- `source` scripts/Test-MountedPounceReader.ps1:199-207 (R1-F9) — both initiative orders, an extra turn of the mount, a round without the pair
- `source` scripts/Test-MountedPounceSelection.ps1:7-33 (R1-F10) — one selection whose whole output and DLL hash stand in the gate receipt

**Evidence delta (cited before (not new)):**
- `gate` focused (R1-F10) — Candidate gate on this commit with Test-MountedPounceSelection.ps1: twelve checks passed

**Evidence references:**
- src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs StartNativeAttack
- src/KingmakerMountedCombat/Domain/MountedChargeMountRules.cs
- scripts/Test-MountedPounceStart.ps1
- scripts/Test-MountedPounceReader.ps1
- scripts/Test-MountedPounceSelection.ps1
- scripts/Test-MmrAttackOrdersNativeContract.ps1
- scripts/runtime/CavalierPlan.ps1 Assert-KmcPlanFollowThrough
- scripts/runtime/MountedPounceChecks.ps1
- scripts/runtime/cavalier-plans/pounce-*.json and .assert.ps1
- docs/CHARGE-INTERACTIONS-SURPRISE.md

**Prior findings to assess:** `R1-F1`, `R1-F10`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`, `R1-F6`, `R1-F7`, `R1-F8`, `R1-F9`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
