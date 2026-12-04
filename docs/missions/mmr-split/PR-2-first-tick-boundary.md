# PR-2 first-tick replacement boundary (R1-F6)

Owner instructions 2026-11-27d and 2026-11-27e (sections 3 and 4); review rounds 7 to 12 (owner instruction 2026-11-27f for rounds 10 to 12). Sections 2-5 describe the round-7 path; sections 6 to 10 record the
round-8 to round-12 changes, which supersede any earlier passage they contradict (marked *superseded* below). This note records how the restricted single-action approach is decided
and how a click reaches that decision, checked against the installed assemblies. Round 7 replaces round 6's bare mount carrier with a
**provisional order on the rider** (R1-F6, R5-F3, R6-F1..R6-F7). The round-5 TwoActions workaround stays removed; the player's single-action
selection is never rewritten. R5-F1 and R5-F2 are unchanged. Round 8 keeps the verified round-7 path (R1-F6, R6-F3..R6-F6) and corrects
R5-F3, R6-F1, R6-F2, R6-F7 and R7-F1..R7-F5 (section 6). Line numbers below are at the round-8 commit.

## 1. Installed contracts

Kingmaker 2.1.7b `Assembly-CSharp.dll` at the install path in `environment-intake.json`, read by reflection in
`scripts/Test-MmrTbApproachNativeContract.ps1` ("PR-2 R1-F6 (round 6)" and "(round 7)").

1. Per frame, `GameMode.Tick` ticks controllers in registration order: `TimeController` (sets `DeltaTime`) < `DefaultPointerController`
   (the click: `TurnController.IgnoreClick`, then the handler) < `UnitMoveController` (each moving agent's `TickMovement` ->
   `CanMoveInTurnBased`, where the product's `MountMovementPrefix` runs) < `UnitActionController` (commands start in `TickCommand`).
   A carrier issued by a click therefore moves first in a later frame, and that frame's tick length is known only at that tick.
2. Under the single-action limit a restricted mount with no Move spent gets exactly one tick: `GetRemainingMovementTime` returns 0 once
   `MoveAction > 0`.
3. `TurnController.TurnStatus`: Preparing = 2, Acting = 3. `get_IsActing` (0x06000C24) is exactly `Status == Acting`.
4. `TurnController.Tick` (0x06000C34): a Preparing turn becomes Acting only when `IsActed()`, when its `m_Commands` is not `Empty`, or when its
   unit is not `IsAbleToAct`. The constructor sets `m_Commands = unit.Commands`, so for the rider's turn it is the **rider's** container. A bare
   mount `UnitMoveTo` (round 6) never moves a fresh Preparing turn, and `CanDelegateMountMovement` needs Acting: that was R1-F6's core.

## 2. Production path from click to strike (file:line at this commit)

1. **Click routing.** `MountedCombatController.TryRouteMountedStockAttack` (MountedCombatController.cs:2039) takes the click's proof. A proof
   admitted in `single-move-first-tick` mode (`proof.FirstTick`) that does not continue the retained order's own target goes to
   `BeginProvisionalOrder` (:2138 -> :1534). Nothing of the previous order, manual target or Hold is touched; native Run of the click's
   `UnitAttack` is refused as for every routed click.
2. **Provisional order.** `BeginProvisionalOrder` refuses before installing anything when any rider or mount work is live
   (`pair-work-live`, `rider-holds-live-work`, `mount-holds-live-work`) or the route is missing. It publishes the request, then calls
   `TryExecuteAction(..., provisional)` (:830; provisional branch :886): the real action evaluation (`CaptureContext` with the click's own
   target-life fact), an ordinary-mode `MountedPairAttackCommand` for target B with the proof's route, plan and revalidator, the click-time
   target-life fact (`AdmitTargetUnconsciousWhenOrdered`), no intent or generation wiring, no `OwnManualTarget`, and
   `MarkProvisionalOrder` (its `MarkManualTarget` is false, so native `UpdateCombatTarget` writes nothing). The wrapper is run in the
   rider's Standard slot. Any failure (a native Run that throws before installation included) refuses and sweeps the request: no gate,
   no active command.
3. **Post-Run target and Hold hooks.** `PatchMethods.ClickManualTargetAssignment` (MountedPatchController.cs:1038) asks
   `DefersClickTargetAssignment` (:1898): the click's own assignment of B to the rider is deferred for a pending provisional order of that
   exact click, and suppressed for one that click refused. `NativeRunHoldWrite` (MountedPatchController.cs:1085) asks `NativeRunKeepsHold`
   (:3266): the Run of the provisional command (rider) or of its carrier (mount) keeps the Hold and records that it did.
4. **Native eligibility and phase.** The rider's own command fills the turn's `m_Commands`, so the installed Tick moves a Preparing turn to
   Acting. The wrapper is `activeCommand`, so `NativeActorEligibleForCommand` (PairedActivationLifecycle.cs:747) admits its carrier through
   `OwnsExactPairedNativeCommand` (MountedCombatController.cs:214, `activeCommand.DelegatedMove`). Nothing globally admits off-turn mount
   commands, forces Acting or grants an action.
5. **Carrier and gate.** The wrapper starts (UnitActionController) and, needing an approach, calls its own `BeginDelegatedMove`
   (MountedPairAttackCommand.cs:1861). Its carrier follows a route revalidated from the **current** origin by `RevalidateAdmittedClickRoute`
   (:1914), which marks the approach `FirstTick` when the grant reason is `single-move-first-tick` (the grant is then only the route-search
   ceiling). Only after the carrier holds the mount's Move slot and its ownership proofs passed is `FirstTickCarrierIssued` invoked
   (MountedPairAttackCommand.cs:1970) -> `BindFirstTickCarrier` (:1586), which binds the request's gate to that exact carrier. Every later
   carrier of the same command (a replan) is bound to the same request: a pending one decides it, a refused one refuses it until the sweep.
6. **Movement hook.** `UnitMoveController` -> `MountMovementPrefix` (MountedPatchController.cs:2055) -> `TryOverrideMountTurnMovement`
   (:3376; the provisional order is the active attack, the turn is Acting) -> `UnifiedMountedTurnCoordinator.TickMountMovement`
   (UnifiedMountedTurnCoordinator.cs:631) -> `MountedMovementStateAdapter.TickDelegated` (MountedMovementStateAdapter.cs:223, gate at :230).
7. **First-tick decision.** The allowance is `min(deltaTime, Remaining) x speed`, before any debit. `DecideFirstTickProposal` (:1634, predicates in `EvaluateFirstTickDecision` :1695) rechecks
   from live state: the turn, mount addressability, that the provisional order is still the active command in the rider's Standard slot,
   that the carrier still holds the Move slot, no other mount work, target validity under the **click-time** target-life fact, and the
   rider's entitlement through the dispatcher's own `RiderMeleeClickAdmitted` (Standard, action eligibility, attack capability; the
   provisional command counts as the pair's own transaction). `PairedAttackClickProbe.EvaluateFirstTick` (PairedAttackClickProbe.cs:195)
   judges the tick from the mount's **current position** toward the carrier path's **next waypoint** (points within 1 mm are passed, as the
   mover passes them): travel = min(allowance, distance to that waypoint), so a tick never crosses a waypoint. In range: commit in place;
   the route end reached: the proven arrival disc; otherwise the interior stop under the travelled heading. *Superseded (rounds 8-9):* the
   carrier's path is no longer cut; the decision reads the agent's own path and cursor and the adapter shortens the tick to the granted
   travel (sections 6 and 7).
8. **Commit.** `CommitProvisionalOrder` -> `AcceptStockRequest(..., committing)` -> `CommitAcceptedProvisional`. *Superseded (round 9):* no
   `CancelCore` runs; the staged, snapshot-protected transfer of section 7 replaces it. Intent B
   starts with the click's facts (its target-life fact), the retained-order ledger records the provisional command and its exact carrier as
   B's own, the supersession check and own-move announcements are wired, the deferred manual-target write and Hold clears are applied once
   unless the player assigned a newer target (then the newer selection is kept), and `stockIntentCommand` is the provisional command.
   Success is read from the actual state (`HasStockAttackIntent`, a new generation that owns B, `stockIntentCommand == activeCommand ==` the
   command, ledger current), never from a routing return value. A failure before retirement leaves everything as it was and refuses; a
   failure after the effects is judged by that same state (the round-7 case shows it committed).
9. **Refusal.** The tick is zeroed before any debit. `SweepFirstTickProposal` (:1835), from `TryDriveStockAttackIntent` (:2834) in the same
   frame's controller update, ends the exact provisional command (`InterruptOwnedCommand`) and its exact carrier (only if it still holds the
   Move slot), clears the active slot, releases the gate and lets the previous order resume. A refused request is never revived; repeated
   sweeps change nothing and never touch newer work.
10. **Ownership, release and strike.** After a commit the order owns the exact carrier as its `delegatedMove`; its `TickApproach` stops and
    removes that carrier at the admitted position (or settles an already finished one) before `StartChildAttack` (MountedPairAttackCommand.cs:2133),
    in either processing order. A provisional order that reaches its strike without a decided tick (no carrier needed, or the target came into
    reach) is committed only in place (`ProvisionalStrikeGate` at :2153, after the three-plan check -> `AdmitProvisionalStrike` :1786), otherwise it ends unstarted.

## 3. Retirement, newer clicks and accepted orders

- Every newer accepted click retires a pending provisional order and its exact carrier first (`RetirePendingReplacement`, :2152), the
  same-target `Continue` branch included (R6-F5). A cancellation does the same (`CancelCore`, :1961). The proposal's own commit is the only
  acceptance that keeps it.
- A pending request is also settled when its command ends, is replaced in the active slot, its carrier is lost, its turn changes, or its
  target becomes invalid under the click's fact.
- **R6-F4.** An accepted route-bound order whose carrier is created (or replanned) after the mount became first-tick-only gets the same gate
  (`BindFirstTickCarrier`, ordinary kind): an affordable tick moves and is debited normally; an unaffordable one is zeroed and the order's
  wrapper is ended by the sweep (its terminal retires the intent unexecuted). A newer click's `Continue` keeps that gate with its carrier.

## 4. The retained-order fixture (R5-F3) - *superseded by section 7*

The round-6 fixture's `Status = Acting` with `IsActing = false` cannot exist (section 1, item 3); the harness's `IsActing` is now derived
from `Status`. An undispatched intent with an idle, attack-eligible rider is not reachable in the installed scheduler: `AcceptStockRequest`
dispatches synchronously on a Preparing or Acting turn, `DecideNext` waits only behind an active pair command (which occupies a slot), and
an intent kept after a terminal (`Keep`) requires a delivered strike, which spends the rider's Standard. A first-tick click needs empty rider
slots, so the reachable prior state is the player's own: the rider's selection A (an earlier click's native assignment through the actual
hook) and the horse's Hold. The round-7 cases use that state and read the actual `Generation`, `IntentTarget` and carrier identity. The
same-target `Continue` branch is also exercised defensively with an intent retained through production acceptance while the game mode
refuses dispatch (labelled as not player-reachable).

## 5. Evidence and limits

- Harness (`scripts/Test-MountedAlpha2AttackPathHarness.ps1`, offline; the engine boundary is simulated): the actual
  `OwnsExactPairedNativeCommand`, `NativeActorEligibleForCommand`, `TryOverrideMountTurnMovement`, `NativeRunKeepsHold`,
  `CommitAcceptedProvisional`, the click-assignment hook and the whole first-tick region are spliced. Each frame runs the installed order:
  the turn's Tick (Preparing branch as in 0x06000C34), the mount's carrier through native eligibility and the movement hook, each unit's
  commands (rider-first or horse-first), then the controller drive. No case calls the deciding tick or sets the turn status.
  `R7ProvisionalLifecycle` covers the owner's eight groups: 9 m/s, 0.12 m and 1.2 m at 1/60 s and 0.1 s from fresh Preparing and Acting
  turns, with and without the prior selection and held horse, both initiative arrangements; a newer selection kept at commit; shifted origins
  and a short waypoint (predicted travel equals the mover's own step); rider Standard or capability lost, a target falling during the wait,
  and a target already down at the click; an ordinary order becoming first-tick-only before its carrier; A -> pending B -> accepted A (both
  forms); rider-first and horse-first processing including both commit-in-place paths; installation and acceptance failures, repeated
  settlement and a later ground move; a replan after a refusal staying refused. The R1-F6 regression shows round 6's bare mount carrier never
  reaching its first tick (gate never asked, ineligible every frame, the Preparing turn never Acting). R5-F1, R5-F2, five-foot-step and
  spending regressions are unchanged and pass.
- Not shown natively (owner playtest N02/N03): the registration order of the turn
  controller relative to `UnitActionController` (the harness ticks the turn first); whether native `CanMoveInTurnBased`'s denial branch ends a
  zeroed carrier (the replan case covers both outcomes); and the turn being Acting after a refused provisional order (no action is spent, as
  for an unmounted rider whose issued attack is interrupted).

## 6. Round 8 corrections

- **R6-F2 (live steering).** In the restricted mode the decision reads the movement agent's own path and cursor (`MountedAgentSteering`:
  `UnitMovementAgent.Path`, `m_NextPointIndex` 0x04001193, `m_NextWaypoint` 0x04001196, the fields `NativeGroundMovementObservation` reads;
  the native contract asserts them). It refuses when the agent's path is not the carrier's (`agent-path-not-carrier`) or the cursor does not
  match its waypoint, and judges travel from the mount's position toward the waypoint at the agent's cursor. The command's `ForcedPath` is no
  longer rewritten: a commit grants only the travel to the predicted stop and `TickDelegated` (MountedMovementStateAdapter.cs:243) shortens
  the tick to it, so the executed stop and the debit are the predicted ones however the agent would round a waypoint.
- **R7-F1 (mode changes).** Every route-bound turn-based carrier is bound to a gate (provisional or ordinary), whatever mode its revalidation
  saw. At the first debit the decision reads the current mode with the production grant reader `PairedMountGrantedMetres`: the restricted tick
  as above; an ordinary grant must cover the carrier's remaining route (then the tick and later ticks move normally); anything else refuses a
  moving approach. A provisional order therefore always commits before its carrier's first debit.
- **R7-F2.** The live wrapper's three-plan comparison (`LivePlanDisagreement`) is required before any commit, and in `StartChildAttack` it now
  runs before the provisional commit gate.
- **R7-F4.** A strike admissible where the pair stands commits in place on the rider's own entitlement; any movement needs the mount's current
  authority from `PairedMountGrantedMetres` (addressable, not needing to stand, able to act and move, movement left).
- **R6-F1.** An actual later write of the rider's target, observed at the installed-command hook (`ObserveWorkAgainstProvisional`, :1873) or a
  later click's assignment, is kept at the commit, the same target included.
- **R7-F3.** Work native accepts on either participant while a provisional order is pending is classified with the existing ledger rule;
  competing work supersedes the request at once (its gate refuses), and the sweep ends only its own command and carrier. Coexisting work and the
  successor keep their normal treatment.
- **R6-F7.** The whole decision is contained (a throwing read refuses and the sweep settles the exact request). The commit stages every fallible
  read (action, weapons, combat state, display name, Hold facts) before retiring the previous generation, and applies both Holds last.
- **R7-F5.** A pending door settlement owns the pair: the provisional installation is declined (`door-settlement-pending`) instead of
  cancelling it; an accepted ordinary retarget still cancels it normally.
- **R5-F3 (round 8; superseded by section 7).** A previously accepted order with an idle, eligible rider IS reachable:
  `SettleOrderTerminal`'s `RiderEndedForHorse` branch keeps a generation after a zero-delivery rider terminal on the rider's own capability
  branch, for the horse's recheck. The round-8 control reaches it through the player's native-accepted click on A and native's turn-based
  force-finish of A's unstarted wrapper (the actual terminal hooks), then clicks B in that interval. It records A's intent and ledger
  generation, B's carrier, the first-tick allowance, both actors' spending, and A's disposition at B's decision (before that frame's ordinary
  drive) and after it (A's own next drive completes it when the horse cannot follow).
- **Residual limit.** A first restricted tick toward a nearby intermediate waypoint is capped at that waypoint (conservative: refused unless
  that stop admits the strike).

## 7. Round 9 corrections (partly superseded by section 8)

- **R6-F7 (exception-safe transfer).** `CommitAcceptedProvisional` runs in three phases. (1) Staging: every fallible read, the native order
  effect and the idle preconditions (no charge, door interaction, door settlement, carried approach or rider ground move); a failure changes
  nothing. (2) Transfer of KMC-owned state only, with no engine write: the previous intent, retained-order ledger, automatic-run ledger,
  click proof and manual-target ownership records are captured (`Domain/MountedStateSnapshot`) and then retired, and intent B, its ledger and
  its exact command and carrier ownership are established; a failure anywhere in this block restores the captured state exactly (same
  generation, intent, ledger and ownership) and the request is refused (`previousIntent=kept`). (3) Deferred engine writes (manual targets,
  both Holds), each applied once and contained; one that fails stays outstanding on the request (`settlingProposal`) and the sweep retries it
  while B is still the current order; the decision reports `effects=outstanding(...)` until then. The sweep performs the exact cleanup of a
  refused request first and drops its reference only after the cleanup completed; a cleanup failure keeps the request (and its refusing gate)
  owned and is retried at the next sweep.
- **R5-F3 (reachability, corrected).** Driven through the normal frame order (the terminal in UnitActionController, the controller drive
  after it, the pointer event in a later frame), the `RiderEndedForHorse` interval is never visible to a click: the intervening drive either
  dispatches the horse's follow-through (A stays the order; B then cannot install because the pair is busy) or completes A when the horse
  cannot follow (B is a fresh request). The round-9 control records both, with the frame order, A's generation, B's carrier, displacement and
  spending. The ledger state from that terminal is still used as a setup for the R6-F7 and R8-F3 protection cases, not as a reachability
  claim. A pending replacement over a retained, idle-rider order is therefore not player-reachable; the replacement logic protects the
  player's own selection and Hold, and any retained KMC state it finds.
- **R8-F1.** The ordinary first-debit branch validates the agent's remaining route from its live position and cursor
  (`PairedAttackClickProbe.EvaluateRemainingRoute`) and the strike's admission at arrival (current target and sight) before any debit.
- **R8-F2.** An ordinary gate refuses when its generation is superseded (`retainedOrder.Superseded`); live mount work is judged with the
  existing accepted-work classification (`CompetingMountWork`), so a compatible in-range Swift coexists with the carrier.
- **R8-F3.** A command whose request was refused issues no further carrier (`FirstTickCarrierPermitted`): no Run, so no Hold write and no
  accepted work against the retained order.
- **R8-F4.** When an order releases its own carrier because its strike became admissible where it stands (`TickApproach`, then
  `CarrierReleasedForStrike`), an ordinary gate settles as a stationary strike and a provisional order is decided in place; genuine carrier
  loss still refuses.
- **R8-F5.** The gate receives the input context the executing movement adapter debits with (`TickDelegated`'s `MovementInputContext(turn)`)
  and reads mode and grant on it (`PairedMountGrantedMetres(..., movementInput)`) with the live mount capability checks.
- **R8-F6 (installed shift).** The native contract traces `UnitMovementAgent.TickMovement` after the movement hook: warm-up returns without
  moving while `m_WarmupTime > 0`; avoidance is skipped in turn-based combat; the speed is `MaxSpeed`, raised to at least
  `MaxSpeed x m_MinSpeed` and cut by `m_SlowDownTime` or by `SlowDown` when the direction must turn more than this tick's angular step; the
  shift is `MoveDirection x speed x` the hook's delta. `TickDelegated` sets `m_MinSpeed 1`, `m_WarmupTime 0`, `m_SlowDownTime 0` for an
  allowed tick. `MaxSpeed` (UnitMovementAgentBase) is `MaxSpeedOverride`, else the unit's `CurrentSpeedMps`. The restricted decision therefore measures distance with the agent's own `MaxSpeed` (allowance and granted time) and refuses
  when the agent's `MoveDirection` differs from the waypoint direction by more than 1 degree (`agent-turning`), the remaining case where the
  shift could differ from the prediction. This is conservative: a first restricted tick taken while the agent is still turning is refused.
- **Residual limits (owner playtest N02/N03).** The registration order of the turn controller relative to `UnitActionController`; whether
  native `CanMoveInTurnBased`'s denial branch ends a zeroed carrier; how often a native first tick starts with the agent already aligned (if
  rarely, restricted first-tick approaches are mostly refused, never spent); the turn being Acting after a refused provisional order (no
  action spent).

## 8. Round 10 corrections (owner instruction 2026-11-27f, section 3; partly superseded by section 9)

- **R6-F7 (cleanup obligations, real rollback evidence).** A refused request's cleanup is a set of obligations tracked on the request,
  independently of native `Result`/`IsFinished`: the command's terminal interruption (issued once; never replayed once native stamped it),
  the carrier's, the carrier's removal from the mount's Move slot, and (after a faulted attempt) the mount's motion stop while no successor
  holds the Move slot. A failure keeps the request owned with its gate refusing; the next sweep does only the unfinished work. The transfer
  fault point now follows the actual retirement mutations (`stockIntent.Cancel`, the ledger cleared, ownership released); the harness records
  that state at the fault before asserting the exact restoration.
- **R8-F1.** `EvaluateRemainingRoute` applies `RouteInsideDiscAdmits` (the click's 1 mm sampling, each segment with its own heading) to the
  live remaining subpath, besides `DiscAdmits` under the final heading. *Superseded (round 11):* the 0.2 mm inward margin is removed (it skipped
  a reachable grazing chord); section 9 evaluates the carrier's own revalidated native route with the full radius.
- **R8-F6 (installed shift at the returned delta).** The one-degree cutoff is gone. `PairedAttackClickProbe.EvaluateFirstTickNative`
  predicts the restricted tick with the installed combat steering rule (traced in IL and asserted by the native contract): waypoint skip while
  (follow-precomputed, not last) distance < `m_Speed x delta`; target `Lerp(MoveDirection, toWaypoint, 0.5)`; `RotateTowards` by
  `m_CombatAngularSpeed x delta` with the last-segment raise; speed `MaxSpeed` (TB combat: `SlowDown` returns at once, `m_MinSpeed` 1);
  shift = new direction x speed x delta; after the move, on the last segment, a waypoint passed or within 0.05 m puts the agent on the
  path's end. `delta` is the time returned to native movement (shortened so the shift does not pass the waypoint the agent steers to); a
  waypoint native would skip at that delta is refused. The harness stand-in runs the same native rule independently with the delta the
  production hook returns. Inputs that cannot be read (or a forced/non-combat agent) refuse.
- **R9-F3/R9-F4 (movement units).** The adapter converts time and distance with the agent's own `MaxSpeed` everywhere it does so (allowance,
  `RemainingOrderMetres`/`RemainingGrantedMetres`, `MountedMovementState.Advance`), so click admission, carrier revalidation (the same
  `PairedMountGrantedMetres`) and the debit price an ordinary Move identically. *Superseded for steps (round 11):* the step ledger's units are
  corrected in section 9 (native counter in nominal units, physical travel separately).
- **R9-F1.** Actual assignments of either actor's manual target observed after the commit (installed-command hook, click hook; the same
  target included) supersede that actor's outstanding deferred write or clear.
- **R9-F2.** An ordinary carrier's stationary release uses the current in-place admission decision (rider entitlement included), and
  `StartChildAttack` asks the order's own first-tick request for accepted route-bound orders too; a refused one starts no child.
- **R9-F5.** The `MaxSpeed` read is contained at the production movement entry (`PhysicalSpeedOf`, `MountedAgentSteering.PhysicalSpeed`): an
  unreadable speed refuses a gated carrier through the existing refusal and exact cleanup and gives an ungated tick no movement.

## 9. Round 11 corrections (owner instruction 2026-11-27f, sections 3-4; partly superseded by section 10)

Line numbers are at the round-11 commit. The verified path above is kept unchanged.

- **R6-F7 (one cleanup path for the exact carrier).** `MountedPairAttackCommand.StopDelegatedMove` (MountedPairAttackCommand.cs:2140) records
  its progress on the command for that exact carrier (interrupted, removed from the mount's slots, motion settled), whichever caller runs it:
  native interruption's `OnEnded` (a target-invalidation callback or native command), the order's own release, or the controller's sweep.
  `SettleCarrierCleanup` (:465) resumes only the unfinished steps on the captured mount with the same successor rule as the normal release
  (`SettleCarrierMotion` :451: a live Move-slot successor, or an unstarted out-of-range command in another slot, including a Standard the
  retried slot cleanup itself promoted from the queue, keeps its movement; otherwise the motion is stopped once). `SweepFirstTickProposal`
  (MountedCombatController.cs:1959) uses that path for the refused request's carrier and drops the request only when it reports every step
  settled; the command's terminal is still issued once and never replayed.
- **R8-F1 (full radius, same points).** The revalidation's untruncated native route and the destination's arc length travel with the carrier
  (`PairedAttackClickProbe.Approach.NativeRoute/DestinationMetres`, set at MountedCombatController.cs:2111; `MountedPairAttackCommand.ApproachOf`
  :427). At the first debit `EvaluateRemainingRoute` (PairedAttackClickProbe.cs:415, called at MountedCombatController.cs:1831) requires the
  agent's path to be that route truncated at the destination, then applies `DiscAdmits` (destination segment heading) and
  `RouteInsideDiscAdmits` (:683) with the FULL arrival radius on those same points, so its samples are bit-identical to the ones that proved the
  route and only a change of live state (target, sight) changes the verdict; the part already travelled (before the mount's projection on the
  segment toward the agent's cursor) is skipped and the mount's current pose is checked when it already stands inside the disc. The
  `BoundaryMarginMetres` inward margin is gone from this check (it remains only as the click walker's step past a failed opening).
- **R9-F3 (two step limits).** `MountedMovementState` (Domain/MountedMovementState.cs:33, :86) keeps `MetresStepped` as the installed
  counter (nominal metres: `CurrentSpeedMps x time`, the unit `TurnController.TickMovement` charges and the adapter writes back to the turn) and
  `MetresStepTravelled` as the physical step travel. A step's remaining time is the smaller of `(1.524 - MetresStepped) / CurrentSpeedMps` and
  `(1.524 - MetresStepTravelled) / MaxSpeed`; `Advance` reserves `MaxSpeed x time` (an upper bound of the shift) and the adapter replaces the
  reservation with the steered displacement actually executed once it is observed (`Allocation.SettleStepTravel`, MountedMovementStateAdapter.cs:35,
  at the next tick :249 and at every allowance read), so claims about metres travelled use the steered displacement. Click admission,
  revalidation (`RemainingOrderMetres`/`RemainingGrantedMetres` with `NominalSpeedOf` :335) and the debit use the same two limits; the existing
  NearTheEnd endpoint tolerance is unchanged. Ordinary Move stays time-limited.
- **R10-F1 (waypoint and delta together).** `EvaluateFirstTickNative` (PairedAttackClickProbe.cs:315; loop at :333) resolves, for each candidate
  waypoint, the delta returned to native (the full allowance, shortened by bisection when the shift would pass the waypoint) and applies native's
  skip test `distance < m_Speed x that delta`; a skipped waypoint moves the prediction to the next one, and the result is accepted only when every
  skipped waypoint is skipped and the selected one is kept at the final delta (`native-waypoint-unresolved` otherwise).
- **R10-F2 (decisive final ordinary tick).** At the first debit an ordinary grant that this tick exhausts (`grant <= deltaTime x MaxSpeed`,
  MountedCombatController.cs:1813) is predicted with the installed steering and arrival rule (`EvaluateFirstTickNative`) and commits only when
  that stop admits the strike (the tick is then shortened to the predicted travel); otherwise it refuses before any debit. At the click
  (:1394), an ordinary grant ending within one tick at the current frame's `TimeController.DeltaTime` (the delta the installed UnitMoveController
  passes to TickMovement; native contract) makes the click a provisional request, so the previous order, manual target and Hold are kept until
  that decision. When more than one tick remains, the route-length check stands (see open questions).
- **R10-F3 (first child entitlement).** A committed movement gate records its request (`firstChildEntitlement`, :1714); `AdmitProvisionalStrike`
  (:1872), asked by `StartChildAttack` before the first child starts, checks the rider's current entitlement (`FirstTickRiderEntitled`, the
  dispatcher's own admission including `HasStandardAction`) once for that order; a refusal starts no child and spends nothing. Released strikes
  keep their native handling.
- **R10-F4 (old target clear survives B).** `ApplyAcceptanceEffects` (:2476) ends B's own effects (its target write, the Hold clears) with B but
  keeps the retired generation's mount-target clear (A's owned selection, released at the transfer) until it succeeds, an actual newer assignment
  on the mount is observed, or the mount no longer holds that exact target; it also runs after B retires.
- **R10-F5.** The restricted-tick detail reports `turnCapacity` with the effective angular speed (last-segment raise included) and
  `baseTurnCapacity` with the base rate.

*Superseded in section 10:* the click's one-tick classification by the click frame (R10-F2), the step's exclusion from the final-tick rule
(R11-F2), the first-child check limited to committed gates (R11-F6), the single settling reference (R11-F8) and the in-route check of a
displaced mount (R11-F3).

## 10. Round 12 corrections (owner instruction 2026-11-27f, sections 3-4) and the current state

Line numbers are at the round-12 commit. Everything verified by review is kept (R1-F6, R5-F1..R5-F3, R6-F1..R6-F6, R7-F1..R7-F5, R8-F1..R8-F7,
R9-F1..R9-F5, R10-F1, R10-F3..R10-F5).

- **R10-F2 (no click-frame dependency; the last debits).** Installed `TimeController.Tick` sets `DeltaTime = Min(PlayerTimeScale x DebugTimeScale
  / 12, frame delta)` and clamps the turn-based `PlayerTimeScale` to 3 (native contract), so no turn-based movement tick exceeds 3/12 s
  (`NativeMaxTurnBasedFrameSeconds`, MountedCombatController.cs:1425). A route-bound ordinary (time-limited) click whose grant is within two such
  ticks (`ShortOrdinaryApproach`) is a provisional request whatever its own frame (:1403): previous order, target and Hold are kept. At the first
  debit (:1866) a grant this tick exhausts is predicted with the restricted tick's rule (`EvaluateFirstTickNative`); a longer short grant is
  decided across its remaining debits with the installed TickMovement rule at this tick's frame (`PairedAttackClickProbe.EvaluateNativeTicks`,
  PairedAttackClickProbe.cs:431: proximity completion at each tick start, waypoint skip at m_Speed x tick, combat steering, MaxSpeed shift,
  passed-waypoint and last-segment arrival; the strike judged at every tick boundary); it commits only when a boundary admits the strike
  before the carrier completes, the path ends or the time is used.
- **R11-F2 (steps are distance-limited).** Only an ordinary grant can be a final tick (`ordinaryTime`, :1866); a step tick reserves a physical
  upper bound and keeps its route-length check. `HasGrantedMovement` (MountedMovementStateAdapter.cs:426) settles completed step travel before
  answering, so the eligibility entry never reports a reserved remainder as spent.
- **R11-F1 (step commitment through save/restore).** The versioned save row has exactly one step field (the archive codec requires the exact
  field set; a new field would invalidate existing saves). `MountedMovementPersistenceRows` (MountedMovementPersistence.cs:52), used by
  `CapturePersistence` (which settles travel first, :18) and `RestorePersistence`, saves the larger of the native counter and the settled physical
  travel and restores both limits from it: the remainder is unchanged when the binding limit is the larger commitment (straight steps at any
  speed, slower-than-nominal steps) and never larger otherwise; older rows restore both limits from their value.
- **R11-F3 (live connecting leg).** When the mount stands off the segment toward its cursor by more than the mover's own passing distance,
  `EvaluateRemainingRoute` (PairedAttackClickProbe.cs:546) validates the live leg `[position -> cursor point]` at the full radius with its own
  heading (its start being the current pose) and the native route from the cursor point on; the arrival disc takes the live heading when the
  cursor point is the destination. On the planned segment the planned samples stay.
- **R11-F4 (longer alternative).** `EvaluateFirstTickNative` (:315, loop :337) evaluates, when the internally consistent stop is blind or
  inconsistent, the resolution starting at the next waypoint (every earlier waypoint must be skipped by native at the delta it returns) until the
  route's last point, before refusing.
- **R11-F5 (approved duration).** A committed gated tick returns `min(frame, granted / MaxSpeed)` and debits it with NearTheEnd disabled for that
  tick only (MountedMovementStateAdapter.cs:292, :322); later ticks keep native's endpoint tolerance.
- **R11-F6 (first child, every accepted wrapper).** `AdmitProvisionalStrike` (MountedCombatController.cs:1942), which `StartChildAttack` asks only
  before the first child, checks the rider's current entitlement for every accepted click-bound order (gate attached at dispatch), including
  one whose carrier was deferred behind older work or never needed.
- **R11-F7 / R6-F7 (cleanup ownership after a committed debit).** The exact carrier's cleanup is a record (`MountedCarrierCleanup`,
  MountedPairAttackCommand.cs:2628) begun by `StopDelegatedMove` (:2097) or `SettleCarrierCleanup` (:442); terminal settlement retains an
  unfinished record (MountedCombatController.cs:4172; the record, never the finished wrapper) and the per-frame sweep resumes it
  (`SettleRetainedCarrierCleanups`, :1587) with the same slot and successor rule; the terminal is reported once by the command.
- **R11-F8 (target cleanup bound to its actors).** Every committed request with outstanding effects is retained in a list (`SettleOutstandingEffects`,
  :1565); each records the exact mount and rider it addresses (:2529) and clears the retired generation's target only on that mount (:2553), only
  while it still holds that target and no newer assignment on that actor was observed (observation over every request, also after the pair is
  unbound, :1153). The controller's per-frame drive (which runs in every relationship state) finishes it after a dismount.
- **R11-F9 (speed facts).** `TickDelegated` reads both speeds once, requires CurrentSpeedMps only for a step (:266), and scopes those facts to the
  allowance reads of its decision and the debit (`ReadSpeeds`, :47); an ordinary Move with an unreadable CurrentSpeedMps is priced by MaxSpeed, a
  step without it is refused before any effect (at the click through `HasGrantedMovement`, at the debit through a NaN allowance).
- **R11-F10 (compatible work).** A short ordinary provisional order coexists with compatible mount work by the existing classification
  (`CompetingMountWork`, :1650); the restricted tick keeps its stricter rule and competing work still refuses.
- **Harness (R6-F7 evidence).** Native `StopMoving` releases the agent's path in the stand-in; the cases record the agent's path owner at the
  fault (the old carrier, path present), after the retry (none, or the successor's own path), a negative control (the release assertion is
  false at the fault), and a later ground move through the same mover (`MoverGroundTick`: displacement measured on the horse, one debit).

### Developer matrix (owner section 4), with the cases that exercise each cell

| Mode | Click | Revalidation | First debit | Subsequent debit | Initial strike |
|---|---|---|---|---|---|
| Ordinary Move (time) | R10-F2 (round 12) 1/120 s click; R11-F10 Swift / competing; R11-F9 failed CurrentSpeedMps | same grant reader | R10-F2 one tick (0.02 s) and two ticks, aligned / perpendicular; R11-F5 NearTheEnd; R11-F3 live leg; R8-F1 grazing | R10-F2 two-tick aligned; R11-F7 remaining approach | R11-F6 deferred carrier, R10-F3, R9-F2 |
| Step (distance) | R11-F1 restored remainder (0.3 m admitted, 0.4 m refused); R11-F9 refused click | same reader | R11-F2 partial turning step; R11-F9 refused debit | R11-F2 second tick after settlement; R9-F3 ledgers | R11-F2 strike |
| Restricted first tick | R1-F6 groups | R6-F4 | R11-F4 longer alternative, R10-F1, R8-F6 | R8-F5 | R6-F3, R6-F6 |

| Failure phase | Cases |
|---|---|
| Before mutation | R6-F7 entitlement read, native order effect, staged read, installation failure; R9-F5 and R11-F9 speed reads |
| After mutation | R6-F7 transfer fault after `stockIntent.Cancel` |
| After native completion | R6-F7 slot cleanup failure (no successor, Move, queue-promoted Standard); R6-F7/R11-F7 StopMoving fault after target invalidation, refused provisional and accepted after the committed debit (no successor, Move successor), with path ownership and mover ground move |
| Deferred-write retry | R9-F1; R10-F4; R11-F8 dismount, replacement mount with the same target, two outstanding requests |

### Verified, open, pending

- Verified by review: R1-F6, R5-F1..R5-F3, R6-F1..R6-F6, R7-F1..R7-F5, R8-F1..R8-F7, R9-F1..R9-F5, R10-F1, R10-F3, R10-F4, R10-F5.
- Corrected in round 12 with offline evidence (open until reviewed): R6-F7, R10-F2, R11-F1..R11-F10.
- Remaining source questions: the native first-tick `MoveDirection` of a freshly issued carrier and `m_FollowPrecomputedPath` for a ForcedPath
  carrier (both read live); the multi-tick decision assumes the remaining ticks run at the deciding tick's frame (a later frame-rate change, or
  a NearTheEnd correction on an ungated later tick, can move the final stop; no spending beyond the grant); the frame bound assumes the shipped
  DebugTimeScale of 1 (a debug multiplier); after a save/load the step commitment of a faster agent that turned (physical travel below the
  native counter) is restored conservatively (less remainder, never more).
- Pending native observation (owner playtest N02/N03): restricted and short ordinary approaches in the game, the turn controller's
  registration order, native's denial branch ending a zeroed carrier, the turn staying Acting after a refused provisional order (no action
  spent), native step behaviour under a speed override, and a mid-step save/load.

## 11. Round 13: owner amendment (2026-11-27g) and the installed native baseline

Prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825 (the owner instruction is
recorded verbatim in `docs/missions/mmr-split/owner-authorization-2026-11-27g.md`). Line numbers are at the round-13 commit. Everything the
round-12 review verified is kept (R1-F6, R5-F1..R5-F3, R6-F1..R6-F6, R7-F1..R7-F5, R8-F1..R8-F7, R9-F1..R9-F5, R10-F1, R10-F3..R10-F5, R11-F2,
R11-F4..R11-F7, R11-F9, R11-F10; R11-F10's expectation changes, see below).

### 11.1 Native baseline (section 3 of the amendment), read-only IL

Basis: the installed `Assembly-CSharp.dll` (Kingmaker 2.1.7b; sha256 prefix 3B6450FFEC440E29, MVID 07fa1e4d-8618-41b3-9b8d-faa17d3b26f7),
read-only IL listings; no game run. The connected control is the native contract script (`scripts/Test-MmrTbApproachNativeContract.ps1`,
the "PR-2 round 13 baseline" checks), which asserts each statement below on the installed assembly.

- **Acceptance and target assignment.** `TurnController.IgnoreClick` (06000C2F) drops a turn-based click whose visualized path
  (`PathVisualizer.IsCurrentPathForPoint`, the movement-limited prediction) does not end within the predicted approach radius; nothing
  forecasts later frames. The accepted `UnitAttack` runs and its target becomes the manual target on that acceptance (the existing
  click-assignment hook).
- **Approach and variable ticks.** `UnitCommand.TickApproaching` (060027A6) issues ONE turn-based approach on the visualized path
  (`UnitMovementAgent.FollowPrecomputedPath` with a `ForcedPath`, then `NextApproachTime = TimeSpan.MaxValue`: no re-path); an empty path
  interrupts the command; once in range it stops the mover and turns to the target. `UnitMoveController.Tick` (06009183) ticks every moving
  agent with that frame's `TimeController.DeltaTime`: each tick has its own duration.
- **Exhaustion before reach or sight.** `TurnController.TickMovement` (06000C37) clamps each tick to `GetRemainingMovementTime` (06000C5A),
  except on `UnitMovementAgent.NearTheEnd` (its "Moving on borrowed time" endpoint correction keeps the full delta), and returns without
  movement or debit when the remaining time is zero; it never interrupts or finishes the command.
- **Waiting, completion, cancellation.** `UnitActionController.TickCommandTurnBased` (0600911D) force-finishes (`ForceFinishForTurnBased`)
  an approaching command whose approach was issued only once its agent no longer wants to move (`UnitEntityView.IsMoving` = `WantsToMove`);
  while it wants to move the command waits (until the turn ends or a newer order replaces it). `UnitCommand.Start` (060027A5) starts the
  action only from an actually close-enough position (`IsUnitEnoughClose`; otherwise it interrupts).
- **Standard consumption.** `UnitActionController.TickCommand` (0600911E) calls `UpdateCooldowns` (06009120; turn-based: the unit's own
  `UpdateCooldowns`, which sets the Standard) only when the command becomes `IsActed` after its `Tick`: an approach that never strikes spends
  no Standard; movement is debited tick by tick and stays spent.

Conclusion: the trace supports the amended contract (acceptance is a lawful attempt; execution uses each tick's actual duration; exhaustion
leaves the approach waiting or force-finished, without a strike, a Standard or a refund). No contradiction was found. Not traced: the
concrete agent's `WantsToMove` after a zero-delta tick (whether native waits or force-finishes at exhaustion); both outcomes spend nothing
more and strike nothing, and the KMC carrier keeps the waiting outcome (offline control below).

### 11.2 Corrections and changed expectations

- **Ordinary acceptance (amendment section 4).** `PairedAttackClickProbe.EvaluateNativeTicks` (the 256-tick forecast), the short-ordinary
  branch of `EvaluateFirstTickDecision`, the frame bound `NativeMaxTurnBasedFrameSeconds`, `ShortOrdinaryApproach`, the click's
  `shortApproachClick` and `ClickProof.ShortOrdinary` are removed (they existed only for the replaced eventual-strike guarantee). An ordinary
  or step click whose route the grant covers is an accepted order (MountedCombatController.cs:1419); only the restricted single tick stays a
  provisional request. At the first debit only a genuinely single-tick allowance is decided on its executable stop before the debit
  (MountedCombatController.cs:1889-1912: the restricted tick, an ordinary grant this tick exhausts, a step whose native counter this tick
  makes final); every other allowance applies the common remaining-route and arrival checks whatever the grant size, and later ticks follow
  native.
- **R10-F2 and R12-F6 (changed expectation: the forecast is removed).** The variable-frame examples are execution and accounting controls
  (harness "R10-F2 (round 13 execution/accounting control)"): one tick left aligned strikes, perpendicular is refused before any debit. The
  review's perpendicular schedules: 4 x 1/120 s reach (0.18697, 0.05195), visible, one strike; 1/120 then 1/40 s end blind at
  (0.1747, 0.09071) with the allowance exactly exhausted (Move 3.0 s), the order and carrier waiting with zero-delta ticks, no strike, the
  rider's Standard unchanged, and the player's newer ground order then holds the Move slot with no further debit; a NearTheEnd tick takes
  native's borrowed time (Move 3.00833 s, as installed TickMovement does). Every executed stop, returned duration and debit is recorded; the
  debits never decrease (no refund) and the prior order is not resurrected. The former all-or-nothing guarantee is not claimed.
- **R12-F2 (changed expectation).** A larger ordinary grant no longer selects a forecast branch: it is admitted by the route check and
  executed natively, so it cannot hide an executable strike behind a refusal.
- **R12-F3 (correction by removal).** The short multi-tick branch that bypassed `EvaluateRemainingRoute` is gone; every non-single-tick
  allowance applies it.
- **R11-F3 (correction).** `EvaluateRemainingRoute` (PairedAttackClickProbe.cs:434) drops the 1 mm displacement threshold: the live leg from
  the actual position to the agent's cursor point of the truncated path is validated at the full radius with its own heading (the disc under
  the live heading when the cursor point is the destination), and the established samples are kept from the cursor point on. Only a mount
  ON the planned segment within its numerical identity (`PlannedSegmentIdentityMetres` = 20 micrometres, fifty times finer than the 1 mm
  sampling, with its projection inside the truncated segment) keeps the established samples of that segment (R8-F1: the click and the
  revalidation sampled exactly those points; resampling the same chord at other float positions refused knife-edge destinations). Harness:
  0.8 mm sideways grazing (planned leg 50.2 mm from the destination, live chord inside the disc, blind patch 3.1 mm from every disc sample)
  refused, visible control committed; reverse approach 80 mm past the truncated endpoint, blind patch on the return chord refused, visible
  control committed.
- **R12-F1 (correction).** `MountedMovementState.StepCounterFinal` (Domain/MountedMovementState.cs:90), through the adapter
  (MountedMovementStateAdapter.cs:428) and `PairedMountStepCounterFinal`: a step tick is final when `(1.524 - MetresStepped) / CurrentSpeedMps`
  binds (is not larger than the physical term) and fits the tick; the debit is then decided on the executable stop (`final-step-counter`).
  When the physical reservation binds, the reservation is settled and another lawful debit remains. The click has no separate classification
  any more (changed expectation: the click is native-equivalent admission). Harness: equal speeds, 0.140625 m on both counters, 1/64 s:
  aligned commits and strikes (counter 1.383375 -> 1.519375 m); perpendicular refused before any debit (both ledgers unchanged, no
  displacement, no strike); the faster turning step (18 vs 9 m/s) keeps its route checks and its second tick (R11-F2 case).
- **R12-F5 (correction by removal; one-shot control kept).** The click no longer rereads `MaxSpeed` after its grant: the harness counts the
  grant's reads (2) equal to the whole click's (2); a failure armed for the first read after the grant is not consumed by the click (the
  accepted order equals the clean click's) and the perpendicular first debit is decided on its tick (refused, no movement or debit); a
  failure on the grant's pricing read keeps native's decision (prior target and Hold, nothing installed).
- **R11-F1 (correction; versioned extension, amendment section 6).** Archive schema 4 (MountedArchiveData.cs:13) adds `StepTravel`
  (`SavedStepTravel`, SavedCombatData.cs:242: actor id and settled physical step travel); the shared seven-field `SavedMovementValues` row is
  unchanged and its `MetresStepped` is now the exact native counter (the value `CopyGrantedMovementToContext` writes). Capture records the
  travel on the allocation row (`StepTravelled`, not serialized in the shared row), the archive writer stores it, the codec attaches it after
  strict validation (one unique allocation, a bounded value, no travel without combat), and `Restore(row, travel)` sets both limits exactly.
  The explicit schema-3 reader (MountedArchiveCodec.cs:81) requires the schema-3 field set and restores both limits from the single stored
  value (legacy interpretation: the round-12 writer stored the larger commitment, earlier writers the native counter); schema-3 archives
  remain restorable (NativeMountedSaveFormat.cs:24). The legacy schema-2 writer (selected only without the all-pair archive) still has one
  field and stores the larger commitment (`FoldForSingleFieldFormat`). Evidence: the real codec in `tests/Chunk7PersistenceTests.cs`
  (schema-4 round trip with identities, schema-3 historical read, malformed shapes, future data) and the harness (production capture, travel
  rows, restoration and the real click: straight case restores the 0.6 m native counter, turning case 1.09974 m before and after, 1.085 m
  admitted where the former single value gave 1.074 m). The two halves meet at the allocation row; the codec cannot be compiled into the
  harness.
- **Compatibility direction (alpha rollback).** The new build reads schemas 1-4. An older build cannot read a schema-4 archive (it reports
  newer-format data, preserves it unchanged and does not restore it). Rolling the alpha back after saving with it needs a save made before
  the upgrade; loading historical saves in the new build does not make new saves loadable by old binaries.
- **R6-F7 (evidence correction).** The successor takes its real path and cursor (`TakePath`) at the fault, before any retry; path identity,
  content, owner, cursor and cumulative stops are recorded before and immediately after all retries; negative controls (a cleared path and
  the old carrier's path retained) are rejected by the same assertion; the no-successor and later ground-move controls are kept. No
  production change.
- **R11-F8 (correction).** `MountedAcceptedWorkRouting.Route` (MountedPatchController.cs:42, called by `InternalRunPostfix` at :955) delivers
  the assignment to the actor's owner and to any controller of the world's own pair services that still owes an outstanding operation on
  that exact actor (`ObserveOutstandingAssignment`, `ObservesOutstandingActor`, MountedCombatController.cs:1147/1162); no global
  subscription, no retained mounted relationship. Harness: a same-target reassignment on the original horse after dismount and owner
  retirement is kept; the control without reassignment clears A's target.
- **R12-F4 (correction).** `HasOutstandingCleanup` (MountedCombatController.cs:1606: outstanding effects, retained carrier cleanup records, an
  unfinished refused-request cleanup) is part of `HasRetainedPairCommands` (:120, registry retention and boundary reuse) and of the pair's
  teardown readiness (MountedWorldService.cs:186). `MountedLifecycleSubscriber.HandleModDisable` (run by disable and by unload before
  `patches.Dispose`) drains once (`SettleOutstandingPairCleanup`, MountedWorldService.cs:357), refuses while work remains, drains again after
  its own cleanup (work the cancellation created) and reports ready only when none remains (MountedLifecycleSubscriber.cs:302-319); the
  controller's per-frame drive retries it in every relationship state (:1059); `Dispose` refuses with work outstanding (:4055). This branch
  has no `ServiceLifecycleSequence` (accepted PR-4's extraction): composition must keep this readiness ahead of PR-4's unpatch step.
  Evidence: the lifecycle contract (call order on the compiled product) and the harness's readiness-member cases (failed target clear across
  a dismount, unfinished carrier, steering successor): a retained retryable refusal, then completion. A real disable or unload through
  CompositionRoot is not exercised offline.
- **R11-F10 (changed expectation).** Short ordinary clicks are accepted orders: with an older compatible Swift the order commits at its final
  tick and strikes; behind a competing older mount order its carrier is deferred (no movement, debit or strike; the older order runs).
- **Harness re-expression.** The former two-provisional-requests R11-F8 case is not reachable under the amendment (provisional requests exist
  only for the restricted tick, once per Move); it is re-expressed with one restricted request whose outstanding clear survives its cancel.

### 11.3 Residual

- Offline evidence only; native gameplay observation remains the owner's playtest (N02/N03 and the items in section 10).
- `PlannedSegmentIdentityMetres` is a numerical identity tolerance (20 micrometres); a deviation below it uses the established samples.
- The diagnostic runtime scenarios that read a newly written archive now expect schema 4; they were not run (no game launch).

## 12. Round 14 (owner amendment revision 1, 2026-11-27g)

Prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825. Round 13 verified R12-F5 and
R6-F7 and accepted the R10-F2/R12-F6 rebuttals; those are kept. This round corrects the items below; the rest stay open (11.3 and the list at the
end).

- **R12-F1.** A step click whose native counter binds the step (`PairedMountStepCounterBinds`: a debit of it can be final at some frame) is a
  provisional request (`finalStepPossible` at the click): the replacement's target, generation and Hold wait for the before-debit decision. A
  refused final step keeps the prior order, target and both Holds; a faster step whose physical reservation binds stays an accepted order and
  keeps its second debit. Changed expectation: the R1-F6 five-foot-step control (equal speeds) is now a provisional request committed at its
  first debit.
- **R12-F2.** In the larger ordinary branch, a shortened stop within the current tick that admits the strike (the installed steering at the
  returned delta, `EvaluateFirstTickNative`) is carried through the debit; otherwise the ordinary route proceeds. Harness: 5/512 s and
  1/60 s + 0.001 s allowances return 0.009766 s and 0.013356 s, stop at (0.04395, 0.04395) and (0.0601, 0.0601), one strike each.
- **R12-F3.** The connected 49.9 mm grazing control (blind, visible, 50.1 mm outside) runs with the 27 m and the 1.8 m ordinary grant.
- **R13-F1.** `SavedStepTravel.Attach` requires a travel row for every current allocation (encode and decode). The single-value interpretation
  is explicit migration only (`SavedStepTravel.MigrateSingleValue`: the schema-3 reader, schema 1-2 migration, the legacy schema-2 adapter);
  `Restore` refuses a row without travel. Codec controls: a two-allocation archive round-trips unequal counters; a missing row is refused on
  decode and encode.
- **R13-F2.** The diagnostic consumers of a newly written or decoded archive expect `MountedArchiveData.Schema` (decoded archives are always
  normalized to it); historical source checks (schema 1 and 2) are unchanged. Not run (no game).
- **R13-F5.** NearTheEnd's borrowed time applies only to ordinary movement; a step tick stays within both step limits (domain arithmetic
  control: 0.0439 m left at 18 m/s returns 0.0024389 s).
- **R11-F8 (part).** Observation follows the retained request even after `ApplyAcceptanceEffects` emptied its list before a read that threw.

Status after this part: none of the six is open as a production defect; see 12.1 (R12-F4 entry points verified by IL order, not executed).

### 12.1 Round 14, second part (the remaining six findings)

Prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825. Line numbers are at this commit. The
first part above (R12-F1, R12-F2, R12-F3, R13-F1, R13-F2, R13-F5, the R11-F8 observation correction) and everything the round-13 review verified
(R6-F7, R12-F5 and all earlier verified items; the accepted R10-F2/R12-F6 amendment rebuttals) are kept.

**Installed trace after a zero-delta tick (R13-F4; read-only IL of Assembly-CSharp 2.1.7b, MVID 07fa1e4d-8618-41b3-9b8d-faa17d3b26f7; no game
run).** It supersedes the "Not traced" sentence of 11.1 and the "native waiting" expectation of the R10-F2 exhaustion control.

1. `UnitMovementAgent.TickMovement` (060018AA) first calls `CanMoveInTurnBased(ref delta)` and returns at once when it refuses (no shift, no stuck
   clock).
2. `CanMoveInTurnBased` (060018A9): for the acting current unit it calls `TurnController.TickMovement(ref delta, forceMode)`; a delta left at
   or below zero refuses the tick (`ldc.r4 0; bgt.un.s; ldc.i4.0; stloc.0`). Outside force mode and cutscene control a refused tick then calls
   `CompleteMovement()` unless the unit's Move slot command is `DontInterruptInTurnBasedMode` (then `m_NoMoreTurnBasedMovementForUinterruptableCommand`
   is set and the path is kept). An ordinary `UnitAttack` occupies the Standard slot, so its Move slot is empty: `CompleteMovement`.
3. `CompleteMovement` (060018B0) calls `Stop()` inside the approach radius, otherwise `InterruptMovement()` (060018AF, which also ends in `Stop()`);
   `Stop()` (060018C2) sets `Path = null` and `RequestedPath = null`.
4. `UnitMovementAgent.get_WantsToMove` (060018BE, the override of the abstract `UnitMovementAgentBase.get_WantsToMove`) is
   `Path != null || RequestedPath != null`: false now. `UnitEntityView.IsMoving` (0600184C) returns the agent's `WantsToMove`.
5. `UnitActionController.TickCommandTurnBased` (0600911D): the command is not close enough (`IsUnitEnoughClose` false), so the cooldown branch
   (close commands without the action or cooldown) is skipped; `ShouldUnitApproach` holds, `NextApproachTime.Ticks > 0` (the one issued path set
   it to MaxValue) and `executor.View.IsMoving()` is false, so `ForceFinishForTurnBased(3)` runs, the executor's queue is cleared and false is
   returned. `UnitActionController.TickCommand` (0600911E) returns immediately on that false, before `Tick` and `UpdateCooldowns`:
   `ForceFinish` (060027AA) sets IsActed and ends the command without `OnAction`, so there is no strike and no Standard; the debited movement
   stays spent.

Conclusion: at exhaustion before reach or sight native does not wait; it force-finishes the approach on the next turn-based command tick after
the refused movement tick. (Waiting happens only while the agent still wants to move, e.g. a Move command with DontInterruptInTurnBasedMode.)
The contract script asserts each step (`PR-2 R13-F4 (round 14)` checks) and the round-13 TickMovement label now says that TickMovement itself
does not finish the command.

**Per finding.**

- **R13-F4 (evidence; changed expectation of the R10-F2 control under the amendment).** Trace above. The harness mover models the installed
  denial branch (`World.NativeDenialCompletesMovement`: a tick that grants no movement releases the agent's path, so its `WantsToMove`, now
  `Path != null` as installed, becomes false); the R10-F2 1/120 s + 1/40 s control now ends the order with the native disposition (below)
  instead of "waiting".
- **R13-F3 (correction).** `MountedPairAttackCommand.TickApproach` (MountedPairAttackCommand.cs:1814-1830): an ACCEPTED route-bound ordinary
  turn-based order (not provisional, first-tick carrier permitted, not charge, turn-based) whose carrier finished out of reach, or whose live
  carrier already moved the mount while the mount's agent no longer wants to move (`MountAgentStoppedAfterCarrierMoved`, :425), ends with the
  installed force-finish disposition: no Repath, no further carrier or route revalidation, no strike, no Standard (`NativeApproachEndedCount`,
  cause Cancelled with the disposition detail). Explicit newer orders, a refused provisional request (its own "first-tick request refused"
  path), the charge and real-time paths keep their handling. Deviation noted: native also clears the executor's queue on the force-finish; the
  mounted order does not clear the rider's queue (a queued player order is not discarded).
- **R11-F3 (correction).** `PlannedSegmentIdentityMetres` is removed. `EvaluateRemainingRoute` keeps the established samples only when the mount
  stands EXACTLY (bit for bit, horizontally) on the planned segment's start (PairedAttackClickProbe.cs:475; the click and the revalidation then
  sample identical points, so tightly placed destinations at an opening's measured start are not refused). Any other position validates the
  live leg with `LiveLegAdmits` (:507): its in-disc chord in double precision, sampled at the planned segment's own parameters (the live point
  projecting onto each established sample) and, additionally, every part of the live chord inside the disc but outside the planned chord at the
  1 mm spacing with both ends, all with the live heading; a leg the planned segment cannot parameterize is sampled uniformly. Harness: the
  reviewer's counterexample (rotated 11.25 degrees so the chord's normal lies between ring samples): planned leg 50.004 mm, live leg 49.996 mm,
  live chord 1.2615 mm, blind patch 9.7 mm from every ring sample: refused before any debit with the prior order kept
  (`refusedOutsidePlannedChordAt`); visible control committed and struck. The 0.8 mm grazing, reverse-approach and 49.9 mm short/long-grant
  controls still pass.
- **R11-F1 (evidence correction).** The harness now compiles the whole persistence files (SavedCombatData.cs, MountedSaveData.cs,
  MountedArchiveData.cs, MountedArchiveCodec.cs, NativeMountedSaveFormat.cs, MountedLoadAdmissionPolicy.cs, RetainedNativeReentryPolicy.cs: the
  set Test-PersistenceData.ps1 compiles) with the installed Newtonsoft.Json, and splices the adapter's production `CapturePersistence`,
  `RestorePersistence` and `CopyGrantedMovementToContext` (with the installed turn members it writes). Chain per case: production capture ->
  the writer's travel rows (`StepTravel = SavedStepTravel.Detach(Combat.Allocations)`, the assignment of MountedPersistenceService.World.cs) in
  an envelope from the persistence tests' builder -> `MountedArchiveCodec.Encode/Decode` -> `RestorePersistence` -> `CopyGrantedMovementToContext`
  into the restored partner turn, whose `MetersMovedByFiveFootStep` is read before the real click. Straight: partner step field 0.6 m (0.9
  before the copy), physical 1.2 m, grant 0.324 m, 0.3 m route admitted; turning: 0.45 / 0.42426 m, 1.09974 m before and after, 1.085 m
  admitted (the former single value gives 1.074 m); actor, pair, partner-turn actor, round and grant identities equal. Historical schema-3
  rewrite (single 1.25 m): source schema 3 -> 4, both limits and the partner field 1.25 m, grant 0.274 m. Malformed (current archive without its
  travel rows): codec Invalid, nothing restored. The envelope's non-allocation content comes from the persistence tests' builder (the full
  archive writer needs the game's world services).
- **R11-F8 (evidence correction).** The harness splices the production `InternalRunPostfix` and routes native Run through it. Its custody
  lookup (`PatchBridge.CombatFor(commands)`: the pair whose relationship currently holds the actor) returns none for the horse after the
  dismount; the registry (`PatchBridge.Pairs`) keeps the pair only through its ownership-retention term, the production
  `HasRetainedPairCommands` (now spliced) that MountedWorldService binds to the relationship's ownership readiness. An intervening failed retry
  keeps the clear owned; the same-target command on the original horse is routed by the postfix and survives the successful retry; the control
  clears A's target; afterwards the settled pair leaves the registry. (Charge ownership is not modelled by this harness: `HasChargeOwnership`
  is false there.)
- **R12-F4 (correction; evidence partly offline-limited).** `CompositionRoot.SetEnabled(false)` drains outstanding owned pair cleanup once,
  outside the save/load fences, before its `AllTeardownOwnersReady` check (CompositionRoot.cs:241). `UpdateCore` runs a lifecycle-owned drain
  while `IsEnabled` is false (after `PerformFailureCleanup` or a refused disable stopped the ordinary pair update), one attempt per frame,
  never inside the save/load/area/restoration fences (:405-409). `HandleModDisable` consumes both drain verdicts, before the readiness check and
  after the cancellation performed by its own cleanup (MountedLifecycleSubscriber.cs:303-304, :319-320); a refusal precedes any unpatch in
  both disable and unload (Dispose calls HandleModDisable before `patches.Dispose`). Evidence: the lifecycle contract checks this order on the
  compiled product (`PR-2 R12-F4 (round 14)` checks: drain offset before the readiness read and after the fence reads; UpdateCore's drain
  after the IsEnabled read and before UpdatePairs; no discarded drain result). The harness cases exercise the controller drain across a failed
  operation and its recovery (deferred target clear across a dismount, unfinished carrier, steering successor) and are now labelled as the
  controller drain: executing the real `SetEnabled(false)`, `UpdateCore` or `Dispose` needs the composition root's game services and was not
  possible offline.

**Validation of this part (metered).** Build-Local 32.3 s (DLL sha256 3b02ecea..., MVID c10f50de-a207-4194-a83a-73e890958627); attack-path
harness 498/0; native contract 66/0; lifecycle contract 103/0; components 1,545/0; persistence data 56 + Chunk7 106/0; Validate-Source 153/0;
seven read-only IL reads of about 1 s each. Not run: the focused gate, presentation contracts, Test-Tiers, any game.

**Residual.** Offline evidence only (nativeProof=false); N02/N03 remain the owner's playtest. R12-F4's entry points are verified by IL order,
not executed. The R13-F3 control was not run against the round-13 code (by inspection its Repath would have issued a second carrier).
`LiveLegAdmits` treats only a bit-identical start as the planned segment; a moved mount on a tightly placed destination is validated on its
live chord (correct, and it can refuse a destination whose disc begins exactly at the opening's measured start).

## 13. Round 15 (owner amendment revision 1, 2026-11-27g): the thirteen open findings

Prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825. Line numbers are at this commit.
Everything the round-14 review verified is kept (R11-F3, R12-F1, R12-F3, R13-F4, R12-F5, R6-F7 and every earlier verified item; the accepted
R10-F2/R12-F6 amendment rebuttals). No change makes SingleAction into TwoActions, manufactures or refunds an action, forces Acting or alters game
time; native spending, explicit successor input, historical-format checks and the protected neighbours are unchanged. All evidence below is
offline (connected harness on the spliced production source, the real codec, IL contracts on the compiled product; nativeProof=false).

### 13.1 Movement and click

- **R13-F5 (correction).** `MountedMovementStateAdapter.TickDelegated` bounds every step tick by the installed endpoint completion before
  `Advance` (MountedMovementStateAdapter.cs:319-332; `StepEndpointCap`, :371-399): when the path's end lies farther than the physical step
  remainder, the shift (speed x tick) is limited to (distance to the end - 0.05 m - 0.1 mm) and to the distance to the last segment's endpoint
  plane, so installed TickMovement can neither snap the mount onto the end nor pass it; a remainder that covers the end keeps the lawful
  completion; ordinary movement and its NearTheEnd borrowed time are unchanged. Connected harness (faster turning step, 18/9 m/s, a second
  NearTheEnd tick 65 mm before the end): with 43.9 mm left the tick returns the capped duration, the mount travels about 14.9 mm and stays
  outside the 50 mm completion distance, the settled travel stays within 1.524 m, the next tick has no lawful movement (native's denial branch
  completes the movement) and the order ends with the force-finish disposition, no strike; the 70 mm control completes onto the end (65 mm)
  and strikes.
- **R14-F1 (correction).** `LiveLegAdmits` (PairedAttackClickProbe.cs:563) samples the live chord by its OWN distance (every 1 mm from its entry,
  both ends) and additionally checks the live points that project onto the planned chord's established samples; every point is explicit
  (position + u x leg), never `Vector3.Lerp`. The planned-leg shortcut needs both live endpoints bit-identical to the planned leg
  (PairedAttackClickProbe.cs:526-530). The harness facade's `Vector3.Lerp` now clamps like Unity's. Harness: the reviewer's oblique case
  (planned approach along x to the destination, live start destination + (-0.001, 0.2) m, blind patch at z = 35 mm between the ring samples)
  is refused before any debit with the prior order kept (`refusedOnLiveChordAt`); its visible control commits; the round-13 reverse leg past the
  truncated endpoint and the round-14 16-micrometre case pass with the clamping facade.
- **R12-F2 (correction).** `EvaluateFirstTickNative` (PairedAttackClickProbe.cs:421-475) evaluates, after the full-duration and
  waypoint-distance candidates, the interior durations of the current steered tick at the established 1 mm resolution of shift, each with the
  installed waypoint selection at that duration, its steering and its last-segment completion; the first admitted stop is returned with
  exactly that duration. Harness (sight z <= 0.052, frame, heading and endpoint fixed): 5/512 s stops at (0.04395, 0.04395) and strikes; the
  1/60 s + 0.001 s allowance returns a shortened interior duration (`ordinary-movement-shortened-strike(first-tick-interior(`), stops visible and
  strikes once.
- **R14-F2 (correction).** The grant carries its step-counter classification: `MountedMovementStateAdapter.RemainingOrderMetres(..., out
  stepCounterBinds)` (MountedMovementStateAdapter.cs:448-462) computes it from the SAME speed observations that price the grant;
  `PairedActivationLifecycle.PairedMountGrantedMetres` passes it out, the click's `MountGrantReader` (MountedCombatController.cs:1377) returns it
  and `AdmitTurnBasedAttackClick` uses it (:1427); `PairedMountStepCounterBinds` (the second read) is removed. Harness: MaxSpeed reads of the
  grant 2 = the whole click 2; a one-shot failure armed for the first read after the step's successful pricing (0.140625 m, equal speeds) is not
  consumed by the click, the click stays the provisional request, and the perpendicular first debit is refused before any movement with the
  generation, target, both Holds and both balances unchanged.
- **R14-F3 (correction).** `BeginProvisionalOrder` (MountedCombatController.cs:1700-1705) classifies a step request (`ClickProof.StepCounterBinds`)
  with the existing accepted-work rule (`CompetingMountWork`): compatible older mount work (an in-range Swift) coexists and the carrier's
  existing deferral path waits behind it; competing work still refuses; the restricted single tick keeps its idle-mount precondition; the
  before-debit decision still protects the prior order where the actual debit is final (`final-step-counter`). Harness: fresh equal-speed step,
  0.45 m route (several frames), older in-range Swift: the request stays pending (not retired), the Swift finishes, the click moves over several
  frames, commits at its first debit and strikes once; control: an older competing mount order refuses the step request with the prior order
  kept; the refused final step remains the R12-F1 perpendicular control.
- **R13-F3 (correction).** `MountedPairAttackCommand.EndIfNativeTurnBasedApproachEnded` (MountedPairAttackCommand.cs:1652-1684) resolves the end
  of the issued ordinary turn-based approach BEFORE the target-drift re-path (:1796) and again after this tick's drive (:1843). It applies to the
  override entry (route-bound with its validated route followed; also its live carrier whose agent no longer wants to move) and to the
  native-accepted rider click (a player-origin order without an override route whose carrier was issued; its finished carrier). Provisional
  requests, charges, real time and automatic orders keep their handling. Harness (`PathfindUnforcedMoves`: the agent takes native's open-fixture
  path for a move without a ForcedPath): (a) override route, the carrier ends blind and the target drifts 0.8 m on that tick: one carrier,
  force-finish disposition, Move unchanged afterwards, no strike, Standard unspent, the player's newer ground order owns the Move slot; (b) a
  native-accepted click whose carrier ends blind with a visible stretch beyond: the same. The accepted R1-F10 retarget (native-accepted click in
  the corner world) still strikes.

### 13.2 Ownership and custody

- **R14-F4 (correction).** `CommitAcceptedProvisional` stages both actors' manual targets once before the transfer
  (MountedCombatController.cs:2524-2531) and every later decision uses the staged values; the deferred effects are owned by their FLAGS
  (`FirstTickProposal.EffectsOutstanding`, :1570; the sweep keeps a request until its flags clear, :1599; registration from the flags, :1821);
  the first application is contained like the retries, and both Holds are written to the staged actors. Harness: a one-shot target read fault
  immediately after a successful transfer: the new generation stays accepted, the request stays retained from its flags with 0 listed
  effects, the retry clears only the retired target (control) and preserves a later same-target reassignment.
- **R11-F8 (evidence correction).** The harness splices the production custody: `PatchBridge.World`, `Owner`, `CombatFor` and `Pairs`,
  `MountedWorldService.Pairs` and the relationship's ownership members (`CommitOwnership`, `CompleteOwnershipAttempt`, `RefreshOwnership`,
  `RefreshRetiredOwnership`) over the real Domain `MountedPairRegistry` with the production `HasRetainedPairCommands`, and routes native Run
  through the production `InternalRunPostfix`. The intervening retry fails on a target READ, so the diagnostic list is empty while the clear is
  owed. Observed production behaviour: a dismount detaches (does not retire) the owner while the clear is owed, so custody still returns the
  pair; after the clear settles the owner retires and custody returns none (the roster entry stays). The same-target command on the original
  horse survives the retry; the control clears the old target and ownership settles. The controller's own dismount view is still the harness's
  `SimulateDismountForHarness`.

### 13.3 Lifecycle

- **R12-F4 (correction; the production sequence is executed).** The teardown order is extracted into `MountedServiceTeardownSequence`
  (Integration/MountedServiceTeardownSequence.cs): `BeginDisable` (SetEnabled(false): drain outside the fences, readiness, load fence,
  HandleModDisable), `RetryWhileDisabled` (UpdateCore's per-frame drain), `Unload` (Dispose) and `ModDisable` (HandleModDisable: drain,
  readiness, charge drain, cleanup, second drain). CompositionRoot (:240-263, :404-405, :458-488; adapters :508-533) and
  MountedLifecycleSubscriber.HandleModDisable delegate to it with the same services. `InterruptOwnedCommand` now retains the carrier cleanup
  even when the cancellation's own stop throws (`try { command.Interrupt(); } finally { RetainCarrierCleanup(command); }`): work created by the
  cancellation keeps its owner (the new case failed before this). Harness (`R12-F4/R14-F5 (round 15, production teardown sequence)`): deferred
  target clear, unfinished carrier, already-steering successor (path, owner, cursor and stops unchanged, no StopMoving) and a
  cancellation-created carrier stop, each through the real sequence with the controller and world drain: refusal with hooks retained, the
  UpdateCore retry, eventual `Ready` with hooks removed. Not executed offline: the Harmony unpatch, the UMM callbacks, the real
  `DrainForTeardown` wait, the relationship's other readiness terms and the Shield release (stand-ins; their binding is checked by the lifecycle
  contract's IL checks and Validate-Source).
- **R14-F5 (correction).** `MountedServiceTeardownSequence.Unload` checks `LoadInFlight` first: an unload during an owned load neither waits,
  drains nor cancels; Dispose logs and throws (Main.OnUnload reports false) and the root, hooks, observers and obligations stay. Harness:
  unload during the load with a healthy engine: `RefusedLoad`, zero drains and cleanups, target unchanged, hooks retained; after the load the
  same sequence settles.

### 13.4 Persistence and archive readers

