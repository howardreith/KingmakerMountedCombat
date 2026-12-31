using System.Linq;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Tests
{
    internal static class MountedPlayerActionTests
    {
        public static void Register(TestRunner runner)
        {
            runner.Run("player action is hidden without a loaded game", HiddenWithoutLoadedGame);
            runner.Run("player action reports exact selection requirement", ReportsSelectionRequirement);
            runner.Run("player action accepts a complete eligible pair", AcceptsEligiblePair);
            runner.Run("player action reports every material pair rejection", ReportsMaterialPairRejections);
            runner.Run("a recognized companion that is too small is refused for its size alone", RecognizedCompanionRefusedForSizeAlone);
            runner.Run("an unrecognized companion still gets the ownership refusal", UnrecognizedCompanionKeepsOwnershipRefusal);
            runner.Run("a recognized companion's size refusal never hides an unrelated refusal", SizeRefusalKeepsUnrelatedRefusals);
            runner.Run("player action admits an eligible combat Mount", AdmitsEligibleCombatMount);
            runner.Run("player action refuses combat Mount when paired adoption is ambiguous", RefusesCombatMountWithoutAdoption);
            runner.Run("player action refuses a second transition while one is in flight", RefusesSecondTransitionInFlight);
            runner.Run("player action reports exact combat Mount gates", ReportsCombatMountGates);
            runner.Run("player action refuses a turn-based approach after a spent Standard action", RefusesSpentStandardApproach);
            runner.Run("player action charges combat Dismount only on rider turn with Move", GatesCombatDismount);
            runner.Run("native Move commitment admits both combat Mount and Dismount delivery", AdmitsCommittedNativeMoveShell);
            runner.Run("admitted native Move shell preserves non-resource combat gates", CommittedNativeMoveShellPreservesOtherGates);
            runner.Run("combat mount adjacency includes both native corpulence radii", UsesNativeAdjacencyEnvelope);
            runner.Run("native Mount approach stops inside its execution envelope", MountApproachMatchesExecution);
            runner.Run("a Mount order whose bodies shrink on the way still arrives where it may mount", MountApproachFollowsShrinkingBodies);
            runner.Run("player action becomes dismount while mounted", BecomesDismountWhileMounted);
            runner.Run("player action permits fault cleanup when feature disabled", PermitsFaultCleanupWhenFeatureDisabled);
            runner.Run("player action rejects double activation during transition", RejectsDoubleActivationDuringTransition);
            runner.Run("player action feedback follows an external mount transition", FeedbackFollowsExternalMountTransition);
            runner.Run("player action feedback retains an operation result while availability is stable", FeedbackRetainsStableOperationResult);
            runner.Run("default feedback hides routine engineering status but preserves refusals and failures", FeedbackPresentationPreservesFailures);
        }

        private static void FeedbackPresentationPreservesFailures()
        {
            foreach (var routine in new[] { "Mounted pair command accepted: RiderMelee.",
                "Mounted ground movement active: Horse owns movement.", "PASS: state=Mounted",
                "Mounted relationship is active.", "Mounted ground movement completed." })
                TestRunner.True(MountedFeedbackPresentationPolicy.IsRoutine(routine), "Routine status leaked: " + routine);
            foreach (var refusal in new[] { "FAIL: state=Unmounted, errors=movement cleanup failed",
                "Mounted pair command failed closed: InvalidOperationException.",
                "Mounted pair scheduler rejected native admission: actor busy.",
                "Mounted Swordsman has no Standard action left this turn. Select Horse to attack with it.", "An unfamiliar error from the game." })
                TestRunner.True(!MountedFeedbackPresentationPolicy.IsRoutine(refusal), "Failure hidden: " + refusal);
        }

        private static void MountApproachMatchesExecution()
        {
            float radius;
            TestRunner.True(CombatMountDismountPolicy.TryGetMountApproachRadius(1000000f, 0.5f, 1.1f, out radius), "Mount approach unavailable.");
            TestRunner.True(radius < 3.1f && radius > 3f &&
                CombatMountDismountPolicy.IsAdjacent(radius, 0.5f, 1.1f), "Native approach stops beyond execution reach.");
            TestRunner.True(CombatMountDismountPolicy.TryGetMountApproachRadius(2f, 0.5f, 1.1f, out radius) && radius == 2f,
                "Mount approach enlarged a tighter native radius.");
            TestRunner.True(CombatMountDismountPolicy.TryGetMountApproachRadius(float.PositiveInfinity, 0.5f, 1.1f, out radius) &&
                radius > 3f && radius < 3.1f && CombatMountDismountPolicy.IsAdjacent(radius, 0.5f, 1.1f),
                "Native AbilityRange.Unlimited must approach inside legal Mount adjacency.");
            TestRunner.True(!CombatMountDismountPolicy.TryGetMountApproachRadius(float.NegativeInfinity, 0.5f, 1.1f, out radius),
                "Negative infinite native radius admitted.");
            TestRunner.True(!CombatMountDismountPolicy.TryGetMountApproachRadius(float.NaN, 0.5f, 1.1f, out radius), "Invalid native radius admitted.");
            TestRunner.True(!CombatMountDismountPolicy.TryGetMountApproachRadius(5f, -1f, 1.1f, out radius), "Missing body radius admitted.");
        }

        // The walk of OLD LAPTOP run 52548734331: a rider of 0.7576 falls to 0.5 beside a Horse of 1.3636, about 0.103 m a frame.
        private static void MountApproachFollowsShrinkingBodies()
        {
            TestRunner.True(!CombatMountDismountPolicy.IsAdjacent(MountWalk(.7576f, .5f, 1.3636f, 1.3636f, 24, false), .5f, 1.3636f),
                "The recorded refusal is not reproduced: this test would prove nothing.");
            var bodies = new[] { .5f, .7576f, .9f, 1.1478f, 1.3636f, 2.066f };
            foreach (var rider in bodies) foreach (var riderAfter in bodies) foreach (var mount in bodies) foreach (var mountAfter in bodies)
                for (var change = 0; change <= 100; change += 4)
                {
                    var stop = MountWalk(rider, riderAfter, mount, mountAfter, change, true);
                    // A body that grows leaves the distance alone, so a later end of that growth is safe as well.
                    TestRunner.True(CombatMountDismountPolicy.IsAdjacent(stop, riderAfter, mountAfter), "Stopped " + stop + " m away after " + rider + "/" + mount + " became " + riderAfter + "/" + mountAfter + ".");
                    if (riderAfter >= rider && mountAfter >= mount)
                        TestRunner.True(stop == MountWalk(rider, rider, mount, mount, change, false), "An order that needed no change was given another distance.");
                }
            float radius;
            TestRunner.True(!CombatMountDismountPolicy.TryShortenMountApproach(2f, .5f, 1.1f, out radius), "A tighter distance was lengthened.");
            TestRunner.True(!CombatMountDismountPolicy.TryShortenMountApproach(3.05f, .5f, 1.1f, out radius), "The same distance was given again.");
            TestRunner.True(!CombatMountDismountPolicy.TryShortenMountApproach(3.05f, float.NaN, 1.1f, out radius), "An unmeasured body changed the distance.");
        }

        private static float MountWalk(float rider, float riderAfter, float mount, float mountAfter, int change, bool follows)
        {
            float kept, shorter;
            CombatMountDismountPolicy.TryGetMountApproachRadius(float.PositiveInfinity, rider, mount, out kept);
            var away = 10f;
            for (var frame = 0; ; frame++)
            {
                if (frame == change && follows && CombatMountDismountPolicy.TryShortenMountApproach(kept, riderAfter, mountAfter, out shorter)) kept = shorter;
                if (away <= kept && frame >= change) return away;
                if (away > kept) away -= .103f;
            }
        }

        private static void HiddenWithoutLoadedGame()
        {
            var context = EligibleContext();
            context.GameAvailable = false;
            var result = MountedPlayerActionEvaluator.Evaluate(context);
            TestRunner.Equal(false, result.IsVisible, "Action was visible without a loaded game.");
            TestRunner.Equal(MountedPlayerActionKind.None, result.Action, "Hidden action retained an executable kind.");
        }

        private static void ReportsSelectionRequirement()
        {
            var context = EligibleContext();
            context.ExactlyOneRiderSelected = false;
            var result = MountedPlayerActionEvaluator.Evaluate(context);
            TestRunner.Equal(true, result.IsVisible, "Action should remain visible for eligibility feedback.");
            TestRunner.Equal(false, result.IsEnabled, "Action accepted ambiguous selection.");
            TestRunner.True(result.Feedback.Contains("Select exactly one"), "Selection rejection was not exact.");
        }

        private static void AcceptsEligiblePair()
        {
            var result = MountedPlayerActionEvaluator.Evaluate(EligibleContext());
            TestRunner.Equal(true, result.IsVisible, "Eligible action was hidden.");
            TestRunner.Equal(true, result.IsEnabled, "Eligible action was disabled.");
            TestRunner.Equal(MountedPlayerActionKind.Mount, result.Action, "Eligible action was not Mount.");
            TestRunner.Equal(0, result.UnavailableReasons.Count, "Eligible action retained rejection reasons.");
        }

        private static void ReportsMaterialPairRejections()
        {
            var context = EligibleContext();
            context.RiderIsExactlyMedium = false;
            context.RiderBodyProfileSupported = false;
            context.ExactActiveOwnedSupportedMount = false;
            context.RiderIsAliveAndConscious = false;
            context.MountIsAliveAndConscious = false;
            context.RiderIsDirectlyControllableAndInGame = false;
            context.MountIsDirectlyControllableAndInGame = false;
            context.ConflictingMountedRelationship = true;
            context.UnsupportedPolymorphOrSizeState = true;
            context.LoadingTransitionOrCutscene = true;
            context.InCombat = true;
            context.CombatTurnEligible = false;
            context.RiderHasMoveAction = false;
            context.PairAdjacent = false;
            context.SafeGameMode = false;
            context.ViewsAndStockAgentsAvailable = false;
            context.StockAgentsReady = false;
            context.AgentOverridesAvailable = false;

            var result = MountedPlayerActionEvaluator.Evaluate(context);
            var feedback = string.Join(" ", result.UnavailableReasons.ToArray());
            TestRunner.Equal(false, result.IsEnabled, "Invalid pair was accepted.");
            TestRunner.True(feedback.Contains("Medium"), "Current-size reason missing.");
            TestRunner.True(feedback.Contains("body rig"), "Body-profile reason missing.");
            TestRunner.True(feedback.Contains("active supported mount"), "Owned-supported-mount reason missing.");
            TestRunner.True(feedback.Contains("alive and conscious"), "Life-state reason missing.");
            TestRunner.True(feedback.Contains("directly controllable"), "Control/area reason missing.");
            TestRunner.True(feedback.Contains("conflicting"), "Relationship-conflict reason missing.");
            TestRunner.True(feedback.Contains("Polymorphed"), "Polymorph reason missing.");
            TestRunner.True(feedback.Contains("loading"), "Lifecycle-boundary reason missing.");
            // Distance is DEFERRED to the native approach, so it is not a blocking reason.
            // Every other combat gate still blocks admission outright.
            TestRunner.True(feedback.Contains("current turn") && feedback.Contains("no Move action"),
                "Combat Mount gate reasons missing.");
            TestRunner.True(!feedback.Contains("approach"),
                "Distance was reported as a blocking reason instead of a deferred one.");
            TestRunner.True(string.Join(" ", result.TransitionDeferredReasons.ToArray()).Contains("approach"),
                "Distance was not deferred to the native approach.");
            TestRunner.True(feedback.Contains("ordinary exploration"), "Game-mode reason missing.");
            TestRunner.True(feedback.Contains("views and stock movement agents"), "View/agent reason missing.");
            TestRunner.True(feedback.Contains("enabled before mounting"), "Stock-agent readiness reason missing.");
            TestRunner.True(feedback.Contains("incompatible movement-agent override"), "Override-conflict reason missing.");
        }

        private static void BecomesDismountWhileMounted()
        {
            var context = EligibleContext();
            context.RelationshipState = RelationshipState.Mounted;
            context.ExactlyOneRiderSelected = false;
            context.LoadingTransitionOrCutscene = true;
            var result = MountedPlayerActionEvaluator.Evaluate(context);
            TestRunner.Equal(true, result.IsEnabled, "Mounted cleanup was blocked by stale eligibility.");
            TestRunner.Equal(MountedPlayerActionKind.Dismount, result.Action, "Mounted action did not become Dismount.");
            TestRunner.Equal("Dismount", result.Label, "Mounted action label is unclear.");
        }

        private static void AdmitsEligibleCombatMount()
        {
            var context = EligibleContext();
            context.InCombat = true;
            context.CombatTurnEligible = true;
            context.RiderHasMoveAction = true;
            context.PairAdjacent = true;
            var result = MountedPlayerActionEvaluator.Evaluate(context);
            TestRunner.True(result.IsEnabled && result.Action == MountedPlayerActionKind.Mount,
                "An eligible combat Mount was refused: " + result.Feedback);
            TestRunner.Equal(0, result.UnavailableReasons.Count,
                "An eligible combat Mount retained rejection reasons: " + result.Feedback);
        }

        private static void RefusesCombatMountWithoutAdoption()
        {
            var context = EligibleContext();
            context.InCombat = true;
            context.CombatTurnEligible = true;
            context.RiderHasMoveAction = true;
            context.PairAdjacent = true;
            context.PairedAdoptionAvailable = false;
            context.PairedAdoptionUnavailableReason =
                "The companion's own turn in this round cannot be resolved; mount on a later round.";
            var result = MountedPlayerActionEvaluator.Evaluate(context);
            TestRunner.True(!result.IsEnabled && result.Feedback.Contains("own turn in this round"),
                "Combat Mount was advertised while the paired disposition was ambiguous.");

            var exploration = EligibleContext();
            exploration.PairedAdoptionAvailable = false;
            exploration.PairedAdoptionUnavailableReason = "should not be consulted outside combat";
            TestRunner.True(MountedPlayerActionEvaluator.Evaluate(exploration).IsEnabled,
                "The out-of-combat transition was gated on a combat-only adoption predicate.");
        }

        private static void RefusesSecondTransitionInFlight()
        {
            var mountContext = EligibleContext();
            mountContext.InCombat = true;
            mountContext.CombatTurnEligible = true;
            mountContext.RiderHasMoveAction = true;
            mountContext.PairAdjacent = true;
            mountContext.RelationshipTransitionInFlight = true;
            var mount = MountedPlayerActionEvaluator.Evaluate(mountContext);
            TestRunner.True(!mount.IsEnabled && mount.Feedback.Contains("already in flight"),
                "A second combat Mount shell was offered while one transition was in flight.");

            var dismountContext = EligibleContext();
            dismountContext.RelationshipState = RelationshipState.Mounted;
            dismountContext.InCombat = true;
            dismountContext.CombatTurnEligible = true;
            dismountContext.RiderHasMoveAction = true;
            dismountContext.RelationshipTransitionInFlight = true;
            var dismount = MountedPlayerActionEvaluator.Evaluate(dismountContext);
            TestRunner.True(!dismount.IsEnabled && dismount.Feedback.Contains("already in flight"),
                "A second Dismount shell was offered while one transition was in flight.");
        }

        private static void ReportsCombatMountGates()
        {
            var context = EligibleContext();
            context.InCombat = true;
            context.CombatTurnEligible = false;
            context.RiderHasMoveAction = false;
            context.PairAdjacent = false;
            var result = MountedPlayerActionEvaluator.Evaluate(context);
            TestRunner.True(!result.IsEnabled, "Ineligible combat Mount was admitted.");
            TestRunner.True(result.Feedback.Contains("current turn"), "Combat turn reason missing.");
            TestRunner.True(result.Feedback.Contains("no Move action"), "Combat Move-action reason missing.");
            // Distance is deferred, so it is reported as such rather than as a gate. It
            // still keeps the TRANSITION closed.
            TestRunner.True(!result.TransitionReady, "A non-adjacent pair was reported transition-ready.");
            TestRunner.True(string.Join(" ", result.TransitionDeferredReasons.ToArray()).Contains("approach"),
                "Combat adjacency was neither blocked nor deferred.");
        }

        // Native turn-based action economy: once the Standard is used, any movement charges the one
        // remaining Move (HasMoveAction is !UsedOneMoveAction), so an approach-bearing Mount can never
        // start; preview.152 CM03-rider-other-action observed the engine interrupting the admitted shell
        // at its first displacement through this very availability. The refusal must precede the shell.
        private static void RefusesSpentStandardApproach()
        {
            var context = EligibleContext();
            context.InCombat = true;
            context.TurnBasedCombat = true;
            context.RiderUsedStandardAction = true;
            context.PairAdjacent = false;
            var expected = MountedPlayerActionEvaluator.DescribeSpentStandardApproachRefusal(context.MountDisplayName);
            var refused = MountedPlayerActionEvaluator.Evaluate(context);
            TestRunner.True(!refused.IsEnabled && refused.UnavailableReasons.Contains(expected),
                "A non-adjacent spent-Standard Mount was not refused up front: " + refused.Feedback);
            context.PairAdjacent = true;
            TestRunner.True(!MountedPlayerActionEvaluator.Evaluate(context).UnavailableReasons.Contains(expected),
                "An adjacent spent-Standard Mount was refused.");
            context.PairAdjacent = false;
            context.TurnBasedCombat = false;
            TestRunner.True(!MountedPlayerActionEvaluator.Evaluate(context).UnavailableReasons.Contains(expected),
                "A real-time spent-Standard approach was refused.");
            context.TurnBasedCombat = true;
            context.RiderUsedStandardAction = false;
            TestRunner.True(!MountedPlayerActionEvaluator.Evaluate(context).UnavailableReasons.Contains(expected),
                "An approach with the Standard unspent was refused.");
            context.RiderUsedStandardAction = true;
            context.NativeMoveActionShellAdmitted = true;
            TestRunner.True(!MountedPlayerActionEvaluator.Evaluate(context).UnavailableReasons.Contains(expected),
                "The admitted shell's own re-evaluation was refused.");
        }

        private static void GatesCombatDismount()
        {
            var context = EligibleContext();
            context.RelationshipState = RelationshipState.Mounted;
            context.InCombat = true;
            context.CombatTurnEligible = false;
            context.RiderHasMoveAction = false;
            var result = MountedPlayerActionEvaluator.Evaluate(context);
            TestRunner.True(!result.IsEnabled, "Combat Dismount bypassed rider turn/action gates.");
            TestRunner.True(result.Feedback.Contains("rider-led current turn"),
                "Combat Dismount turn feedback missing.");
            TestRunner.True(result.Feedback.Contains("no Move action"),
                "Combat Dismount Move feedback missing.");
        }

        private static void AdmitsCommittedNativeMoveShell()
        {
            var mountContext = EligibleContext();
            mountContext.InCombat = true;
            mountContext.RiderHasMoveAction = false;
            mountContext.NativeMoveActionShellAdmitted = true;
            var mount = MountedPlayerActionEvaluator.Evaluate(mountContext);
            TestRunner.True(mount.IsEnabled,
                "An exact native Mount shell was rejected after Kingmaker committed its Move resource: " +
                mount.Feedback);

            var uncommitted = EligibleContext();
            uncommitted.InCombat = true;
            uncommitted.RiderHasMoveAction = false;
            var refused = MountedPlayerActionEvaluator.Evaluate(uncommitted);
            TestRunner.True(!refused.IsEnabled && refused.Feedback.Contains("no Move action"),
                "Combat Mount was offered without a rider Move action and without a committed native shell.");

            var dismountContext = EligibleContext();
            dismountContext.RelationshipState = RelationshipState.Mounted;
            dismountContext.InCombat = true;
            dismountContext.RiderHasMoveAction = false;
            dismountContext.NativeMoveActionShellAdmitted = true;
            var dismount = MountedPlayerActionEvaluator.Evaluate(dismountContext);
            TestRunner.True(dismount.IsEnabled,
                "An exact native Dismount shell was rejected after Kingmaker admitted its Move resource.");
        }

        private static void CommittedNativeMoveShellPreservesOtherGates()
        {
            var mountContext = EligibleContext();
            mountContext.InCombat = true;
            mountContext.RiderHasMoveAction = false;
            mountContext.NativeMoveActionShellAdmitted = true;
            mountContext.PairAdjacent = false;
            mountContext.CombatTurnEligible = false;
            var mount = MountedPlayerActionEvaluator.Evaluate(mountContext);
            // The admitted shell suppresses only the stale Move-resource predicate. The
            // turn gate still blocks admission, and distance still keeps the transition
            // closed even though it no longer blocks the approach.
            TestRunner.True(!mount.IsEnabled && mount.Feedback.Contains("current turn") &&
                    !mount.Feedback.Contains("no Move action"),
                "Native Mount delivery bypassed a non-resource combat gate.");
            TestRunner.True(!mount.TransitionReady &&
                    string.Join(" ", mount.TransitionDeferredReasons.ToArray()).Contains("approach"),
                "An admitted Move shell erased the deferred distance condition.");

            var dismountContext = EligibleContext();
            dismountContext.RelationshipState = RelationshipState.Mounted;
            dismountContext.InCombat = true;
            dismountContext.RiderHasMoveAction = false;
            dismountContext.NativeMoveActionShellAdmitted = true;
            dismountContext.CombatTurnEligible = false;
            var dismount = MountedPlayerActionEvaluator.Evaluate(dismountContext);
            TestRunner.True(!dismount.IsEnabled && dismount.Feedback.Contains("rider-led current turn") &&
                    !dismount.Feedback.Contains("no Move action"),
                "Native Dismount delivery bypassed the rider-turn gate.");
        }

        private static void UsesNativeAdjacencyEnvelope()
        {
            TestRunner.True(
                CombatMountDismountPolicy.IsAdjacent(2.8f, 0.5f, 0.8f),
                "Native adjacent reach rejected touching actor radii.");
            TestRunner.True(
                !CombatMountDismountPolicy.IsAdjacent(2.81f, 0.5f, 0.8f),
                "Combat Mount adjacency leaked beyond the bounded native envelope.");
            TestRunner.True(
                !CombatMountDismountPolicy.IsAdjacent(float.NaN, 0.5f, 0.8f),
                "Nonfinite combat Mount distance was accepted.");
        }

        private static void PermitsFaultCleanupWhenFeatureDisabled()
        {
            var context = EligibleContext();
            context.RelationshipState = RelationshipState.Faulted;
            context.FeatureEnabled = false;
            var result = MountedPlayerActionEvaluator.Evaluate(context);
            TestRunner.Equal(true, result.IsEnabled, "Fault cleanup depended on feature enablement.");
            TestRunner.Equal(MountedPlayerActionKind.Dismount, result.Action, "Fault cleanup did not use the dismount path.");
        }

        private static void RejectsDoubleActivationDuringTransition()
        {
            var context = EligibleContext();
            context.RelationshipState = RelationshipState.Mounting;
            var result = MountedPlayerActionEvaluator.Evaluate(context);
            TestRunner.Equal(false, result.IsEnabled, "Action accepted a double activation during Mounting.");
            TestRunner.True(result.Feedback.Contains("already in progress"), "Transition rejection reason missing.");
        }

        private static void FeedbackFollowsExternalMountTransition()
        {
            var feedback = new MountedPlayerActionFeedbackState("stale initial feedback");
            var mount = MountedPlayerActionEvaluator.Evaluate(EligibleContext());
            TestRunner.Equal("Ready to mount.", feedback.ObserveAvailability(mount), "Eligible Mount feedback was not projected.");

            var mountedContext = EligibleContext();
            mountedContext.RelationshipState = RelationshipState.Mounted;
            var dismount = MountedPlayerActionEvaluator.Evaluate(mountedContext);
            TestRunner.Equal(
                "Mounted relationship is active.",
                feedback.ObserveAvailability(dismount),
                "Direct automation mount left stale Mount feedback beside Dismount.");
        }

        private static void FeedbackRetainsStableOperationResult()
        {
            var feedback = new MountedPlayerActionFeedbackState(string.Empty);
            var availability = MountedPlayerActionEvaluator.Evaluate(EligibleContext());
            feedback.ObserveAvailability(availability);
            feedback.SetOperationFeedback("Exact transition result.");
            TestRunner.Equal(
                "Exact transition result.",
                feedback.ObserveAvailability(availability),
                "A stable availability projection erased the operation result.");
        }

        // What the controller reports for a Medium dwarf whose own stock Bear is still Medium: no pair profile, so the
        // rig surface and exact-pair flags are false as well.
        private static MountedPlayerActionContext TooSmallCompanion()
        {
            var context = EligibleContext();
            context.MountDisplayName = "Bear";
            context.RecognizedOwnedMount = true;
            context.MountProfileRefusal = MountedSizePolicy.Refusal("Bear", 4, 4);
            context.ExactActiveOwnedSupportedMount = false;
            context.RiderBodyProfileSupported = false;
            context.MountIsStrictlyLarger = false;
            return context;
        }

        private static void RecognizedCompanionRefusedForSizeAlone()
        {
            var availability = MountedPlayerActionEvaluator.Evaluate(TooSmallCompanion());
            TestRunner.True(availability.IsVisible && !availability.IsEnabled && availability.Action == MountedPlayerActionKind.Mount,
                "A companion that is too small lost its control or was admitted.");
            TestRunner.True(availability.UnavailableReasons.Count == 1 && availability.UnavailableReasons[0] == MountedSizePolicy.Refusal("Bear", 4, 4),
                "The size refusal was joined by a misleading reason: " + availability.Feedback);
            TestRunner.True(availability.Feedback.Contains("Bear is Medium now") && availability.Feedback.Contains("Large or larger") &&
                !availability.Feedback.Contains("own an exact") && !availability.Feedback.Contains("body rig") && !availability.Feedback.Contains("Polymorphed"),
                "The refusal does not say what the companion is and what it must become: " + availability.Feedback);
            // Growth alone reverses it, in place: nothing about the earlier refusal sticks.
            var grown = TooSmallCompanion();
            grown.MountProfileRefusal = MountedSizePolicy.Refusal("Bear", 4, 5);
            grown.ExactActiveOwnedSupportedMount = true; grown.RiderBodyProfileSupported = true; grown.MountIsStrictlyLarger = true;
            TestRunner.True(grown.MountProfileRefusal == null && MountedPlayerActionEvaluator.Evaluate(grown).IsEnabled, "A grown companion stayed refused.");
        }

        private static void UnrecognizedCompanionKeepsOwnershipRefusal()
        {
            var context = TooSmallCompanion();
            context.RecognizedOwnedMount = false;
            context.MountProfileRefusal = "Wolf is not a supported mount.";
            var reasons = MountedPlayerActionEvaluator.Evaluate(context).UnavailableReasons;
            TestRunner.True(reasons.Contains("Wolf is not a supported mount.") && reasons.Any(reason => reason.Contains("own an exact active supported mount")),
                "An unsupported companion lost its identity refusal.");
        }

        private static void SizeRefusalKeepsUnrelatedRefusals()
        {
            var context = TooSmallCompanion();
            context.MountIsAliveAndConscious = false;
            context.LoadingTransitionOrCutscene = true;
            context.ConflictingMountedRelationship = true;
            var reasons = MountedPlayerActionEvaluator.Evaluate(context).UnavailableReasons;
            TestRunner.True(reasons.Count == 4 && reasons.Any(reason => reason.Contains("alive and conscious")) &&
                reasons.Any(reason => reason.Contains("loading")) && reasons.Any(reason => reason.Contains("conflicting")),
                "A size refusal hid another refusal: " + string.Join(" | ", reasons));
        }

        private static MountedPlayerActionContext EligibleContext()
        {
            return new MountedPlayerActionContext
            {
                RelationshipState = RelationshipState.Unmounted,
                GameAvailable = true,
                FeatureEnabled = true,
                ExactlyOneRiderSelected = true,
                RiderIsExactlyMedium = true,
                RiderBodyProfileSupported = true,
                ExactActiveOwnedSupportedMount = true,
                MountDisplayName = "Horse",
                MountIsStrictlyLarger = true,
                RiderIsAliveAndConscious = true,
                MountIsAliveAndConscious = true,
                RiderIsDirectlyControllableAndInGame = true,
                MountIsDirectlyControllableAndInGame = true,
                ConflictingMountedRelationship = false,
                UnsupportedPolymorphOrSizeState = false,
                LoadingTransitionOrCutscene = false,
                InCombat = false,
                CombatTurnEligible = true,
                RiderHasMoveAction = true,
                PairAdjacent = true,
                SafeGameMode = true,
                ViewsAndStockAgentsAvailable = true,
                StockAgentsReady = true,
                AgentOverridesAvailable = true
            };
        }
    }
}
