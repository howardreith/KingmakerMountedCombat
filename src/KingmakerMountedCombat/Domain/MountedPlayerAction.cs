using System;
using System.Collections.Generic;

namespace KingmakerMountedCombat.Domain
{
    public enum MountedPlayerActionKind
    {
        None,
        Mount,
        Dismount
    }

    public sealed class MountedPlayerActionContext
    {
        public RelationshipState RelationshipState { get; set; }

        public bool GameAvailable { get; set; }

        public bool FeatureEnabled { get; set; }

        public bool ExactlyOneRiderSelected { get; set; }

        // Identifies the native Medium seat. Current size is checked separately, including size spells.
        public bool RiderIsExactlyMedium { get; set; }

        public SmallRiderBodyMatch SmallRiderBodyMatch { get; set; }

        public bool RiderBodyProfileSupported { get; set; }

        public bool ExactActiveOwnedSupportedMount { get; set; }

        public string MountDisplayName { get; set; }

        public string MountProfileRefusal { get; set; }

        // The selected rider's own active companion is one of the supported mount species, whether or not this pair can
        // ride now. With it, the pair's own refusal (too small, a polymorph, no measured seat) is the whole explanation:
        // the player is not also told that the companion is not theirs or that the rider's body is unsupported.
        public bool RecognizedOwnedMount { get; set; }

        public bool MountIsStrictlyLarger { get; set; }

        public bool RiderIsAliveAndConscious { get; set; }

        public bool MountIsAliveAndConscious { get; set; }

        public bool RiderIsDirectlyControllableAndInGame { get; set; }

        public bool MountIsDirectlyControllableAndInGame { get; set; }

        public bool ConflictingMountedRelationship { get; set; }

        public bool UnsupportedPolymorphOrSizeState { get; set; }

        public bool LoadingTransitionOrCutscene { get; set; }

        public bool InCombat { get; set; }

        public bool CombatTurnEligible { get; set; }

        // The exact reason the turn is not eligible, so an unprepared rider turn is
        // refused with its own message instead of the generic wrong-turn one.
        public string CombatTurnIneligibilityReason { get; set; }

        public bool RiderHasMoveAction { get; set; }

        // Native turn-based action economy: a unit that has used its Standard action has used its
        // one Move as soon as any movement is charged (UnitEntityData.HasMoveAction is
        // !UsedOneMoveAction once UsedStandardAction), so an approach-bearing Move-typed Mount can
        // never start after a Standard action; only an already adjacent rider may mount then.
        public bool TurnBasedCombat { get; set; }

        public bool RiderUsedStandardAction { get; set; }

        public bool NativeMoveActionShellAdmitted { get; set; }

        // A KMC-owned voluntary relationship transition is already in flight. A
        // second native control must not be offered, so repeated input cannot
        // create a second committed Move shell.
        public bool RelationshipTransitionInFlight { get; set; }

        // In combat the paired lifecycle must be able to take over the running
        // encounter unambiguously. When it cannot, the transition is refused
        // before any native commitment rather than guessed at.
        public bool PairedAdoptionAvailable { get; set; } = true;

        public string PairedAdoptionUnavailableReason { get; set; }

        // Combat Mount is supported only on the accepted architecture: paired
        // activation live and both retired turn authorities off. One typed policy
        // decides it for prediction and for execution-time admission alike.
        public bool CombatMountAuthorityQualified { get; set; } = true;

        public string CombatMountAuthorityReason { get; set; }

        public bool PairAdjacent { get; set; }

        public bool SafeGameMode { get; set; }

        public bool ViewsAndStockAgentsAvailable { get; set; }

        public bool StockAgentsReady { get; set; }

        public bool AgentOverridesAvailable { get; set; }
    }

    public sealed class MountedPlayerActionAvailability
    {
        public MountedPlayerActionAvailability(
            bool visible,
            bool enabled,
            MountedPlayerActionKind action,
            string label,
            IReadOnlyList<string> unavailableReasons)
            : this(visible, enabled, action, label, unavailableReasons, Array.Empty<string>())
        {
        }

        public MountedPlayerActionAvailability(
            bool visible,
            bool enabled,
            MountedPlayerActionKind action,
            string label,
            IReadOnlyList<string> unavailableReasons,
            IReadOnlyList<string> transitionDeferredReasons)
        {
            IsVisible = visible;
            IsEnabled = enabled;
            Action = action;
            Label = label ?? string.Empty;
            UnavailableReasons = unavailableReasons ?? throw new ArgumentNullException(nameof(unavailableReasons));
            TransitionDeferredReasons = transitionDeferredReasons ??
                throw new ArgumentNullException(nameof(transitionDeferredReasons));
        }

