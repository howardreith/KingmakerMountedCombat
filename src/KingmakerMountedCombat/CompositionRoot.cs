using System;
using System.Linq;
using System.Runtime.ExceptionServices;
using KingmakerMountedCombat.Diagnostics;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using KingmakerMountedCombat.Logging;
using UnityEngine;

namespace KingmakerMountedCombat
{
    internal sealed class CompositionRoot : IDisposable
    {
        private readonly IModLogger logger;
        private readonly RuntimeAutomationHost runtimeAutomation;
        private readonly RuntimeSaveAuthorization saveAuthorization;
        private readonly DiagnosticSettings settings;
        private readonly HorseCompanionBlueprintService horseCompanion;
        // The Cavalier class graph and its publication.
        private readonly CavalierClassService cavalierClass;
        private readonly BardingService barding;
        internal CavalierClassService CavalierClass => cavalierClass;
        // PR-4 round 12 (OWNER AMENDMENT revision 1): the repair-only maintenance surface drawn in the Unity Mod Manager window.
        internal void DrawMaintenanceGui() => horseCompanion?.DrawTripRepairGui();
        private readonly MountedWorldService world;
        private readonly GameMountedRelationshipService relationship;
        private readonly MountedLifecycleSubscriber lifecycle;
        private readonly NativeLifecycleDeliveryLedger lifecycleLedger;
        private readonly MountedPatchController patches;
        private readonly MountedPlayerActionController playerAction;
        private readonly NativeMountedControlService nativeControls;
        private readonly MountedPersistenceService persistence;
        private readonly MountedRemovalPreparation removal;
        private readonly MountedCombatController combat;
        private readonly MountedPairCommandScheduler pairedCommandScheduler;
        private readonly UnifiedMountedTurnCoordinator unifiedTurn;
        private readonly HorsePrimaryAttackAnimationAdapter horsePrimaryAttackAnimation;
        private readonly MountedAnimationAdapter animation;
        private readonly MountedDollRoomIkAdapter dollRoomIk;
        private readonly MovementTelemetryWriter movementTelemetry;
        private readonly MountedCombatDefenseService mountedCombatDefense;
        private readonly MountedRangedMovementService mountedRangedMovement;
        private readonly MountedChargeMountService mountedChargeMount;
        // Mounted Shield: the passive mount AC contribution and the Mounted Combat check addition (one calculation).
        private readonly MountedShieldService mountedShield;
        // Known issues Sprint 7 (U04): the mounted badge and the folded mount's tracker hover; presentation only.
        private readonly MountedPairPresentation pairPresentation;
        private readonly MountedRiderFallService riderFalls;
        private readonly MountedExplorationObserver explorationObserver;
        private readonly CompanionNameService companionNames;
        private readonly RidingDogTackService ridingDogTack;
        private readonly MountSaddleService mountSaddles;
        private readonly BardingAppearanceService bardingAppearance;
        private readonly RemovalPreparationShortcut removalShortcut;
        private bool disposed;
        // An update failure whose destructive cleanup was deferred because an
        // owned save was in flight; consumed by Update once that save settles.
        private bool failureCleanupPending;

