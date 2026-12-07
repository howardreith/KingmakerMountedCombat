# alpha.8 playtest repairs (2026-12-06, owner mission "Kingmaker Mounted Combat · alpha.8 playtest repairs")

Branch `codex/alpha8-playtest-repairs` from main `c023845d` (release `cf10af4d` plus records only; `v0.2.16-alpha.8^{commit}`
verified as `cf10af4d8890c56c8bff7ca8b147d72800049309`). No merge, release, tag, package or installation. The owner's raw log and
screenshot stay out of the repository; L numbers refer to the original `output_log.txt` as the mission defines them.

**Native: NOT RUN.** No combat fixture exists on this machine (CURRENT.md: "Combat scenarios still need an owner-supplied
disposable save"), and a Kingmaker process was running at the start of the session, so no guarded staging, launch or live check
was attempted. Every row below is code-only. Native facts were read from the installed 2.1.7b `Assembly-CSharp.dll` IL with a
local reflection reader (method bodies with resolved tokens; nothing decompiled or copied into the repository); the facts each
change relies on are pinned by the contract checks named in each row.

| # | Player report | Change (commit) | Cause established | Checks | Open |
| --- | --- | --- | --- | --- | --- |
| 1 | Horse bite has no visible motion | `a42f8276` Horse Bite clip | Native special-attack `OnStart` selects `m_Attacks[SpecialAttackCount % n]`; off the blended path it calls `StartClip`, which passes the action's own `AvatarMasks`/`UseEmptyAvatarMask` to `AddAnimationClip`; that adds nothing, silently, when non-null masks + empty mask = 0. `OnUpdate` then acts a clipless handle at 0.1 s. All ten Bites: started, acted, no clip, zero windup playback; `BiteAttack` kept its four Unity events on every strike (native moves them into `AnimationClipEventsCache` at a clip's first play), so it never played; `Execute` and `UpdateActions` always make the handle current first. The remaining native exit is the mask gate. | Component test (gate and 12 controls); Bite contract +5 installed checks (empty-mask overload bytes, mask gate, `StartClip` inputs, `OnStart`/`OnUpdate`, product call sites); harness stub | The installed action's mask facts are inferred, not read (no asset reader here). The strike line now carries `biteClip=<outcome>(mode, additive, masks n/total, current, blended, entry layout)`, which settles it on the next playtest either way. Visual acceptance (recognisable bite; bite → right → left hoof; interrupt) open. |
| 2 | AI switching during mounted combat | `4329572e` Party AI toggle | Native `AiSwitchButton.OnClick/InState` and the quick bar's `InitAIToggle` closures show On only when every selected unit is on, and set every selected unit to the opposite. KMC's lease holds the mounted horse's AI off. Where native lets the horse be selected (paired TB partner, alone or with the rider), the button read the lease (always Off) and a click wrote the horse (fighting the lease) instead of the rider. | Policy test (horse alone, mixed with rider and companion, partly off); assembly contracts +5 tokens | The owner's original press, selection and displayed state were not logged. Real-time selection already projects the horse onto the rider, so ordinary real-time toggling of the rider was native; L15698's `ai off` cancellation is what an ordinary rider-off press produces. A short recording with the button and selection in view, plus the new `Party AI toggle read the mounted horse as its rider` line, would separate the remaining cases. |
| 3a | Pair waits side-on after arrival | `a5d92201` Arrival facing | A real-time strike queued before readiness stops its carrier at the first legal position and waited in the route's last heading; `ForceLookAt`/`TurnToTarget` ran only at native start. | Policy and heading-error tests; harness: in reach while cooling (LookAt every waiting tick, no carrier, one start), out of reach (no turning during travel) | Heading measurements: the new `Mounted pair strike facing` line (arrival and pre-windup heading error, wait seconds). Diagonal/corner approach with a long cooldown not observed. |
| 3b | Horse's post-move attack timing | none | Real time: the rider's first attack is queued early (alpha.8 design) and `DecideNext` waits while a pair command is active, so a ready horse already in reach waits behind the rider's unstarted wrapper for up to the rider's remaining Standard cooldown (L15599: rider 4.45 s, horse 0). A stock unmounted horse would attack at once. Repairing it means letting an unstarted rider wrapper yield to a ready horse, or two pair wrappers at once, inside the one-carrier model; that needs the matched native timing measurement first, so it is reported, not changed. Turn-based L16148-L16150 and L16157-L16159: zero drive ticks, Move counters unchanged; not an erroneous full move. | n/a | Matched stock/mounted timing (order, reach, stop, legal and actual start, first hit) for the three readiness cases. |
| 4a | TB handoff and attack cursor | `345512a1` Partner attack cursor | Native `SetUnitTBMCursor` shows the attack cursor only when `CurrentTurn.ActionsStates.IsAttack()`, the rider's context. With the rider spent and the horse ready, addressable and in reach, the hover showed the plain pointer although a click routes the horse's follow-through. The screenshot's instant (Move and Standard both used) is native's unavailable pointer and stays so. | Policy test (both spent stays native; rider able, out of reach, live work, other selection, ranged, real time stay native); assembly contracts +2 tokens | Duplicate turn not reproduced: each of the four activations logs one preparation and one end; no live run. |
| 4b | Repeated "no Standard action left" banner and log copies | `68d510c8` TB exhaustion notice | `FinishTurnBasedIntent` raised the warning (banner and combat-log copy share one `HandleWarning(…, true)`) for every exhausted click. | Policy test; harness: three repeated clicks (with and without a partner suffix) give 0 warnings, 0 submissions, 0 attack rules; held refusal, distinct refusal and ranged controls still answer once | In-game banner/log count. |
| 5 | Full attacks across kills | `5222162c` Paired mount full attack; `ac177b49` Order handoff; `5dc3dfb5` handoff review fix | Q1: every TB horse strike was `index=1/1`. Native `InitAttacks` reads the addressed actor's context `EnabledFullAttack` (`m_AttackMode == FullAttack` for a controllable unit); only native's own smart-cursor update writes it and it runs on the input context alone, so the horse's private context stayed `SingleAttack` while the rider was selected. It now takes native's own default (five-foot FullAttack when it has a full round and `EstimateFullAttacks > 1`) unless it is the input context or was changed manually. Q2: in-routine continuation unchanged. Q3: the order was retired when its target fell (drive and the killing command's `TargetInvalid` terminal); a struck explicit melee order now carries to the nearest remembered enemy an eligible actor can strike without moving (once in real time; within the activation in turn-based); automatic, ranged, charge, superseded and untouched orders retire as before. | Policy/intent tests; orders contract +5 installed checks; harness: terminal keep/retire | Three-enemy decisive playtest in both modes, iterative rider, different reaches; all listed controls. |

## Commands and results

Worktree `C:\Dev\KingmakerMountedCombatLab\worktrees\alpha8-repairs` (build prerequisites `LocalGamePaths.props` and
`obj\loader-references` copied from the alpha7 worktree). Per change: `scripts\Build-Local.ps1 -SkipSourceValidation`, the
component runner, and the touched suites:

- components: 1596 → 1601 PASS, 0 FAIL (five new tests);
- `Test-MountedAlpha2AttackPathHarness.ps1`: 1040/0 harness checks, wrapper 1060/0 at the last run (new alpha.8 cases included);
- `Test-MountedAlpha2BiteContract.ps1` 59/0; `Test-MmrHorseBiteNativeContract.ps1` 3/0;
- `Test-MmrAttackOrdersNativeContract.ps1` 9/0; `Test-MountedAlpha2LifecycleContract.ps1` 116/0;
- `Test-AssemblyContracts.ps1 -Target Kingmaker` 844/0; `Test-PairedActivationContracts.ps1` PASS.

Gate (budget `mounted-alpha2-melee-pose-20261124`, wrapper and log under the lab's
`analysis-cache/mounted-alpha2-melee-pose-20261124/decomposition/alpha8-repairs/`): `Test-Tiers.ps1 -Tier Fast -Focused
Test-MmrHorseBiteFocused.ps1,Test-MmrAttackOrdersFocused.ps1,Test-MmrTbApproachFocused.ps1,Test-PairedActivationContracts.ps1` on the
exact clean head `345512a1`, shared lane checked first: **TIER FAST PASS=7 FAIL=0 in 13.9 min** (build; components 1601/0;
Validate-Source 154/0; Horse Bite 14/14 children; attack orders 14/14 children with the attack-path harness 1059/0; TB approach
31/31 children; paired-activation contracts PASS). Log `alpha8-repairs-fast-gate-345512a1.log`, SHA-256
`c135e1ae7f2eb8a518079264e70ea4c968be1a05c9d5e2fa5888b0f6bb1858df`. Budget 1402.91 → 1416.81 of 1845 min.

After the gate, self-review found that a carry made at the drive was retired by the killing strike's own TargetInvalid terminal;
`5dc3dfb5` fixes it (generation-bound `MountedOrderHandoffLedger`). That correction was checked with its reproduction and neighbours
only (components 1601/0, lifecycle contract 116/0, attack-path harness 1060/0); the gate PASS above belongs to `345512a1`, not to
`5dc3dfb5`.

## Not done (deferred, by policy or prerequisite)

- Every in-game acceptance row of the mission (needs an owner-supplied disposable combat save and a free lane).
- Candidate tier, package, purity and release work: not selected; no publication.
- Section 3b scheduling change (see row 3b).

## Review round 1 (PR #75 at `8b75f930`, changes requested)

| Finding | Commit | Correction | Reproduction and checks |
| --- | --- | --- | --- |
| F1 A ready horse could chase an enemy only the rider reaches; two spent actors kept the order | `faa65a65`, `88b1e2c0` | The replacement is bound to an actor with a legal attack now (real time: its own ready Standard; turn-based: its own stock admission) that reaches it without moving; the plan dispatches only the bound actor until it attacks, re-checks reach before each dispatch, never approaches, and the drive retires a carried order nobody permitted can reach. | Harness through the production drive, spliced selection, dispatch and terminal: B only in the cooling rider's reach (no handoff, no chase, retired), B in the horse's reach (bound, struck without moving), both spent (retired). On `8b75f930`: the horse moved 1.25 m to B; the both-spent order survived and later dispatched the rider. |
| F2 An iterative rider used up the horse's handoff | `faa65a65` | The handoff is taken by the bound actor's own delivered strike; real time keeps carrying until then. | A then B fall while the rider's routine is live: carried to B, then C, the horse strikes C (fails on `8b75f930`: no carry to C). The harness stubs native in-routine retargeting, so B falls during the rider's live delivered command. |
| F3 A horse interrupted in windup lost the order carried to B | `faa65a65` | The terminal keeps the order for Retire or RetireUnexecuted when it was carried past the ending command's target, or carries it now (still requiring the order's earlier strike). | Windup on A interrupted when A falls: kept on B, the horse strikes B (fails on `8b75f930`: order cleared). Untouched control retires. |
| F4 The Bite clip start could play a handle the adapter rejected | `ced2d61b` | The planned handle must be the exact handle the adapter recorded, playing the exact recorded Bite action; re-checked at the start. | Bite contract on genuine Kingmaker handles and actions: a started Hoof special on the genuine Bite strike, another Bite action and a Hoof record start no clip and are refused at the adapter gate; the adapter's own handle passes it. |
| F5 Hover disagreed with the click (unconscious targets; stale 15-frame cache) | `f5f09259` | Fresh-click target-life rule and fresh-click admission for both actors; a cached answer is reused only while turn, addressability, both actors' Standard and cooldowns, live pair work, target life and positions are unchanged, within 15 frames. | Harness with the spliced hover decision (fails on `8b75f930` at the unconscious target); cache policy test per input. |