- **R11-F1 (evidence correction).** The harness splices the production `PairedActivationPersistence` members (`CaptureParticipation`,
  `RestoreParticipation`, which rebinds the activation to the current turn, sets `partnerContext` from the saved partner turn and copies the
  restored allocation into it, and the actor capture helper). The archive participation is the production capture of the ACTIVE pair (Split
  false, current boundary; the grant identity is the activation's own; no substituted actor or grant ids); restoration follows the production
  order (`RestorePersistence`, then `RestoreParticipation`) and the click runs on the restored participation, whose `PairedMovementContext` is
  the restored partner turn (a new object). Recorded: original and restored pair, actor, activation, turn, round and grant identities; straight
  1.2/0.6 m (partner step field 0.6 m, grant 0.324 m, 0.3 m route admitted), turning 0.45/0.42426 m (grant 1.09974 m, 1.085 m admitted; the former
  single value gives 1.074 m), historical schema-3 (source 3 -> 4, 1.25 m), malformed (codec Invalid, nothing restored). Stand-ins: the native
  turn field copy and the participation discard reset (harness-labelled).
- **R13-F2 (correction).** `ReadCurrentRemovalArchive` and `ValidateCurrentRemovalArchive` (Diagnostics/RuntimePersistenceRemovalScenario.CurrentArchive.cs)
  require `MountedArchiveData.Schema` for the selected writer, source and normalized schema (a genuine historical schema-3 archive is read by its
  explicit reader and refused as not that writer's readback); the observation's source schema comes from the read result. The migration/resave
  (`Chunk7PersistenceScenario.Schema2`, two writer sites), `Schema1`, `Schema2Derivative`, `Chunk7ProgressionScenario`,
  `Chunk7WorldScenarioEngine` and `LoadRefusal` guards compare with `MountedArchiveData.Schema`; `CurrentMigration` derives `loadedSourceSchema`
  from its own read. The PowerShell combat evidence reader (`scripts/runtime/Chunk7CombatPersistenceEvidence.ps1`) accepts schema 3 or 4 with
  version-specific exact field sets (schema 4 requires `StepTravel` with exact, unique, finite rows covering every allocation; schema 3 must not
  carry it), derives the source schema from the recorded archive, and covers the Mounted Shield case through the same archive reader;
  `CurrentRemovalEvidence.ps1`, `PersistenceSaveFixtures.ps1` and `Chunk7LoadRefusalFixtures.ps1` accept the current version strictly. Reader
  tests (metered by the developer): current removal archive 49/0, current removal evidence reader 69/0, combat persistence evidence 41, combat
  reader 103 and observation 199 (0 failures; Mounted Shield schema-4 and schema-3 lines, 10 refusals, schema-4 complete artifacts), current
  migration native contract 59/0. Not run: `Test-Chunk7Schema2Resave.ps1`, `Test-Sprint6ShieldReaders.ps1`; readers outside the named set
  (capital arrival, owned pairs, assisted/ordinary fixtures, six-pair, the UPG-01 snapshot check) still expect schema 3 and were not changed.
- **R13-F1 (evidence).** `Chunk7PersistenceTests.RunStepTravelControls` is called by the attack-path harness (part of the focused gate), so the
  candidate log prints the valid two-allocation round trip, the decode refusal after removing one of two rows, the encode refusal, the schema-3
  historical read and the future-version control (`R13-F1 (round 15) the step-travel codec controls above ran on the candidate`).

### 13.5 Validation of this round (metered, on source commit 0bcb235a) and residual

Build-Local 32.7 s (DLL sha256 33b4072b88adb05ecf08db7c2b55ebcdb622f536f77393d767db188779c225c4, MVID 08f12895-05ab-4c40-b5d8-59e1ffe49645);
attack-path harness 532/0 (3.1 s); components 1,545/0; native contract 72/0; lifecycle contract 106/0; the focused selection
(`Test-MmrTbApproachFocused.ps1`, 16 children, 28.9 s: presentation 239/0, Mounted Shield 114/0, Archery 54/0, loader and UMM 0.31.1/0.33.0
bindings pass); persistence data 56 + Chunk7 106/0; Validate-Source 153/0. A discrimination run with the R13-F5 cap, the R14-F3 classification
and the R13-F3 early resolution disabled failed exactly those three round-15 cases (travel 65 mm against 43.9 mm left; the step request refused
behind the Swift; two carriers after the drift) and was reverted. Not run: Test-Tiers, any game.

Residual: offline evidence only (nativeProof=false); N02/N03 remain the owner's playtest. The R14-F1, R14-F2 and R12-F2 cases were not run
against the round-14 code (by inspection the round-14 sampler took only the endpoint sample on the oblique chord, the second speed read was
consumed by the click, and the shortened-stop search had no interior candidate). The step endpoint bound keeps 0.1 mm beyond native's 50 mm
completion distance and may end a step up to 0.1 mm short of a lawful position. The R11-F1 and R12-F4 cases keep the stand-ins named above.

## 14. Round 16 (owner authorization 2026-11-28a; owner amendment revision 1 unchanged)

Authority: owner instruction 2026-11-28a (`docs/missions/mmr-split/owner-authorization-2026-11-28a.md`, sha256
`4bf2995dc4124d63e479725d1cea77e0b0601cec4c86535bef559f39c713f442`). It resumes the round-15 stop to cap 18. OWNER AMENDMENT 1 (revision 1,
sha256 `aa3ab2f5...`) remains the selected amendment and is not replaced or strengthened; the accepted native baseline (R13-F4) is not
reopened. One correction pass covers all seven open findings. Three in-session developer agents worked in separate local worktrees (movement
tick; ownership and teardown; schema-4 readers). The lead inspected each production path and merged the branches. All evidence below is offline
(nativeProof=false); none of it is gameplay.

### 14.1 The executable current tick (R13-F5, R15-F1, R15-F2, R15-F3)

Invariant (owner, section 3): a replacement never commits on a stop that a later adapter adjustment prevents; the returned duration, the
waypoint native selects, endpoint behavior and the debit agree.

- **One production simulation of the installed tick.** `PairedAttackClickProbe.SimulateTick` returns the waypoint native selects at a given
  duration, skipping included (a follow-precomputed, non-last waypoint closer than m_Speed x that duration is skipped), the combat steering
  shift at MaxSpeed x the duration, and the endpoint completion (final plane passed, or within 0.05 m) only when the selected waypoint is the
  path's last. It serves the first-tick decision's waypoint candidates, its interior-stop search, and the step bound.
- **Step bound before the decision.** `MountedMovementStateAdapter.TickDelegated` resolves a step tick's permitted duration (the frame delta
  within the allocation's `Remaining`) to the longest duration whose settled stop keeps physical step travel within the remainder
  (`StepExecutableTick` / `StepExecutableDuration`, replacing the cursor-based `StepEndpointCap`). The gate receives that executable tick and the
  physical remainder (`IMountedFirstTickGate.Decide` gains `stepTravelLeft`); a candidate whose settled travel exceeds the remainder is not
  admitted. After a commit the approved duration is returned and debited unchanged (an alteration would be reported as
  `approvedTickAltered`; none occurs). A step's native-counter finality is judged for the tick actually executed.
- **Route check on every final debit.** The final ordinary tick and the step whose native counter becomes final now run the common
  `EvaluateRemainingRoute` check before their executable-stop decision (`final-ordinary-tick-` / `final-step-counter-route-arrival-not-admitted`),
  as the larger ordinary grant and the non-final step already did. The restricted single-move first tick keeps its executable-stop admission:
  its only movement is this tick's stop under the single-action restriction.

Connected cases through the real `TickDelegated` and the connected scheduler:

| Case | Result |
|---|---|
| Later step tick, reviewer's multi-skip polyline, 0.245 m left | returned 0.0133278 s (permitted 0.0136111 s); native selects interior waypoint #2; settled stop (0.198, 0.192), travel 0.169635 m, no snap; physical 1.279 -> 1.448635 m, native counter 0.762 -> 0.88195 m (round 15: snap, 1.579 m) |
| Interior corner (0,0) -> (0.30,0) -> (0.12,0.05), 0.10 m left | full 0.0055556 s returned; interior waypoint #1; stop (0.175, 0.075), 0.100 m; physical 1.424 -> 1.524 m; then native force-finish, no strike (round 15: no travel) |
| Provisional final-step click displaced to 65 mm, 43.9 mm left, sight only near the endpoint | refused before effects (`route-beyond-current-grant`, 0.065 > 0.0439); returned 0; both counters 1.4801 m unchanged; generation, manual target and both Holds unchanged; no strike |
| Affordable 40 mm endpoint snap | committed (`final-step-counter`), 0.0044444 s, stop on the endpoint, both counters 1.4801 -> 1.5201 m, one strike |
| Blind 2 mm stripe 35 mm before a visible endpoint 0.13 m away, 9 m/s, 1/60 s | refused before movement under the 0.14 m grant (final ordinary tick) and the 0.16 m grant (ordinary branch); visible-route control commits on the endpoint and strikes once under both; lawful shortened stop (0.035, 0.035) commits and strikes once under both |
| Same stripe, step whose counter becomes final vs step whose physical reservation binds | both refused before movement, counters 1.383375 m unchanged; visible controls commit and strike once |

The round-15 65 mm / 70 mm cases still pass. Discrimination: with round-15 behavior restored locally, the six new movement cases failed.
Limits: the multi-skip and corner geometries are injected into the agent's path (the engine stand-in); the 0.1 mm back-off applies at the
searched boundary; unreadable or non-combat steering gives a step no executable movement (conservative).

### 14.2 Native-accepted approach termination (R13-F3)

`MountedPairAttackCommand.EndIfNativeTurnBasedApproachEnded` ends both supported ordinary entries (override route and native-accepted click)
on a live carrier whose issued approach has ended, before the target-drift re-path. "Issued" means the exact carrier acquired its path while
it owned the mount's Move slot: either the agent held a Path other than the one recorded at issue (`NoteCarrierIssued` /
`ObserveCarrierPath`), or a request was seen in flight for that carrier (`WantsToMove` with no Path; 2.1.7b exposes no `RequestedPath`
getter) and later delivered, whatever the Path object (A* pools Path objects). The route-bound carrier also counts its displacement. A carrier
still awaiting its first path keeps the existing handling. Charge, automatic, real-time and provisional orders are unchanged; an
already-legal strike still strikes.

| Case | Result |
|---|---|
| Native-accepted click; carrier acquires a path and moves 0.188 m; path cleared while the carrier is unfinished; target drifts 0.8 m on the same frame | 1 carrier; native force-finish disposition; mount Move 0.0333 s kept; 0 strikes; rider Standard unspent; the player's ground order (through production `CompleteGroundCommandAdmission`) then moves the mount 0.5 m on its own path |
| Same, delivered Path is the pooled object held at issue | path acquired; 1 carrier; same disposition |
| Pending-first-path control (request in flight at the drift) | not acquired; no disposition; the existing re-path serves the order |

### 14.3 Successor preservation through production dismount cleanup (R12-F4)

Under `CleanupTrigger.ModDisabled` only (mod disable and unload), the pair yields a mount Move command it does not own:
- `MountedCombatController.HandleDismounting` calls `CancelCore(..., modDisableYieldsSuccessor: true)`. It releases the admitted rider-turn
  ground order's admission, owner and accounting without interrupting it (`ReleaseRiderTurnGroundMovementForModDisable`), and cancels mount
  movement through `KingmakerMountedPairRuntime.CancelMountMovement(CleanupTrigger)`, which keeps the non-owned successor and still interrupts
  any other `IsMoveUnit` command. (Without this, the cancellation interrupted the successor before the restoration ran; native `InterruptMove`
  interrupts every `IsMoveUnit` command.)
- `KingmakerMountedPairRuntime.RestoreMovementAuthority` consults `PreservesMountSuccessor` before stopping anything: a live non-owned mount
  Move command receives neither `InterruptMove` nor the mount view's `StopMoving`. Leases, rider placement beside the mount and the rider's own
  stops are unchanged.
- Ownership (`MountCommandOwned`, bound by the relationship): the combat owner's `OwnsMountMotionCommand` (exact paired native commands and
  carriers, door/carried/recovery moves, retained carrier cleanups) or the stick movement's bound or retained command. The admitted ground
  order is native's own command (ClickGroundHandler's `UnitMoveTo`, rerouted to the mount), so it is never counted as the pair's.
- Every other trigger, the player's ordinary dismount (`Manual`) and update-failure cleanup (`Exception`) included, still stops both actors.

Test path: spliced production `MountedServiceTeardownSequence`, `MountedLifecycleSubscriber.HandleModDisable` and its steps,
`MountedWorldService.Visit`/`SettleOutstandingPairCleanup`, `GameMountedRelationshipService.Dismount` and its ownership members, the real Domain
`MountedRelationshipCoordinator` and `MountedPairRegistry`, the runtime restoration and cancellation members, and the controller's
`HandleDismounting`, `Cancel`/`CancelCore` and retained-cleanup drain. Substituted: engine `InterruptMove`/`StopMoving`, the agent,
`Translocate`, lease acquisition, presentation attachment, Shield release and Harmony unpatch.

| Case | Result |
|---|---|
| Untracked steering successor (Path (0.45,0) -> (-0.05,0), cursor 1) | save-fence disable RefusedSaveOrOwners (0 drains), load-fence unload RefusedLoad, disable Ready (leases released, rider placed, AI restored), unload Ready (hooks removed); command, Path id and contents, owner, cursor, 0 interrupts and 0 stops unchanged at every step |
| Ground-routed successor (it is `activeRiderTurnGroundMove` before the first request) | same verdicts; the controller releases its tracking at disable (no retained pair command, readiness unaffected); command, path, owner, cursor and stops unchanged throughout |
| Failed mount stop in the restoration | RefusedResidue; enabled and hooks kept; recovery then Ready, unload Ready |
| Cancellation-created carrier stop | RefusedResidue; retried; unload Ready, hooks removed |
| Manual dismount control | the successor is interrupted (ordinary dismount unchanged) |

Retry ownership, stated plainly: on a refused attempt the registry owner retires (owners 1 -> 0, because registry teardown readiness does not
include the Faulted relationship). The retry is carried by the world roster, which still lists the pair, and by the Faulted coordinator's
movement-authority residue; the next request revisits the pair (`Cleanup` -> `CleanupOwner` -> `Dismount`), re-runs the restoration and settles.
Discrimination: with the fixes disabled, exactly the pooled-path, untracked-successor and ground-routed-successor cases failed. Limits:
re-enable after the release was not exercised; the real `TryAdmitGroundCommand`/`RouteGroundCommand` are stood in for by their admitted
outcome; native `IsMoveUnit` on a player `UnitMoveTo` is assumed set by TickApproaching, as modelled.

### 14.4 Schema-4 consumers (R13-F2)

The readers that consume this candidate's output share one version definition (`scripts/runtime/Chunk7PersistenceEvidence.ps1`:
`Get-KmcChunk7CurrentWriterSchema` 4, `Get-KmcChunk7PreviousWriterSchema` 3, `Assert-KmcChunk7WriterArchive` with exact versioned field sets).
Concepts kept distinct:
- the observed historical input keeps its own version (schema-1 `inputSchema` 1; schema-2 `inputSchema` and `loadedSourceSchema` 2);
- the normalized graph and every writer-output field (`nativeWrite.sourceSchema`, the written graph, `loadedArchive`/`migratedArchive`) equal
  the producer's `nativeSchema`, its build's writer;
- schema 4 requires `StepTravel` with exact, unique, finite rows covering every movement allocation; schema 3 refuses it and is accepted only as
  the previous writer's self-consistent evidence;
- a parent-child relationship requires parent writer = parent write = child writer.

Routes updated: the current-format migration child and its parent verifier (and the runner-side qualification of that parent), the owned and
legacy schema-1 migrations, the schema-2 migration projection (the codec's single-value `StepTravel` for writer 4), the owner-seed checkpoint
start and candidate writer fields, the ordinary and inherited persistence dispatch, and the capital arrival/cold, repeated-world, six-pair
persistence, rider-fall and world-scenario Manual readers. Readers of frozen or historical inputs (Finalize2 upgrade, stock mammoth,
progression, assisted, bootstrap and ordinary-acquisition fixtures) are unchanged.

New focused-gate child `scripts/chunk7/Test-Chunk7CurrentWriterReaders.ps1`. It compiles the candidate's `MountedArchiveCodec`, binds the
reader constant to `MountedArchiveData.Schema` and `SelectedWriterSchema` (4), re-encodes the synthetic fixtures with the production writer
and drives them through `Assert-KmcChunk7PersistenceObservation` and `Assert-KmcChunk7OwnerSeedCheckpointColdSource`: 89 pass / 0 fail, including
a schema-4 resave and cold child for two current-migration families through the dispatcher and parent verifier, schema-1 and schema-2
historical inputs migrated to schema-4 output, six protected ordinary/inherited current-output cases, schema-3 controls for all ten families,
and 67 refusals (missing, null or extra `StepTravel` fields, malformed rows, wrong-version graphs, historical relabelling, mismatched
parent-child versions). Every observation is labelled offline (`nativeInvoked=false`).

Other reader suites against the changed readers (metered): Mounted Shield readers 220/0; schema-2 resave 41/0; persistence evidence 41/0;
combat persistence evidence 103/0 and observation 199/0; schema-1 persistence 103/0; owned schema-1 evidence 56/0; repeated world 220/0.
Pre-existing failures, not caused by this round:
- owned schema-2 input 40/1 (`$f2Consumer` request-shape facade gap from 3a7f8a84; the same 40/1 at base 6410d150);
- capital arrival 162/3 (frozen Batch196-198 native evidence absent from the lab);
- owned two-pair reader 1,429/52, all 52 `Default-off native Charge refusal differs` in `Chunk7RealtimeEvidence.ps1:108`. That reader, its fixture
  JSON and the suite script are unchanged by this branch.
The six-pair suites stop at start-up on a missing frozen runtime-evidence file. Limits: no schema-4 gate cases for the capital,
repeated-world, six-pair and rider-fall families (their fixtures are suite-local); the runner-side parent qualification has no offline test.

### 14.5 PR-2 / PR-4 lifecycle composition

Recorded in `docs/missions/mmr-split/PR-2-PR-4-lifecycle-composition.md`: disable runs PR-2's safe pre-drain, readiness, load fence and
mod-disable cleanup, then PR-4's Mounted Shield release, selection rollback, disabled state, repair stop and remaining services. Enable and
failure cleanup stay as PR-4 has them; the per-frame retry and unload stay as PR-2 has them. A local probe of that ordering passed 23/0. This
round's R12-F4 changes sit below CompositionRoot, MountedServiceTeardownSequence and MountedLifecycleSubscriber, so the mapping is unaffected.

### 14.6 Validation (metered) and records note

Per stream, by the developers: movement harness 546/0, native contract 74/0, Validate-Source 153/0, Release build OK; ownership harness 525/0,
lifecycle contract 108/0, components 1,545/0, Validate-Source 153/0, Release build OK; schema child 89/0 and the reader suites above. On the
merged source (83d3fa93): attack-path harness, all 554 checks pass including the 22 round-16 cases. The candidate's focused gate (17 children
with the new reader child) is recorded in the developer report and the ledger excerpt. Not run: Test-Tiers Full, any game.

Records note: the cherry-pick of the ownership branch onto this branch left conflict markers in the harness template in commit 66079b32 (a
lead tooling error: a relative path resolved outside the worktree). 83d3fa93 removes them, keeping both added blocks; the stray empty file the
error created in the main checkout was deleted. No history was rewritten.

## 15. Round 17 (owner authorization 2026-11-28a; owner amendment revision 1 unchanged)

Round 16 (candidate `bb537828`) verified R12-F4, R13-F5, R15-F1, R15-F2 and R15-F3. This round corrects the two findings still open (R13-F2,
R13-F3) and the five new ones (R16-F1..F5) in one pass, by the same three in-session developers in separate local worktrees, merged by the lead
after inspection. All evidence is offline (nativeProof=false).

### 15.1 Durations end to end in the first-tick decision (R16-F4), immediate strike before the destination cost (R16-F2), the step interval above zero (R16-F3)

- **R16-F4.** The decision works in the adapter's own float duration. `IMountedFirstTickGate.Decide` receives the permitted duration
  (`allowedTick`), the MaxSpeed captured for this tick and the steering facts read once in this tick (`MountedSteeringFacts`: heading, combat
  angular speed, agent speed m_Speed, follow-precomputed, force mode, in-combat; `MountedMovementStateAdapter.ReadSteeringFacts`). It returns
  `approvedTick`. `EvaluateFirstTickNative`'s candidates are durations (`Result.Duration`), and the adapter returns the approved duration
  unchanged; no metres-to-time reconstruction remains. The decision reads no speed or steering input itself (one read per tick, shared with
  the step bound). Unreadable steering or speed refuses any moving commit. Restricted tick, MaxSpeed 9, agent speed 8, interior waypoint at
  0.1112f m on a bent path, sight only at the final stop:
  - at 0.0139f s native keeps the waypoint (threshold 0.1112 m); the decision predicts the blind interior stop and refuses before any effect
    or debit (generation, target and Hold unchanged);
  - at the adjacent 0.0140f s native skips it; predicted and executed waypoint (#2, end), stop (0.1112, 0.06), duration and debit (0.014 s)
    agree; one strike.
- **R16-F2.** In the non-final branch, once `EvaluateRemainingRoute` has proven the live route and arrival geometry (the R15-F3 order is kept),
  the immediate strike within the executable tick is tested before the full-destination cost (`RouteWithinGrant`). The displaced 65 mm step
  (43.9 mm left on both counters, pose blind, sight open within 20 mm of the endpoint and at 14 mm of travel) strikes once from the shortened
  stop (-0.008, 0) after 0.00155556 s; both balances 1.4801 -> 1.4941 m. The all-blind 65 mm case keeps its refusal.
- **R16-F3.** `StepExecutableDuration` resolves the interval between zero and its last bad sample by bisection, then backs off 0.1 mm and
  re-checks against the selected segment, endpoint completion and the physical remainder. Later step tick 50.6 mm from the end with 8.9 mm left
  at 9 m/s: 4.444e-5 s, 0.4 mm unsnapped, 50.2 mm from the end; physical 1.5151 -> 1.5155 m, native counter 0.762 -> 0.7624 m. Inside the
  completion radius (45 mm), every positive tick would overspend: 0 returned.

Discrimination: with round-16 behavior restored the three new cases fail. Limits: the R16-F4 and R16-F3 geometries are injected into the
agent's path; the agreement holds to the extent the engine stand-in matches the installed rule; the agent's path and cursor are still read
separately by the step bound and by the decision (no speed input is).

### 15.2 Exact-carrier movement fact (R13-F3) and steering successors outside the Move slot (R16-F1)

- **R13-F3.** Approach termination no longer depends on the rider seeing the path. At its debit, `MountedMovementStateAdapter.TickDelegated`
  records that the mount's Move-slot command received a positive returned tick (`Domain/MountedCarrierMovementLedger`, weakly keyed by the
  command object). `MountedPairAttackCommand.CarrierAcquiredPath` reads that record, so a path delivered, used and lost between rider ticks
  still ends the issued approach before drift can re-path. A carrier with no positive tick and only an outstanding first request keeps
  waiting; the strike-entitlement check is unchanged. Rider-first harness, path cleared before the rider's first observation (0 observations),
  and the same with a pooled Path reused and no pending frame: 1 carrier, mount Move 0.0167 s kept, 0 strikes, Standard unspent, the admitted
  ground order then moves the mount 0.5 m. Pending-request control: not acquired, re-path.
- **R16-F1.** Under `ModDisabled`, `KingmakerMountedPairRuntime.MountSuccessor` (used by `PreservesMountSuccessor`/`RestoreMovementAuthority`
  and by `CancelMountMovement(trigger)`) preserves a live unowned command that steers the mount: the Move-slot command, or an unowned
  approaching command in another slot, judged by the exact-carrier cleanup's own reading (`MountedCarrierCleanup.ApproachSteers`, now shared).
  The pair's own command types always count as owned. A Standard command promoted after the exact carrier's removal (Path (0.45,0) ->
  (-5.55,0), cursor 1) keeps its command, Path identity and contents, owner and cursor, with 0 interruptions and 0 stops, through a save-fence
  refusal, a load-fence refusal, disable Ready and unload Ready. Owned-command cleanup and Manual dismount are unchanged.

Discrimination: with the ledger term removed and the successor reading reduced to the Move slot, exactly the two unobserved R13-F3 cases (2
carriers) and the promoted Standard case (interrupted, disable refused) fail. Harness stand-in change: unforced moves in the older harness world
now hold a straight-line agent path while moving, as native does. Limits: the ledger relies on native moving the mount only for its Move-slot
command while a carrier is live; approach steering is read as "unstarted and not close" (the existing cleanup's reading).

### 15.3 The remaining current-write readers (R13-F2) and the world writer capability (R16-F5)

- **R16-F5.** `Chunk7WorldScenarioEngine` records `capability.nativeWriterSchema` as the selected writer
  (`NativeMountedSaveFormat.SelectedWriterSchema`), and the owned schema-1 scenario records its own source save's writer the same way. The
  capability readers (world, owned pairs, six-pair stress) accept only the current (4) or previous (3) writer. The third-Horse and owner-seed
  Manual readers require the advertised capability to equal the Manual output's `sourceSchema` and archive version.
- **R13-F2.** The remaining current-write leaves use the shared writer rule: the rider-fall post-fall archive on save and cold
  (`Assert-KmcFinalize6PostFallArchive`), the small-fixture and stock-Mammoth Manual archive and `sourceSchema`, the progression write and its
  source qualification, the Manual-derived output version, the ordinary-acquisition autosave (its `StepTravel` member bound to the version),
  the bootstrap and assisted metadata, and the UPG-01 resave. A sweep of `scripts/runtime` leaves no reader that requires schema 3 for current
  output. The remaining literals are evidence-protocol versions, schema-2 historical inputs, or Finalize2 version relations in pinned upgrade
  evidence.
- **Gate child** `Test-Chunk7CurrentWriterReaders.ps1` adds:
  - rider-fall save and cold through the dispatcher: schema 4 and the schema-3 control accepted; missing `StepTravel`, an extra field and both
    wrong-version pairings refused;
  - the fixture Manual leaf, shared by small-fixture and stock-Mammoth;
  - owner-seed Manual capability/output 4/4 and 3/3 accepted, 3/4 and 4/3 refused;
  - leaf-level offline cases (each leaf called directly with codec-written graphs): the progression write (`Assert-KmcProgressionWrite`),
    the fixture Manual write binding shared by stock-Mammoth and small-fixture (`Assert-KmcChunk7FixtureManualWrite`) and the third-Horse capability
    cross-check (`Assert-KmcChunk7ManualWriterCapability`): schema 4 and the schema-3 control accepted; missing `StepTravel` and both wrong-version pairings
    refused (capability 3/4 and 4/3 refused).
  - Result: 125 PASS / 0 FAIL (89 expected refusals), all offline (`nativeInvoked=false`).
- **Suites:** components 1,545/0; Finalize6 readers 76/0; small fixture 78/0; progression 101/0; bootstrap inventory 151/0; Manual-derived
  118/0; ordinary archive 19/0.
- **Limits:** not run were the owned two-pair suite (timed out at 150 s in round 16), the stock-Mammoth suites, the assisted-fixture archive
  suite and the six-pair suites (missing frozen files).

### 15.4 Validation

Merged harness (e48956ed, before the schema commits): TOTAL 547/0. After the reader refactor in the last schema commit, the lead re-ran the
small-fixture evidence suite (78/0) and the world evidence suite (437/0). The candidate's focused gate is recorded in the developer report and
the ledger excerpt. Not run: Test-Tiers Full, any game.

## 16. Round 18 (owner authorization 2026-11-28a; owner amendment revision 1 unchanged; the last authorized PR-2 review)

Round 17 (candidate `12441f6a`) verified R13-F3, R16-F2, R16-F4 and R16-F5. This round corrects the seven findings still open: R13-F2,
R16-F1, R16-F3 and R17-F1..F4. The same three in-session developers worked in separate local worktrees, and the lead inspected and merged
their branches. All evidence is offline (nativeProof=false).

**Correction to section 15.3.** Section 15.3 overstated the round-17 sweep: schema-3 literals that read current output remained.
- Producers that record the version of a graph they decoded record the normalized version, which is 4 in this candidate even for a genuine
  schema-3 input: bootstrap, assisted cold, Manual seed, nonempty Manual-derived, acquired Manual, owner-seed world and restored starts,
  six-pair checkpoint source and third-Horse cold.
- Finalize2's resave and consumer checks, the ordinary autosave's observed and on-disk versions, and the UPG-01 resave's on-disk format were
  not bound either.
- Round 18 corrects these. The schema-3 literals that remain are historical schema-1/2 inputs, the pinned Finalize2 bridge producer (schema 3),
  and protocol or evidence versions.

### 16.1 Movement (R16-F3, R17-F2)

- **R16-F3.** The step-duration search never backs off out of a verified interval. A 0.1 mm margin back-off that would leave the interval is
  replaced by the interval's midpoint and re-checked; otherwise the verified sample itself is used (`InsideVerified`). A duration is executable
  only when it settles within the step remainder and moves the mount at least 0.01 mm (`Executable`, `StepMinimumDisplacementMetres`: a
  hundredth of the 1 mm sampling resolution), so a step ends promptly instead of creeping. Zero is returned only when no executable positive
  duration was verified. Later step tick, 8.9 mm left, 9 m/s:
  - 50.15 mm from the end: 2.778e-6 s, 0.025 mm unsnapped, physical 1.5151 -> 1.515125 m, native counter 0.762 -> 0.762025 m;
  - 50.6 mm: 0.4 mm;
  - 45 mm: 0;
  - round-15 65 mm case: 2 later frames, 0.100003 mm extra travel (inside the 0.1 mm margin), then native force-finish, no strike.
- **R17-F2.** The first-tick search judges every candidate at its native settled stop (`SimulateTick`), including durations whose shift carries
  the mount beyond a retained interior waypoint (no snap back on an interior segment; the cursor advances) and the full permitted duration.
  Restricted 0.0139 s tick, collinear waypoint at 111.2 mm, agent speed 8, MaxSpeed 9:
  - sight 115-121 mm: strikes once from (0.115, 0) after 0.0127778 s; debit equals the approved duration; cursor 2;
  - blind control: refused before any effect.
- **Changed expectation:** the round-8 "short waypoint at 0.05 m" case now commits at its native stop beyond the waypoint, (0.12, 0); its
  former refusal was the R17-F2 defect.
- **Discrimination:** with round-17 behavior restored, the new cases and both round-8 short-waypoint cases fail.

### 16.2 Ownership (R17-F1, R16-F1)

- **R17-F1.** On entry, before any decision or native denial, `MountedMovementStateAdapter.TickDelegated` records that the agent holds a
  delivered Path for the mount's Move-slot command (`MountedCarrierMovementLedger.RecordDelivered`). `CarrierAcquiredPath` reads this delivery
  fact with the positive-tick fact. A path delivered and then lost on a denied zero-duration first tick, before the rider samples it, still
  ends the issued approach before drift; an outstanding request with no Path keeps waiting. Harness (rider-first, first tick denied): 0 rider
  observations, delivery recorded, no positive tick, 1 carrier, zero debit, no strike, Standard unspent; the admitted ground order then moves the
  mount 0.5 m. Without the delivery term, 2 carriers.
- **R16-F1.** Under `ModDisabled` the successor is decided by ownership, not proximity. With any live command on the mount that the pair does
  not own, `CancelMountMovement(trigger)` and `RestoreMovementAuthority` never call native `InterruptMove` (which interrupts every `IsMoveUnit`
  command); they interrupt only the pair's own movement commands (`InterruptOwnedMountCommands`). The mount view is not stopped while an unowned
  command holds the Move slot, carries `IsMoveUnit`, or is still approaching (`MountSuccessor`). The exact-carrier cleanup likewise keeps an
  unstarted unowned `IsMoveUnit` command's motion. A promoted Standard command whose target enters reach before its next native action tick
  keeps its command, `IsMoveUnit`, Path (identity and contents), owner and cursor, with 0 interruptions and 0 stops, through the fence
  refusals, disable and unload. Owned cleanup and Manual dismount are unchanged. Discrimination: without the delivery term and the
  `IsMoveUnit` readings, exactly the two new cases fail.

### 16.3 Persistence evidence (R13-F2, R17-F3, R17-F4)

A producer-driven audit traced every schema/version field recorded by the C# Diagnostics producers to its dispatched reader.
- **Normalized graph versions** (a graph decoded by the reading build carries that build's writer: 4 here, 3 in earlier builds) pass through one
  shared leaf, `Assert-KmcChunk7NormalizedGraphVersion` (4 or 3; refuses 2, 5 and non-integers). This covers bootstrap, assisted cold, Manual
  seed, Manual-derived, acquired Manual, owner-seed world and restored starts (the checkpoint start must also equal `nativeSchema`), six-pair
  checkpoint source and third-Horse cold. These observations never carry the input version.
- **Ordinary autosave (R17-F3):** the observed `schema` (from `archive.SourceSchema`) must equal the parsed ZIP member's `SchemaVersion`.
- **UPG-01 (R17-F4):** the reader reads the `kmc-mounted-state` member from the hash-verified resave. The member and the reported snapshot must
  both pass the exact versioned shape check (`StepTravel` for 4) and carry the same version.
- **Finalize2:** a same-candidate producer's resaves may carry the current writer; the consumer must read exactly the version of its producer's
  resaves. The declared bridge remains the pinned schema-3 producer, and the pinned historical input checks are unchanged.

Evidence in the focused gate:
- current-writer reader child 139/0: bootstrap through its reader (normalized 4 and the earlier-build 3 accepted; 2 and 5 refused), the
  normalized leaf, UPG-01 current and historical resaves accepted and three crossed cases refused with matching hash, length and pair ids;
- new child `chunk7\Test-Chunk7OrdinaryArchive.ps1` 23/0: 3/3 and 4/4 accepted, both crossings refused with the digest unchanged;
- new child `Test-Finalize2UpgradeReaders.ps1 -SkipRetainedBridge` 77/0: same-candidate producer and consumer accepted, crossings refused,
  schema-3 producer/consumer and synthetic bridge cases kept. The skipped section reads the frozen r05 run's lab receipts (missing here) and pins
  that bridge's own source tree, so it cannot run on any other candidate.

Other suites: bootstrap 151/0, Manual seed 70/0, Manual-derived 118/0, persistence save fixtures 687/0.

Limits:
- assisted cold, Manual seed, Manual-derived, acquired Manual, owner-seed world, six-pair checkpoint and third-Horse cold have schema-4
  coverage at the shared leaf only;
- the acquired-Manual suite timed out at 90 s (156 pass, no failure printed);
- the assisted-cold and six-pair checkpoint suites cannot run in this lab.

### 16.4 Validation

See the developer report and the ledger excerpt for the candidate's focused gate (19 children). After the last schema commit, the lead re-ran the owned two-pair reader suite (205 s): 1,429 pass / 52 fail. The result is identical to round 16, and all 52 failures are the unchanged `Chunk7RealtimeEvidence.ps1:108` default-off Charge check, so the restored-start edits introduced none. Not run: Test-Tiers Full, any game.

## 17. Round 19 (owner authorization 2026-11-28b; owner amendment revision 1 unchanged)

Prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825 and owner authorization
2026-11-28b (`docs/missions/mmr-split/owner-authorization-2026-11-28b.md`, sha256 6256ad14a1bc7a5ddabc374f6d2466f110a911a95a7ecc59e136bd409eddae43).
Round 18 (candidate `1703bd53`) verified R16-F1, R16-F3, R17-F2, R17-F3 and R17-F4. This round corrects the seven open findings: R13-F2, R17-F1
and R18-F1..F5. Four in-session developers worked in separate local worktrees: carrier issuance (R17-F1 with R18-F2), the step search (R18-F1),
the shared archive decode/compare boundary (R18-F3 with R18-F4) and producer-shaped observations (R13-F2 with R18-F5). The lead inspected and
merged their branches and asked for one follow-up (the route-bound forced path, 17.1). All evidence is offline (nativeProof=false).

**Kinds of finding.** R18-F1 and R18-F2 are production defects. R17-F1 was filed as an evidence gap; the installed code shows its route is
reachable, so it is corrected as a production defect (17.1). R13-F2 is an evidence gap in the readers' test data. R18-F3..F5 are evidence-reader
defects: a reader could certify contents it never checked. None of the seven is an observed gameplay failure, and none concerns corruption of
the save bytes the product writes. Native observations remain assigned to the owner's integrated-alpha playtest.

**Records corrections.**
- Section 16.3 said the assisted-cold suite "cannot run in this lab". The cause was a compile break in its harness template: round 13
  (`044841ba`) made the producer read `MountedArchiveData.Schema`, which the template's facade lacked. The facade now defines it from the `src/`
  constant (no assertion changed), and the composed assisted suite runs: 232/0 (scenario 101, reader 131).
- Commit `5b29eb5f` on the carrier branch holds only a file rename (a failed `git add`) and does not build by itself; `cb389ced` carries its
  content. It is preserved, not rewritten.
- The R16-F3 figure that round 18 verified (50.15 mm: 2.778e-6 s, 0.025 mm) changes with the R18-F1 correction (17.2); the R16-F3 properties
  still hold.

### 17.1 Exact-carrier issuance and delivery (R17-F1, R18-F2)

**Installed facts (read-only IL, Assembly-CSharp 2.1.7b, MVID 07fa1e4d-8618-41b3-9b8d-faa17d3b26f7).**
- `UnitMovementAgent.CanMoveInTurnBased` (060018A9): the mount is not the current unit, so the product's prefix returning false (paired activation
  with `IsCommandsPreventMovement`, `AnimationManager.IsPreventingMovement` or `!IsReallyMoving`) leads to the denial branch. Outside force mode and
  cutscene control it calls `CompleteMovement()` unless the Move-slot command is `DontInterruptInTurnBasedMode`; the product's carrier
  `UnitMoveTo` is not. `CompleteMovement` ends in `Stop()`, which clears `Path` and `RequestedPath`. So the R17-F1 route clears a delivered path
  before `TickDelegated` runs: a production defect, not a rebuttal case.
- `PathTo(UnitCommand command, ...)` (060018A3) carries the exact issuing command; the request is `m_RequestedPath` (0400118E).
- `OnPathComplete(Path p)` (060018B9) acts only when `p` is the outstanding request; it then either delivers (`set_Path(p)`, `SetWaypoint(1)`) or
  calls `OnPathNotFound`. `set_Path`/`set_RequestedPath` claim their path, so A* cannot hand back the object the agent holds.
- `FollowPrecomputedPath(Path p, float)` (060018B6) sets `RequestedPath` and calls `OnPathComplete` synchronously, with no `PathTo`. Its only
  caller is `UnitCommand.TickApproaching` (060027A6), which passes a fresh copy of the ticking command's `ForcedPath`.

**Correction.** One per-carrier record (`Domain/MountedCarrierApproachLedger`) replaces the round-17/18 flags. It is written only by
`Integration/MountedCarrierPathObserver`, behind observation-only `PatchExact` hooks on `PathTo` (prefix/postfix), `OnPathComplete`
(prefix/postfix) and `FollowPrecomputedPath` (prefix), plus a postfix on the existing `TickApproaching` patch that scopes the exact ticking
command. The hooks are filtered to agents with a registered carrier (one weak-table lookup) and are installed and removed with every other
patch.
- A request is recorded for the exact command `PathTo` carries (a new `m_RequestedPath` object after the call), or, for a forced path, for the
  innermost `TickApproaching` command in scope. It is accepted only for a carrier registered to that same agent.
- A delivery is recorded only when `p` was that carrier's outstanding request and the agent's `Path` is `p` after native returns.
- Phases: AwaitingFirstRequest (admitted, no request of its own), RequestPending, RequestUndelivered (not found, replaced or stopped before
  delivery), Delivered (pooled reuse included: identity is taken at delivery), EndedByNative (delivered, then cleared or replaced by native).
- `CarrierAcquiredPath` reads the carrier's own delivery (or, unchanged, the route-bound displacement criterion). The round-18 entry marker in
  `TickDelegated`, the Move-slot positive-tick fact and the rider-sampled path baseline are removed. Movement is credited to a carrier only when
  the moving path is the one delivered to it (diagnostic; not an acquisition criterion).
- Unchanged: strike entitlement, the newer-input rules, the OWNER AMENDMENT 1 terminal disposition, save and teardown behavior.

**Harness corrections.** `AgentMove` no longer skips the movement hook when the test-only `PathOwner` differs from the carrier (it is now only an
observation). `PathTo`, `OnPathComplete`, `FollowPrecomputedPath` and the `CanMoveInTurnBased` denial are modeled from the IL above and call the
production hooks. Not modeled: A* timing beyond same-tick or next-approach-tick delivery, `RepathNeeded`/tile handler conditions, cutscene
control, and `MountMovementPrefix`'s own wrapper (the harness calls the real `TryOverrideMountTurnMovement` and maps false to the native branch).

**Cases (connected harness, rider-first).**
- R17-F1, path-requested carrier: first path delivered between rider observations (0 observations). With each guard active on the first tick:
  the real `TryOverrideMountTurnMovement` returns false, the modeled denial clears Path and request, phase EndedByNative, delivery recorded,
  target drifts 0.8 m, 1 carrier, installed force-finish disposition, Move 0 -> 0 s, Standard 0 -> 0, 0 strikes; the admitted ground order then
  moves the mount 0.5 m. Unguarded control: the hook moves the mount 0.075 m (0.01667 s), path kept.
- R17-F1, route-bound carrier (forced path): the same with the guard: 1 carrier, force-finish disposition (entry=override-route), nothing spent,
  successor 0.5 m. Adapter zero-tick variant: the existing first-tick decision refuses (`no-executable-movement`), the order ends with nothing
  spent, 1 carrier. Control: a predecessor's scoped forced path on the same agent is not attributed to the carrier.
- R18-F2: a predecessor path is moving while the new carrier holds the Move slot with its own first request pending. The movement hook runs
  before the carrier's first path instruction and the denial clears the old path, in three variants (adapter zero tick, guard before the adapter,
  predecessor moves first). In each the carrier stays RequestUndelivered with no delivery, is not ended, re-requests and receives its own path,
  moves along it (0.819 m / 0.819 m / 0.793 m, credited) and strikes once; 1 carrier. The predecessor's 0.15 m tick is not credited to it.
- Kept: delivery/use/loss between observations, pooled path with and without a pending frame, first tick denied, pending request, and the
  already-legal strike controls, now through the hooks.
- Discrimination: with round-18 logic restored, both R17-F1 guard cases issue 2 carriers and the two R18-F2 adapter/predecessor variants end
  before the carrier's own path. Without the forced-path prefix, the route-bound guard case issues 2 carriers.

Remaining limits: `ForcePath` (UnitMoveAlongPath, ability movement) is never attributed; the product's carriers do not use it. A scope entry left
by a throwing native `TickApproaching` is trimmed later; attribution always uses the innermost entry. The hooks have not been observed in game.

### 17.2 Step-search classification (R18-F1)

`PairedAttackClickProbe.ClassifyStep` reports why a sample fails, from the existing evaluator: TooLong when the tick does not settle within the
remainder (`StepSettlementAdmits`, with the 0.1 mm completion margin), TooShort when it settles but moves less than 0.01 mm
(`StepMinimumDisplacementMetres`); `Executable` is exactly `ClassifyStep == Executable`. Bisection lowers the upper bound on TooLong and raises the
lower bound on TooShort or Executable. The predicate is not assumed monotonic: a TooShort sample above a verified one is treated as an upper bound.
The back-off stays inside [first verified, last verified], and the returned float duration is re-checked through `SimulateTick` and `Executable`;
zero is returned only when nothing executable was verified. Same 40 samples, same floor and margin, no new tolerance.

Connected later step, 9 m/s, 8.9 mm of step left (physical / native balance deltas):

| Gap | Duration | Unsnapped travel | Distance to end | Balances | Disposition |
|---|---|---|---|---|---|
| 50.112 mm (new) | 1.25300176e-6 s | 0.01128 mm | 50.10073 mm | +0.011325 / +0.011265 mm | next tick 0, native force-finish, no strike |
| 50.15 mm | 4.34061258e-6 s | 0.039063 mm | 50.11094 mm | +0.039101 / +0.039041 mm | one more 0.0105 mm tick, then 0, force-finish |
| 50.6 mm | 5.277851e-5 s | 0.475004 mm | 50.12499 mm | +0.475049 / +0.474989 mm | one more 0.0191 mm tick, then 0, force-finish |
| 45 mm | 0 | 0 | 45 mm | 0 / 0 | ended at once |

