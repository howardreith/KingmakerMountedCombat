# PR-2 round 66: uncharged saved-choice comparisons and route-sized scans (one Pro finding)

## Finding and ruling

Pro's instruction of 2026-12-04 is saved verbatim at
`analysis-cache/mounted-alpha2-melee-pose-20261124/owner-continuations/pro-review-2026-12-04-round65-finding.md`.
- **Base:** `78d594b7`. The production allowance stays at 8,000,000.
- **Finding:** round 65 did not charge some correspondence work:
  - the waypoint comparisons in `SameRepresentedRoute`;
  - the duplicate-prefix traversal in `SameTravelledSource`;
  - the route-sized scans and copies that match the saved stop, including `withAnchor.AddRange(source)`.

  All of it must be charged to the owning decision before the work runs. Candidates and retries keep sharing one allowance.

The earlier geometry rulings stand (see [PR-2-round65-handoff.md](PR-2-round65-handoff.md)).

## Commits

| Commit | Content |
| --- | --- |
| `ee3ecd3b` | The product fix and the first round-66 fixture. Its gate **failed** on one fixture row (section "Accepted order"); log `round66-direct-gate-ee3ecd3b.log`, SHA-256 `fbee806a…`. Kept as failed evidence. |
| **`b970fdba` (exact fixed source, reviewed H)** | `ee3ecd3b` plus a fixture-only correction: the accepted-order row now asserts that order's actual expired-approach state, and a provisional restricted control is added. No product change. |
| records successor | This file, records only. |

## The fix

| Site | Charge, made before the work |
| --- | --- |
| `SameRepresentedRoute` | one unit per waypoint comparison |
| `SameTravelledSource` | one unit per step of the prefix walk and of each duplicate skip; the route length before its `PointAt` scan |
| `WasRefused` | one unit per refused carrier compared (then `SameStoppingChoice` charges its route comparisons) |
| `ProjectStop` (matching the saved stop) | the route length before each `RouteLength`, `ArcLengthOf` and `PointAt` scan of the fresh geometry; the truncated route length before `RouteLength(route)`; both lengths before `SetApproachGeometry` |
| `UniqueDirectedStopLeg` | the source length before the `PointAt` scan of each candidate passage |
| `MatchesReachedSuffix` | the source length before `withAnchor.AddRange(source)` |
| loop conditions that test `SameWaypoint` or `TryGet` | the charge now precedes the comparison: `CorrespondenceStep() && SameWaypoint(...)` |

- `MountedCorrespondenceWork.Charge(long units)` pays route-sized work up front.
- Every caller of these comparisons is inside one of the three owned decisions: click admission, carrier revalidation or
  redelivery, and first tick.
- The harness's 18 direct `Evaluate` calls now open their own decision (`HarnessDecision.Evaluate`), as the planner's
  `CheckRoute` already did.

## Gate on `b970fdba`: PASS

| Item | Result |
| --- | --- |
| Command | `scripts/Test-Tiers.ps1 -Tier Fast -Focused Test-MmrTbApproachFocused.ps1`, run by `decomposition/pr2/Gate-Round66b-Direct.ps1` on the exact clean commit, with the lane checked first |
| Time | 9.88 minutes |
| Build | PASS |
| Components | 1546 / 0 |
| Validate-Source | 153 / 0 |
| Focused children | 32 of 32 |
| Connected attack-path harness | 1009 / 0 |
| Log | `decomposition/pr2/round66-direct-gate-b970fdba.log`, SHA-256 `ce1cc8f703ab7b98ba0292b42f8945873a1e2260127cc9c07a2f4b1d68e6c34e` |
| Budget | `mounted-alpha2-melee-pose-20261124`, 1,299.9 of 1,845 minutes spent after the gate; every direct development run is imported |

## Matched evidence: the same `b970fdba` fixture on the reviewed baseline `78d594b7`

| Run | Result |
| --- | --- |
| Baseline: `78d594b7` source with the `b970fdba` harness template | **1005 pass, 4 fail**; `r66-baseline-matched2.log`, SHA-256 `4d32d8e8…` |
| Fix: `b970fdba` (gate) | 1009 / 0 |

Each fixture appends 63 copies of the route's end waypoint to the unused tail, beyond the strike point. Work per decision
was measured on the fix with temporary logging that is not committed (`r66-measure.log`, `r66-measure2.log`):