`88b1e2c0` moves the carried order's reach checks into their own helper after the lifecycle contract (R3-F1, one direct
`PlannedStrikeAdmissibleNow` call in the plan) failed on `f5f09259`; behaviour unchanged.

Checks on `88b1e2c0` (run directly; the gate wrapper refused because a Kingmaker process was running, so this is not a Test-Tiers
gate): build; components 1601/0; Validate-Source 154/0 (on `f5f09259`); Horse Bite focused 14/14 children; attack orders focused
14/14 children (attack-path harness 1064/0); TB approach focused 31/31 children; paired-activation contracts PASS; Kingmaker assembly
contracts 844/0; Bite contract 61/0; lifecycle 116/0; orders contract 9/0 (12.49 min for the three suites; log
`pr75-review-focused-direct.log`, SHA-256 `b8f2824c854550653b82cd6fa35bb75b189d9854b47ba130ca89473ab083873a`). Reproductions on
`8b75f930`: `pr75-review-repro-8b75f930-harness.log` (`0eea26fd…`) and `pr75-review-repro-8b75f930-cursor.log`, both under the lab's
`analysis-cache/mounted-alpha2-melee-pose-20261124/decomposition/alpha8-repairs/`. Native: still NOT RUN.

Still open from the review: post-move horse timing (3b) and the apparent extra turn. The facing line measures the striking actor's
wait only, not when the other actor first had a legal strike.

