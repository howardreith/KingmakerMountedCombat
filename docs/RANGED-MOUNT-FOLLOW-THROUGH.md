# Ranged rider: nearby mount follow-through

Owner request, 2026-12-09: when a mounted ranged attacker attacks a target that is
within the Horse's melee reach, the Horse should attack the target as well.

## Cause and scope

Baseline: main `dcee5748` (after release 0.2.17). Real-time stock dispatch already
allows a ready mount to attack a ranged rider's target from melee reach. Paired
turn-based dispatch deliberately excluded ranged orders: `MountJoinsIntent` and
the dispatch planner's planned-strike probe required a melee order. The historical
PR-1 review R1-F4 recorded that exclusion. This owner request changes that product
decision; the historical review remains an accurate record of its original scope.

The new behavior applies to an ordinary explicit rider weapon-attack order during
paired activation. Once the rider's routine ends, the mount can take its own
eligible attack against the same target from its present position. A rider whose
own action is unavailable does not make an otherwise eligible mount unavailable.

## Implementation

- The dispatch policy accepts melee and ranged rider orders. It still requires
  the mount's own action admission, an addressable paired activation, the native
  primary range check and the planned natural strike's range/sight admission.
- The mount's follow-through has no approach authority. If the target is outside
  reach, or leaves reach before native start, no mount chase is authorized.
- The partner attack cursor uses the same actor eligibility for either rider
  weapon kind.
- An evidenced rider-only capability failure before any attack delivery can leave
  the order for the mount's independent recheck. The ended rider attempt cannot
  be redispatched after its capability recovers. Existing refusal settlement and
  cancellation rules continue to apply.
- The accepted order keeps its original melee/ranged identity. Ranged orders do
  not acquire the melee order's fallen-target handoff. Automatic turn-based orders,
  separate turns, superseded orders and ended/ineligible mounts retain their
  existing exclusions.

The native engine still owns each actor's Standard, movement, attacks, initiative
and reactions. This change adds no resource grants, cooldown edits, preparation
calls, native hooks, dependencies, save-schema changes or release/version changes.

## Focused validation

The existing attack-path harness and the mounted stock-policy, alpha.2 lifecycle
and attack-execution component groups were compiled and executed with identical
tooling on baseline `dcee5748` and the changed source. Added cases exercise the
actual extracted ranged-click/dispatch/command path in both initiative
arrangements, stationary in-range and out-of-range targets, different routine
lengths, repeated input, an unavailable rider, an evidenced zero-delivery rider
failure, and a target leaving melee reach after dispatch.

| Check | Baseline | Changed source |
| --- | --- | --- |
| Three selected component groups | 90 passed, 0 failed | 92 passed, 0 failed |
| Complete existing attack-path harness | 1,061 passed, 3 failed | 1,083 passed, 3 failed |
| New ranged follow-through cases | 12 passed, 10 failed | 22 passed, 0 failed |

Counts use the harness's final `TOTAL`, not nested PASS output. The three complete
harness failures have byte-identical failure lines on both revisions:
`R34/R35 non-final ordinary beyond grant`, `arrival stripe`, and `all covered`.
They concern the existing movement route calculations. They remain failures;
the complete harness is not reported as PASS. No additional failures appeared.

The baseline reproduction inserts only the new `RangedPairFollowThrough` method
and its entrypoint into the unchanged baseline template; its assertions are
identical to the changed-source cases. Direct observation of the compiled
harnesses also recorded zero Horse dispatches/attacks on the baseline and exactly
one Horse routine (two fixture attacks, one Horse Standard) on the change, with
zero movement, for both initiative arrangements and ready/spent riders.

The Linux adapter keeps the repository's extraction functions, complete source
member map, source hashing and template replacement unchanged. It substitutes
only the installed-game layout lookup and Windows compiler/runner. Commands:

```text
python /workspace/scratch/482f7804c996/validation-ranged-follow-through/run_portable.py --repo /workspace/scratch/482f7804c996/validation-ranged-follow-through/baseline --out /workspace/scratch/482f7804c996/validation-ranged-follow-through/baseline-run
python /workspace/scratch/482f7804c996/validation-ranged-follow-through/run_portable.py --repo /workspace/scratch/482f7804c996/KingmakerMountedCombat --out /workspace/scratch/482f7804c996/validation-ranged-follow-through/current-run
```

Baseline/changed attack-harness compile: 4.63/4.76 s; execution: 190.69/191.28 s.
Baseline/changed selected-component compile: 2.53/2.56 s; execution: 0.23/0.11 s.
New-case baseline reproduction: compile 5.21 s, execution 0.10 s. Logs and
source-hash receipts are under the named output directories and
`baseline-new-regression-run`; actor counts are in `observed-counts` beside them.
The changed tests and production members compile as C# 7.3. An independent code
review found no blocking correctness/regression issues. `git diff --check` passes.
The [validation summary](evidence/ranged-mount-follow-through/offline-validation.json)
retains the results, tested source identities and offline artifact hashes.

These are offline source/facade tests. The Linux adapter uses C# 7.3 on .NET 10 and
the SDK's Newtonsoft.Json, not the installed game's assemblies. It does not claim
the Windows Fast/Candidate gate, a production game-reference build, or native
gameplay evidence. No game, installation, save or loader was changed.

## Remaining native checks

Build against the selected Kingmaker/UMM contracts, then use the existing guarded
disposable fixture to check an ordinary mounted bow attack with a surviving
adjacent enemy in both initiative arrangements. Observe both actors' native
attack rules and their separate action costs, one activation, and no movement.
Check a distant bow target, a spent or disabled Horse, a target leaving reach,
Stop/retarget, and the real-time/unmounted controls.

The dropped-click override remains the existing melee approach feature. The
offline click cases explicitly supply native click acceptance. A fresh click made
with an already-spent ranged rider therefore needs native input verification;
the source tests prove routing after the native click is delivered. The ordinary
follow-through after an accepted ranged attack needs no second click.

Development branch: `codex/ranged-rider-mount-follow-through`. Review checkpoint
only; no merge, package, release or installation is part of this change.
