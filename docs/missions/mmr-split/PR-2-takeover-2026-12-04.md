# PR-2 takeover by Claude and change of review process (2026-12-04)

## 1. Process change (owner directive, 2026-12-04)

The owner directed on 2026-12-04 that Claude take over the current Mounted Combat sprint, working independently: updates are
pushed to this PR or to new PRs, and the owner sends the output and PR links to Pro for review. The Codex agent-review
controller workflow is to be treated as **broken and unusable until further notice**.

- Verbatim record: `analysis-cache/mounted-alpha2-melee-pose-20261124/owner-continuations/owner-continuation-2026-12-04-claude-independent-pro-review.md`,
  SHA-256 `fff619e0803fba5b924e0a7a35150111a6f8b5f7c804b293bebc1ac6aa933be6`.
- The enrollment `kmc-codex-mmr-tb-approach-20261126213805-50cc` is **left untouched**: not cancelled, not edited, not
  transferred. Its last recorded state is ACTIVE, develop, 63 of 100 reviews, R63-F1 and R63-F2 open, bound to Codex thread
  `01a2282d`. The PR #18 transfer path (Codex to Claude through the controller) is no longer needed for this work.
- From here on, there are no controller `verify`, `push` or `review` steps. The gate is the repository's own
  `scripts/Test-Tiers.ps1 -Tier Fast -Focused Test-MmrTbApproachFocused.ps1`, metered under the existing budget
  `mounted-alpha2-melee-pose-20261124`. Pushes are ordinary fast-forward pushes after a payload audit (clean worktree,
  approved origin, fast-forward, no attribution trailers).
- The 2026-12-03 standing authorization still governs scope: deliver the MMR-01 to MMR-07 private alpha. No merge, release,
  permanent installation or change to protected saves. Its references to "independent acceptance" are now served by Pro's review.

## 2. State at takeover

| Child | PR | State |
| --- | --- | --- |
| PR-1 attack orders (MMR-03/04/05) | #65 | accepted, frozen (H `aa15e1f2`, A `f7edd298`) |
| PR-2 TB approach (MMR-02) | #70 | **this PR, not accepted** |
| PR-3 horse seat (MMR-01) | #68 | accepted, frozen (H `8bfe701d`, A `54311f1d`) |
| PR-4 Trip (MMR-06) | #66 | accepted, frozen (H `d615d1d5`, A `78c9bae4`) |
| PR-5 Bite (MMR-07) | #67 | accepted, frozen (H `1253836a`, A `dc5ef19d`) |
| PR-6 integration and private-alpha ZIP | n/a | waits on PR-2 |

The PR-2 review history so far:
- **Rounds:** 63 formal reviews, every one `changes_required`.
- **Findings:** about 382 entries across P1/P2/P3. Carried findings are counted once per review that lists them.
- **Growth:** the mission set three rounds as the original allowance. Since the extraction commit `e6b75f29`:
  - `Integration/PairedAttackClickProbe.cs` grew from 86 to 3,576 lines;
  - `tests/Chunk7Diagnostics/AttackPathHarnessTemplate.cs` grew by about 13,000 lines.
- **Latest findings:** rounds 52 to 63 concern one area, the arrival correspondence in `PairedAttackClickProbe`
  (`SharesDirectedOccurrence`, the queued-stop anchors and their helpers). The cases are at single-precision rounding scale,
  for example a reached origin at `Lerp(A, E, 2^-23)` and routes offset by 1/1024 m across 64 subdivided edges.

## 3. Round-64 candidate: gated and pushed

| Item | Value |
| --- | --- |
| Candidate H | `36f63405082fcfb60de60d5280e4272df7dc8a06` (records), pushed to `codex/mmr-tb-approach` |
| Product and fixture | `561e27965acc595d7ead702338381b27524b965a` (R63-F1, R63-F2) |
| Matched connected evidence | [PR-2-round64-connected-evidence.md](PR-2-round64-connected-evidence.md): round-63 baseline 996 pass with 5 distinguishing failures; correction 1,001 / 0 |
| Gate | Fast tier on the exact clean candidate, **PASS** in 10.81 minutes: build; components 1545/0; Validate-Source 153/0; focused `Test-MmrTbApproachFocused.ps1` 32 of 32 children (attack-path harness 1001/0) |
| Gate log | `analysis-cache/mounted-alpha2-melee-pose-20261124/decomposition/pr2/round64-direct-gate-36f63405.log`, SHA-256 `c0ceebcb067f508673daeb56ba653e073b64dfbb5cab91ab25a266f25c18f5a4` |
| Budget | `mounted-alpha2-melee-pose-20261124`: 1,225.35 of 1,845 minutes spent after the gate |

**Environment note.** The first two gate attempts failed at the build step in under two seconds. Both logs are kept as
`round64-direct-gate-36f63405-attempt{1,2}-env-failure.log` (SHA-256 `3f5eff3a…` and `8a7a6138…`).
- The cause is on the host, not in the product. `pwsh` always puts its own module directories first in `PSModulePath`.
  MSBuild passes that path to the Windows PowerShell 5.1 child in the csproj target `RequireUmmBuildReference`. That child then
  resolves PowerShell 7's `Microsoft.PowerShell.Utility` 7.0.0.0, which has no `Get-FileHash`.
- The passing run used a wrapper that imports pwsh's core modules, puts 5.1's system module directory first, and runs
  `Test-Tiers.ps1` in the same process. No repository file was changed.
- The wrapper first checks that the candidate is exact and clean. It also refuses while any Kingmaker or MSBuild process runs,
  while the Gunslinger compatibility lock exists, or while a KMC transaction lock exists, as the earlier gate wrapper did.