        public bool IsVisible { get; }

        /// <summary>
        /// APPROACH admission: the control may be offered, armed and targeted, and
        /// Kingmaker may create its own Move-typed command. Distance is not part of this.
        /// </summary>
        public bool IsEnabled { get; }

        public MountedPlayerActionKind Action { get; }

        public string Label { get; }

        public IReadOnlyList<string> UnavailableReasons { get; }

        /// <summary>
        /// Conditions that block the relationship TRANSITION but are lawfully resolved by
        /// the native approach itself. Only distance belongs here; it is deferred, never
        /// waived, and is revalidated at delivery against live state.
        /// </summary>
        public IReadOnlyList<string> TransitionDeferredReasons { get; }

        /// <summary>
        /// TRANSITION admission: approach-admissible and every deferred condition resolved.
        /// </summary>
        public bool TransitionReady => MountedAdmissionPolicy.Admits(
            MountedAdmissionPhase.Transition, UnavailableReasons.Count, TransitionDeferredReasons.Count) && IsEnabled;

        public string Feedback
        {
            get
            {
                if (UnavailableReasons.Count != 0) { return string.Join(" ", UnavailableReasons); }
                if (TransitionDeferredReasons.Count != 0) { return string.Join(" ", TransitionDeferredReasons); }
                return Action == MountedPlayerActionKind.Mount ? "Ready to mount." : "Mounted relationship is active.";
            }
        }
    }

    public static class MountedPlayerActionEvaluator
    {
        public static string DescribeSpentStandardApproachRefusal(string mountName) =>
            "The rider spent its Standard action this turn; its remaining Move cannot both approach " +
            mountName + " and mount, so the pair must already be adjacent.";

        public static MountedPlayerActionAvailability Evaluate(MountedPlayerActionContext context)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (context.RelationshipState == RelationshipState.Disposed)
            {
                return Hidden();
            }

            if (context.RelationshipState == RelationshipState.Mounted ||
                context.RelationshipState == RelationshipState.Faulted)
            {
                if (context.RelationshipState == RelationshipState.Faulted)
                {
                    return new MountedPlayerActionAvailability(
                        true,
                        true,
                        MountedPlayerActionKind.Dismount,
                        "Clear mounted state",
                        Array.Empty<string>());
                }

                var dismountReasons = new List<string>();
                if (context.RelationshipTransitionInFlight)
                {
                    dismountReasons.Add("A mounted transition is already in flight.");
                }
                if (context.InCombat && !context.CombatTurnEligible)
                {
                    dismountReasons.Add(string.IsNullOrWhiteSpace(context.CombatTurnIneligibilityReason)
                        ? "Dismount during turn-based combat belongs to the rider-led current turn."
                        : context.CombatTurnIneligibilityReason);
                }
                if (context.InCombat && !context.RiderHasMoveAction &&
                    !context.NativeMoveActionShellAdmitted)
                {
                    dismountReasons.Add("The rider has no Move action available to dismount.");
                }
                return new MountedPlayerActionAvailability(
                    true,
                    dismountReasons.Count == 0,
                    MountedPlayerActionKind.Dismount,
                    "Dismount",
                    dismountReasons);
            }

            if (!context.GameAvailable)
            {
                return Hidden();
            }

            if (context.RelationshipState != RelationshipState.Unmounted)
            {
                return Unavailable(
                    MountedPlayerActionKind.Mount,
                    "Mount",
                    "A mounted relationship transition is already in progress.");
            }

            var reasons = new List<string>();
            // Conditions the native approach itself resolves. Distance is the only member;
            // MountedAdmissionPolicy exists so a second one cannot be added silently.
            var transitionDeferred = new List<string>();
            var mountName = string.IsNullOrWhiteSpace(context.MountDisplayName)
                ? "supported mount"
                : context.MountDisplayName;
            if (!context.FeatureEnabled)
            {
                reasons.Add("Enable mounted movement in this mod's settings.");
            }
            if (context.RelationshipTransitionInFlight)
            {
                reasons.Add("A mounted transition is already in flight.");
            }

            if (!context.ExactlyOneRiderSelected)
            {
                reasons.Add("Select exactly one prospective rider.");
                return new MountedPlayerActionAvailability(
                    true,
                    false,
                    MountedPlayerActionKind.Mount,
                    "Mount",
                    reasons);
            }

