<!-- agent-review:v1 enrollment=kmc-codex-resized-riders-20261229081811-a6f9 key=r02-request part=1/1 sha256=0221d91b70987d85715d88abc4548ba76081ba45611286fb1a4548e34c05229e -->
### Claude — review request — round 2 — candidate `2121789452`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-resized-riders-20261229081811-a6f9-r02-34dd05` |
| Checkpoint | `before-game` (intermediate) |
| Candidate H | `21217894525b704cebe8dd9e433ec9d9f9887867` |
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

PR 164 before its first game run, second submission. All five findings of round 1 held up against the code and are fixed. The candidate is still an instrumented baseline: relative to the PR head 4967787e only src/.../Diagnostics and the project file change in src, so Mount admission, approach, delivery, riding and restoration are the PR's own code. The movement question stays open: a Mount order given while Large is PREDICTED, not observed, to stop at 3.45 m where 3.24 m are allowed after Enlarge Person ends on the way. No gameplay fix is included; it waits for the native reproduction.
What changed: the recorder now hooks four KMC methods (PrepareNativeMountApproach, ResolveDeliveringShell, the 3-argument TryExecuteNativeMount, RejectDispatch) with five read-only hooks under its own Harmony id, and no game method: a first version hooked UnitActionController.UpdateCooldowns, which the offline runtime could not patch, so the charge is read between the game's own act event and the delivery instead. The scenario still injects timed native buffs with AddBuff; it does not cast them.
The baseline is EXPECTED to fail the last case of each plan if the prediction holds. The reader is deliberately strict: a run that misses the moment is reported as not exercised.
Known limits: the records in the tests are made up, and their shapes follow the decompiled engine. If the real order of events differs, the reader refuses a sound run; I would then judge the kept evidence again and report both verdicts.
Please look for: records that would still pass without a real mid-approach expiry, side effects of the trace, unsafe plan steps, and defects in the PR's existing gameplay change.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| powershell -File scripts/Test-MountApproachReader.ps1 | yes | pass | 6 s | 103 of 103. Made-up evidence, the launcher's validator, the wait and the hooks on the built product, the outer result reader's own statements. No game. |
| controller gate focused: scripts/Test-Tiers.ps1 -Tier Fast -Focused Test-MountApproachReader.ps1 | yes | pass | 90 s | Clean candidate, build and Fast components. Evidence focused#442fd32d77. |
| scripts/Test-CavalierPlan.ps1 in six parts (PlanShard.ps1, PlanUnion.ps1) | no | not_run | 12 min so far | Unfinished at submission, so not claimed: running on this exact commit, more than 10,000 result lines so far, no FAIL. The whole result comes with the next report; I start no game before it is complete. |
| Readers that share the changed scripts | no | pass | 578 s | 13 passed: Test-CavalierBondAfter, IsolatedCreate, ChallengeFixture, Respec, TacticianReader, TacticianCombatReader, TacticianLifeReader, PartyReader, PartnerCover, Test-GrowingMountReader, SaddleChecks, RuntimeArtifactManifestContract, MountedArcheryPlan. Not claimed: Test-CavalierBannerReader and Test-CavalierOwn were cut by my own 9-minute limit without a failure and run again now; PersistenceValidationEvidence needs a run id; the two Finalize2 readers need old evidence folders that this lab no longer holds. |
| cavalier-plan horse-fades and horse-fades-tb in Kingmaker 2.1.7b | no | not_run | none | Waits for this checkpoint. Belongs to the final one. |

**Evidence delta (new since the previous review):**
- `source` scripts/runtime/MountApproachChecks.ps1:74-94 (R1-F1) — Get-MountChange: walking under the effect, the order pending on both sides of the change, and the removal event between the two frames
- `source` scripts/Test-MountApproachReader.ps1:80-84 (R1-F1) — The refused cases: movement first seen without the effect, an event in another frame, an order over before the expiry, a gap; the sound record passes at line 70
- `source` scripts/runtime/MountApproachChecks.ps1:21-41 (R1-F2) — The admitted order, its Move slot, its own delivery, control and refusal
- `source` scripts/Test-MountApproachReader.ps1:85-91 (R1-F2) — The refused cases: a replaced or empty Move slot, another order's delivery for the same pair, another control, nobody admitted
- `source` src/KingmakerMountedCombat/Diagnostics/MountApproachTrace.cs:145-163 (R1-F3) — Watch: the wait, the rows written in finally, the hooks removed after them; line 53 holds the end condition
- `source` scripts/Test-MountApproachReader.ps1:193-219 (R1-F3) — The built method driven to a late delivery, to an end without a process, and to a timeout
- `source` scripts/runtime/MountApproachChecks.ps1:104-120 (R1-F4) — Assert-MountTooSmall: the two accepted ends and the size rule's words before and after the change
- `source` scripts/Test-MountApproachReader.ps1:220-238 (R1-F4) — The outer reader's own count statements on whole records, both forms accepted, extra and unknown rejections refused
- `source` scripts/runtime/MountApproachChecks.ps1:121-139 (R1-F5) — Assert-MountSpending: walking against the turn's time moved, one move action for the order, nothing else
- `source` scripts/Test-MountApproachReader.ps1:142-149 (R1-F5) — The refused cases, each shared by every order of the plan: a free walk, a free or double Mount, a standard action; also a refund and a companion charge

**Evidence references:**
- CURRENT.md, first Codex review of the experiment
- src/KingmakerMountedCombat/Diagnostics/MountApproachTrace.cs
- src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.MountApproach.cs
- scripts/runtime/MountApproachChecks.ps1
- scripts/runtime/CavalierPlan.ps1 Assert-KmcPlanFinalControls
- scripts/runtime/Test-RuntimeGameResult.ps1
- scripts/Test-MountApproachReader.ps1

**Prior findings to assess:** `R1-F1`, `R1-F2`, `R1-F3`, `R1-F4`, `R1-F5`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
