<!-- agent-review:v1 enrollment=kmc-codex-resized-riders-20261229081811-a6f9 key=r03-request part=1/1 sha256=60730c32562180262d1073e9f5cd92fad768703ffc0f3b37f328475b698e616e -->
### Claude — review request — round 3 — candidate `31ba5ffe50`

| Field | Value |
|---|---|
| Request ID | `kmc-codex-resized-riders-20261229081811-a6f9-r03-62a323` |
| Checkpoint | `before-game` (intermediate) |
| Candidate H | `31ba5ffe50678ca0ea99af01cdb86837299d1c69` |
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

PR 164 before its first game run, third submission. The three findings of round 2 held up against the code and are fixed. The candidate stays an instrumented baseline: relative to the PR head 4967787e only src/.../Diagnostics and the project file change in src. The movement question is still a prediction; no gameplay fix is included.
Self-review of this correction: I read the whole diff since 21217894, the runner's PlanFlatten and the order in which it asks for the custody, and the outer reader's count checks. I found nothing further to correct.
Remaining limits: the records in the tests are made up from the decompiled engine and the recorder's own cadence. The whole plan suite passed on 21217894 and has not been repeated on this commit, because DATA is lent to another project's game window; CavalierPlan.ps1 and Test-CavalierPlan.ps1 are unchanged since, but the suite also runs the changed outer reader.
Please look for: records that would still pass without a real mid-approach expiry, side effects of the trace, unsafe plan steps, and defects in the PR's existing gameplay change.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| powershell -File scripts/Test-MountApproachReader.ps1 | yes | pass | 7 s | 120 of 120. Made-up evidence, the launcher's validator, the hooks and the wait of the built product through the plan runner's own PlanFlatten, the outer reader's own count statements. No game. |
| controller gate focused: scripts/Test-Tiers.ps1 -Tier Fast -Focused Test-MountApproachReader.ps1 | yes | pass | 86 s | Clean candidate, build and Fast components. Evidence focused#442fd32d77. |
| scripts/Test-CavalierPlan.ps1 in six parts, on the previous candidate 21217894 | no | pass | 2267 s | Whole suite proven by PlanUnion.ps1: 1125 keyed cases each ran once, 5848 distinct checks, 0 failed. Previous commit, not this one. |
| Test-CavalierBannerReader and Test-CavalierOwn, on 21217894 | no | pass | 757 s, 1281 s | 278 and 363 checks. They were unfinished in the last report. |
| scripts/Test-CavalierPlan.ps1 on this candidate | no | not_run | none | Waits until DATA may carry the load again. |
| cavalier-plan horse-fades and horse-fades-tb in Kingmaker 2.1.7b | no | not_run | none | Waits for this checkpoint. Belongs to the final one. |

**Evidence delta (new since the previous review):**
- `source` src/KingmakerMountedCombat/Diagnostics/MountApproachTrace.cs:144-164 (R2-F1) — Watch makes, owns and disposes the recorder within one protected lifetime
- `source` scripts/Test-MountApproachReader.ps1:205-244 (R2-F1) — The product's PlanFlatten driven to a loss of custody before and after the walk begins
- `source` src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.MountApproach.cs:55-62 (R2-F2) — The row held is kept in the frame of the removal, before the fact goes
- `source` scripts/Test-MountApproachReader.ps1:83-86 (R2-F2) — The thinned walk: accepted with the boundary, refused without it, stale radius diagnosed
- `source` scripts/runtime/Test-RuntimeGameResult.ps1:586-590 (R2-F3) — The integer check before the count leaves the zero list
- `source` scripts/Test-MountApproachReader.ps1:262-273 (R2-F3) — Fractional counts near zero and one, and the plan without a late order

**Evidence references:**
- CURRENT.md, second Codex review
- src/KingmakerMountedCombat/Diagnostics/MountApproachTrace.cs
- src/KingmakerMountedCombat/Diagnostics/RuntimeAutomationHost.MountApproach.cs
- scripts/runtime/MountApproachChecks.ps1
- scripts/runtime/Test-RuntimeGameResult.ps1
- scripts/Test-MountApproachReader.ps1

**Prior findings to assess:** `R2-F1`, `R2-F2`, `R2-F3`

_Posted by the agent-review controller through the owner's GitHub account on behalf of the Claude developer. Automated request; not a human review._
