# PR-2 round 65: bounded route correspondence (acceptance handoff for Pro)

## 1. Authority and ruling

The owner forwarded Pro's ruling of 2026-12-04 on experiment 5A. It is saved verbatim at
`analysis-cache/mounted-alpha2-melee-pose-20261124/owner-continuations/pro-review-2026-12-04-experiment-5a-proposal-b.md`. In summary:
- Proposal A (always recheck) is not adopted.
- R63-F2 is closed.
- Proposal B is implemented as **one deterministic correspondence-work budget for each admission or redelivery decision**.

The process is the one in [PR-2-takeover-2026-12-04.md](PR-2-takeover-2026-12-04.md): Claude develops, the owner forwards to
Pro, and the controller is untouched. Section 9 of that note records the ruling. Sections 5 and 8 there are corrected: the
five connected 5A rows strike lawfully with clear sight at the attack event.

## 2. What changed

| File | Change |
| --- | --- |
| `Domain/MountedCorrespondenceWork.cs` (new) | The per-decision allowance. It is opened by a decision (`Enter`), joined by everything that decision evaluates, and charged one unit per step. Exhaustion throws `MountedCorrespondenceExhausted`, whose `Reason` is `correspondence-work-exhausted(decision=…;used=…;allowance=…)`. Work outside any decision is refused (`InvalidOperationException`). The production allowance is 8,000,000 units (section 4). The diagnostics are `LastDecision`, `LastUsed`, `LastExhausted` and `PeakUsed`. `AllowanceOverride` is an offline-evidence seam that production never sets. |
| `Integration/PairedAttackClickProbe.cs` | Every loop over vertices, witnesses, anchors or candidate pairs, and every represented-value bisection step, in the correspondence region (`ProjectStop` through `SameSourcePrefix`) is charged. That covers 41 loop conditions, two `while (true)` bodies, five `foreach` bodies and five `Exists` lambdas. No loop's semantics change: `CorrespondenceStep()` returns true or throws. Only `Evaluate`, `Requalify` and `EvaluateRemainingRoute` reach this region, through six call sites. |
| `Integration/MountedCombatController.cs` | The three production decisions own the allowance; see the table after this one. `CorrespondenceExhaustionCount` and `LastCorrespondenceExhaustion` record each exhaustion. |
| `tests/MountedAlpha2LifecycleTests.cs` | Component test `CorrespondenceAllowancePerDecision`. It checks that work outside a decision is refused, that a joined candidate shares the decision's allowance, that the owner closes and records, that exhaustion is sticky with its exact reason, and that the next decision starts fresh. |
| `tests/Chunk7Diagnostics/AttackPathHarnessTemplate.cs`, `scripts/Test-MountedAlpha2AttackPathHarness.ps1` | Four new connected-harness rows (section 3). The planner's direct `CheckRoute` call opens its own decision and records its work. The fixture's read watchdog only counts on the X=128 rows. `HarnessController` receives the same spliced exhaustion record. |
| `docs/missions/mmr-split/PR-2-takeover-2026-12-04.md` | Corrected per Pro (sections 5, 6, 8), and section 9 added. |

How each production decision uses the allowance:

| Decision (owner) | Shared across | On exhaustion |
| --- | --- | --- |
| `click-admission` (`AdmitTurnBasedAttackClick`) | the click probe | Native's decision is kept, under the exhaustion reason. Nothing is installed, spent or retargeted. |
| `carrier-revalidation` / `redelivery` (`RevalidateAdmittedClickRoute`) | every `Requalify` retry and choice in the loop, and the established-choice projection | No route is returned. The carrier is not issued, and the command ends through the existing expired-approach path. |
| `first-tick` (`DecideFirstTickProposal` around `EvaluateFirstTickDecision`) | the remaining-route check, its retained sight samples, `QueueAlternative` previews, observed and restart evaluations | The request is refused through the ordinary refusal and sweep. Nothing is queued. |

- **Ambiguity is unchanged.** A search that cannot decide returns its ordinary result (0, false or null), so an
  independently qualified candidate or alternative may still proceed while allowance remains.
- **Exhaustion ends the whole decision.** It goes to the owner's catch, which accepts only exhaustion and only when it owns the
  decision.
- **No refund exists anywhere.** Movement already authorized keeps its native cost.

## 3. Evidence (offline; `nativeProof=false`)

### Connected attack-path harness: 1,005 pass, 0 fail (`r65-dev4`)

`r65-dev4` ran on this source before one change: the allowance comment in `MountedCorrespondenceWork.cs`, comment only. The gate in
section 6 repeats the harness on the exact commit.

The 1,001 earlier rows all pass, plus four new rows:

| Row | Result |
| --- | --- |
| R65 redelivery exhaustion | Uses the open R63-F2 raised-plateau case, with a forced allowance of 1 from its `ActionStage`, after tick 1 queued the alternative. The redelivery's queued-stop search ends with `correspondence-work-exhausted(decision=redelivery;used=2;allowance=1)`, the only exhaustion of the run. Results: one delivery and no replacement carrier; no strike, Move debit 0, target rules 0, Standard 0; generation unchanged; Hold and prior target kept; first-tick commits 0. |
| R65 first-tick exhaustion | Uses R41-F1 "incoming clear", with a forced allowance of 1 at its first-tick decision. That decision's alternative preview checks the retained failed sample, and the search ends with `correspondence-work-exhausted(decision=first-tick;used=2;allowance=1)`, the decision's recorded reason. Results: one delivery; order finished; debit 0; no raw movement; rules 0, Standard 0; generation, prior target and Hold kept; commits 0. |
| R65 64-edge parallel at X=128, covered | Correspondence work **1,194,052** of 8,000,000. Same verdicts as X=0: the larger route checks the covered eye once and refuses, and the independent smaller route keeps its own proof with no inherited check. 157,126 fixture source reads. |
| R65 64-edge parallel at X=128, clear | Work **0** (no retained failure). Both routes prove. |