## Review round 2 (PR #75 at `10a8c1c6`, changes requested)

| Finding | Commit | Correction | Reproduction |
| --- | --- | --- | --- |
| A surviving replacement became a standing order | `9eb674f3` | Once the bound partner's attack is credited and that command ends normally (all its native swings played), the terminal settlement retires the carried order. | Durable B: both horse swings land on B, then after both cooldowns recover neither actor dispatches. On `10a8c1c6` the order stayed and the rider was dispatched again. |
| A strike on A counted as the same actor's strike on B | `9eb674f3` | Commands record each delivered strike's target; the ledger credits only a bound-actor strike on the replacement delivered after the carry (a live command counts from its delivery count at the carry). | A rider-bound order on B whose earlier strike on A is not credited: when an ally kills B it carries to C. On `10a8c1c6` it ended. |
| The cursor kept an attack cursor under CanNotAttack | `9eb674f3` | Both actors' fresh-click admission is decided on every hover; only the reach probe is cached. | On `10a8c1c6` the cursor stayed. |
| The carried order probed every update during a swing | `9eb674f3` | Reach probes (and the out-of-reach retirement) run only when no pair command is live. | 0 probes during the swing (3 on `10a8c1c6`). |
| The Bite diagnostic could log a playing hoof as native Bite playback | `accfc19a` | Adapter identity is checked before NativePlayback is recorded. | Bite contract on genuine objects. |

