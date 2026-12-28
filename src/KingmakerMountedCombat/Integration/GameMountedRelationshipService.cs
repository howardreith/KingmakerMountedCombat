using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.Selection;
using Kingmaker.View;
using KingmakerMountedCombat.Diagnostics;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    internal sealed partial class GameMountedRelationshipService : IDisposable
    {
        private readonly IModLogger logger;
        private readonly DiagnosticSettings settings;
        private readonly KingmakerMountedPairRuntime runtime;
        private readonly MountedRelationshipCoordinator coordinator;
        private bool cleanupRetryRequired;
        private CleanupTrigger cleanupRetryTrigger = CleanupTrigger.Exception;
        private bool nativeTurnBasedExitAiLeaseReassertionPending;
        private bool nativeTurnBasedExitUiLeaseRestorePending;
        private long mountedPairGeneration;
        private bool disposed;

        public GameMountedRelationshipService(IModLogger logger, DiagnosticSettings settings)
            : this(logger, settings, new MountedPairRegistry<UnitEntityData, GameMountedRelationshipService>(unit => unit.UniqueId)) { }

        internal GameMountedRelationshipService(IModLogger logger, DiagnosticSettings settings,
            MountedPairRegistry<UnitEntityData, GameMountedRelationshipService> ownership)
        {
            Ownership = ownership ?? throw new ArgumentNullException(nameof(ownership));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            runtime = new KingmakerMountedPairRuntime(logger, settings);
            continuousDrive = CreateContinuousDrive();
            runtime.MountOverrideOwner = continuousDrive.OwnsMountOverride;
            runtime.MountCommandOwned = MountCommandOwnedByPair;
            coordinator = new MountedRelationshipCoordinator(runtime);
        }

        // PR #70 R12-F4 (round 16): the mount command ownership the runtime's mod-disable restoration reads (PreservesMountSuccessor). Without a
        // combat owner every command counts as the pair's; otherwise the combat owner's exact mount-motion ownership and the stick movement's
        // bound or retained command decide.
        private bool MountCommandOwnedByPair(Kingmaker.UnitLogic.Commands.Base.UnitCommand command) =>
            CombatOwner == null || CombatOwner.OwnsMountMotionCommand(command) || continuousDrive.OwnsCommand(command);

        public RelationshipState State => coordinator.State;

        public UnitEntityData Rider => runtime.Rider;

        // Known issues C04 review R1: the current mounting instance (new at every Attach, cleared by a clean cleanup).
        internal MountedPair MountingInstance => coordinator.ActivePair;

        public UnitEntityData Mount => runtime.Mount;

        internal long MountedPairGeneration => mountedPairGeneration;

        internal int DiagnosticGenerationInvalidationCount { get; private set; }

        internal string LastDiagnosticGenerationInvalidation { get; private set; }

        // Diagnostics-only (CM02-generation-change): no native path changes the generation while a shell is
        // pending, so the exact owned stimulus advances the counter by one, only on an idle unmounted
        // relationship, and records itself. It mounts nothing, prepares nothing and refunds nothing.
        internal string InvalidateMountedPairGenerationForDiagnostics(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason)) throw new ArgumentException("A diagnostic generation invalidation names its reason.", nameof(reason));
            if (coordinator.State != RelationshipState.Unmounted || runtime.Rider != null || runtime.Mount != null)
                throw new InvalidOperationException("A diagnostic generation invalidation requires an idle unmounted relationship.");
            var before = mountedPairGeneration;
            mountedPairGeneration = checked(mountedPairGeneration + 1);
            DiagnosticGenerationInvalidationCount++;
            LastDiagnosticGenerationInvalidation = "reason=" + reason + ";generationBefore=" + before + ";generationAfter=" + mountedPairGeneration +
                ";count=" + DiagnosticGenerationInvalidationCount;
            logger.Info("Diagnostic mounted-pair generation invalidation: " + LastDiagnosticGenerationInvalidation + ".");
            return LastDiagnosticGenerationInvalidation;
        }

        internal KingmakerMountedPairRuntime Runtime => runtime;

        internal bool IsExactCapturedView(UnitEntityData unit) => runtime.IsExactCapturedView(unit);

        internal bool IsChangedViewChildOfOwnedAnchor(UnitEntityData unit) => runtime.IsChangedViewChildOfOwnedAnchor(unit);

        internal string CapturePresentationObservation(bool includeUiOwnership = true) =>
            "relationship=" + State + ";" + runtime.CapturePresentationObservation(includeUiOwnership);

        public long RiderGroundPlacementSuppressionCount { get; private set; }

        internal int NativeTurnBasedExitAiLeaseReassertionArmedCount { get; private set; }

        internal int NativeTurnBasedExitAiLeaseReassertionAttemptCount { get; private set; }

        internal int NativeTurnBasedExitAiLeaseReassertionMutationCount { get; private set; }

        internal int NativeTurnBasedExitAiLeaseReassertionSuccessCount { get; private set; }

        internal string NativeTurnBasedExitAiLeaseReassertionResult { get; private set; } = "not-requested";

        internal int NativeTurnBasedExitUiLeaseRestoreArmedCount { get; private set; }

        internal int NativeTurnBasedExitUiLeaseRestoreAttemptCount { get; private set; }

        internal int NativeTurnBasedExitUiLeaseRestoreMutationCount { get; private set; }

        internal int NativeTurnBasedExitUiLeaseRestoreSuccessCount { get; private set; }

        internal string NativeTurnBasedExitUiLeaseRestoreResult { get; private set; } = "not-requested";

        public string LastResult { get; private set; } = "No diagnostic action has run.";

        public TransitionResult LastTransition { get; private set; }

        internal event Action<CleanupTrigger> Dismounting;
        internal Func<CleanupTrigger, bool> ChargeCleanupBarrier { get; set; }

        internal event Action<UnitEntityData, UnitEntityData> MountedPairActivated;

        // The paired lifecycle's half of the one combat-mount transaction.
        // Relationship attachment and encounter adoption either both succeed or
        // neither stands, so the authority is bound explicitly rather than reached
        // through the activation event, whose result cannot be acted on.
        private IMidEncounterAdoptionAuthority adoptionAuthority;

        internal long AdoptionCompensatedMountCount { get; private set; }

        internal string LastAdoptionTransactionObservation { get; private set; } = "not-requested";

        internal void BindMidEncounterAdoptionAuthority(IMidEncounterAdoptionAuthority authority)
        {
            if (adoptionAuthority != null || authority == null)
            {
                throw new InvalidOperationException("Exactly one mid-encounter adoption authority is bound once.");
            }
            adoptionAuthority = authority;
        }

        public TransitionResult MountSelectedRider()
        {
            ThrowIfDisposed();
            if (!settings.EnableUnsafeMovementExperiment)
            {
                return Record(new TransitionResult(false, coordinator.State, null, new[] { "Mounted movement is disabled in this mod's settings." }, false, false));
            }

            if (coordinator.State != RelationshipState.Unmounted)
            {
                return Record(coordinator.Mount(null));
            }

            var selection = SelectionManager.Instance?.SelectedUnits;
            if (selection == null || selection.Count != 1 || selection[0] == null)
            {
                return Record(new TransitionResult(false, coordinator.State, null, new[] { "Select exactly one supported rider with an active supported companion." }, false, false));
            }

            var rider = selection[0];
            var mount = rider.Descriptor?.Pet;
            if (mount == null)
            {
                return Record(new TransitionResult(false, coordinator.State, null, new[] { "Selected rider has no active companion." }, false, false));
            }

            return MountRiderOn(rider, mount);
        }

        internal bool SaveSerializationSuspended { get; set; }

        // Only the persistence service uses this path after unique loaded-actor
        // and metadata validation. It neither executes Mount nor begins a turn.
        internal TransitionResult RestoreSavedPair(UnitEntityData rider, UnitEntityData mount, string profileId)
        {
            ThrowIfDisposed();
            if (coordinator.State == RelationshipState.Mounted && Rider == rider && Mount == mount &&
                runtime.MountProfileId == profileId && SupportedMountedProfiles.Resolve(rider, mount)?.Id == profileId) return LastTransition;
            if (!settings.EnableUnsafeMovementExperiment || !settings.EnablePairedActivation ||
                settings.EnableUnifiedMountedTurn || settings.EnablePairedCommandScheduler ||
                coordinator.State != RelationshipState.Unmounted || rider == null || mount == null ||
                SupportedMountedProfiles.Resolve(rider, mount)?.Id != profileId)
                return Record(new TransitionResult(false, coordinator.State, null,
                    new[] { "Saved mounted relationship is incompatible with the active pair/policy." }, false, false));
            string ownershipRefusal;
            if (!TryReserveSavedOwnership(rider, mount, out ownershipRefusal))
                return Record(new TransitionResult(false, coordinator.State, null, new[] { ownershipRefusal }, false, false));
            try
            {
                runtime.Prepare(rider, mount);
                var result = coordinator.RestoreSaved(runtime.CreateCandidate());
                ObserveCleanupState(result);
                if (result.Succeeded)
                {
                    CommitSavedOwnership();
                    ResetNativeTurnBasedExitAiLeaseEvidence();
                    MountedChargeMountService.Adopt(rider, mount);
                }
                else runtime.ClearPreparedPairWhenUnmounted();
                return Record(result);
            }
            finally { CompleteOwnershipAttempt(); }
        }

        // Every entry point other than the one explicit voluntary combat path
        // keeps exploration semantics, so a diagnostic, automation or restore
        // caller can never authorize a combat transition.
        public TransitionResult MountRiderOn(UnitEntityData rider, UnitEntityData mount) =>
            MountRiderOn(rider, mount, MountedRelationshipAdmission.Exploration);

        public TransitionResult MountRiderOn(
            UnitEntityData rider, UnitEntityData mount, MountedRelationshipAdmission admission)
        {
            ThrowIfDisposed();
            if (admission == MountedRelationshipAdmission.SavedRestore)
                return Record(new TransitionResult(false, coordinator.State, null,
                    new[] { "Saved restoration is not a voluntary mount admission." }, false, false));
            var inCombat = rider?.IsInCombat == true || mount?.IsInCombat == true ||
                Game.Instance?.Player?.IsInCombat == true;
            if (inCombat && admission != MountedRelationshipAdmission.VoluntaryCombat)
                return Record(new TransitionResult(false, coordinator.State, null,
                    new[] { "Mounting during an encounter requires the voluntary combat control." }, false, false));
            if (!inCombat && admission == MountedRelationshipAdmission.VoluntaryCombat)
                return Record(new TransitionResult(false, coordinator.State, null,
                    new[] { "Voluntary combat mounting requires a live encounter." }, false, false));
            // Execution-time admission of the qualified paired authority, decided by the
            // same typed policy prediction uses. This is the deepest choke point for a
            // combat transition, so no diagnostic, automation, direct-service or queued
            // route can reach a commitment on an unqualified authority. Mounting outside
            // combat is untouched: it adopts no running encounter.
            if (inCombat)
            {
                var authorityRefusal = MountedAuthorityPolicy.DescribeUnqualifiedCombatMount(
                    settings.EnablePairedActivation,
                    settings.EnableUnifiedMountedTurn,
                    settings.EnablePairedCommandScheduler);
                if (authorityRefusal != null)
                {
                    return Record(new TransitionResult(false, coordinator.State, null,
                        new[] { authorityRefusal }, false, false));
                }
            }
            if (!settings.EnableUnsafeMovementExperiment)
            {
                return Record(new TransitionResult(false, coordinator.State, null, new[] { "Mounted movement is disabled in this mod's settings." }, false, false));
            }
            if (coordinator.State != RelationshipState.Unmounted)
            {
                return Record(coordinator.Mount(null));
            }
            if (rider == null || mount == null)
            {
                return Record(new TransitionResult(false, coordinator.State, null,
                    new[] { "An exact rider and supported active companion are required." }, false, false));
            }

            // One transaction. A voluntary combat Mount plans its encounter
            // adoption from exact live state BEFORE the relationship is committed,
            // so an unresolvable transition round refuses the whole operation with
            // nothing to undo.
            MidEncounterAdoptionPlan adoptionPlan = null;
            if (admission == MountedRelationshipAdmission.VoluntaryCombat && adoptionAuthority != null)
            {
                string planRefusal;
                if (!adoptionAuthority.TryPlanMidEncounterAdoption(rider, mount, out adoptionPlan, out planRefusal))
                {
                    LastAdoptionTransactionObservation = "plan-refused;reason=" + planRefusal;
                    return Record(new TransitionResult(false, coordinator.State, null,
                        new[] { planRefusal }, false, false));
                }
            }

            string ownershipRefusal;
            if (!TryReserveOwnership(rider, mount, out ownershipRefusal))
                return Record(new TransitionResult(false, coordinator.State, null, new[] { ownershipRefusal }, false, false));
            try
            {
                runtime.Prepare(rider, mount);

                // Revalidated immediately before the commit, field by field, against
                // freshly observed state.
                if (adoptionPlan != null)
                {
                    string revalidationRefusal;
                    if (!adoptionAuthority.RevalidateMidEncounterAdoptionPlan(
                            adoptionPlan, rider, mount, out revalidationRefusal))
                    {
                        runtime.ClearPreparedPairWhenUnmounted();
                        LastAdoptionTransactionObservation = "revalidation-refused;reason=" + revalidationRefusal;
                        return Record(new TransitionResult(false, coordinator.State, null,
                            new[] { revalidationRefusal }, false, false));
                    }
                }

                var result = coordinator.Mount(runtime.CreateCandidate(), admission);
                ObserveCleanupState(result);
                if (result.Succeeded)
                {
                    mountedPairGeneration = checked(mountedPairGeneration + 1);
                    CommitOwnership();
                    ResetNativeTurnBasedExitAiLeaseEvidence();
                    if (adoptionPlan != null)
                    {
                        var committedPlan = adoptionPlan.WithCommittedGeneration(mountedPairGeneration);
                        var adoptionRefusal = adoptionAuthority.AdoptRunningEncounter(committedPlan, rider, mount);
                        if (adoptionRefusal != null)
                        {
                            return Record(CompensateRefusedAdoption(adoptionRefusal, committedPlan));
                        }
                        LastAdoptionTransactionObservation = "committed;" + committedPlan.Describe();
                    }
                    MountedPairActivated?.Invoke(rider, mount);
                }
                if (!result.Succeeded)
                {
                    runtime.ClearPreparedPairWhenUnmounted();
                }
                return Record(result);
            }
            finally { CompleteOwnershipAttempt(); }
        }

        // The relationship attached but its encounter adoption was refused, so the
        // attachment must not stand. This returns the relationship to Unmounted,
        // removes every KMC-owned residue and reports the transition as FAILED
        // rather than Mounted.
        //
        // What it deliberately does not do: it writes no native resource, calls no
        // native preparation or turn end, and refunds nothing. A native Move that
        // Kingmaker already committed for the approach stays spent, which is the
        // truthful outcome; and the mounted-pair generation stays advanced, which is
        // what retires every native shell bound to the old relationship so the
        // failed control cannot be delivered again.
        private TransitionResult CompensateRefusedAdoption(string refusal, MidEncounterAdoptionPlan plan)
        {
            AdoptionCompensatedMountCount++;
            // The activation residue goes first, so the detach announcement below
            // sees no activation and cannot open a split release round that would
            // lock the pair out of a later lawful transition.
            adoptionAuthority.RollbackMidEncounterAdoption(refusal);
            // The ordinary cleanup path, not a bare coordinator call: every
            // Dismounting subscriber must run, so pending native controls, the
            // paired command scheduler and mounted combat state are cancelled and
            // the detach is recorded as cleanup that books no voluntary cost.
            var compensation = Dismount(CleanupTrigger.AdoptionRefused);
            var residue = compensation.MovementAuthorityResidual || compensation.PresentationResidual;
            LastAdoptionTransactionObservation = "compensated;reason=" + refusal +
                ";relationship=" + coordinator.State +
                ";movementResidual=" + compensation.MovementAuthorityResidual +
                ";presentationResidual=" + compensation.PresentationResidual +
                ";generation=" + mountedPairGeneration + ";plan={" + plan.Describe() + "}";
            logger.Error("Voluntary combat mount compensated: " + LastAdoptionTransactionObservation);
            var errors = new List<string> { refusal };
            if (!compensation.Succeeded || residue)
            {
                errors.Add("Compensating cleanup did not fully release the mounted relationship.");
                errors.AddRange(compensation.Errors);
            }
            return new TransitionResult(false, coordinator.State, CleanupTrigger.AdoptionRefused, errors,
                compensation.MovementAuthorityResidual, compensation.PresentationResidual);
        }

        public bool TryResolveAutomationPair(out UnitEntityData rider, out UnitEntityData mount, out string error)
        {
            return TryResolveAutomationPair(KingmakerMountedPairRuntime.MammothBlueprintGuid, out rider, out mount, out error);
        }

        public bool TryResolveAutomationPair(
            string expectedMountBlueprintGuid,
            out UnitEntityData rider,
            out UnitEntityData mount,
            out string error)
        {
            ThrowIfDisposed();
            rider = null;
            mount = null;
            error = null;
            var party = Game.Instance?.Player?.Party;
            if (party == null)
            {
                error = "Loaded party is unavailable.";
                return false;
            }

            var candidates = party.Where(unit =>
                unit != null && unit.Descriptor?.Pet != null && unit.Descriptor.Pet.Blueprint != null &&
                string.Equals(unit.Descriptor.Pet.Blueprint.AssetGuid, expectedMountBlueprintGuid, StringComparison.Ordinal)).ToList();
            if (candidates.Count != 1)
            {
                var profile = SupportedMountedProfiles.Resolve(expectedMountBlueprintGuid);
                error = "Expected exactly one party rider with the exact " +
                    (profile?.DisplayName ?? "supported mount") + " active companion; observed " + candidates.Count + ".";
                return false;
            }

            rider = candidates[0];
            mount = rider.Descriptor.Pet;
            var candidate = KingmakerMountedPairRuntime.CreateCandidate(rider, mount);
            error = candidate == null ? "Automation pair candidate could not be created." : candidate.Validate();
            if (error != null)
            {
                rider = null;
                mount = null;
                return false;
            }

            return true;
        }

        public TransitionResult MountAutomationPair()
        {
            return MountAutomationPair(KingmakerMountedPairRuntime.MammothBlueprintGuid);
        }

        public TransitionResult MountAutomationPair(string expectedMountBlueprintGuid)
        {
            ThrowIfDisposed();
            if (!settings.EnableUnsafeMovementExperiment)
            {
                return Record(new TransitionResult(false, coordinator.State, null, new[] { "Mounted movement is disabled in this mod's settings." }, false, false));
            }
            if (coordinator.State != RelationshipState.Unmounted)
            {
                return Record(coordinator.Mount(null));
            }

            UnitEntityData rider;
            UnitEntityData mount;
            string error;
            if (!TryResolveAutomationPair(expectedMountBlueprintGuid, out rider, out mount, out error))
            {
                return Record(new TransitionResult(false, coordinator.State, null, new[] { error }, false, false));
            }

            return MountRiderOn(rider, mount);
        }

        internal TransitionResult RejectSyntheticInvalidPairForAutomation()
        {
            ThrowIfDisposed();
            if (coordinator.State != RelationshipState.Unmounted)
            {
                return Record(new TransitionResult(false, coordinator.State, null,
                    new[] { "Synthetic invalid-pair probe requires Unmounted state." }, false, false));
            }

            return Record(coordinator.Mount(new MountedPairCandidate("kmc-invalid-same-unit", "kmc-invalid-same-unit")));
        }

        public TransitionResult Dismount(CleanupTrigger trigger)
        {
            if (disposed && coordinator.State == RelationshipState.Disposed)
            {
                return new TransitionResult(true, coordinator.State, trigger, new string[0], false, false);
            }

            CancelSavedOwnershipImport();
            // Known issues sprint 3 (review of 25cbdbe2): whether this dismount retries retained stick-movement cleanup
            // deliberately or within the automatic limit.
            var explicitRecovery = MountedCleanupCompletionPolicy.ReleaseRecoversExplicitly(trigger, automaticCleanupRetry);
            // Refuse before subscribers can release turn, view, or relationship ownership.
            if (ChargeCleanupBarrier != null && !ChargeCleanupBarrier(trigger))
            {
                // A readiness refusal does not stop the recovery of cleanup that is already retained.
                try { if (explicitRecovery) continuousDrive.RecoverRetainedDeliberately(); else continuousDrive.RecoverRetained(); }
                catch (Exception exception) { logger.Exception("Mounted stick movement recovery during a refused cleanup", exception); }
                attachmentCleanup = new TransitionResult(false, coordinator.State, trigger,
                    new[] { "Mounted charge cleanup is incomplete; exact native ownership is retained." }, false, false);
                return Record(MountedCleanupCompletionPolicy.WithRetainedStickMovement(attachmentCleanup,
                    continuousDrive.ResidueCount, continuousDrive.LastRetirementFailure));
            }

            var subscriberErrors = new List<string>();
            var subscribers = Dismounting?.GetInvocationList();
            if (subscribers != null) foreach (Action<CleanupTrigger> subscriber in subscribers)
            {
                try { subscriber(trigger); }
                catch (Exception exception)
                {
                    subscriberErrors.Add(exception.GetType().Name + ": " + exception.Message);
                    logger.Exception("Mounted combat cancellation before relationship cleanup", exception);
                }
            }

            // Known issues sprint 3 continuation (M05): the pair's own stick movement ends with the pair.
            try { ReleaseContinuousDrive("dismount:" + trigger, explicitRecovery); }
            catch (Exception exception)
            {
                subscriberErrors.Add(exception.GetType().Name + ": " + exception.Message);
                logger.Exception("Mounted stick movement release before relationship cleanup", exception);
            }

            var result = coordinator.Dismount(trigger);
            ObserveCleanupState(result);
            if (subscriberErrors.Count != 0)
            {
                cleanupRetryRequired = true; cleanupRetryTrigger = trigger;
                result = new TransitionResult(false, result.State, trigger, result.Errors.Concat(subscriberErrors).ToArray(),
                    result.MovementAuthorityResidual, result.PresentationResidual);
            }
            // The owner contains its own failures and keeps the exact command, view and agent it could not retire. While
            // any of that remains, this cleanup is not complete, whatever the coordinator returned.
            attachmentCleanup = result;
            result = MountedCleanupCompletionPolicy.WithRetainedStickMovement(result, continuousDrive.ResidueCount, continuousDrive.LastRetirementFailure);
            runtime.ClearPreparedPairWhenUnmounted();
            CompleteOwnershipAttempt();
            return Record(result);
        }

        // Set only around a dismount the pair's per-frame update makes (an invalidated invariant, the retry of a failed
        // cleanup). Such a dismount can repeat every frame, so retained stick-movement cleanup stays within its
        // automatic limit there.
        private bool automaticCleanupRetry;

        // The last dismount's result before retained stick-movement cleanup was added to it: what the attachment
        // itself left behind.
        private TransitionResult attachmentCleanup;

        // The last dismount was incomplete for no other reason than retained stick-movement cleanup.
        internal bool LastCleanupHeldOnlyByStickMovement =>
            ContinuousDriveCleanupPending && MountedCleanupCompletionPolicy.IsWithoutResidue(attachmentCleanup);

        public bool RouteGroundCommand(ref UnitEntityData unit, bool pairedMountInput = false)
        {
            if (unit == null || coordinator.State != RelationshipState.Mounted || coordinator.ActivePair == null)
            {
                return true;
            }

            var selected = SelectionManager.Instance?.SelectedUnits;
            var exactMountSelection = selected != null && selected.Count == 1 && selected[0] == runtime.Mount;
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            if (MountedTurnSelectionPolicy.CanUseNativeMountTurnGroundCommand(
                true,
                CombatController.IsInTurnBasedCombat(),
                turn?.Unit == runtime.Mount || pairedMountInput,
                unit == runtime.Mount,
                exactMountSelection))
            {
                return true;
            }

            var decision = CommandRouter.RouteGroundMove(coordinator.ActivePair, unit.UniqueId);
            if (decision.Action == CommandRoutingAction.SuppressDuplicateMount)
            {
                return false;
            }

            if (decision.Action == CommandRoutingAction.RewriteRiderToMount)
            {
                if (runtime.Mount == null)
                {
                    Dismount(CleanupTrigger.Exception);
                    return false;
                }
                unit = runtime.Mount;
            }

            return true;
        }

        // alpha.8 playtest (section 2): the rider for this pair's mounted horse while KMC holds its AI lease (MountedAiSelectionPolicy).
        internal UnitEntityData AiToggleRider(UnitEntityData unit) =>
            unit != null && coordinator.State == RelationshipState.Mounted && ReferenceEquals(unit, runtime.Mount) && runtime.MountAiLeaseOwned &&
            runtime.Rider != null ? runtime.Rider : null;

        public bool NormalizeSingleSelection(ref UnitEntityView view, bool single, bool pairedMountInput = false)
        {
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            var disposition = MountedTurnSelectionPolicy.Classify(
                coordinator.State == RelationshipState.Mounted,
                runtime.Mount?.View == view,
                CombatController.IsInTurnBasedCombat(),
                turn?.Unit == runtime.Mount || pairedMountInput);
            if (disposition == MountedSelectionDisposition.ProjectMountToRider && runtime.Rider?.View != null)
            {
                view = runtime.Rider.View;
            }

            if (!single && coordinator.State == RelationshipState.Mounted && view == runtime.Rider?.View)
            {
                var selected = SelectionManager.Instance?.SelectedUnits;
                if (selected != null && selected.Contains(runtime.Rider))
                {
                    return false;
                }
            }

            return true;
        }

        public bool TrySuppressRiderGroundPlacement(UnitEntityView view)
        {
            var riderView = runtime.Rider?.View;
            if (riderView == null || view == null)
            {
                return false;
            }

            if (!MountedRiderGroundingPolicy.ShouldSuppress(
                coordinator.State,
                coordinator.ActivePair != null,
                riderView,
                view))
            {
                return false;
            }

            RiderGroundPlacementSuppressionCount++;
            return true;
        }

        public void NormalizeMultiSelection(ref IEnumerable<UnitEntityView> views, bool pairedMountInput = false)
        {
            if (views == null || coordinator.State != RelationshipState.Mounted || runtime.Rider?.View == null || runtime.Mount?.View == null)
            {
                return;
            }

            var normalized = new List<UnitEntityView>();
            var turn = Game.Instance?.TurnBasedCombatController?.CurrentTurn;
            var preserveNativeMountTurn = MountedTurnSelectionPolicy.Classify(
                true,
                true,
                CombatController.IsInTurnBasedCombat(),
                turn?.Unit == runtime.Mount || pairedMountInput) == MountedSelectionDisposition.PreserveNativeMountTurn;
            foreach (var view in views)
            {
                var effective = view == runtime.Mount.View && !preserveNativeMountTurn ? runtime.Rider.View : view;
                if (effective != null && !normalized.Contains(effective))
                {
                    normalized.Add(effective);
                }
            }
            views = normalized;
        }

        public void ForwardStopOrHold()
        {
            var selected = SelectionManager.Instance?.SelectedUnits;
            if (coordinator.State == RelationshipState.Mounted &&
                (UnifiedMountedStockAttackPolicy.ContainsExactPrincipal(selected, runtime.Rider) ||
                 UnifiedMountedStockAttackPolicy.ContainsExactPrincipal(selected, runtime.Mount)))
            {
                runtime.CancelMountMovement();
            }
        }

        internal long TrapGroupStopForwardCount { get; private set; }

        // F4 (WORLD-02): the native trap-click InterruptMove reached this pair's rider; the pair's travel is the mount's.
        internal bool ForwardTrapGroupStop(UnitEntityData stoppedUnit, bool insideAcceptedTrapClick, bool simulatingClick)
        {
            if (!MountedTrapGroupStopPolicy.ShouldForward(insideAcceptedTrapClick, simulatingClick,
                    coordinator.State == RelationshipState.Mounted, stoppedUnit != null && ReferenceEquals(stoppedUnit, runtime.Rider)))
                return false;
            // The charge is no travel of the pair's to stop.
            if (CombatOwner?.ChargeUnderWay == true) return false;
            CombatOwner?.InterruptRiderApproachingOrders("native trap-order group stop", true);
            runtime.CancelMountMovement();
            TrapGroupStopForwardCount++;
            logger.Info("Native trap-order group stop forwarded to the mount: riderId=" + runtime.Rider.UniqueId +
                "; mountId=" + runtime.Mount?.UniqueId + ".");
            return true;
        }

        internal bool IsExactActivePairUnit(UnitEntityData unit)
        {
            return coordinator.State == RelationshipState.Mounted &&
                unit != null && ReferenceEquals(Ownership.FindActive(unit), PairOwner) && PairOwner != null;
        }

        public bool RouteContinuousMove(ref UnitEntityData executor)
        {
            if (!IsExactActivePairUnit(executor))
            {
                return true;
            }

            if (executor == runtime.Rider)
            {
                if (runtime.Mount == null)
                {
                    logger.Warning("Rejected mounted continuous movement because the exact physical mover was unavailable; relationship retained for invariant validation.");
                    return false;
                }
                executor = runtime.Mount;
                logger.Info("Routed exact rider continuous movement through the mounted physical mover without relationship cleanup.");
            }

            return true;
        }

        // Known issues sprint 3 (M03): the unit whose speed stands for this selected unit in the native group speed
        // limit. A mounted pair's rider never walks a ground order (RouteGroundCommand runs it on the mount), so the
        // mount answers for it; null keeps the unit itself.
        internal UnitEntityData GroupPaceSpeedMover(UnitEntityData unit)
        {
            if (disposed || unit == null) return null;
            return MountedGroupPacePolicy.SpeedInputIsMount(
                coordinator.State == RelationshipState.Mounted && coordinator.ActivePair != null,
                CombatController.IsInTurnBasedCombat(),
                ReferenceEquals(unit, runtime.Rider),
                runtime.Mount != null) ? runtime.Mount : null;
        }

        public bool GuardBoundary(CleanupTrigger trigger)
        {
            var result = Dismount(trigger);
            return MountedCleanupCompletionPolicy.IsComplete(result, coordinator.State);
        }

        // Area suspension, load and event suspension ask whether the pair has let go of the world that is being left:
        // unmounted, with nothing of the attachment remaining. Retained stick-movement cleanup is not a hold on that
        // world. It stays this pair's obligation, keeps its owner unsettled and its boundary out of reuse, and is
        // retried through the boundary and after it; failing the boundary over it would latch a failed area transfer
        // or a failed load without helping the recovery. Every other gate reads GuardBoundary.
        public bool GuardWorldBoundary(CleanupTrigger trigger)
        {
            attachmentCleanup = null;
            var result = Dismount(trigger);
            return MountedCleanupCompletionPolicy.IsComplete(attachmentCleanup ?? result, coordinator.State);
        }

        internal void BeginNativeMovementUpdate()
        {
            if (disposed || coordinator.State != RelationshipState.Mounted ||
                !runtime.IsExactCapturedView(runtime.Rider) || !runtime.IsExactCapturedView(runtime.Mount)) return;
            runtime.MovementAgent?.BeginNativeMovementUpdate();
        }

        public void ValidateActivePair()
        {
            if (SaveSerializationSuspended) return;
            RefreshOwnership();
            // Known issues sprint 3 continuation (M05): an ended or never-admitted stick movement is settled before the
            // invariant reads the mount's override.
            SettleContinuousDrive();
            if (cleanupRetryRequired || coordinator.State == RelationshipState.Faulted)
            {
                RetryFailedCleanupOrThrow();
            }

            if (coordinator.State != RelationshipState.Mounted)
            {
                nativeTurnBasedExitAiLeaseReassertionPending = false;
                nativeTurnBasedExitUiLeaseRestorePending = false;
                return;
            }

            var aiCheck = nativeTurnBasedExitAiLeaseReassertionPending
                ? MountedAiLeaseCheck.Observe : MountedAiLeaseCheck.MaintainRealtime;
            CompleteNativeTurnBasedExitAiLeaseReassertion();
            CompleteNativeTurnBasedExitUiLeaseRestore();

            var error = runtime.ValidateMountedInvariants(aiCheck);
            if (error != null)
            {
                logger.Warning("Mounted invariant invalidated: " + error);
                automaticCleanupRetry = true;
                try { Dismount(runtime.HasRiderViewReplacement ? CleanupTrigger.ViewReplaced : CleanupTrigger.CompanionInvalidated); }
                finally { automaticCleanupRetry = false; }
                if (cleanupRetryRequired || coordinator.State == RelationshipState.Faulted)
                {
                    RetryFailedCleanupOrThrow();
                }
            }
        }

        internal void ObserveNativeTurnBasedModeChanged(bool enabled)
        {
            MountingInstance?.RealTimeTravel.Reset();
            if (enabled || coordinator.State != RelationshipState.Mounted)
            {
                nativeTurnBasedExitAiLeaseReassertionPending = false;
                nativeTurnBasedExitUiLeaseRestorePending = false;
                return;
            }

            nativeTurnBasedExitAiLeaseReassertionPending = true;
            NativeTurnBasedExitAiLeaseReassertionArmedCount++;
            NativeTurnBasedExitAiLeaseReassertionResult = "armed";
            nativeTurnBasedExitUiLeaseRestorePending = true;
            NativeTurnBasedExitUiLeaseRestoreArmedCount++;
            NativeTurnBasedExitUiLeaseRestoreResult = "armed";
        }

        internal UnitEntityData CaptureNativeCombatEndMount()
        {
            return coordinator.State == RelationshipState.Mounted && runtime.MountAiLeaseOwned ? runtime.Mount : null;
        }

        internal void CompleteNativeCombatEndMountLease(CombatController controller, UnitEntityData capturedMount)
        {
            if (!NativeTurnBasedExitAiLeasePolicy.OwnsCompletedCombatEnd(
                controller != null && ReferenceEquals(controller, Game.Instance?.TurnBasedCombatController),
                controller != null && !controller.Initialized,
                capturedMount != null && ReferenceEquals(capturedMount, runtime.Mount),
                coordinator.State == RelationshipState.Mounted, runtime.MountAiLeaseOwned)) { return; }

            // Native HandleCombatEnd enables every controllable unit's AI even when the
            // user's TB option remains enabled. Reacquire only our captured owned lease
            // after that exact native write, before a new encounter can initialize.
            ObserveNativeTurnBasedModeChanged(false);
            CompleteNativeTurnBasedExitAiLeaseReassertion();
        }

        private void CompleteNativeTurnBasedExitAiLeaseReassertion()
        {
            var controller = Game.Instance?.TurnBasedCombatController;
            var disposition = NativeTurnBasedExitAiLeasePolicy.Classify(
                nativeTurnBasedExitAiLeaseReassertionPending,
                coordinator.State == RelationshipState.Mounted,
                CombatController.IsInTurnBasedCombat(),
                controller != null && controller.Initialized,
                runtime.MountAiLeaseOwned,
                runtime.MountRawAiEnabled);
            if (disposition == NativeTurnBasedExitAiLeaseDisposition.NotPending ||
                disposition == NativeTurnBasedExitAiLeaseDisposition.AwaitNativeControllerClear)
            {
                return;
            }

            nativeTurnBasedExitAiLeaseReassertionPending = false;
            NativeTurnBasedExitAiLeaseReassertionAttemptCount++;
            if (disposition == NativeTurnBasedExitAiLeaseDisposition.RejectInexactLease)
            {
                NativeTurnBasedExitAiLeaseReassertionResult = "rejected-inexact-lease";
                return;
            }

            if (disposition == NativeTurnBasedExitAiLeaseDisposition.AlreadyExact)
            {
                NativeTurnBasedExitAiLeaseReassertionSuccessCount++;
                NativeTurnBasedExitAiLeaseReassertionResult = "already-exact";
                return;
            }

            NativeTurnBasedExitAiLeaseReassertionMutationCount++;
            if (runtime.ReassertMountAiLeaseAfterNativeTurnBasedExit())
            {
                NativeTurnBasedExitAiLeaseReassertionSuccessCount++;
                NativeTurnBasedExitAiLeaseReassertionResult = "reasserted";
                logger.Info("Reasserted the exact owned mount AI-disable lease after native TB combat-controller shutdown.");
            }
            else
            {
                NativeTurnBasedExitAiLeaseReassertionResult = "reassertion-failed";
            }
        }

        private void ResetNativeTurnBasedExitAiLeaseEvidence()
        {
            nativeTurnBasedExitAiLeaseReassertionPending = false;
            nativeTurnBasedExitUiLeaseRestorePending = false;
            NativeTurnBasedExitAiLeaseReassertionArmedCount = 0;
            NativeTurnBasedExitAiLeaseReassertionAttemptCount = 0;
            NativeTurnBasedExitAiLeaseReassertionMutationCount = 0;
            NativeTurnBasedExitAiLeaseReassertionSuccessCount = 0;
            NativeTurnBasedExitAiLeaseReassertionResult = "not-requested";
            NativeTurnBasedExitUiLeaseRestoreArmedCount = 0;
            NativeTurnBasedExitUiLeaseRestoreAttemptCount = 0;
            NativeTurnBasedExitUiLeaseRestoreMutationCount = 0;
            NativeTurnBasedExitUiLeaseRestoreSuccessCount = 0;
            NativeTurnBasedExitUiLeaseRestoreResult = "not-requested";
        }

        private void CompleteNativeTurnBasedExitUiLeaseRestore()
        {
            var rider = runtime.Rider;
            var selection = SelectionManager.Instance;
            var selected = selection?.SelectedUnits;
            var exactRiderSelected = rider != null && selected != null &&
                selected.Count == 1 && selected[0] == rider;
            var aiLeaseBoundaryCompleted =
                NativeTurnBasedExitAiLeaseReassertionAttemptCount == 1 &&
                NativeTurnBasedExitAiLeaseReassertionSuccessCount == 1;
            var disposition = NativeTurnBasedExitUiLeasePolicy.Classify(
                nativeTurnBasedExitUiLeaseRestorePending,
                coordinator.State == RelationshipState.Mounted,
                CombatController.IsInTurnBasedCombat(),
                Game.Instance?.CurrentMode.ToString(),
                aiLeaseBoundaryCompleted,
                rider != null && runtime.IsExactCapturedView(rider),
                exactRiderSelected);
            if (disposition == NativeTurnBasedExitUiLeaseDisposition.NotPending ||
                disposition == NativeTurnBasedExitUiLeaseDisposition.AwaitNativeRealtimeBoundary)
            {
                return;
            }

            nativeTurnBasedExitUiLeaseRestorePending = false;
            NativeTurnBasedExitUiLeaseRestoreAttemptCount++;
            if (disposition == NativeTurnBasedExitUiLeaseDisposition.RejectInexactPair)
            {
                NativeTurnBasedExitUiLeaseRestoreResult = "rejected-inexact-pair";
                return;
            }

            if (disposition == NativeTurnBasedExitUiLeaseDisposition.AlreadyExact)
            {
                NativeTurnBasedExitUiLeaseRestoreSuccessCount++;
                NativeTurnBasedExitUiLeaseRestoreResult = "already-exact";
                return;
            }

            NativeTurnBasedExitUiLeaseRestoreMutationCount++;
            if (selection != null && rider?.View != null)
            {
                selection.SelectUnit(rider.View, true, true, false);
                selected = selection.SelectedUnits;
            }
            if (selected != null && selected.Count == 1 && selected[0] == rider)
            {
                NativeTurnBasedExitUiLeaseRestoreSuccessCount++;
                NativeTurnBasedExitUiLeaseRestoreResult = "reselected-rider";
                logger.Info("Restored the exact rider selection/UI principal after native TB combat-controller shutdown.");
            }
            else
            {
                NativeTurnBasedExitUiLeaseRestoreResult = "selection-restore-failed";
            }
        }

        private void ObserveCleanupState(TransitionResult result)
        {
            if (result.State == RelationshipState.Unmounted && !result.MovementAuthorityResidual && !result.PresentationResidual)
            {
                cleanupRetryRequired = false;
                cleanupRetryTrigger = CleanupTrigger.Exception;
            }
            else if (result.State == RelationshipState.Faulted)
            {
                cleanupRetryRequired = true;
                cleanupRetryTrigger = result.Trigger ?? CleanupTrigger.Exception;
            }
        }

        private void RetryFailedCleanupOrThrow()
        {
            var trigger = cleanupRetryTrigger;
            logger.Warning("Retrying a failed mounted cleanup before any further relationship work.");
            TransitionResult retry;
            automaticCleanupRetry = true;
            try { retry = Dismount(trigger); }
            finally { automaticCleanupRetry = false; }
            if (!MountedCleanupCompletionPolicy.IsComplete(retry, coordinator.State))
            {
                throw new InvalidOperationException("Mounted cleanup retry retained runtime residue: " +
                    string.Join(" | ", retry.Errors.ToArray()));
            }
        }

        public TransitionResult Shutdown()
        {
            if (disposed)
            {
                return new TransitionResult(true, coordinator.State, CleanupTrigger.ModDisabled, new string[0], false, false);
            }

            var result = Dismount(CleanupTrigger.ModDisabled);
            if (!MountedCleanupCompletionPolicy.IsWithoutResidue(result))
            {
                return result;
            }

            coordinator.Dispose();
            if (coordinator.State != RelationshipState.Disposed)
            {
                return new TransitionResult(false, coordinator.State, CleanupTrigger.ModDisabled,
                    new[] { "Coordinator could not enter Disposed without residue." }, false, false);
            }

            runtime.ClearPreparedPairWhenUnmounted();
            disposed = true;
            return new TransitionResult(true, coordinator.State, CleanupTrigger.ModDisabled, new string[0], false, false);
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            var result = Shutdown();
            if (!result.Succeeded)
            {
                throw new InvalidOperationException("Mounted relationship shutdown retained residue: " + string.Join(" | ", result.Errors.ToArray()));
            }
        }

        private TransitionResult Record(TransitionResult result)
        {
            LastTransition = result;
            LastResult = result.Succeeded
                ? "PASS: state=" + result.State + (result.Trigger.HasValue ? ", trigger=" + result.Trigger.Value : string.Empty)
                : "FAIL: state=" + result.State + ", errors=" + string.Join(" | ", result.Errors.ToArray());
            if (result.Succeeded)
            {
                logger.Info(LastResult);
            }
            else
            {
                logger.Warning(LastResult);
            }
            return result;
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(GameMountedRelationshipService));
            }
        }
    }
}