        public CompositionRoot(IModLogger logger, string loadedModId)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            try
            {
                settings = new DiagnosticSettings();
                horseCompanion = new HorseCompanionBlueprintService(logger);
                cavalierClass = new CavalierClassService(logger, horseCompanion);
                barding = new BardingService(logger);
                var blueprintText = horseCompanion;
                companionNames = new CompanionNameService(key => blueprintText.Text(key), logger);
                ridingDogTack = new RidingDogTackService(logger);
                mountSaddles = new MountSaddleService(logger);
                bardingAppearance = new BardingAppearanceService(logger);
                world = new MountedWorldService(logger, settings);
                relationship = world.Primary.Relationship;
                combat = world.Primary.Combat;
                playerAction = world.Primary.PlayerActions;
                pairedCommandScheduler = world.Primary.Scheduler;
                horsePrimaryAttackAnimation = world.Primary.HorseAnimation;
                animation = world.Primary.Animation;
                dollRoomIk = world.Primary.DollRoomIk;
                unifiedTurn = world.UnifiedTurn;
                lifecycleLedger = new NativeLifecycleDeliveryLedger();
                saveAuthorization = new RuntimeSaveAuthorization();
                nativeControls = new NativeMountedControlService(relationship, playerAction, combat,
                    horseCompanion, settings, lifecycleLedger, logger);
                world.BindControls(nativeControls);
                persistence = new MountedPersistenceService(world, settings, logger);
                // MMR-06: the owner's confirmed saved-Horse Trip repair (PR-4 round 12) uses the same update-time write gate as Mounted
                // Shield's writes. No repair file is read or written.
                horseCompanion.InheritedFactRepairAllowed = () => MountedWorldWriteGate.Allows(IsEnabled, persistence.SaveSuspended,
                    persistence.AreaTransitionPending, persistence.CombatRestorationPending, persistence.ActiveSaveWorkerRunning, persistence.LoadInFlight);
                // The Cavalier bond's pet benefits write through the same gate from their fact callbacks.
                KingmakerMountedCombat.Integration.CavalierPetBenefit.WriteAllowed = horseCompanion.InheritedFactRepairAllowed;
                // So does a suit that is put on or taken off by the list.
                KingmakerMountedCombat.Integration.BardingEquipment.WriteAllowed = horseCompanion.InheritedFactRepairAllowed;
                world.ArchiveWorkerRunning = () => persistence.ActiveSaveWorkerRunning;
                world.AdmissionFenced = () => persistence.HasSaveAdmissionFence;
                explorationObserver = new MountedExplorationObserver(world, logger);
                riderFalls = new MountedRiderFallService(() => persistence.CombatRestorationPending || persistence.SaveSuspended || persistence.AreaTransitionPending, logger);
                lifecycle = new MountedLifecycleSubscriber(relationship, lifecycleLedger, combat, unifiedTurn, persistence, riderFalls);
                removal = new MountedRemovalPreparation(relationship, persistence, combat, horseCompanion, lifecycle.HandleModDisable, logger);
                removalShortcut = new RemovalPreparationShortcut(removal, new NativeTextDialog(), logger);
                var removalPreparation = removal;
                nativeControls.PersistentRowsSuppressed = () => removalPreparation.CleanupSaveInFlight;
                // Event-time writes follow the ordinary update gates; event-time removals only stay clear of an archive
                // worker serializing the live graphs and of an owned load replacing the world.
                mountedShield = new MountedShieldService(horseCompanion, world,
                    () => MountedWorldWriteGate.Allows(IsEnabled, persistence.SaveSuspended, persistence.AreaTransitionPending,
                        persistence.CombatRestorationPending, persistence.ActiveSaveWorkerRunning, persistence.LoadInFlight),
                    () => !persistence.ActiveSaveWorkerRunning && !persistence.LoadInFlight, logger);
                // Mounted Shield is selectable only while both its benefits can apply (services on, the service enabled).
                var shieldService = mountedShield;
                horseCompanion.MountedShieldServiceActive = () => IsEnabled && shieldService.Enabled;
                mountedCombatDefense = new MountedCombatDefenseService(horseCompanion, world, mountedShield, () => persistence.CombatRestorationPending, logger);
                mountedRangedMovement = new MountedRangedMovementService(horseCompanion, world, logger);
                mountedChargeMount = new MountedChargeMountService(logger);
                var badgeSource = horseCompanion;
                pairPresentation = new MountedPairPresentation(world, () => badgeSource.MountSaddleIcon, logger);
                world.BindPresentation(pairPresentation);
                patches = new MountedPatchController(relationship, playerAction, combat, unifiedTurn, nativeControls, persistence, animation, dollRoomIk, saveAuthorization, lifecycleLedger, logger, mountedCombatDefense, horseCompanion, pairPresentation);
                DivineMountCallLogic.IsMountedPairMember = actor => world.ForActor(actor) != null;
                DivineMountSmiteLogic.ReportLateRefusal = actor => world.ForActor(actor)?.Combat.ReportMountedSmiteRefusal(null, true);
                DivineMountSmiteLogic.IsMountedMount = actor => { var pair = world.ForActor(actor); return pair != null && pair.Relationship.State == RelationshipState.Mounted && pair.Relationship.Mount == actor; };
                runtimeAutomation = RuntimeAutomationHost.CreateFromCommandLine(
                    logger,
                    loadedModId,
                    () => relationship.State.ToString(),
                    () => settings.EnableUnsafeMovementExperiment,
                    saveAuthorization,
                    relationship,
                    lifecycle,
                    playerAction,
                    combat,
                    horseCompanion,
                    nativeControls,
                    persistence,
                    removal,
                    animation,
                    dollRoomIk,
                    settings,
                    Main.InvokeRegisteredToggleForAutomation,
                    DetachIntegrationForAutomation,
                    () => unifiedTurn.ActivationIdentity != null,
                    () => unifiedTurn.PartnerContext != null,
                    () => movementTelemetry);
                // The lab-only Cavalier publication scenarios (a guarded runtime request only) reach the class service here.
                if (runtimeAutomation != null) runtimeAutomation.CavalierClass = cavalierClass;
                nativeControls.RetiredPrimaryHelpersSelected = SelectsRetiredHelpers(runtimeAutomation);
                if (runtimeAutomation != null && !runtimeAutomation.IsManualReview)
                {
                    movementTelemetry = new MovementTelemetryWriter(
                        runtimeAutomation.Request,
                        relationship.Runtime,
                        () => relationship.State.ToString(),
                        () => runtimeAutomation.CurrentMovementRow,
                        settings.TelemetryIntervalSeconds);
                }
            }
            catch (Exception constructionException)
            {
                Exception rollbackException = null;
                try { movementTelemetry?.Dispose(); } catch (Exception exception) { rollbackException = exception; }
                try { runtimeAutomation?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { patches?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { mountedCombatDefense?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { mountedRangedMovement?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { mountedChargeMount?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { mountedShield?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { pairPresentation?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { riderFalls?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { bardingAppearance?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { mountSaddles?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { ridingDogTack?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { companionNames?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                KingmakerMountedCombat.Integration.BardingEquipment.WriteAllowed = null;
                try { barding?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { world?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { nativeControls?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { lifecycle?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                try { cavalierClass?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                KingmakerMountedCombat.Integration.CavalierPetBenefit.WriteAllowed = KingmakerMountedCombat.Integration.CavalierPetBenefit.Refuse;
                try { horseCompanion?.Dispose(); } catch (Exception exception) { rollbackException = rollbackException ?? exception; }
                if (rollbackException != null)
                {
                    throw new AggregateException("Composition-root construction and rollback both failed.", constructionException, rollbackException);
                }
                throw;
            }
        }

        // A native archive worker writes a few megabytes; this is generous for
        // that and still short enough that a stuck one cannot hang an unload.
        private const int TeardownDrainMilliseconds = 15000;
        private TeardownSteps teardownStepsInstance;
        private TeardownSteps teardownSteps => teardownStepsInstance ?? (teardownStepsInstance = new TeardownSteps(this));

        public bool IsEnabled { get; private set; }

        // Only an isolated automation process may detach KMC's gameplay and
        // persistence integration in place: services off, mounted cleanup run,
        // every Harmony guard removed. The run-scoped save isolation is a
        // separate Harmony owner and stays, so the process still cannot touch
        // human saves. The DLL itself remains loaded; this is "integration
        // absent", not "mod absent", and is reported as exactly that.
        internal bool DetachIntegrationForAutomation()
        {
            ThrowIfDisposed();
            if (!NativePersistenceIsolation.IsIsolated) return false;
            if (IsEnabled && !SetEnabled(false)) return false;
            patches.Dispose();
            // The persistence controller's LoadRoutine wrapper is gone with the
            // patches; the isolation keeps its own read-only load scope so the
            // engine's header update during the load stays swallowed, exactly
            // as in every isolated load. Run final94-p07-absent measured the
            // fail-closed commit guard refusing that update without this seam.
            NativePersistenceIsolation.InstallDetachedReadOnlyLoad();
            logger.Info("KMC gameplay and persistence integration detached for an isolated automation load; save isolation retained.");
            return !MountedPatchController.BridgeInstalled && NativePersistenceIsolation.DetachedReadOnlyLoadInstalled;
        }

        internal RuntimeSaveAuthorization SaveAuthorization => saveAuthorization;

        internal MountedLifecycleSubscriber Lifecycle => lifecycle;

        internal MountedPersistenceService Persistence => persistence;

        // PR-4 round 15 (R12-F1): the enable, successful-disable and failure-cleanup transitions are ServiceLifecycleSequence (moved there
        // unchanged); this root supplies its live services through LifecycleBoundary, the offline tests supply a substitute engine side.
        public bool SetEnabled(bool enabled)
        {
            ThrowIfDisposed();
            return enabled ? ServiceLifecycleSequence.Enable(lifecycleBoundary) : ServiceLifecycleSequence.Disable(lifecycleBoundary);
        }

        // The rest of the enable and successful-disable bodies, unchanged, run by ServiceLifecycleSequence after the repair action starts or stops.
        private void EnableRemainingServices()
        {
            CavalierChallengeService.Start(message => logger.Warning(message), () => cavalierClass.Graph);
            CavalierTacticianService.Start(message => logger.Info(message));
            mountedCombatDefense.Enabled = true;
            mountedRangedMovement.Enabled = true;
            mountedChargeMount.Enabled = true;
            mountedShield.Enable();
            horseCompanion.ResumeMountedShieldOffers();
            pairPresentation.Enabled = true;
            persistence.Enabled = true;
            nativeControls.SetEnabled(true);
            barding.Watch(true);
            bardingAppearance.Show(true);
            var overlayEnabled = settings.EnableDiagnosticOverlay ||
                (runtimeAutomation != null && runtimeAutomation.RequiresLegacyDiagnosticOverlay);
            playerAction.SetOverlayEnabled(overlayEnabled);
            logger.Info("Mounted combat services and native mounted abilities enabled; diagnostic overlay=" +
                overlayEnabled + ".");
        }

        private void DisableRemainingServices()
        {
            mountedCombatDefense.Enabled = false;
            mountedRangedMovement.Enabled = false;
            mountedChargeMount.Enabled = false;
            pairPresentation.Enabled = false;
            pairPresentation.ReleaseAtWorldBoundary("disabled");
            persistence.Enabled = false;
            persistence.ReleaseRetainedPendingReentry();
            nativeControls.SetEnabled(false);
            playerAction.SetOverlayEnabled(false);
            barding.Watch(false);
            // UMM calls no update of a mod that is switched off, so the drawn armor comes off here.
            bardingAppearance.Show(false);
            explorationObserver.Reset();
            Integration.MountedNativeRunScope.Reset();
            Integration.NativeCommandTerminalBranches.Reset();
            logger.Info("Mounted combat services disabled; native control facts and transient UI removed with no mounted state retained.");
        }

        private LifecycleBoundary lifecycleBoundaryInstance;
        private LifecycleBoundary lifecycleBoundary => lifecycleBoundaryInstance ?? (lifecycleBoundaryInstance = new LifecycleBoundary(this));

        private sealed class LifecycleBoundary : IServiceLifecycleBoundary
        {
            private readonly CompositionRoot root;
            internal LifecycleBoundary(CompositionRoot root) { this.root = root; }
            public bool IsEnabled { get => root.IsEnabled; set => root.IsEnabled = value; }
            public bool FailureCleanupPending { set => root.failureCleanupPending = value; }
            public bool EnableSelection() => root.horseCompanion.SetSelectionEnabled(true);
            public void StartRepair() => root.horseCompanion.OnServicesStarted();
            public void EnableServices() => root.EnableRemainingServices();
            // PR-6 composition (PR-2/PR-4 lifecycle composition record): the disable's first steps are PR-2's
            // MountedServiceTeardownSequence.BeginDisable (safe pre-drain, readiness, owned-load refusal, HandleModDisable), mapped to
            // the refusal kinds ServiceLifecycleSequence.Disable reports with PR-4's messages.
            public ServiceTeardownStart BeginTeardown()
            {
                // Keep the update that restores the action bars even between
                // the worker's release and the next removal poll.
                if (root.removal?.CleanupPending == true) return ServiceTeardownStart.RefusedSaveOrOwners;
                if (CavalierLevelSessions.Pending()) return ServiceTeardownStart.RefusedOpenLevel;
                switch (MountedServiceTeardownSequence.BeginDisable(root.teardownSteps))
                {
                    case MountedServiceTeardownSequence.Verdict.Ready: return ServiceTeardownStart.Ready;
                    case MountedServiceTeardownSequence.Verdict.RefusedSaveOrOwners: return ServiceTeardownStart.RefusedSaveOrOwners;
                    case MountedServiceTeardownSequence.Verdict.RefusedLoad: return ServiceTeardownStart.RefusedLoad;
                    default: return ServiceTeardownStart.RetainedResidue;
                }
            }
            public bool LoadInFlight => root.persistence.LoadInFlight;
            public bool ShieldEnabled => root.mountedShield.Enabled;
            public bool DisableShield(string reason) => root.mountedShield.Disable(reason);
            public void EnableShield() => root.mountedShield.Enable();
            // Disabling the services always withdraws the Cavalier first, whatever the Horse selection's answer: the class never stays
            // selectable after a disable or a session stop.
            public bool DisableSelection()
            {
                try { if (!root.cavalierClass.WithdrawPrivatePublication(out var cavalierError)) root.logger.Info(cavalierError); }
                catch (Exception exception) { try { root.logger.Exception("Cavalier private publication withdrawal", exception); } catch { } }
                // A publication that could not be withdrawn refuses the disable: the services stay as they were.
                if (root.cavalierClass.PrivatelyPublished)
                {
                    try { root.logger.Error("Mounted combat services stay enabled: the Cavalier class could not be withdrawn from the class list."); } catch { }
                    return false;
                }
                return root.horseCompanion.SetSelectionEnabled(false);
            }
            // Every stop (a disable, a session stop, an update-failure cleanup) withdraws the Cavalier's private publication.
            public void StopRepair()
            {
                // An update-failure cleanup ends here, without DisableServices: a charge effect that still lasts then costs the mount nothing more.
                root.mountedChargeMount.Enabled = false;
                try { if (!root.cavalierClass.WithdrawPrivatePublication(out var cavalierError)) root.logger.Info(cavalierError); }
                catch (Exception exception) { try { root.logger.Exception("Cavalier private publication withdrawal", exception); } catch { } }
                CavalierChallengeService.Stop(root.cavalierClass.Graph?.ChallengeMark);
                root.horseCompanion.OnServicesStopped();
            }
            public void DisableServices() => root.DisableRemainingServices();
            public void Error(string message) => root.logger.Error(message);
            public Exception[] VisitPairsForFailureCleanup(out int awaitingStickMovement)
            {
                var awaiting = 0;
                var errors = root.world.Visit(pair =>
                {
                    pair.Combat.Cancel("world update failure");
                    var cleanup = pair.Relationship.Dismount(CleanupTrigger.Exception);
                    // Ordinary updates are stopped only when every pair's cleanup left nothing behind; a retained obligation keeps them,
                    // and with them its recovery, running.
                    if (!MountedCleanupCompletionPolicy.IsWithoutResidue(cleanup))
                    {
                        if (pair.Relationship.LastCleanupHeldOnlyByStickMovement) awaiting++;
                        throw new InvalidOperationException("Update-failure cleanup retained mounted runtime residue.");
                    }
                });
                awaitingStickMovement = awaiting;
                return errors;
            }
            public void SuspendShieldOffers() => root.horseCompanion.SuspendMountedShieldOffers();
            public void ReleaseRetainedPendingReentry() => root.persistence.ReleaseRetainedPendingReentry();
            public void DropRetainedIntent(string reason) => root.persistence.DropRetainedIntent(reason);
        }

        // ATTACK-01: a historical diagnostic row drives the retired helpers by name; ordinary play and the
        // Sprint 4 ordinary-control rows never select them, nor do the public Cavalier runs, which play as a player does.
        private static bool SelectsRetiredHelpers(RuntimeAutomationHost automation) =>
            automation != null && !automation.IsManualReview &&
            automation.Request.Scenario != Diagnostics.RuntimeRequest.CavalierChallengeMountedScenario &&
            !Diagnostics.CavalierPublic.Is(automation.Request.Scenario) &&
            !Diagnostics.RuntimeRequest.IsCavalierStrike(automation.Request.Scenario) &&
            !Diagnostics.Phase3dHorseScenarioTranche.IsSprint4NaturalScenario(automation.Request.Scenario) &&
            !Diagnostics.Phase3dHorseScenarioTranche.IsSprint5SmallScenario(automation.Request.Scenario) &&
            !Diagnostics.Phase3dHorseScenarioTranche.IsSprint6FeatScenario(automation.Request.Scenario) &&
            !Diagnostics.Phase3dHorseScenarioTranche.IsSprint7ChargeScenario(automation.Request.Scenario) &&
            !Diagnostics.Phase3dHorseScenarioTranche.IsSprint8PaladinScenario(automation.Request.Scenario) &&
            !Diagnostics.Phase3dHorseScenarioTranche.IsFinalize2ControlsScenario(automation.Request.Scenario) &&
            !Diagnostics.Phase3dHorseScenarioTranche.IsFinalize3EconomyScenario(automation.Request.Scenario) &&
            automation.Request.Finalize2Controls != true;

        public void HandleUpdateFailure(Exception exception)
        {
            ThrowIfDisposed();
            if (GuardedCleanup != null) { HandleGuardedFailure(exception); return; }
            Exception first = null;
            try { runtimeAutomation?.Abort(exception); }
            catch (Exception abortException) { first = abortException; }

            if (runtimeAutomation != null && runtimeAutomation.IsSaveBackedFailurePending)
            {
                logger.Warning("Save-backed update failure is latched until the active Kingmaker loading pipeline stops; relationship cleanup and process completion remain deferred.");
                return;
            }

            // Update-failure cleanup is a full mounted cleanup over the exact live
            // graphs an owned archive worker may be serializing. While an owned
            // save is in flight it is latched, not skipped: persistence.Update
            // runs first in every frame and keeps draining, and the cleanup runs
            // on the first frame after the save settles.
            // The same for an owned load (supplemental review PN4-F1): the pair cleanup would dismount pairs, and release
            // Mounted Shield contributions, in the outgoing world. The retry below waits for the load to settle.
            if (persistence.SaveSuspended || persistence.LoadInFlight)
            {
                failureCleanupPending = true;
                logger.Warning("Update failure latched: an owned save or load is still in flight; mounted cleanup runs once it settles.");
                if (first != null)
                {
                    throw new InvalidOperationException("Runtime update failure could not be handled without residue.", first);
                }
                return;
            }

            try { PerformFailureCleanup(); }
            catch (Exception cleanupException)
            {
                first = first ?? cleanupException;
            }

            if (first != null)
            {
                throw new InvalidOperationException("Runtime update failure could not be handled without residue.", first);
            }
        }

        // ---- A failed update in a guarded run that drains its saves (GuardedFailureCleanup has the states). From the failure on, this replaces
        // the whole ordinary update: no service is taken up again, only what brings the save and the cleanup to their end, and then the host.
        private GuardedFailureCleanup GuardedCleanup => runtimeAutomation?.GuardedCleanup;

        private void HandleGuardedFailure(Exception exception)
        {
            GuardedCleanup.UpdateFailed();
            try { runtimeAutomation.Abort(exception); }
            catch (Exception abortException) { logger.Exception("The end of a failed guarded run", abortException); }
            StepGuardedCleanup();
        }

        private void UpdateFailedGuardedRun(float deltaTime)
        {
            Contained(persistence.Update);
            Contained(removal.Update);
            if (!GuardedCleanup.MayEnd)
            {
                // The retries of pair cleanup that the ordinary update makes ahead of its gates, under their guards.
                Contained(() => { if (!persistence.ActiveSaveWorkerRunning) world.Visit(pair => pair.Combat.UpdateChargeCleanup()); });
                Contained(() => { if (!persistence.ActiveSaveWorkerRunning) world.Visit(pair => pair.Relationship.RecoverContinuousDriveCleanup()); });
                Contained(() => MountedServiceTeardownSequence.RetryWhileDisabled(teardownSteps));
                StepGuardedCleanup();
            }
            runtimeAutomation.ObserveStartupPreHostEnd();
            runtimeAutomation.Update(deltaTime);
        }

        // What fails here as well goes into the run's result, once for each reason, and keeps nothing after it from its turn.
        private void Contained(Action update)
        {
            try { update(); }
            catch (Exception exception) { runtimeAutomation.Abort(exception); }
        }

        private void StepGuardedCleanup()
        {
            var saves = false;
            string held;
            try
            {
                saves = runtimeAutomation.WaitsForSave;
                held = persistence.SaveSuspended ? "an owned save is not over" : persistence.LoadInFlight ? "an owned load is not over" :
                    world.AnyContinuousDriveCleanupPending ? "a pair is still held by its stick movement" : null;
            }
            catch (Exception exception) { held = "not known whether it may run: " + exception.GetType().Name + ": " + exception.Message; }
            GuardedCleanup.Step(runtimeAutomation.Now, saves, held, PerformFailureCleanup);
        }

        private void PerformFailureCleanup() => ServiceLifecycleSequence.FailureCleanup(lifecycleBoundary);

        internal void ObserveStartupCallbackEntry() => runtimeAutomation?.ObserveStartupCallbackEntry();
        internal void ObserveStartupCallbackExit() => runtimeAutomation?.ObserveStartupCallbackExit();

        public void Update(float deltaTime)
        {
            var measurement = MountedRuntimeMeasurement.Current;
            if (measurement == null) { UpdateCore(deltaTime); return; }
            var started = measurement.BeginFrame();
            Exception failure = null;
            try { UpdateCore(deltaTime); }
            catch (Exception ex) { failure = ex; }
            try { measurement.EndNativeAllocationWindow(); }
            catch (Exception ex) { if (failure == null) failure = ex; }
            try { measurement.EndFrame(started); }
            catch (Exception ex) { if (failure == null) failure = ex; }
            if (failure != null) ExceptionDispatchInfo.Capture(failure).Throw();
        }

        private void UpdateCore(float deltaTime)
        {
            runtimeAutomation?.ObserveStartupPreHostStart();
            ThrowIfDisposed();
            if (GuardedCleanup != null && GuardedCleanup.State != GuardedCleanupState.NotNeeded) { UpdateFailedGuardedRun(deltaTime); return; }
            // Proper Flanking 2 compatibility: binds the mod when it loaded after this one (never throws).
            patches.PollOptionalIntegrations();
            horseCompanion.Update();
            cavalierClass.Update();
            barding.Update();
            persistence.Update();
            if (CavalierChallengeService.PendingLoad && !persistence.LoadInFlight && !persistence.ActiveSaveWorkerRunning &&
                !persistence.CombatRestorationPending && !Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance.IsLoadingInProcess)
                CavalierChallengeService.ResolveLoadedMarks();
            // Debt retries precede the ordinary disabled/save/area/restore update gates.
            if (!persistence.ActiveSaveWorkerRunning) world.Visit(pair => pair.Combat.UpdateChargeCleanup());
            // Known issues sprint 3 (review of 25cbdbe2): retained stick-movement cleanup is retried here too, so its
            // recovery does not depend on the ordinary pair update below, which stops when the services are disabled.
            if (!persistence.ActiveSaveWorkerRunning) world.Visit(pair => pair.Relationship.RecoverContinuousDriveCleanup());
            // PR #70 R12-F4 (round 14): the lifecycle-owned retry of outstanding owned pair cleanup once ordinary pair updates have stopped
            // (an update failure's PerformFailureCleanup or a refused disable leaves IsEnabled false, and the pair update below no longer runs
            // the controllers' per-frame drive). One bounded attempt per frame, never inside the save/load/area/restoration fences.
            // Round 15: MountedServiceTeardownSequence.RetryWhileDisabled (the same gates; executed offline by the harness).
            MountedServiceTeardownSequence.RetryWhileDisabled(teardownSteps);
            // Mounted Shield: stale mount contributions are removed here, ahead of the ordinary gates, so a changed shield,
            // feat or pair never keeps its bonus while a save, area transition or restoration suspends ordinary updates. New
            // contributions are written only by the ordinary pass below. Not while an archive worker serializes the live
            // graphs or an owned load replaces the world (the native save path has already released the contributions,
            // and the loaded world carries none).
            if (!persistence.ActiveSaveWorkerRunning && !persistence.LoadInFlight) mountedShield.Update(false);
            removal.Update();
            removalShortcut.Update();
            // A latched update-failure cleanup runs on the first frame after the
            // owned save that deferred it has settled, and after retained
            // stick-movement cleanup that held it back is established.
            if (failureCleanupPending && !persistence.SaveSuspended && !world.AnyContinuousDriveCleanupPending && !persistence.LoadInFlight)
            {
                failureCleanupPending = false;
                PerformFailureCleanup();
            }
            nativeControls.Update();
            mountedCombatDefense.Update();
            riderFalls.Update();
            companionNames.Update();
            mountSaddles.Update();
            // After the saddles: whether an animal is large enough for one decides where its armor is left open.
            bardingAppearance.Update();
            // Here and not above: the retries of outstanding cleanup come before anything asks whether the mod is switched on.
            barding.Watch(IsEnabled);
            runtimeAutomation?.ObserveStartupPreHostEnd();
            runtimeAutomation?.Update(deltaTime);
            if (runtimeAutomation != null && runtimeAutomation.IsSaveBackedFailurePending)
            {
                return;
            }
            if (runtimeAutomation == null || !runtimeAutomation.IsCompleted)
            {
                movementTelemetry?.Update(deltaTime);
            }
            if (!IsEnabled)
            {
                return;
            }

            // A guarded automation run takes its own private lease, so every earlier scenario still starts from the native class list. Only the
            // Sprint 08 runs see the offer itself, on their own isolated saves and under the launcher's lock (CavalierPublicOffer).
            if (CavalierClassService.OfferedInOrdinaryPlay && (runtimeAutomation == null || runtimeAutomation.IsManualReview || runtimeAutomation.AdmitsPublicOffer)) cavalierClass.Offer();
            if (CavalierOutfitPhoto.PhotoBuild) CavalierOutfitPhoto.Update(cavalierClass.Graph?.Class, logger);
            if (persistence.SaveSuspended || persistence.AreaTransitionPending || persistence.CombatRestorationPending) return;
            var phaseMeasurement = MountedRuntimeMeasurement.Current;
            var pairStarted = phaseMeasurement?.BeginPhase() ?? 0;
            try { world.UpdatePairs(); }
            finally { phaseMeasurement?.EndPairUpdate(pairStarted); }
            // The ordinary pass shares the removal pass's guards: no archive worker, no owned load replacing the world.
            if (!persistence.ActiveSaveWorkerRunning && !persistence.LoadInFlight) { mountedShield.Update(true); CavalierMoverSpeed.Reconcile(); }
            explorationObserver.Update();
            var turnStarted = phaseMeasurement?.BeginPhase() ?? 0;
            try { unifiedTurn.Update(); }
            finally { phaseMeasurement?.EndTurnUpdate(turnStarted); }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }
            if (removal?.CleanupPending == true)
                throw new InvalidOperationException("A cleanup save still owns the action bars. Retry unload after restoration.");
            if (CavalierLevelSessions.Pending())
                throw new InvalidOperationException("An open level-up holds a choice that needs Mounted Combat; complete or cancel that level, then unload.");
            // The Cavalier is withdrawn from the class list before anything is torn down; if it cannot be, the unload is refused and nothing
            // is disposed, so the withdrawal can be tried again.
            if (cavalierClass != null && cavalierClass.PrivatelyPublished)
            {
                for (var attempt = 0; attempt < 5 && cavalierClass.PrivatelyPublished; attempt++)
                {
                    try { cavalierClass.WithdrawPrivatePublication(out _); } catch (Exception exception) { logger.Exception("Cavalier withdrawal at unload", exception); }
                }
                if (cavalierClass.PrivatelyPublished)
                    throw new InvalidOperationException("The Cavalier class could not be withdrawn from the class list; the unload is refused until it is.");
            }

            // PR #70 R14-F5 (round 15): an owned load in flight refuses the unload FIRST: nothing waits, drains or cancels pair work while
            // the world is being replaced; the root, its hooks, observers, per-frame drain and outstanding obligations stay, and the throw
            // reaches Main.OnUnload, which reports false to UMM (a later unload request settles through the same sequence).
            // Unload is the one place a bounded wait for an owned archive worker is right: patches.Dispose removes the commit transpiler the
            // worker is still running through. The verdict is CONSUMED, never assumed. A wait that expires, or ownership that could not be
            // established, refuses the unload: nothing has been released, the root, its hooks and its per-frame drain stay intact. The
            // installed UMM honours a false OnUnload: ModEntry.Reload aborts before any cache, assembly or hook teardown (IL_007D brfalse
            // IL_0335). The order is the production sequence MountedServiceTeardownSequence.Unload (executed offline by the harness).
            switch (MountedServiceTeardownSequence.Unload(teardownSteps))
            {
                case MountedServiceTeardownSequence.Verdict.Ready:
                    break;
                case MountedServiceTeardownSequence.Verdict.RefusedLoad:
                    logger.Error("Unload refused: an owned load is replacing the world. Nothing was drained, cancelled, unpatched or " +
                        "cleaned up; retry once the area has finished loading.");
                    throw new InvalidOperationException("Composition root refuses to dispose while an owned load is in flight.");
                case MountedServiceTeardownSequence.Verdict.RefusedOwnedWorker:
                    logger.Error("Unload refused: an owned archive worker can still commit, or its ownership could not " +
                        "be established, within the bounded teardown wait. Nothing was unpatched or cleaned up; retry " +
                        "once the save settles.");
                    throw new InvalidOperationException(
                        "Composition root refuses to dispose while an owned archive worker can still commit.");
                case MountedServiceTeardownSequence.Verdict.RefusedContribution:
                    throw new InvalidOperationException("Composition root cannot dispose while a Mounted Shield contribution remains on a mount.");
                default:
                    throw new InvalidOperationException("Composition root cannot dispose while mounted cleanup residue remains.");
            }

            explorationObserver.Reset();
            Integration.MountedNativeRunScope.Reset();
            Integration.NativeCommandTerminalBranches.Reset();
            CavalierChallengeService.Stop(cavalierClass.Graph?.ChallengeMark);
            mountedCombatDefense.Dispose();
            mountedRangedMovement.Dispose();
            mountedChargeMount.Dispose();
            mountedShield.Dispose();
            pairPresentation.Dispose();
            riderFalls.Dispose();
            bardingAppearance.Dispose();
            mountSaddles.Dispose();
            ridingDogTack.Dispose();
            companionNames.Dispose();
            KingmakerMountedCombat.Integration.BardingEquipment.WriteAllowed = null;
            barding.Dispose();
            nativeControls.Dispose();
            lifecycle.Dispose();
            world.Dispose();
            cavalierClass.Dispose();
            // The fact callbacks no longer reach this root: an unbound gate refuses writes.
            KingmakerMountedCombat.Integration.CavalierPetBenefit.WriteAllowed = KingmakerMountedCombat.Integration.CavalierPetBenefit.Refuse;
            // The unload cannot retry a failed withdrawal: report it.
            if (cavalierClass.PrivatelyPublished) logger.Error("The Cavalier class could not be withdrawn at unload; restart the game.");
            horseCompanion.Dispose();
            IsEnabled = false;
            disposed = true;
            logger.Info("Composition root disposed; transient mounted references released.");
        }

        // PR #70 R12-F4 / R14-F5 (round 15): the services MountedServiceTeardownSequence orders, exactly as SetEnabled, UpdateCore and Dispose
        // called them before the extraction.
        private sealed class TeardownSteps : MountedServiceTeardownSequence.ISteps
        {
            private readonly CompositionRoot root;
            internal TeardownSteps(CompositionRoot root) { this.root = root; }
            public bool IsEnabled => root.IsEnabled;
            public bool SaveSuspended => root.persistence.SaveSuspended;
            public bool LoadInFlight => root.persistence.LoadInFlight;
            public bool ActiveSaveWorkerRunning => root.persistence.ActiveSaveWorkerRunning;
            public bool AreaTransitionPending => root.persistence.AreaTransitionPending;
            public bool CombatRestorationPending => root.persistence.CombatRestorationPending;
            public bool ChargeFenced => root.world.AnyChargeFenced;
            public bool TeardownOwnersReady => root.relationship.AllTeardownOwnersReady;
            public bool DrainOutstandingPairCleanup() => root.world.SettleOutstandingPairCleanup();
            public bool OwnedWorkerCanStillCommit() =>
                root.persistence.DrainForTeardown(TeardownDrainMilliseconds) == OwnedWorkerTeardownVerdict.Refused;
            public bool HandleModDisable() => root.lifecycle.HandleModDisable();
            public bool ReleaseForUnload() => root.mountedShield.Disable("unload");
            public void RemoveHooksAndServices()
            {
                root.movementTelemetry?.Dispose();
                root.runtimeAutomation?.Dispose();
                root.patches.Dispose();
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(CompositionRoot));
            }
        }
    }
}