Each balance delta matches that tick's own movement within 1e-6 m. Discrimination: with the round-18 search restored, only the 50.112 mm case
fails (returns 0). A legal interval that no bisection sample lands in can still be lost, as the owner instruction allows.

### 17.3 Archive members decoded by the product codec (R18-F3, R18-F4)

Shared helpers in `scripts/runtime/Chunk7PersistenceEvidence.ps1`:
- `Read-KmcChunk7MountedArchiveMember`: exact SHA-256 and length; a ZIP with exactly one bounded `kmc-mounted-state` member read as strict UTF-8;
  the file re-hashed after reading; the member decoded by the candidate's `MountedArchiveCodec.Decode` (compiled from `src/`, the mechanism the
  current-writer test already used), which refuses duplicate JSON names before anything is parsed loosely. It returns the actual source schema
  and the normalized graph (re-encoded by the product `Encode`).
- `Assert-KmcChunk7ArchiveMemberSnapshot`: the snapshot's exact versioned field set, its version against the member's actual source schema
  (separately), then every field of the decoded graph against the snapshot. The only normalizations are version 3 (version number, no
  StepTravel) and numeric value equality.

UPG-01 (`Assert-KmcUpgradeResaveEvidence`): the member is read first, then area, campaign, the restored pair, its slot rows and independent step
travel are checked on the member, then the full comparison. New child `chunk7\Test-Chunk7UpgradeResaveMember.ps1` 22/0: current 4/4 exploration
and combat (step travel 0.25 written while MetresStepped is 0) and historical 3/3 accepted; refused with matching hash, length and pair ids: a
valid same-version member for another area (4 and 3), campaign or pair, different step travel, a different slot row, GameTimeTicks alone,
duplicate SchemaVersion, duplicate StepTravel, schema-3 bytes under a schema-4 snapshot, schema 4 without StepTravel, schema 3 with StepTravel,
schema 5, plain text, a ZIP without the member and a ZIP with two. A control shows `ConvertFrom-Json` collapses the duplicate SchemaVersion (the
R18-F4 bug).

Finalize2: the producer reads both retained resaves' members after their hash checks; each must carry the restored pair, area, campaign and the
expected slot rows and equal its snapshot in full, and both must have the same source schema. The consumer reads both selected inputs, requires
each to be its producer's write (hash, length), to equal that write's snapshot and to carry the kept or removed rows. The cold observation's
`sourceSchema` is the consumer's normalized graph version (`archiveData.SchemaVersion`); it must equal the format read from the bytes (the
bridge build normalizes to 3 and must have written 3). The opaque `kept`/`removed` payloads are replaced by versioned ZIPs; schema-4 members come
from the production serializer. `Test-Finalize2UpgradeReaders.ps1 -SkipRetainedBridge` 88/0: 3/3 and 4/4 through the same-candidate producer and
consumer; refused: plain text, schema-3 bytes reported as 4, schema 4 without StepTravel, another area, different kept rows, and the crossed
consumer versions. The pinned bridge identities and the skipped frozen-r05 section are unchanged.

Limits: no real UPG-01 or Finalize2 runtime evidence exists in this lab. The rule that UPG-01 slot rows belong to the restored rider or mount comes
from the Finalize2 rows and has not met a real UPG-01 save.

### 17.4 Producer-shaped observations and same-process versions (R13-F2, R18-F5)

**Hook identity.** `NativeArchiveRestorationProbe` patches `typeof(UnitCombatState)` token 0600939D and records the reflected declaring type,
name, token and module MVID. In the installed module that token is `Kingmaker.Controllers.Combat.UnitCombatState.OnNewRound` (MVID 07fa1e4d...),
matching `Test-AssemblyContracts.ps1` and `MountedPatchController`. `Kingmaker.UnitLogic.UnitCombatState` does not exist and the real type has no
`NewRound`; the probe has reflected the real names since it was introduced (`0c9ca30e`). The bootstrap and Manual-seed readers and the synthetic
bootstrap fixture (also the base of the Manual-seed and assisted fixtures) now carry the real identity; the old name survives only as a refusal.
Not changed (bounded): the Manual-derived and Medium/Cumulative suites already replace the top-level hook with the real identity when they load
their fixtures; nested copies in those fixture files are compared only with each other and are not validated.

**R18-F5.** Manual-derived: the normalized graph version must equal the same process's Manual write (`nativeWrite.schema`). Pre-owned owner seed:
`ownerMadeEmptyArchive.schemaVersion` must equal the same process's advertised `capability.nativeWriterSchema`. The input file's own version stays
independent (a schema-3 input decoded by the current writer is a 4/4 record).

**New child `chunk7\Test-Chunk7ProducerObservations.ps1` 51/0.** Hook rows are built the way the probe builds them (tokens resolved in the
installed module; the product hooks' declaring type from `src/`, their tokens synthetic because no product DLL is loaded); archive rows come from
the candidate codec decoding a schema-3 empty graph (source 3, graph 4), filled field by field as the producers fill them.
- Through the complete dispatched readers, accepted: bootstrap (schema-3 input normalized to 4), Manual seed, Manual-derived with a non-missing
  archive (paid and existing Horse, graph 4 with write 4), assisted cold over the capture emitted by the actual assisted scenario source compiled
  with its controlled native facades (its hook rows are grafted, producer-shaped, because the facade probe emits none), and the pre-owned owner
  seed (4/4); plus the earlier-build 3/3 controls.
- Refused in each of the four hook readers: method `NewRound`, type `Kingmaker.UnitLogic.UnitCombatState`, token 0600939E, Prepare's token on the
  round hook, a foreign module, a substituted declaring type, and graph versions 2, 5 and the string 4. Refused in Manual-derived and owner seed:
  both crossings (3 beside 4, 4 beside 3), changing only the normalized graph field.

Other suites: bootstrap 151/0, Manual seed 70/0, Manual-derived 118/0, current-writer readers 139/0, persistence save fixtures 687/0, assisted
cold 232/0.

### 17.5 Per-finding evidence record

| Finding | Production or complete-reader entry exercised | Input | Asserted result | Offline substitution | Candidate-bound evidence |
|---|---|---|---|---|---|
| R17-F1 | `TryOverrideMountTurnMovement`, the observer hooks, `CarrierAcquiredPath`, `TickApproach` | modeled delivered path (requested and forced), guard on first tick, 0.8 m drift | 1 carrier, force-finish, nothing spent, successor moves | native denial, `PathTo`/`OnPathComplete`/`FollowPrecomputedPath` modeled from IL | attack-path harness child of the focused gate; native contract pins |
| R18-F2 | same | predecessor path moving, new carrier pending, denial clears it | carrier gets its own path, 1 strike, 1 carrier | same | same |
| R18-F1 | `StepExecutableDuration`/`ClassifyStep` via `TickDelegated` | 50.112, 50.15, 50.6, 45 mm gaps at 9 m/s, 8.9 mm left | positive step meeting floor and margin; 45 mm ends at once | installed tick simulated by the product's own `SimulateTick` | attack-path harness child |
| R18-F3 | `Finalize2UpgradeEvidence` producer and consumer | generated versioned ZIP resaves (production serializer for 4) | 3/3 and 4/4 accepted; listed crossings refused | no native replay | `Test-Finalize2UpgradeReaders.ps1 -SkipRetainedBridge` child |
| R18-F4 | `Assert-KmcUpgradeResaveEvidence` | generated ZIP resaves | full member/snapshot comparison; listed refusals | generated fixtures only | `chunk7\Test-Chunk7UpgradeResaveMember.ps1` child |
| R13-F2 | bootstrap, Manual-seed, Manual-derived and assisted cold readers | producer-shaped observations (installed tokens, candidate codec) | current observations accepted; wrong hook/version refused | product hook tokens synthetic; assisted hook rows grafted | `chunk7\Test-Chunk7ProducerObservations.ps1` child |
| R18-F5 | Manual-derived and owner-seed world readers | same | 3/3 and 4/4 accepted; both crossings refused | same | same child |

### 17.6 Validation

See the developer report and the ledger excerpt for the candidate's focused gate (21 children). After the last merge (`cd1bd115`) the lead re-ran the owned two-pair reader suite, which reads the edited owner-seed binding (264.6 s): 1,429 pass / 52 fail, the same failure set as round 18 (all 52 the unchanged `Chunk7RealtimeEvidence.ps1:108` default-off Charge check). Not run: Test-Tiers Full, the Medium/Cumulative suites, any game.

## 18. Round 20 (owner authorization 2026-11-28b; owner amendment revision 1 unchanged)

Prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825 and owner authorization
2026-11-28b. Round 19 (candidate `078d28ee`) verified R17-F1, R18-F1, R18-F3, R18-F4 and R18-F5. This round corrects R13-F2, R18-F2 and
R19-F1..F5 with the same four in-session developers; the lead inspected and merged their branches. All evidence is offline (nativeProof=false).
Kinds: R18-F2, R19-F1, R19-F2 and R19-F5 are production defects; R13-F2 is an evidence gap in the readers' test data; R19-F3 and R19-F4 are
evidence-reader defects. None is an observed gameplay failure or concerns corruption of written save bytes.

### 18.1 First-tick decision and approach end by the carrier's own delivery (R18-F2), provisional settlement (R19-F2), issuer scope (R19-F5)

- **R18-F2.** `EvaluateFirstTickDecision` keeps the independently legal in-place check first. After it, a moving decision is made only when the
  gate carrier's ledger phase is Delivered (the agent steers the carrier's own delivered path). In any other phase (a predecessor's path, with
  matching or differing waypoints; the first request not yet issued or delivered) the decision returns `MountedFirstTickVerdict.Defer`: the
  proposal stays Pending, nothing is decided, debited or refused, and the adapter zeroes the tick (`mountMove=first-tick-deferred`), so native's
  denial clears the other path. `CarrierAcquiredPath` is now `HasDelivery(carrier)` only: the displacement criterion is dropped (forced paths
  are attributed to their issuer since round 19), so a predecessor's steering or stopped path can neither acquire nor end the approach.
  Cases (horse-first, provisional replacement over a prior selection and Hold, predecessor waypoints matching and differing): carrier issued in
  AwaitingFirstRequest with 0 requests; at the hook 1 deferral, proposal Pending, Move 0 s, 0 m; native denial clears the path; generation 0,
  prior target and Hold kept; then the carrier's own forced path is delivered (1 request), the decision commits, it moves along its own delivery,
  1 strike, 1 carrier. Discrimination: round-19 behavior commits on the predecessor's path (matching: generation 0 -> 2, target and Hold
  changed, 0.0167 s debited, 0.17 m) or refuses permanently (differing: `agent-path-not-carrier`, 0 strikes). The displacement removal has no
  case of its own (gated route-bound carriers cannot be displaced by a predecessor now); the lifecycle contract checks it.
- **R19-F2.** Before the accepted-order disposition and the drift re-path, `EndIfProvisionalApproachEnded` refuses a provisional order through
  the existing `RefuseFirstTickProposal` path when its carrier's own delivery is EndedByNative, the agent has no path or request, and no strike
  is admissible now. The pre-delivery wait is unchanged. Case (rider-first, own forced path delivered, guard on the first delivered tick, target
  drifts 0.8 m): proposal refused (`native-ended-first-approach`), 1 carrier, order ended, prior generation, target and Hold kept, Move 0 s,
  Standard 0, 0 strikes, successor ground order moves 0.15 m. Discrimination: round-19 behavior issues 2 carriers.
- **R19-F5.** Harmony12 has no finalizer. Scope entries hold the command by `WeakReference` with the frame they opened in; opening a scope
  discards entries from an earlier frame (`TickApproaching` never spans frames, so such an entry is a scope whose body threw) and collected
  ones; an active outer scope is from the current frame and is never cleared (the count-32 clear is removed); a postfix ends its own scope and
  any thrown scope nested in it. `MountedServiceTeardownSequence.ModDisable` releases all scopes (unload goes through it). Case: a throwing
  top-level approach, then balanced unrelated and nested approaches keep their exact issuers; the failed command is collected; 40 nested scopes
  keep every outer issuer; disable leaves 0 scopes. Discrimination: round-19 semantics retain the failed command across teardown.

### 18.2 Representable stop on every positive later-step return (R19-F1)

`ClassifyStep` also treats a settled (single-precision) displacement above the physical remainder as too long; every positive return of the
later-step search (permitted full duration, scan back-off, verified scan sample, bisection result) must be Executable at its representable
stop (floor, physical remainder, completion margin); a failed scan drops into the existing classified bisection; zero when nothing is verified.
Cases at X = 256 m, endpoint 125 mm ahead, 9 m/s, native counter 0.762 m: 0.005007 mm and 0.020027 mm left -> 0, no movement, both balances
unchanged, ended by native denial; positive control 0.040054 mm left -> 4.45048e-6 s, stop 256.000031 (0.030518 mm, one position spacing),
physical 1.52396 -> 1.52399051 m, native 0.762 -> 0.7620401 m, ended without a strike. The 50.6, 50.15, 50.112 and 45 mm values are unchanged.
Discrimination: round-19 code returns 5.5631e-7 s with no movement (native counter advanced) and 2.22524e-6 s moving 0.030518 mm past the
1.524 m limit.

### 18.3 Production byte semantics and complete UPG-01 slot rows (R19-F3, R19-F4)

- **R19-F3.** `Read-KmcChunk7MountedArchiveMember` now reads the bounded member bytes, requires their count to equal the declared size, and
  decodes them with strict `UTF8Encoding(false, true).GetString`, as `NativeMountedSaveStorage.Read` does, before the product codec. A UTF-16LE
  member with a BOM is refused ("not valid UTF-8"); a UTF-8 BOM is kept as U+FEFF and refused by the product codec, as in the product (probed).
  Through UPG-01 and Finalize2 (producer and consumer), with matching descriptors: UTF-8 positives accepted, UTF-16LE-BOM and UTF-8-BOM refused.
- **R19-F4.** UPG-01 no longer restricts slot rows to the restored rider and mount: `MountedPersistenceService.World` captures every authoring
  unit's rows and `MountedArchiveData.ValidateSlots` admits any valid actor, so the member's complete rows must equal the reported rows. A
  one-pair resave with another player character's placement row is accepted (schemas 4 and 3); dropping, relabelling or changing that row in
  the observation is refused. Finalize2 keeps its own kept/removed expectations.
- Counts: UPG-01 member child 30/0 (23 refusals), Finalize2 readers 92/0, current-writer readers 139/0.

### 18.4 Hook rows from the built candidate and the installed game in every copy (R13-F2)

`chunk7\Test-Chunk7ProducerObservations.ps1` now requires the built `bin\Release\KingmakerMountedCombat.dll` (no synthetic fallback) and reflects
the product hooks the probes patch (`NativeCombatActorPersistence.RestoreActor` 060006A3 and `RestoreDebt` 0600069F, and the Manual save probe's
`MountedPersistenceService.RecordCompletedSave` 06000395) at the MVID of the build being checked: in the round-20 gate receipt that is c6638f82-3c9e-4908-8ee7-23df98f16629 (the HOOK rows in its log); the developer's local runs used the round-19 build 56df16b1 (correction, R20-F4); the native rows (`TurnController.Prepare`
06000C3C, `UnitCombatState.OnNewRound` 0600939D, `SaveManager.SaveRoutine` 06008029, `SaveManager.PrepareSave` 06008025) come from the installed
module 07fa1e4d. The same rows replace every hook array in the outer record, the source record and each copied observation, and every positive is
scanned for any impossible or fixture identity. The Manual-seed and Manual-derived readers now validate the source copies' hook rows themselves
(one shared `Assert-KmcChunk7RestorationHookRows`), not only copy equality. The nested copies in `ManualDerivedPaidFixture.json` and
`ManualDerivedExistingFixture.json` are corrected to the real identity (no hash pin depends on them). Child 57/0 (12 positives, 45 refusals):
bootstrap, Manual seed, both non-missing Manual-derived cases, assisted cold (emitted capture) and the owner seed accepted; five agreeing-copy
controls carrying the impossible round hook refused by the identity check. Suites: Manual seed 70/0, Manual-derived 118/0; lead re-run of the
consumers of the corrected fixtures and reader: Cumulative evidence 87/0, Cumulative DTO 28/0, Medium acquisition 31 compiled / 24 reader / 0,
Medium continuation 14/0, Manual-derived source 30/0.

### 18.5 Per-finding evidence record

| Finding | Entry exercised | Input | Asserted result | Offline substitution | Candidate-bound evidence |
|---|---|---|---|---|---|
| R18-F2 | `TickDelegated` -> `EvaluateFirstTickDecision`, `CarrierAcquiredPath`, observer hooks | predecessor path (matching / differing), carrier with 0 requests | Defer, nothing spent, prior input kept; then own path, 1 strike, 1 carrier | native denial and path boundaries modeled from IL | attack-path harness child |
| R19-F2 | `EndIfProvisionalApproachEnded` -> `RefuseFirstTickProposal` | provisional carrier delivered, guard, 0.8 m drift | refused, 1 carrier, prior input kept, zero cost | same | same |
| R19-F5 | `TickApproaching` prefix/postfix, `FollowPrecomputedPath` prefix, `ModDisable` | throwing, unrelated and nested approaches | exact issuers, failed command released, 0 scopes after disable | Harmony exception flow modeled by the harness | same; lifecycle contract |
| R19-F1 | `StepExecutableDuration`/`ClassifyStep` via `TickDelegated` | X = 256 m, 0.005 / 0.020 / 0.040 mm left | 0 for no representable move; control moves one spacing within balance | product `SimulateTick` | same |
| R19-F3 | `Read-KmcChunk7MountedArchiveMember` via UPG-01 and Finalize2 | same graph as UTF-8, UTF-16LE-BOM, UTF-8-BOM | UTF-8 accepted; both BOM forms refused | generated ZIPs | UPG-01 member and Finalize2 children |
| R19-F4 | `Assert-KmcUpgradeResaveEvidence` | one-pair resave with another character's row | accepted when matched; dropped/relabelled/changed refused | generated ZIPs | UPG-01 member child |
| R13-F2 | bootstrap, Manual-seed, Manual-derived, assisted cold, owner-seed readers | observations with built-candidate and installed hook rows in every copy | accepted; agreeing impossible copies refused | none for identities (built DLL, installed module) | producer observations child |

### 18.6 Validation

See the developer report and the ledger excerpt for the candidate's focused gate. Not run: Test-Tiers Full, any game.

## 19. Round 21 (owner authorization 2026-11-28b; owner amendment revision 1 unchanged; the last authorized PR-2 review)

Prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825 and owner authorization
2026-11-28b. Round 20 (candidate `0c2f003a`) verified R13-F2, R18-F2, R19-F1, R19-F2, R19-F3 and R19-F4. This round corrects R19-F5, R20-F1,
R20-F2, R20-F3 and the optional R20-F4 (section 18.4's module ID, corrected in `362b1fe3`). Three in-session developers; the lead inspected and
merged their branches and read the installed `ForcedPath` constructor. All evidence is offline (nativeProof=false). Kinds: R19-F5 and R20-F1
are production defects; R20-F2 is an evidence gap; R20-F3 is an evidence-reader defect; R20-F4 is a records correction.

### 19.1 Forced-path issuer bound at the call site (R19-F5)

The installed `UnitCommand.TickApproaching` passes `FollowPrecomputedPath` a copy of the ticking command's own `ForcedPath`
(`new ForcedPath(new List<Vector3>(ForcedPath.vectorPath))`), and the installed `ForcedPath(List<Vector3>)` constructor (06003370,
Assembly-CSharp-firstpass) stores that list as `vectorPath` unchanged (lead read, metered). The `FollowPrecomputedPath` prefix now attributes
the request only through `ForcedPathIssuer(agent, p)`: the one live command, in a scope opened this frame, registered on that agent
(`MountedCarrierApproachLedger.IsAdmittedOn`), whose own `ForcedPath.vectorPath` equals `p.vectorPath` element by element. Two matching scoped
commands (identical routes) or none (a visualized path, another command's route) attribute nothing: with identical routes a thrown inner
command and the resumed outer command are indistinguishable at the call site, and innermost-matching would credit the wrong one. The weak,
frame-scoped stack, stale discard and teardown release are kept. Case: inner B throws inside outer A on one tracked agent; A resumes and
issues its forced path before its postfix: different routes give A 1 request and its delivery and B 0; identical routes give both 0 (control);
0 scopes after A's postfix. The round-20 nested, collection, 40-scope and teardown controls, and the R17-F1/R18-F2/R19-F2 cases, still pass.
Discrimination: round-20 attribution credits B in both. Lifecycle contract 113/0. Limit: an unattributed carrier with an identical route
inside a nested scope would defer its first tick; not seen natively.

### 19.2 Step search on the affordable-end branch (R20-F1)

`MountedMovementStateAdapter.StepExecutableTick` no longer returns "no bound" when the path end lies within the physical remainder; it runs
the same `StepExecutableDuration` search, so every positive return is Executable at the representable stop of the waypoint native selects
(0.01 mm floor, physical remainder, 0.1 mm completion margin). The native counter's own limit is already inside the permitted duration
(`Remaining`'s minimum); a native-limited duration whose stop rounds onto the origin is too short and returns 0. A snapped affordable
completion within the remainder is returned unchanged. Ticks with unsupported steering keep their previous result.

| Case (X = 256 m, 9 m/s) | Selected | Returned | Stop | Physical | Native | Disposition |
|---|---|---|---|---|---|---|
| A: interior waypoint X=256.3125, end (0.0625, 0.05) m from it, 80.039 mm away | #1 interior | 0.011099115 s | 99.88403 mm | 1.424008 -> 1.523892 m | 0.762 -> 0.861892 m | Cancelled, "validated approach expired", no strike, Standard 0 |
| B: straight 0.125 m, native counter 1.523995 m | end | 0 | unchanged | unchanged 0.762 | unchanged | native denial, force-finish |
| C: straight, end 0.08 m ahead (positive control) | end, snapped | 0.0111102266 s | on the end | 1.424008 -> 1.50399458 m | 0.762 -> 0.861992 m | force-finish, no strike |

Discrimination: round-20 code moves case A 100.0061 mm to physical 1.52401412 m (over the 1.524 m limit) and charges case B 5.5631e-7 s with
no movement. The earlier 50.x mm and R19-F1 cases are unchanged.

**End of the moving X = 256 m cases (disclosed).** Case A here and the R19-F1 positive control end through the product's target-drift re-path,
not native's force-finish: to place a case at X = 256 m the fixture moves horse, rider and target by the same 256 m offset after the order's
target snapshot, so the order's next approach tick sees the target displaced beyond `TargetRepathDistance` (0.75 m,
MountedPairAttackCommand.cs:191, :1856), `Repath` (:1976) re-validates the route (:2058), finds none within the remaining movement and ends the
order (:2069): Cancelled, "validated approach expired", movement used spent, no strike, Standard unspent (the OWNER AMENDMENT 1 terminal
disposition through a legitimate product path). The trigger is a fixture artifact; the harness now asserts this exact end. The no-move cases
and case C end through native's denial.

### 19.3 Same-build source graphs and product hook token bindings (R20-F2, R20-F3)

- **R20-F2.** The producer child builds every archive row of the same-build Manual-derived chain (outer record, Manual-seed source and its
  copy, the source cold inventory and its copy) from the candidate codec's normalized 4 of a schema-3 input. In the non-missing,
  same-candidate Manual-seed-sourced path the reader now requires the source and source-cold-inventory normalized versions to equal the
  record's own Manual writer. The earlier-writer 3/3 control keeps its own labelled earlier-build fixture identity (module 33333333..., its own
  product tokens), not the current DLL's.
- **R20-F3.** Within one row set, RestoreActor and RestoreDebt cannot share a token; across the same-candidate row sets
  (`Assert-KmcChunk7SameModuleHookTokens`) each (module, type, method) has one token and each (module, token) one method. Token values are not
  pinned, so historical modules keep their own.
- Product rows are reflected from the build being checked. In the round-21 gate receipt (`gate-focused-ba5fbed674b2-d43d449b6c4-a2f4999e993-20261128T151945883820Z.log`, log sha256 d72ea15e...) that is the round-21 build, MVID dd4aea93-59eb-4e9b-a869-e317c3d0bd9a (the HOOK rows of that log); the developer's local runs used the round-20 build c6638f82 (correction, R21-F3). Tokens: RestoreActor 060006A3, RestoreDebt 0600069F, RecordCompletedSave
  06000395. Child 66/0 (12 positives, 54 refusals), including: agreeing source copies downgraded to normalized 3 beside the current writer
  (4 refusals), RestoreActor given RestoreDebt's token in agreeing copies (3), RestoreActor given another same-module token (2). Suites: Manual
  seed 70/0, Manual-derived 118/0, Cumulative evidence 87/0, Medium acquisition 55/0, Medium continuation 14/0, Manual-derived source 30/0.

### 19.4 Validation

See the developer report and the ledger excerpt for the candidate's focused gate. Not run: Test-Tiers Full, any game.

## 20. Round 22 (owner authorization 2026-11-28c; owner amendment revision 1 unchanged)

Prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825 and owner authorization
2026-11-28c (`docs/missions/mmr-split/owner-authorization-2026-11-28c.md`, sha256 432b0066aeb0d67158946a5dfd79a1d7a38911ed576eadcbdffa9b4c5f7d6062).
Round 21 (candidate `ba5fbed6`) verified R20-F2, R20-F3 and R20-F4. This round corrects the four blockers R19-F5, R20-F1, R21-F1, R21-F2 and the
optional R21-F3 (section 19.3 now cites the round-21 receipt and build dd4aea93, `7a79efb4`). Per section 3 of the authorization, no claimed fix
keeps an exception to its expected behavior and no required case asserts a defective outcome: the round-21 identical-route "attribute nothing"
outcome and the unsupported-steering affordable-end exemption are removed. The lead inspected each production path and acceptance assertion,
asked for two follow-ups (the transpile proven on the real installed method; current-build hook bindings failing closed without the candidate
artifact) and ran the combined harness before the gate. All evidence is offline (nativeProof=false).

### 20.1 Forced-path issuer bound to the actual caller (R19-F5)

A Harmony12 transpiler on the existing `TickApproaching` patch (060027A6, `PatchExact`) replaces the single installed
`callvirt UnitMovementAgent.FollowPrecomputedPath` (060018B6) with `ldarg.0; call MountedCarrierPathObserver.FollowPrecomputedPathFrom(agent, p,
radius, caller)`. Installation fails closed unless the method holds exactly one call to 060018B6, as an unlabelled `callvirt` preceded by
`newobj ForcedPath(List<Vector3>); ldarg.0; call get_ApproachRadius`, and the helper's signature matches. The helper sets the issuer, calls
`agent.FollowPrecomputedPath(p, radius)` once with the original arguments inside its own try, restores the previous issuer in finally (no Harmony
finalizer needed; native exceptions propagate unchanged; nesting exact) and is the only writer besides teardown (`ModDisable` ->
`ReleaseForcedIssuer`). The `FollowPrecomputedPath` prefix records the request for that issuer only when it is admitted on that agent; an
unregistered issuer credits no one. Retired: the scope stack, `EnterApproach`/`ExitApproach` and the scope postfix, `CurrentIssuer`, route
equality (`ForcedPathIssuer`, `SameRoute`) and the frame-stale logic. `PathTo` and `OnPathComplete` observation are unchanged.

Native contract 87/0:
- the installed method has one such site;
- the transpiler throws for zero sites, two sites, or a different argument shape;
- applied through the installed Harmony12 (1.2.0.1 over HarmonyLib 2.3.6.0) to the real `TickApproaching`, it yields 234 instructions against
  233, one `ldarg.0; call FollowPrecomputedPathFrom`, no remaining call to 060018B6, and an identical opcode sequence elsewhere;
- unpatched afterwards with 0 owners.

The direct detached patch was refused at Harmony's detour into the live original ("ECall methods must be packaged into a system module"), so
the contract skips only that detour for this method, as `Test-GunslingerClickComposition.ps1` already does. The jump into the live original is
observable only in game. Lifecycle contract 113/0 checks the single writer and the retired members.

Cases (connected harness, through the helper):
- (1, 2) outer A and inner B admitted on one agent, B throws inside A's approach and is caught, then A issues its forced path: with different
  AND identical routes A gets 1 request and its delivery, B 0;
- (3) connected first-tick flow with a stale command throwing inside route-bound carrier A's approach, identical and different routes: 0
  deferrals, `committed:replacement:first-tick`, moved 0.17 m, 1 strike, 1 carrier;
- (4) an unregistered actual issuer U with a route identical to a stale admitted command S: S 0 requests, no delivery; U unrecorded;
- (5) a native exception propagates as the same object and leaves no issuer; the failed command is collected; nested calls keep exact issuers;
  `ModDisable` leaves none; the R17-F1, R18-F2, R19-F2, route-bound, pooled-path, pending and genuine-delivery cases pass.

Discrimination (round-21 code): identical routes give A 0 requests, and the first-tick flow defers (decision stays pending, 0 m, no strike);
the stale command receives the unregistered issuer's request and delivery.

Limit: if another mod's transpiler alters this call site, installation fails closed, which aborts the product's patch installation.

### 20.2 Explicit step-bound result (R20-F1)

`MountedMovementStateAdapter.StepExecutableTick` returns `StepBound`:
- **NoBoundApplies** only for a forced line, or when no physical step remainder applies (infinite);
- **Bounded** for a verified executable duration;
- **Unestablished** (0) when the displacement cannot be established: no readable path, speed or permitted duration; steering unreadable,
  not combat steering, or a negative or non-finite combat angular speed; the search finding no representable legal move; or a readable zero
  combat angular speed whose selected tick needs a non-zero turn.

The affordable end plays no part. Readable zero angular speed is used only when the selected tick's unit direction equals `MoveDirection`
exactly (the pinned native rule then turns by exactly 0 and `SimulateTick` computes the shift). `TickDelegated` handles each result
explicitly:
- **Bounded:** `deltaTime = min(deltaTime, executable)`;
- **Unestablished, an unknown result, an exception (caught, `fault=` detail) or no agent:** `deltaTime = 0`, so no debit, and native's denial
  ends the step on the next frame;
- **NoBoundApplies:** only `Advance`'s limits.

`Advance` never lengthens a step tick.

| Case (X = 256 m, 9 m/s) | Result | Returned | Settled | Physical | Native | Disposition |
|---|---|---|---|---|---|---|
| A readable interior, affordable end | Bounded | 0.011099115 s | 99.88403 mm | 1.424008 -> 1.523892 m | 0.762 -> 0.861892 m | fixture target-drift re-path (section 19.2), no strike |
| B readable, native counter nearly exhausted | Unestablished | 0 | 0 | unchanged | unchanged | native denial |
| C readable affordable snap | Bounded | 0.0111102266 s | on the end | 1.424008 -> 1.50399458 m | 0.762 -> 0.861992 m | native denial, no strike |
| A2 A geometry, steering unreadable | Unestablished | 0 | 0 | unchanged | unchanged | native denial |
| B2 B geometry, steering unreadable | Unestablished | 0 | 0 | unchanged | unchanged | native denial |
| A3 zero angular speed, aligned | Bounded | 0.011099115 s | 99.88403 mm | as A | as A | as A |
| A4 zero angular speed, 5.7 degrees off | Unestablished | 0 | 0 | unchanged | unchanged | native denial |

Discrimination (round-21 adapter): A2 and A3 move 100.0061 mm to physical 1.52401412 m, B2 charges 5.5631e-7 s with X unchanged, and A4 charges
0.0111102266 s through unverified steering. Native contract checks the return type.

### 20.3 Complete hook records bound to the candidate artifact (R21-F1)

`ConvertTo-KmcChunk7HookBindingRows` validates each row's shape (exactly one of `declaringType` for restoration rows or `type` for Manual-save
rows, scalar method/token/module, a MethodDef token, a canonical module GUID). `Assert-KmcChunk7SameModuleHookTokens` then requires one token per
(module, method) and one method per (module, token) across:
- **Manual seed:** its restoration rows, its cold-inventory copy and its `nativeSave` rows;
- **Manual-derived:** its own, source and source-cold-inventory restoration rows and the `nativeSave` rows.

That is the four restoration and three Manual-save rows. Trusted metadata comes from `Get-KmcChunk7CandidateProductHooks`: the built candidate
DLL is used only if its SHA-256 equals the record's `request.dllSha256` and its module MVID equals `request.dllMvid`. It reflects
`NativeCombatActorPersistence.RestoreActor`/`RestoreDebt` and the single one-parameter `MountedPersistenceService.RecordCompletedSave` from
exactly those bytes, and every current-module row must equal it.

A record whose chain reports the current writer (4: the seed's normalized graph; Manual-derived's own Manual write) must obtain that artifact
or is refused ("Current-build hook bindings require the candidate artifact"). A record whose chain reports the previous writer (3) keeps the
module-consistency checks only; there is no historical registry. The synthetic earlier-build control keeps module `33333333-...`, product
tokens 06001230/06001231 and one completion token 06001234 throughout source, copy and outer record (fixtures corrected from 0600A777). It is
labelled synthetic and is not presented as reflection of the current build or as native evidence.

Producer child 87/0: the round-22 gate receipt records 71 expected refusals and 16 other passes (correction, R22-F7; the developer's count of 72 was wrong). Accepted: the reflected current 4/4 records (Manual-derived paid and existing Horse; Manual
seed) and the coherent synthetic 3/3 records. Refused:
- differing RecordCompletedSave tokens for one method and module (synthetic and current);
- a uniform RestoreActor/RestoreDebt swap across agreeing copies (Manual-derived paid, existing Horse, Manual seed);
- a uniform completion-token change;
- the candidate SHA-256 under another MVID;
- current records with the artifact absent or stale (Manual seed, both Manual-derived cases);
- the existing collision, source-only and native-hook refusals are kept.

The gate build's bindings, as reflected in this round's receipt, are the authoritative values (the developer's local runs used the round-21
build dd4aea93).

### 20.4 Seed and cold-inventory normalized versions agree (R21-F2)

At the standalone Manual-seed boundary the reader validates the seed's normalized graph version and its cold inventory's and requires them to be
equal, on top of the existing same-DLL lineage and copy checks. The input files' source schemas stay independent. Through the complete reader:
coherent 3/3 (synthetic earlier build) and 4/4 (historical input 3 normalized to 4) accepted; 3/4 and 4/3 refused when only the seed's version
changes and both cold-inventory copies agree; the downstream Manual-derived writer checks are unchanged.

### 20.5 Validation

Suites (developer runs): Manual seed 70/0, Manual-derived 118/0, Cumulative evidence 87/0, Medium acquisition 55/0, Medium continuation 14/0,
Manual-derived source 30/0. Lead runs: combined harness on `162e1178` 581 connected/0; ordinary save descriptor reader 87/0 (another caller of
the changed readers). `Test-Chunk7SixthHireNativeReader.ps1` cannot run in this lab: it requires the frozen runtime evidence
`runtime-evidence/20261022-c7b-world184-b184s1-sixthhorse-manual/runtime-request.json`, which is absent, so it stops before any reader runs. It is
not counted as passing. See the developer report and the ledger excerpt for the candidate's focused gate. Not run: Test-Tiers Full, any game.

## 21. Round 23 (owner authorization 2026-11-28c; owner amendment revision 1 unchanged; the last authorized PR-2 review)

Prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825 and owner authorization
2026-11-28c. Round 22 (candidate `2a047295`) verified R19-F5, R20-F1, R21-F1, R21-F2 and R21-F3. This round corrects R22-F1..F6 and the optional
R22-F7 (section 20.3 now cites the receipt's 71 expected refusals, `37be3f8b`). No claimed fix keeps an exception or asserts a defective outcome.
All evidence is offline (nativeProof=false). Each round-22 gate log's own HOOK rows identify that build; new results here cite this round's
receipt.

### 21.1 Forced request recorded at native's assignment (R22-F1)

`FollowPrecomputedPathFrom` keeps a stack of active forced calls (agent, path, issuer, outer entry), pushed in its own try and restored in finally;
only it and teardown write it. The request is recorded where native installs it: the `OnPathComplete` prefix, once `p` is the agent's
`m_RequestedPath` on a tracked agent, finds the active forced call with that exact agent and path (`RecordForcedRequestAtAssignment`) and records
the request for its issuer if admitted on that agent; the postfix records the delivery under the existing rule. An outstanding request therefore
stays outstanding until native replaces it, and a forced call whose native body throws before the assignment records nothing. The separate
`FollowPrecomputedPath` prefix patch is removed, so no two mechanisms record one request. Case (connected rider-first provisional flow): B's
complete forced call runs inside carrier A's, after A's call and before A's assignment; identical and different routes: A 1 request, delivered,
moved along its own delivery; B 1 request, delivered, then EndedByNative; 0 deferrals, `committed:replacement:first-tick`, 0.17 m, 1 strike,
1 carrier. The nested control now also requires the outer delivery. Changed expectation: a forced call throwing before assignment records 0
requests (native never installed it). Discrimination: round-22 code leaves A RequestUndelivered and defers its first tick (0 m, no strike).

### 21.2 Exact zero-turn check per candidate and at first debit (R22-F2)

`PairedAttackClickProbe.TurnEstablished(tick, moveDirection, combatAngular)` is true for a positive finite angular speed and, at exactly zero,
only when the tick's unit direction equals `MoveDirection` component for component. `ClassifyStep`/`Executable` apply it to every candidate (a
moving unestablished candidate is too long, so the search keeps a shorter aligned duration or returns 0); `EvaluateFirstTickNative` applies it to
every candidate; the first-tick decision's final-step and shortened-strike branches accept a readable angular speed >= 0 and finite. Unreadable
steering and negative or non-finite speeds stay refused. Cases: the reviewer's aligned final-counter step at angular speed 0 commits (0.01511115
s, 0.136 m, both balances 1.383375 -> 1.519375 m, strike, identical to the 720 deg/s control); perpendicular at 0 and unreadable steering are
refused before any debit; the later-debit case (waypoints (0.045,0), (0.095,0.015), +X heading, 0.100 m left) returns 0.00499038 s, 44.92 mm onto
the aligned waypoint (native 0.762 -> 0.806913 m, physical 1.424 -> 1.4689219 m). Round-22 values unchanged. Discrimination: round-22 code refuses
the first debit (`agent-steering-unsupported`) and returns 0 on the later debit.

### 21.3 Manual readers (R22-F3..F6)

- **R22-F3.** `Assert-KmcChunk7ManualSaveHookRows` (exact three rows: the two pinned SaveManager hooks and RecordCompletedSave in the request's
  product module) runs on the outer save and on the supplied source save rows and their copy before the token comparison. Removing the source
  completion row, or moving it to a foreign module in both copies, is refused.
- **R22-F4.** The trusted metadata also reflects `MountedArchiveData.Schema` from the same verified bytes; a record identified with the artifact
  must report that writer throughout its same-build chain. All-3 records naming the candidate DLL (Manual seed; Manual-derived paid and existing
  Horse) are refused; the synthetic earlier-build 3/3 controls (no artifact) keep consistency checks only.