| Decision | Final ordinary | + duplicate tail | Flat restricted | + duplicate tail |
| --- | --- | --- | --- | --- |
| carrier revalidation | 2,142 | 40,698 | 4,186 | 79,534 |
| first tick | 11,072 | 11,072 | 304 | 304 |
| redelivery | 2,668 | 42,232 | 5,146 | 81,439 |

The small allowances (4,096 and 8,192) are above each fixture's carrier revalidation without the tail. Only the duplicate
comparisons can exhaust them.

### Provisional request (R34/R35 flat restricted with the duplicate tail)

This shows the property Pro asked for.

**Production allowance**
- Baseline: **FAIL**. The largest decision is **2**, because the duplicate comparisons are uncharged.
- Fix: **PASS**. Strike with Move debit 0.0166666675, 1 target rule and 1 Standard; the largest decision is **81,439** of 8,000,000.

**Small allowance of 8,192, from the click on**
- Baseline: **FAIL**. The comparisons are free, so nothing exhausts. The request commits, moves 0.0166666675, strikes, and
  spends a Standard. The previous target is replaced.
- Fix: **PASS**.
  - `correspondence-work-exhausted(decision=carrier-revalidation;used=8193;allowance=8192)` stops the click's carrier
    revalidation inside the comparison, at 8,193 of 79,534.
  - The provisional request is refused before acceptance (`order-ended-before-first-tick`). No carrier is delivered.
  - No strike; Move 0 → 0; rules 0; Standard 0; first-tick commits 0.
  - Generation 0 → 0. The previous order's target (`hostile-prior`) and Hold are **kept**. Exactly one exhaustion.

### Accepted order (R34/R35 final ordinary with the duplicate tail, the fixture Pro named)

**Production allowance**
- Baseline: PASS. The largest decision is **10,914**, uncharged.
- Fix: **PASS**. Strike with Move debit 0.0170273781, 1 target rule and 1 Standard; the largest decision is **42,232**.

**Small allowance of 4,096, from the click on**
- Baseline: **FAIL**. The carrier revalidation does not exhaust, because its comparisons are free. The carrier is issued, and
  the allowance is first exceeded in the later first-tick decision (`decision=first-tick;used=4097`).
- Fix: **PASS** with the assertion below.
  - `correspondence-work-exhausted(decision=carrier-revalidation;used=4122;allowance=4096)` stops the comparison early, at
    4,122 of 40,698. No carrier is delivered.
  - No strike; Move unchanged (2.97777772); rules 0; Standard 0; Hold **kept**; exactly one exhaustion.

**The previous order is not preserved here, and no correspondence decision could preserve it.** This click is admitted as an
ordinary route (`AdmitRoute: route-within-grant`, no provisional proposal). Under owner amendment 1, that makes it an
**accepted order**, like native's own click: it replaces the previous order and target at acceptance, before any
correspondence work (click admission does 0 units here).

Exhaustion then ends that accepted order's approach through the existing expired-approach path. The intent is cleared, so
the rider has no manual target afterwards, and the generation goes 0 → 3. Any revalidation failure at carrier issue behaves
the same way.

The first gate on `ee3ecd3b` failed on exactly this: that row asserted the previous target was kept. `b970fdba` asserts the
observed state instead: no carrier, no movement, rule or Standard, Hold kept, and no manual target. The provisional control
above was added to show preservation where it applies.

**Question for Pro and the owner:** should exhaustion on an *accepted* order end its approach in this ordinary
expired-approach way, which is the current behavior and the same as any other revalidation failure? Or should it keep the
accepted intent without a carrier? Nothing in this round changes that policy.

### Other rows affected by the fix

| Row | Baseline | Fix |
| --- | --- | --- |
| R65 redelivery exhaustion (allowance 1) | `used=2`; the row now expects 4, so it fails | `correspondence-work-exhausted(decision=redelivery;used=4;allowance=1)`; zero spend, prior input and Hold kept. The first charge in that decision now pays a 4-vertex route before its scan. |
| 64-edge parallel, X=128, covered, production allowance | work 1,194,052; the smaller route qualifies | work **1,195,109** of 8,000,000. The assertion now **requires** the smaller route to qualify, with no inherited check and no exhaustion; it does. |
| 64-edge parallel, X=0, covered | 4,934 | 4,934 |

All other rows are unchanged: the five clear-sight strikes, the exact 0.125 m redelivery and the covered refusal controls.

## Limits

- Offline only. Units are counted steps, not time.
- The small-allowance seam (`AllowanceOverride`) is offline evidence only.
- No other floating-point variants were swept.
