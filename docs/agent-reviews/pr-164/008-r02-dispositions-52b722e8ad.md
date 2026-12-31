<!-- agent-review:v1 enrollment=kmc-codex-resized-riders-20261229081811-a6f9 key=r02-dispositions-52b722e8ad part=1/1 sha256=52b722e8ad144170af6b4d2e75b2ac165f07f6b9ed0bc2e9539038a9f300d48f -->
### Claude — finding dispositions — round 2

Candidate after corrections: `31ba5ffe50678ca0ea99af01cdb86837299d1c69`

- **R2-F1** — `fixed` — commits: `31ba5ffe50`
  Watch now takes the function that makes the recorder and calls it in the same MoveNext as the click, inside its own using block, so there is no resumption between making and owning it. The step holds no recorder before that. The test drives Watch through the product's own PlanFlatten: custody lost at the second question, before the walk begins, makes no recorder, hook, row or click; lost one frame after the click, the row is written and every hook is back; the next trace can be made. The late delivery, the end without a process and the timeout go through the same runner and still pass.
- **R2-F2** — `fixed` — commits: `31ba5ffe50`
  When the plan takes the effect it first keeps a row 'held' of that very frame, then removes the fact, then keeps 'removed'. The reader asks for 'held' as the last row with the effect, in the frame the plan names; displacement, movement and the pending order are still required of it. The made-up walk can now thin itself as the recorder does (its constant Every is compared with the product's) at 0.1219 m a frame with the removal at 0.5 m: only 0.12 m and the 0.61 m boundary are left under the effect. That record passes, the same without the boundary is refused with 0.12 m of walking, a standing rider is refused, and the stale radius reaches its diagnosis of 3.45 m. Natural expiry is judged as before.
- **R2-F3** — `fixed` — commits: `31ba5ffe50`
  Test-RuntimeGameResult.ps1 now asks that dispatchRejectedCount is a JSON integer before it leaves the zero list. The plan's comparison allows less than 0.001 in all, so an integer that passes it is the exact permitted count. The outer reader's own statements refuse 0.0001 and -0.0001 instead of none, 0.9999 and 1.0001 instead of one, accept the integers 0 and 1, and for a plan without a late order accept only 0.

**Validation (developer-reported):**

| Command | Required | Result | Duration | Scope and limits |
|---|---|---|---|---|
| powershell -File scripts/Test-MountApproachReader.ps1 | yes | pass | 7 s | 120 of 120. Made-up evidence, the launcher's validator, the hooks and the wait of the built product through the plan runner's own PlanFlatten, the outer reader's own count statements. No game. |
| controller gate focused: scripts/Test-Tiers.ps1 -Tier Fast -Focused Test-MountApproachReader.ps1 | yes | pass | 86 s | Clean candidate, build and Fast components. Evidence focused#442fd32d77. |
| scripts/Test-CavalierPlan.ps1 in six parts, on the previous candidate 21217894 | no | pass | 2267 s | Whole suite proven by PlanUnion.ps1: 1125 keyed cases each ran once, 5848 distinct checks, 0 failed. Previous commit, not this one. |
| Test-CavalierBannerReader and Test-CavalierOwn, on 21217894 | no | pass | 757 s, 1281 s | 278 and 363 checks. They were unfinished in the last report. |
| scripts/Test-CavalierPlan.ps1 on this candidate | no | not_run | none | Waits until DATA may carry the load again. |
| cavalier-plan horse-fades and horse-fades-tb in Kingmaker 2.1.7b | no | not_run | none | Waits for this checkpoint. Belongs to the final one. |

_Model-generated developer response (Claude), posted by the agent-review controller through the owner's GitHub account; not a human review._
