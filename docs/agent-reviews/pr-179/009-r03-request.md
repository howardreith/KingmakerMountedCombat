<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r03-request part=1/1 sha256=fe504ac7c632dc8f355066a4e7d2061c44de3011175d5c720abba81a480001ec -->
### Claude — review request — round 3 — candidate `75ec985759`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-mounted-charge-pounce-20261230101048-6c18-r03-522ae3` |
| Checkpoint | `before-native` (intermediate) |
| Candidate H | `75ec985759aeae1370db8663fb6080932fbef343` |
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

PR 179, third round before its first game run. The six findings that stayed open are accepted and corrected; none is rebutted.
Product change since round 2 (F1), one condition: StartNativeAttack asks for the full attack only while its own command holds the mount's Standard slot; the trace records it. The attack mode: the installed planner's branches are now decoded in the contract test, not only its call sites. An attack that ignores cooldowns, which is what the installed AbilityCustomCharge orders, is refused on a turn for a lost move action and for nothing else, so it skips the getter that holds both the actor's travel and EnabledFullAttack. ForceFullAttack is OR-ed in before that refusal is asked. The command-local override under IsMoveActionRestricted therefore gives the same answer as the game's own charge; the stand-in shows the same number of blows under all 64 sets of restrictions, on a turn and in real time.
Everything else is trace, reader, plans, tests and documents: the ordinary reach for every foe but the charged one's own strike (F2); at the end of a paired attack its cause with what held then (F4); an observation step after each quiet wait, because a wait without a unit records no states, which my made-up record had hidden (F7); turns read from the encounter's first start, with the turns the plan passed (F9). In F7 the test now builds the later steps from the plan file and from the engine's own list of the units a step names.
Self-review: I read the correction and the callers it touches, and stored records of real runs for the shape of waits, observations, passed turns and orderStopped (never recorded for a mounted charge in any stored run). The plan suite, run whole for the first time on this branch, stopped twice at its offline worlds and found what the focused checks had not: the new end row asked attacks for a target's loss although those worlds' attacks have no actor, and the check of the trace's identities did not know the two new ones. The row is now written for an interrupted attack only, the worlds give their paired attacks the actor a real one always has, and the check names both identities. All 31 offline plans play and are read.
Open, stated as predictions as before: pounce-late's delay rests on times measured on Horses; the length of a five-blow Pounce in real time is not measured, so the changes after three blows may need another moment; the reader refuses such a run. A blow redirected to another unit is covered offline only.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-MountedPounceSelection.ps1 | yes | pass | 349.9 s | Clean candidate; twelve focused checks with their whole output and the DLL hash in the receipt, MountedPounceReader 135, MountedPounceStart 78, orders contract 36. The -Plan output of this selection lists the same nine stages. Offline. |
| scripts/Test-CavalierPlan.ps1 in six parts, with the proof that the parts add up | yes | pass | 985 s | PLAN UNION whole=True keyed=1343 ran-once=1343 distinct=6070 FAIL=0 on commit 75ec9857. The parts ran before the gate on DLL 8b4045ca, built from exactly this source; the gate then built its own DLL d4816f06 from the same commit. Every check that several parts met ran in one of them; all other checks ran in all six. Includes the compiled engine probe, admission, foundation and Test-MountChargePlan. Offline. |
| native plans in Kingmaker 2.1.7b | no | not_run | none | Wait for this checkpoint. |

**Evidence delta (new since the previous review):**
- `source` scripts/cavalier/CavalierOrderWorld.cs:681-681 (R1-F10) — the offline worlds that the whole suite plays, repaired
- `source` src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs:2997-3001 (R1-F1) — the replan asks for a full attack only for the command in the slot
- `source` scripts/Test-MmrAttackOrdersNativeContract.ps1:178-201 (R1-F1) — the installed control flow, instruction by instruction
- `source` scripts/Test-MountedPounceStart.ps1:77-87 (R1-F1) — displaced and absent slot, attack mode, equality with the game's own charge
- `source` src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierPlanSteps.cs:1757-1762 (R1-F2) — ordinary reach without the charge's 5 cm
- `source` scripts/Test-MountedPounceReader.ps1:166-169 (R1-F2) — both sides of the ordinary radius and the charge's own allowance
- `source` src/KingmakerMountedCombat/Diagnostics/CavalierPlanTrace.cs:1080-1090 (R1-F4) — what held when the attack ended
- `source` scripts/Test-MountedPounceReader.ps1:145-148 (R1-F4) — causes that count and causes that do not
- `source` scripts/runtime/cavalier-plans/pounce-open.json:54-54 (R1-F7) — an observation after the wait
- `source` scripts/Test-MountedPounceReader.ps1:57-67 (R1-F7) — later steps built from the plan and the engine's own list of named units
- `source` scripts/Test-MountedPounceReader.ps1:193-197 (R1-F7) — missing state, payment, stopped order, reach and combat
- `source` scripts/runtime/MountedPounceChecks.ps1:80-88 (R1-F9) — the whole encounter and the passed turns
- `source` scripts/Test-MountedPounceReader.ps1:229-239 (R1-F9) — both orders and the refusals asked for
- `source` scripts/Test-CavalierPlan.ps1:718-718 (R1-F10) — the mounted-charge reader control is a part of the plan suite that ran

**Evidence delta (cited before (not new)):**
- `gate` focused (R1-F10) — Candidate gate on this commit

**Evidence references:**
- src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs StartNativeAttack
- scripts/Test-MmrAttackOrdersNativeContract.ps1
- scripts/Test-MountedPounceStart.ps1
- scripts/Test-MountedPounceReader.ps1
- scripts/runtime/CavalierPlan.ps1
- scripts/runtime/MountedPounceChecks.ps1
- docs/CHARGE-INTERACTIONS-SURPRISE.md

**Prior findings to assess:** `R1-F1`, `R1-F10`, `R1-F2`, `R1-F4`, `R1-F7`, `R1-F9`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