The X=0 pair (existing R63-F1 rows) gives work **4,934** covered and **0** clear, with unchanged verdicts.

Rows Pro asked to preserve (`r65-dev4`):

| Row | Debit | Target rules | Standard |
| --- | --- | --- | --- |
| R41-F1 retained incoming sample, incoming clear | 0.116666667 | 1 | 1 |
| R42-F3 preview sample, preview clear | 0.116666667 | 1 | 1 |
| R44-F1 crossing final legs | 0.116666667 | 1 | 1 |
| R47-F2 shallow translated crossing | 0.116666667 | 1 | 1 |
| R47-F2 rounding tie crossing | 0.116666667 | 1 | 1 |
| R63-F2 raised plateau, open: exact queued `1.125/0.0625/0`, fresh arc 0.125 m | 0.0133333337 | 1 | 1 |
| R63-F2 raised plateau, closed | 0 | 0 | 0 |

Every covered refusal control passes with its existing assertions, unchanged.

### Measured work per decision (allowance lifted to 2,000,000,000; measurement run, not a candidate)

- **Strike paths.** Every decision that ended in a strike used at most **122,664** units (R34/R35 "ordinary provisional
  flank", one Standard).
- **Costliest decisions.** Every decision above about 380,000 units belongs to a blind or covered **refusal** control. The
  costliest are R29-F2 diagonal blind (6,517,332), R29-F1 sideways blind (4,085,440), R11-F3 displaced incoming chord
  (4,069,910) and R28-F3 diagonal blind ring (2,672,544).
- **Before this round, those costs were unbounded single-tick work.**

### Allowance choice

8,000,000 is about 1.2 times the costliest measured legitimate decision. Every existing verdict and assertion is preserved,
and the worst case is finite and deterministic.

A smaller allowance is a one-constant change. At 250,000 (about twice the largest strike path), the run gave 990 / 15:
- every strike, the five clear-sight strikes and R63-F2 still passed;
- 15 blind or covered refusal controls then refused earlier on exhaustion, still lawfully, but no longer through their asserted
  geometric reason.

That trade-off is Pro's or the owner's to make. Frame time is not measured, and it stays optional per the owner.

Run logs, all under `analysis-cache/mounted-alpha2-melee-pose-20261124/decomposition/pr2/`:

| Log | Allowance | Result | SHA-256 |
| --- | --- | --- | --- |
| `r65-dev4.log` | 8,000,000 | 1,005 / 0 | `b9696a72…` |
| `r65-measure.log` | lifted | 1,004 / 1; the failure is the X=128 row hitting the fixture's read watchdog | `f2a5a7e2…` |
| `r65-dev3.log` | 250,000 | 990 / 15 | `3acf6138…` |

`r65-dev1` was a harness compile error, fixed by the `HarnessController` splice. `r65-dev2` was the 100,000 trial. All runs
are metered in the budget.

### Gate

Fast plus focused on the exact final source commit: recorded in section 6 by the records-only successor commit.

## 4. Limits

- Offline only. No native run, and no frame-time measurement. N02 and N03 remain owner playtest observations.
- A unit is a counted step, not time. The allowance bounds the work; it is not a frame budget.
- `AllowanceOverride` exists only to force exhaustion offline. Production never sets it.
- Click admission currently performs no correspondence work (the click probe passes no established choice). Its scope exists
  so that any future correspondence work there is bounded too.
- No further floating-point variants were swept, per Pro's stopping point.

## 5. After acceptance

Archive PR-2 (reviewed source H, archive A). Compose PR-6 from the four frozen children (PR-1 `aa15e1f2`/`f7edd298`,
PR-3 `8bfe701d`/`54311f1d`, PR-4 `d615d1d5`/`78c9bae4`, PR-5 `1253836a`/`dc5ef19d`) and accepted PR-2. Then deliver the
MMR-01 to MMR-07 private-alpha ZIP.

## 6. Gate result

- **Reviewed source H:** `78d594b7893bea47a93338844d0114ae4b9d354b`, clean.
- **Command:** `scripts/Test-Tiers.ps1 -Tier Fast -Focused Test-MmrTbApproachFocused.ps1`, run in-process by
  `decomposition/pr2/Gate-Round65-Direct.ps1`. The wrapper checks that the commit is exact and clean, refuses while the
  shared lane is held, and puts the 5.1 module directory first; the takeover note, section 3, explains why.
- **Result: PASS in 8.2 minutes.**
  - build: PASS
  - components: 1546 / 0, including the new allowance test
  - Validate-Source: 153 / 0
  - focused `Test-MmrTbApproachFocused.ps1`: 32 of 32 children
  - connected attack-path harness: 1005 / 0
- **Log:** `decomposition/pr2/round65-direct-gate-78d594b7.log`, SHA-256
  `bfdd179ee188b9fdbf5062de322e45ff0d9a3421e2237b7d8d49cbfad2f8db40`.
- **Budget** `mounted-alpha2-melee-pose-20261124`: 1,249.71 of 1,845 minutes spent after the gate. The direct development
  runs and two compile checks are imported; the compile checks are entered as upper-bound estimates.

This commit is records only and changes no source.