- **R22-F5.** A candidate artifact is explicit product bytes with provenance (`Read-KmcChunk7PackageCandidateArtifact` reads the bounded
  `KingmakerMountedCombat/KingmakerMountedCombat.dll` package member; `Read-KmcChunk7CandidateArtifactFile` a pinned DLL), passed as
  `-CandidateArtifact` to the Manual seed and Manual-derived readers; the script-scope path override is removed. `Invoke-KingmakerRuntimeScenario.ps1`
  reads its validated package's product member at both Manual call sites, checks its digest against `manifest.dllSha256` and passes it. With the
  package artifact the current 4/4 records are accepted; absent, stale and wrong-assembly artifacts are refused, and a stale explicit artifact is
  refused even with a valid local build. The runtime call site itself was edited and inspected but not executed (it needs a live run).
- **R22-F6.** Bytes are hashed on every acquisition; reflected metadata is reused only by content digest. Same path, length and timestamp with a
  changed byte: the old digest's record is refused, the new one accepted.
- Producer child 102/0 (20 positives, 82 refusals); Manual seed 70/0, Manual-derived 118/0, ordinary save descriptor 87/0, Medium acquisition
  55/0, Manual-derived source 30/0. The developer exceeded the metered target (about 7.5 minutes, mostly a slow first byte-storage version).

### 21.4 Validation

Lead: combined harness on `5cc83bf8` 587 connected/0. `Test-Chunk7SixthHireNativeReader.ps1` still cannot run here (frozen runtime evidence
absent). See the developer report and the ledger excerpt for the candidate's focused gate. Not run: Test-Tiers Full, any game.

## 22. Round 24 (owner authorization 2026-11-28d; owner amendment revision 1 unchanged)

Prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825 and owner authorization
2026-11-28d (`docs/missions/mmr-split/owner-authorization-2026-11-28d.md`, sha256 f0f72b6f98cb9426fa6e1d5f86ed50fa5334e56de091a4b5dd0fe1e29cd2f894).
Round 23 (candidate `ebd4913d`) verified R22-F3, R22-F4, R22-F6 and R22-F7. This round proposes closure of R22-F1, R22-F2, R22-F5, R23-F1, R23-F2
and R23-F3 in three coordinated corrections. All evidence is offline (nativeProof=false).

**Owner decision recorded (2026-11-28, during round 24).** The step developer read the installed IL before changing code and found that the
situation behind R22-F2 and the owner's required case 1 cannot arise in the installed game (22.2). The lead verified the key fact and put the
choice to the owner, who chose to match the installed engine. R22-F2 is therefore submitted as a correction of the product's model to the
installed rule plus IL-pinned evidence that the requested state is unreachable, with case 1 shown in both installed configurations. It is not
submitted as the requested shorter-duration demonstration.

### 22.1 Exact completing-request occurrence (R23-F2) and pending-request exception evidence (R22-F1)

`MountedCarrierApproachLedger.RecordRequest` gives each request a per-agent sequence number. The `OnPathComplete` prefix captures the completing
occurrence (`CaptureCompletion`: path, registered owner, sequence, the agent's delivery version, already-held flag) and passes it to its own
postfix through `__state` (now `object`). The postfix (`RecordCompletion(agent, capture, agent.Path)`) settles only that occurrence: the
owner's outstanding flag and the pending slot are released only if they still hold that sequence; the path counts as delivered if it is still
the agent's Path or a nested completion saw it installed; the owner becomes holder only if no newer delivery happened since the capture. A
newer pending request or holder is never cleared or overwritten, and the older request is never restored. The classification-only state is
removed.

- R23-F2 case: A and B admitted on one agent; inside A's completion (after native cleared A's request and installed A's path, before A's
  postfix) B's asynchronous PathTo passes its production observer. After A's postfix: A Delivered; B RequestPending with the agent's requested
  object exactly B's. After B's completion through the production hooks: B Delivered, A EndedByNative; `TickDelegated` returns 0.0166666675 s
  and credits movement to B only. Control: B's PathTo and completion both before A's postfix: B's newer holder kept; A delivered (seen
  installed), EndedByNative. Discrimination: round-23 code leaves A and B undelivered.
- R22-F1 evidence (no production change needed): an admitted carrier's asynchronous PathTo passes the production request observer (phase
  RequestPending, the agent's requested object exactly that request); a forced call then throws before assigning its path. After the throw:
  same requested object and phase; the exception propagated as the same object; the throwing issuer has 0 requests and no delivery; no
  forced-call context remains. The original request then completes through the production hooks and is delivered to the original carrier.
- Native contract 87/0; lifecycle 114/0.

### 22.2 Installed TickMovement direction rule and exact forward collinearity (R22-F2, R23-F1)

**Installed facts (read-only IL, Assembly-CSharp 2.1.7b, MVID 07fa1e4d; pinned in the native contract).**
- `UnitMovementAgent.TickMovement` skips waypoints only while `(m_IsInForceMode || m_FollowPrecomputedPath) && !OnLastSegment && distance <
  m_Speed * delta`.
- It uses the direct direction `(m_NextWaypoint - position) / max(distance, 0.0001)`, with no Lerp and no RotateTowards, when
  `m_FirstTick && ObstacleAnalyzer.HasNavmeshObstacles`, or `m_FirstTick && m_Velocity.sqrMagnitude < 0.1 && CombatMode`, or
  `m_IsInForceMode`, or `m_FollowPrecomputedPath`. Otherwise it steers: `Vector2.Lerp(MoveDirection, toWaypoint, 0.5)` (Unity's
  `a + (b - a) * Clamp01(t)`), the last-segment raise, then `RotateTowards`.
- `m_FollowPrecomputedPath` has exactly two stores in the agent and its nested types, both `false`: `FollowPrecomputedPath` IL_003b and
  `OnPathComplete` IL_00a3. `OnPathComplete` sets `m_FirstTick` true; the first tick past the early returns clears it.

**Consequence for R22-F2.** For a non-forced agent native never skips, so the selected waypoint cannot change with duration. Where it can skip
(force, or the never-set follow flag) it does not steer, so an off-axis waypoint is not an unsupported turn. The off-axis / aligned / off-axis
sequence across durations that R22-F2 and the owner's case 1 require arises only in the harness's former model (follow true while steering),
which the installed game never produces.

**Correction.**
- `MountedAgentSteering.TryReadDirectionFacts` reads `m_FirstTick` (0x040011AD), `m_Velocity.sqrMagnitude` (0x040011D1) and
  `HasNavmeshObstacles` once per tick; an unreadable fact makes the tick Unestablished (0).
- `PairedAttackClickProbe.RuleOf` chooses skipping (force or follow only) and direct versus steering exactly as above.
- `NativeTickShift` moves a direct tick along the normalized waypoint direction; steering is always established there.
- A steering tick uses Unity's exact Lerp formula (`NativeSteeringTarget`). At a readable zero angular speed it is accepted only when
  `ForwardCollinear`: the cross products are equal and dot > 0, with each float×float product computed exactly in double. Opposite
  directions and genuine turns are refused.
- `SimulateTick`, `StepExecutableDuration` and `EvaluateFirstTickNative` take the rule; the adapter and controller skip the in-combat and
  angular-speed requirements only on a direct tick. Force is unchanged (NoBoundApplies for steps; refused at first debit). No tolerance,
  iteration, epsilon or simulator was added.
- The harness stand-in follows the installed rule: follow defaults to false, `OnPathComplete` sets FirstTick and stores follow false, skipping
  requires follow or force, direct direction under the installed conditions, and Unity Lerp otherwise.

Cases (production `TickDelegated` and first-tick decision; pose (0.075, 0.075), 9 m/s, 0.010 s, 100 mm physical left, native 0.762 m, zero
angular speed):

| Case | Selected | Duration | Displacement | Native / physical | Disposition |
|---|---|---|---|---|---|
| (a) R23-F1 diagonal, steering tick, heading from (1,1), waypoint (0.15,0.15) | #1 | 0.01 s | 90 mm along the diagonal | 0.762 -> 0.852 / 1.424 -> 1.514 m | ended natively, no strike |
| (b) genuine off-axis turn, steering tick | #1 | 0 | 0 | unchanged | ended natively |
| (c) first tick of a new path at rest, waypoint (0.15, 0.05) | #1 | 0.01 s | 90 mm straight to the waypoint | 0.762 -> 0.852 / 1.424 -> 1.514 m | ended natively |
| (d1) owner case-1 route, follow false | #1 | 0 | 0 | unchanged | ended natively (no skip; off-axis steering refused) |
| (d2) owner case-1 route, follow true | #3 | 0.01 s | 90 mm straight to it | 0.762 -> 0.852 / 1.424 -> 1.514 m | ended natively (skip plus direct, no turn) |

- First debit at rest: the final-counter step with a perpendicular heading at zero angular speed commits (0.01511115 s, 0.136 m, strike).
- The aligned final-counter, steering perpendicular refusal, zero-speed aligned and perpendicular, unreadable-steering, R19-F1/R20-F1
  representability, A2/B2 and 50.x controls are unchanged.

**Changed expectations.** Four fixtures relied on follow true while steering:
- R10-F1 control: no skip, predicted and executed stops agree on #1, stop (0.06325, 0.07745) unchanged, one strike.
- R11-F4: commits at (0.095, 0) with its own duration, one strike.
- R13-F5 multi-skip: sets follow true, so direct plus skip; #3 selected, 0.245 m straight, 0.055 m short, full duration.
- A5: aligned #1 stays selected and is passed along +X, 99.91 mm in 0.0111 s.

**Fixture default (disclosed).** The harness now starts a mount already moving when a path arrives (velocity² 81), so existing first-tick
cases keep their steering intent; the at-rest snap is tested explicitly (c). In play a mount standing still when clicked will usually snap on
that first tick.

