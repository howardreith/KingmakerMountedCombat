using System;
using System.Collections.Generic;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    // Alpha 2 review round 4 (R3-F1, R3-F2, R3-F3, R1-F5, R1-F8, R1-F11, R2-F1, R2-F5). Each check drives the production
    // decision object the controller itself uses (MountedRetainedOrderLedger, MountedHoldProvenance, MountedPreStartApproach-
    // Policy, PairedAttackClickAdmissionPolicy, MountedEngagementRecord, UnifiedMountedStockAttackPolicy, MountedAutomatic-
    // AttackPolicy) with the facts the controller derives at its native seams. The native seams themselves (acceptance
    // postfixes, the pre-start TickApproaching hook, the click probe) are pinned by scripts/Test-MountedAlpha2NativeContract.ps1;
    // none of this is a game run.
    internal static class MountedAlpha2LifecycleTests
    {
        public static void Register(TestRunner runner)
        {
            runner.Run("R3-F3: the order's own delegated move and its repath replacement do not suppress horse follow-through", OwnMovesKeepFollowThrough);
            runner.Run("R1-F5: newer work accepted by slot or queue overrides the order whether queued or finished; refused work never does", AcceptedWorkOverrides);
            runner.Run("R2-F1: the attack kind fixed at acceptance survives a deferred first drive and a weapon change", AttackKindAtAcceptance);
            runner.Run("R2-F5: newer player work in a mount slot retires a waiting real-time order; own carrier moves do not", RealTimeMountSlotSuccessor);
            runner.Run("R4-F3: an explicit rider order survives older mount-slot work and yields to newer work", ExplicitOrderVersusOlderSlotWork);
            runner.Run("R5-F5: promotion of older queued work is not a new override; insertion after the order is", PromotionIsNotAcceptance);
            runner.Run("R6-F3/R7-F4: the click's order allowance (a dry run of the executor) equals execution across the conversion, with single-move and a spent Standard; limits hold", OrderAllowanceMatchesExecution);
            runner.Run("R5-F2/R4-F1/R6-F2/R7-F1: the budgeted route walk's 1 cm grid, grant point and established position find the stated openings, never pass the grant, and recost a shifted start", RouteWalkerBoundaries);
            runner.Run("PR-2 round 65: one correspondence allowance per decision is shared by joined callers, ends on exhaustion with its own reason, and refuses work outside a decision", CorrespondenceAllowancePerDecision);
            runner.Run("R4-F8: a sustained order releases finished command identities and keeps the live carrier", LedgerReleasesFinished);
            runner.Run("PR-1 R1-F1: turn-based follow-through is offered only while the horse's strike is in its current reach; explicit mount orders keep their approach", FollowThroughNeedsReach);
            runner.Run("PR-1 R1-F3: an actor-specific rider end is remembered for its generation only; the rider is not redispatched", RiderEndedLedger);
            runner.Run("a ranged rider's evidenced capability refusal preserves the horse's lawful follow-through only before delivery", RiderAttackTerminalFollowThrough);
            runner.Run("PR-1 R1-F10: native's last-target +1 does not outrank a nearer in-reach enemy on fresh acquisition; manual target, live order and ranged controls", FreshAcquisitionTieBreak);
            runner.Run("R1-F8: any mount Hold restricts automatic movement except an own-carrier write with positive provenance", MountHoldProvenance);
            runner.Run("R3-F1: rider or horse striker moves before readiness, queued orders move after promotion; native keeps the start", PreStartApproach);
            runner.Run("R3-F2: a dropped turn-based click is admitted only for an in-range strike or a granted native mount route", TurnBasedClickAdmission);
            runner.Run("R1-F11: engagement attribution credits only the same exact carrier across an interval", EngagementAttribution);
            runner.Run("R1-F11: equally ranked eligible native candidates resolve to the nearest without oscillation", EqualRankTieBreak);
            runner.Run("R1-F11: model of the traced native target comparison (two eligible, nearer ineligible, manual target)", NativeTargetChoice);
        }

        // Review R5-F5: a stationary player Standard queued BEFORE the explicit rider click, then promoted, is older work; the
        // same Standard inserted AFTER the click supersedes the order at its insertion and stays superseding when promoted.
        private static void PromotionIsNotAcceptance()
        {
            var standard = new MountedAcceptedWorkFacts { PlayerOrder = true, NeedsApproach = false };
            var before = new MountedRetainedOrderLedger();
            var queuedEarlier = new object();          // queued on the horse before the click: never seen by this order
            before.Begin(51, false, true);             // the explicit rider click is accepted
            TestRunner.Equal(MountedAcceptedWorkClass.Competing, before.ObserveAccepted(queuedEarlier, standard, MountedAcceptedWorkRoute.Promotion, "mount:promoted"),
                "The promoted command was misclassified.");
            TestRunner.Equal(MountedStockAttackDecision.DispatchMount, FollowThrough(before, 51, false, true), "Promotion of older queued work superseded the newer click.");
            var after = new MountedRetainedOrderLedger();
            after.Begin(52, false, true);
            var insertedLater = new object();
            after.ObserveAccepted(insertedLater, standard, MountedAcceptedWorkRoute.Queue, "mount:queued");
            TestRunner.True(after.Superseded(52), "Direct queue insertion after the click did not supersede it.");
            after.ObserveAccepted(insertedLater, standard, MountedAcceptedWorkRoute.Promotion, "mount:promoted");
            TestRunner.True(after.Superseded(52), "Promotion cleared a real override.");
        }

        // Review R5-F2 (production MountedRouteWalker, the walk the click probe and every carrier revalidation use): a route whose
        // first legal reach lies between samples is found at its boundary; a grant ending just inside passes, one ending short
        // refuses; a corner where the point-move end differs from the first visible striking point stops at the visible point.
        private static void RouteWalkerBoundaries()
        {
            float Dist(float[] a, float[] b) => (float)Math.Sqrt((a[0] - b[0]) * (a[0] - b[0]) + (a[1] - b[1]) * (a[1] - b[1]));
            float[] Lerp(float[] a, float[] b, float t) => new[] { a[0] + (b[0] - a[0]) * t, a[1] + (b[1] - a[1]) * t };
            var unbounded = float.PositiveInfinity;
            // Straight route along x; the strike becomes admissible at x >= 1.437 (between 0.05 m samples).
            var straight = new List<float[]> { new[] { 0f, 0f }, new[] { 3f, 0f } };
            List<float[]> route; float cost;
            TestRunner.True(MountedRouteWalker.Walk(straight, Dist, Lerp, (point, from, to) => point[0] >= 1.437f, unbounded, out route, out cost) &&
                Math.Abs(cost - 1.437f) < 0.001f && Math.Abs(route[route.Count - 1][0] - 1.437f) < 0.001f, "The first legal reach was not found at its boundary: " + cost);
            TestRunner.True(PairedAttackClickAdmissionPolicy.RouteWithinGrant(true, cost, 1.44f), "A grant ending just inside legal reach was refused.");
            TestRunner.True(!PairedAttackClickAdmissionPolicy.RouteWithinGrant(true, cost, 1.42f), "A grant ending short of legal reach passed.");
            // Reviews R5-F2, R7-F1: a 1.6 cm sight window (1.412..1.428 m). The fixed 1 cm grid from the route start contains 1.42, so
            // the window is found unbounded, at a grant ending inside it (1.42) and at a larger grant (1.50): raising the grant does
            // not lose it. The walk refines back to the window's start, never beyond the grant.
            Func<float[], float[], float[], bool> window = (point, from, to) => point[0] >= 1.412f && point[0] <= 1.428f;
            TestRunner.True(MountedRouteWalker.Walk(straight, Dist, Lerp, window, unbounded, out route, out cost) && Math.Abs(cost - 1.412f) < 0.001f,
                "The 1 cm grid missed a 1.6 cm window: " + cost);
            TestRunner.True(MountedRouteWalker.Walk(straight, Dist, Lerp, window, 1.50f, out route, out cost) && Math.Abs(cost - 1.412f) < 0.001f,
                "A larger grant lost a window found at a smaller one: " + cost);
            // R7-F1: a 1 cm window (1.445..1.455) on a 3 m segment clipped by a 1.524 m grant: the grid point 1.45 lies inside it.
            TestRunner.True(MountedRouteWalker.Walk(straight, Dist, Lerp, (point, from, to) => point[0] >= 1.445f && point[0] <= 1.455f, 1.524f,
                out route, out cost) && Math.Abs(cost - 1.445f) < 0.001f, "The 1 cm window inside the grant was missed: " + cost);
            // Stated limit: a 4 mm window around 1.415 holds no grid point; the grant point finds it at grant 1.415, a larger grant
            // misses it, and supplying the established position (as every revalidation does) finds it again.
            Func<float[], float[], float[], bool> narrow = (point, from, to) => point[0] >= 1.413f && point[0] <= 1.417f;
            TestRunner.True(MountedRouteWalker.Walk(straight, Dist, Lerp, narrow, 1.415f, out route, out cost), "The grant point missed the narrow window.");
            TestRunner.True(!MountedRouteWalker.Walk(straight, Dist, Lerp, narrow, 1.42f, out route, out cost), "Control: the grid alone found a 4 mm window.");
            TestRunner.True(MountedRouteWalker.Walk(straight, Dist, Lerp, narrow, 1.42f, (from, to) => new[] { 1.4155f / 3f }, out route, out cost) &&
                Math.Abs(cost - 1.413f) < 0.001f, "The established position did not preserve the narrow window: " + cost);
            TestRunner.True(MountedRouteWalker.Walk(straight, Dist, Lerp, window, 1.42f, out route, out cost) && Math.Abs(cost - 1.412f) < 0.001f &&
                cost <= 1.42f && PairedAttackClickAdmissionPolicy.RouteWithinGrant(true, cost, 1.42f),
                "The legal step whose grant ends inside the sight window was refused: " + cost);
            TestRunner.True(!MountedRouteWalker.Walk(straight, Dist, Lerp, window, 1.40f, out route, out cost) && route == null,
                "A grant ending before the sight window produced a route (the prior order must stand).");
            // Never beyond the grant: a later window is not returned for a shorter grant.
            TestRunner.True(!MountedRouteWalker.Walk(straight, Dist, Lerp, (point, from, to) => point[0] >= 1.43f, 1.42f, out route, out cost) &&
                route == null && Math.Abs(cost - 1.42f) < 1e-5f, "An endpoint beyond the grant was returned.");
            // Corner: the route goes east then north around a wall; within reach of the target at (2, 2) everywhere past x = 1,
            // but line of sight is blocked until the route has turned the corner (y >= 0.6). The predicate receives the segment.
            var corner = new List<float[]> { new[] { 0f, 0f }, new[] { 2f, 0f }, new[] { 2f, 1.5f } };
            float[] lastFrom = null, lastTo = null;
            Func<float[], float[], float[], bool> admissible = (point, from, to) =>
            {
                lastFrom = from; lastTo = to;
                return Dist(point, new[] { 2f, 2f }) <= 2.3f && point[1] >= 0.6f;
            };
            TestRunner.True(MountedRouteWalker.Walk(corner, Dist, Lerp, admissible, unbounded, out route, out cost) && Math.Abs(cost - 2.6f) < 0.001f &&
                route.Count == 3 && Math.Abs(route[2][1] - 0.6f) < 0.001f && lastFrom[0] == 2f && lastFrom[1] == 0f && lastTo[1] == 1.5f,
                "The corner route did not stop at the first visible striking point on its own segment: " + cost);
            // A start shifted by more or less than 0.2 m is walked again from its own origin (no reused segment).
            var shifted = new List<float[]> { new[] { -0.3f, 0f }, new[] { 2f, 0f }, new[] { 2f, 1.5f } };
            TestRunner.True(MountedRouteWalker.Walk(shifted, Dist, Lerp, admissible, unbounded, out route, out cost) && Math.Abs(cost - 2.9f) < 0.001f &&
                Math.Abs(route[0][0] + 0.3f) < 1e-6f, "A shifted start was not recosted from its own origin.");
            TestRunner.True(!MountedRouteWalker.Walk(shifted, Dist, Lerp, admissible, 2.7f, out route, out cost), "The shifted route was found within a grant it exceeds.");
            // Never admissible: no route.
            TestRunner.True(!MountedRouteWalker.Walk(corner, Dist, Lerp, (point, from, to) => false, unbounded, out route, out cost) && route == null,
                "A route without legal reach was accepted.");
            // Review R6-F2 heading arithmetic (Unity yaw): a right turn from facing +Z to travelling +X rotates a left-side offset
            // (-0.4, 0) to (0, +0.4).
            float rx, rz;
            MountedHeading.Rotate(-0.4f, 0f, MountedHeading.TurnDegrees(0f, 1f, 0f), out rx, out rz);
            TestRunner.True(Math.Abs(MountedHeading.TurnDegrees(0f, 1f, 0f) - 90f) < 1e-4f && Math.Abs(rx) < 1e-5f && Math.Abs(rz - 0.4f) < 1e-5f &&
                MountedHeading.TurnDegrees(30f, 0f, 0f) == 0f, "The mount heading rotation is wrong.");
        }

        // Review R6-F3: the order allowance the click and revalidation use (RemainingAcrossOrder) equals what the same production
        // MountedMovementState grants when the mount's turn accounting advances it tick by tick (Advance), across the Standard
        // conversion; single-move, step, auto-stop and a spent Standard keep their limits. The mount pays every debit (its
        // native Move cooldown passes 3 into the conversion); the rider's own actions are not involved.
        // PR-2 round 65 (Pro, 2026-12-04): the decision that opens the allowance owns it; every candidate or retry it evaluates
        // joins it; exhaustion is a distinct, sticky end of that decision only; the next decision starts with a fresh allowance.
        private static void CorrespondenceAllowancePerDecision()
        {
            var outside = false;
            try { MountedCorrespondenceWork.Charge(); }
            catch (InvalidOperationException) { outside = true; }
            TestRunner.True(outside && !MountedCorrespondenceWork.Active, "correspondence work outside a decision is refused");

            using (var decision = MountedCorrespondenceWork.Enter("first-tick"))
            {
                TestRunner.True(decision.Owner && decision.Allowance == MountedCorrespondenceWork.DecisionAllowance, "the decision owns the production allowance");
                MountedCorrespondenceWork.Charge();
                using (var candidate = MountedCorrespondenceWork.Enter("planner-route"))
                {
                    TestRunner.True(!candidate.Owner, "a candidate evaluated inside the decision joins its allowance");
                    MountedCorrespondenceWork.Charge();
                    MountedCorrespondenceWork.Charge();
                }
                TestRunner.True(MountedCorrespondenceWork.Active && decision.Used == 3, "the joined work is the decision's own; closing the candidate keeps the decision open");
            }
            TestRunner.True(!MountedCorrespondenceWork.Active && MountedCorrespondenceWork.LastDecision == "first-tick" &&
                MountedCorrespondenceWork.LastUsed == 3 && !MountedCorrespondenceWork.LastExhausted, "the owner closes the decision and records its work");

            MountedCorrespondenceWork.AllowanceOverride = 2;
            try
            {
                MountedCorrespondenceExhausted ended = null, again = null;
                using (MountedCorrespondenceWork.Enter("redelivery"))
                {
                    MountedCorrespondenceWork.Charge();
                    MountedCorrespondenceWork.Charge();
                    try { MountedCorrespondenceWork.Charge(); }
                    catch (MountedCorrespondenceExhausted exhausted) { ended = exhausted; }
                    try { MountedCorrespondenceWork.Charge(); }
                    catch (MountedCorrespondenceExhausted exhausted) { again = exhausted; }
                }
                TestRunner.True(ended != null && ended.Reason == "correspondence-work-exhausted(decision=redelivery;used=3;allowance=2)" &&
                    again != null && MountedCorrespondenceWork.LastExhausted && !MountedCorrespondenceWork.Active,
                    "exhaustion ends the decision with its own reason and stays exhausted for the rest of it");
            }
            finally { MountedCorrespondenceWork.AllowanceOverride = 0; }

            using (var next = MountedCorrespondenceWork.Enter("click-admission"))
            {
                MountedCorrespondenceWork.Charge();
                TestRunner.True(next.Owner && next.Used == 1 && next.Allowance == MountedCorrespondenceWork.DecisionAllowance,
                    "the next decision starts with a fresh production allowance");
            }
        }

        private static void OrderAllowanceMatchesExecution()
        {
            const float speed = 9f, step = 1.524f, dt = 0.05f;
            float Execute(float moveUsed, bool standardUsed, bool singleMove, bool autoStop, out float mountMoveCooldown)
            {
                var state = new MountedMovementState();
                var travelled = 0f; var used = moveUsed;
                for (var tick = 0; tick < 400; tick++)
                {
                    float debit;
                    var granted = state.Advance(dt, speed, step, used, standardUsed, false, false, singleMove, false, false, autoStop, out debit);
                    used += debit;
                    travelled += granted;
                    if (granted <= 0f && tick > 0) break;
                }
                mountMoveCooldown = used;
                return travelled;
            }
            float Admission(float moveUsed, bool standardUsed, bool singleMove, bool autoStop) =>
                new MountedMovementState().RemainingAcrossOrder(speed, step, moveUsed, standardUsed, false, false, singleMove, autoStop);
            float cooldown;
            // Partially spent first Move (1.5 s), TwoActions, auto-stop off: 4.5 s across the order; the mount pays the conversion.
            var executed = Execute(1.5f, false, false, false, out cooldown);
            const float first = 1e-4f;   // PR #70 R2-F1: the full allowance, at the original precision
            TestRunner.True(Math.Abs(Admission(1.5f, false, false, false) - 4.5f) < first && Admission(1.5f, false, false, false) <= executed + 1e-4f &&
                Math.Abs(executed - 4.5f) < 1e-3f && cooldown > 3f,
                "The order allowance did not match execution across the conversion: admission " + Admission(1.5f, false, false, false) + ", executed " + executed + ", cooldown " + cooldown);
            TestRunner.True(Math.Abs(new MountedMovementState().Remaining(speed, step, 1.5f, false, false, false, false) - 1.5f) < 1e-4f,
                "The current-action slice changed (it remains the per-tick native allowance).");
            // Controls: conversion unavailable (Standard spent), single-move limit, auto-stop after the first Move action.
            foreach (var control in new[] { new[] { true, false, false }, new[] { false, true, false }, new[] { false, false, true } })
            {
                var admitted = Admission(1.5f, control[0], control[1], control[2]);
                var done = Execute(1.5f, control[0], control[1], control[2], out cooldown);
                TestRunner.True(Math.Abs(admitted - 1.5f) < first && admitted <= done + 1e-4f && Math.Abs(done - 1.5f) < 1e-3f && cooldown <= 3.0001f,
                    "A limited order exceeded its first action: admission " + admitted + ", executed " + done + ", cooldown " + cooldown);
            }
            // Review R7-F4: an untouched Move, the mount's Standard spent and single-move selected (the rider's mirrored choice).
            // Native clears the single-action limit once the Standard is used (TrySelectMovementLimit), so the mount keeps its one
            // ordinary Move action: admission (the dry run) equals what successive ticks execute, 3 s, all of it debited to the
            // mount's Move (its cooldown reaches 3); nothing is taken from anyone else's actions.
            var combined = Admission(0f, true, true, false);
            var combinedDone = Execute(0f, true, true, false, out cooldown);
            TestRunner.True(Math.Abs(combined - 3f) < first && combined <= combinedDone + 1e-4f && Math.Abs(combinedDone - 3f) < 1e-3f && Math.Abs(cooldown - 3f) < 1e-3f,
                "Single-move with a spent Standard: admission " + combined + ", executed " + combinedDone + ", mount Move cooldown " + cooldown);
            TestRunner.True(Math.Abs(combinedDone - Execute(0f, true, false, false, out cooldown)) < 1e-4f,
                "Single-move with a spent Standard differs from the ordinary single Move action.");
            // The single-move limit still applies while the Standard is unused: one Move action, then stop.
            TestRunner.True(Math.Abs(Admission(0f, false, true, false) - 3f) < first && Math.Abs(Execute(0f, false, true, false, out cooldown) - 3f) < 1e-3f,
                "Single-move with the Standard unused did not stop after one Move action.");
            // The dry run never touches the live state.
            var live = new MountedMovementState();
            live.RemainingAcrossOrder(speed, step, 0f, true, false, false, true, false);
            TestRunner.True(live.TimeMoved == 0f && !live.AutoStopPending, "Admission changed the live movement state.");
            // A five-foot step keeps the step allowance.
            TestRunner.True(Math.Abs(new MountedMovementState().RemainingAcrossOrder(speed, step, 0f, false, false, true, false, false) - step / speed) < first,
                "The step allowance changed.");
            RestrictedSingleMoveMatchesSuccessiveTicks();
        }

        // PR #70 R1-F6 / R2-F1 (round 3): the installed per-tick rule. TurnController.TickMovement re-reads GetRemainingMovementTime(false,
        // EnabledSingleActionMove) before every tick and clamps the tick to it; with the single-action limit and remaining time of three
        // seconds or less (a restricted Move) it returns 0 once MoveAction is positive, so native grants exactly the first tick, whose
        // length is the engine frame's. The prediction (RemainingAcrossOrder) is compared with successive ordinary ticks at two frame
        // lengths and with the mount's resulting Move debit for every restriction, step, single-move, Standard and auto-stop combination:
        // it equals execution everywhere except the first-tick-only state, where it is 0 (FirstTickOnly; click admission keeps native's
        // decision there) while execution moves one frame's tick. Steps, ordinary movement, a spent Standard and the conversion keep their
        // full allowances (1.524 m step at 9 m/s, 3 s, 4.5 s).
        private static void RestrictedSingleMoveMatchesSuccessiveTicks()
        {
            const float speed = 9f, step = 1.524f;
            foreach (var dt in new[] { 1f / 60f, 0.1f })
                foreach (var restricted in new[] { false, true })
                    foreach (var stepMode in new[] { false, true })
                        foreach (var single in new[] { false, true })
                            foreach (var standardUsed in new[] { false, true })
                                foreach (var autoStop in new[] { false, true })
                                    foreach (var moveUsed in new[] { 0f, 1.5f })
                                    {
                                        var state = new MountedMovementState();
                                        var used = moveUsed; var executed = 0f; var ticks = 0;
                                        for (var tick = 0; tick < 2000; tick++)
                                        {
                                            float debit;
                                            var granted = state.Advance(dt, speed, step, used, standardUsed, restricted, stepMode, single, false, false, autoStop, out debit);
                                            if (!(granted > 0f)) break;
                                            used += debit; executed += granted; ticks++;
                                        }
                                        var fresh = new MountedMovementState();
                                        var firstTickOnly = fresh.FirstTickOnly(moveUsed, standardUsed, restricted, stepMode, single);
                                        var predicted = fresh.RemainingAcrossOrder(speed, step, moveUsed, standardUsed, restricted, stepMode, single, autoStop);
                                        var label = "dt=" + dt.ToString("0.###") + " restricted=" + restricted + " step=" + stepMode + " single=" + single +
                                            " standardUsed=" + standardUsed + " autoStop=" + autoStop + " moveUsed=" + moveUsed + ": predicted " + predicted.ToString("R") +
                                            " s, executed " + executed.ToString("R") + " s in " + ticks + " ticks, mount Move debit " + (used - moveUsed).ToString("R") +
                                            ", firstTickOnly=" + firstTickOnly;
                                        TestRunner.True(stepMode || Math.Abs((used - moveUsed) - executed) < 1e-4f, "PR-2 R1-F6: the mount's debit disagreed with its travel (" + label + ").");
                                        if (firstTickOnly)
                                        {
                                            TestRunner.True(predicted == 0f && ticks == 1 && Math.Abs(executed - Math.Min(dt, 3f)) < 1e-5f,
                                                "PR-2 R1-F6: the first-tick-only state was predicted as travel or executed more than one tick (" + label + ").");
                                            if (restricted && dt == 0.1f && !autoStop) Console.WriteLine("    R1-F6 first-tick-only: " + label);
                                        }
                                        else
                                            TestRunner.True(Math.Abs(predicted - executed) < 1e-3f, "PR-2 R2-F1: the prediction differs from successive ordinary ticks (" + label + ").");
                                    }
            var probe = new MountedMovementState();
            Console.WriteLine("    R2-F1 full allowances: fresh step " + (probe.RemainingAcrossOrder(speed, step, 0f, false, false, true, false, false) * speed).ToString("R") +
                " m at 9 m/s; spent Standard " + probe.RemainingAcrossOrder(speed, step, 0f, true, false, false, false, false).ToString("R") + " s; conversion from 1.5 s used " +
                probe.RemainingAcrossOrder(speed, step, 1.5f, false, false, false, false, false).ToString("R") + " s");
            TestRunner.True(Math.Abs(probe.RemainingAcrossOrder(speed, step, 0f, false, false, true, false, false) * speed - 1.524f) < 1e-4f &&
                Math.Abs(probe.RemainingAcrossOrder(speed, step, 0f, true, false, false, false, false) - 3f) < 1e-4f &&
                Math.Abs(probe.RemainingAcrossOrder(speed, step, 1.5f, false, false, false, false, false) - 4.5f) < 1e-4f,
                "PR-2 R2-F1: a step, the spent-Standard Move or the conversion lost part of its allowance.");
        }

        private static readonly MountedAcceptedWorkFacts PlayerMove = new MountedAcceptedWorkFacts { PlayerOrder = true, NeedsApproach = true };

        private static MountedStockAttackDecision FollowThrough(MountedRetainedOrderLedger order, long generation, bool riderReady, bool horseReady) =>
            UnifiedMountedStockAttackPolicy.DecideNext(true, true, false, true, riderReady && !order.RiderEnded(generation), horseReady, !order.Melee, true,
                riderIsLegalActor: true,
                mountIsLegalActor: order.IsCurrent(generation) && UnifiedMountedStockAttackPolicy.MountJoinsIntent(true, false, false, true,
                    order.Automatic, true, order.Superseded(generation)));

        private static void OwnMovesKeepFollowThrough()
        {
            var order = new MountedRetainedOrderLedger();
            order.Begin(7, false, true);
            var wrapper = new object(); var firstMove = new object(); var repathMove = new object();
            // The controller records the wrapper before native Run; the command announces each exact move before submitting it.
            order.RecordOwnIssued(7, wrapper);
            order.RecordOwnIssued(7, firstMove);
            // Native accepts the delegated move into the mount's Move slot: it is CreatedByPlayer and needs approach, yet it is
            // the order's own movement.
            TestRunner.Equal(MountedAcceptedWorkClass.RetainedOwn, order.ObserveAccepted(firstMove, PlayerMove, MountedAcceptedWorkRoute.Slot, "move"),
                "The order's own delegated move was classified as newer work.");
            order.RecordOwnIssued(7, repathMove);
            TestRunner.Equal(MountedAcceptedWorkClass.RetainedOwn, order.ObserveAccepted(repathMove, PlayerMove, MountedAcceptedWorkRoute.Slot, "repath"),
                "The repath replacement was classified as newer work.");
            TestRunner.True(FollowThrough(order, 7, false, true) == MountedStockAttackDecision.DispatchMount && order.OwnCommandCount == 3,
                "Own movement suppressed follow-through.");
            // Rider approached and struck (rider spent): exactly one eligible horse dispatch follows.
            TestRunner.Equal(MountedStockAttackDecision.DispatchRider, FollowThrough(order, 7, true, true), "The rider did not strike first.");
            TestRunner.Equal(MountedStockAttackDecision.DispatchMount, FollowThrough(order, 7, false, true), "The horse did not follow the approached rider.");
            TestRunner.Equal(MountedStockAttackDecision.CompleteTurnBasedIntent, FollowThrough(order, 7, false, false), "A spent horse attacked again.");
            // Negative control: the same move shape, but a genuine player order that this order never issued.
            var playerMove = new object();
            TestRunner.Equal(MountedAcceptedWorkClass.Competing, order.ObserveAccepted(playerMove, PlayerMove, MountedAcceptedWorkRoute.Slot, "player"),
                "A genuine player move was treated as the order's own.");
            TestRunner.Equal(MountedStockAttackDecision.CompleteTurnBasedIntent, FollowThrough(order, 7, false, true), "The horse attacked after a newer player order.");
            // A move announced for an older generation is never adopted by a newer order.
            var newer = new MountedRetainedOrderLedger(); newer.Begin(8, false, true);
            newer.RecordOwnIssued(7, firstMove);
            TestRunner.True(!newer.IsRetainedOwn(firstMove), "An older order's move was adopted by a newer order.");
        }

        private static void AcceptedWorkOverrides()
        {
            MountedRetainedOrderLedger Fresh() { var o = new MountedRetainedOrderLedger(); o.Begin(3, false, true); return o; }
            // Direct queue insertion (AddToQueue): a queued Standard cast on the horse overrides immediately.
            var queued = Fresh();
            var cast = new MountedAcceptedWorkFacts { PlayerOrder = true, NeedsApproach = false };
            TestRunner.Equal(MountedAcceptedWorkClass.Competing, queued.ObserveAccepted(new object(), cast, MountedAcceptedWorkRoute.Queue, "cast"),
                "Directly queued work was not recorded.");
            TestRunner.True(queued.Superseded(3) && queued.OverrideDetail.StartsWith("Queue:", StringComparison.Ordinal), "The queue route was lost.");
            // Work that completes before the rider: the latch persists after the command has left the slot.
            var completed = Fresh();
            completed.ObserveAccepted(new object(), cast, MountedAcceptedWorkRoute.Slot, "finished");
            TestRunner.Equal(MountedStockAttackDecision.CompleteTurnBasedIntent, FollowThrough(completed, 3, false, true), "Finished newer work was forgotten.");
            // A refused submission never reaches an acceptance seam: nothing is recorded.
            var refused = Fresh();
            TestRunner.Equal(MountedStockAttackDecision.DispatchMount, FollowThrough(refused, 3, false, true), "A refused submission was recorded.");
            // Coexisting Free/Swift (in reach or started) does not override; one that must move its actor does.
            var free = Fresh();
            TestRunner.Equal(MountedAcceptedWorkClass.CoexistingFreeOrSwift,
                free.ObserveAccepted(new object(), new MountedAcceptedWorkFacts { PlayerOrder = true, FreeOrSwift = true }, MountedAcceptedWorkRoute.Slot, "swift"),
                "A coexisting Swift action overrode the order.");
            TestRunner.Equal(MountedStockAttackDecision.DispatchMount, FollowThrough(free, 3, false, true), "A coexisting Free/Swift action suppressed follow-through.");
            TestRunner.Equal(MountedAcceptedWorkClass.Competing,
                free.ObserveAccepted(new object(), new MountedAcceptedWorkFacts { PlayerOrder = true, FreeOrSwift = true, NeedsApproach = true }, MountedAcceptedWorkRoute.Slot, "swift-approach"),
                "A Free/Swift action that must move its actor was ignored.");
            // Reactions, the pair's own commands and brain work never override.
            var own = Fresh();
            TestRunner.Equal(MountedAcceptedWorkClass.Reaction, own.ObserveAccepted(new object(), new MountedAcceptedWorkFacts { Reaction = true, PlayerOrder = true }, MountedAcceptedWorkRoute.Slot, "aoo"), "A reaction overrode.");
            TestRunner.Equal(MountedAcceptedWorkClass.PairCommand, own.ObserveAccepted(new object(), new MountedAcceptedWorkFacts { PairCommand = true, PlayerOrder = true }, MountedAcceptedWorkRoute.Queue, "pair"), "A pair command overrode.");
            TestRunner.Equal(MountedAcceptedWorkClass.NotPlayerWork, own.ObserveAccepted(new object(), new MountedAcceptedWorkFacts { AiOrigin = true, PlayerOrder = true }, MountedAcceptedWorkRoute.Slot, "ai"), "Brain work overrode.");
            TestRunner.True(FollowThrough(own, 3, false, true) == MountedStockAttackDecision.DispatchMount && own.CompetingCount == 0,
                "Non-competing work latched.");
            // The same command observed by both seams (Run's queue-instead path reaches AddToQueueInternal inside Run) latches once.
            var twice = Fresh(); var same = new object();
            twice.ObserveAccepted(same, cast, MountedAcceptedWorkRoute.Queue, "a"); twice.ObserveAccepted(same, cast, MountedAcceptedWorkRoute.Queue, "a");
            TestRunner.True(twice.Superseded(3), "Double observation lost the latch.");
            // A cleared order (the intent ended) records nothing.
            var cleared = Fresh(); cleared.Clear();
            cleared.ObserveAccepted(new object(), cast, MountedAcceptedWorkRoute.Slot, "late");
            TestRunner.True(!cleared.Superseded(3) && FollowThrough(cleared, 3, false, true) == MountedStockAttackDecision.CompleteTurnBasedIntent,
                "A cleared order recorded work or allowed follow-through.");
        }

        private static void AttackKindAtAcceptance()
        {
            // A bow order accepted at Begin; its first eligible drive is deferred (the turn is not yet acting) and the rider
            // switches to melee before it: the kind stays the one accepted.
            var bow = new MountedRetainedOrderLedger();
            bow.Begin(11, false, false);
            var riderWeaponNowMelee = true;
            var meleeOrder = bow.IsCurrent(11) ? bow.Melee : riderWeaponNowMelee;
            TestRunner.True(!meleeOrder, "A deferred drive re-derived the kind from the current weapon.");
            TestRunner.Equal(MountedStockAttackDecision.DispatchMount, FollowThrough(bow, 11, false, true), "A retained bow order discarded the in-reach horse's attack.");
            TestRunner.True(!MountedOrderHandoffPolicy.MayCarry(true, true, meleeOrder, !riderWeaponNowMelee, false, true, true),
                "Switching away from the bow gave the retained ranged order a fallen-target handoff.");
            var melee = new MountedRetainedOrderLedger();
            melee.Begin(12, false, true);
            TestRunner.Equal(MountedStockAttackDecision.DispatchMount, FollowThrough(melee, 12, false, true), "The accepted melee order did not reach the horse.");
            // Promotion by the player's click changes the order's provenance without rewriting its accepted weapon kind.
            foreach (var acceptedMelee in new[] { false, true })
            {
                var auto = new MountedRetainedOrderLedger(); auto.Begin(13, true, acceptedMelee);
                TestRunner.Equal(MountedStockAttackDecision.CompleteTurnBasedIntent, FollowThrough(auto, 13, false, true),
                    "An automatic turn-based order spent the horse.");
                auto.PromoteToPlayer();
                TestRunner.True(!auto.Automatic && auto.Melee == acceptedMelee, "Promotion changed the accepted kind or origin.");
                TestRunner.Equal(MountedStockAttackDecision.DispatchMount, FollowThrough(auto, 13, false, true),
                    "The promoted player order discarded the ready, in-reach horse.");
            }
        }

        private static void RealTimeMountSlotSuccessor()
        {
            var order = new MountedRetainedOrderLedger();
            order.Begin(21, true, true);
            var preStartMove = new object();
            order.RecordOwnIssued(21, preStartMove);
            order.ObserveAccepted(preStartMove, PlayerMove, MountedAcceptedWorkRoute.Slot, "own");
            // The wrapper waits for readiness; the order's own carrier occupies the mount slot: no retirement.
            var ownSlot = new List<MountedAutomaticSlotFacts> { new MountedAutomaticSlotFacts { PairOwnedOrReaction = true } };
            var newer = MountedRetainedOrderLedger.NewerPlayerWork(true, MountedAutomaticAttackPolicy.HasPlayerOperation(ownSlot, 0), order.Superseded(21));
            TestRunner.True(MountedAutomaticAttackPolicy.RetireReason(true, true, true, true, true, false, false, true, newer) == null,
                "The order's own carrier retired its order.");
            // A newer player command put directly into a mount slot while the old attack waits retires it on the update an
            // actor becomes strike-ready, before any dispatch.
            order.ObserveAccepted(new object(), PlayerMove, MountedAcceptedWorkRoute.Slot, "mount:UnitMoveTo");
            var playerSlot = new List<MountedAutomaticSlotFacts> { new MountedAutomaticSlotFacts() };
            newer = MountedRetainedOrderLedger.NewerPlayerWork(true, MountedAutomaticAttackPolicy.HasPlayerOperation(playerSlot, 0), order.Superseded(21));
            TestRunner.Equal("newer player operation", MountedAutomaticAttackPolicy.RetireReason(true, true, true, true, true, false, false, true, newer),
                "A newer mount-slot order did not retire the waiting order.");
        }

        // Review R4-F3: both orderings of a stationary player Standard on the horse and an explicit rider click.
        private static void ExplicitOrderVersusOlderSlotWork()
        {
            var occupied = new List<MountedAutomaticSlotFacts> { new MountedAutomaticSlotFacts() };
            var live = MountedAutomaticAttackPolicy.HasPlayerOperation(occupied, 0);
            // 1. The horse's Standard was already running when the rider was clicked: the newer click survives it.
            var click = new MountedRetainedOrderLedger(); click.Begin(31, false, true);
            TestRunner.True(MountedAutomaticAttackPolicy.RetireReason(true, false, true, true, true, false, false, true,
                MountedRetainedOrderLedger.NewerPlayerWork(false, live, click.Superseded(31))) == null, "An older mount action retired a newer rider click.");
            // 2. A newer mount command accepted after the click still retires the older rider order.
            click.ObserveAccepted(new object(), new MountedAcceptedWorkFacts { PlayerOrder = true }, MountedAcceptedWorkRoute.Slot, "mount:cast");
            TestRunner.Equal("newer player operation", MountedAutomaticAttackPolicy.RetireReason(true, false, true, true, true, false, false, true,
                MountedRetainedOrderLedger.NewerPlayerWork(false, live, click.Superseded(31))), "A newer mount command did not retire the older rider order.");
            // Automatic proposals keep the occupied-slot protection.
            var auto = new MountedRetainedOrderLedger(); auto.Begin(32, true, true);
            TestRunner.True(MountedRetainedOrderLedger.NewerPlayerWork(true, live, auto.Superseded(32)), "An automatic order ignored an occupied slot.");
        }

        // PR-1 review R1-F1: a reach-weapon rider has struck; the horse has its Standard but stands outside its natural reach and
        // cannot move. The production selection (MountJoinsIntent feeding DecideNext) offers no horse dispatch; in reach it does.
        private static void FollowThroughNeedsReach()
        {
            Func<bool, bool> joins = inReach => UnifiedMountedStockAttackPolicy.MountJoinsIntent(true, false, false, true, false, true, false, inReach);
            TestRunner.True(!joins(false) && joins(true), "Follow-through ignored the horse's reach.");
            TestRunner.True(UnifiedMountedStockAttackPolicy.MountJoinsIntent(true, true, false, true, false, true, false, false),
                "An explicit mount order lost its own approach.");
            foreach (var ranged in new[] { false, true })
            {
                var outside = UnifiedMountedStockAttackPolicy.DecideNext(true, true, false, true, false, true, ranged, false, true, joins(false), false);
                var inside = UnifiedMountedStockAttackPolicy.DecideNext(true, true, false, true, false, true, ranged, true, true, joins(true), false);
                TestRunner.True(outside != MountedStockAttackDecision.DispatchMount && inside == MountedStockAttackDecision.DispatchMount,
                    "Horse dispatch for a " + (ranged ? "ranged" : "melee") + " order outside reach: " + outside + "; in reach: " + inside);
            }
        }

        // PR-1 review R1-F3: the rider-ended mark belongs to one generation.
        private static void RiderEndedLedger()
        {
            var ledger = new MountedRetainedOrderLedger();
            ledger.Begin(4, false, true);
            TestRunner.True(!ledger.RiderEnded(4), "A fresh order started with its rider ended.");
            ledger.MarkRiderEnded(3);
            TestRunner.True(!ledger.RiderEnded(4) && !ledger.RiderEnded(3), "A stale generation marked the order.");
            ledger.MarkRiderEnded(4);
            TestRunner.True(ledger.RiderEnded(4) && FollowThrough(ledger, 4, true, true) == MountedStockAttackDecision.DispatchMount,
                "The rider end was not kept, or it ended the horse's follow-through.");
            ledger.Begin(5, false, true);
            TestRunner.True(!ledger.RiderEnded(5), "A new order inherited the rider end.");
        }

        private static void RiderAttackTerminalFollowThrough()
        {
            var refusedRider = new MountedOrderTerminalFacts
            {
                OwnedByOrder = true, OrderCurrent = true, EndedWithoutExecution = true, TurnBased = true, MountMayFollow = true,
                RiderAttackCommand = true, CapabilityIsCause = true
            };
            TestRunner.Equal(MountedOrderTerminalDisposition.RiderEndedForHorse, MountedRetainedOrderLedger.DecideTerminal(refusedRider),
                "An ordinary ranged rider's evidenced capability refusal retired the horse's opportunity.");
            var order = new MountedRetainedOrderLedger();
            order.Begin(6, false, false);
            order.MarkRiderEnded(6);
            TestRunner.Equal(MountedStockAttackDecision.DispatchMount, FollowThrough(order, 6, true, true),
                "A recovered rider was redispatched instead of the ready horse after its own refusal.");
            TestRunner.Equal(MountedStockAttackDecision.CompleteTurnBasedIntent, FollowThrough(order, 6, true, false),
                "A refusal created an attack for the spent horse or repeated the rider.");
            order.ObserveAccepted(new object(), PlayerMove, MountedAcceptedWorkRoute.Slot, "newer player move");
            TestRunner.Equal(MountedStockAttackDecision.CompleteTurnBasedIntent, FollowThrough(order, 6, true, true),
                "The retained refusal overrode newer player work.");

            var changed = refusedRider;
            changed.EndedWithoutExecution = false; changed.RetainsIntent = true;
            changed.Delivered = true; changed.AttackRuleObserved = true; changed.CompletedAttacks = 1;
            TestRunner.Equal(MountedOrderTerminalDisposition.Keep, MountedRetainedOrderLedger.DecideTerminal(changed),
                "A completed ranged attack became an unexecuted rider refusal instead of retaining its order normally.");
            // A target-wide failure or a different actor/origin must not borrow the rider-only refusal transition.
            changed = refusedRider; changed.TargetInvalid = true;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "An invalid target kept the horse's order.");
            changed = refusedRider; changed.CapabilityIsCause = false;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "An unexplained failure became a rider-specific refusal.");
            changed = refusedRider; changed.OrderCurrent = false;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "An old generation kept a horse opportunity.");
            changed = refusedRider; changed.AutomaticOrder = true;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "An automatic order became a paired player follow-through.");
            changed = refusedRider; changed.MountActorOrder = true;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "An explicit mount order became a rider refusal.");
            changed = refusedRider; changed.RiderAttackCommand = false;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "A non-rider command became a rider refusal.");
            // Codex review R1-F5: with separate turns (no paired activation, no legacy unified turn) the horse can never follow, so the
            // rider's refusal is answered at its own terminal instead of waiting for a recheck that cannot dispatch.
            changed = refusedRider; changed.MountMayFollow = false;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "A separate-turn rider refusal waited for a horse that cannot follow.");
            // Codex review R2-G1: the same refusal reported by a native interrupt of the first windup (not a successful force-finish) is
            // answered too, never retired silently; with a horse that can follow it still waits for the recheck.
            changed.EndedWithoutExecution = false;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "A separate-turn rider refusal that ended by interrupt was retired silently.");
            changed.MountMayFollow = true;
            TestRunner.Equal(MountedOrderTerminalDisposition.RiderEndedForHorse, MountedRetainedOrderLedger.DecideTerminal(changed), "An interrupted first windup lost the paired horse's recheck.");            changed = refusedRider; changed.TurnBased = false;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "The turn-based refusal rule changed a real-time terminal.");

            // KI06B2: without turns the animal of a shooting rider found the enemy gone from its reach. The rider's order goes on.
            var missed = new MountedOrderTerminalFacts { OwnedByOrder = true, OrderCurrent = true, EndedWithoutExecution = true, RangedOrder = true, MountLostItsOpportunity = true };
            TestRunner.Equal(MountedOrderTerminalDisposition.Keep, MountedRetainedOrderLedger.DecideTerminal(missed), "The animal's lost chance ended the rider's order to shoot.");
            changed = missed; changed.EndedWithoutExecution = false; changed.Delivered = changed.AttackRuleObserved = true; changed.CompletedAttacks = 1;
            TestRunner.Equal(MountedOrderTerminalDisposition.Keep, MountedRetainedOrderLedger.DecideTerminal(changed), "What the animal lost after its first blow ended the rider's order to shoot.");
            changed = missed; changed.TurnBased = true;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "The rule changed an order in turns.");
            changed = missed; changed.RangedOrder = false;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "An order to strike was kept for the animal's lost chance.");
            changed = missed; changed.MountLostItsOpportunity = false;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "Another end without a strike kept the order.");
            changed = missed; changed.OrderCurrent = false;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "An old order was kept for the animal's lost chance.");
            changed = missed; changed.AutomaticOrder = true;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "An automatic order was kept for the animal's lost chance.");
            changed = missed; changed.MountActorOrder = true;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "The animal's own order was kept after its lost chance.");
            changed = missed; changed.RiderAttackCommand = true;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "The rider's own failed attack counted as the animal's.");
            changed = missed; changed.TargetInvalid = true;
            TestRunner.Equal(MountedOrderTerminalDisposition.RetireUnexecuted, MountedRetainedOrderLedger.DecideTerminal(changed), "An order on an invalid target was kept.");
            changed = missed; changed.OwnedByOrder = false;
            TestRunner.Equal(MountedOrderTerminalDisposition.NotOrdersCommand, MountedRetainedOrderLedger.DecideTerminal(changed), "Somebody else's command counted as the order's.");

            // KI06B2: a player's order holds for the kind of weapon it was accepted with.
            var armed = new MountedRetainedOrderLedger(); armed.Begin(40, false, false);
            TestRunner.True(armed.WeaponKindChanged(40, false) && !armed.WeaponKindChanged(40, true), "An order to shoot was not told from one to strike.");
            TestRunner.True(!armed.WeaponKindChanged(39, false), "An older order was judged by the present one's weapon.");
            armed.Begin(41, false, true);
            TestRunner.True(armed.WeaponKindChanged(41, true) && !armed.WeaponKindChanged(41, false), "An order to strike was not told from one to shoot.");
            armed.Begin(42, true, false);
            TestRunner.True(!armed.WeaponKindChanged(42, false), "An automatic order, which its brain renews, was judged as the player's.");
        }

        // PR-1 review R1-F10: the production selection seam (NativeAttackTieBreak.Choose) with native's weights.
        private static void FreshAcquisitionTieBreak()
        {
            object farther = "farther-last-target", nearer = "nearer";
            var ranked = new List<NativeRankedCandidate>
            {
                new NativeRankedCandidate { Unit = farther, Weight = 1f, Distance = 3f, Eligible = true },
                new NativeRankedCandidate { Unit = nearer, Weight = 0f, Distance = 1.5f, Eligible = true }
            };
            TestRunner.True(ReferenceEquals(NativeAttackTieBreak.Choose(ranked, farther, null, true), nearer), "Fresh acquisition kept the farther last target.");
            TestRunner.True(ReferenceEquals(NativeAttackTieBreak.Choose(ranked, farther, farther, true), farther), "A live order lost its target.");
            TestRunner.True(ReferenceEquals(NativeAttackTieBreak.Choose(ranked, farther, null, false), farther), "A ranged proposal was retargeted.");
            var manual = new List<NativeRankedCandidate>
            {
                new NativeRankedCandidate { Unit = farther, Weight = 1000001f, Distance = 3f, Eligible = true },
                new NativeRankedCandidate { Unit = nearer, Weight = 0f, Distance = 1.5f, Eligible = true }
            };
            TestRunner.True(ReferenceEquals(NativeAttackTieBreak.Choose(manual, farther, null, true), farther), "A manual target was outranked.");
            // PR-1 review R7-F1: an ineligible proposal is not the distance to beat; the farther eligible equal-ranked candidate wins;
            // with both ineligible the proposal is returned (and refused by the proposal policy).
            var proposedBlocked = new List<NativeRankedCandidate>
            {
                new NativeRankedCandidate { Unit = nearer, Weight = 0f, Distance = 1.5f, Eligible = false },
                new NativeRankedCandidate { Unit = farther, Weight = 0f, Distance = 3f, Eligible = true }
            };
            TestRunner.True(ReferenceEquals(NativeAttackTieBreak.Choose(proposedBlocked, nearer, null, true), farther), "R7-F1: an ineligible proposal kept a farther legal target from selection.");
            var bothBlocked = new List<NativeRankedCandidate>
            {
                new NativeRankedCandidate { Unit = nearer, Weight = 0f, Distance = 1.5f, Eligible = false },
                new NativeRankedCandidate { Unit = farther, Weight = 0f, Distance = 3f, Eligible = false }
            };
            TestRunner.True(ReferenceEquals(NativeAttackTieBreak.Choose(bothBlocked, nearer, null, true), nearer), "R7-F1: with no eligible candidate the proposal was not returned.");
            var ineligible = new List<NativeRankedCandidate>
            {
                new NativeRankedCandidate { Unit = farther, Weight = 1f, Distance = 3f, Eligible = true },
                new NativeRankedCandidate { Unit = nearer, Weight = 0f, Distance = 1.5f, Eligible = false }
            };
            TestRunner.True(ReferenceEquals(NativeAttackTieBreak.Choose(ineligible, farther, null, true), farther), "An ineligible nearer enemy was chosen.");
        }

        // Review R4-F8: a sustained order releases finished identities and keeps the live repath replacement.
        private static void LedgerReleasesFinished()
        {
            var order = new MountedRetainedOrderLedger(); order.Begin(41, true, true);
            var finished = new HashSet<object>();
            var wrapper = new object(); order.RecordOwnIssued(41, wrapper);
            object live = null;
            for (var strike = 0; strike < 20; strike++)
            {
                var move = new object(); order.RecordOwnIssued(41, move);
                if (live != null) finished.Add(live);
                live = move;
                order.ReleaseFinished(finished.Contains);
            }
            TestRunner.True(order.OwnCommandCount == 2 && order.IsRetainedOwn(live) && order.IsRetainedOwn(wrapper),
                "Finished identities were retained (" + order.OwnCommandCount + ") or the live carrier was forgotten.");
        }

        private static void MountHoldProvenance()
        {
            var hold = new MountedHoldProvenance();
            // Hold set on the horse before the pair was established (or left in a save), rider unheld: honored.
            TestRunner.True(MountedHoldProvenance.AutomaticMovementForbidden(false, false, true, hold.MountHoldRestrictsAutomatic(true)),
                "A Hold that predates the pair let the horse travel automatically.");
            // A Hold change during travel: the next update's retirement stops the automatic approach.
            TestRunner.Equal("hold out of reach", MountedAutomaticAttackPolicy.RetireReason(true, true, true, true, true, false,
                MountedHoldProvenance.AutomaticMovementForbidden(false, false, true, hold.MountHoldRestrictsAutomatic(true)), false, false),
                "A Hold during travel did not stop the automatic approach.");
            // Unheld horse: lawful.
            TestRunner.True(!MountedHoldProvenance.AutomaticMovementForbidden(false, false, true, hold.MountHoldRestrictsAutomatic(false)),
                "An unheld horse was restricted.");
            // Exact carrier-produced Hold: the OnAction write is undone; only an undo that could not apply leaves positive
            // provenance, and that one Hold alone is not honored.
            TestRunner.True(MountedHoldProvenance.RestoreHoldAfterMoveAction(true, false, true) &&
                !MountedHoldProvenance.RestoreHoldAfterMoveAction(false, false, true) &&
                !MountedHoldProvenance.RestoreHoldAfterMoveAction(true, true, true), "The carrier Hold restore was misapplied.");
            hold.ObserveUnrestoredCarrierHold();
            TestRunner.True(!hold.MountHoldRestrictsAutomatic(true), "A carrier-produced Hold with positive provenance restricted the pair.");
            // The player's Hold or an explicit Stop/release ends that provenance.
            hold.ObservePlayerHoldInput(true);
            TestRunner.True(hold.MountHoldRestrictsAutomatic(true), "The player's Hold after a carrier write was not honored.");
            hold.ObserveUnrestoredCarrierHold(); hold.Observe(false);
            TestRunner.True(!hold.CarrierInducedHold && hold.MountHoldRestrictsAutomatic(true), "A released Hold kept its old provenance.");
            TestRunner.True(MountedHoldProvenance.AutomaticMovementForbidden(true, false, true, false) &&
                MountedHoldProvenance.AutomaticMovementForbidden(false, true, true, false) &&
                MountedHoldProvenance.AutomaticMovementForbidden(false, false, false, false), "Rider Hold, a completed player move or an immobile mount lost its effect.");
            TestRunner.True(MountedHoldProvenance.NativeRunKeepsMountHold(true, true) && !MountedHoldProvenance.NativeRunKeepsMountHold(true, false) &&
                !MountedHoldProvenance.NativeRunKeepsMountHold(false, true), "Run's Hold keep was misapplied.");
        }

        private static void PreStartApproach()
        {
            // Striker selection: the rider when it may strike, otherwise the horse; an explicit horse order is the horse's.
            // alpha.8 section 3: facing while a queued strike waits stationary and admitted; never during travel or after start.
            TestRunner.True(MountedPreStartApproachPolicy.FacesTargetWhileWaiting(true, false, false, false, false, false, true),
                "A stationary admitted wait did not face its target.");
            TestRunner.True(!MountedPreStartApproachPolicy.FacesTargetWhileWaiting(false, false, false, false, false, false, true) &&
                !MountedPreStartApproachPolicy.FacesTargetWhileWaiting(true, false, false, true, false, false, true) &&
                !MountedPreStartApproachPolicy.FacesTargetWhileWaiting(true, false, false, false, true, false, true) &&
                !MountedPreStartApproachPolicy.FacesTargetWhileWaiting(true, false, false, false, false, true, true) &&
                !MountedPreStartApproachPolicy.FacesTargetWhileWaiting(true, true, false, false, false, false, true) &&
                !MountedPreStartApproachPolicy.FacesTargetWhileWaiting(true, false, true, false, false, false, true) &&
                !MountedPreStartApproachPolicy.FacesTargetWhileWaiting(true, false, false, false, false, false, false),
                "Facing ran out of range, during travel, after start or finish, or on an invalid target.");
            TestRunner.True(Math.Abs(MountedPreStartApproachPolicy.HeadingError(0f, 1f, 0f) - 90f) < 0.01f &&
                Math.Abs(MountedPreStartApproachPolicy.HeadingError(90f, 0f, 1f) + 90f) < 0.01f &&
                Math.Abs(MountedPreStartApproachPolicy.HeadingError(350f, 0f, 1f) - 10f) < 0.01f &&
                Math.Abs(MountedPreStartApproachPolicy.HeadingError(10f, 0f, -1f) - 170f) < 0.01f &&
                MountedPreStartApproachPolicy.HeadingError(45f, 0f, 0f) == 0f, "The heading error is not the signed smallest angle to the target.");
            TestRunner.Equal(MountedEarlyStriker.Rider, MountedPreStartApproachPolicy.SelectStriker(false, true, true), "The rider was not the striker.");
            // Review R5-F6: a temporarily unable rider (dazed) never converts its order into a horse attack: no early striker.
            TestRunner.Equal(MountedEarlyStriker.None, MountedPreStartApproachPolicy.SelectStriker(false, false, true), "A rider order became a horse attack.");
            TestRunner.Equal(MountedEarlyStriker.Mount, MountedPreStartApproachPolicy.SelectStriker(true, true, true), "An explicit horse order went to the rider.");
            TestRunner.Equal(MountedEarlyStriker.None, MountedPreStartApproachPolicy.SelectStriker(true, true, false), "A restricted horse struck.");
            TestRunner.Equal(MountedEarlyStriker.None, MountedPreStartApproachPolicy.SelectStriker(false, false, false), "A striker was invented.");
            // Dispatch before readiness: planned strike not admissible where the pair stands, no actor ready, movement lawful.
            bool Early(bool selected = true, bool forbidden = false, bool admissible = false, bool riderReady = false, bool mountReady = false, bool realTime = true) =>
                MountedPreStartApproachPolicy.DispatchBeforeStrikeReadiness(realTime, selected, forbidden, admissible, riderReady, mountReady);
            TestRunner.True(Early(), "An out-of-reach order waited for strike readiness before moving.");
            TestRunner.True(!Early(admissible: true) && !Early(riderReady: true) && !Early(mountReady: true) && !Early(selected: false) &&
                !Early(forbidden: true) && !Early(realTime: false), "Dispatch before readiness applied where it must not.");
            MountedPreStartApproachAction Step(bool inSlot = true, bool started = false, bool perceived = true, bool forbidden = false, bool admissible = false,
                bool live = false, bool owns = true, bool displaced = false, bool slotsFree = true, int failed = 0, bool retryDue = false, bool realTime = true) =>
                MountedPreStartApproachPolicy.Decide(inSlot, realTime, true, started, false, perceived, forbidden, admissible, live, owns, displaced, slotsFree, failed, retryDue);
            // Queue-only acceptance behind a native prerequisite: native never ticks a queued command (as for an unmounted
            // attacker), so no movement; once promotion places the order in its slot, movement is admitted while the start waits.
            TestRunner.Equal(MountedPreStartApproachAction.None, Step(inSlot: false), "A queued order moved before promotion.");
            TestRunner.Equal(MountedPreStartApproachAction.Issue, Step(), "Movement was not admitted after promotion while the strike waited.");
            TestRunner.Equal(MountedPreStartApproachAction.Keep, Step(live: true), "The live carrier was not kept.");
            TestRunner.Equal(MountedPreStartApproachAction.Reissue, Step(live: true, displaced: true), "A moved target was not re-approached.");
            TestRunner.Equal(MountedPreStartApproachAction.Stop, Step(live: true, admissible: true), "The pair kept moving inside legal range.");
            TestRunner.Equal(MountedPreStartApproachAction.None, Step(admissible: true), "An in-range order moved.");
            TestRunner.True(Step(live: true, forbidden: true) == MountedPreStartApproachAction.Stop &&
                Step(live: true, perceived: false) == MountedPreStartApproachAction.Stop &&
                Step(live: true, realTime: false) == MountedPreStartApproachAction.Stop &&
                Step(live: true, started: true) == MountedPreStartApproachAction.Stop &&
                Step(live: true, inSlot: false) == MountedPreStartApproachAction.Stop, "The carrier outlived its lawful approach.");
            TestRunner.Equal(MountedPreStartApproachAction.Wait, Step(slotsFree: false), "A carrier was forced past a newer mount order.");
            TestRunner.Equal(MountedPreStartApproachAction.Stop, Step(live: true, owns: false), "A displaced carrier kept being driven.");
            TestRunner.Equal(MountedPreStartApproachAction.Wait, Step(failed: 1, retryDue: false), "A failed route was retried at once.");
            TestRunner.Equal(MountedPreStartApproachAction.Issue, Step(failed: 1, retryDue: true), "A failed route was not retried.");
            TestRunner.Equal(MountedPreStartApproachAction.None, Step(failed: MountedPreStartApproachPolicy.MaximumFailedRoutes, retryDue: true),
                "A failed route was requested without bound.");
        }

        private static void TurnBasedClickAdmission()
        {
            PairedAttackClickAdmission Decide(out string reason, bool ignored = true, bool addressable = true, bool attack = true,
                bool inRange = false, bool route = true, float routeMetres = 1.2f, float granted = 1.5f, bool endpoint = true,
                bool melee = true, bool selected = true, bool empty = true, bool current = true, bool terrain = false, bool ability = false) =>
                PairedAttackClickAdmissionPolicy.Decide(ignored, true, addressable, selected, empty, current, terrain, ability, melee, attack,
                    inRange, route, endpoint, routeMetres, granted, out reason);
            string why;
            // A legal five-foot step: the mount's remaining step covers its native route to a point that admits the strike.
            TestRunner.Equal(PairedAttackClickAdmission.AdmitRoute, Decide(out why, routeMetres: 1.2f, granted: 1.5f), "A legal step was refused.");
            // Ordinary movement within the mount's granted Move.
            TestRunner.Equal(PairedAttackClickAdmission.AdmitRoute, Decide(out why, routeMetres: 6.4f, granted: 9.1f), "Ordinary movement was refused.");
            // Already in mounted reach after the mount's movement is spent: no locomotion grant is involved.
            TestRunner.Equal(PairedAttackClickAdmission.AdmitInRange, Decide(out why, inRange: true, route: false, routeMetres: float.NaN, granted: 0f),
                "An in-range attack after spent movement was refused.");
            // Insufficient movement and blocked routes keep native's refusal (the previous order stays).
            TestRunner.Equal(PairedAttackClickAdmission.NativeDecision, Decide(out why, routeMetres: 6.4f, granted: 1.5f), "An over-budget route was admitted.");
            TestRunner.Equal("insufficient-movement", why, "The over-budget reason was lost.");
            TestRunner.Equal(PairedAttackClickAdmission.NativeDecision, Decide(out why, route: false), "A failed route was admitted.");
            TestRunner.Equal(PairedAttackClickAdmission.NativeDecision, Decide(out why, endpoint: false), "A route ending out of reach or sight was admitted.");
            // PR #70 R1-F1: a complete native route without a proven executable arrival (for example only the unbounded walk's
            // diagnostic reach, 1.412 m against a 1.410 m grant) never authorizes movement, and a proven route needs no tolerance.
            TestRunner.True(Decide(out why, endpoint: false, routeMetres: 1.412f, granted: 1.41f) == PairedAttackClickAdmission.NativeDecision && why == "no-proven-route",
                "A diagnostic distance authorized movement (" + why + ").");
            TestRunner.True(Decide(out why, routeMetres: 1.412f, granted: 1.41f) == PairedAttackClickAdmission.NativeDecision && why == "insufficient-movement" &&
                Decide(out why, routeMetres: 1.41f, granted: 1.41f) == PairedAttackClickAdmission.AdmitRoute,
                "The grant comparison used a tolerance.");
            TestRunner.Equal(PairedAttackClickAdmission.NativeDecision, Decide(out why, routeMetres: 1.2f, granted: 0f), "Spent movement admitted a route.");
            // Not the rider's lawful attack input: native decides (another initiative arrangement's actor, refused Standard, a
            // non-attack prediction, stale predictions, terrain, a selected ability, a busy rider).
            TestRunner.True(Decide(out why, addressable: false) == PairedAttackClickAdmission.NativeDecision &&
                Decide(out why, attack: false) == PairedAttackClickAdmission.NativeDecision &&
                Decide(out why, melee: false) == PairedAttackClickAdmission.NativeDecision &&
                Decide(out why, current: false) == PairedAttackClickAdmission.NativeDecision &&
                Decide(out why, terrain: true) == PairedAttackClickAdmission.NativeDecision &&
                Decide(out why, ability: true) == PairedAttackClickAdmission.NativeDecision &&
                Decide(out why, empty: false) == PairedAttackClickAdmission.NativeDecision &&
                Decide(out why, selected: false) == PairedAttackClickAdmission.NativeDecision, "Unrelated input was admitted.");
            // A click native accepted is never touched.
            TestRunner.Equal(PairedAttackClickAdmission.NativeDecision, Decide(out why, ignored: false, inRange: true), "An accepted click was altered.");
        }

        private static void EngagementAttribution()
        {
            var record = new MountedEngagementRecord();
            // A proposal before the first combat update opens the window.
            record.ObserveProposal(100d, "kobold-far", "kobold-1", "[*kobold-far:2.4:0,kobold-1:1.6:0];bestScore=1", true, 4, null);
            TestRunner.True(record.IsOpen && record.OrderGeneration == 4, "An early proposal was dropped.");
            TestRunner.Equal("accepted-not-dispatched", record.FirstStop(), "An accepted order was misnamed.");
            record.ObserveDispatch(5);
            TestRunner.Equal("accepted-not-dispatched", record.FirstStop(), "Another order's dispatch was attributed.");
            // Unrelated movement finishes between samples, then a stationary automatic wrapper is admitted: the interval that
            // spans the change of owner credits nothing, and a wrapper without a carrier credits nothing.
            var wrapper = new object();
            record.ObserveDispatch(4);
            record.ObserveInterval(2.5f, null, null, false, false);
            record.ObserveInterval(1.5f, null, wrapper, false, false);
            record.ObserveInterval(0.0f, wrapper, wrapper, false, false);
            TestRunner.Equal("dispatched-not-moved", record.FirstStop(), "Unrelated or change-of-owner movement was credited to a stationary wrapper.");
            // A genuinely moving automatic carrier: the same exact carrier at both ends of each interval.
            var carrier = new object();
            record.ObserveInterval(0.4f, wrapper, carrier, false, false);
            record.ObserveInterval(0.6f, carrier, carrier, false, false);
            TestRunner.True(record.FirstStop() == "dispatched-moved" && System.Math.Abs(record.OwnDisplacementMetres - 0.6f) < 1e-5f,
                "The carrier's own travel was misattributed: " + record.OwnDisplacementMetres);
            TestRunner.True(!record.Due(102d) && record.Due(103d), "The report time was wrong.");
            var line = record.Report();
            // Review R5-F8: native's proposal and the pair's selection are reported separately.
            TestRunner.True(line.Contains("order=4") && line.Contains("proposed=kobold-far") && line.Contains("selected=kobold-1") &&
                line.Contains("nativeRanking=[*kobold-far"), "The report lost its attribution: " + line);
            // A player operation before any automatic dispatch: player movement is never automatic progress.
            var player = new MountedEngagementRecord();
            player.Open(0d);
            player.ObservePlayerOperation();
            player.ObserveInterval(3f, null, null, true, true);
            TestRunner.True(player.FirstStop() == "player-command" && player.OwnDisplacementMetres == 0f && player.PlayerDisplacementMetres == 3f,
                "Player movement was attributed to the automatic order.");
            var refused = new MountedEngagementRecord();
            refused.ObserveProposal(0d, "kobold-2", "kobold-2", null, false, -1, "hold-out-of-reach");
            TestRunner.Equal("refused:hold-out-of-reach", refused.FirstStop(), "A refusal lost its reason.");
            var none = new MountedEngagementRecord(); none.Open(0d);
            TestRunner.Equal("no-proposal", none.FirstStop(), "An absent proposal was misnamed.");
        }

        // Review R1-F11: the pair's tie-break among candidates native ranked equal (production NativeAttackTieBreak).
        private static void EqualRankTieBreak()
        {
            var far = new object(); var near = new object(); var outside = new object();
            NativeRankedCandidate C(object unit, float weight, float distance, bool eligible = true) =>
                new NativeRankedCandidate { Unit = unit, Weight = weight, Distance = distance, Eligible = eligible };
            // Review R5-F7: the same farther-first equal-rank proposal through the ranged (mounted archery) entry keeps the brain's choice.
            var rangedList = new List<NativeRankedCandidate> { C(far, 0f, 2.4f), C(near, 0f, 1.6f) };
            TestRunner.True(ReferenceEquals(far, NativeAttackTieBreak.Choose(rangedList, far, null, false)), "A ranged proposal was retargeted.");
            // Two equally eligible in-reach hostiles in farther-first order: native would take the farther; the pair takes the nearer.
            var ranked = new List<NativeRankedCandidate> { C(far, 0f, 2.4f), C(near, 0f, 1.6f), C(outside, -0.009f, 9f) };
            TestRunner.True(ReferenceEquals(near, NativeAttackTieBreak.Choose(ranked, far, null, true)), "The nearer equally ranked hostile was not chosen.");
            // The nearer one ineligible (unconscious, disliked, unattackable or invalid under Hold): native's proposal stands.
            ranked[1] = C(near, 0f, 1.6f, false);
            TestRunner.True(ReferenceEquals(far, NativeAttackTieBreak.Choose(ranked, far, null, true)), "An ineligible nearer hostile was chosen.");
            // Different weights (manual target, out-of-reach distance) are never reordered.
            var manual = new object();
            var withManual = new List<NativeRankedCandidate> { C(manual, 1000000f, 8f), C(near, 0f, 1.6f) };
            TestRunner.True(ReferenceEquals(manual, NativeAttackTieBreak.Choose(withManual, manual, null, true)), "A manual target was replaced.");
            // A live automatic order already on one of the tied candidates keeps it (no oscillation).
            ranked[1] = C(near, 0f, 1.6f);
            TestRunner.True(ReferenceEquals(far, NativeAttackTieBreak.Choose(ranked, far, far, true)) &&
                ReferenceEquals(far, NativeAttackTieBreak.Choose(ranked, near, far, true)), "A live order on a tied target oscillated.");
            TestRunner.True(ReferenceEquals(far, NativeAttackTieBreak.Choose(ranked, far, outside, true)) == false, "The tie-break ignored distance.");
        }

        private static void NativeTargetChoice()
        {
            NativeAttackCandidate C(string id, float distance, bool inRange = false, bool manual = false, bool excluded = false,
                bool unreachable = false, bool unconscious = false, bool disliked = false) =>
                new NativeAttackCandidate { Id = id, Distance = distance, InActionRange = inRange, ManualTarget = manual, Excluded = excluded,
                    Unreachable = unreachable, InLineOfSight = true, Unconscious = unconscious, Disliked = disliked };
            // Two eligible hostiles, both outside reach, in either list order: the nearer wins in real time.
            TestRunner.Equal("near", NativeAttackTargetChoiceModel.Choose(new[] { C("far", 12f), C("near", 7f) }, false, false), "The nearer eligible hostile lost.");
            TestRunner.Equal("near", NativeAttackTargetChoiceModel.Choose(new[] { C("near", 7f), C("far", 12f) }, false, false), "List order decided.");
            // The nearer one ineligible: unaware/dead/untargetable (excluded), or unreachable outside reach.
            TestRunner.Equal("far", NativeAttackTargetChoiceModel.Choose(new[] { C("far", 12f), C("near", 7f, excluded: true) }, false, false), "An excluded hostile was chosen.");
            TestRunner.Equal("far", NativeAttackTargetChoiceModel.Choose(new[] { C("far", 12f), C("near", 7f, unreachable: true) }, false, false), "An unreachable hostile was chosen.");
            // An unconscious or disliked nearer hostile is outranked by a conscious, liked farther one.
            TestRunner.Equal("far", NativeAttackTargetChoiceModel.Choose(new[] { C("far", 12f), C("near", 7f, unconscious: true) }, false, false), "The unconscious penalty was lost.");
            TestRunner.Equal("far", NativeAttackTargetChoiceModel.Choose(new[] { C("far", 12f), C("near", 7f, disliked: true) }, false, false), "The impatience penalty was lost.");
            // Without a manual target, a hostile already in reach outranks one that needs movement (InRange 1.0 versus 0.8).
            TestRunner.Equal("adjacent", NativeAttackTargetChoiceModel.Choose(new[] { C("near", 3f), C("adjacent", 1f, inRange: true) }, false, false),
                "Native's in-reach preference was not modelled.");
            // ManualAttackAiAction (BaseScore 10) keeps the player's manual target even beside an adjacent hostile.
            TestRunner.Equal("manual", NativeAttackTargetChoiceModel.Choose(new[] { C("manual", 9f, manual: true), C("adjacent", 1f, inRange: true) }, false, false),
                "An explicit farther target was replaced.");
            // A held rider's out-of-reach manual target is invalid; native falls back to the in-reach hostile.
            TestRunner.Equal("adjacent", NativeAttackTargetChoiceModel.Choose(new[] { C("manual", 9f, manual: true), C("adjacent", 1f, inRange: true) }, false, true),
                "A held rider chased its out-of-reach manual target.");
            // Both out of reach: the player's manual target is kept.
            TestRunner.Equal("manual", NativeAttackTargetChoiceModel.Choose(new[] { C("near", 5f), C("manual", 9f, manual: true) }, false, false), "The manual target was not kept.");
            // Hold (AiMovementForbidden): only an in-reach target in sight is valid.
            TestRunner.Equal(null, NativeAttackTargetChoiceModel.Choose(new[] { C("near", 5f) }, false, true), "A held rider chose an out-of-reach target.");
        }
    }
}
