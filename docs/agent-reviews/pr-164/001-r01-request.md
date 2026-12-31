<!-- agent-review:v1 enrollment=kmc-codex-resized-riders-20261229081811-a6f9 key=r01-request part=1/1 sha256=f16c0122c99d979f07dbf4c51499659e8157a044fb5c82194e26f2c2fbce336e -->
### Claude — review request — round 1 — candidate `e358dd7027`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-resized-riders-20261229081811-a6f9-r01-d941a4` |
| Checkpoint | `before-game` (intermediate) |
| Candidate H | `e358dd702702ffc9daed32aa9bf87199892a5bee` |
| Target B (`main`) | `17e0634dd345543fd465d9ee8d5795d6b82be938` |
| Merge base M | `17e0634dd345543fd465d9ee8d5795d6b82be938` |
| Mission | `kmc-164-resize` sha256 `628a9ae5a5` |
| Workflow | `85362faeb5` |
| Owner guidance | none |
| Owner amendments | none |
| Developer observed | foreground session `3d37677c-8306-416e-975f-7553be26faa9`: models ['claude-opus-5-6'], effort ['high'], permission modes ['auto'] (CLI-recorded transcript; the headless permission profile does not apply to a foreground session) |
| Reviewer requested | Codex `gpt-6.3-astra`, effort `max`, read-only sandbox |
| Round budget | Progress-based (landmark 5) |

**Scope:** Review the existing PR, proposed native reproduction, diagnostics, readers, safety and focused offline results before running the game.

**Exit conditions:**
- The test distinguishes a real mid-approach expiry from an already adjacent rider, a late click, an unrelated order and a missed timing window.
- The coherent change and native test path are safe to exercise. Material pre-game findings are resolved. Native outcomes belong to the final checkpoint.

**Developer summary:**

PR 164 before its first game run. This candidate is an instrumented baseline: relative to the PR head 4967787e only src/.../Diagnostics and the project file change in src, so Mount admission, approach, delivery, riding and restoration are the reviewed PR code. The movement question is open: from the decompiled engine I PREDICT, and have not observed, that a Mount order given as Large keeps ApproachRadius 3.45 m while its delivery asks for at most 3.24 m after Enlarge Person ends on the way. No gameplay fix is included on purpose; it waits for the native reproduction.
Added: Diagnostics/MountApproachTrace.cs (read-only, bounded to 400 ordinary rows, own Harmony id, three hooks on two KMC methods, made only by one plan step, disposed in finally); RuntimeAutomationHost.MountApproach.cs (the traced mount step); two plans, horse-fades (real time: Medium control, lasting Enlarge, Animal Growth running out = size refusal and a fresh order, Enlarge Person running out by itself after the click) and horse-fades-tb (own turn: Medium control, one second left inside a turn, controlled removal, labelled as such); the shared reader scripts/runtime/MountApproachChecks.ps1 and its test. The effects are injected as timed native buffs with AddBuff, not cast. In turns the order gets the engine's own route to its target (existing PlanOwnPath).
The baseline is EXPECTED to fail the last case of each plan if the prediction holds; the reader then names the stopping distance, the legal one and the refusal. Known weakness: a refused last case also fails the generic step and counter checks, which is intended.
Please look for: records that would pass without a real mid-approach expiry, side effects of the trace, unsafe plan steps, and defects in the PR's existing gameplay change.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| powershell -File scripts/Test-MountApproachReader.ps1 | yes | pass | 8 s | 56 of 56. Made-up evidence, the launcher's validator and the hooks on the built product. No game. |
| controller gate focused: scripts/Test-Tiers.ps1 -Tier Fast -Focused Test-MountApproachReader.ps1 | yes | pass | 118.5 s | Clean candidate, build and Fast components. |
| scripts/Test-CavalierPlan.ps1 in six parts (PlanShard.ps1, PlanUnion.ps1) | no | not_run | unfinished | Running on this exact DLL as the review starts, not finished, so no result is claimed. An earlier serial run on the first commit's scripts was stopped by me after 3,200 passing lines and no failure to free the DLL. The game waits for the finished suite as well as for this review. |
| Test-GrowingMountReader, Test-MountedAlpha2SeatAttachment, Test-SaddleChecks, Test-DeferredSaveWait, Test-PlanStepUnits | yes | pass | 10 s, 2 s, 4 s, 30 s, 3 s | 142, 42, 136 checks, readiness equivalence, 5997 steps. Offline. |
| cavalier-plan horse-fades and horse-fades-tb in Kingmaker 2.1.7b | no | not_run | none | Waits for this checkpoint. Belongs to the final one. |

**Evidence references:**
- CURRENT.md, section Resized riders, Movement question
- src/KingmakerMountedCombat/Diagnostics/MountApproachTrace.cs
- scripts/runtime/MountApproachChecks.ps1
- scripts/runtime/cavalier-plans/horse-fades.json
- scripts/runtime/cavalier-plans/horse-fades-tb.json
- src/KingmakerMountedCombat/Integration/NativeMountedControlService.cs PrepareNativeMountApproach
- src/KingmakerMountedCombat/Domain/MountedPlayerAction.cs CombatMountDismountPolicy

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