Discrimination: round-23 code refuses (a), (c) and (d2) and the at-rest first debit, and steers the multi-skip case to #2. Native contract 91/0
(the branch conditions, the false-only stores, `m_FirstTick`, the Lerp formula and the product's use of them).

Limits: `RotateTowards` is native C++ (collinear acceptance relies on the existing model's MoveTowards path for parallel vectors); where native
updates `m_Velocity` was not found (the harness sets it after each move).

### 22.3 Verified package artifact through every mandatory reader (R22-F5) and outer outputs against their own producer (R23-F3)

- `Get-KmcChunk7CandidateProductHooks` no longer falls back to `bin\Release`. A supplied artifact must have bytes whose SHA-256 equals the
  request's (MVID checked after reflection), or the reader throws; with no artifact current-writer records are refused. Reuse is keyed by
  digest.
- `Get-KmcChunk7SelectedCandidateArtifact -PackagePath | -ProductDllPath -Identity` acquires the package's exact product member or a pinned DLL
  and verifies it at acquisition. `Invoke-KingmakerRuntimeScenario.ps1` acquires it once, after package validation and before the first source
  qualification, and passes it to:
  - the initial, locked and post-run source qualification calls (Manual-derived, acquired-Manual, cumulative, Small and owned-pair
    ancestries);
  - both direct reader calls and the direct cumulative check;
  - both validator scripts (`-PackagePath`).
- `Test-RuntimeGameResult.ps1` and `Test-RuntimeResult.ps1` acquire and verify once and pass `-CandidateArtifact` to the Manual seed, Manual-derived and
  cumulative wrappers. The source qualifiers (`Get-KmcChunk7ManualDerivedSource`, `Get-KmcChunk7AcquiredManualSource`,
  `Get-KmcChunk7CumulativeSource`, `Get-KmcChunk7OwnedPairsSource`/`ManualSource`, `Get-KmcChunk7SmallManualSource`) forward it.
- R23-F3: `Assert-KmcNativeAcquisitionProof` checks every Manual output's own save rows, restoration rows, writer and product bindings against
  the supplied artifact before source-family dispatch, including the owner-seed and cumulative paths; cross-source comparisons stay in their
  branches. A current-writer output without an artifact is refused; previous-writer outputs keep their historical checks.

Evidence (producer child 142/0, 39 positives and 103 refusals; offline):
- Each boundary (Manual seed wrapper, Manual-derived wrapper, Manual-derived source qualification through the real qualifier and Manual seed
  reader over a virtual filesystem, and both validators' own acquisition and wrapper statements executed from their source text):
  - accepted with the matching package and an absent build output, and with a stale build output (reader files loaded from temporary trees
    whose old `bin\Release` location is absent or holds another assembly);
  - refused with a mismatched supplied product, and with no product supplied while a matching `bin\Release` exists (never substituted).
- Owner-seed Manual303 -> Manual304 with current identity: missing input with a current output accepted; outer writer 4 -> 3 refused; outer
  RecordCompletedSave token changed refused; no artifact refused.
- Cumulative current-writer output: accepted with the artifact, refused without it or with writer 3.
- Paid and existing-Horse positives and synthetic 3/3 controls kept.
- The qualification substitutions are the filesystem, the earlier lineage qualifier, the strict manifest-file check and a readiness-pin
  predicate (not identity checks). The launcher and validators were not run end to end (they need a game run).

Suites: Manual seed 70/0, Manual-derived 118/0, ordinary save descriptor 87/0, Medium acquisition 55/0, Manual-derived source 30/0,
acquired-Manual source 30/0, cumulative source 41/0, Cumulative evidence 87/0, Medium continuation 14/0.

### 22.4 Failing and unavailable suites (disclosed; not counted as passing)

- `Test-Chunk7ManualDerivedWiring.ps1`, `Test-Chunk7ManualSeedWiring.ps1`, `Test-Chunk7AcquiredManualWiring.ps1` exit 1 with "The variable
  '$f2Upgrade' cannot be retrieved"; the lead reproduced the same error with the reader scripts unchanged from `ebd4913d`, so it predates this
  round.
- `Test-Chunk7OwnedPairsSource.ps1` fails 4 `owned-schema1/2-current-manual` intake cases ("The property 'nativeSchema' cannot be found",
  `Chunk7OwnedPairsFixtures.ps1:435`). The lead reproduced the same 4 failures with the reader scripts unchanged from `ebd4913d`. The line
  dates from PR-2's round-16 commit `3f8290eb`, so this is an earlier PR-2 evidence-suite regression outside the focused gate, not caused by
  round 24. It is open.
- `Test-Chunk7SixthHireNativeReader.ps1` and `Test-Chunk7ManualDerivedOwnerSeedSource.ps1` cannot run here (frozen evidence absent; a lab
  `-SourceRunId` is required).

### 22.5 Validation

Lead: combined harness on `934534ab` 595 connected/0 (one harness merge conflict resolved: `CompletionBodyHook` kept beside the installed
FirstTick/follow stores). See the developer report and the ledger excerpt for the candidate's focused gate. Not run: Test-Tiers Full, any game.

## 23. Round 25 (owner authorization 2026-11-28d; owner amendment revision 1 unchanged; the last authorized PR-2 review)

Prepared under owner amendments revision 1 sha256 aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825 and owner authorization
2026-11-28d. Round 24 (candidate `c3c68e1d`) verified R22-F1, R23-F1, R23-F2 and R23-F3 and accepted the R22-F2 rebuttal. It stopped on
"no progress: R22-F5 open for 3 consecutive reviews"; the one narrow resume authorized in section 2 was used (seq 277), with the cap unchanged at
25. This round corrects R22-F5, R24-F1, R24-F2, R24-F3, R24-F4 and R24-F5. All evidence is offline (nativeProof=false).

### 23.1 Installed toWaypoint divisor on both branches (R24-F1)

The installed `TickMovement` computes `toWaypoint = (waypoint - position) / max(distance, 0.0001)` (IL_01a4–01c2) for both the direct and the
steering branch, has no early return for a near or coincident waypoint, and counts a waypoint as passed at distance <= 0.0001 (IL_042e).

Correction:
- `NativeTickShift` feeds the one floored toWaypoint to both the direct direction and the steering target.
- `SimulateTick` drops its `distance <= 1e-6` early return; a coincident waypoint gives toWaypoint 0 (no direct movement; steering target half
  MoveDirection).
- `tick.Unit`, which `TurnEstablished`/`ForwardCollinear` judge, is the floored toWaypoint.
- `EvaluateFirstTickNative` uses the same unit and skips only under the installed rule.
- The harness's pre-tick cursor advance past waypoints within 1 mm, which native lacks, is removed.

Cases (restricted first tick, 0.010 s, MaxSpeed 9, +X heading, 720 deg/s steering, follow false, interior waypoint 0.05 mm ahead then
(0.25, 0), prior order selected):
- strike legal from 80 mm: refused before any debit (`no-affordable-strike-position`; every stop <= 67.5 mm), prior order kept, 0 debit;
- reachable control from 60 mm: commits (`first-tick-interior`, direction (0.75, 0)); predicted and executed stops both x = 0.0600000024;
  debit 0.008888889 s; one strike.

Discrimination: round-24 code commits the 80 mm case at a predicted 0.08 with an executed 0.06 and no strike. The round-24 cases and every
earlier control are unchanged. Native contract 92/0.

### 23.2 Delivery at native installation (R24-F2) and state-only completion captures (R24-F3)

**R24-F2.**
- The installed `OnPathComplete` calls `set_Path` exactly once, before `SetWaypoint` and `OnMovementStarted` (pinned). A `PatchExact`
  postfix on `UnitMovementAgent.set_Path` (06001894) records each installed path for tracked agents, weakly keyed by the path, with the
  agent's installation counter.
- A completion counts as a delivery when its captured path was installed on that agent after the capture (unless already held). The
  sequence and no-newer-delivery rules are unchanged.
- Case: a callback after `set_Path` stops the agent before the postfix.
  - Provisional replacement: delivered, EndedByNative, refused (`native-ended-first-approach`), prior input kept.
  - Accepted route-bound order: delivered, EndedByNative, installed force-finish disposition.
  - Both: 1 carrier, 0 strikes, zero costs.
- Not-found control: no delivery.

**R24-F3.**
- The persistent in-progress chain (`AgentSlot.Completing`, `Completion.Outer`, `InstalledObserved`) is removed; a capture exists only in
  Harmony's `__state` between its prefix and postfix. `ModDisable` also releases the installation table.
- Case: a completion's native body throws after the prefix on a live agent. The exception propagates as the same object; the abandoned
  capture is collected while the agent lives; a later request on that agent is delivered to its exact owner; the abandoned path and carrier
  are collected; teardown leaves no observation.

Discrimination: round-24 code leaves the stopped carriers undelivered with their orders unsettled, and retains the abandoned capture and path.
Lifecycle contract 115/0.

### 23.3 Remaining Manual callers (R22-F5), provenance-based historical validation (R24-F4), owned-pair fixture (R24-F5)

**R22-F5.** The selected artifact is now forwarded through:
- `Get-KmcChunk7OwnedPairsSource` -> `Get-KmcChunk7CapitalColdSource` -> its re-entry;
- `Get-KmcChunk7ProgressionSource` -> paid and owned progression;
- `New-KmcOwnedSchema1Input`, `New-KmcOwnedSchema2Input` and `New-KmcChunk7LoadRefusalInput`, with the launcher passing it at the
  progression initial, locked and post-run calls and at those inputs.

A child check parses every `scripts/runtime/*.ps1` and confirms that no call of a Manual source function, reader or wrapper lacks either
the artifact or a declared historical producer (the only exemption is two pinned-source leaves that never reach a reader). For each of the five
callers:
- the matching package is accepted with an absent and with a stale build output;
- a mismatched product is refused, and no product with a matching `bin\Release` is refused;
- the real caller runs through the real qualifier, Manual seed wrapper and reader, with unrelated guards stubbed.

**R24-F4.** `Assert-KmcChunk7SameModuleHookTokens` requires either the candidate artifact (the record must be its product, report its
`MountedArchiveData.Schema` and carry its reflected bindings) or an explicit historical producer (`New-KmcChunk7HistoricalProducer -Mvid
-Reason`) naming the record's own MVID; with neither it refuses whatever writer the record reports. Tests declare the synthetic fixture
identity; pinned producers declare their own.
- Refused: Manual303 -> Manual304 with the candidate identity, the product withheld and only the outer writer changed to 3; the same record
  under the synthetic historical identity; the cumulative and Manual seed equivalents.
- Accepted: the declared synthetic 3/3 records.

**R24-F5.** `Test-Chunk7OwnedPairsSource.ps1` `New-CurrentSource` now records `observations.nativeSchema` from its archive graph, as the
production observer does; the strict qualifier is unchanged. The suite passes 337/0: both current-Manual intake cases and the guarded-copy
positives and negatives. This replaces the 4 failures recorded in section 22.4.

Counts:
- producer child 168/0 (51 positives, 117 refusals);
- Manual seed 70/0, Manual-derived 118/0, owned-progression source 31/0, owned schema-1 input 14/0;
- owned schema-2 input 40/1: the documented pre-existing `$f2Consumer` failure, the same as at base;
- Cumulative evidence 87/0, Medium continuation 14/0, Medium acquisition 55/0, ordinary save descriptor 87/0.

The three Manual wiring suites keep the pre-existing `$f2Upgrade` failure (section 22.4); `Test-Chunk7SixthHireNativeReader.ps1` remains
unavailable.

### 23.4 Validation

Lead: combined harness on `65357ef2` 601 connected/0. See the developer report and the ledger excerpt for the candidate's focused gate. Not run:
Test-Tiers Full, any game.

## 24. Round 26 correction and developer self-review (2026-11-29)

The owner authorized the existing enrollment to continue at 25 completed reviews of 40. The activated workflow preserved the original
Claude foreground binding and all six findings. The owner asked for developer self-review before submitting a candidate and a check-in
if substantive review progress stalls. See `owner-authorization-2026-11-29.md` and operator ledger sequences 282–284. OWNER AMENDMENT 1
remains selected (revision 1, SHA-256 `aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825`).

| Finding | Production or evidence boundary | Developer check |
| --- | --- | --- |
| R25-F1 | The installed `OnPathComplete` retains its captured request occurrence in an invocation-local variable. Its one native `set_Path` runs unchanged. Immediately after it returns with the captured path held, the observer records delivery before native movement-start callbacks. A normal return can settle a request that delivered no path. Release of a pending slot still requires its original request sequence. | The connected offline harness throws the same exception from the native callback model after assignment. With the path held, the first-tick proposal commits and one native-facade strike spends the Standard. With native Stop modeled before the throw, the proposal refuses and retains the prior target, generation and Hold with zero Move or Standard spend. The nested cases cover a successor still pending and already delivered, with either a normal or throwing predecessor. Movement credit goes to the successor. |
| R25-F2 | The ledger no longer indexes completions or installations globally by path. The remaining weak tables are keyed by carrier and agent. | The harness holds a released path strongly, observes collection of the retired agent before disable, reuses that exact path on a second agent through the request/completion hooks, and observes the second carrier's delivery. The abandoned pre-installation capture collection control also runs. |
| R25-F3 | `New-KmcChunk7HistoricalProducer` binds independently declared MVIDs and a writer schema. The batch181 and batch184 frozen source commits declare writer 3. Product artifacts still validate their digest, MVID, reflected writer schema and hooks. | The complete Manual 303 → 304 owner-seed record with missing input qualifies under its declared schema-3 historical identity. Changing only the outer writer to 4 triggers the specific schema refusal. The current writer 4 and disjoint historical controls remain selected. |
| R25-F4 | The standalone owner-field verifier requires a selected package or a pinned DLL and forwards its verified artifact to every source qualification it runs. | The producer suite runs the verifier's argument binding and body with synthetic receipts, the real acquired-source qualifier, Manual artifact wrapper and Manual 304 reader. The filesystem metadata, strict outer manifest check and already qualified owner-seed ancestor are substituted. The matching package path reaches the archive-hash and candidate-MVID controls. A different product is refused at SHA-256 admission. The focused suite also selects the pinned-DLL variant. |
| R25-F5 | The Small Manual wiring suite checks the candidate artifact at initial, locked and post-run proof boundaries. It evaluates the installed result-validator script's own upgrade selector before the quota assignments. | The standalone run passed 23/0. Missing artifact arguments are refused. The suite independently discriminates a lock moved ahead of source admission and retains its family, case, copy, ordering and original malformed or retired-case controls. |
| R24-F5 | The focused gate runs the existing owned-pair source suite and records both current-format intake and copy case names. | The standalone run passed 337/0. Its generated receipt records `owned-schema1-current-manual` and `owned-schema2-pending-current-manual`, successful guarded copies and refusal cases. The previous failed evidence remains in the operator records. |

The first local Fast run compiled and stopped in the installed-contract check when it exposed an existing exception region in native
`OnPathComplete`. The correction preserves that region and constrains injection to the verified setter and return sites. A separate
offline Harmony12 test checks the patched instruction order, local identity and preserved exception boundaries. The controller's focused
receipt and exact DLL identity are recorded after the candidate is built. Earlier local harness and fixture failures remain in
`decomposition/pr2/round26-*.log` under the lab analysis cache. Neither initial local failure is reported as passing.

The connected harness substitutes the native engine body and spending model. The standalone evidence checks use generated artifacts.
N02, N03, native startup, gameplay, save/load and rollback still require the owner's integrated playtest. No game was launched.

### 24.1 Final local checkpoint

The first aggregate Fast run on `c4d46382` passed 22 of 23 focused children. Its installed-contract child exposed the native
`callvirt` operand `UnitMovementAgentBase.set_Path` (060018E8), which dispatches to `UnitMovementAgent.set_Path` (06001894).
Source commit `86f4b8b0` pins the base operand by module and token while preserving that call and the native exception region.
The detached test checks Harmony12 emission and patch cleanup. Unity's ECall prevents a live detour in the detached host, so
the test substitutes only the detour for this method and verifies the actual transpiler's output and native instructions.

The rebuilt Release DLL passed the installed contract **94/0**, connected carrier harness **606/0** (**621/0** with linked
controls), lifecycle **114/0**, and producer observations **173/0**. The earlier aggregate log retains Small Manual wiring
**23/0**, owned-pair source **337/0**, and the original failed contract verdict. The amended installed-contract check passed
separately on the rebuilt DLL. Exact commands, durations, log digests, the owned-pair receipt, and the rebuilt DLL identity are
in the lab's `decomposition/pr2/round26-local-self-review.json`. The named baseline failures and unavailable suites in the
previous handoff remain outside these results.

The controller returned `verify refused: the caller is not the enrolled foreground Claude session` before issuing a receipt.
That session owns the guarded push, focused gate and formal round-26 submission. It should cite the selected owner amendment
and this self-review when attaching the controller receipt, then assess the structured verdict for substantive progress
before another iteration. The local correction has used zero formal review rounds. Gameplay and save/load observations
remain pending for the owner's integrated playtest.

## 25. Round 27 correction and developer self-review (2026-11-30 UTC)

After the owner merged development-process PRs #16 and #17, the reviewed #17 controller package was activated
for PR #70 from a separate location. It transferred the existing enrollment to the verified Codex thread with all
prior reviews, findings and limits intact. Both physical ownership records agreed and no review or runtime
transaction was active. The controller recognized both parts of owner amendment 1 (SHA-256
aa3ab2f52199b92d03230c72d2fc9f43f813b176ae5c1ee7003e4f7926de1825). Round 26 verified all six preceding fixes
and identified R26-F1 through R26-F4. The owner authorized more validation time. The locked allowance was first
increased from 585 to 605 minutes, with 40.43 minutes left after the targeted checks.

| Finding | Correction and connected evidence |
| --- | --- |
| R26-F1 | Installed 2.1.7b TickMovement submits the planar shift and then, on last-waypoint completion, the full endpoint-minus-transform offset to UnitMovementAgentBase.Move (060018DB). The instance method passes the entity FlyHeight to static Move (060018DD), whose ray and sphere placement runs before the transform assignment. Strike prediction uses the same placement helper without writing the transform. The incline case projected and executed x=0.125000611, y=1.1, z=0. Rider eye height was 2.7, the debit was 0.013888957 s, and one strike spent the Standard. A blocked control spent zero. With unchanged x/z and a lowered live start, the live sight samples refused before a debit. The unchanged-height control kept the established route samples and moved. |
| R26-F2 | Route cost sums all live cursor and remaining legs, including a 0.9 mm first leg. The separate path-matching tolerance is retained. The chord was 1.25000036 m and the live polyline 1.2509 m. A 1.25045013 m grant refused with zero debit and no strike. A 1.2709 m grant accepted and charged about 0.01666665 s, with no immediate strike. The existing lawful shortened-strike controls passed. |
| R26-F3 | The batch171 fourth-Horse source pins writer 3. Same-candidate intake requires its exact writer. Permitted earlier candidates use their pinned receipt's declared wire version, with independent producer writer agreement when recorded. The actual codec validates and normalizes the producer graph for restored-state comparison. Receipt bytes and the reported producer wire version stay intact. Actual C# source readers test generated batch171-shaped and permitted writer-3 inputs, preservation of pair identities, and wrong writer, foreign or malformed graph, and wrong pin refusals. |
| R26-F4 | The affected current fixtures use schema 4. All 128 control rows round-trip and 129 reaches the row-count refusal. The schema-1 migration and the exact historical malformed/future refusal payloads remain. The six-pair facade supplies the current shape. The load-refusal facade checks that refused loads never bind a descriptor. |

Self-review on afdc461c9011d35913e82bed04942046cd68c4f0 covered the new production movement and producer
qualification paths. Targeted results were connected harness 612/0 (627/0 with linked controls), installed
contract 96/0, source intake and real codec 57/0, archive rows 7/0, owned schema-1 187/0, load refusal 71/0,
six-pair archive adapter 22/0, and six-pair orchestration 82/0. Earlier module-path and facade compilation
failures are retained in the round-27 analysis logs. The separate mounted-evidence fixture lacks its frozen
October 22 request. The guarded Fast gate rebuilds this candidate. These checks are offline. Startup,
gameplay, native save/load and rollback remain for the owner playtest.

## 26. Round 28 correction and developer self-review (2026-11-30 UTC)

Round 27 verified first-tick native grounding, live cursor cost and the affected writer-4 tests. Five findings
remained. The owner authorized one additional PR #70 review, leaving both PR-6 reviews reserved. The combined
ceiling is 89 executions. The locked validation allowance is 625 minutes under the owner's authorization to
take the time needed. The self-reviewed source is 5ae1b056cb5c116da39c8ec5c3e89f947fc2bedf. Operator ledger
sequences 293–295 bind the authorization, budget and local receipts.

| Finding | Correction and offline evidence |
| --- | --- |
| R26-F3 | The actual Manticore reader binds the wire writer to observations.nativeSchema. The generated writer-3 and same-candidate writer-4 receipts omit the nested sourceSchema, as the producer does. Both retain the producer graph, owner IDs and generations during normalized admission. A contradictory duplicate writer, changed generation and wrong raw archive pin each refuse. Fourth-Horse and other owner-seed controls retain their own writer declarations. |
| R27-F1 | Ordinary click and common live route samples use installed ground placement and keep the actual current pose and sampling bounds. A constant nav Y=2 route over a physical slope accepted from the click through first debit and produced one strike with the rider eye at 2.05 m. Mount Move debit was 0.0833333358 s. In the control, the raw nav height alone saw the target. The click kept the prior target and Hold, issued no carrier, used no Move and had no strike. |
| R27-F2 | Installed SetWaypoint (060018BA) caches the 2D steering waypoint on index selection. TickMovement uses that cache for the final plane and 0.05 m test, then snaps to the full path vertex. In a committed step, cache gap 0.0498 m and vertex gap 0.0506 m with 0.0089 m of physical travel left returned zero. The matching cache allowed 0.00005277851 s and settled about 0.000475 m. With 0.06 m left, the distinct cache snapped to the actual path vertex, settling 0.0505999923 m despite a different native step increment. Both ledgers remain within the step. The stand-in reads the cached waypoint independently. |
| R27-F3 | A displaced remaining tail uses its delivered final-leg heading for disc sight, and a mount already on that leg uses the live pose-to-end heading. At cursor 1 a 0.8 mm penultimate displacement rotated the offset rider's eye into a 0.025 mm blind patch at an off-centre ring sample. The planned disc stayed clear. The first debit refused with prior input intact and zero charge. The same delivered tail with the cover removed used one 0.0166666675 s tick. |
| R27-F4 | The actual repeated-load and Manticore post-run readers retain exact same-writer graph comparison, process separation and raw pins. On the qualified cross-writer path the real codec normalizes the earlier graph before exact comparison against the current restoration. Both generated writer-3 to writer-4 paths passed. Changed owner generation, slot, campaign, raw pin, invalid debt and a same-candidate earlier-writer substitution refused. |

The Release build and installed approach contract passed 98/0. The connected harness passed 622/0 and
637/0 with linked controls. Actual C# intake passed 60/0. The repeated-load suite passed 33/0. The full
generated Manticore fixture passed 83/0 before the test-only selector was added, and the selected post-run
suite passed 13/0. The guarded Fast workflow selects the actual Repeated and Manticore post-run suites.
Earlier failed fixture attempts are preserved. Separate known baseline failures and missing frozen inputs
remain outside this gate. These are offline results. Native saves, startup, visual behavior and gameplay
including N02 and N03 remain for the owner's playtest.

## 27. Round 29 combined boundary audit (2026-11-30 UTC)

After the round-28 check-in the owner authorized the coherent movement and save-migration pass and
responsible use of the remaining 12 PR-2 reviews, preserving both PR-6 reviews. The enrollment was active
with no stop. Operator ledger sequences 299–301 record the verbatim authority's digest, unchanged prior
counts and confirmed ceilings, cumulative budget increase to 645 minutes, and metered self-review.

The click reads the live native strike result before route discovery. The carrier's truncated route keeps
source span correspondence. The first-debit decision reads the delivered path, native cursor and cached
steering waypoint together. Cost and occupancy use that live connection, and the immediate tick keeps
the actual native endpoint for settlement. The adapter separately binds native step cost and physical
travel. The strike still enters native admission and native action accounting.

The runner selects and validates the checkpoint's own producer request, candidate, receipt and ZIP
member independently of its ancestor Manual. The codec reports the wire schema and provides the
normalized graph. Combat observes the pinned checkpoint source plus the current restored graph. The
post-run PowerShell readers verify the same lineage and exact graph with appropriate conversion.

| Finding | Correction and offline evidence |
| --- | --- |
| R27-F4 | Selected owner-seed Quick/Auto and eligible combat checkpoint writes use the producer's declared writer, the exact native member, and the codec-normalized comparison. The controlled-area Auto has a parallel verifier, which now uses the same graph boundary. The Quick and area Auto writer-3 to writer-4 cases pass. Quick current-to-current passes, and altered generation and slot reach the comparison and refuse. A wrong raw pin or declared writer refuses at input. |
| R28-F1 | Both common first-debit calls consume the cached point. With a 0.9 mm cache discrepancy the listed route is 1.2509 m and the actual steered route is 1.2518003 m. The intermediate grant about 1.25135 m preserves the prior input and charges zero. The affordable case takes one tick. Earlier shortened-strike controls pass. |
| R28-F2 | Zero progress uses current native admission. In the connected case only the projected route start sees, and the blind whole route preserves target, generation, Hold, and both action states. A later flank travels 0.5 m, spends 0.0500000045 s and strikes once. The ordinary current strike moves zero and spends one Standard. |
| R28-F3 | Truncation maps each nonzero delivered leg to its source endpoint index. The unchanged diagonal at large X uses its delivered heading for the arrival disc. The off-centre sampled eyes differ by 2.98023224e-08 m. Only the delivered heading is blind under the discriminating cover and refuses before debit. The clear control commits. An [A,A,B] source is delivered as two vertices. A displaced mount correctly starts on its live backward leg and does not evaluate an obsolete forward segment. Existing changed-tail cases remain selected. |
| R28-F4 | Actual C# staged checkpoint validation and the PowerShell combat observer accept pinned multi-tb-debt-manual writer 3 restored through the actual codec as writer 4. Actor 20202020-2020-4020-8020-202020202020, owner generation 1 and movement grant 11111111111141118111111111111111:1 survive, with native and codec-defined physical step both 0.375 m. Current-to-current succeeds. Wrong receipt bytes, source writer, candidate or physical balance refuse. The guarded copy and post-run custody recheck use the checkpoint receipt pin. |
| R28-F5 | Installed Assembly-CSharp MVID 07fa1e4d-8618-41b3-9b8d-faa17d3b26f7, SHA-256 3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb. At 060018AA native uses dot(cache minus previous path vertex, cache minus post-shift planar transform), with the pre-shift near-zero shortcut. The radial threshold uses the cache, and snap uses the full path endpoint. At 0.08116758 m radial distance, the connected off-axis candidate produces cache dot -0.000125548991 and vertex dot +0.00009472541. The adapter returns 0.00037540865 s and stops x/z 0.07538902/0.0783506557, with native step 0.7653787 m and settled physical step 1.51847315 m. |

Caller review retained exact same-candidate behavior for ordinary derived Manual, paid mounted,
capital, and six-pair consumers. The repeated-Manual and Manticore readers retain their pinned
writer-aware comparison. The schema-1 and schema-2 derivative adapters, pending schema-3 control,
and current-format parent resaves retain their dedicated contracts.

Self-review source e82e248ec3550f495d54d3d1e4973fd932bc9b28. Installed approach 99/0, connected
634/0 and linked 649/0, current-writer suite 152/0, actual C# intake 63/0, guarded source/copy 344/0,
and controlled area 73/0. Earlier fixture and test-binding failures remain in the operator logs.
The guarded Fast gate rebuilds and checks the exact records head. These are offline results with
modeled movement and generated receipts. Startup, gameplay including N02 and N03, visuals, native
save/load, and rollback remain pending the owner playtest.

## 28. Round 30 — delivered chord and settlement, live placement, and Quick comparison controls

Round 29 independently verified R27-F4 and R28-F1 through R28-F5, and requested five follow-ups on
`cee5da15a33129f24458d403ba3f88bd61e11fa1`. Source for this correction is `269d3e7c253c106bb32e20ac527ece09178b0130`.
The existing Codex binding, controller pin, OWNER AMENDMENT 1 and independent reviewer remain in force.
The operator ledger records review 29 and this self-review. PR-6 retains both of its reviews.

### R29-F1

The common route check inspects the full listed endpoint explicitly, using the installed endpoint placement and live final heading. The final cached connection prices travel to radial capture and the direct settlement from there. The special current-tick predictor still computes the exact stop and debit. A 0.8 mm sideways endpoint blocked only at settlement refused with prior input and zero debit. The clear case snapped to (1.25000048, 0.0008), took 0.00888896 s, and struck once. The collinear case with the cache at 1.25090051 m and grant 1.2512 m accepted a 1.25000048 m reference route, spent 0.01666665 s in the first tick, and had no immediate strike.

### R29-F2

Click and first debit run the original finite checks on the actual delivered final chord and map established source parameters onto it. The selected interior point at (256.1565, 0.109534144) is separated from every source/ring sample by more than the approximately 12.21 µm cover radius. The unchanged delivered candidate refused before debit with its previous order intact. The clear control debited 0.0166666675 s. When cover is present at the click, the selector skips the blind arrival and finds an alternative.

### R29-F3

The bounded search filters each candidate on the measured truncated vertices and publishes that measurement. The source arc is used to locate established samples. A native click with a 0.200001 m grant could not cover the 0.200002044 m delivered endpoint suggested by an arc parameter of 0.2 m. It chose an affordable approximately 0.189988 m route and debited one tick without striking. The just-affordable control at 0.200003147 m also moved without an immediate strike.

### R29-F4

The installed assembly has MVID 07fa1e4d-8618-41b3-9b8d-faa17d3b26f7 and SHA-256 3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb. Instance Move 060018DB supplies the observed transform, requested shift and actor fly height to the static helper 060018DD. Static placement casts downward from position + shift + 2 m, then applies sphere placement and fly height for a resolved surface. The current connection uses the live height and horizontal shift. Its source segment identity distinguishes a later visit to the same coordinates. The listed full height is checked separately for ordinary final settlement. The restricted strike can choose the exact executable lower stop. In the connected two-floor model the upper snap is blind, the sampled/executed eye is 1.6 m, and the unsnapped strike follows 0.04 m and 0.00444444455 s with one Standard. Fully blocked control keeps previous target/intent, generation, Hold and action state with zero movement.

### R29-F5

Selected Quick writer-3→4 and writer-4→4 positives run through the real dispatcher and post-run reader. Changes to restored generation and a free slot at index 40 explicitly reach the post-run comparison, where both give the exact message that the restored graph differs from the codec-normalized producer. The bad raw archive pin retains its separate byte-intake refusal. Round 29 overstated which reader its negative controls reached.

### Readiness

- The click and carrier revalidation measure each truncated set of vertices. The source arc retains its sample identity. At first debit the native cache supplies the current connection. For a changed final point, the reference length follows the chord into radial capture and settles directly to the listed endpoint. The exact imminent-stop check still uses the installed crossing and snap, and checks native and physical step allowances independently.
- The installed ray input trace resolves which height is consumed for the live connection and full snap. Later segments still use the navigation sample. Their incoming transforms and frame lengths are unavailable in advance. Finite sight sampling keeps its existing resolution and the actual attack's native admission still gates the strike.
- Self-review covered the normal click, lateral queries, carrier delivery, both ordinary/step route calls, shortened current tick, full path settlement, and the boundary between archive intake and normalized comparison. No save production or codec code changed in this round.
- Focused development evidence: Release build, source checks 153/0, installed approach 100/0, lifecycle 114/0, connected path 644/0, and selected current-writer readers 152/0. The failed initial detached resolver and interim harness/lifecycle checks remain in the metered operator logs.
- The guarded Fast selection includes the installed contract, lifecycle contract, connected harness and writer readers used here. Native gameplay, visual behavior, live save/load and rollback are pending owner playtest.

## 29. Round 31 — native delivery, measured source bounds and the amended terrain estimate

The source is `a1e2dc7d6b1ac4e94820f9e136c3a1b385339d89`. The original mission and OWNER AMENDMENT 1 remain in the cumulative task. The owner clarified future ordinary terrain sight in revision 2, SHA-256 `05ee06021506b628287a0bb2ce239c61bc79287f29a11bae861fbb44f63358f1`. The complete new authorization is held outside the transcript archive. The exact foreground session received all three parts.

### R30-F4

Installed FindPath 060018A8 starts the clearance request with transform.position through seeker 06007030, but the first-pass StartEndModifier can replace vectorPath[0] with the snapped position (Assembly-CSharp-firstpass MVID 57f03756-55de-42f5-8bb3-e983306082b2, SHA-256 069a7362ce5e3ccd597206174aec13743c2db5a1bfbc2a42f15a5fbd1ea30d30). The planner measures actual live X/Z to vertex 1 and retains the original listed vertex 0 for the installed crossing plane; it adds no detour. The normal callback selects/caches vertex 1, TakePath preserves it, and later advancement remains native-shaped. The first 0.8 mm turn incurred 0.45 mm travel and 0.00005 s debit, with prior target and Hold intact while pending and Standard unspent. With vertex zero at x=0.4, listed cost 0.85 m and actual cost 1.25 m, a 0.9499998 m grant refused. The 1.50000072 m control used the same measured live route at click and first debit.

### R30-F1

Amendment 2 replaces exact-height claims on unobserved ordinary terrain with a navigation-surface estimate. It retains actual native admission at zero progress and observed movement/snap for restricted, final, and shortened stops. A qualified terrain-ambiguous route without an arrival sight proof can only produce a provisional exact-stop request, through the existing carrier identity, entitlement, grant, and independent step checks. Upper-only snap: eye 5.6 m, cap 0.0133333327 s, one strike; blocked counterpart: same candidate failed exact validation, zero debit and preserved prior input. Lower-floor shortened ordinary strike: eye 1.6 m, 0.04 m and 0.00444444455 s, one strike. The retained restricted lower-floor positive and refusal also pass. The 10 m navigation segment rises 3 m. The frozen-origin ray gives ground 0 at the far end, while 22 successive physical heights led to eye 4.49500036 m and one strike after 1.06999981 s. Closing sight after lawful movement kept the same debit and ended the order with zero strikes and its Standard unspent. The earlier height-only first-leg control now allows the lawful estimated ordinary approach while still withholding a blind immediate attack.

### R29-F1

Both terms of the final-leg price are measured using the same origin-relative coordinates, rounded to float once. No grant epsilon. At X=128, the erroneous price 1.25000310 m previously exceeded a 1.25000167 m grant; the exact 1.25 m route admits one tick with 0.01666665 s debit and no immediate strike. At X=256, erroneous price 1.24998784 m was below a 1.24999309 m grant; the exact 1.25 m route refuses with prior input and zero debit. The separate sideways listed-endpoint blocked and clear settlement controls remain.

### R30-F2

Both discovery and centre selection use the last representable source parameter whose rounded measured endpoint fits the grant. Full represented prefix costs are exact relative to the existing route measurement; on the terminal segment the rounded coordinates move monotonically along the chord, so bisection is bounded on ordered float values. The 1 cm grid and established point remain, including the original grant sample where it fits. The 0.19 m source centre costs 0.189988181 m and reaches carrier revalidation and debit at 0.18998909 and 0.18999410 m grants. At 0.189982891 m it refuses with old target, Hold, generation, intent and zero debit.

### R30-F3

The changed-tail branch maps each delivered segment back to its source end and uses the existing live-chord sampler for its own samples and projected established parameters with its actual heading. Moving the penultimate vertex/cache from 0.9800 to 0.9805 m retains the established 0.9890 m sample. The refusal identifies that exact projected planned parameter, keeps prior input, and spends zero. Identical clear tail debits 0.0166666675 s and produces no immediate strike.

### Readiness and limits

The self-review covered click and revalidation, exact initial delivery and its live connection, source/capture cost, both unchanged and changed arrival samples, and the existing provisional ownership and native debit. The ordinary route estimate applies to future placement only. The exact native attack and the independent step limits retain their existing authority.

Source 153/0, installed approach 101/0, lifecycle 114/0, and final connected harness 659/0. Release build passed. Known persistence tests remain selected by the guarded gate.


Earlier failed fixture, reflection helper and assertion results remain in the metered logs. The new evidence uses the connected offline harness and detached contracts. The native playtest remains with the owner.

## 30. Round 32 movement and ownership corrections

Source `4bed0acd5db46d47e32486fe27c458b272b4b5f0` follows reviewed round-31 candidate `6f5904168d9e2c86bc929d5bafb049f81214c15a`. OWNER AMENDMENTS 1 and 2 apply. The owner’s round-31 continuation is recorded verbatim in the private authorization record `owner-continuations/owner-continuation-2026-11-30-round31-check-in.md` (SHA-256 `fbdd9a1d62775b5aaa675aee9730e598a6732e730672eef17a731ab9859ff15e`, operator ledger sequence 314). The current enrollment retains its 40-review ceiling and both integration reviews are reserved.

The same connected fixtures distinguish the old behavior and the corrected source. The baseline run used the exact round-31 source and reported 665 passes and 12 counterexample failures. The corrected run reported 677 passes. The receipts identify the fixture (`68f0103833c6aa908f6d0fb434b67e2c9ba59ac8d366df7e3afb79316132b592`), corrected harness reader (`274f975d9d361c1c254eb0fe368e1960638ff0363983d073d8039a05c778159a`), baseline log (`59013bff5fd4a94b5a5c5424adcefc4a8eef0519223ba9e97a8ef53dba94a02b`) and corrected development log (`420837fb239be83a2481c0ae4bba3c5e6964d1098de52a87ba64efbe9cc86fe6`) by SHA-256. Baseline and corrected logs, including intermediate failed runs, are in the metered operator records.

### R30-F1

The 0.40 m returned route now installs a 0.12 m candidate ending at navigation height 4 m. Normal delivery selected cursor 1 and cached X=0.12. The actual modeled snap had a 5.6 m rider eye, 0.0133333327 s returned/debited and one strike. The round-31 source chose 0.40 m and could reach neither the upper floor nor a legal strike in that tick. The blocked counterpart retained prior state and spent zero. Both ordinary incline outcomes remain selected.

### R31-F1

The queried [0.40,1.40] route stays separate from the generated [0,0.1500006] carrier. Its installed plane operands are 0.1500006 and 0.1410006, dot +0.0211501755. The old -0.035250064 dot triggered a 0.1500006 m snap for 0.001 s with one strike. The corrected prediction ends unsnapped at 0.009000001 m and is blind. It approves no duration, executes no displacement, and preserves target, generation, Hold and Standard. The normal initial cursor/cache, affordable offset approach and lawful radial settlement controls pass.

### R31-F2

A provisional direct or early lateral carrier remains available while the same six-query search looks for a qualified route. In both open cases the fourth lateral query supplies the 4.8 m carrier and produces one strike with 0.6 s movement. The baseline stopped at the direct or first lateral provisional candidate and never debited. Closed flanks consume only the existing query allowance and refuse with the prior target, generation and Hold and zero debit.

### R31-F3

The arriving sample only earns exact-stop validation when the same sample and heading admit at a different observed placement. Every required sample remains checked. A bound restricted route switched to ordinary qualifies the unsnapped 0.04 m lower-floor strike with 0.00444444455 s debit. A stripe at the required X=0.177875012 m sample fails even with height ambiguity outside the arrival region. The baseline admitted and debited the 0.18 m snap in that case. The corrected refusal retains the prior order with zero debit and strikes.

### R31-F4

The complete target-life, actor, turn, pair, equipment/action and command lifetime classification runs once before acceptance effects. A rider click on the horse-owned order’s target refuses on existing active pair work and keeps the horse command, generation 2, both Holds, manual targets and balances. The baseline retired the horse and advanced to generation 4 before any movement decision. Live same-principal continuation keeps generation 2. Terminal fresh controls preserve prior state on refusal, and a successful replacement records one new intent and one strike.

### R31-F5

An ordinary exact-stop request uses the compatible-work deferral and keeps the prior input while the older Swift is live. Once it finishes, the existing deferred carrier debits 0.00444444455 s for the 0.04 m shortened strike. If the rider spends Standard while waiting, deciding-tick checks refuse with no debit or strike. A genuinely restricted Swift overlap and ordinary competing Standard both refuse with intact prior state.

### R31-F6

A delivered X=0.9800/0.9805 m pair collapsed to 0.9800 m checks the future points under adjoining nonzero headings at their own heights. The clear route debits 0.0166666675 s. Cover on the X=0.989 m sample along the adjoining segment refuses before debit and keeps the prior state. The baseline refused the clear route at the blind current pose without reaching that sample. Genuine current-pose admission and prior changed-tail controls remain selected.

### Self-review

The lead traced the dropped click and bounded route qualification, carrier truncation and measured price, delivery and cached waypoint, the active or deferred ownership transaction, and the actual deciding tick through commit or refusal. Live arrival sampling uses the delivered heading and source correspondence. A placement witness cannot waive a failed arrival sample. The final physical position and native attack remain subject to actual admission. The two step limits and existing time allowances remain in force. The accepted persistence paths and frozen feature children were outside the source changes and remain in the guarded checks.

The required guarded Fast and focused gate binds the final candidate, fixture, reader and release DLL in the controller evidence. The measurements here come from the connected offline harness. Native gameplay, visual outcomes, live save/load and rollback remain pending for the integrated-alpha playtest.

## 31. Round 33 correction and self-review

Source `a8d306e574c0fe26c4ba45fc8ce3cb2a7a14f860` follows reviewed candidate `d8253d4d1d5bfb7bff72f3974c124350db9c0b3a`. The controller resumed the specific no-progress stop in the same foreground enrollment with 32 reviews used out of 40. The owner’s verbatim resume instruction is at `owner-continuations/owner-continuation-2026-11-30-round32-resume.md` (SHA-256 `cde8bc827844d92017bfceaa71910d2320123efdab8d469022ad9e3593ed3c06`, ledger sequence 318). Both owner amendments apply. Both PR-6 reviews remain reserved.

The same connected fixture on the exact round-32 source returned 680 passes and 8 expected counterexample failures. The corrected source returned 688 passes. The baseline and corrected log SHA-256 values are `b045c8433c5b8d81daeba4989d67bdf2a98c33b6c6b790f27f281a0689881037` and `cf7d8038f22495f067894a8a7bf6883b990b72aedad52262dfc6d8686d54bf12`. The fixture and harness reader SHA-256 values are `009fd7ef13c67351878000930f925a6036334a11729810d9e0de02a851e3ca67` and `274f975d9d361c1c254eb0fe368e1960638ff0363983d073d8039a05c778159a`.

### R30-F1

Placement revalidation now includes the established point projected onto the current affordable route before the bounded walk can rule out a stop. The exact baseline lost the approximately 0.125 m carrier when the route extended to 0.40 m with placement distinct only at X=0.121–0.129 m. The corrected delivery installed and cached X=0.1249999, settled at Y=4, debited 0.0138888778 s and struck once. The blocked control spends zero.

### R32-F1

A manufactured initial-leg endpoint now uses the live predecessor when the listed predecessor would reverse or skew its plane. The raw lateral steering shift was (0.000598899263, 0.006335718) m, with a radial gap of 0.149535984 m. The baseline generated dot -0.00238479627 approved 0.001 s and struck after snapping approximately 0.15 m. The corrected dot +0.0224103462 and original waypoint dot +1.74811637 leave the raw stop blind. No time, movement, attack or prior ownership was changed. Straight reversal, radial capture and original native crossing controls pass.

### R32-F2

Restricted selection retains the existing bounded queries and candidates for a deciding-tick screen. The farther qualified approximately 0.35 m carrier and blind provisional direct carrier both first deferred with no spend. Each alternative arrived on a distinct normal delivery at X=0.12, cursor 1 and cache 0.12, with prior input intact. The delivered replacement spent 0.0133333327 s and struck once. Closed flanks exhaust the six-query allowance. Closing sight in the alternative's delivery callback produces zero debit, proving that the earlier selection is not authority to move.

### R32-F3

The live placement witness found an approximately 0.1259374 m endpoint inside the X=0.04–0.13 m lower opening on the 0.18 m returned route. The selected carrier rechecks its arrival chord and rings with delivered heading +X. The log records the sampled eyes and the actual 0.04 m unsnapped lower stop, 0.00444444455 s debit and one strike. The pre-fix fallback reached a blind disc and spent zero. The height-independent in-disc coverage control still refuses before debit.

### R32-F4

Changing the same blind 0.40 m carrier to proven ordinary sight before the first debit now authorizes gradual movement. The first stop is X=0.15, the same delivery reaches X=0.40, with 0.0500000045 s total debit, one intent transfer and one strike. The still-blind control preserves prior inputs and spends zero. Restricted, final and genuinely uncertain exact stops remain governed by current tick facts.

### R32-F5

A source-derived correspondence check now covers every moving decision separately from future arrival admission. Under normal delivery both the mutable forced copy and cache agreed at X=0.12 and Z=0.02, while the qualified route stayed at Z=0. The baseline committed and struck on the changed carrier. The corrected check refuses before debit, preserving the prior order. The ordinary source-sample and unchanged restricted-snap positives remain selected.

### Cross-stage checks

The source review traced which point was qualified, how each carrier endpoint and predecessor were generated, how the normal delivery was identified, and which current decision a given allowance and arrival check selected. An alternative is screened using observed inputs, leaves the first debit pending, and is issued through the exact carrier lifecycle. Its independently qualified and normally delivered path must pass the next actual decision. Each attempted alternative leaves the bounded set. Current in-place admission retires queued alternatives. An invalid delivery disqualifies the request before selection. No movement or action is spent by the screening call.

All six verified R31 controls remain in the connected run. The height-independent cover still reaches the required in-disc sample on the bound carrier. Historical steering controls now qualify their endpoint before normal delivery instead of writing both path copies after delivery. Their native steering durations, planar thresholds, and distinguishing execution assertions remain. Accepted step persistence, ordinary future terrain estimates, cleanup and protected neighbors remain within the guarded validation scope.

These are connected offline observations and detached installed-contract checks. Native gameplay, visual outcomes, live save/load and rollback remain pending.

The first guarded gate on `50575bc6a80e52cef05c1c00ade9a2cab5be447c` reached the existing charge helper termination-propagation guard and failed before focused validation. The source correction routes the replacement through the wrapper's same guarded admission block and returns from that wrapper tick. The connected recheck remains 688/0. Both gate outcomes stay in the operator records.

The second guarded gate on `70d644f5f76ac563732eddc5a481b12d339acdf3` passed Fast and all focused children except the lifecycle direct-call assertion. The updated reader traces both native queries through the shared qualifier to the bounded production walker and its diagnostic counterpart. It passes on the existing DLL. The failed receipt remains in ledger sequence 322.

## 32. Round 34 current-geometry and redelivery verification

Source `63089317bd460f5d67c06da137f8348ae92d6a59` follows independently reviewed round-33 candidate `417a328c7c76a9dadfac735975acc267d7d51bc0`. Round 33 verified R30-F1, R32-F4, and R32-F5. The remaining findings below use both owner amendments and the verbatim recorded owner continuation (ledger sequence 318). No separate semantic amendment was selected.

The controlled comparison uses the exact round-33 product sources and the same behavioral fixtures. Three harness-only delegate adapters use the earlier signature in the baseline compilation. The baseline reported 692 passes and 9 counterexample failures. The corrected harness reported 701 passes. Rigorous limitations remain connected offline for combat and detached reflection for the installed contracts. The fixture and harness reader bind by SHA-256 `b0528240a41861a1d2266447b4d6e824cfaef4bccf01db4289639fc44788ac6d` and `274f975d9d361c1c254eb0fe368e1960638ff0363983d073d8039a05c778159a`. The baseline fixture and log bind by `afccc5b0aef553f475d1cc5e69541ec8782c4cae0a94f051c1d53f63ee0b83a4` and `413a734c4f14ead80d41aa1a434b70fbfcb7fd986c19d0676902753b6ee40d81`. The corrected log binds by `981faf5137aa74c38af82aa30831c5b3e0f02d3d500c9f092ea48dda96549700`.

### R32-F1

The 0.8 mm sag in delivered endpoint and cache still gives the installed predictor a negative post-shift dot (-4.20178958e-6) with a 0.149505317 m radial gap. The independent qualified terminal plane denies that completion, with zero debit and strike. An original interior waypoint turned into the carrier's terminal now uses the live preceding connection, with positive post-shift dot +0.0224101655 and zero debit at the blind 0.001 s tick. Genuine radial and native terminal controls pass.

### R32-F2

Existing supported radii contribute separately qualified centres. On the flat route with closed flanks, the first 0.195 m carrier cannot authorize the steered tick. The normally issued 0.148124978 m alternative has a 0.0383803546 m radial gap after its raw shift and lawful native capture for 0.0166666675 s and one delivered strike. It also works when an ordinary accepted order becomes restricted before its first debit. Prior qualified ordinary flank preference remains.

### R32-F3

The bounded 0.04–0.08 m lower opening supplies the 0.0759374648 m centre. Its actual shortened stop reaches X/Z 0.0536959/0.0536959, outside radial capture at 0.058120016 m, with a 0.0119324233 s debit and one Standard spend and attack rule. With upper sight at the 0.18 m queried endpoint, the independent 0.125937417 m lower carrier remains available and gives the unsnapped 0.04 m stop for 0.00444444455 s. The arrival samples under the delivered heading and the retained height-independent cover refusal are in the log.

### R33-F1

Both complete provisional routes participate in the existing bounded search. A blind direct ordinary carrier clears at zero under native-style denial, and the fourth lateral route is independently requalified and delivered, preserving the old target and Hold until its actual 0.00444444455 s shortened tick. It gives one intent transfer and one target-specific rule and Standard spend. Closed flanks refuse with zero debit.

### R33-F2

A heading of -X and velocity squared 81 on the outgoing carrier cannot rule out an established fresh start. The detached installed contract identifies UnitEntityView.StopMoving 06001851 calling UnitMovementAgent.Stop 060018C2, which clears the path and velocity. The actual replacement callback sees zero velocity and the first-tick direct rule, then spends 0.0133333327 s and strikes once. Closing sight at the replacement delivery still refuses with zero debit.

### R33-F3

Normal replacement issuance runs a fresh native query to the selected route's destination, projects the selected centre onto its qualified source, and checks the current grant. When the mount is displaced between selection and issuance, that query returns Partial. The old endpoint remains visible and the reviewed baseline moved after redelivery. The corrected case installs only the first carrier, clears it under denial and preserves both budgets, target, generation and Hold.

### R33-F4

Both actor orderings exercise native-style zero denial with the old path and request cleared. The old carrier remains live at the next command pass and stops before its replacement takes the Move slot. Prior generation, Hold and targets survive both deliveries. The positive ends on exact carrier release, one rule against the intended target and one Standard spend. The blind replacement keeps prior state and spends neither movement nor Standard.

### Combined source review

The longest route is only a qualified opportunity until the carrier is delivered and its current rules allow movement. The chosen ordinary proof keeps priority and smaller bounded centres remain eligible if the current allowance is restricted. An independently screened alternative makes one current native query before it is issued. The existing carrier owner ends before the replacement goes through normal registry and callback delivery. Each redelivery uses the same source correspondence and current target, placement, normalized plane, and spending checks. An early projected direction is never authority to debit. The actual motion check preserves installed completion and both step limits.

The six verified R31 controls and the three round-33 verified findings remain included. The historical speed and heading fixture keeps its bound endpoint visible and excludes other flanks and shorter stops, preserving its original specific steering proposition. The installed stop contract is independently pinned by the native reader (`ce152a23c31491c5a9aa4bcc69c6a718255ae57a7b203431d10e62a8c2be72fe`). The exact gated reader and DLL are bound by the controller receipt. The package and owner playtest still depend on accepted source and PR-6.

The first round-34 guarded gate on `fb07e5222587c46559a16bff5f983a430884f281` passed Fast and all focused children except the lifecycle reader, which still resolved the former single-input revalidator. The updated reader identifies the exact compiled delegate and verifies that replacement issuance requires the current native query and measured grant. The existing guarded DLL passed the corrected reader. Operator ledger sequence 327 retains the failed receipt.

## 33. Round 35 self-review and connected evidence

Product source `ec0f3649cef7b6f579a41a3608aff5f495ccb5b5` follows reviewed checkpoint `f59c9a7d69cebe3a54204e062f27b67fc0b62fd1`. Round 34 independently verified R32-F2, R32-F3, R33-F1 and R33-F3. The existing owner continuation and both amendments apply. The controller remains active under the same enrollment, review cap and amendment identities.

The exact round-34 source with the final fixtures reproduced 12 failing assertions, including the two closing controls whose underlying replacement never installed. The only facade source adaptation was the old RecordingGate interface arity. The corrected production-path harness reports 715 checks and zero failures. The final source and caller inspection followed bounded query retention, current frame versus executable carrier time, arrival proof versus exact settlement, source segment requalification, installed path custody, and one-time acceptance through both command orders.

The click search keeps the proven ordinary choice and the already qualified provisional choices. The available frame duration comes from the same allocation before outgoing path-specific step settlement. It can rank a replacement without permitting movement. Normal issuance queries the selected destination from the current origin, preserves an unchanged source arc or establishes the corresponding segment, and requires the replacement’s own native delivery. The deciding tick repeats the attack plan, entitlement, ownership, current cost, arrival and applicable step checks. A failed required arrival on a provisional route may try a separately qualified source. It cannot make the same route pass by shrinking its invalid disc. The generated terminal’s supplemental predicate tracks the exact delivered path for its lifetime and uses the current live connection each tick. A lawful past debit stays spent.

### Dispositions

- **R32-F1** — The displaced restricted attempt reproduced a native dot of −9.880289e−9 and a 0.149527311 m radial gap. The live-connection dot was +0.0224089529. The repaired result stayed at (0.1498, 0.15) with zero debit and strike. The ordinary second tick reproduced −1.77798156e−5 native and +0.008164559 live, 0.07293502 m radial gap. Only the first 0.008333334 s stayed spent and the false second completion was denied. Prior genuine endpoint, reverse and radial controls passed. The constraint follows the exact delivered path even after the first-tick gate is removed.
- **R33-F2** — The opposed +Z/−Z path yielded no executable movement with 0.0166666675 s still permitted. A separately delivered +X carrier used a 0.00444444455 s ordinary shortened step. The native counter and physical travel both advanced from 0 to 0.04 m with one target rule and one Standard spend. The exhausted counter and sight closed at replacement delivery refused without a debit.
- **R33-F4** — Observed command-pass order was recorded after each actor ran. The horse-first case still held the old carrier after the horse pass. The rider then released it before one normal replacement delivery. Both orderings preserved prior target and Hold through delivery and each produced one commitment, a target-specific attack rule and one Standard spend. The closed replacement spent neither movement nor Standard.
- **R34-F1** — The blind direct carrier deferred at zero. The separately delivered far ordinary flank acquired its current required arrival proof and spent 0.0500000045 s across three ticks before one strike. Closing that arrival specifically at the replacement callback still produced the second installation, zero debit, zero rules and one unchanged prior order.
- **R34-F2** — With approximately 0.20 m of current entitlement, the 0.194900513 m carrier missed radial capture by remaining 0.0506847724 m away. Normally redelivered 0.148025513 m carriers captured and struck under final ordinary and final-counter step decisions. The ordinary debit was 0.0170273781 s. The step native counter moved 1.324→1.47724724 m and actual travel 1.20→1.34802556 m.
- **R34-F3** — The proven ordinary flank remained preferred and travelled on one carrier for 0.0500000045 s. Applying the restriction after that same initial delivery exercised a new complete direct query, a separate 0.12 m upper carrier, a 4 m final surface, one 0.0133333327 s debit and one strike. The existing accepted intent persisted through both deliveries, with one intent start overall.
- **R34-F4** — The 0.84 m lower opening remained available and its live steering missed the near visible window. Normal redelivery of the retained 0.05093749 m choice yielded the unsnapped (0.0500000045, 0.0500000045) m stop for 0.0111111123 s and one strike. The earlier single-window and height-independent covered-sample controls passed.
- **R34-F5** — A 0.0005 m +X displacement occurred between binding and selection. The record includes the Complete query from (0.0005, 0) and the replacement 0.148125 m endpoint, a 0.038277 m radial capture, one 0.0166666675 s debit and one strike. The separate displacement to a Partial query still had zero debit and strike.
- **R34-F6** — The unchanged source retained the corner and selected/reissued (0.12, 0.007975467) m endpoint. Three vertices were observed through the normal callback. The shorter tick landed in the slit at (0.100000009, 0) m and cost 0.0111111123 s, with one target rule and one Standard spend. On the exact reviewed baseline the same selected route redelivered with two vertices and the blind corner terminal, zero debit and zero strike.

The focused gate selects the installed movement and lifecycle readers, production-path harness, accepted movement and migration controls, Mounted Shield and its icon, Mounted Archery, and the existing loader and profile checks. The connected fixture uses the normal command and path callbacks over the offline native-shaped harness. Game movement, visuals, live saves and rollback remain owner playtest observations. No Kingmaker process was launched.


## 34. Round 36 self-review and matched connected evidence

Product source `c98110c98e7915013a1c393df8c262c87fb6aa21` follows exact round-35 source `328c273cf84b791b586c219e44b7731afb5535d6`. The owner’s verbatim continuation is recorded at ledger sequence 334. The existing enrollment and both amendments remain in force.

The final identical connected fixture was run on the exact round-35 source and the repaired product. Baseline 716/10 and repaired 726/0. The inherited UnitMoveTo force-finish is independently derived from the installed assembly and both actor passes succeed on both sources with the repaired fixture. Raw baseline and corrected excerpts are part of the reviewed source. The focused suite also retains the accepted R31, round-32 and round-34/35 controls.

The manufactured terminal predicate now uses the observed native radial test or the shifted position crossing the plane of the live connection. It runs again on later ticks while the same generated terminal is delivered. Genuine native terminal status requires the exact original final occurrence and unmodified terminal geometry. An ordinary first debit with unsafe completion may move only for a separately validated safe, nonzero part of the current frame. A displaced ordinary carrier with no safe part can use a fresh qualified query to its established endpoint. Previously spent movement is unchanged.

Selection keeps ordinary preference separate from collecting existing bounded stops. Each alternative rechecks its actual arrival region and any failed sample still inside it, before and after normal redelivery. Current steering and available time select an alternative without passing those inputs as its debit. The fresh Complete query matches the ordered source occurrence, otherwise it runs existing bounded discovery on the returned source. A lawful native radial capture can use the independent step settlement check without substituting a nominal travel envelope for its physical result.

- **R32-F1** — The 0.018 s baseline physically jumped to the generated endpoint after a native false plane crossing. The corrected first tick recorded a 0.106334709 m radial gap, a negative delivered dot and a positive live dot, then spent zero. With original vertices 0.149999/0.1502/0.1506, the actual starting source occurrence remained interior despite a negative last-plane dot. The generated carrier again refused, preserving ownership. The one-millisecond, prior second-tick and genuine native terminal/radial controls passed. The later-denial row retained the first 0.008333334 s.
- **R33-F4** — The read-only Kingmaker 2.1.7b assembly has MVID 07fa1e4d-8618-41b3-9b8d-faa17d3b26f7 and SHA-256 3b6450ffec440e296e586f71c711b195aed144b28d53e1cbb29406d18fef5afb. TickCommandTurnBased 0600911D takes IL_0118 → IL_01AA on not-close, then the inherited ShouldUnitApproach 06002786, issued NextApproachTime, WantsToMove=false and Success result. The horse pass finishes and removes the old exact command, with its act marker true and queue cleared. The rider-first pass removes it through the wrapper's interrupt. Both sequences delivered the replacement once, preserved prior target/Hold through delivery and spent once for one target-specific strike. The same corrected fixture passed on the baseline, establishing the earlier evidence gap.
- **R34-F5** — The preferred centre missed after moving −0.01 m along X. Its raw radial gap was 0.07508334 m. From that live origin the native query returned Complete, the separate 0.148125 m endpoint installed and produced a 0.0416715 m radial gap. The actual raw (0.1299519,0.03750003) settled lawfully, spending 0.0166666675 s and one Standard. The Partial refusal and both independent step limits passed.
- **R34-F6** — A 9 mm changed Complete path retained source segment 2 and z=0.007975474 m, changing source arc from 0.127975464 to 0.136975467 m. An independent 15 mm shift made ordered correspondence unavailable and ran fresh bounded qualification, selecting segment 2 at arc 0.142975152 m. Both normally installed three vertices and stopped in the slit at X=0.100000009 for 0.0111111123 s and one strike. The unchanged-source and Partial controls passed. The old source instead redelivered the blind two-vertex corner.
- **R35-F1** — The opposed outgoing carrier had zero shift. A freshly delivered same-source 0.148125 m stop took one 0.0164583325 s debit and one strike. Closing the far 0.84 m opening before debit retained the disjoint 0.05093749 m stop, which took one 0.0111111123 s unsnapped tick and one strike. Prior ownership survived until the new carrier's commitment. Overlapping required cover still refused without spending.
- **R35-F2** — The same Complete +X route supplied both the ordinary 0.3500006 m carrier and the 0.12 m upper snap. Ordinary preference took 0.0500000045 s across multiple ticks. Restriction before debit yielded a separate Complete direct query and delivered X=0.12 at height 4, with single 0.0133333327 s debit and target strike. The independently queried ordinary flank control also passed.
- **R35-F3** — The planning checks saw both upper windows. The 30-degree incoming turn placed the near eye around (0.06965,5.6,0.03864), blind. The farther 0.12 m endpoint survived reissue; actual eye (0.109647229,5.6,0.03863703) saw the target, with a 0.0138036823 s debit and one attack/Standard spend. With both actual turning eyes blind, the owner input survived and there was zero debit and strike.

The early restricted displaced refusal was moved from −0.05 m to −0.09 m. The smaller positive alternatives now make the original −0.05 m case a lawful radial capture under the existing contract. The new refusal remains beyond radial capture. The reverse-approach controls still check the original live connector and its obsolete forward sample, and now verify lawfully reissued movement where the former full tick would falsely snap. The visible oblique control moved for a 0.000111110508 s guarded portion of the actual tick and exercised the same checked live chord.

[Matched raw evidence excerpts](PR-2-round36-connected-evidence.md). The native game, visuals, live save/load and rollback remain pending for owner playtest.

## 35. Round 37 terminal, step and replacement decisions

The foreground run continues under owner amendments 1 and 2, amendment revision 2 at SHA-256 05ee06021506b628287a0bb2ce239c61bc79287f29a11bae861fbb44f63358f1. The owner's verbatim round-35 continuation is recorded outside the controller transcript. Program ledger sequence 334 binds it to the supported resumption.

| Finding | Baseline and corrected connected observations |
| --- | --- |
| R32-F1 | Actual delivery changed the cache by 0.8 mm or replaced the real predecessor after source-start collapse. Both formerly settled the exact 0.15 m native source terminal and spent the restricted tick. Both now refuse the manufactured completion before debit. An unchanged oblique native crossing keeps the original predecessor and lawful strike. The previous displaced, longer-tick, interior-occurrence, later-tick and radial controls remain selected. |
| R36-F1 | On the same nonfinal oblique step the reviewed source returned 2.21654773e-7 s for 1.41561031e-6 m and set immunity. The correction rejects that duration. An independently requalified and delivered live connection then returns 0.01666689 s with native counter 0.150002 m and settled physical travel 0.200000629 m, within both limits, and strikes once. |
| R36-F2 | The farther 0.12 m segment-heading eye is blocked. A geometric upper sample reaches exact validation and its actual turning eye at (0.109647229, 5.6, 0.03863703) admits one strike with 0.0138036823 s debit. The matched control keeps both actual eyes blind and spends zero. |
| R36-F3 | The Complete requery adds a collinear 0.30 m waypoint beyond the established 0.125 m upper stop. The review baseline drops the candidate. The repaired discovery validates the old sample on its unique new source leg, delivers it as the first segment and debits 0.01388888 s for one strike. The same fixture with the height window closed spends zero. |
| R36-F4 | A proven 0.194900513 m carrier's final ordinary and counter-final step ticks miss under the observed +Z steering. After native denial and rest, their new 0.148025513 m carrier delivers and commits from its own tick. The closed 0.19 m stripe also admits a replacement whose required disc is clear. The overlapping, height-independent arrival refusal remains selected. |
| R36-F5 | A 0.06–0.09 m range admits multiple forward-only witnesses. The reviewed source exhausts replacement attempts sorting restart-only witnesses ahead of the turning strike. The corrected ordering delivers 0.06 m, then the 0.12 m observed-steering choice, with one debit and one Standard spend. |
| R36-F6 | A bounded first flank requery is Partial. The baseline cancels before trying the second. The correction issues from a separate Complete requery and normally installs the second flank at (0.138835967, 4, 0.007933484), with prior input intact until one intent transfer, one debit and one target-specific strike. With both flanks and the fallback Partial, only the original carrier was delivered and no debit, strike or transfer occurred. |

The click and first carrier still start with independent Complete-route qualification and its current grant and plan. A planning height difference admits additional bounded settlement candidates. Actual placement and heading still decide the strike. The geometric upper witness needs a settlement, so the ambiguity of that witness gives no authority to strike at an unrelated unsnapped stop.

Latest delivery identity and cursor precede movement admission. The terminal constraint records the source occurrence, planar predecessor, endpoint and delivered index. The exemption also requires the actual cache and native predecessor to be preserved. The lifetime hook retrieves its constraint only on the exact delivered path and runs before allocating any later debit. The existing step classifier is used for all resolved step candidates and safe ordinary shortenings.

A rejected arrival sample follows a replacement that still covers it. Preview ranks established ordinary proof ahead of observed-stopping and restart-only possibilities when the current mode permits ordinary travel. Each change of carrier needs current-origin requalification, its own delivery and current-tick authorization. Identical native queries share a non-Complete response. A failed stop on a Complete source leaves other stopping choices available. Query, grid and redelivery limits stay in force. Older final-approach refusal controls now explicitly return Partial on replacement queries, assert the original candidate's failure and require zero spend when neither path qualifies. For an already accepted ordinary order normal cancellation retires its generation without another intent start.

The matched connected fixture recorded 728 pass / 11 fail on the exact round-36 product and 739 pass / 0 fail on the correction. The extra baseline assertion on the all-Partial case records that the historical controller never reached the second query, alongside its zero spend. See [matched evidence](PR-2-round37-connected-evidence.md). Round 36 independently verified R33-F4, R34-F5, R34-F6 and R35-F1 through R35-F3. Their connected controls, the six verified R31 corrections, persistence and protected neighbors remain in the prescribed gate. Offline evidence covers finite samples and observed fixture inputs. Loader startup, native gameplay, visuals, live saves and rollback remain owner observations.

## 36. Round 38 source occurrence, actual stop and replacement checks

The enrollment and both owner amendments remain in force. The verbatim round-35 continuation and its supported foreground resumption remain in ordinary records at ledger sequence 334. Round 37 closed the step-floor, final-tick replacement, observed-steering ranking and Partial-flank findings. The seven remaining dispositions below were rechecked on common production boundaries under amendment revision 2.

| Finding | Baseline and corrected connected observations |
| --- | --- |
| R32-F1 | Source cursor 1 is on the coincident interior P in [P,P,E]. Normal delivery collapsed it and assigned cursor 1 to E. The reviewed source shifted about (0.00634,−0.00060) m and settled 0.15 m away for 0.001 s. With a 0.149527326 m remaining radial gap and the live plane still ahead, the correction refuses the snap, spends zero, retains prior input and fires no rule. The unchanged native terminal and radial controls still pass. |
| R36-F2 | The 0.12 m sample's horizontal and settlement placements both yield Y=4 while its forward-facing eye remains blind. The retained turning candidate delivers and the actual eye at (0.109647229,5.6,0.03863703) admits one target rule and one Standard spend for a 0.0138036823 s tick. The turning-eye blind control spends zero. |
| R36-F3 | A Complete query extends the original forward upper leg to 0.30 m, then overlaps the same X/Z projection with a lower return. The reviewed source loses the established 0.125 m sample and cannot strike. The corrected source supplies the established sample on forward segment 1 only, reissues it through normal delivery, debits 0.01388888 s and strikes once. Closing the window spends zero. The neighboring and shifted bend controls remain selected. |
| R37-F1 | The reviewed source normally delivers the 0.12 m replacement but vetoes every unsnapped candidate. The delivery callback closes upper sight and opens the actual lower eye before debit. The corrected restricted check uses the physical stop (0.0363069326,0,0.013214645) and eye (0.022626128,1.6,0.0508023463), returns 0.00444444455 s and spends one Standard. Closing that lower window preserves prior input and spends zero. |
| R37-F2 | Opposed −X steering yields no representable outgoing step with 0.0222222283 s of available frame allowance. The correction denies the first carrier, observes rest on independent delivery of 0.148025513 m, and strikes once after the native counter moves 1.324→1.47202551 m and physical travel 1.2→1.34802556 m. The exhausted-step case still refuses. |
| R37-F3 | A Complete first flank is either at native arrival radius on the blind lower pose or consists of one point. The reviewed candidate cancels without trying the second. The corrected loop counts one arrived choice or one unusable query respectively, qualifies the distinct Complete second flank, delivers independently and retains prior input until one commit and one target-specific rule. The all-Partial control spends zero. |
| R37-F4 | Changing the endpoint from Z=0.0008 to 0.002 on the same held path formerly let a second tick snap and strike. Shortening the same path under cursor 1 formerly raised ArgumentOutOfRangeException. The corrected later hook checks shape, cursor, cache, corresponding active vertices and qualified terminal before any exemption. Both cases retain the first 0.008333334 s debit with no extra debit or strike. Independent paths continue through their own native step and ownership rules. |

The terminal exemption requires an untouched source occurrence before coordinate and cache agreement can establish its plane. When a carrier loses correspondence on its current delivery, the movement hook denies that tick. The ledger still keys this check to the exact installed Path object. The historical later-step harness controls inject a separate Path for their independent geometry. Their thresholds, counter and physical checks are unchanged.

Source selection keeps acquisition evidence provisional. A local equal height does not veto a turning choice on the bounded terrain route. A specific arrived candidate can fail without invalidating its other stop choices, and a Complete response with no issuable positive connection can retire its identical query group. On the current restricted carrier, actual strike admission and measured spending are authoritative for both snap and unsnapped stops. In ordinary mode the required arrival and retained-sample checks still precede exact validation. A provisional height-only witness with unresolved ordinary arrival still needs settlement. The R31-F3 height-independent cover refusal continues to spend zero. A zero outgoing step duration can consider a replacement only with remaining frame entitlement and a physical remainder above the established floor. That candidate still requires its own current-origin qualification, normal callback, actual stop and both step bounds.

Matched runs gave 742 pass / 9 fail on the reviewed baseline and 751 pass / 0 fail on the correction. The focused compiled readers passed on the updated DLL before the exact controller-managed Fast gate. See [matched connected observations](PR-2-round38-connected-evidence.md). Terrain outside the deciding tick relies on the finite navigation-surface estimate in owner amendment 2. Loader launch, gameplay, animation, live saves and rollback remain owner-playtest observations.

## 37. Round 39 bounded turning discovery, issuable carriers and terminal progression

The foreground resume of the round-38 stop is recorded in ledger sequence 347. Both owner amendments, the 40-round cap and both reserved integration reviews remain in force.

| Finding | Matched connected observations |
| --- | --- |
| R36-F2 | The reviewed source returned no carrier on a wholly flat 0.12 m Complete route with only the turning eye open. The corrected restricted click and ordinary click followed by restriction each deliver one 0.12 m carrier, reach eye (0.109647229,1.6,0.03863703), return 0.0138036823 s and spend one Standard. Both placements stay at Y=0. Closing the turning eye retains prior input with zero spend. |
| R37-F2 | The opposed first step returns zero with 0.0222222283 s still available and fails the 0.19 m arrival stripe. The smaller independent 0.148025513 m delivery starts from actual rest. Its native counter moves 1.324→1.47202551 m, physical travel 1.2→1.34802556 m, and one intent transfer, target rule and Standard occur. Exhausted-step and overlapping-cover controls remain. |
| R37-F3 | The nearer flank requery returns 0→+0.0025→−0.0025. The 0.0075 m arc lies wholly inside minimum 0.003125 m arrival proximity. The baseline uses the retry bound on the unusable group. The correction counts one group failure and normally delivers the distinct Complete second flank, with 0.0154513838 s debit and one strike. Individual-arrival and all-Partial controls remain. |
| R38-F1 | Opening only the lower eye before replacement selection and, separately, removing restriction on the 0.12 m delivery both lead to the same exact unsnapped stop (0.0363069326,0,0.013214645), 0.00444444455 s and one Standard. The ordinary case first earns its current ArrivalNeedsExactStop verdict from the independently successful lower arrival samples. Both closed-window controls and the height-independent covered-arrival refusal spend zero. |
| R38-F2 | After a Complete requery raises the new forward end to (0.30,4.06,0), source segment 1 supplies the known horizontal sample at fresh navigation Y about 4.025. Normal delivery settles on physical Y=4 and strikes after 0.01388888 s. The closed, lower-return and shifted-corner controls remain. |
| R38-F3 | Native stand-in source [P,P,A,E] progresses 1→2→3 and the connected delivery [P,A,E] progresses 1→2. Both pass A before the genuine terminal crossing. The predecessor and cache match, the raw terminal plane is crossed outside the 0.149535373 m radial gap, and the held carrier returns and debits 0.001 s after a lawful 0.0500000045 s prior spend. The target receives one rule and one Standard. The initial collapsed [P,P,E] case still spends zero. |
| R38-F4 | A 0.002 m Complete upper direct route and blind lower current pose yield to an independently discovered 0.12 m upper flank before initial delivery. The old input remains intact at callback and one strike follows 0.0133333327 s debit. Closing the flank spends zero. The separate actual current-pose attack remains covered. |

Turning discovery uses the bounded existing route centres and tests each candidate under the known incoming heading and its installed steering target. A terrain witness governs the terrain-specific fallback and cannot veto this independent direction evidence. The plan remains provisional. The deciding tick uses actual steering, physical placement, allowed duration and admission.

All four exact-stop callers use the same evaluator without the discovery snap flag. The actual delivered restricted decision checks corresponding source geometry. The actual ordinary paths first satisfy the independent delivery and required-arrival checks, including every relevant failed sample that remains in the new disc. A verified elevation witness at the same required sample can earn exact-stop evaluation. The observed and restart previews can rank an unsnapped stop, while the new carrier's current-origin qualification and normal delivery must independently pass the actual gate. The covered-arrival baseline in this round exposed why unrelated terrain evidence cannot populate a deck of turning endpoints. Each independent turning endpoint now needs its own heading witness.

The failed-arrival and zero-duration returns both use the remaining step/frame entitlement. Request failures such as a mismatched plan end the request, a particular arrived choice leaves other choices available, and an unusable native response retires its matching query group. Initial collection and replacement qualification both use point-command proximity. The minimum-radius disc contains an entire affordable prefix when it contains the prefix's vertices, even when the arc is longer than the radius. The preexisting actual in-place path stays separate. The six redeliveries and native query/grid limits stay in force.

The existing source-index mapping records the exact terminal and its corresponding predecessor. A collapsed prefix still cannot grant a first-tick exemption. After actual native advancement past an unchanged common predecessor, that predecessor and the matching source terminal can supply the native plane. Count, cursor, cache, active vertices and endpoint checks still run on the same held path before the later exemption. The independent successor and prior-spend behavior remain covered.

Matched runs gave 756 pass / 9 fail on the reviewed round-38 source and 765 pass / 0 fail on the correction. See [raw matched evidence](PR-2-round39-connected-evidence.md). Future ordinary terrain remains the finite planning estimate authorized by amendment 2. Gate and harness evidence does not observe loader startup, gameplay, animations, live saves or rollback.

## 38. Round 40 delivered steering, movement windows and fresh route choice

Both owner amendments and the original cap of 40 remain in force. Ordinary program ledger sequence 347 binds the verbatim round-38 continuation to the supported foreground resume. Round 39 verified the opposed-step/failed-arrival recovery, bent close-response group, shared unsnapped admission, fresh navigation-height sample and initial unusable-route fallback.

| Finding | Matched connected observations |
| --- | --- |
| R36-F2 | On the flat 0.12 m route, both placements stay at Y=0. The heading is +X when planning and changes to 30° only in the normal delivered tick. The flat restricted, ordinary-to-restricted and two-floor forward-blind cases reach the heading-specific eye and spend once. The flat lower-eye case admits the actual unsnapped stop at (0.0363069326,0,0.013214645) for 0.00444444455 s. Closed eyes and the height-independent required-arrival control spend zero. |
| R38-F3 | The reference [P,P,A,E] still selects A after the same three 1/60 s windows that advance the held [P,A,E] to E. The earlier implementation snapped on the subsequent 1 ms crossing. The correction denies that deciding tick, retaining the three prior windows. Four shared windows allow both paths to select E. With [P,A,A,E], matching positive windows pass both A occurrences. Both genuine crossings retain their prior debit and add 1 ms and one target-specific strike. Initial [P,P,E], changed cache and predecessor, invalid endpoint and cursor, and independent successor controls remain. |
| R39-F1 | With −0.01 m outward displacement and opposed steering, the 0.194900513 m outgoing carrier costs 0.204900518 m and refuses against the approximately 0.20 m grant. The independently requalified carrier to 0.148025513 m fits. The native counter moves 1.324→1.4820255 m and physical travel 1.20→1.35802555 m. Prior input survives until one transfer, one target rule and one Standard. The exhausted and failed-arrival cases remain selected. |
| R39-F2 | At X=0.118, the X=0.12 near projection is already arrived. The fresh first flank ending at X=0.125 can support a distinct X=0.1215 carrier. Both the ordinary query origin and the snapped listed X=0.12 start deliver that moving choice once. The second flank is configured Partial on reissue and is unnecessary. The whole-close group, independent Partial fallback and exact in-place controls remain. |

Ordinary and independently witnessed choices keep preference. For the mounted geometry where rotation can change the body's or eye's planar offset, the existing finite centres can retain a blocked but range-qualified stop until deciding steering becomes available. A planning heading earns preference only. No direction or terrain observation at click sets movement or attack authority. The old isolated closed-flank test continues to require no ordinary proof, and its connected companion now follows a provisional direct carrier through the actual refusal. It asserts unchanged position, prior target, Hold, generation and native balances with zero strikes.

The exact evaluator remains common to all four callers. Ordinary movement still requires independent delivery and applicable arrival sample proof, including required retained samples. The current physical stop still supplies the actual attack decision. A step whose outgoing path is over the grant can retry only under preserved current entitlement, and every candidate still has the strict measured cap, an independent current-origin query and its own delivery.

The approach's exact in-place status now comes from current native admission. An arrived projected moving choice can instead trigger bounded rediscovery on the same Complete response. Each requalified stop uses native proximity from the current physical origin, even when its generated start and endpoint happen to coincide. Point-command issuability and query group limits remain shared with the initial carrier selection.

The later-movement terminal exemption still validates the live held path count, cursor, cache, active vertices and end. For a compressed native-source terminal, the existing installed-tick calculation records the source's waypoint occurrence only on positive windows actually returned to that exact held delivery. The returned duration and observed steering facts are used. A refused, failed or future window establishes nothing. A cursor mismatch or unreadable input invalidates supplemental source proof. The resolved actual path, native radial rule and live completion-plane protections remain authoritative; tracking cannot allocate movement or start an attack.

The exact reviewed round-39 baseline recorded 766 pass / 10 fail using the final fixture. The correction recorded 776 pass / 0 fail. See [matched evidence](PR-2-round40-connected-evidence.md). Unobserved ordinary terrain remains the authorized navigation estimate. Loader startup, gameplay, visual behavior, live saves and rollback remain owner playtest observations.

## 39. Round 41 held-waypoint passage and bounded pre-commitment recovery

[Matched connected evidence](PR-2-round41-connected-evidence.md) gives the source, fixture and reader identities, baseline failures, corrected runs and refusal controls. The round-40 source recorded six distinguishing failures. The corrected source recorded 785 passes. The owner authorized the 40-to-50 resume under amendment revision 2 in the ordinary continuation records (SHA-256 `0dcb9199f2fbcd4ff5497d6661a770dce14abb9f4c7599a2446c47a17fd141a6`). The same enrollment and both reserved integration reviews were preserved.

| Decision | Consumers and supporting controls |
| --- | --- |
| A bounded forward centre within the existing range and attachment checks stays available to the deciding tick. | `ExactStopCandidates` is shared by initial discovery and `Requalify`. Earlier ordinary, terrain and positive heading evidence retains preference. The remaining unresolved tier remains provisional both with and without forward sight. The flat forward slit preserves the 0.12 m steer-and-settle choice. A centred rider moves off the chord at the actual 0.0363069326/0.013214645 m stop. Closed windows and a covered required arrival sample spend zero. |
| Retaining an issuable projection preserves fresh stopping choices. | `Requalify` still prioritizes a corresponding, affordable projection outside native proximity. The fresh Complete response independently supplies bounded ordinary and exact choices. Previous candidates from other native queries remain available. Old same-query entries yield to the fresh set and the selected established occurrence. The bounded rejection history compares the exact source and carrier vertices, arrival radius and native query. The old 0.12 m carrier was issued and refused without debit. A new 0.1238125 m carrier on the same Complete flank independently qualified, delivered and struck once. The closed fresh window spent zero. Already-arrived, snapped-start, Partial and actual-pose in-place controls remain covered. |
| A carrier-specific first-debit cost, arrival or executable-duration failure can recover across movement modes. | `EvaluateFirstTickDecision` sends these failures to `QueueAlternative` using the preserved positive frame, current grant and remaining step travel. It still checks the current turn, target, plan, rider entitlement, exact carrier, and independent source/delivery geometry before considering recovery. A failed sample accompanies the request to later required-arrival checks where applicable. Stronger proofs are previewed first. An unresolved turning alternative needs observed steering evidence to rank, and remains provisional through delivery. The non-final 0.204900518 m outgoing path spent zero against the 0.200000525 m grant. Its 0.158025518 m replacement qualified from X=-0.01 and moved twice after its single commitment. The larger arrival-stripe failure recovered on the separate smaller region. Covered and exhausted controls spent zero. |
| A collapsed carrier can use a source terminal plane only after the corresponding source occurrence is established. | The exact held path supplies the current cursor, predecessor and cache. The adapter records only a positive window returned to that held delivery. The source and held movement results use their own preceding positions and directions. The full observed horizontal change relative to the held trajectory is applied to the source trajectory before applying native passage for that granted window. No generic distance threshold obscures the installed 0.1 mm test or a plane sign. The 0.4 mm shift leaves the reference source at the duplicate, with a 0.4066897 mm pre-shift gap. The subsequent 1 ms crossing adds zero debit and no strike. The equal-window interior, prefix duplicate, predecessor duplicate, later origin reset and altered held path controls remain covered. |

The original carrier geometry and observed failure remain part of the historical controls. Where an earlier control had assumed no other carrier could execute, the case now supplies Partial responses to replacement queries after the originally selected carrier is bound. The original arrival-sample or grant diagnosis is still checked, together with zero debit, zero attacks, unchanged prior target and Hold, and completed refusal. Separate round-41 positives allow normal Complete replies to prove the newly authorized recovery. The older planning-only controls still require absent ordinary proof. The connected controls additionally verify that a provisional miss keeps resources and prior input. The exhausted-motion control exhausts both possible native input modes.

Self-review followed click discovery, requery and occurrence correspondence, normal delivery, current grant and steering, geometry, ownership, native debit, settlement and strike. Checked both exact and ordinary first-debit branches and the later held-carrier terminal check. Previews add no movement and accepted ordinary orders retain native waiting and exhaustion. The source proof makes no forecast of future windows. The recorded observations are offline and leave the owner playtest pending.

## 40. Round 42 arrival evidence, current choice ranking and source passage

The round-41 source is c546970d95d5fc2566f935a3694fa42ff60d9874. Ordinary owner continuation SHA-256 2a740b18ea390e5a680d8413dcb8024fac48a5b09996e33a49ac2ea7b6417e25 and program ledger event 360 bind the supported foreground resume. Both owner amendments remain in force under revision 2. Spending at resume was 41 of 50 PR-2 reviews, with both PR-6 reviews reserved.

The [matched evidence](PR-2-round42-connected-evidence.md) records six reproduced findings, including both restart pass orders and the Partial and over-grant query omissions on the reviewed source. The corrected source passes all 801 connected assertions. The identical fixture reports 791 passes and ten expected failures on the round-41 source.

| Finding | Changed decision and connected observations |
| --- | --- |
| R38-F3 | The source and held trajectories keep their own positions and headings. The adapter records only the positive window actually returned to the exact held delivery. On a common preceding planar pose, a shared absolute placement and equal translation agree. A changed observation after the trajectories diverge leaves source passage unproven. With the absolute placement at the duplicate plus 0.00012 m Z, both independent tests still select cursor 2 and their caches refer to A and E respectively. On the subsequent 1 ms request, the baseline spent 1 ms and struck. The correction retains 0.04748865 s of previous spending, returns zero and produces no target rule or Standard. |
| R41-F1 | Remaining-route validation records a failed sample's role, qualified source and segment occurrence. For another carrier's required region it preserves route occurrence, projects onto the represented current leg and uses that leg's heading and applicable placement. The retained +X sample at X=0.9810102 gives eye X/Z=(0.9810102,0.07). The final +Z heading would evaluate X/Z=(0.9110102,0). The blind incoming eye blocks both overlapping discs even though the smaller grid misses the sample. Opening that eye permits the 0.025 m disc, and a separate 0.025 m region excluding the failed point also proceeds. |
| R41-F2 | Alternative preview compares current ordinary arrival proof, observed-steering exact proof, and supported restart exact proof in that order. Historical provisional status is used only to break a tie at the same evidence rank. The ordinary X=0.29531306 replacement lies beyond the first 0.15 m frame and moves over two windows. The restricted X=0.12 replacement is delivered after the outgoing denial. The rider-first pass interrupts the old carrier and the horse-first pass completes it successfully. Both yield one commitment, one target rule and one Standard. Closed counterparts spend zero. |
| R41-F3 | Requalification projects each still relevant sibling once against the same fresh Complete response. It requires source occurrence, current height and geometry, strict measured cost and point-command proximity. It combines projected siblings with fresh candidates, retaining distinct stopping choices even when they share a query. At live X=0.0004, the fresh regular samples miss the established 0.12 m window. After the 0.08 m delivery fails, the retained 0.12 m sibling is requalified, normally delivered and debited 0.0132888891 s for one strike. Closing the final window spends zero. |
| R41-F4 | A forward centre's range or executor offset does not decide another physical position. The finite exact-stop collection uses the current origin, available travel and existing pair reach when excluding range. It preserves centre geometry, cost, proximity and native-availability checks. The flat centred rider is outside pair range at forward samples (2.956 m). Normal delivery supplies the turn. Native admission at the actual unsnapped stop at X=0.0363069326, Z=0.013214645 sees 2.9427855 m and approves 0.00444444455 s. Moving the target outside actual range preserves prior input with zero spending. |
| R41-F5 | Displacement can make a saved geometry preview inconclusive. An independently discovered goal then remains eligible for a bounded current-origin query behind choices with current proof. The bent flank is originally discovered at 0.5415476 m. Its old geometry from the new origin would cost 0.5417475 m. At X=-0.01 it obtains a new 0.160000011 m Complete route within the approximately 0.20 m grant. The outgoing carrier spends zero, prior target and Hold survive delivery, and the new carrier executes once. Partial and unaffordable fresh replies never authorize a debit. |

### Joint caller review

- Initial discovery still checks actual in-place admission independently. Forward-centre range establishes nothing about another physical stop. Exact collection uses the existing finite centres, cost and attachment evidence. A stronger ordinary heading or terrain witness can still qualify preference. A retained unresolved entry has no movement or attack authority.
- EvaluateRemainingRoute distinguishes an actual-pose, route, disc or settlement failure. The recorded source segment and role accompany the request when a carrier-specific failure queues a replacement. The route test recomputes current navigation placement, delivered or cached live heading and corresponding remaining source occurrence. A retained route point still on a required leg is checked under that leg's heading. A ring sample uses the new disc's heading and placement. The independently checked current pose and settlement remain required. A witness at a currently applicable live sample can earn exact evaluation under amendment 2. A failed required sample cannot. A region excluding a former relevant sample still proves its own geometry.
- QueueAlternative compares all eligible current previews before selecting. Historical discovery status grants no authority. A planar displacement can invalidate cost or sample conclusions on saved geometry. A rank without current proof grants only the opportunity to call Requalify. It spends none of the frame or either counter. Query group failure, refusal of one actual carrier and request-wide identity failures retain distinct scopes.
- Requalify uses the same Complete response to project eligible siblings, retaining the source occurrence and recalculating fresh represented geometry and cost. A missing or ambiguous occurrence does not license the old projection. Fresh sampling stays bounded. Same-query choices are equivalent only when source, represented carrier, occurrence and arrival radius agree. Requerying after a delivery refusal remains part of the existing separate installation transaction. The six-attempt limit, whole-query proximity group retirement, and independent Complete or Partial outcomes are unchanged.
- Delivery and actual first debit still check current actor, target, plan, turn, entitlement, carrier ownership and independent source-to-delivery geometry. A preview can reserve a candidate for normal delivery, then actual movement mode, steering, placement and both step checks decide. Closed alternatives leave the prior command, generation, target, Hold and resources intact. Success transfers intent once. Ordinary movement after a lawful commitment keeps native spending, waiting and termination.
- The terminal change keeps the compressed representation. Retaining every occurrence would change the path selected by the native stand-in. In the source-interior absolute-placement case it would substitute an unsnapped moving tick for the held path's false completion test. The correction leaves the reference and delivery independent and withholds the supplementary exemption when source passage cannot be established from the observed change. It does not infer an unobserved transform or use a smaller tolerance. A terminal occurrence already established on granted windows survives later placement. Both imminent and later consumers still require the held carrier's identity, count, cursor, cache, active vertices and endpoint. The native radial capture and lawful-plane paths remain. If progression is inconclusive, the optional exemption stays unavailable for that occurrence. Previously spent movement stays spent.
- Earlier isolated grant, displacement and opposed-turn refusals receive Partial replacement responses after normal initial delivery. Those controls still require the original carrier's specific diagnosis and zero debit, zero strikes and unchanged ownership through refusal. Separate current-evidence tests permit Complete replies and assert actual replacement delivery and one commitment. The unchanged and shifted-corner controls still retain source occurrence 2 and deliver 3-vertex carriers.

This is offline behavior and installed-contract evidence. The owner playtest still covers loader startup, native gameplay and spending, seating and animations, protected mount and feat behavior, live save/load and rollback.

## 41. Round 43 active source lifetime and current qualification

The round-42 source is b5a9d45d4b9ff0c399a84b53ee0061606781d1eb. The independent reviewer verified R38-F3 and R41-F1 through R41-F4. The controller remained in development at 42 of 50. Program ledger event 363 records the verdict and the two reserved integration reviews. Both owner amendments remain in force under revision 2.

| Finding | Decision and connected distinction |
| --- | --- |
| R42-F1 | A source terminal cursor establishes a selected occurrence. It may subsequently finish. Source provenance evaluates every granted positive window through the same held delivery, including windows after source terminal selection. In the independently translated prefix-duplicate control, the source starts the 0.0001 s window about 0.04031 m from E while the held path is about 0.05888 m away. The source finishes and the held path remains active. The later 1 ms crossing spends zero and produces no target rule or Standard. The genuine active-terminal control and prior lawful spending remain covered. |
| R42-F2 | A retained arrival sample carries its source occurrence. Revalidation projects that point along the source axis onto the live chord from (0.96,0.02) to (1,0). The required live point is (0.9810102,0.009494896). The nearest point on the live chord, (0.984808147,0.007595918), has a different source parameter. Cover at the corresponding current eye refuses before debit. The clear eye permits the independently delivered approach. The actual starting eye stays blind in both runs, preventing an in-place strike from obscuring the deciding movement. |
| R42-F3 | The comparison pass retains failed required samples learned from every eligible ordinary preview and rechecks applicable samples before selecting and on actual delivery. When a disjoint outgoing carrier fails, the larger alternative supplies the blind incoming sample and the overlapping smaller alternative cannot move under either enumeration order. The clear and independent-region controls move and strike. A disc-side sample from a different final source occurrence remains independent of the current arrival disc. |
| R42-F4 | The input proof carries the click's established choices and native query identities into the first route revalidation. On a fresh Complete response, each applicable saved stop recalculates occurrence, height, represented cost and proximity. The mount shifts by 0.0004 m between the click and first query. The shifted regular sampling misses the 0.12 m window. When the 0.06 and 0.08 m candidates fail, the 0.12 m witness still reaches independent delivery. The closed window spends zero. |
| R42-F5 | A 0.002 m interior waypoint cannot itself issue the point command. The affordable prefix retains the 0.12 m destination and original three vertices as a bounded exact candidate. Native delivery begins at cursor 1 with its 0.002 m cache. The deciding tick passes the interior waypoint and reaches the narrow 0.115 m slit. The closed slit refuses with prior input and spending intact. |
| R42-F6 | Exact geometry and native query identity are separate parts of coalescing. Direct and flank originally return the same 0.004 m path. After direct refusal and an origin shift, the retained flank has its own fresh Complete query and normal delivery. The originally refused direct stop is excluded from reissue. The fixture returns Partial if that direct query is attempted, and the closed counterpart observes the flank's Partial response and zero spending. |
| R41-F5 | Each candidate records the full live agent-transform origin used by FindPath separately from the snapped navigation start. A vertical move from Y=0 to Y=4 preserves X/Z. The old bent route is about 0.542 m. The newly queried direct route to the same retained flank goal is 0.15 m under a 0.20 m grant. It qualifies, delivers, debits lawfully and strikes once. The vertical Partial and over-grant controls preserve zero spending, and the horizontal variants remain covered. |
| R42-F7 | The observed and restart previews share an evaluator. When DirectDirection is already set and waypoint skipping is off, both native-rule fields match the restart rule. A failed observed preview does not invoke the same calculation again. The existing at-rest and closed controls pass. Live frame time was not measured. |

### Joint caller review

Initial discovery still treats actual-pose strike admission independently. Both command attachment paths pass the proof's stored candidate set to initial route revalidation. A saved centre qualifies only against an identifiable ordered occurrence of its own Complete query. Distinct candidate geometry, radius, source occurrence and query destination remain separate. A query outside that first revalidation pass's bounded ordering supplies a retained goal for a later fresh query. An attempted unusable response retires its group. Existing reply, grid and retry limits still apply. A short interior waypoint can be traversed on an issuable longer carrier without becoming its destination.

Ordinary comparison evaluates existing finite arrival samples and keeps failed facts with their role. An arrival-disc failure from an unrelated final occurrence does not constrain another disc. For a shared source leg, the old point's source parameter maps onto the current delivered chord. Current placement and the actual delivered heading govern admission. The same required sample set flows into the selected approach and is read after independent delivery. A replacement remains provisional until source-to-delivery geometry, current plan, target, ownership, entitlement, applicable arrival proof and both step checks succeed. Legal current exact stops use installed motion and native attack admission. Closed and Partial controls preserve the prior order. Valid replacements commit and spend once. Existing ordinary continuation keeps lawful spending and follows native behavior when later placement or sight differs from the planning estimate.

The held terminal check still requires the same carrier, count, cursor, cache, active vertices and endpoint. The source tracker distinguishes an active terminal selection from a source path that already completed. Only earlier positive windows actually granted to that delivery can change that record. If separate trajectories and a changed observation leave source activity inconclusive, the optional exemption is withheld for the later decision. A relocation before the actual deciding tick does not by itself finish an active path. Genuine radial and plane controls and earlier spent movement remain covered.

See [matched connected evidence](PR-2-round43-connected-evidence.md). All results are offline. Loader startup, native gameplay and action spending, seating and animations, protected mount and feat behavior, live save/load and rollback remain owner playtest observations.

## 42. Round 44 overlapping final-leg evidence and bounded fresh intent

The round-43 reviewed source is 76d53ceb97db0089b70784f2a8987f2b92a3c843. The independent verdict verified all eight round-43 corrections. It left five S03 blockers and one optional observation for round 44. Program ledger event 366 records 43 of 50 PR-2 reviews and both reserved integration reviews. Both owner amendments remain in force.

| Finding | Changed rule and connected distinction |
| --- | --- |
| R43-F1 | Two arrival discs can share a final source occurrence when one stops short of the other's centre. Correspondence checks either current centre on the other ordered leg. The retained final-heading eye at X=0.906903, Z=0.000432914123 is 0.0235441849 m from the smaller disc centre in mount-space geometry. The covered overlap rechecks that required eye and spends zero. The open and different-final-leg controls still strike. |
| R43-F2 | A first leg's point-command issuability does not make it equivalent to the affordable native prefix that continues past it. When an issuable ordinary result already supplies the full geometry, that carrier itself remains available. Otherwise the bounded exact collection retains the prefix. The 0/0.004/0.12 m carrier delivers at cursor 1, passes 0.004 m, and strikes at X=0.115 after 0.0127777783 s. The closed slit spends zero. |
| R43-F3 | A failed stopping choice stays refused. A changed origin can retain its native query as a query-only entry. The independent flank returns Partial at X=-0.01 and the direct goal returns Complete. The 0.004 m carrier remains refused, while the new 0.12 m carrier delivers and spends 0.0144444443 s for one target rule and Standard. Two Partial replies spend zero. |
| R43-F4 | A saved 0.30 m endpoint whose cost exceeds the current 0.20 m grant at the same origin supplies a bounded fresh query. It cannot supply a movement debit from its obsolete endpoint. Fresh geometry qualifies a 0.112500608 m carrier and the actual stop strikes once after approximately 0.0111111 s. Closing the shorter opening spends zero even when a blind prefix delivers. |
| R43-F5 | Established click-time lateral goals enter the bounded initial query order before new lateral candidates. The same current-origin Complete response and measured cost still decide whether a carrier can issue. The originally fifth goal stays eligible after unrelated far points gain visibility. The replacement follows the same six-query limit, delivers the 0.112500608 m route and strikes once. A Partial reply for that saved goal preserves input and spends zero. |
| R43-F6 | Ordinary previews record the required-sample count they actually saw. A surviving preview whose count is already final reuses its result. A preview that missed a later failure is repeated under the complete sample set. The connected covered orders, clear and independent-region controls remain. Live frame time was not measured. |

### Joint caller review

Initial discovery and both first-issuance callbacks retain selected goals through the existing bounded query order. An independently saved lateral query uses one of the existing six slots. A Partial or entirely arrived response cannot issue or gain movement authority. Native current-pose strike admission remains independent. A longer qualified carrier preserves its real interior waypoint, cursor, cache and source occurrence. Exact and ordinary choices still follow the same strict represented route price and current proximity requirements.

A stored disc-side failure is applicable to another disc when the side point is inside that disc and either centre establishes the shared ordered final occurrence. The current final heading and placement decide the actual sight observation. An incoming-leg endpoint's disc sample cannot masquerade as a final sample after a turn. The carried route sample's source axis and placement rules still apply to remaining route geometry. The preview consumes no resources and threads its complete observation set through independent delivery.

Replacement preview distinguishes a failed shape from a goal that can seek a new Complete response. A query-only entry skips the refused endpoint projection. An unaffordable saved endpoint is not repriced into authority. The fresh query uses the live agent transform and yields a strictly affordable represented carrier. That carrier needs its own delivery, current plan, ownership, entitlement, applicable route or exact-stop proof, and both step checks. The refusal history, query group retirement and six-attempt envelope are preserved. A gap between the old and current grant may invite a fresh query and cannot invite a debit on the old carrier. The earlier step-counter refusal control gives replacement queries only Partial responses after binding the original carrier and still verifies zero movement, strikes and both ledgers. The separate grant-reduction positive exercises the lawful fresh path.

See [matched connected evidence](PR-2-round44-connected-evidence.md). This is offline behavior and installed-contract evidence. The guarded Fast gate on this source still needs to run before independent submission. Loader startup, gameplay, visual behavior, live saves and rollback remain owner observations.

## 43. Round 45 directed overlap, returning prefixes and current query budget

The independently reviewed round-44 source is 7563226974cd36829184bee31aa1cb12dd172343. Round 44 verified R43-F1 through R43-F5 and assessed the optional R43-F6 change from source. The review started with the same two owner amendments. Program ledger event 368 binds the owner's operational authorization, the 1,005-minute budget, the 45-minute PR-6 planning reserve and two narrowly delegated finding-age resumptions. Event 370 records the scored verdict. The enrollment remains active.

| Finding | Corrected boundary and observation |
| --- | --- |
| R44-F1 | A final disc-side sample requires positive overlapping length on the same directed planar leg and the existing ordered occurrence check. A 45-degree crossing at the smaller centre does not transfer the covered side sample. Independent arrival, normal delivery and one strike follow. The shorter collinear region still rechecks the in-disc sample, and cover stops its debit. |
| R44-F2 | If the affordable route comes back inside starting proximity, inspect its existing native vertices for an issuable earlier prefix. The returning 0/0.004/0.12/(0,0.002) source supplies the three-vertex prefix, starting at cursor 1 and reaching X=0.115 after 0.0127777783 s. Closing the slit still spends zero. |
| R44-F3 | A current arrival sample failure can reopen qualification of that goal after a sight change. The same origin and a 0.50 m grant both allow a new prefix below the old 0.30 m endpoint. A 0.20 m target move also allows a direct requery below the ordinary repath threshold. Closed or Partial replies retain prior input and spend zero. |
| R44-F4 | Reserve one issuance slot for the prior established flank, then use current distance and visibility tiers for the remaining slots. Six retained goals cannot monopolize the query set. The newly visible Complete goal qualifies and strikes within six slots. The fifth-goal recovery and all-Partial refusal remain covered. |
| R44-F5 | The fixture sets native player step input so the mount mirrors it through carrier retirement and reissue. Both the Complete and Partial cases verify the original 2 m refusal under the 1.524 m step grant, final termination, zero movement, both unspent step balances and zero strikes. The Complete reply delivers a blind 1.524 m prefix and refuses it. |

### Joint caller review

Both issuance paths use the same bounded selection. Directed final-leg overlap is a prerequisite for reusing an ordered occurrence's side sample. Actual pose, delivered chord and final-heading checks remain separate. A retained returning prefix is made from the source's existing vertices and must satisfy current measured cost and command proximity. The first payable movement still needs current allowance, independently witnessed geometry, ownership, and attack admission.

The replacement rank remains provisional. A cancelled stopping choice cannot authorize movement or award an extra query slot. A query-only candidate earns one refresh per native goal, current transform origin, grant and mode within the existing six-redelivery limit. Its failed geometry stays refused for that query destination. Complete qualification and actual replacement delivery precede any spending. Prior paid ordinary movement retains its existing native termination behavior when later sight changes.

The earlier closed sight controls now wait through the allowed replacement sequence. They still require prior input preservation, no native spending or strike, and release of the carrier and its first-tick gate. The offline matched evidence covers the two step responses with the same input source. The loader, live spending, visuals, saves and rollback remain owner playtest observations.


## 44. Round 46 ordered overlap and current query context

- R45-F1. Retained arrival evidence follows the ordered, directed leg. When a
  current or established leg has been subdivided, contiguous collinear edges in
  the same direction share the occurrence for this check. The required disc
  still needs positive overlap and the existing ordered mapping must identify
  the occurrence. Current heading and placement are evaluated at the retained
  sample. The subdivided overlapping disc remains blind at the retained side eye
  at X/Z 0.906903/0.000432914123. Clearing that eye permits the approach. The independent
  angled crossing remains available.
- R45-F2. When a returning prefix ends inside minimum start proximity and its
  one remaining outward waypoint would otherwise become the terminal, keep a
  bounded positive part of the following source segment. The point uses half
  of the smaller of the available along-segment cost and remaining clearance
  before minimum proximity. Delivery preserves the interior waypoint and uses
  measured path cost. The unsplit route now delivers via X=0.114 to
  X=0.0585625023. Split and unsplit controls both reach the open outward stop.
  The closed slit refuses in both controls.
- R45-F3 and R45-F5. Query eligibility now includes the live target pose for the
  outgoing and retained choices, along with origin, grant and restriction.
  Fixed flank goals can receive fresh qualification when the target moves.
  Retained direct choices use the current target for the native query. Existing
  refusal and query history remains scoped to the tested facts. A fresh
  Complete query has to produce its own qualified carrier and native delivery
  before movement. Closed openings and Partial queries still refuse.
- R45-F4. Initial revalidation charges an already selected flank to the tier it
  occupies under current sight. The remaining slots use the existing three
  sampled and three unsampled query bounds. A selected unsampled flank can
  coexist with the third visible flank. Complete permits one lawful strike
  upon its own delivery and the Partial counterpart spends nothing.

The matched connected runs use a shared fixture and reader. The exact reviewed
round-45 source passed 839 assertions with ten distinguishing failures. The
correction passed all 849. The linked observations include query origins,
delivery and cursor/cache, movement, and refusal and strike outcomes where
relevant. Owner amendments 1 and 2, independent step limits, pre-debit
entitlement and ownership, and the scope of offline evidence remain in force.
[Round 46 matched connected evidence](PR-2-round46-connected-evidence.md)


## 45. Round 47 travelled arrival evidence and moved-target recovery

- R45-F1. Directed-run coalescing accounts for the coordinate-dependent
  rounding of represented vertices and requires the middle vertex to advance
  along the chord. The disparate heading on a genuine crossing still keeps
  its side sample independent. At X=10 the represented midpoint is
  X/Z 10.003/0.004. The side point lies 0.0208545271 m from the smaller
  centre. The fixture calculated both heading-specific eye coordinates. It
  counted four aggregate hits near either coordinate, with zero debit and no
  attack under cover. The clear control struck once.
- R46-F1. Forward and reverse occurrence searches for a disc sample end at
  each selected centre. A loop already travelled can still make a visit
  ambiguous. Adding the untravelled return near X=1.006 left both delivered
  prefixes and the covered refusal unchanged. Clearing the eye allowed the
  ordinary strike. Route and settlement samples keep their existing
  occurrence and placement checks.
- R46-F2. After the target moves, the direct destination can request one
  fresh bounded qualification even when both original direct responses were
  Partial. It enters the queue without a prior carrier or sample geometry.
  At X=1.36 the Complete response issued its own carrier and struck once.
  The current Partial response kept prior input and spent nothing.
- R46-F3. Refusal history associates the carrier with the target observed
  during the refused debit. The qualification target still identifies
  whether current querying is required. A retained sibling may be ranked by
  its current preview and then must pass its own Complete requalification
  and delivery. At targets X=1.168 and X=1.176, the connected test refused the
  0.195 m stop without spending and delivered the 0.148125 m sibling with
  five attempts left. That delivery spent 0.0164583325 seconds and one
  Standard on the named target. The closed control retained prior input and
  spent zero. The reviewed baseline redelivered 0.195 m after its refusal
  and struck after that replacement restarted.
- R46-F4 and R46-F5 are optional. A reserved flank can be queried before
  fallback ring sight checks. Continued enumeration preserves the actual
  tier credit, as exercised by the current crowded-tier controls. Live
  frame time and admission call counts are unmeasured. The preceding
  section now names the exact disc-side eye from the round-46 gate.

The four blocking findings have matched connected evidence. Both runs used
the same fixture and reader. The reviewed source passed 853 assertions with
five distinguishing failures. The correction passed all 858. The checks are
offline. Owner amendments, independent delivery, the existing query and
redelivery limits, both step limits and the pre-debit ownership checks remain
in force.
[Round 47 matched connected evidence](PR-2-round47-connected-evidence.md)


## 46. Round 48 directed arrival occurrences and live issuance

- R47-F1. Occurrence lookup considers travelled legs that share positive
  directed length on the final run. A nearby earlier diagonal cannot count
  merely because its projection lies within the established-point tolerance.
  Genuine repeated supported visits still use the existing ambiguity checks.
  Inserting the midpoint on the incoming diagonal leaves the selected final
  leg and required disc-side check intact. Both covered controls refused
  without debit. The midpoint clear control struck once.
- R47-F2. Shared-line support now requires the represented X and Z values to
  admit a common line parameter. A constant coordinate must match exactly.
  Positive directed overlap is also required. The independent shallow route
  starts its final leg at X=500.00006103515625, outside the constant X=500
  support. After independent delivery at X=500, Z=0.005, it recorded zero
  inherited side-eye checks and spent one Standard. The covered oblique
  rounded-subdivision and 45-degree independence controls remain exercised.
- R47-F3. A queued choice retains the outgoing qualification target so the
  wrapper can check it against the live target upon issuance. A current
  direct fallback comes first after the failed issued choice. Saved goals and
  the current ring then share the unused attempts. Each new query must
  qualify Complete independently. The fixture moves the target during the
  action stage after the refused debit and before the actor passes, with
  prior input and spending observed there. At X=1.36 the direct variant
  needed two replacement queries, and the current-ring Complete variant
  needed three, reaching the flank near X=-1.44. Each struck once. The
  all-Partial control used six queries, kept prior input and spent zero.
- R47-F4. Exact stopping-choice and refusal identity compare the represented
  source through the selected occurrence, plus terminal status, selected arc,
  carrier geometry and radius. A changed suffix does not reinstate the
  refused 0.195 m stop. This exact match is separate from the existing
  toleranced projection onto a freshly validated endpoint. With a 0.12 m
  raw shift and a source suffix change from 0.4/0.6 to 0.4/0.5/0.6, the
  0.148125 m sibling delivered and spent one 1/75 s window and one Standard.
  The closed counterpart spent zero. Both old arrived and blind-projection
  controls remain exercised.
- R47-F5 is optional. The prior section now attributes the two oblique side
  eyes to geometry and the count to aggregate observations within the
  fixture's matching tolerance.

The exact reviewed baseline passed 861 assertions with six distinguishing
failures. The corrected source passed all 867 with the same fixture and
reader. Independent delivery, current admission, both movement step balances
and prior-input preservation retain the existing owner-amended contract.
These are offline results.
[Round 48 matched connected evidence](PR-2-round48-connected-evidence.md)


## 47. Round 49 native occurrence, float interpolation and pending goals

- R48-F1. The disc check establishes common support on the ordered native
  source before comparing positive travelled length. It no longer fits a
  line through two separately rounded carrier endpoints. The exact 0.150
  and 0.125 m stops on the unchanged diagonal produced occurrence 1/1.
  The covered production arrival check rejected both with one recheck of
  the shorter eye. Clearing cover proved both routes. The companion full
  click control used a nearby discovered smaller option. The explicit
  Unity Lerp midpoint separately delivered the 0.025 m shorter carrier,
  which spent zero under cover. The clear connected control struck once.
- R47-F2. Rounded subdivisions must be obtainable at one represented
  Unity Lerp parameter. Finite monotone parameter searches use the actual
  single-precision multiply and add, including ties. The distinct X=Z
  crossing at X=500 produced no inherited side-eye check and struck once.
  The earlier translated constant-X crossing remains exercised.
- R48-F2. A positive mapping to a different travelled visit excludes the
  disc sample even if the reverse lookup identifies an earlier point on
  the same line. The exact production arrival check proved the later
  route at occurrence 5 with zero inherited eye checks, after occurrence
  2 rejected its own disc. The same-visit 2/2 counterpart rechecked the
  point and rejected. This exact pair exercises the route verdict at the
  pre-debit boundary. The exploratory full click path used a lawful
  earlier carrier. It does not establish a debit on the specified later
  carrier.
- R47-F3. Both replacement queue callers capture the outgoing target.
  Eligibility for untried live goals and the existing query history survive
  a provisional Complete delivery. Each normal requery reduces the same
  allowance. The initial and detour deliveries in the three-carrier control
  spent zero. The live flank then struck once. The separate displaced
  endpoint queue began from a flank, with no retained direct route. Its
  saved endpoint returned Partial, the current direct query returned
  Complete, and its own delivery spent 0.0111111067 seconds and one
  Standard. The all-Partial case used six queries and spent zero.
- R47-F4. If the unused part of the active source leg changes, the new
  native response must reconstruct the same represented stopping point on
  the same ordered occurrence. Old and new terminal status must still
  agree for exact refusal identity. Adding X=0.20 after both stops
  preserved the 0.148125 m sibling as the immediate next delivery, with
  one 1/75 s debit and one Standard. Cover closed after it was queued in
  the refusal control, which used the same delivery and spent zero.
- R48-F3 is optional. The moving-flank control counts its requery after
  the first observed deciding tick and now reports the single observed
  Complete requery at X=1.168.

The same final fixture and reader produced 873 passes with eight
distinguishing failures on the reviewed source and 881 passes on the
correction. Both owner amendments, strict measured grants, independent
delivery checks, both step limits and one-time ownership transfer remain in
force. Offline movement fixtures and the exact arrival checks do not
establish live gameplay. The earlier exploratory runs are retained.
[Round 49 matched connected evidence](PR-2-round49-connected-evidence.md)


## 48. Round 50 shared visits, straight waypoints and the last redelivery

- R48-F2. The ordered travelled prefix to the start of a common directed run
  establishes the same selected return independently of a centre match on an
  earlier leg. Exact coalescing preserves intervening turns and demonstrable
  elevation changes. If those prefixes differ, each directional lookup keeps
  the earlier and selected matches separate. Several earlier matches are
  evidence of earlier travel. At the production arrival boundary, the
  independent 2/9 visit has zero inherited side checks and proves the
  shorter route, while the shared 5/5 return rechecks and refuses. The
  established 2/5 and 2/2 controls have the corresponding outcomes.
- R49-F1. An exactly collinear, forward listed waypoint stays on the same
  directed run even when single-precision interpolation cannot reproduce
  that waypoint. Non-collinear rounded subdivisions still require a
  representable Lerp parameter. The covered 3/2 straight-waypoint pair
  rechecks the established point and rejects the shorter ordinary route.
  In the clear case both route proofs pass. The two translated independent
  crossings and explicit Lerp covered control still pass their existing
  connected checks.
- R49-F2. Exact generated-stop comparison reconstructs the same represented
  stop at the same arc from the fresh Complete response, then compares its
  ordered travelled prefix. It ignores only identical consecutive
  vertices skipped from the generated path. A changed native terminal must
  independently establish its full passage provenance. The last-attempt
  fixture sets one available redelivery before the observed refusal and
  records it consumed by the normal replacement. Inserting the exact
  duplicate entry changes source segment 1 to 2 while the sibling's two
  delivered vertices remain the same. The 0.148125 m sibling captures
  after the 0.12 m raw shift and spends 0.0133333337 seconds and one
  Standard. Closing sight after queueing still delivers the sibling,
  preserves prior input and spends zero.
- R49-F3. The original exact initial X assertion is restored for all
  retained non-preview arrival controls. Only the separately rounded
  same-source fixture has its stated position tolerance.

The exact reviewed source passed 882 assertions and failed five
distinguishing assertions with this fixture and reader. The correction
passed all 887. The return and straight-waypoint cases exercise the exact
production arrival verdict. The duplicate-start and preserved crossing
cases exercise normal delivery, decisions and spending. No native gameplay,
visual or save/load observations are implied.
[Round 50 matched connected evidence](PR-2-round50-connected-evidence.md)


## 49. Round 51 travelled sight evidence and fresh stop measurement

The selected arrival occurrence supplies retained disc sight samples when
both travelled runs share positive directed length. Matching ordered 3D
prefixes identify a common visit even when their stops differ. Without
that correspondence, an earlier visit matters only where it travels the
actual shared interval at a compatible height. This excludes disjoint
earlier travel and point contact. Matching a single centre cannot resolve
which repeated visit reached that portion.

Selected-stop preference is separately qualified from the current origin.
After a Complete query, an unchanged travelled stop can keep its arc.
When displacement changes the arc, an identifiable ordered occurrence
must reconstruct the selected world X/Z before it can retain preference.
The fresh source, measured cost, live origin and listed start then supply
the carrier and terminal geometry. Neither that preference nor a retained
sight sample grants native terminal authority or bypasses the actual
delivered-carrier decision.

- R48-F2. The documented shorter earlier visit at occurrences 2/5 supplies
  no inherited check to the independent return. Its own proof passes under
  cover. On the same shared sloped return at occurrences 5/6, the exact
  3D subdivision preserves the retained sight check. The shorter route
  rejects under cover. Swapping which route contains the midpoint gives
  the same refusal. The clear controls pass. The elevation bend with the
  same planar midpoint remains a distinct traversal. The disjoint and
  touching earlier intervals each leave one inherited check in place.
  A positively overlapping earlier interval excludes inheritance. The
  exact comparison evaluates the production arrival boundary, including
  the delivered segment heading, and does not issue a movement command.
- R50-F1. The fixture queues the sibling while prior input and movement
  remain intact, with one redelivery left. It moves the rider, mount and
  query origin to X=0.0004 m before the fresh Complete response inserts
  X=0.5 beyond both stops. The selected arc was 0.148125 m. The reissued
  arc is 0.147724986 m and the delivered end remains X=0.148125 m with
  zero redeliveries. The open deciding tick spends 0.0133333337 seconds,
  records one Standard and strikes the target once. Closing sight after
  queueing delivers the same carrier and preserves prior input with zero
  spend and no strike. On the round-50 source the larger stop consumed
  that delivery and neither case moved.

The matched fixture and reader produced 892 passes and six distinguishing
failures on the exact round-50 source and all 898 passes on the correction.
The existing straight-waypoint, exact-endpoint, translated crossing,
duplicate passage, false-snap, decision and ownership checks remain
selected. Both owner mission amendments remain in force. All evidence
here is offline.
[Round 51 matched connected evidence](PR-2-round51-connected-evidence.md)

## 50. Round 52 refreshed arrival occurrences and representable stop arcs

The ordinary arrival check compares the two travelled prefixes across common
anchors. All intermediate vertices must follow the same represented 3D chord
in order. Two rounded subdivision points may represent one unchanged chord
even when their immediate neighbours do not interpolate to one another
exactly. An exact common midpoint does not split the test into unrelated
short chords. A shortened first chord uses the established common direction
and end. Earlier start or step probes do not confer native terminal passage.

For each earlier overlapping visit, compare the refreshed selected and
earlier heights on the same positive interval. Height separates the visits
only if the original agrees with the refreshed selected height and disagrees
with the earlier visit over the overlap. Equal height changes to both visits
supply no association. The covered shared controls recheck the incoming eye
and refuse. The independent raised pair retains its own ordinary proof and
performs zero inherited checks. The clear controls pass. These assertions
exercise the production arrival verdict without issuing a movement command.

When the intended fresh segment is known, project the selected world stop
and check the point reconstructed by the carrier. If the scalar projection
rounds to a neighbouring point, look for a representable arc on that same
segment using the same interpolation as construction. The arc must satisfy
both planar coordinates, the measured bound and the usual route checks.
The existing same-count measured projection can still retain a reprojected
stop when exact reconstruction is unavailable under its applicable checks.
This clarifies the scope of the exact fallback described in round 51.

At a fresh X=0.0002 m origin, with and without the inserted unused tail,
the exact recorded X=0.148125 m stop needs the next representable arc after
the initial projection. The selected carrier uses the last delivery. Open
controls spend one 0.0133333337 s movement tick and one Standard, and strike
once. Closed controls deliver the same endpoint with zero spend, preserve
prior input and do not strike. On the baseline, inserting the tail led to X=0.195000261 m and zero
spend in both controls. With the same vertex count the baseline delivered
X=0.148124978 m, one ULP short. Only that open control struck. The prior
X=0.0004 m and exact terminal, duplicate passage, false-snap, ownership
and amendment controls remain selected.

The exact round-51 source produced 902 passes and eight distinguishing
failures. The corrected product produced 910 connected passes. The earlier
development run with a failed shortened-origin control remains in the
ledger. This evidence is offline.
[Round 52 matched connected evidence](PR-2-round52-connected-evidence.md)

## 51. Round 53 common chords, reached waypoints and the strict grant

A directed arrival run uses an ordered sequence of interior waypoints
represented on one source chord. The comparison considers the full
continuous run before judging a rounded subdivision. Its prefixes still
distinguish turns, reversals and repeat visits. A shortened first origin
and its later subdivisions may both be represented on the same longer
chord. The common chord supplies correspondence. The actual delivered
heading still determines the sight check.

The new covered controls use the same side point through a shared final
return with the 0.2 and 0.3 subdivisions and through a fresh origin at 0.2
that retains the 0.3 subdivision on the initial chord. The reviewed source
drops both inherited checks. On the correction the smaller carrier
rechecks the covered eye and refuses. Both clear comparisons prove.
Independent visits, distinct elevation bends and raised-visit comparisons
remain selected.

The scalar projection locates the occurrence. The strict measured grant
bounds construction of the selected stop. At fresh X=0.0000262856483 m
the initial projection is 0.148098722 m. The measured grant and usable
arc are 0.148098707 m. The reconstructed X=0.148125 m stop retains the
last delivery and fits the grant exactly. The open deciding tick records
one debit, one Standard and one target-specific rule. Cover at delivery
refuses without spending or changing prior input. With the slightly lower
grant the saved endpoint remains unaffordable and the alternative also
refuses. The reviewed source spends the final delivery on X=0.140125155 m
after the earlier opening qualifies, then refuses when that opening closes.

When a fresh Complete response starts at an already reached waypoint,
the projected stop may retain preference if the saved and fresh routes
each independently identify a unique directed leg reaching the point,
and their remaining geometry matches at the reached start. That exception
belongs to selected-stop preference. Arrival-sample correspondence and
native terminal passage keep their respective checks. In the connected
test the old stop is queued on occurrence 2 while the live position is
still at the beginning of a 0.0002 m preceding leg. The rider and mount
then reach the old listed corner. The fresh response drops that leading
leg and inserts an unused later vertex. The reissue on occurrence 1
keeps the actual queued X=0.1481252 m endpoint, and measures a new arc
from the reached corner. The open control spends one movement tick and
one Standard, and strikes the target once. The closed control retains
prior input with no spend. The reviewed source delivers X=0.19500038 m
and records no strike.

The exact round-52 source produced 913 passes and six distinguishing
failures. The corrected product produced 919 connected passes. Earlier
diagnostic runs remain recorded. Section 50 now states the distinct
baseline endpoints from its original raw evidence. Repeated-prefix
comparison cost is optional and live frame time remains unmeasured.
[Round 53 matched connected evidence](PR-2-round53-connected-evidence.md)

## 52. Round 54 arrival witnesses and exact repeated occurrences

The active listed waypoint can be a rounded subdivision. A connected
forward source chord can establish the represented arrival run in that
case. The sight check still clips both visits at their selected centres.
An unused tail supplies no travelled sight sample and cannot change the
delivered heading. If the shorter response ends at its rounded waypoint,
the longer response's independently established chord can supply the
witness. The shorter path must match the common anchor and its ordered
interior vertices must follow that chord. A reversal remains a different
visit. Overlap with earlier travel is tested only within both actual
selected intervals.

With the listed 0.25 and 0.99 subdivisions on the shorter final visit,
its stop falls before the 0.99 vertex. The covered controls associate
the retained side eye with the same arrival at occurrences 5 and 6 both
with and without the longer tail on the shorter response. Both carriers
refuse. The clear counterparts prove. Prior rounded, shortened-origin,
independent return, elevation bend and height-ambiguity controls remain
selected. These observations are from the production arrival check.

When a fresh route starts at a listed subdivision within the old directed
run, the selected endpoint can keep its occurrence on the reachable
portion of that run. The fresh carrier must still reconstruct the actual
saved world stop and measure the new arc and price. The inner-waypoint
test reaches X=0.0002 m and retains the exact queued endpoint while the
source indices change from 3 to 1. The open deciding tick spends once and
strikes the target with one Standard. Cover retains the endpoint for
delivery, then refuses with prior input intact and zero spend.

A nearby projection on an unused leg is insufficient to register another
occurrence of the world stop. The reached-waypoint path counts only legs
that can reconstruct the exact planar endpoint. The Z=0.005 m offset tail
allows the earlier stop to retain the last delivery in the open and
covered trials. A tail that genuinely revisits the same point on the
same plane stays ambiguous and the fallback spends nothing. The strict
grant, both step limits, native terminal passage, delivery ownership and
prior-input checks remain separate from stop preference.

The detailed baseline and corrected observations use the same fixture and
reader. Prior diagnostic runs and the independently verified round-53
strict-grant evidence remain preserved. This evidence is offline.
[Round 54 matched connected evidence](PR-2-round54-connected-evidence.md)

## 53. Round 55 stable arrival witnesses and directed stop passages

A listed point beyond an arrival can help identify a chord. It cannot
replace an already valid witness. Compare connected chord witnesses
against each other and require shared ordered travel where the clipped
arrival intervals overlap. Without a common ordered prefix, an earlier
overlapping visit remains a reason to withhold that association.
The deciding sight check uses the delivered heading and the retained eye.

The new return keeps the round-54 stop arcs and changes only the two
forward extensions past E to X=1.5000001192092896 m and X=1.5 m. The
common C–E chord remains available. In the covered test both carriers
refuse with the inherited eye rechecked on occurrences 5 and 6. The clear
routes both prove. The equivalent shorter response with no E vertex and
the previous independent-return and elevation controls remain selected.

A fresh Complete response can omit an already travelled piece before the
queued world stop. The remaining ordered suffix must match from the reached
position through the selected arrival, including any unchanged intervening
bend. The position can be a listed point or a represented interior point.
The reached B–A control retains the 0.0002 m approach to A, then uses the
installed precomputed-path skip at the deciding tick. The source changes
from 3 to 2 and the arc from 0.148525387 m to 0.148325384 m. The world
endpoint stays X=0.14812538 m. The separate inside-leg control reaches
X=0.0002 m on the old A–E segment and remeasures the exact queued endpoint.
In both open cases one movement debit and one Standard produce one
target-specific strike. Their closed deliveries keep prior input and
spend zero. The baseline used the last retry on a longer carrier.

Two segments that reconstruct the same listed boundary during one
continuous directed passage count once. A leg touching the endpoint
obliquely does not establish the same directed passage. A return separated
by actual travel remains distinct. The translated fixture queues and
delivers actual X=1.14812517 m both when that stop is a listed waypoint
and when an unused oblique leg touches it. The open controls strike once
with one movement tick and one Standard. The covered controls retain
prior intent and spend zero. The genuine repeated-visit and offset-tail
controls remain selected.

The exact round-54 source produced 929 passes and nine distinguishing
failures. The corrected product produced 938 connected passes. The early
fixture run without an available precomputed skip speed is retained.
The strict grant, both step limits, exact native passage, cleanup and
ownership checks remain selected. This evidence is offline.
[Round 55 matched connected evidence](PR-2-round55-connected-evidence.md)

## 54. Round 56 listed chords, rounded suffixes and height-separated stops

An ordered run can have multiple valid chord anchors. Preserve the
actual listed leg as well as longer represented spans. A rounded point
may have an exact parameter on the listed leg even when interpolation
on a longer chord skips that position. In the O–A–B–E return the common
prefix through B and the B–E leg retain the covered half-radius sample
at occurrences 7 and 7. Both routes refuse under cover and prove when
clear. Delivered headings still govern the tested eyes.

The reached-origin suffix comparison also considers each valid chord
witness. In the diagonal last-redelivery control the selected arc is
0.1483252 m and the selected point is X=1.13248718 m, Z=0.0662436038 m.
The 0.385 subdivision is represented on A–E. Its coordinates cannot
both be reconstructed on the shorter A–P chord for this actually queued
point. Reissue keeps the exact queued stop and measures 0.148125172 m.
The deciding tick skips the shorter waypoint and uses waypoint 2. The
open carrier spends once and strikes the target with one Standard. Cover
keeps prior input and spends zero. The baseline instead spends the final
delivery on an earlier temporary opening and refuses when that opening
closes.

Exact planar hits on a distinct directed passage retain their sampled
navigation height. When several visits share the stop's X/Z and only
one matches the saved height, that visit establishes the selected
occurrence. When there is only one planar visit the fresh route supplies
its height. Multiple indistinguishable visits remain ambiguous. Raising
the later return to Y=4 m keeps the earlier Y=0 m passage eligible.
The open carrier strikes once and the covered control spends zero.
The same-height return remains ambiguous and spends zero.

The retained corner, interior listed waypoint and offset-tail controls
again require the original endpoint tolerance and exact fresh arc. The
translated oblique control records its own exact 0.148125157 m arc and
exact queued position. Both step limits, strict measured grants, native
terminal passage and ownership checks remain selected.

The identical final fixture and reader produced 939 passes and five
distinguishing failures on the exact round-55 source and 944 passes on
the correction. Earlier diagnostic runs remain preserved. This evidence
is offline.
[Round 56 matched connected evidence](PR-2-round56-connected-evidence.md)

## 55. Round 57 clipped intervals on an established common chord

Carry both established chord representations through earlier-visit
comparison. A clipped endpoint can be represented on one witness and
miss the single-precision interpolation of a different pair of
vertices. In the independent 6/3 return, the old A–E visit includes the
shared B–E leg even though its direct parameter cannot reconstruct
the shorter P. The earlier visit is compared only within the actual
overlapping arrival intervals and at their sampled heights. The
larger carrier refuses the covered eye. The smaller carrier takes
its own first visit and proves with zero inherited checks. Both routes
prove in the clear control. The actual shared 7/7 return still inherits
the covered eye on the correct delivered heading and refuses.

A selected stop can use the original qualified chord to establish
the fresh ordered subdivisions through the stop. A subsequent turn
supplies no travel or terminal authority to that comparison. In the
rounded-suffix control the fresh source turns immediately after P.
The original A–E chord identifies U and P. The last delivery remeasures
the queued point X=1.13248718 m, Z=0.0662436038 m at 0.148125172 m.
The deciding precomputed tick uses waypoint 2. The open case spends
one movement tick and one Standard and strikes the selected target
once. Cover keeps the prior input and spends zero. The reviewed
baseline redelivers the earlier temporary opening and refuses when
that opening closes.

The existing squared-radius check now runs before chord comparison
for a retained disc sample. An outside-disc sample reaches zero pairs
in the comparison by this branch. The in-disc shared and independent
outcomes remain selected. This is a source-level ordering check and
live input latency remains unmeasured.

The exact round-56 source produced 945 passing and three
distinguishing failing assertions. The corrected product passed all
948 on the same fixture and reader. The strict grant, both step limits,
height-separated and same-plane visits, the native terminal passage
and exact retained fixture assertions remain selected. This evidence
is offline.
[Round 57 matched connected evidence](PR-2-round57-connected-evidence.md)

## 56. Round 58 source anchors for partial representations

The earlier-visit check first compares the actual earlier edge against
the established chord. A rounded edge can also use a verified chord
within its earlier travelled prefix. This qualifies its representation.
Overlap and height still use the actual earlier edge and the two clipped
arrival intervals. A later untravelled return supplies no earlier
occurrence.

On the independent 7/3 routes, the larger route lists Q at 0.995 on
its first A–E traversal. Its second arrival refuses the covered eye.
The independent shorter arrival completes its own proof with zero
inherited checks. Both clear controls prove. The genuine shared 7/7
arrival still rechecks the covered eye and refuses. The independent
6/3 comparison with no Q remains selected.

When the fresh origin is a represented interior point on the qualified
source, keep the original start available as a chord witness for that
origin and the fresh subdivisions. The original start participates in
correspondence only. It supplies no distance, movement or terminal
authority to the real fresh carrier. The positive overlap starts at
the live origin when it is on that first matched run. The fresh active
vertices and ordered suffix still have to match the qualified geometry.

The reached-origin control starts the fresh query at X=1.00025 m and
Z=0.000125 m, where the post-stop turn remains in the native response.
The last delivery keeps actual P at X=1.13248718 m, Z=0.0662436038 m.
The freshly measured R–U–P arc is 0.147845685 m. Actual deciding
waypoint 2 strikes once in the open control with one movement tick
and one Standard. Cover spends zero and keeps prior input. The
reviewed baseline uses its last delivery on a temporary earlier
opening, which closes before a strike.

The exact round-57 source produced 949 passes and three distinguishing
failures. The corrected product produced 952 passes under the same
fixture and reader. The previous radius-ordering change was verified
independently. Live frame time remains unmeasured. The exact prior
assertions, height-separated visits, strict grants, both step limits,
native terminal checks and protected controls remain selected. This
evidence is offline.
[Round 58 matched connected evidence](PR-2-round58-connected-evidence.md)

## 57. Round 59 partial earlier travel and qualified reached position

Reject zero-length projected overlap and incompatible height before
constructing witnesses for an earlier edge. When one rounded endpoint
cannot be reproduced by the other full chord, distinct exact represented
points inside the clipped interval can establish shared travel. A
point-only crossing supplies insufficient overlap. Established ordered
arrival still takes precedence for genuine shared visits.

The independent 6/3 case turns at Q on the earlier A–Q traversal.
That traversal covers positive shared travel before Q even though
Q does not include E. Under cover the larger second arrival rechecks
the eye and refuses. The smaller first arrival proves with no inherited
eye check and its own delivered heading. Clear proves both. The
genuinely shared 7/7 cover refusal and subdivided 7/3 case remain selected.

An interior origin is located within its actual listed edge and can be
witnessed by the original qualified chord across subdivisions. The
original anchor and its known preceding vertices are correspondence
evidence. Executable distance, carrier ownership and native terminal
authority come from the real fresh response. In the final-redelivery
control the old response lists D beyond P and the live origin reaches
X=1.0002 m, Z=0.0001 m. The new carrier keeps X=1.13248718 m,
Z=0.0662436038 m at the exact fresh arc of 0.147901535 m.
Deciding waypoint 2 spends one movement tick and one Standard to
strike the target once when open. Cover spends zero and preserves the
prior input. The exact baseline chooses the temporary earlier opening
and refuses after it closes.

The perpendicular-prefix optimization moves the positive-overlap test
ahead of earlier witness construction. The zero-projection case
constructs zero earlier chord witnesses by control flow. The positive
rounded overlap still runs the full geometric and height checks.
Live input latency remains unmeasured.

The exact round-58 source produced 953 passes and three distinguishing
failures. The correction passed all 956 assertions with the same fixture
and reader. The earlier compile diagnostic is retained. Strict grants,
both step balances, exact delivery and the protected controls remain
selected. This evidence is offline.
[Round 59 matched connected evidence](PR-2-round59-connected-evidence.md)

## 58. Round 60 exact partial overlap and the listed reached point

The partial-overlap decision searches the co-directed ordered single-precision
interpolation images inside the clipped interval. It uses exact planar
agreement and jumps past disjoint values by binary search. A rounding
bound can exclude disjoint sequences without supplying evidence of a
match. An overlap must advance along each chord's major axis. Two points
that share a rounded coordinate at a point contact do not establish
travel. The ordered-prefix precedence, physical intervals and height
checks continue to govern occurrence association.

The shifted-B variant uses B=Lerp(A,E,0.814). Under cover the larger
second arrival refuses and the independent 6/3 first approach proves
with zero inherited checks. Both routes prove when clear. The
unshifted turn-at-Q, shared 7/7 and touching-interval checks remain
selected. The earlier exact-search diagnostic detected a point-contact
plateau and is retained. The final run requires the original
touching-interval refusal.

When the reached point is a listed subdivision, preserve the preceding
qualified chord for occurrence comparison. Its prepended source points
supply no fresh distance or native movement authority. From the actual
R=(1.00025,0.000125) origin, original source occurrence 3 reissues on
fresh occurrence 2. The exact queued X/Z is (1.13248718,0.0662436) in
this connected fixture. The new measured arc is 0.147845685 m and the
deciding tick uses waypoint 2. The open case spends one movement tick
and one Standard and strikes the selected target once. Cover keeps
prior input and spends zero. The exact baseline uses the last delivery
for the temporary earlier opening and refuses after it closes.

The identical fixture and reader produced 957 passes and three
distinguishing failures on the exact round-59 source. The final product
passed all 960. Strict grants, both step balances, exact protected
assertions, height disambiguation, native terminal and ownership checks
remain selected. This evidence is offline and live performance remains
unmeasured.
[Round 60 matched connected evidence](PR-2-round60-connected-evidence.md)

## 59. Round 61 qualified chords and reached-suffix anchors

An inherited arrival sample belongs to an ordered directed traversal.
An exact common line or endpoint membership on a qualified source chord
can establish the direction relationship. The actual earlier, selected,
and comparison legs still supply their own travelled intervals. Their
common interval must have positive length and satisfy the visit-height
rules. An enclosing chord can preserve interpolation evidence across
listed subdivisions without enlarging the travelled intervals.
A known ordered common prefix still identifies the same visit directly.

Earlier-arrival overlap no longer walks rounded interpolation output
values. A transverse crossing can report more than one equal rounded
point while the actual earlier leg has no qualified common chord.
One-axis constant separation eliminates exact membership immediately.
For other axes, two bounds over the fixed single-precision parameter
domain determine endpoint membership with at most 31 comparisons
per bound. The witness and interval loops are bounded by listed route
vertices, independent of the number of representable world coordinates.
A missing common chord supplies no reason to discard a required eye
check. The current delivered heading still supplies that check.

The shifted-B return preserves the source's longer qualified chord.
The earlier A–Q traversal and the selected local subdivision relate
to that chord, with actual progress clipped to the independently
travelled portions. The shared 7/7 return, independent 6/3 return,
touching interval, height and rounded-subdivision controls remain
selected. The transverse, parallel and sloped-parallel covered
controls each made one applicable check on both delivered routes.
Their clear controls proved both routes.

An interior or listed restart keeps each qualifying anchor for full
ordered suffix comparison. Match the complete remaining occurrence and
retain the exact queued world point only on success. Prepended original
vertices describe correspondence. The real fresh Complete route supplies
the arc, strict measured cost, carrier and normal delivery, with native
terminal authority and movement adjudicated independently. The bracketed
interior fixture retains the point on its last redelivery from source
occurrence 4 to 2 at 0.147845685 m. It captures with one movement tick
and a target-specific Standard when open. Cover preserves the prior
selection and Hold with zero movement or Standard.

The exact round-60 source reproduced the five distinguishing failed
assertions under the same fixture and member reader. All 971 passed
after correction. This evidence is offline.
[Round 61 matched connected evidence](PR-2-round61-connected-evidence.md)

## 60. Round 62 forward travel and fresh chord evidence

For routes that strictly advance on the same projected primary axis,
a qualified shared chord with positive clipped travel identifies the
single passage. Earlier positive travel cannot revisit that interval.
A planar duplicate is harmless. Travel along the other coordinate while
the primary coordinate is unchanged is outside this proof. The plateau
return keeps its own earlier and selected passages. The arrival code
dispatches both the straight and the bent 64-edge advance through the
single-passage proof and rechecks the retained covered eye.

In the general comparison, exact source intervals and height are tested
before expensive enclosing witnesses. Earlier-edge eligibility and the
ordered-prefix check are reused by source occurrence. Enclosing witnesses
are built only for candidates with possible earlier overlap and cached by
qualified chord. Deduplication uses exact source vertices. Sorted route
witnesses and fixed-size interpolation comparisons bound the lookup work
without enumerating float-coordinate values.

A qualified source chord accepts each endpoint independently as exactly
collinear or as an output of its represented interpolation. Both
conditions can apply on different endpoints of one leg. This preserves
the shared mixed route's required blind eye and the separate mixed
return's independent proof. Ordered prefixes, clipped travel and
height still apply. The transverse and shifted-B cases remain selected.

An exact stop occurrence is tested on the fresh Complete geometry.
If a fresh local edge has no direct match to older chords, a longer
qualified chord on the fresh source can establish its relationship to
the original occurrence. The existing entire suffix comparison and
unique directed visit checks still apply. The old selection has no
authority over executable cost, command installation or terminal
passage. In the one-retry control the queued and delivered world point
matches exactly on fresh occurrence 2 at 0.148125172 m. The open
deciding tick captures with one native-model move and one Standard.
Cover preserves the prior target and Hold and spends zero.

The exact round-61 baseline reproduced six distinguishing failures
under the final fixture. All 983 assertions passed in the correction.
The required guard also selects earlier distinct return, ownership,
two-step, lifecycle and protected-neighbor controls. Evidence is offline.
[Round 62 matched connected evidence](PR-2-round62-connected-evidence.md)

## 61. Round 63 exact suffixes, symmetric chord evidence and reached-stop selection

An actual entry bend can precede a qualified straight arrival passage
without revisiting it. The exact-path shortcut establishes the directed
suffix on both routes, checks the actual arrival centres, and rules out
any positive projection of earlier edges onto the clipped interval.
Possible earlier overlap uses the general directed and height-aware
checks. A primary-coordinate plateau with real lateral travel is still
outside the strict forward proof. The perpendicular and diagonal
perpendicular 64-edge controls exercise this distinction and preserve
the independent-return and plateau verdicts.

The general comparison indexes exact earlier vertices once per route
and keeps witnessed chord endpoints with their occurrences. A witness
pair looks up the possible earlier anchors by their exact position.
Each matching anchor decision can be reused for the same witness and
selected occurrence. An absent point requires no scan of preceding
vertices. Actual clipped intervals, established sight, source order
and visit height continue to govern when a failure carries across.

Either qualified chord may establish both other endpoints, with exact
collinearity and represented membership still judged per endpoint.
Use the supplying chord's directed overlap test. Rounded scalar chord
length cannot choose the only direction of proof. The tied-length
fixtures run both orders, with two refusals under cover and two proofs
when clear. Rounded crossing coincidences and independent return
controls remain distinct.

An exact fresh stop remains a candidate while the reached-anchor
comparison can establish its ordered suffix. Direct witness evidence
and fresh chord evidence still participate in ambiguity detection.
An exact passage can also qualify from its reached suffix. The unique
eligible occurrence must pass the complete suffix before delivery.
The fresh Complete route still supplies the actual arc, cost, carrier
and observed native terminal behavior. The interior restart reissues
the exact queued world point from occurrence 3 to 2 on the last
redelivery. Open commits once with the recorded move and Standard.
Cover preserves the prior target and Hold and spends zero.

The matched round-62 baseline produced 988 passing and five
distinguishing failures; all 993 passed on the correction. The optional
Lerp-count label now distinguishes measured and unmeasured rows.
[Round 63 matched connected evidence](PR-2-round63-connected-evidence.md)

## 62. Round 64 route-level arrival proofs and 3D plateau origins

Sight association across two arrival routes is decided first from
facts that hold for every witness pair. Every witness chord contains
its route's selected edge, and its travelled vertices lie within
single-precision Lerp rounding of it. In the plane that rounding is at
most 2^-19 of the largest coordinate. The run that any witness can
occupy is bounded backward by edges no more than 30 degrees past
perpendicular to the selected edge, and forward by the co-directed
continuation that the witness search itself follows. Two such runs
cannot share a represented line, through any witness or exact-anchor
substitution, in two cases. One is selected edges that diverge beyond
the combined angular envelope. The other is planar distance between
the runs beyond four envelopes. Very short edges disable both proofs,
so rounding of the double-precision collinearity test cannot exceed
the envelope. The independent parallel route is decided this way. No
eye check is inherited, and the route keeps its own proof.

An earlier edge can enter EarlierArrivalEdges only where the same
route's later travel projects positively into it. That is the
selected-leg factor of EarlierVisitCouldMatch, computed with the same
projection. An edge whose own witness run is disjoint from both
arrival runs cannot share a qualified chord. Each route records its
remaining revisit edges once. Without any revisit edge on either
route, the first shared pair decides the occurrence. The two-bend
shared route rechecks the retained eye on each route and refuses.
A common prefix and an anchor substitution both need an exactly shared
waypoint. Without one, a found earlier overlap decides at once. With
shared waypoints, only pairs through them are compared after an
overlap. Witnesses are produced in their usual order only as far as
they are read. Earlier-run witnesses are cached per edge and first
index. A point farther than the rounding envelope from a chord skips
the parameter-bit search. Headings, height, native terminals and
movement authority are unchanged.

The work before any witness pair is linear in source reads. Beyond
that, the envelope proofs cost the product of the two runs' edge
counts, and the revisit table is quadratic in the route's edges. A
witness product remains only when a revisit edge lies within the
envelope of an arrival run. Then it ends at the first earlier overlap,
unless shared waypoints can still supply a prefix. The 64-edge control
with an actual earlier visit on the same line completes in 2,317
source reads.

A reached origin can round to a waypoint's X/Z while advancing only in
height along the original 3D chord. Its directed 3D progress may now
identify the edge that follows, and a 3D directed run may cross that
planar-zero edge. The 3D subdivision test still decides membership,
so a separate floor at the same X/Z is not an anchor. On the last
redelivery from R = Lerp(A, E, 2^-23), the exact queued P is reissued
from occurrence 2 to 1 at a fresh planar arc of 0.125 m. With the
sight open, the deciding tick commits once with the recorded move and
Standard. Under cover, the prior target and Hold are kept and nothing
is spent. The height-separated return control is unchanged.

The matched round-63 baseline produced 996 passing and five
distinguishing failures. All 1,001 passed on the correction.
[Round 64 matched connected evidence](PR-2-round64-connected-evidence.md)