Limits: the evidence is offline only (`nativeProof=false`). Live frame time is not measured. N02 and N03 stay with the
owner's playtest.

## 4. Independent read of the round-64 change

R63-F2, the 3D plateau origin, is a narrow extension:
- a reached point that keeps a waypoint's X/Z and advances only in height can anchor its original 3D edge;
- `CoDirected` lets a 3D run cross a planar-zero edge;
- 3D subdivision still decides membership.

R63-F1 adds route-level proofs that run before any witness pair is built:
- `ArrivalRunEnvelope.Disjoint`, which uses an angular bound and a separation bound;
- `EarlierRevisits`, which limits the earlier edges that need checking;
- lazy witnesses and an early return when no revisit is possible.

Each proof is sound only if its bound covers the true single-precision Lerp rounding, stated as 2^-19 of the largest
planar coordinate. I have not re-derived those bounds independently. A wrong "disjoint" answer would make the route skip an
inherited sight recheck (see section 5), so this is the part of the change that most needs Pro's scrutiny. Smaller notes:
- the `EarlierRevisits` table builds an `ArrivalRunEnvelope` for each candidate edge, and each one rescans the whole route
  for `largestCoordinate`;
- the envelope test `Disjoint` compares every pair of edges in the two runs.

Both costs are polynomial and small for real Kingmaker paths. They are not linear.

## 5. Structural observation, and what I propose instead of continuing round by round

**What the correspondence decides.** `SharesDirectedOccurrence` has one production consumer, `RequiredSampleAdmits` in the
disc branch (`PairedAttackClickProbe.cs`, about line 2500). There, a sight sample that **failed** on the earlier route is
rechecked on the new route only when two conditions hold:
1. the sample lies inside the new arrival disc;
2. `SharesDirectedOccurrence` returns true.

When it returns false, the sample counts as admitted **without a check**. The recheck evaluates the point under the **new**
route's own final heading (`discFrom` to `discTo`). The correspondence result can therefore change a verdict in only one
direction: it can skip a sight check that would fail, under the new route's delivered heading, at a point where native
arrival can complete. It can never cause a refusal that the recheck would not also cause.

**What the controls require.** The "independent" controls require that skip:
- R48-F2 "rounded listed return independent", R63-F1 "parallel in radius" and "earlier revisit".
- The fixture's sight oracle blocks the eye position wherever it occurs. The R48-F2 row prints identical larger and smaller
  expected eyes, `1.054402/-0.0530428179` and `1.054402/-0.0530428253`.
- The controls still require the smaller route to prove under cover with **zero** eye checks. Its arrival disc thus contains
  a point where, by the fixture's own oracle, the rider would arrive blind.

The round-7 design (R6-F1) was that every position native can accept as arrival admits the strike. The 33-point disc sampling
is already a stated limit of that design. Ignoring a point that is *known* to fail is a further and different relaxation.

**Proposal A: always recheck.** Remove the occurrence gate, so that a retained failed disc sample inside the new disc is always
rechecked under the new route's heading.
- *Safety:* the change can only turn an admission into a refusal, and only where a known sample genuinely fails under the
  new heading.
- *Code:* it removes the need for `SharesDirectedOccurrence` and its helpers. Some helpers are shared with the queued-stop
  anchor search and would stay.
- *Performance:* every R60-F1, R61-F1, R62-F1 and R63-F1 blow-up happened in this function, so that class of finding goes with it.
- *Cost:* the independent-visit controls under cover change from admit to refuse.

  Whether that is a loss of approach functionality, which the owner amendments forbid, or a correction, is the decision I'm
  asking Pro and the owner to make. **An offline experiment is pending.** The one-line removal is ready in a scratch worktree,
  and the full connected harness will run on it. The result will list exactly which rows change. The run is deferred only
  because a peer project asked for the shared lane; see section 7.

**Proposal B: a fail-closed contract for queued-stop selection on redelivery** (R52-F1, R61-F2, R63-F2).
- The current failure there is lawful. The queued strike is refused without spending, and the prior input and Hold are kept.
- I propose to state an explicit contract:
  - no spend without a strike, no LOS bypass, an exact carrier and native authority are absolute;
  - finding the queued stop at single-precision rounding boundaries is best effort, and failure must take the lawful
    refusal path.
- I also propose a hard per-decision work bound that takes that same refusal path, instead of another algorithmic refinement
  for each new boundary case.
- This needs agreement, because the earlier reviewer treated each such loss as blocking.

## 6. Questions for Pro

1. Is the round-64 change (section 4) correct, and are its rounding-envelope bounds sound?
2. Section 5A: should a failed sight sample known to lie inside a new arrival disc ever be skipped because the new route is a
   "different occurrence"? If not, I will implement Proposal A, update the affected controls, and simplify the code.
3. Section 5B: is a lawful refusal acceptable as the result when queued-stop correspondence is ambiguous at rounding
   scale, with a hard work bound that takes the same path?
4. What does Pro consider the acceptance bar for PR-2, so that PR-6 integration and the private-alpha ZIP can proceed?

## 7. Next steps

- Run the section 5A experiment once the Kingmaker Gunslinger session releases the shared lane. Its request: no Kingmaker
  launch, Build-Local or loader-compat work for about 75 minutes from about 12:05 UTC. The experiment is offline, but it
  was deferred anyway as a courtesy. Record the rows that change.
- Apply Pro's dispositions. After PR-2 is accepted, compose PR-6 from the four frozen children and PR-2, then build the
  private-alpha ZIP under the 2026-12-03 authorization.