            if (!string.IsNullOrEmpty(context.MountProfileRefusal))
            {
                reasons.Add(context.MountProfileRefusal);
            }
            else if (!MountedRiderBodySelectionPolicy.IsSupported(context.RiderIsExactlyMedium, context.SmallRiderBodyMatch))
            {
                reasons.Add("The selected rider needs exactly one supported Medium or declared Small body profile.");
            }
            // Identity, size and fit stay distinguishable. A recognized companion of the rider's own that this pair cannot
            // ride now has already been explained by its own refusal above; the lines below would only restate it wrongly.
            var pairRefusalExplains = context.RecognizedOwnedMount && !string.IsNullOrEmpty(context.MountProfileRefusal);
            if (!context.RiderBodyProfileSupported && !pairRefusalExplains)
            {
                reasons.Add("The selected rider's current body rig is not supported for riding.");
            }
            if (!context.ExactActiveOwnedSupportedMount && !pairRefusalExplains)
            {
                reasons.Add("The selected rider must own an exact active supported mount; nearby creatures are never inferred.");
            }
            if (context.ExactActiveOwnedSupportedMount && !context.MountIsStrictlyLarger)
            {
                reasons.Add("The active " + mountName + " must currently be larger than the rider.");
            }
            if (!context.RiderIsAliveAndConscious || !context.MountIsAliveAndConscious)
            {
                reasons.Add("Rider and " + mountName + " must both be alive and conscious.");
            }
            if (!context.RiderIsDirectlyControllableAndInGame || !context.MountIsDirectlyControllableAndInGame)
            {
                reasons.Add("Rider and " + mountName + " must both be directly controllable in the active area.");
            }
            if (context.ConflictingMountedRelationship)
            {
                reasons.Add("A conflicting mounted relationship is already active.");
            }
            if (context.UnsupportedPolymorphOrSizeState && !pairRefusalExplains)
            {
                reasons.Add("Polymorphed or otherwise unsupported size states cannot mount.");
            }
            if (context.LoadingTransitionOrCutscene)
            {
                reasons.Add("Mounting is blocked during loading, area transitions, and cutscenes.");
            }
            if (context.InCombat && !context.CombatMountAuthorityQualified)
            {
                reasons.Add(string.IsNullOrWhiteSpace(context.CombatMountAuthorityReason)
                    ? "Mounting during combat requires the qualified paired authority."
                    : context.CombatMountAuthorityReason);
            }
            if (context.InCombat && !context.PairedAdoptionAvailable)
            {
                // The paired lifecycle could not dispose of this round's
                // participation unambiguously. Availability must not advertise a
                // Move shell whose delivery would have to guess.
                reasons.Add(string.IsNullOrWhiteSpace(context.PairedAdoptionUnavailableReason)
                    ? "The mounted pair cannot take over this encounter's activation yet."
                    : context.PairedAdoptionUnavailableReason);
            }
            // Distance is DEFERRED, not waived. It blocks the relationship transition and
            // is revalidated at delivery, but it must never block approach admission:
            // Kingmaker's own Move-typed command is what closes the distance, so refusing
            // to create that command because the distance is not yet closed is circular and
            // is exactly what made CM02-approach-arrival unreachable.
            if (context.InCombat && !context.PairAdjacent)
            {
                transitionDeferred.Add(MountedAdmissionPolicy.DescribeDeferredDistance(mountName));
            }
            if (context.InCombat && !context.CombatTurnEligible)
            {
                reasons.Add(string.IsNullOrWhiteSpace(context.CombatTurnIneligibilityReason)
                    ? "Mount Companion during turn-based combat belongs to the rider's current turn."
                    : context.CombatTurnIneligibilityReason);
            }
            if (context.InCombat && !context.RiderHasMoveAction &&
                !context.NativeMoveActionShellAdmitted)
            {
                reasons.Add("The rider has no Move action available to mount.");
            }
            // Refused before any shell exists: Kingmaker charges the rider's one remaining Move at the
            // first approach tick and then interrupts the unstarted Mount through this very
            // availability (preview.152 CM03-rider-other-action), so the approach must not be admitted.
            if (context.InCombat && context.TurnBasedCombat && context.RiderUsedStandardAction &&
                !context.PairAdjacent && !context.NativeMoveActionShellAdmitted)
            {
                reasons.Add(DescribeSpentStandardApproachRefusal(mountName));
            }
            if (!context.SafeGameMode)
            {
                reasons.Add("Mounting is available only during ordinary exploration in the active world view.");
            }
            if (!context.ViewsAndStockAgentsAvailable)
            {
                reasons.Add("Rider and " + mountName + " views and stock movement agents must be attached.");
            }
            if (!context.StockAgentsReady)
            {
                reasons.Add("Rider and " + mountName + " stock movement agents must be enabled before mounting.");
            }
            if (!context.AgentOverridesAvailable)
            {
                reasons.Add("Another system already owns an incompatible movement-agent override.");
            }