Checks on `9eb674f3`, run directly (Kingmaker running and the Gunslinger compatibility lock present, so not a Test-Tiers gate):
Validate-Source 154/0; components 1601/0; Horse Bite focused 14/14; attack orders focused 14/14 (attack-path harness 1066/0);
TB approach focused 31/31; paired-activation contracts PASS; Kingmaker assembly contracts 844/0; Bite contract 62/0; lifecycle
116/0; orders contract 9/0 (17.34 min). Logs `pr75-review2-direct-9eb674f3.log` (`01c9ad55…`) and
`pr75-review2-repro-10a8c1c6-harness.log` (`19ba5628…`) under the same lab folder. Native: still NOT RUN. Post-move timing and
the apparent extra turn remain open.

## Review round 3 (PR #75 at `3b6f9458`, one change requested)

The rider kills A during a long full attack, its Standard has recovered and only it reaches B, so B is bound to the rider; its own
remaining swing kills B. The credited swing was treated as the pair's handoff, so the order ended before the ready horse (which had
struck nothing on the order) could attack C. `00a486eb`: the ledger records which actors struck on the order; a carried order exists
for an attack an actor still owes. Real time keeps carrying while one is owed, bindings prefer the actor that owes, an actor that
already struck is bound at most until its own credited strike, after a credit only owing actors may dispatch, and the order completes
once neither owes.

Reproduction: the harness now splices the production in-routine continuation and native sequence target hook
(`TryContinueRoutineOnNextTarget`, `ValidateNativeSequenceTarget`); the rider's own last swing is continued onto B and kills it; the
order carries to C for the horse, which completes one routine on C (2/2 swings) without moving; the order completes and, after both
cooldowns recover, neither actor dispatches (AI off). On `3b6f9458` the order ends and the horse makes no attack on C
(`pr75-review3-repro-3b6f9458-harness.log`, `122258f4…`).

Checks on `00a486eb`, run directly (a Kingmaker process was running, so not a Test-Tiers gate): Validate-Source 154/0; components
1601/0; Horse Bite focused 14/14; attack orders focused 14/14 (attack-path harness 1067/0); TB approach focused 31/31;
paired-activation contracts PASS; Kingmaker assembly contracts 844/0; Bite contract 62/0; lifecycle 116/0; orders contract 9/0
(15.6 min; `pr75-review3-direct-00a486eb.log`, `6025ad63…`). Native: still NOT RUN. Post-move timing and the apparent extra turn
remain open.

## Review round 4 (PR #75 at `d8453dcd`, changes requested)

Two real-time cases where round 3's owed-attack rule gave the wrong result. (1) A durable A: one click, the rider and then the
horse strike A, which survives; on a later cycle the rider kills A while the horse's Standard is ready again and B is within the
horse's reach. The ledger remembered the horse's earlier strike on A, so nobody "owed" and the order ended before the horse could
attack B (a regression from `3b6f9458`). (2) The rider's last swing kills A after its Standard has recovered and only the rider reaches
B: the "bound once more" rule assigned B to the rider and started a fresh full attack although its routine was finished.

