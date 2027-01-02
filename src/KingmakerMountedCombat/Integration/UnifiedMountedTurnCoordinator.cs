using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Kingmaker;
using Kingmaker.Controllers.Combat;
using Kingmaker.Controllers.Units;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.PubSubSystem;
using Kingmaker.RuleSystem.Rules;
using Kingmaker.UnitLogic;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Diagnostics;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    internal sealed class MountedActionLedgerSnapshot
    {
        public string UnitId { get; set; }
        public float Initiative { get; set; }
        public float Standard { get; set; }
        public float Move { get; set; }
        public float Swift { get; set; }
        public float AttackOfOpportunity { get; set; }
        public bool HasStandard { get; set; }
        public bool HasMove { get; set; }
        public bool HasSwift { get; set; }
    }

    internal sealed class UnifiedMountedTurnSnapshot
    {
        public bool Enabled { get; set; }
        public string RelationshipState { get; set; }
        public bool TurnBased { get; set; }
        public int Round { get; set; }
        public string CurrentTurnUnitId { get; set; }
        public string SharedInitiativeOwnerId { get; set; }
        public int SharedInitiativeValue { get; set; }
        public int SharedInitiativeBonus { get; set; }
        public MountedActionLedgerSnapshot Rider { get; set; }
        public MountedActionLedgerSnapshot Mount { get; set; }
        public bool NativeFiveFootStepEnabled { get; set; }
        public float NativeFiveFootStepMeters { get; set; }
        public bool PendingSplit { get; set; }
        public int PendingSplitRound { get; set; }
        public long RedundantMountTurnSkipCount { get; set; }
        public long DeferredMountTurnSkipCount { get; set; }
        public long PostTickMountTurnSkipCount { get; set; }
        public long MountLedgerPrepareCount { get; set; }
        public long MirroredInitiativeCount { get; set; }
        public long MountInitiativeOverrideCount { get; set; }
        public long TrackerMountFilterCount { get; set; }
        public long SharedTurnRetentionCount { get; set; }
        public long StepOpportunityCandidateCount { get; set; }
        public long StepOpportunitySuppressionCount { get; set; }
        public long OrdinaryMovementOpportunityPassThroughCount { get; set; }
        public long MountCommandAdmissionCount { get; set; }
        public long ArchitectureFallbackCount { get; set; }
        public string LastInitiativeObservation { get; set; }
        public string LastSplitObservation { get; set; }
        public string LastMovementObservation { get; set; }
        public string LastStepOpportunityObservation { get; set; }
        public string LastTurnCandidateObservation { get; set; }
    }

    internal sealed partial class MountedPairTurnParticipant : IDisposable, IMidEncounterAdoptionAuthority
    {
        private const int NextUnitFieldToken = 0x04000652;
        private const int ChooseNextUnitToken = 0x06000BD2;
        private const int SortUnitsToken = 0x06000BDD;
        private const int InitiativeOverrideResultFieldToken = 0x04004B5B;
        private static readonly FieldInfo NextUnitField = ResolveField(
            typeof(CombatController), "m_NextUnit", NextUnitFieldToken);
        private static readonly MethodInfo ChooseNextUnitMethod = ResolveMethod(
            typeof(CombatController), "ChooseNextUnit", ChooseNextUnitToken, Type.EmptyTypes);
        private static readonly MethodInfo SortUnitsMethod = ResolveMethod(
            typeof(CombatController), "SortUnits", SortUnitsToken, new[] { typeof(string) });
        private static readonly FieldInfo InitiativeOverrideResultField = ResolveField(
            typeof(RuleInitiativeRoll), "m_OverrideResult", InitiativeOverrideResultFieldToken);

        [ThreadStatic]
        private static int trackerProjectionDepth;

        private readonly GameMountedRelationshipService relationship;
        private readonly MountedMovementStateAdapter movementState;
        private readonly UnifiedMountedTurnCoordinator world;
        private readonly DiagnosticSettings settings;
        private readonly MountedPairCommandScheduler pairedCommandScheduler;
        private readonly IModLogger logger;
        private MountedCombatController combat;
        private TurnController preparedRiderTurn;
        private UnitEntityData pendingSplitMount;
        private int pendingSplitRound = -1;
        private bool chooseNextReentry;
        private bool lastTurnBased;
        private bool disposed;
        private long mountCommandEligibilityEncounterCount;
        private long mountCommandEligibilityStockTrueCount;
        private long mountCommandEligibilityStockFalseCount;
        private int mountCommandEligibilityFirstFrame = -1;
        private int mountCommandEligibilityLastFrame = -1;
        private string lastMountCommandEligibilityObservation = "not-observed";

        public MountedPairTurnParticipant(
            GameMountedRelationshipService relationship,
            DiagnosticSettings settings,
            MountedPairCommandScheduler pairedCommandScheduler,
            IModLogger logger,
            MountedMovementStateAdapter movementState,
            UnifiedMountedTurnCoordinator world)
        {
            this.world = world ?? throw new ArgumentNullException(nameof(world));
            this.movementState = movementState ?? throw new ArgumentNullException(nameof(movementState));
            this.relationship = relationship ?? throw new ArgumentNullException(nameof(relationship));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.pairedCommandScheduler = pairedCommandScheduler ??
                throw new ArgumentNullException(nameof(pairedCommandScheduler));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            relationship.MountedPairActivated += HandleMountedPairActivated;
            relationship.Dismounting += HandleDismounting;
            // The paired lifecycle is the adoption half of the one combat-mount
            // transaction. The service must be able to act on a refusal, which an
            // event cannot express, so the authority is bound explicitly here.
            relationship.BindMidEncounterAdoptionAuthority(this);
        }

        internal GameMountedRelationshipService Relationship => relationship;
        // Diagnostic read: a copy of the mount's recorded movement allocation, or null.
        internal MountedMovementState PeekMountAllocation() => movementState?.PeekMovement(relationship.Mount);
        internal bool IsDisposed => disposed;
        internal bool BelongsToWorld(UnifiedMountedTurnCoordinator owner) => ReferenceEquals(world, owner);
        internal bool CanRetire => !disposed && relationship.State == RelationshipState.Unmounted &&
            !HasUnsettledPreparation && CanReplaceActivationForAdoption() && pendingSplitMount == null &&
            (activation != null || armedRider == null && armedMount == null);
        internal bool CanReleaseBoundary => CanRetire;
        internal void ReleaseSettledParticipation()
        {
            if (!CanReleaseBoundary) throw new InvalidOperationException("Pair participation still owns native obligations.");
            DiscardParticipation();
        }
        internal bool OwnsActor(UnitEntityData actor) => !disposed && actor != null &&
            (ReferenceEquals(actor, relationship.Rider) || ReferenceEquals(actor, relationship.Mount) ||
             ReferenceEquals(actor, activation?.Principal) || ReferenceEquals(actor, activation?.Partner) ||
             ReferenceEquals(actor, armedRider) || ReferenceEquals(actor, armedMount) || ReferenceEquals(actor, pendingSplitMount));
        internal bool OwnsContext(TurnController context) => !disposed && context != null &&
            (ReferenceEquals(context, activation?.Boundary) || ReferenceEquals(context, partnerContext) ||
             ReferenceEquals(context, preparedRiderTurn) || ReferenceEquals(context, resumingContext) ||
             ReferenceEquals(context, nativeConditionForfeitContext));
        internal bool OwnsCommands(UnitCommands commands) => !disposed && commands != null &&
            ParticipationActors.Any(actor => ReferenceEquals(actor.Commands, commands));

        internal static UnitEntityData NativeNextCandidate(CombatController controller) => NextUnitField.GetValue(controller) as UnitEntityData;

        internal bool Enabled => settings.UseLegacyUnifiedTurn;

        internal long RedundantMountTurnSkipCount { get; private set; }

        internal long DeferredMountTurnSkipCount { get; private set; }

        internal long PostTickMountTurnSkipCount { get; private set; }

        internal long MountLedgerPrepareCount { get; private set; }

        internal long MirroredInitiativeCount { get; private set; }

        internal long MountInitiativeOverrideCount { get; private set; }

        internal long TrackerMountFilterCount { get; private set; }

        internal long SharedTurnRetentionCount { get; private set; }

        internal long StepOpportunitySuppressionCount { get; private set; }

        internal long StepOpportunityCandidateCount { get; private set; }

        internal long OrdinaryMovementOpportunityPassThroughCount { get; private set; }

        internal long MountCommandAdmissionCount { get; private set; }

        internal long ArchitectureFallbackCount { get; private set; }

        internal string LastInitiativeObservation { get; private set; } = "not-observed";

        internal string LastSplitObservation { get; private set; } = "not-observed";

        internal string LastMovementObservation { get; private set; } = "not-observed";

        internal string LastStepOpportunityObservation { get; private set; } = "not-observed";

        internal string LastTurnCandidateObservation { get; private set; } = "not-observed";

        internal void BindCombat(MountedCombatController controller)
        {
            if (combat != null || controller == null)
            {
                throw new InvalidOperationException("Unified mounted turn combat binding must occur exactly once.");
            }
            combat = controller;
        }

        internal void Update()
        {
            if (disposed)
            {
                return;
            }

            MaintainPairedLifetime();
            var turnBased = CombatController.IsInTurnBasedCombat();
            var controller = Game.Instance?.TurnBasedCombatController;
            if (UnifiedMountedTurnPolicy.ShouldRestoreSplitParticipation(
                    pendingSplitMount != null,
                    NativeFightRuns,
                    controller?.RoundNumber ?? 0,
                    pendingSplitRound))
            {
                LastSplitObservation = "restored;mount=" + (pendingSplitMount?.UniqueId ?? "<none>") +
                    ";round=" + (controller?.RoundNumber.ToString() ?? "<none>");
                pendingSplitMount = null;
                pendingSplitRound = -1;
            }

            if (Enabled && relationship.State == RelationshipState.Mounted &&
                relationship.Rider != null && relationship.Mount != null)
            {
                if (turnBased)
                {
                    MirrorExactInitiative(relationship.Mount, "update");
                }
                else if (lastTurnBased)
                {
                    relationship.Mount.CombatState.Cooldown.Initiative =
                        relationship.Rider.CombatState.Cooldown.Initiative;
                    LastInitiativeObservation = "tb-to-rt;owner=" + relationship.Rider.UniqueId +
                        ";mount=" + relationship.Mount.UniqueId +
                        ";cooldown=" + relationship.Rider.CombatState.Cooldown.Initiative.ToString("R");
                }
            }

            lastTurnBased = turnBased;
        }

        internal void HandleChooseNextUnit(CombatController controller)
        {
            if (disposed || chooseNextReentry || controller == null || !Enabled ||
                !CombatController.IsInTurnBasedCombat())
            {
                return;
            }

            TryAdvancePastExactMount(controller, "choose-next-postfix");
        }

        internal void HandleCombatControllerTickCompleted(CombatController controller)
        {
            if (disposed || chooseNextReentry || controller == null || !Enabled ||
                !CombatController.IsInTurnBasedCombat())
            {
                return;
            }

            TryAdvancePastExactMount(controller, "combat-tick-postfix");
        }

        private void TryAdvancePastExactMount(CombatController controller, string source)
        {
            var candidate = NextUnitField.GetValue(controller) as UnitEntityData;
            var mustSkip = ShouldSuppressMount(candidate, controller.RoundNumber);
            if (!UnifiedMountedTurnPolicy.ShouldAdvancePastSkippedCandidate(
                    mustSkip,
                    controller.CurrentTurn == null))
            {
                if (mustSkip && controller.CurrentTurn != null)
                {
                    DeferredMountTurnSkipCount++;
                    LastTurnCandidateObservation = "deferred;source=" + source +
                        ";mount=" + candidate.UniqueId +
                        ";current=" + (controller.CurrentTurn.Unit?.UniqueId ?? "<none>") +
                        ";status=" + controller.CurrentTurn.Status +
                        ";round=" + controller.RoundNumber;
                }
                return;
            }

            var skipped = candidate;
            try
            {
                chooseNextReentry = true;
                ChooseNextUnitMethod.Invoke(controller, null);
            }
            catch (Exception exception)
            {
                EnterFallback("ChooseNextUnit invocation failed", exception);
                return;
            }
            finally
            {
                chooseNextReentry = false;
            }

            var replacement = NextUnitField.GetValue(controller) as UnitEntityData;
            if (replacement == skipped)
            {
                EnterFallback("ChooseNextUnit retained the exact redundant mount", null);
                return;
            }

            RedundantMountTurnSkipCount++;
            if (string.Equals(source, "combat-tick-postfix", StringComparison.Ordinal))
            {
                PostTickMountTurnSkipCount++;
            }
            LastTurnCandidateObservation = "skipped;source=" + source +
                ";mount=" + skipped.UniqueId +
                ";replacement=" + (replacement?.UniqueId ?? "<none>") +
                ";round=" + controller.RoundNumber;
            logger.Info("Unified mounted turn skipped exact redundant mount candidate: mountId=" +
                skipped.UniqueId + "; replacementId=" + (replacement?.UniqueId ?? "<none>") +
                "; round=" + controller.RoundNumber + "; source=" + source + ".");
        }

        internal int TrackedAllocationActorCount => movementState.TrackedActorCount;

        internal bool HandleTurnPreparing(TurnController turn)
        {
            if (PairedLifecycleEnabled)
            {
                if (!BeginPairedPreparation(turn)) return false;
                if ((activation == null || activation.State(turn.Unit) == null || activation.Split) &&
                    (movementState.Owns(turn.Unit) || turn.Unit == relationship.Mount || turn.Unit == activation?.Partner))
                    movementState.BeginGrantedPreparation(turn, "native:" + Guid.NewGuid().ToString("N"));
                return true;
            }
            if (!disposed && !Enabled)
                movementState.BeginPreparation(turn, relationship.State == RelationshipState.Mounted ? relationship.Mount : null);
            return true;
        }

        internal void HandleNativeRoundState(Kingmaker.Controllers.Combat.UnitCombatState state)
        {
            if (!disposed && !Enabled) movementState.BeforeNativeRoundState(state);
        }

        internal void RetireDestroyedActor(UnitEntityData actor)
        {
            if (!disposed)
            {
                BeforePairedActorRemoval(actor);
            }
        }
        internal void HandleTurnPrepared(TurnController turn)
        {
            if (disposed || turn == null)
            {
                return;
            }

            movementState.EndPreparation(turn);
            if (PairedLifecycleEnabled) { CompletePairedPreparation(turn); return; }
            var mount = relationship.Mount;
            var mountState = mount?.Descriptor?.State;
            if (!UnifiedMountedTurnPolicy.ShouldPrepareMountLedger(
                    Enabled,
                    relationship.State == RelationshipState.Mounted,
                    turn.Unit == relationship.Rider,
                    mount != null && mount.IsInCombat && mountState != null &&
                        mountState.IsConscious && !mountState.IsFinallyDead,
                    ReferenceEquals(preparedRiderTurn, turn)))
            {
                return;
            }

            preparedRiderTurn = turn;
            PrepareExactMountLedger(mount);
        }

        internal void ExtendTurnIfMountActionable(TurnController turn, ref bool result)
        {
            if (PairedLifecycleEnabled)
            {
                if (!result && turn != null && turn.IsActing && (PartnerHasAction(turn) || combat?.HoldsOpeningTurn(turn) == true))
                { result = true; SharedTurnRetentionCount++; }
                return;
            }
            if (disposed || result || turn == null)
            {
                return;
            }

            var mount = relationship.Mount;
            var state = mount?.Descriptor?.State;
            var mountAliveAndAble = mount != null && state != null && state.IsConscious &&
                !state.IsFinallyDead && mount.IsAbleToAct();
            var mountMovementAvailable = mountAliveAndAble && state.CanMove &&
                mount.CombatState.Cooldown.MoveAction < 6f && !mount.UsedTwoMoveAction();
            if (!UnifiedMountedTurnPolicy.ShouldKeepRiderTurnOpen(
                    Enabled,
                    relationship.State == RelationshipState.Mounted,
                    turn.Unit == relationship.Rider,
                    turn.IsActing,
                    mountAliveAndAble,
                    mountAliveAndAble && mount.HasStandardAction(),
                    mountMovementAvailable,
                    mountAliveAndAble && mount.HasSwiftAction(),
                    combat != null && combat.HasActiveCommand))
            {
                return;
            }

            result = true;
            SharedTurnRetentionCount++;
        }

        internal void MirrorInitiativeEvent(RuleInitiativeRoll rule)
        {
            if (disposed || rule == null)
            {
                return;
            }

            var unit = rule.Initiator;
            if (!UnifiedMountedTurnPolicy.ShouldMirrorInitiative(
                    Enabled,
                    relationship.State == RelationshipState.Mounted,
                    relationship.Rider?.CombatState != null && relationship.Rider.CombatState.Prepared,
                    unit != null && unit == relationship.Mount))
            {
                return;
            }

            var rider = relationship.Rider;
            var nativeMountResult = rule.Result;
            try
            {
                // UnitCombatPrepareController has already populated both combat states when
                // this native event is delivered. Override the hidden mount rule before the
                // controller caches it, then mirror the rider tie-break and cooldown values.
                // Future mode transitions therefore cannot resurrect the discarded result.
                InitiativeOverrideResultField.SetValue(rule, rider.CombatState.Initiative);
                MirrorExactInitiative(unit, "native-initiative-event");
                MountInitiativeOverrideCount++;
                LastInitiativeObservation = "native-initiative-event;owner=" + rider.UniqueId +
                    ";mount=" + unit.UniqueId + ";nativeMountResult=" + nativeMountResult +
                    ";sharedResult=" + rider.CombatState.Initiative +
                    ";riderBonus=" + rider.Stats.Initiative.ModifiedValue +
                    ";ruleOverridden=" + rule.IsOverriden;
            }
            catch (Exception exception)
            {
                EnterFallback("RuleInitiativeRoll result override failed", exception);
            }
        }

        internal bool BeginTrackerProjection()
        {
            if (disposed || !Enabled && !PairedLifecycleEnabled || !CombatController.IsInTurnBasedCombat())
            {
                return false;
            }

            trackerProjectionDepth++;
            return true;
        }

        internal void EndTrackerProjection(bool entered)
        {
            if (!entered)
            {
                return;
            }

            trackerProjectionDepth = Math.Max(0, trackerProjectionDepth - 1);
        }

        internal void FilterTrackerSortedUnits(ref IEnumerable<UnitEntityData> units)
        {
            if (disposed || trackerProjectionDepth <= 0 || units == null)
            {
                return;
            }

            var controller = Game.Instance?.TurnBasedCombatController;
            var current = controller?.CurrentTurn?.Unit;
            var original = units.ToArray();
            // A paired native current unit keeps its entry: the tracker's current view needs it.
            var filtered = original.Where(unit => !ShouldSuppressMount(
                unit,
                controller?.RoundNumber ?? 0) && (unit == current || !HidesPairedTrackerEntry(unit))).ToArray();
            if (filtered.Length == original.Length)
            {
                return;
            }

            units = filtered;
            TrackerMountFilterCount += original.Length - filtered.Length;
        }

        // Known issues Sprint 7 (U04): the tracker filter's own predicate for one unit, without its bookkeeping: whether the
        // tracker omits this unit's own entry right now. Presentation reads it; nothing is filtered or counted here.
        internal bool FoldsTrackerEntry(UnitEntityData unit)
        {
            if (disposed || unit == null || !Enabled && !PairedLifecycleEnabled || !CombatController.IsInTurnBasedCombat()) return false;
            var controller = Game.Instance?.TurnBasedCombatController;
            return ShouldSuppressMount(unit, controller?.RoundNumber ?? 0) ||
                unit != controller?.CurrentTurn?.Unit && HidesPairedTrackerEntry(unit);
        }

        internal void AdmitExactMountCommand(UnitCommand command, ref bool result)
        {
            if (PairedLifecycleEnabled)
            {
                // Eligibility is extended inside native guards. A ridden mount's Smite never acquires its own approach: an unstarted request whose target
                // has moved out of reach, or that native no longer allows, ends here in every phase and mode, before native could tick an approach.
                if (command == null || combat == null || !combat.IsMountOwnSwiftAbility(command) || command.IsStarted || command.IsFinished) return;
                var smite = (UnitUseAbility)command;
                if (!command.IsUnitEnoughClose || !smite.Spell.IsAvailableForCast || !smite.Spell.CanTarget(smite.Target))
                {
                    combat.ReportMountedSmiteRefusal(command, !command.IsUnitEnoughClose);
                    result = false;
                    return;
                }
                // Native leaves Preparing only on the principal's own command, so the Smite as the turn's first action starts here.
                if (!result && Game.Instance?.TurnBasedCombatController?.CurrentTurn?.Status == TurnController.TurnStatus.Preparing &&
                    NativeActorEligibleForCommand(command.Executor, command)) result = true;
                return;
            }
            if (disposed || command == null)
            {
                return;
            }

            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            var exactOwnedPairCommand = combat != null && combat.OwnsExactUnifiedMountCommand(command);
            if (exactOwnedPairCommand)
            {
                ObserveExactMountCommandEligibility(command, result, turn);
            }
            if (!exactOwnedPairCommand ||
                !pairedCommandScheduler.TryExtendNativeEligibility(
                    command,
                    result,
                    ref result))
            {
                return;
            }

            MountCommandAdmissionCount++;
        }

        internal string DescribeMountCommandEligibilityObservation()
        {
            var game = Game.Instance;
            var turn = game?.TurnBasedCombatController?.CurrentTurn;
            var mount = relationship.Mount;
            var mountCommands = mount?.Commands;
            return "pairedSchedulerEnabled=" + settings.EnablePairedCommandScheduler +
                ";encounterCount=" + mountCommandEligibilityEncounterCount +
                ";stockTrueCount=" + mountCommandEligibilityStockTrueCount +
                ";stockFalseCount=" + mountCommandEligibilityStockFalseCount +
                ";firstFrame=" + mountCommandEligibilityFirstFrame +
                ";lastFrame=" + mountCommandEligibilityLastFrame +
                ";mountIsAwakeNow=" + (mount != null && mount.IsAwake) +
                ";mountInAwakeUnitsNow=" + (mount != null && game?.State?.AwakeUnits != null &&
                    game.State.AwakeUnits.Contains(mount)) +
                ";currentTurnUnitNow=" + (turn?.Unit?.UniqueId ?? "<none>") +
                ";currentTurnStatusNow=" + (turn == null ? "<none>" : turn.Status.ToString()) +
                ";currentTurnActingNow=" + (turn != null && turn.IsActing) +
                ";currentTurnEndingNow=" + (turn != null && turn.IsEnding) +
                ";mountStandardTypeNow=" + (mountCommands?.Standard == null
                    ? "<none>"
                    : mountCommands.Standard.GetType().FullName) +
                ";mountQueueCountNow=" + (mountCommands?.Queue.Count ?? -1) +
                ";admissionOverrideCount=" + MountCommandAdmissionCount +
                ";schedulerDriveCount=" + pairedCommandScheduler.DriveCount +
                ";scheduler={" + pairedCommandScheduler.Describe() + "}" +
                ";last={" + lastMountCommandEligibilityObservation + "}";
        }

        private void ObserveExactMountCommandEligibility(
            UnitCommand command,
            bool stockResult,
            TurnController turn)
        {
            var frame = UnityEngine.Time.frameCount;
            if (mountCommandEligibilityEncounterCount == 0)
            {
                mountCommandEligibilityFirstFrame = frame;
            }
            mountCommandEligibilityEncounterCount++;
            mountCommandEligibilityLastFrame = frame;
            if (stockResult)
            {
                mountCommandEligibilityStockTrueCount++;
            }
            else
            {
                mountCommandEligibilityStockFalseCount++;
            }

            var game = Game.Instance;
            var mount = relationship.Mount;
            var commands = mount?.Commands;
            lastMountCommandEligibilityObservation =
                "frame=" + frame +
                ",stockResult=" + stockResult +
                ",commandType=" + command.GetType().FullName +
                ",executorId=" + (command.Executor?.UniqueId ?? "<none>") +
                ",mountId=" + (mount?.UniqueId ?? "<none>") +
                ",executorIsMount=" + (command.Executor == mount) +
                ",inStandardSlot=" + (commands != null && ReferenceEquals(commands.Standard, command)) +
                ",inQueue=" + (commands != null && commands.Queue.Contains(command)) +
                ",mountIsAwake=" + (mount != null && mount.IsAwake) +
                ",mountInAwakeUnits=" + (mount != null && game?.State?.AwakeUnits != null &&
                    game.State.AwakeUnits.Contains(mount)) +
                ",currentTurnUnit=" + (turn?.Unit?.UniqueId ?? "<none>") +
                ",currentTurnIsRider=" + (turn?.Unit == relationship.Rider) +
                ",turnStatus=" + (turn == null ? "<none>" : turn.Status.ToString()) +
                ",turnActing=" + (turn != null && turn.IsActing) +
                ",turnEnding=" + (turn != null && turn.IsEnding) +
                ",started=" + command.IsStarted +
                ",running=" + command.IsRunning +
                ",acted=" + command.IsActed +
                ",finished=" + command.IsFinished +
                ",result=" + command.Result;
        }

        internal void TickMountMovement(TurnController turn, ref float deltaTime)
        {
            if (turn == null || relationship.Rider?.CombatState == null ||
                relationship.Mount?.CombatState == null)
            {
                throw new InvalidOperationException("Exact rider and mount cooldown ledgers are required.");
            }

            if (PairedLifecycleEnabled && !CanAddressActor(relationship.Mount, turn)) { deltaTime = 0f; return; }
            if (PairedLifecycleEnabled && HoldsUnkeptOffer(turn, deltaTime)) { deltaTime = 0f; return; }
            var attacker = PairedLifecycleEnabled ? combat?.OrderedAttacker : null;
            if (attacker != null) deltaTime = ReferenceEquals(attacker, relationship.Mount) ? TickOfUnpaidRide(attacker, deltaTime) : TickOfPromisedRide(turn, deltaTime);
            LastMovementObservation = movementState.TickDelegated(PairedLifecycleEnabled ? MovementInputContext(turn) : turn,
                relationship.Mount, ref deltaTime, attacker, PaidRideBringsTheBlow(attacker));
            if (PairedLifecycleEnabled)
            {
                movementState.CopyGrantedMovementToContext(partnerContext);
                MarkCarriedStep(turn);
                ObservePairedCosts(relationship.Mount);
            }
        }

        internal void ObserveNativeMovement(TurnController turn)
        {
            if (!disposed && turn != null && (turn.Unit == relationship.Mount || movementState.Owns(turn.Unit)))
                movementState.ObserveNativeMovement(turn, turn.Unit);
        }

        internal void ObserveNativeActionCost(UnitCommand command)
        {
            if (!disposed) movementState.ObserveAction(command);
            if (PairedLifecycleEnabled && command?.Executor != null) ObservePairedCosts(command.Executor);
        }

        // Whether this exact mount is taking its pair's five-foot step now. Asked for every tick, so a mount that is not moving is answered
        // before the turn's input is read. A move that native interrupts in its last moving tick is no longer a move at the check; the partner's
        // own step immunity, set by that tick and cleared by the next one of the turn, still says what the motion was.
        internal bool StepsWithoutProvoking(UnitEntityData mount)
        {
            var moving = combat != null && combat.HasExactMountMovement ||
                PairedLifecycleEnabled && partnerContext != null && partnerContext.ImmuneAttackOfOpportunityOnDisengage;
            if (!moving || mount == null || mount != relationship.Mount) return false;
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            var movementContext = PairedLifecycleEnabled ? partnerContext : turn;
            return MountedFiveFootStepPolicy.ShouldSuppressDisengageOpportunity(
                PairedLifecycleEnabled ? CanAddressActor(mount, turn) : Enabled,
                relationship.State == RelationshipState.Mounted,
                CombatController.IsInTurnBasedCombat(),
                turn?.Unit == relationship.Rider,
                true,
                moving,
                turn != null && (PairedLifecycleEnabled ? MovementInputContext(turn) : turn).EnabledFiveFootStep,
                turn != null && movementContext != null && movementContext.TimeMoved > movementContext.TimeMovedByFiveFootStep + 0.001f,
                movementContext?.MetersMovedByFiveFootStep ?? float.PositiveInfinity,
                TurnController.MetersOfFiveFootStep);
        }

        internal bool ShouldSuppressStepOpportunity(UnitEntityData target)
        {
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            var enabled = PairedLifecycleEnabled ? CanAddressActor(target, turn) : Enabled;
            var movementContext = PairedLifecycleEnabled ? partnerContext : turn;
            var ordinaryMovementAlreadyUsed = turn != null &&
                movementContext != null && movementContext.TimeMoved > movementContext.TimeMovedByFiveFootStep + 0.001f;
            var exactMountedMovementCandidate = enabled &&
                relationship.State == RelationshipState.Mounted &&
                CombatController.IsInTurnBasedCombat() &&
                turn?.Unit == relationship.Rider &&
                target != null && target == relationship.Mount &&
                combat != null && combat.HasExactMountMovement;
            if (exactMountedMovementCandidate)
            {
                StepOpportunityCandidateCount++;
            }
            var suppress = StepsWithoutProvoking(target);
            LastStepOpportunityObservation = "candidate=" + exactMountedMovementCandidate +
                ";suppressed=" + suppress +
                ";fiveFoot=" + (turn != null && turn.EnabledFiveFootStep) +
                ";ordinaryUsed=" + ordinaryMovementAlreadyUsed +
                ";meters=" + (turn?.MetersMovedByFiveFootStep.ToString("R") ?? "<none>") +
                ";target=" + (target?.UniqueId ?? "<none>");
            if (!suppress)
            {
                if (exactMountedMovementCandidate && (turn == null || !turn.EnabledFiveFootStep))
                {
                    OrdinaryMovementOpportunityPassThroughCount++;
                }
                return false;
            }

            StepOpportunitySuppressionCount++;
            return true;
        }

        internal UnifiedMountedTurnSnapshot CaptureSnapshot()
        {
            var controller = Game.Instance?.TurnBasedCombatController;
            var turn = controller?.CurrentTurn;
            var rider = relationship.Rider;
            return new UnifiedMountedTurnSnapshot
            {
                Enabled = Enabled,
                RelationshipState = relationship.State.ToString(),
                TurnBased = CombatController.IsInTurnBasedCombat(),
                Round = controller?.RoundNumber ?? 0,
                CurrentTurnUnitId = turn?.Unit?.UniqueId,
                SharedInitiativeOwnerId = rider?.UniqueId,
                SharedInitiativeValue = rider?.CombatState?.Initiative ?? 0,
                SharedInitiativeBonus = rider?.Stats?.Initiative?.ModifiedValue ?? 0,
                Rider = CaptureLedger(rider),
                Mount = CaptureLedger(relationship.Mount),
                NativeFiveFootStepEnabled = turn != null && turn.EnabledFiveFootStep,
                NativeFiveFootStepMeters = turn?.MetersMovedByFiveFootStep ?? 0f,
                PendingSplit = pendingSplitMount != null,
                PendingSplitRound = pendingSplitRound,
                RedundantMountTurnSkipCount = RedundantMountTurnSkipCount,
                DeferredMountTurnSkipCount = DeferredMountTurnSkipCount,
                PostTickMountTurnSkipCount = PostTickMountTurnSkipCount,
                MountLedgerPrepareCount = MountLedgerPrepareCount,
                MirroredInitiativeCount = MirroredInitiativeCount,
                MountInitiativeOverrideCount = MountInitiativeOverrideCount,
                TrackerMountFilterCount = TrackerMountFilterCount,
                SharedTurnRetentionCount = SharedTurnRetentionCount,
                StepOpportunityCandidateCount = StepOpportunityCandidateCount,
                StepOpportunitySuppressionCount = StepOpportunitySuppressionCount,
                OrdinaryMovementOpportunityPassThroughCount = OrdinaryMovementOpportunityPassThroughCount,
                MountCommandAdmissionCount = MountCommandAdmissionCount,
                ArchitectureFallbackCount = ArchitectureFallbackCount,
                LastInitiativeObservation = LastInitiativeObservation,
                LastSplitObservation = LastSplitObservation,
                LastMovementObservation = LastMovementObservation,
                LastStepOpportunityObservation = LastStepOpportunityObservation,
                LastTurnCandidateObservation = LastTurnCandidateObservation
            };
        }

        internal void ObserveModeChanged(bool enabled)
        {
            lastTurnBased = enabled;
            if (!enabled)
            {
                preparedRiderTurn = null;
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            // Pair retirement releases only local subscriptions/contexts. The world
            // owns native activation completion and allocation lifetime separately.
            DiscardParticipation();
            relationship.MountedPairActivated -= HandleMountedPairActivated;
            relationship.Dismounting -= HandleDismounting;
            combat = null;
            preparedRiderTurn = null;
            pendingSplitMount = null;
            disposed = true;
        }

        private void HandleMountedPairActivated(UnitEntityData rider, UnitEntityData mount)
        {
            if (PairedLifecycleEnabled)
            {
                if (Game.Instance?.Player?.IsInCombat == true || rider?.IsInCombat == true || mount?.IsInCombat == true)
                {
                    // The pair was created during a running encounter. Adoption is
                    // not attempted here: it is the second half of the relationship
                    // service's own transaction and has already succeeded, because a
                    // refused adoption compensates the attachment and never reaches
                    // this announcement. This is the consistency check for that
                    // invariant, not a second adoption attempt.
                    if (activation == null)
                    {
                        LastAdoptionObservation =
                            "adoption-invariant-violated;mounted-without-activation;rider=" +
                            (rider?.UniqueId ?? "<none>") + ";mount=" + (mount?.UniqueId ?? "<none>");
                        logger.Error("Paired activation announcement arrived for a mounted pair with no " +
                            "adopted activation: " + LastAdoptionObservation);
                    }
                    return;
                }
                ArmPairedEncounter(rider, mount);
                return;
            }
            preparedRiderTurn = null;
            pendingSplitMount = null;
            pendingSplitRound = -1;
            if (!Enabled || !CombatController.IsInTurnBasedCombat() || rider == null || mount == null)
            {
                return;
            }

            MirrorExactInitiative(mount, "combat-mount-merge");
            TrySortUnits("KMC unified mounted merge");
        }

        private void HandleDismounting(CleanupTrigger trigger)
        {
            if (PairedLifecycleEnabled) { SplitPairedActivation(trigger); return; }
            preparedRiderTurn = null;
            if (!Enabled || !CombatController.IsInTurnBasedCombat() || relationship.Mount == null)
            {
                return;
            }

            pendingSplitMount = relationship.Mount;
            pendingSplitRound = Game.Instance?.TurnBasedCombatController?.RoundNumber ?? -1;
            LastSplitObservation = "pending;mount=" + pendingSplitMount.UniqueId +
                ";round=" + pendingSplitRound + ";trigger=" + trigger;
        }

        private bool ShouldSuppressMount(UnitEntityData candidate, int currentRound)
        {
            var exactActiveMount = relationship.Mount;
            var candidateIsActiveMount = candidate != null && candidate == exactActiveMount;
            var candidateIsPending = candidate != null && candidate == pendingSplitMount;
            return UnifiedMountedTurnPolicy.ShouldSkipTurnCandidate(
                Enabled,
                CombatController.IsInTurnBasedCombat(),
                relationship.State == RelationshipState.Mounted && candidateIsActiveMount,
                candidateIsActiveMount || candidateIsPending,
                candidateIsPending,
                currentRound,
                pendingSplitRound);
        }

        private void MirrorExactInitiative(UnitEntityData mount, string source)
        {
            var rider = relationship.Rider;
            if (rider?.CombatState == null || mount?.CombatState == null ||
                !rider.CombatState.Prepared)
            {
                return;
            }

            var changed = mount.CombatState.Initiative != rider.CombatState.Initiative ||
                mount.CombatState.InitiativeRandom != rider.CombatState.InitiativeRandom ||
                Math.Abs(mount.CombatState.Cooldown.Initiative -
                    rider.CombatState.Cooldown.Initiative) > 0.0001f;
            mount.CombatState.Initiative = rider.CombatState.Initiative;
            mount.CombatState.InitiativeRandom = rider.CombatState.InitiativeRandom;
            mount.CombatState.Cooldown.Initiative = rider.CombatState.Cooldown.Initiative;
            if (changed)
            {
                MirroredInitiativeCount++;
                LastInitiativeObservation = source + ";owner=" + rider.UniqueId +
                    ";mount=" + mount.UniqueId + ";value=" + rider.CombatState.Initiative +
                    ";bonus=" + rider.Stats.Initiative.ModifiedValue;
            }
        }

        private void PrepareExactMountLedger(UnitEntityData mount)
        {
            mount.Commands.InterruptAll();
            var cooldown = mount.CombatState.Cooldown;
            cooldown.Initiative = 0f;
            cooldown.StandardAction = 0f;
            cooldown.MoveAction = 0f;
            cooldown.SwiftAction = 0f;
            cooldown.AttackOfOpportunity = 0f;
            if (mount.CombatState.AttackOfOpportunityPerRound > 0 &&
                mount.CombatState.AttackOfOpportunityCount <= mount.CombatState.AttackOfOpportunityPerRound)
            {
                mount.CombatState.AttackOfOpportunityCount = mount.CombatState.AttackOfOpportunityPerRound;
                mount.CombatState.DisengageAttackTargets.Clear();
            }
            mount.CombatState.OnNewRound();
            EventBus.RaiseEvent<IUnitNewCombatRoundHandler>(handler => handler.HandleNewCombatRound(mount));
            mount.CombatState.AIData.TickRound();
            mount.Logic.CallFactComponents<ITickEachRound>(logic => logic.OnNewRound());
            MountLedgerPrepareCount++;
            logger.Info("Unified mounted turn prepared exact mount ledger once: riderId=" +
                relationship.Rider.UniqueId + "; mountId=" + mount.UniqueId +
                "; round=" + (Game.Instance?.TurnBasedCombatController?.RoundNumber.ToString() ?? "<none>") + ".");
        }

        private static MountedActionLedgerSnapshot CaptureLedger(UnitEntityData unit)
        {
            var cooldown = unit?.CombatState?.Cooldown;
            if (unit == null || cooldown == null)
            {
                return null;
            }
            return new MountedActionLedgerSnapshot
            {
                UnitId = unit.UniqueId,
                Initiative = cooldown.Initiative,
                Standard = cooldown.StandardAction,
                Move = cooldown.MoveAction,
                Swift = cooldown.SwiftAction,
                AttackOfOpportunity = cooldown.AttackOfOpportunity,
                HasStandard = unit.HasStandardAction(),
                HasMove = unit.Descriptor?.State != null && unit.Descriptor.State.CanMove &&
                    cooldown.MoveAction < 6f && !unit.UsedTwoMoveAction(),
                HasSwift = unit.HasSwiftAction()
            };
        }

        private void TrySortUnits(string reason)
        {
            var controller = Game.Instance?.TurnBasedCombatController;
            if (controller == null || !controller.Initialized)
            {
                return;
            }

            try
            {
                SortUnitsMethod.Invoke(controller, new object[] { reason });
            }
            catch (Exception exception)
            {
                EnterFallback("SortUnits invocation failed", exception);
            }
        }

        private void EnterFallback(string reason, Exception exception)
        {
            ArchitectureFallbackCount++;
            settings.EnableUnifiedMountedTurn = false;
            if (exception == null)
            {
                logger.Error("Unified mounted turn entered separate-turn fallback: " + reason + ".");
            }
            else
            {
                logger.Exception("Unified mounted turn entered separate-turn fallback: " + reason, exception);
            }
        }

        private static FieldInfo ResolveField(Type type, string name, int token)
        {
            var field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (field == null || field.MetadataToken != token)
            {
                throw new MissingFieldException(type.FullName, name + " exact token " + token.ToString("X8"));
            }
            return field;
        }

        private static MethodInfo ResolveMethod(Type type, string name, int token, Type[] parameters)
        {
            var method = type.GetMethod(
                name,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic,
                null,
                parameters,
                null);
            if (method == null || method.MetadataToken != token)
            {
                throw new MissingMethodException(type.FullName, name + " exact token " + token.ToString("X8"));
            }
            return method;
        }
    }
}