            return new MountedPlayerActionAvailability(
                true,
                MountedAdmissionPolicy.Admits(
                    MountedAdmissionPhase.Approach, reasons.Count, transitionDeferred.Count),
                MountedPlayerActionKind.Mount,
                "Mount",
                reasons,
                transitionDeferred);
        }

        private static MountedPlayerActionAvailability Hidden()
        {
            return new MountedPlayerActionAvailability(
                false,
                false,
                MountedPlayerActionKind.None,
                string.Empty,
                Array.Empty<string>());
        }

        private static MountedPlayerActionAvailability Unavailable(
            MountedPlayerActionKind action,
            string label,
            string reason)
        {
            return new MountedPlayerActionAvailability(
                true,
                false,
                action,
                label,
                new[] { reason });
        }
    }

    public static class CombatMountDismountPolicy
    {
        public const float NativeAdjacentReachMeters = 1.5f;
        private const float ApproachStopMarginMeters = 0.05f;

        public static bool TryGetMountApproachRadius(float nativeRadius, float riderCorpulence,
            float mountCorpulence, out float radius)
        {
            radius = 0f;
            // AbilityRange.Unlimited is positive infinity in this native build.
            // It is a ceiling to clamp, not an invalid target/body measurement.
            if (float.IsNaN(nativeRadius) || nativeRadius < 0f || !IsFiniteNonNegative(riderCorpulence) ||
                !IsFiniteNonNegative(mountCorpulence)) { return false; }
            // Stop just inside the execution envelope; never enlarge native permission.
            radius = Math.Min(nativeRadius, riderCorpulence + mountCorpulence +
                NativeAdjacentReachMeters - ApproachStopMarginMeters);
            return true;
        }

        // The distance an order was given earlier, asked again after a body changed on the way. True only when it has to come closer than that:
        // an order whose bodies stayed as they were, or grew, keeps the distance it has.
        public static bool TryShortenMountApproach(float kept, float riderCorpulence, float mountCorpulence, out float radius) =>
            TryGetMountApproachRadius(kept, riderCorpulence, mountCorpulence, out radius) && radius < kept;

        // A relationship transition in turn-based combat belongs to the exact rider's
        // own turn once native preparation has run: Preparing or Acting.
        //
        // TurnController.Prepare() completes the actor's native preparation and then
        // sets a directly controllable unit's turn to Preparing; the turn becomes
        // Acting only on its first command, a spent action or an inability to act
        // (TurnController.Tick). KMC's paired grant is taken at that Prepare boundary.
        // Refusing Preparing therefore made a transition unavailable as the first
        // action of a turn. Admitting it lets the transition's own command move the
        // turn to Acting, exactly as any other first command does (owner decision,
        // October 18 2026; Chunk 6A rule R3 superseded). Earlier boundaries, such as
        // the scrolling phase before Prepare, stay refused.
        public static bool IsTurnEligible(
            bool turnBasedCombat,
            bool currentTurnIsExactRider,
            bool turnPreparing,
            bool turnActing)
        {
            return !turnBasedCombat || currentTurnIsExactRider && (turnPreparing || turnActing);
        }

        // The exact reason a turn-based transition is not eligible.
        public static string DescribeTurnIneligibility(
            string actionName,
            bool turnBasedCombat,
            bool currentTurnIsExactRider,
            bool turnPreparing,
            bool turnActing)
        {
            if (IsTurnEligible(turnBasedCombat, currentTurnIsExactRider, turnPreparing, turnActing))
            {
                return null;
            }
            if (!currentTurnIsExactRider)
            {
                return actionName + " during turn-based combat belongs to the rider's current turn.";
            }
            return actionName + " waits until the rider's turn has been prepared.";
        }

        public static bool IsAdjacent(
            float centerDistance,
            float riderCorpulence,
            float mountCorpulence)
        {
            if (!IsFiniteNonNegative(centerDistance) ||
                !IsFiniteNonNegative(riderCorpulence) ||
                !IsFiniteNonNegative(mountCorpulence))
            {
                return false;
            }

            return centerDistance <= riderCorpulence + mountCorpulence +
                NativeAdjacentReachMeters;
        }

        private static bool IsFiniteNonNegative(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
        }
    }
}
