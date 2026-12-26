using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    internal static class MountedChargePolicyTests
    {
        private static MountedChargeRequest Lawful()
        {
            return new MountedChargeRequest
            {
                FeatureEnabled = true,
                RelationshipMounted = true,
                ExactPair = true,
                RiderDirectlyControllable = true,
                LifecycleBoundary = false,
                InCombat = true,
                TurnBased = false,
                RiderTurn = true,
                TurnActingOrPreparing = true,
                TurnActing = true,
                TurnTimeMoved = 0f,
                RiderCanActInCombat = true,
                RiderStandardCooldown = 0f,
                RiderMoveCooldown = 0f,
                DeliveringOwnShell = false,
                WeaponPresent = true,
                WeaponIsRanged = false,
                TargetValid = true,
                TargetVisible = true,
                TargetHostile = true,
                TargetAttackable = true,
                AlreadyActiveCommand = false,
                MountCommandsIdle = true,
                Distance = 9f,
                MinimumRange = 4.6f,
                MaximumRange = 30.48f,
                StraightRoute = true,
                LandingBlocked = false,
                MountAvoidanceDisabled = false
            };
        }

        private static string Obstacle(System.Action<MountedChargeRequest> change)
        {
            var request = Lawful();
            change(request);
            return MountedChargePolicy.OpeningObstacle(request);
        }

        private static MountedChargeAvailability Evaluate(System.Action<MountedChargeRequest> change)
        {
            var request = Lawful();
            if (change != null)
            {
                change(request);
            }
            return MountedChargePolicy.Evaluate(request);
        }

        private static void Refuses(System.Action<MountedChargeRequest> change, MountedCombatRejectionCode code, string what)
        {
            var result = Evaluate(change);
            TestRunner.True(!result.IsAllowed, "Mounted Charge admitted " + what + ".");
            TestRunner.True(result.RejectionCode == code, "Mounted Charge refused " + what + " with the wrong code: " + result.RejectionCode + ".");
            TestRunner.True(!string.IsNullOrWhiteSpace(result.Reason) && result.Reason != MountedChargePolicy.AllowedReason,
                "Mounted Charge refused " + what + " without an exact reason.");
        }

        internal static void Register(TestRunner runner)
        {
            runner.Run("mounted charge admits only the exact lawful mounted pair request", () =>
            {
                var allowed = MountedChargePolicy.Evaluate(Lawful());
                TestRunner.True(allowed.IsAllowed, "A lawful mounted charge was refused: " + allowed.Reason);
                TestRunner.True(allowed.Reason == MountedChargePolicy.AllowedReason, "A lawful mounted charge reported a refusal reason.");
                TestRunner.True(!allowed.RejectionCode.HasValue, "A lawful mounted charge reported a rejection code.");
                TestRunner.True(!MountedChargePolicy.Evaluate(null).IsAllowed, "A missing request was admitted.");
            });

            runner.Run("mounted charge switched off is gated before every other check", () =>
            {
                var disabled = Evaluate(request =>
                {
                    request.FeatureEnabled = false;
                    request.RelationshipMounted = false;
                    request.InCombat = false;
                    request.TargetValid = false;
                });
                TestRunner.True(!disabled.IsAllowed, "The disabled feature was admitted.");
                TestRunner.True(disabled.RejectionCode == MountedCombatRejectionCode.FeatureDisabled,
                    "The feature gate did not precede every other refusal: " + disabled.RejectionCode + ".");
            });

            runner.Run("mounted charge requires the exact mounted pair and its controllable rider", () =>
            {
                Refuses(request => request.RelationshipMounted = false, MountedCombatRejectionCode.RelationshipInvalidated, "an unmounted rider");
                Refuses(request => request.ExactPair = false, MountedCombatRejectionCode.RelationshipInvalidated, "a foreign pair");
                Refuses(request => request.RiderDirectlyControllable = false, MountedCombatRejectionCode.WrongActorOrSelection, "an uncontrollable rider");
                Refuses(request => request.LifecycleBoundary = true, MountedCombatRejectionCode.LifecycleBoundary, "a lifecycle boundary");
                Refuses(request => request.InCombat = false, MountedCombatRejectionCode.NotInCombat, "no ready opening pair");
            });

            runner.Run("mounted real-time opener uses the ordinary target, actor, and route checks before initiative", () =>
            {
                System.Action<MountedChargeRequest> open = r =>
                {
                    r.InCombat = false;
                    r.RiderCanActInCombat = false;
                    r.OpeningReady = true;
                };
                TestRunner.True(Evaluate(open).IsAllowed, "Legal real-time opener refused.");
                TestRunner.True(Evaluate(r => { open(r); r.TurnBasedSetting = r.PairSharesTurn = true; }).IsAllowed, "Turn-based opener refused.");
                Refuses(r => { open(r); r.TurnBasedSetting = true; }, MountedCombatRejectionCode.NotInCombat, "separate turns");
                Refuses(r => { open(r); r.TurnBasedSetting = r.PairSharesTurn = r.SeveralUnitsSelected = true; }, MountedCombatRejectionCode.WrongActorOrSelection, "several units selected");
                Refuses(r => { open(r); r.TurnBasedSetting = r.PairSharesTurn = r.OpeningDelivery = r.DeliveringOwnShell = true; }, MountedCombatRejectionCode.NotInCombat, "real-time order over a mode change");
                TestRunner.True(Evaluate(r => { open(r); r.SeveralUnitsSelected = true; }).IsAllowed, "Real-time opener restricted by the selection.");
                TestRunner.True(Obstacle(r => { }) == null && Obstacle(r => { r.TurnBased = true; r.RiderCanActInCombat = false; }) == null &&
                    Obstacle(r => r.MountCommandsIdle = false) == null, "A waiting opener gave up over something its turn decides.");
                TestRunner.True(Obstacle(r => r.TargetValid = false) != null && Obstacle(r => r.TargetVisible = false) != null &&
                    Obstacle(r => r.TargetAttackable = false) != null && Obstacle(r => r.StraightRoute = false) != null &&
                    Obstacle(r => r.WeaponIsRanged = true) != null && Obstacle(r => r.MountCanMove = false) != null && Obstacle(r => r.RiderDirectlyControllable = false) != null &&
                    Obstacle(r => r.LandingBlocked = true) != null && Obstacle(r => r.Distance = r.MaximumRange + 1f) != null, "A waiting opener kept a charge that is no longer possible.");
                TestRunner.True(MountedChargePolicy.OpeningTargetObstacle(true, true) == null && MountedChargePolicy.OpeningTargetObstacle(false, true) == Obstacle(r => r.TargetValid = false) &&
                    MountedChargePolicy.OpeningTargetObstacle(true, false) == Obstacle(r => r.TargetHostile = false), "Another unit's turn judged the target differently.");
                TestRunner.Equal(MountedChargeOpeningTurn.Ready, MountedChargeOpening.DecideTurn(true, true), "Opening turn not used.");
                TestRunner.Equal(MountedChargeOpeningTurn.Ready, MountedChargeOpening.DecideTurn(true, false), "The rider's own turn not used.");
                TestRunner.Equal(MountedChargeOpeningTurn.Waiting, MountedChargeOpening.DecideTurn(false, true), "Gave up before the opening turn.");
                TestRunner.Equal(MountedChargeOpeningTurn.Lost, MountedChargeOpening.DecideTurn(false, false), "Waited for a turn native gave to another unit.");
                Refuses(r => { open(r); r.TurnBased = true; }, MountedCombatRejectionCode.NotInCombat, "inconsistent turn");
                Refuses(r => { open(r); r.LifecycleBoundary = true; }, MountedCombatRejectionCode.LifecycleBoundary, "loading");
                Refuses(r => { open(r); r.TargetVisible = false; }, MountedCombatRejectionCode.TargetNotVisible, "invisible enemy");
                Refuses(r => { open(r); r.TargetHostile = false; }, MountedCombatRejectionCode.TargetNotHostile, "neutral");
                Refuses(r => { open(r); r.StraightRoute = false; }, MountedCombatRejectionCode.NoPath, "blocked opener");
                Refuses(r => { open(r); r.LandingBlocked = true; }, MountedCombatRejectionCode.NoPath, "occupied landing");
                Refuses(r => { open(r); r.Distance = 4f; }, MountedCombatRejectionCode.OutsideSupportedRange, "short opener");
                Refuses(r => { open(r); r.Distance = 31f; }, MountedCombatRejectionCode.OutsideSupportedRange, "long opener");
                Refuses(r => { open(r); r.TargetAlreadyInReach = true; }, MountedCombatRejectionCode.OutsideSupportedRange, "in reach");
                Refuses(r => { open(r); r.WeaponIsRanged = true; }, MountedCombatRejectionCode.MountedRangedUnsupported, "bow opener");
                Refuses(r => { open(r); r.MountCanMove = false; }, MountedCombatRejectionCode.WrongActionState, "disabled mount");
                Refuses(r => { open(r); r.MountHasMoved = true; }, MountedCombatRejectionCode.WrongActionState, "spent mount movement");
                Refuses(r => { open(r); r.MountStandardSpent = true; }, MountedCombatRejectionCode.WrongActionState, "spent mount");
                Refuses(r => { open(r); r.RiderMoveCooldown = 3f; }, MountedCombatRejectionCode.WrongActionState, "spent rider movement");
                Refuses(r => { open(r); r.RiderStandardCooldown = 6f; }, MountedCombatRejectionCode.WrongActionState, "spent rider");
                TestRunner.True(Evaluate(r => { open(r); r.DeliveringOwnShell = true; r.RiderStandardCooldown = 6f;
                    r.RiderMoveCooldown = 3f; }).IsAllowed, "The exact paid shell was charged twice.");
                foreach (var joined in new[] { false, true })
                {
                    System.Action<MountedChargeRequest> deliver = r =>
                    {
                        open(r);
                        r.OpeningDelivery = r.DeliveringOwnShell = true;
                        r.InCombat = r.RiderCanActInCombat = joined;
                        r.RiderStandardCooldown = 6f;
                    };
                    TestRunner.True(Evaluate(deliver).IsAllowed, "Lost own paid delivery across entry.");
                    Refuses(r => { deliver(r); r.MountHasMoved = true; }, MountedCombatRejectionCode.WrongActionState, "mount spent across entry");
                    Refuses(r => { deliver(r); r.OpeningReady = false; }, MountedCombatRejectionCode.NotInCombat, "unrelated world");
                    Refuses(r => { deliver(r); r.InCombat = true; r.RiderCanActInCombat = false; },
                        MountedCombatRejectionCode.WrongActionState, "a rider who cannot act for another reason");
                    TestRunner.True(Evaluate(r => { deliver(r); r.InCombat = true; r.RiderCanActInCombat = false; r.OpeningInitiativePending = true; }).IsAllowed,
                        "A real-time opener waited for initiative, which the ordinary Charge does not.");
                    var paused = Evaluate(r => { deliver(r); r.OpeningPaused = true; });
                    TestRunner.True(!paused.IsAllowed && paused.WaitForResume, "A pause consumed the opening.");
                    var invalid = Evaluate(r => { deliver(r); r.OpeningPaused = true; r.StraightRoute = false; });
                    TestRunner.True(!invalid.IsAllowed && !invalid.WaitForResume, "Invalidated path kept a paid opening.");
                }
                System.Action<MountedChargeRequest> beforeInitiative = r =>
                {
                    r.InCombat = r.OpeningInitiativePending = r.OpeningReady = true;
                    r.RiderCanActInCombat = false;
                };
                Refuses(r => { beforeInitiative(r); r.DeliveringOwnShell = true; }, MountedCombatRejectionCode.WrongActionState, "a charge ordered inside combat before initiative");
                Refuses(r => { beforeInitiative(r); r.OpeningDelivery = true; }, MountedCombatRejectionCode.NotInCombat, "an opener delivered by anything but its paid ability");
                Refuses(r => { open(r); r.DeliveringOwnShell = true; r.TargetValid = false; },
                    MountedCombatRejectionCode.TargetInvalid, "lost target after payment");
            });

            runner.Run("a surprise-round turn admits Mounted Charge with the stock distance and the ordinary refusals", () =>
            {
                TestRunner.True(Evaluate(r => { r.TurnBased = true; r.Surprising = true; }).IsAllowed, "Stock Charge is made on this turn.");
                TestRunner.True(Evaluate(r => { r.TurnBased = true; r.Surprising = true; r.Distance = r.MaximumRange - 0.1f; }).IsAllowed,
                    "Stock caps a surprise charge at its ordinary distance.");
                Refuses(r => { r.TurnBased = true; r.Surprising = true; r.RiderStandardCooldown = 6f; }, MountedCombatRejectionCode.WrongActionState, "spent Standard");
                Refuses(r => { r.TurnBased = true; r.Surprising = true; r.RiderCanActInCombat = false; }, MountedCombatRejectionCode.WrongActionState, "surprised rider");
            });

            runner.Run("real-time Charge may cross party entry once for the original player and shell only", () =>
            {
                var player = new object();
                var shell = new object();
                TestRunner.True(!MountedChargeOpening.CanContinue(false, false, false), "Queued shell survived unrelated combat entry.");
                TestRunner.True(MountedChargeOpening.CanContinue(false, false, true), "Lost the active execution after shell termination.");
                TestRunner.True(MountedChargeOpening.CanContinue(false, true, false), "Lost the starting shell.");
                TestRunner.True(MountedChargeOpening.CanContinue(true, false, false), "Lost the delivered child.");
                var opening = new MountedChargeOpening(player, shell);
                TestRunner.True(!opening.TryJoin(new object(), shell), "Reused an opener after load.");
                TestRunner.True(!opening.TryJoin(player, new object()), "Transferred the permission to a replacement cast.");
                for (var frame = 0; frame < 4; frame++)
                    TestRunner.True(opening.Pending(player, shell), "Pre-aggro update treated an opener as combat end.");
                TestRunner.True(opening.TryJoin(player, shell) && opening.Joined, "Lost the opener on entry.");
                TestRunner.True(opening.Matches(player, shell), "Late delivery lost its own context.");
                TestRunner.True(!opening.Pending(player, shell), "Combat end retained a joined opener.");
                TestRunner.True(!opening.TryJoin(player, shell), "Reused an opener on another boundary.");
                TestRunner.True(!new MountedChargeOpening(player, null).TryJoin(player, null), "Missing shell counted as exact.");
            });

            runner.Run("mounted charge requires a living visible hostile attackable target", () =>
            {
                Refuses(request => request.TargetValid = false, MountedCombatRejectionCode.TargetInvalid, "a dead target");
                Refuses(request => request.TargetVisible = false, MountedCombatRejectionCode.TargetNotVisible, "an unseen target");
                Refuses(request => request.TargetHostile = false, MountedCombatRejectionCode.TargetNotHostile, "a friendly target");
                Refuses(request => request.TargetAttackable = false, MountedCombatRejectionCode.TargetNotAttackable, "an unattackable target");
            });

            runner.Run("mounted charge requires a melee weapon and an idle pair", () =>
            {
                Refuses(request => request.WeaponPresent = false, MountedCombatRejectionCode.NoEligibleWeapon, "an empty hand");
                Refuses(request => request.WeaponIsRanged = true, MountedCombatRejectionCode.MountedRangedUnsupported, "a ranged weapon");
                Refuses(request => request.AlreadyActiveCommand = true, MountedCombatRejectionCode.AlreadyActiveCommand, "an active pair command");
                Refuses(request => request.MountCommandsIdle = false, MountedCombatRejectionCode.AlreadyActiveCommand, "a busy mount");
            });

            runner.Run("mounted charge requires the rider standard action in both modes", () =>
            {
                Refuses(request => request.RiderCanActInCombat = false, MountedCombatRejectionCode.WrongActionState, "a rider who cannot act");
                Refuses(request => request.RiderStandardCooldown = 3f, MountedCombatRejectionCode.WrongActionState, "a spent standard action");
                Refuses(request =>
                {
                    request.TurnBased = true;
                    request.RiderStandardCooldown = 3f;
                }, MountedCombatRejectionCode.WrongActionState, "a spent turn-based standard action");
            });

            runner.Run("turn-based mounted charge belongs to the rider's own open turn and a whole action", () =>
            {
                System.Action<MountedChargeRequest> tb = request => request.TurnBased = true;
                var lawful = Evaluate(tb);
                TestRunner.True(lawful.IsAllowed, "The lawful turn-based charge was refused: " + lawful.Reason);
                TestRunner.True(Evaluate(r => { tb(r); r.TurnActing = false; }).IsAllowed,
                    "Preparing is eligible for the existing rider turn check.");
                Refuses(request => { tb(request); request.RiderTurn = false; }, MountedCombatRejectionCode.WrongTurn, "another actor's turn");
                Refuses(request => { tb(request); request.TurnActingOrPreparing = false; }, MountedCombatRejectionCode.WrongTurn, "an ending turn");
                Refuses(request => { tb(request); request.RiderMoveCooldown = 1f; }, MountedCombatRejectionCode.WrongActionState, "a rider whose Move is spent");
                Refuses(request => { tb(request); request.TurnTimeMoved = 0.5f; }, MountedCombatRejectionCode.WrongActionState, "a turn that already moved");
                Refuses(request => { tb(request); request.MountAddressable = false; }, MountedCombatRejectionCode.WrongActionState, "a mount the paired turn cannot address");
                Refuses(request => { tb(request); request.MountHasMoved = true; }, MountedCombatRejectionCode.WrongActionState, "a mount that already moved");
                Refuses(request => { tb(request); request.MountStandardSpent = true; }, MountedCombatRejectionCode.WrongActionState, "a mount whose action is spent");
                TestRunner.True(Evaluate(request => { request.MountHasMoved = true; request.MountStandardSpent = true; }).IsAllowed,
                    "A real-time mount's cooldowns refused its travel: only the turn-based budget is the mount's to spend.");
                // Delivery from inside the rider's own shell: its full round is not re-demanded, and nothing else is exempted.
                var delivery = Evaluate(request => { tb(request); request.DeliveringOwnShell = true; request.RiderStandardCooldown = 6f; request.RiderMoveCooldown = 3f; });
                TestRunner.True(delivery.IsAllowed, "The turn-based shell was refused the actions it paid: " + delivery.Reason);
                Refuses(request => { tb(request); request.DeliveringOwnShell = true; request.RiderStandardCooldown = 6f; request.RiderMoveCooldown = 3f; request.MountHasMoved = true; },
                    MountedCombatRejectionCode.WrongActionState, "delivery after the mount moved");
                Refuses(request => { tb(request); request.DeliveringOwnShell = true; request.RiderStandardCooldown = 6f; request.RiderMoveCooldown = 3f; request.RiderTurn = false; },
                    MountedCombatRejectionCode.WrongTurn, "delivery off the rider's turn");
            });

            runner.Run("mounted charge needs a mount that can move and a target out of the rider's reach", () =>
            {
                Refuses(request => request.MountCanMove = false, MountedCombatRejectionCode.WrongActionState, "a mount that cannot move");
                Refuses(request => request.TargetAlreadyInReach = true, MountedCombatRejectionCode.OutsideSupportedRange, "a target already in reach");
            });
            runner.Run("mounted charge delivery does not re-demand the action its own shell has spent", () =>
            {
                // The native full-round shell spends the rider action before it asks this mod to deliver.
                var realTime = Evaluate(request =>
                {
                    request.DeliveringOwnShell = true;
                    request.RiderStandardCooldown = 6f;
                });
                TestRunner.True(realTime.IsAllowed, "The delivery of the charge shell was refused the action it had spent: " + realTime.Reason);
                // The exemption is exactly the two resources that shell pays for, and nothing else.
                Refuses(request =>
                {
                    request.DeliveringOwnShell = true;
                    request.RiderCanActInCombat = false;
                }, MountedCombatRejectionCode.WrongActionState, "a delivering shell whose rider cannot act");
                Refuses(request =>
                {
                    request.DeliveringOwnShell = true;
                    request.AlreadyActiveCommand = true;
                }, MountedCombatRejectionCode.AlreadyActiveCommand, "a delivering shell over an active pair command");
                Refuses(request =>
                {
                    request.DeliveringOwnShell = true;
                    request.FeatureEnabled = false;
                }, MountedCombatRejectionCode.FeatureDisabled, "a delivering shell while the feature is off");
                // Without the proof of an executing shell the strict requirement still stands.
                Refuses(request => request.RiderStandardCooldown = 6f, MountedCombatRejectionCode.WrongActionState,
                    "a spent standard action outside its own shell");
            });

            runner.Run("a tired, entangled or slowed pair cannot order a charge, and a paid one is not refused for it", () =>
            {
                var states = new System.Action<MountedChargeRequest>[]
                {
                    r => r.RiderFatigued = true, r => r.MountFatigued = true, r => r.RiderEntangled = true, r => r.MountEntangled = true, r => r.DifficultGround = true
                };
                var reasons = new System.Collections.Generic.HashSet<string>();
                foreach (var state in states)
                {
                    Refuses(state, MountedCombatRejectionCode.WrongActionState, "a state that refuses the ordinary Charge");
                    TestRunner.True(reasons.Add(Evaluate(state).Reason), "Two states gave the player the same reason.");
                    TestRunner.True(Evaluate(r => { state(r); r.DeliveringOwnShell = true; r.RiderStandardCooldown = 6f; }).IsAllowed, "A paid charge was refused for a state that is asked when it is ordered.");
                    TestRunner.True(Obstacle(state) == null, "A paid opener lost its turn for a state that is asked when it is ordered.");
                }
            });

            runner.Run("mounted charge reads the stock charge geometry from the mount", () =>
            {
                Refuses(request => request.Distance = 3f, MountedCombatRejectionCode.OutsideSupportedRange, "a target inside the minimum charge distance");
                Refuses(request => request.Distance = 40f, MountedCombatRejectionCode.OutsideSupportedRange, "a target beyond the maximum charge distance");
                Refuses(request => request.StraightRoute = false, MountedCombatRejectionCode.NoPath, "an obstructed charge line");
                Refuses(request => request.LandingBlocked = true, MountedCombatRejectionCode.NoPath, "a blocked landing point");
                var exemption = Evaluate(request =>
                {
                    request.LandingBlocked = true;
                    request.MountAvoidanceDisabled = true;
                });
                TestRunner.True(exemption.IsAllowed, "The stock avoidance-disabled clearance exemption was refused: " + exemption.Reason);
                var boundaries = Evaluate(request => request.Distance = request.MinimumRange);
                TestRunner.True(boundaries.IsAllowed, "A target exactly at the minimum charge distance was refused.");
                var far = Evaluate(request => request.Distance = request.MaximumRange);
                TestRunner.True(far.IsAllowed, "A target exactly at the maximum charge distance was refused.");
            });

            runner.Run("mounted charge maximum refusal identifies range before a blocked route", () =>
            {
                var request = Lawful();
                request.MaximumRange = 15.24f;
                request.Distance = 18f;
                request.StraightRoute = false;
                var result = MountedChargePolicy.Evaluate(request);
                TestRunner.True(!result.IsAllowed && result.RejectionCode == MountedCombatRejectionCode.OutsideSupportedRange &&
                    result.Reason.StartsWith("The charge target is farther than the maximum charge distance of "),
                    "The out-of-range target was admitted or misidentified as another refusal.");
                TestRunner.True(request.RiderStandardCooldown == 0f && request.Distance == 18f && !request.StraightRoute,
                    "Range prediction changed the native observations.");
                request.Distance = request.MaximumRange;
                TestRunner.True(MountedChargePolicy.Evaluate(request).RejectionCode == MountedCombatRejectionCode.NoPath,
                    "An in-range obstructed route escaped the independent navigation gate.");
                request.RiderStandardCooldown = 6f;
                request.Distance = 18f;
                TestRunner.True(MountedChargePolicy.Evaluate(request).RejectionCode == MountedCombatRejectionCode.WrongActionState,
                    "An exhausted action was disguised as a range refusal.");
            });
        }
    }
}