`4fed036d`: what a fall hands on is decided from the facts when the target falls. The killing command is the order's last delivered
strike. Its partner owes an attack when it has a legal attack now (real time: its own Standard ready; turn-based: its own stock
admission) and has played no routine since the order was first carried (the killer at each carry, a bound partner once it took its
attack); strikes on earlier cycles of a durable target spend nothing. A replacement is bound to the owing partner that reaches it;
otherwise only to the killing command's live remaining swings (native in-routine continuation; no new command, and a continuation
binding permits no dispatch). A partner that owed its attack while the order followed the killer's continuation keeps it (round 3).
The order completes once its binding was taken and no partner still owes one.

Reproduction: two harness cases beside round 3's. Durable A: the horse plays 2/2 on A, the rider is dispatched again and its strike
kills A; the order carries to B for the horse, which completes one routine (2/2) without moving; then the order completes and, after
both cooldowns recover, neither actor dispatches. The rider's last swing: no carry, no dispatch on B by either actor, also after
recovery. On `00a486eb` the first ends the order with no horse attack on B and the second dispatches a new rider routine on B
(`pr75-review4-repro-00a486eb-harness.log`, `65a0b8a6…`). On `4fed036d` the harness passes 1054/0, all earlier F1-F3 and round 2-3
cases included (`pr75-review4-fix-harness.log`, `0e4ba5a7…`). The handoff policy and ledger component tests were rewritten for the
new rule.

Checks on `4fed036d`, run directly (the gate wrapper refused: a foreign Kingmaker process from another lab's game copy started
at 08:31 and was left alone; so not a Test-Tiers gate): Validate-Source 154/0; components 1601/0; Horse Bite focused 14/14; attack
orders focused 14/14 (attack-path harness 1054/0); TB approach focused 31/31; Bite contract 62/0; lifecycle 116/0; orders contract
9/0 (17.5 min; `pr75-review4-direct-4fed036d.log`, `3e6c3b45…`); Kingmaker assembly contracts 844/0 and paired-activation
contracts PASS, rerun separately after the first direct script invoked them wrongly (an array splat for `-Target`; pwsh instead of
Windows PowerShell 5.1) (`pr75-review4-direct-4fed036d-contracts.log`, `f4879807…`). Native: still NOT RUN. Post-move timing and the
apparent extra turn remain open.

## Review round 5 (PR #75 at `9be65d26`, one change requested)

One real-time handoff depended on callback order. The horse is cooling when A falls, so the order follows the rider's continuation onto
B; before the rider's last swing kills B the horse becomes ready and C enters its reach, and B is dead before the rider's command ends.
When the controller update handled B's death first, the horse got its routine on C (2/2); when the rider's command-completion callback
ran first, its `Keep && Complete` branch cleared the order using the horse's readiness at A's death (0/2). `9a20513d`: that branch first
calls `TryCarryOrderPastFallenTarget(…, command)` (the reviewer's change) and returns if it carries, so the decision uses the facts at
B's death; a surviving B still completes the order.

Reproduction: four harness cases (controller update first / completion callback first; B dies / B survives). On `4fed036d` only
"B dies, completion first" fails (horse attacks on C 0/2) (`pr75-review5-repro-4fed036d-harness.log`, `c6b1629e…`); on `9a20513d`
all four pass: the horse completes 2/2 on C without moving in both orders, the order then completes and nothing dispatches after
cooldown recovery, and with B surviving the order stops in both orders (`pr75-review5-fix-harness.log`, `2484d260…`).

Harness count correction (reviewer's reconciliation): the C# harness's own totals are 1052 on `00a486eb`, 1054 on `4fed036d` (the
two round-4 cases) and 1058 on `9a20513d` (these four). The "1067/0" given for round 3 above was the wrapper's output-line count, not
the harness's check count.

Gate: the formal Fast focused gate (`Gate-Alpha8Repairs-Fast.ps1 -Expected 9a20513d…`: build, components, Fast built-ins, Horse
Bite, attack orders and TB approach focused suites, paired-activation contracts) PASS=7 FAIL=0 in 20.2 min on `9a20513d`, no Kingmaker
process or lock present (`alpha8-repairs-fast-gate-9a20513d.log`, `ec043b38…`); attack-path harness 1058/0 inside it. Offline
verification only. Native: still NOT RUN. Post-move timing and the apparent extra turn remain open.
