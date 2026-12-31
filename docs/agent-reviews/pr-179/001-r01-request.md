<!-- agent-review:v1 enrollment=kmc-codex-mounted-charge-pounce-20261230101048-6c18 key=r01-request part=1/1 sha256=c685b236feb8634f6020623df22875a2b21d2dff6a277b21c40970dbf008eaaa -->
### Claude — review request — round 1 — candidate `fe46ee853a`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-mounted-charge-pounce-20261230101048-6c18-r01-15f14a` |
| Checkpoint | `before-native` (intermediate) |
| Candidate H | `fe46ee853a920b22438e9fb91f0b43d6b3241151` |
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

PR 179 before its first game run. Please review the WHOLE proposed change against base b7e70526, not only the commits after the handoff a518b139: the handoff's product code has never run in the game and has had no independent review.
Product claim: on a Mounted Charge a mount that has Pounce when its strike begins makes its own native full attack on the charged foe, by one paid command. MountedPairAttackCommand.StartNativeAttack decides it at the final native replan, in the joint strike and in the delayed one. The product behaviour of a518b139 is unchanged; after it only three observer properties were added in src/.../Integration (MountPounceAtStart, MountHadPounceAtStart, MountStaggeredAtStart, read by the test trace alone) and the rest is Diagnostics, scripts, plans and documents.
Measurement gaps closed before launch, with the reason: (1) the reader judged by the feature at the order, so a delayed strike whose feature changed on the way could not be judged; the trace now records what the strike's own start saw and the plan the game made. (2) Target loss, Stop, a reaction and a feature change in the middle of a charge had no plan; a charge step can now declare one injected change ("meanwhile"), written before it is done so that it cannot repeat, and the reader holds the end to it. (3) chosen-pounce did not show the next activation. New plans: pounce-late, pounce-loss, pounce-turns, pounce-open.
Self-review: I read the complete diff from b7e70526, the decompiled UnitAttack and UnitCombatState contracts it depends on, the bull rush wait, the carry to another enemy and the travel exception. No product defect found. Corrected on the way: faults in my own new test script, and the harness guard described under validation.
Open, stated as predictions: the delay in pounce-late rests on cooldown times measured on Horses, and in pounce-loss and pounce-open on how long a five-blow Pounce lasts in real time, which nobody has measured. Assert-PounceCooling refuses a run where the delay did not happen. A blow redirected to another unit is covered offline only.
Please look for: a way the reader could pass a manufactured, repeated, unpaid or wrongly timed attack; the scope of the PlanningMountPounce travel exception; the bull rush callback when a Pounce outlasts the rider's strike or is interrupted; unsafe plan steps; anything unsafe about launching.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| controller gate focused: Test-Tiers.ps1 -Tier Candidate -AssemblyTarget Kingmaker -Focused Test-CompanionAttackReader.ps1 | yes | pass | 527 s | Clean candidate, alone on its DLL. Two earlier attempts on 99187478 are kept as failed: the first in the build step, because my own plan suite held the DLL; the second in Test-Harness.ps1 with 292 passes and 1 failure, a real one: the source guard for the charge flag allowed one place in the pair command and a518b139 had added a second. The guard now allows exactly these two and pins the second by its structure; five leaking variants of the source were refused in a separate trial. Please judge whether that change of the guard is right. |
| scripts/Test-MountedPounceReader.ps1 | yes | pass | under 1 min | 42 of 42, made-up records with one defect each. Offline. |
| Test-ChargeUseReader, Test-ChargeReachReader, Test-PlanStepUnits, Test-ChosenCompanionReader, Test-MountedRiderFullAttack, Test-OpeningChargeCallbacks, Test-CavalierPlanTraceBinding, Test-ChargeInteractionNativeBindings | yes | pass | 24 s together | 64, 19, 6098 steps, 144, 488, 575, 9, 51. Offline, on the build with the same sources before the commit. |
| scripts/Test-CavalierPlan.ps1 in four parts (PlanShard.ps1, PlanUnion.ps1) | no | not_run | unfinished | Not started again yet: another session times a game on this PC and asked for quiet. It follows on the gate build and no result is claimed. Two earlier runs were stopped by me unfinished, for the DLL clash above and for time. The game waits for the finished suite as well as for this review. |
| native plans in Kingmaker 2.1.7b | no | not_run | none | Wait for this checkpoint. |

**Evidence references:**
- src/KingmakerMountedCombat/Integration/MountedPairAttackCommand.cs StartNativeAttack, PlanningMountPounce
- src/KingmakerMountedCombat/Integration/MountedPatchController.cs RiderFullAttackRestrictionPostfix
- src/KingmakerMountedCombat/Integration/MountedCombatController.ChargeFollowThrough.cs AfterMountStrike, SettleChargePush
- src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.CavalierPlanSteps.cs PlanDuringStrikes
- scripts/runtime/CavalierPlan.ps1 Assert-KmcPlanFollowThrough, Assert-KmcPlanMeanwhile
- scripts/runtime/MountedPounceChecks.ps1
- scripts/runtime/cavalier-plans/pounce-*.json and .assert.ps1
- docs/CHARGE-INTERACTIONS-SURPRISE.md

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
