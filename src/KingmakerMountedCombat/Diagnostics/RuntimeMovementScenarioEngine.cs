using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using Kingmaker;
using Kingmaker.Controllers.Clicks.Handlers;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.Items;
using Kingmaker.UI.ActionBar;
using Kingmaker.UI.Group;
using Kingmaker.UI.Selection;
using Kingmaker.View;
using Kingmaker.View.MapObjects;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Integration;
using KingmakerMountedCombat.Logging;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using UnityEngine;

namespace KingmakerMountedCombat.Diagnostics
{
    /// <summary>
    /// Frame-driven, save-independent-in-process executor for the eight Phase 1
    /// movement rows. The containing harness owns fixture and Mods restoration;
    /// this type never invokes a save API and changes only movement, selection,
    /// pause, and the explicitly scoped mounted relationship. The Chunk 4 slope
    /// fixture also loads one exact native area with autosave disabled.
    /// </summary>
    internal sealed partial class RuntimeMovementScenarioEngine : IDisposable
    {
        // The host has a 300-second monotonic deadline and the launcher allows
        // another bounded exit/restoration window. Eight rows can legitimately
        // include several 12-second path legs, so keep a useful cleanup margin
        // without pre-empting the ordinary suite envelope.
        private const double SuiteTimeoutSeconds = 250.0d;
        private const double RowTimeoutSeconds = 42.0d;
        private const double PathProbeTimeoutSeconds = 4.0d;
        private const double DoorTraversalReadinessTimeoutSeconds = 4.0d;
        private const double MovementTimeoutSeconds = 12.0d;
        private const double StableWindowSeconds = 0.75d;
        private const double PauseObservationSeconds = 1.0d;
        private const float MinimumRadialDistance = 5.0f;
        private const float MaximumRadialDistance = 11.0f;
        private const float EndpointTolerance = 1.5f;
        private const float ReachTolerance = 1.25f;
        private const float StationaryTolerance = 0.15f;
        private const double ProgressClockHysteresis = 0.10d;
        private const double MaximumPostCorrectionRotationResidualDegrees = 0.10d;
        private const int MaximumOscillations = 2;
        private const int MaximumUnexpectedRepaths = 2;
        private const double PoseIdleObservationSeconds = 3.0d;
        private const double PresentationUiSettleSeconds = 0.75d;
        private const double EquipmentSettleSeconds = 0.85d;
        private const double MaximumPoseApplyMicroseconds = 2000.0d;
        private const double MaximumPoseAverageApplyMicroseconds = 500.0d;
        private const double MaximumPoseSegmentResidualWorldUnits = 0.001d;
        private const double MaximumPoseTargetResidualWorldUnits = 0.025d;
        private const double MaximumIdlePoseFrameDeltaWorldUnits = 0.15d;

        private static readonly string[] SuiteRows =
        {
            // Door selection is bounded to nearby geometry. Run its matched
            // unmounted control before any earlier row can move the fixture away
            // from the authored doorway.
            "mounted-pair-doorway",
            "mounted-pair-open-ground",
            "mounted-pair-stop-start",
            "mounted-pair-turns-and-corners",
            "mounted-pair-selection",
            "mounted-pair-party-formation",
            "mounted-pair-pause-unpause",
            "mounted-pair-destination-cancel"
        };

        private static readonly string[] PresentationRows =
        {
            // The doorway is fixture-local and is therefore exercised before
            // any prior presentation row can move the party away from it.
            "pose-doorway-formation",
            "pose-idle",
            "pose-walk-run",
            "pose-turn-stop",
            "pose-equipment-variants",
            "ui-selection-portrait-actionbar",
            "camera-follow-and-command-routing"
        };

        private static readonly HashSet<string> CaptureMilestones = new HashSet<string>(StringComparer.Ordinal)
        {
            "mounted-idle",
            "moving",
            "stopped",
            "restarted",
            "corner",
            "door-control",
            "door-mounted",
            "selection",
            "formation",
            "paused",
            "cancelled",
            "dismounted",
            "pose-idle",
            "pose-walk",
            "pose-run",
            "pose-turn",
            "pose-reversal",
            "pose-stop-motion",
            "pose-stopped",
            "pose-equipment",
            "ui-rider",
            "ui-mount-normalized",
            "ui-away",
            "ui-back",
            "camera-moving",
            "camera-away",
            "camera-back"
        };

        private static readonly JsonSerializerSettings EvidenceJsonSettings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Formatting = Formatting.None,
            MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
            PreserveReferencesHandling = PreserveReferencesHandling.None,
            ReferenceLoopHandling = ReferenceLoopHandling.Error,
            TypeNameHandling = TypeNameHandling.None
        };

        private readonly RuntimeRequest request;
        private readonly GameMountedRelationshipService relationship;
        private readonly MountedPlayerActionController playerAction;
        private readonly MountedCombatController combat;
        private readonly DiagnosticSettings settings;
        private readonly IModLogger logger;
        private readonly string evidenceRoot;
        private readonly List<RuntimeSubscenarioResult> results = new List<RuntimeSubscenarioResult>();
        private readonly List<string> errors = new List<string>();
        private readonly List<ScreenshotEvidence> screenshots = new List<ScreenshotEvidence>();
        private readonly List<string> captureErrors = new List<string>();
        private readonly Dictionary<string, int> captureCounts = new Dictionary<string, int>(StringComparer.Ordinal);
        private readonly MovementScreenshotCaptureCoordinator screenshotCapture;
        private readonly List<UnitEntityData> touchedUnits = new List<UnitEntityData>();
        private readonly Stopwatch suiteClock = new Stopwatch();
        private readonly Stopwatch rowClock = new Stopwatch();
        private readonly Stopwatch phaseClock = new Stopwatch();
        private readonly NavigationEndpointDistanceTracker navigationEndpointDistance =
            new NavigationEndpointDistanceTracker(ProgressClockHysteresis);

        private IReadOnlyList<string> selectedRows;
        private AssertionRecorder assertions;
        private SelectionSnapshot selectionSnapshot;
        private PairSnapshot pairSnapshot;
        private NonPairSnapshot nonPairSnapshot;
        private CleanupStateEvidence cleanupBefore;
        private CleanupStateEvidence cleanupAfter;
        private StreamWriter evidenceWriter;
        private UnitEntityData rider;
        private UnitEntityData mount;
        private UnitEntityData nonPairUnit;
        private string currentRow;
        private int rowIndex;
        private int rowPhase;
        private int frameNumber;
        private int cleanupFrame;
        private long evidenceSequence;
        private EngineStep step;
        private bool originalUnsafeMovementSetting;
        private bool originalPairedActivationSetting;
        private bool settingLeaseOwned;
        private bool originalPause;
        private bool pauseLeaseOwned;
        private bool started;
        private bool completed;
        private bool disposed;
        private bool fatalResidue;
        private bool abortAfterVerifiedCleanup;
        private bool abortAfterExternalCombatCleanup;
        private bool selectionRestoredAtCleanupBoundary;
        private MovementNavigationBoundaryAction navigationBoundaryAction;
        private CleanupTrigger pendingCleanupTrigger;
        private string cleanupResult;
        private bool cleanupAttemptSucceeded;
        private bool cleanupResidual;

        private readonly List<Vector3> probeCandidates = new List<Vector3>();
        private readonly List<string> probeRejections = new List<string>();
        private readonly StopEarlyCaptureBoundary stopEarlyCaptureBoundary = new StopEarlyCaptureBoundary();
        private int probeIndex;
        private int probeGeneration;
        private bool probePending;
        private bool probeCallbackReady;
        private bool probeCallbackAccepted;
        private string probeCallbackReason;
        private Vector3 probeRequested;
        private Vector3 probeEndpoint;
        private double probePathLength;
        private Func<Vector3, bool> probeDirectionFilter;
        private bool probeDoorStrict;

        private NavigationMode navigationMode;
        private NavigationStage navigationStage;
        private Vector3 navigationDestination;
        private Vector3 navigationStart;
        private Vector3 navigationStablePosition;
        private object navigationCommand;
        private object navigationPath;
        private int navigationPathFirstObservedFrame;
        private double navigationStartedAt;
        private double navigationStableStartedAt;
        private double navigationPreviousDistance;
        private double navigationMovedDistance;
        private double navigationMaximumStationaryDrift;
        private double navigationMaximumStuckSeconds;
        private int navigationAwayFrameRun;
        private bool navigationWasApproaching;
        private int navigationOscillations;
        private int navigationRepaths;
        private int navigationUnattributedRepaths;
        private int navigationCommandReplacements;
        private int navigationSelectionLosses;
        private bool navigationMovingCaptureTaken;
        private bool navigationPauseRequested;
        private double navigationPauseStartedAt;
        private Vector3 navigationPausePosition;
        private double navigationPauseDrift;
        private object nonPairCommand;
        private Vector3 nonPairStart;
        private Vector3 nonPairTarget;
        private double nonPairMovedDistance;
        private double nonPairBestTargetDistance;
        private double nonPairFinalTargetDistance;
        private double mountFinalTargetDistance;
        private double minimumPairNonPairSeparation;
        private double requiredPairNonPairSeparation;
        private Dictionary<UnitEntityData, object> uninvolvedCommands;

        private double rowMaximumPreCorrectionResidual;
        private double rowMaximumInitialConfigurationResidual;
        private double rowMaximumUpdatePreCorrectionResidual;
        private double rowMaximumLateUpdatePreCorrectionResidual;
        private double rowMaximumUpdatePreCorrectionRotation;
        private double rowMaximumLateUpdatePreCorrectionRotation;
        private double rowMaximumPostCorrectionResidual;
        private double rowMaximumPostCorrectionRotation;
        private double rowMaximumRawCurrentPositionResidual;
        private double rowMaximumUpdateRawCurrentPositionResidual;
        private double rowMaximumLateUpdateRawCurrentPositionResidual;
        private double rowMaximumViewCurrentPositionResidual;
        private double rowMaximumEntityRawCurrentPositionResidual;
        private double rowMaximumEntityPreviousAuthoritativePositionResidual;
        private double rowMaximumEntityPhaseAdjustedPositionResidual;
        private double rowMaximumAuthoritativePositionDelta;
        private double rowMaximumEntityRawPositionLagExcess;
        private long rowPositionPhaseLagObservedCount;
        private long rowPositionPhaseLagPermittedCount;
        private long rowPositionPhaseLagSameFrameUpdateReferenceCount;
        private long rowPositionPhaseLagEligibleReferenceCount;
        private long rowPositionPhaseLagViolationCount;
        private long rowPositionPhaseLagRecoveryRequiredCount;
        private long rowPositionPhaseLagRecoveryUpdateCount;
        private long rowPositionPhaseLagRecoverySatisfiedCount;
        private long rowPositionPhaseLagRecoveryRequiredEffectiveCount;
        private long rowPositionPhaseLagRecoveryUpdateOrBoundaryEffectiveCount;
        private long rowPositionPhaseLagRecoverySatisfiedEffectiveCount;
        private long rowPositionPhaseLagRecoveryViolationCount;
        private long rowStationaryPositionCorrectionViolationCount;
        private long rowOutstandingPositionPhaseLagRecoveryCount;
        private long rowMaximumConsecutiveUnrecoveredPositionPhaseLagCount;
        private double rowMaximumViewCurrentYawResidual;
        private double rowMaximumFullViewCurrentRotationResidual;
        private double rowMaximumMountEntityRootYawResidual;
        private double rowMaximumEntityRawCurrentYawResidual;
        private double rowMaximumEntityPreviousAuthoritativeYawResidual;
        private double rowMaximumEntityPhaseAdjustedYawResidual;
        private double rowMaximumAuthoritativeYawDelta;
        private double rowMaximumEntityRawLagExcess;
        private long rowPhaseLagObservedCount;
        private long rowPhaseLagPermittedCount;
        private long rowPhaseLagSameFrameUpdateReferenceCount;
        private long rowPhaseLagEligibleReferenceCount;
        private long rowPhaseLagViolationCount;
        private long rowPhaseLagRecoveryRequiredCount;
        private long rowPhaseLagRecoveryUpdateCount;
        private long rowPhaseLagRecoverySatisfiedCount;
        private long rowPhaseLagRecoveryRequiredEffectiveCount;
        private long rowPhaseLagRecoveryUpdateOrBoundaryEffectiveCount;
        private long rowPhaseLagRecoverySatisfiedEffectiveCount;
        private long rowPhaseLagRecoveryViolationCount;
        private long rowStationaryYawCorrectionViolationCount;
        private long rowOutstandingPhaseLagRecoveryCount;
        private long rowMaximumConsecutiveUnrecoveredPhaseLagCount;
        private long rowStationaryBoundaryClosureAttemptCount;
        private long rowStationaryBoundaryClosureSucceededCount;
        private long rowStationaryBoundaryClosureFailedCount;
        private long rowYawPhaseLagStationaryBoundaryClosureCount;
        private long rowPositionPhaseLagStationaryBoundaryClosureCount;
        private bool finalSynchronizationSnapshotCaptured;
        private long finalSynchronizationSnapshotFrame;
        private long finalSynchronizationAgentFrame;
        private long finalSynchronizationSampleCount;
        private long finalSynchronizationOutstandingRecoveryCount;
        private long finalSynchronizationOutstandingPositionRecoveryCount;
        private bool finalSynchronizationQualificationPassed;
        private double finalSynchronizationBoundaryPositionResidual;
        private double finalSynchronizationBoundaryFullViewRotationResidual;
        private double finalSynchronizationBoundaryViewYawResidual;
        private double finalSynchronizationBoundaryEntityCurrentYawResidual;
        private double finalSynchronizationBoundaryMountEntityRootYawResidual;
        private double finalSynchronizationBoundaryViewPositionResidual;
        private double finalSynchronizationBoundaryEntityPositionResidual;
        private double finalSynchronizationBoundaryAuthoritativePositionAdvance;
        private double finalSynchronizationBoundaryAuthoritativeYawAdvance;
        private bool finalSynchronizationBoundaryMovementCommandAbsent;
        private bool finalSynchronizationBoundaryWantsToMove;
        private bool finalSynchronizationBoundaryIsReallyMoving;
        private bool finalSynchronizationBoundaryClosureAttempted;
        private bool finalSynchronizationBoundaryClosureSucceeded;
        private string finalSynchronizationBoundaryClosureReason;
        private long finalSynchronizationBoundaryYawPendingBefore;
        private long finalSynchronizationBoundaryPositionPendingBefore;
        private long finalSynchronizationBoundaryYawClosedCount;
        private long finalSynchronizationBoundaryPositionClosedCount;
        private long finalSynchronizationBoundaryYawPendingAfter;
        private long finalSynchronizationBoundaryPositionPendingAfter;
        private bool cleanupMovementStoppedBeforeFinalSynchronization;
        private double rowMaximumStationaryDrift;
        private double rowMaximumStuckSeconds;
        private int rowOscillations;
        private int rowUnexpectedRepaths;
        private int rowUnattributedRepaths;
        private int rowCommandReplacements;
        private int rowSelectionLosses;
        private int rowWaypointCount;
        private int rowEndpointQualifiedWaypointCount;
        private double rowMaximumCompletedLegFinalTargetDistance;
        private double rowMaximumCompletedLegBestTargetDistance;
        private double rowMaximumTurnDegrees;
        private int rowNonPairInterferenceCount;
        private long rowSynchronizationObservationCount;
        private long rowUpdateSampleCount;
        private long rowLateUpdateSampleCount;
        private long rowUpdateCorrectionCount;
        private long rowLateUpdateCorrectionCount;
        private bool rowSynchronizationFailureRecorded;
        private bool rowUnmountedDoorControlPassed;
        private bool rowDoorApproachSkipped;
        private int rowStopCommandIssuedCount;
        private bool rowRestartCompleted;
        private bool rowSelectionMountNormalized;
        private bool rowSelectionSwitchedAway;
        private bool rowSelectionSwitchedBack;
        private bool rowFormationSelectionNormalized;
        private bool rowPauseEntered;
        private double rowPauseObservationSeconds;
        private double rowPauseMaximumDrift;
        private bool rowPauseExited;
        private bool rowDestinationCancelCommandAbsent;
        private bool rowDestinationCancelRelationshipPreserved;
        private long rowPoseObservationCount;
        private long rowPoseHealthyObservationCount;
        private long rowPoseFrameAppliedObservationCount;
        private long rowPoseApplicationFrameCount;
        private long rowPoseFootTargetClampCount;
        private double rowPoseMaximumFootTargetResidual;
        private double rowPoseMaximumKneeTargetResidual;
        private double rowPoseMaximumSegmentLengthResidual;
        private double rowPoseMaximumApplyMicroseconds;
        private double rowPoseAverageApplyMicroseconds;
        private double rowPoseMaximumPelvisLocalFrameDelta;
        private double rowPoseMaximumLeftFootLocalFrameDelta;
        private double rowPoseMaximumRightFootLocalFrameDelta;
        private Vector3 previousPosePelvisLocal;
        private Vector3 previousPoseLeftFootLocal;
        private Vector3 previousPoseRightFootLocal;
        private bool previousPoseSampleAvailable;
        private string rowPoseProfileId;
        private string rowPoseBoneInventory;
        private string rowPoseFailure;
        private int rowPoseMaximumComponentCount;
        private int rowPoseMaximumBoneCount;
        private double rowWalkMaximumSpeed;
        private double rowRunMaximumSpeed;
        private int rowWalkMovingSampleCount;
        private int rowRunMovingSampleCount;
        private float? originalMountMaxSpeedOverride;
        private float originalMountEffectiveMaxSpeed;
        private bool mountSpeedLeaseOwned;
        private int originalEquipmentSetIndex;
        private bool equipmentSetLeaseOwned;
        private int[] equipmentSetIndices;
        private int equipmentSetCursor;
        private readonly List<EquipmentSetEvidence> equipmentSets = new List<EquipmentSetEvidence>();
        private readonly List<UiOwnershipEvidence> uiObservations = new List<UiOwnershipEvidence>();
        private CameraFollowerSnapshot cameraFollowerSnapshot;
        private bool cameraFollowerLeaseOwned;
        private UnitEntityData cameraExpectedUnit;
        private int rowCameraObservationCount;
        private int rowCameraTotalObservationCount;
        private double rowCameraMinimumTargetResidual;
        private double rowCameraMaximumTargetResidual;
        private double rowCameraFinalTargetResidual;
        private double rowCameraMinimumRigResidual;
        private double rowCameraMaximumRigResidual;
        private bool rowCameraFollowAccepted;
        private bool rowCameraAwayObserved;
        private bool rowCameraBackObserved;
        private long rowOverlayRepaintCountBefore;
        private long rowOverlayRepaintCountAfter;
        private PresentationOverlayEvidence rowOverlayEvidence;
        private bool rowUiRiderPortraitSelected;
        private bool rowUiRiderSelectionCircleSelected;
        private bool rowUiRiderActionBarOwned;
        private bool rowUiMountNormalized;
        private bool rowUiAwayOwned;
        private bool rowUiBackOwned;
        private bool rowUiOverlayRendered;
        private string rowUiObservationFailure;
        private Vector3 previousLegDirection;
        private StandardDoor selectedDoor;
        private Vector3 doorNearPoint;
        private Vector3 doorFarPoint;
        private Vector3 doorInteractionRiderStart;
        private Vector3 doorInteractionMountStart;
        private bool rowMountedAtLeastOnce;
        private bool distanceDoorFixtureLeaseCaptured;
        private bool distanceDoorFixtureOriginalOpen;
        private bool distanceDoorFixtureOriginalEnabled;
        private bool distanceDoorFixtureDisableOnOpen;
        private bool distanceDoorFixtureTemporaryEnableUsed;
        private bool distanceDoorFixtureRestored;
        private Pathfinding.NavmeshCut distanceDoorNavmeshCut;
        private bool distanceDoorDisableNavmeshCutWhenOpen;
        private bool? distanceDoorInitialCutRequiresUpdate;
        private bool distanceDoorFinalCutRequiresUpdate;
        private bool distanceDoorTraversalReadinessQualified;
        private int distanceDoorTraversalReadinessObservationCount;
        private double distanceDoorTraversalReadinessStartedAt;
        private double distanceDoorTraversalReadinessElapsedSeconds;

        public RuntimeMovementScenarioEngine(
            RuntimeRequest request,
            GameMountedRelationshipService relationship,
            MountedPlayerActionController playerAction,
            MountedCombatController combat,
            DiagnosticSettings settings,
            IModLogger logger,
            string evidenceRoot)
        {
            this.request = request ?? throw new ArgumentNullException(nameof(request));
            this.relationship = relationship ?? throw new ArgumentNullException(nameof(relationship));
            this.playerAction = playerAction ?? throw new ArgumentNullException(nameof(playerAction));
            this.combat = combat ?? throw new ArgumentNullException(nameof(combat));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            if (string.IsNullOrWhiteSpace(evidenceRoot))
            {
                throw new ArgumentException("Movement evidence root is required.", nameof(evidenceRoot));
            }
            this.evidenceRoot = Path.GetFullPath(evidenceRoot);
            screenshotCapture = new MovementScreenshotCaptureCoordinator(CommitScreenshot, RecordScreenshotFailure, logger);
        }

        public bool IsCompleted => completed;

        public IReadOnlyList<RuntimeSubscenarioResult> Results => results;

        public IReadOnlyList<string> Errors => errors;

        internal string CurrentRow => currentRow;

        internal static bool SupportsScenario(string scenario)
        {
            return SelectRows(scenario) != null;
        }

        public void Start()
        {
            ThrowIfDisposed();
            if (started)
            {
                throw new InvalidOperationException("Movement scenario engine has already started.");
            }

            selectedRows = SelectRows(request.Scenario);
            started = true;
            if (selectedRows == null)
            {
                errors.Add("Scenario is not movement-suite or an exact Phase 1 movement row: " + request.Scenario + ".");
                completed = true;
                return;
            }

            if (!Directory.Exists(evidenceRoot))
            {
                throw new DirectoryNotFoundException("Harness-owned evidence root does not exist: " + evidenceRoot);
            }

            var evidencePath = Path.Combine(evidenceRoot, "movement-scenario-evidence.jsonl");
            evidenceWriter = new StreamWriter(new FileStream(evidencePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read), new System.Text.UTF8Encoding(false));
            originalUnsafeMovementSetting = settings.EnableUnsafeMovementExperiment;
            originalPairedActivationSetting = settings.EnablePairedActivation;
            if ((request.Scenario == "mounted-pair-party-formation" || IsChunk4Traversal) && !combat.TryConfigurePairedActivation(true))
                throw new InvalidOperationException("Paired developer configuration was rejected before party fixture setup.");
            settings.EnableUnsafeMovementExperiment = true;
            settingLeaseOwned = true;
            if ((request.Scenario == "mounted-pair-party-formation" || IsChunk4Traversal))
            {
                if (settings.EnableUnifiedMountedTurn || settings.EnablePairedCommandScheduler ||
                    settings.EnableDiagnosticOverlay || playerAction.OverlayPresent)
                    throw new InvalidOperationException("Final party regression requires the sole paired activation authority and native controls.");
                logger.Info("Paired regression configuration: EnablePairedActivation=true; EnableUnifiedMountedTurn=false; EnablePairedCommandScheduler=false; EnableDiagnosticOverlay=false; overlayPresent=false.");
            }
            suiteClock.Start();
            step = EngineStep.BeginRow;
            logger.Info("Movement runtime engine started for " + request.Scenario + ".");
        }

        public void Update()
        {
            ThrowIfDisposed();
            if (!started)
            {
                throw new InvalidOperationException("Movement scenario engine must be started before Update.");
            }
            if (completed)
            {
                return;
            }

            frameNumber++;
            try
            {
                screenshotCapture.Pump(frameNumber);
                if (suiteClock.Elapsed.TotalSeconds > SuiteTimeoutSeconds && !abortAfterVerifiedCleanup)
                {
                    const string timeoutMessage = "Movement suite exceeded its bounded monotonic deadline.";
                    if (currentRow == null)
                    {
                        CompleteRemainingAsNotRun(timeoutMessage);
                        Complete();
                        return;
                    }

                    FailCurrent(timeoutMessage);
                    abortAfterVerifiedCleanup = true;
                    if (step == EngineStep.BeginRow || step == EngineStep.ExecuteRow)
                    {
                        BeginCleanup(CleanupTrigger.Exception);
                        return;
                    }
                }
                if (currentRow != null && rowClock.Elapsed.TotalSeconds > RowTimeoutSeconds && step == EngineStep.ExecuteRow)
                {
                    FailCurrent("Movement row exceeded its " + RowTimeoutSeconds.ToString("0", CultureInfo.InvariantCulture) + " second monotonic deadline.");
                    BeginCleanup(CleanupTrigger.Exception);
                    return;
                }

                switch (step)
                {
                    case EngineStep.BeginRow:
                        BeginRow();
                        break;
                    case EngineStep.PrepareSlopeLocation:
                        AdvanceSlopeLocation();
                        break;
                    case EngineStep.ExecuteRow:
                        AdvanceCurrentRow();
                        break;
                    case EngineStep.AwaitPreCleanupCaptures:
                        ContinueCleanupAfterCaptures();
                        break;
                    case EngineStep.AwaitCleanupFrame:
                        VerifyCleanupAndFinishRow();
                        break;
                    case EngineStep.AwaitFinalCaptures:
                        FinishRowAfterCaptures();
                        break;
                    default:
                        throw new InvalidOperationException("Unexpected movement engine step: " + step + ".");
                }
            }
            catch (Exception exception)
            {
                logger.Exception("Movement runtime row threw", exception);
                FailCurrent(exception.GetType().Name + ": " + exception.Message);
                BeginCleanup(CleanupTrigger.Exception);
            }
        }

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            try
            {
                screenshotCapture.Dispose();
                StopTouchedMovement();
                RestoreDistanceDoorFixtureLease();
                RestorePresentationTestLeases();
                BestEffortDismount(CleanupTrigger.ProcessTeardown);
                RestorePause();
                RestoreSelection();
            }
            catch (Exception exception)
            {
                errors.Add("Movement-engine dispose cleanup threw " + exception.GetType().Name + ": " + exception.Message);
                logger.Exception("Movement runtime dispose cleanup threw", exception);
            }
            finally
            {
                CloseEvidenceWriter();
                RestoreSettings();
                suiteClock.Stop();
                rowClock.Stop();
                phaseClock.Stop();
                disposed = true;
            }
        }

        private void BeginRow()
        {
            if (rowIndex >= selectedRows.Count)
            {
                Complete();
                return;
            }

            currentRow = selectedRows[rowIndex];
            assertions = new AssertionRecorder();
            selectionSnapshot = SelectionSnapshot.Capture();
            originalPause = Game.Instance != null && Game.Instance.IsPaused;
            pauseLeaseOwned = true;
            pairSnapshot = null;
            nonPairSnapshot = null;
            cleanupBefore = null;
            cleanupAfter = null;
            cleanupResult = null;
            cleanupAttemptSucceeded = false;
            cleanupResidual = false;
            abortAfterExternalCombatCleanup = false;
            selectionRestoredAtCleanupBoundary = false;
            navigationBoundaryAction = MovementNavigationBoundaryAction.Continue;
            rider = null;
            mount = null;
            nonPairUnit = null;
            touchedUnits.Clear();
            screenshots.Clear();
            captureErrors.Clear();
            captureCounts.Clear();
            if (screenshotCapture.PendingCount != 0)
            {
                throw new InvalidOperationException("A prior movement row retained pending screenshot work.");
            }
            ResetRowMetrics();
            ResetNavigationMetrics();
            ResetPathProbe();
            navigationStage = NavigationStage.None;
            rowPhase = 0;
            rowClock.Restart();
            phaseClock.Restart();

            assertions.Check(Game.Instance != null && !Game.Instance.Player.IsInCombat,
                "Party remained out of combat.",
                "Movement row cannot run while the party is in combat.");
            assertions.Check(relationship.State == RelationshipState.Unmounted,
                "Relationship began Unmounted.",
                "Relationship began in " + relationship.State + " rather than Unmounted.");
            if (assertions.FailureCount != 0)
            {
                BeginCleanup(CleanupTrigger.Exception);
                return;
            }

            if (currentRow == Chunk4SlopeRow)
            {
                step = EngineStep.PrepareSlopeLocation;
                AdvanceSlopeLocation();
                return;
            }
            BeginPreparedMovementRow();
        }

        private void BeginPreparedMovementRow()
        {
            string pairError;
            if (!relationship.TryResolveAutomationPair(out rider, out mount, out pairError))
            {
                assertions.Fail("Exact automation pair did not resolve: " + (pairError ?? "unknown error"));
                BeginCleanup(CleanupTrigger.Exception);
                return;
            }

            pairSnapshot = PairSnapshot.Capture(rider, mount);
            assertions.Check(pairSnapshot != null,
                "Exact rider/mount stock state was captured.",
                "Exact rider/mount stock state could not be captured.");
            if (pairSnapshot == null)
            {
                BeginCleanup(CleanupTrigger.Exception);
                return;
            }

            rowOverlayRepaintCountBefore = playerAction.OverlayRepaintCount;
            if (string.Equals(currentRow, "camera-follow-and-command-routing", StringComparison.Ordinal))
            {
                string cameraSnapshotError;
                cameraFollowerSnapshot = CameraFollowerSnapshot.TryCapture(Game.Instance, out cameraSnapshotError);
                assertions.Check(cameraFollowerSnapshot != null,
                    "Exact native camera-follower state was captured for bounded restoration.",
                    "Native camera-follower state could not be captured: " + (cameraSnapshotError ?? "unknown error"));
                if (cameraFollowerSnapshot == null)
                {
                    BeginCleanup(CleanupTrigger.Exception);
                    return;
                }
                cameraFollowerLeaseOwned = true;
            }

            if (!IsDoorwayPresentationRow(currentRow))
            {
                if (!MountPair())
                {
                    BeginCleanup(CleanupTrigger.Exception);
                    return;
                }
                SelectOnly(rider);
                CaptureMilestone("mounted-idle");
            }

            step = EngineStep.ExecuteRow;
            logger.Info("Movement runtime row started: " + currentRow + ".");
        }

        private void AdvanceCurrentRow()
        {
            if (relationship.State == RelationshipState.Mounted)
            {
                relationship.ValidateActivePair();
                if (relationship.State != RelationshipState.Mounted)
                {
                    FailCurrent("Mounted relationship invalidated during movement; last result: " + relationship.LastResult);
                    BeginCleanup(CleanupTrigger.Exception);
                    return;
                }
                ObserveSynchronization();
                ObservePose();
            }

            if (currentRow == Chunk4SlopeRow) { AdvanceChunk4Slope(); return; }
            if (string.Equals(currentRow, "mounted-pair-open-ground", StringComparison.Ordinal))
            {
                AdvanceOpenGround();
            }
            else if (string.Equals(currentRow, "mounted-pair-stop-start", StringComparison.Ordinal))
            {
                AdvanceStopStart();
            }
            else if (string.Equals(currentRow, "mounted-pair-turns-and-corners", StringComparison.Ordinal))
            {
                AdvanceTurnsAndCorners();
            }
            else if (string.Equals(currentRow, "mounted-pair-doorway", StringComparison.Ordinal))
            {
                AdvanceDoorway();
            }
            else if (string.Equals(currentRow, "mounted-distance-door-interaction", StringComparison.Ordinal))
            {
                AdvanceDistanceDoorInteraction();
            }
            else if (string.Equals(currentRow, "mounted-pair-selection", StringComparison.Ordinal))
            {
                AdvanceSelection();
            }
            else if (string.Equals(currentRow, "mounted-pair-party-formation", StringComparison.Ordinal))
            {
                AdvanceFormation();
            }
            else if (string.Equals(currentRow, "mounted-pair-pause-unpause", StringComparison.Ordinal))
            {
                AdvancePauseUnpause();
            }
            else if (string.Equals(currentRow, "mounted-pair-destination-cancel", StringComparison.Ordinal))
            {
                AdvanceDestinationCancel();
            }
            else if (string.Equals(currentRow, "pose-idle", StringComparison.Ordinal))
            {
                AdvancePoseIdle();
            }
            else if (string.Equals(currentRow, "pose-walk-run", StringComparison.Ordinal))
            {
                AdvancePoseWalkRun();
            }
            else if (string.Equals(currentRow, "pose-turn-stop", StringComparison.Ordinal))
            {
                AdvancePoseTurnStop();
            }
            else if (string.Equals(currentRow, "pose-doorway-formation", StringComparison.Ordinal))
            {
                AdvancePoseDoorwayFormation();
            }
            else if (string.Equals(currentRow, "pose-equipment-variants", StringComparison.Ordinal))
            {
                AdvancePoseEquipmentVariants();
            }
            else if (string.Equals(currentRow, "ui-selection-portrait-actionbar", StringComparison.Ordinal))
            {
                AdvanceUiSelectionPortraitActionBar();
            }
            else if (string.Equals(currentRow, "camera-follow-and-command-routing", StringComparison.Ordinal))
            {
                AdvanceCameraFollowAndCommandRouting();
            }
            else
            {
                FailCurrent("Unsupported movement row reached execution: " + currentRow + ".");
                BeginCleanup(CleanupTrigger.Exception);
            }
        }

        private void AdvanceOpenGround()
        {
            if (rowPhase == 0)
            {
                BeginRadialNavigation(NavigationMode.Normal, null, "moving");
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1 && PollNavigation())
            {
                CaptureMilestone("stopped");
                AssertRowMovementQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvanceStopStart()
        {
            if (rowPhase == 0)
            {
                BeginRadialNavigation(NavigationMode.StopEarly, null, "moving");
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1 && PollNavigation())
            {
                assertions.Check(navigationMovedDistance >= 0.75d,
                    "Mount moved before the routed stop command.",
                    "Mount did not make measurable progress before the routed stop command.");
                CaptureMilestone("stopped");
                var firstDirection = PlanarDirection(navigationStart, navigationDestination);
                BeginRadialNavigation(NavigationMode.Normal, candidate => Vector3.Dot(firstDirection, PlanarDirection(mount.Position, candidate)) < 0.35f, "restarted");
                rowPhase = 2;
                return;
            }
            if (rowPhase == 2 && PollNavigation())
            {
                rowRestartCompleted = navigationMovedDistance >= 1.0d;
                assertions.Check(rowRestartCompleted,
                    "Mount restarted and progressed after stop.",
                    "Mount did not restart after stop.");
                AssertRowMovementQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvanceTurnsAndCorners()
        {
            if (rowPhase == 0)
            {
                BeginRadialNavigation(NavigationMode.Normal, null, "moving", true);
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1 && PollNavigation())
            {
                previousLegDirection = PlanarDirection(navigationStart, navigationDestination);
                BeginRadialNavigation(NavigationMode.Normal, candidate =>
                {
                    var direction = PlanarDirection(mount.Position, candidate);
                    var dot = Vector3.Dot(previousLegDirection, direction);
                    return dot > -0.35f && dot < 0.35f;
                }, "corner", true);
                rowPhase = 2;
                return;
            }
            if (rowPhase == 2 && PollNavigation())
            {
                var direction = PlanarDirection(navigationStart, navigationDestination);
                rowMaximumTurnDegrees = Math.Max(rowMaximumTurnDegrees, Vector3.Angle(previousLegDirection, direction));
                previousLegDirection = direction;
                BeginRadialNavigation(
                    NavigationMode.Normal,
                    candidate => Vector3.Dot(previousLegDirection, PlanarDirection(mount.Position, candidate)) < -0.55f,
                    "corner",
                    true);
                rowPhase = 3;
                return;
            }
            if (rowPhase == 3 && PollNavigation())
            {
                var direction = PlanarDirection(navigationStart, navigationDestination);
                rowMaximumTurnDegrees = Math.Max(rowMaximumTurnDegrees, Vector3.Angle(previousLegDirection, direction));
                assertions.Check(rowMaximumTurnDegrees >= 75.0d,
                    "Mounted route completed a substantial turn/reversal.",
                    "Maximum measured turn was only " + rowMaximumTurnDegrees.ToString("0.0", CultureInfo.InvariantCulture) + " degrees.");
                AssertRowMovementQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvanceDoorway()
        {
            if (rowPhase == 0)
            {
                DoorCandidate candidate;
                string reason;
                if (!TrySelectOpenDoorCandidate(out candidate, out reason))
                {
                    assertions.Fail(reason);
                    BeginCleanup(CleanupTrigger.Manual);
                    return;
                }
                selectedDoor = candidate.Door;
                doorNearPoint = candidate.Near;
                doorFarPoint = candidate.Far;
                SelectOnly(mount);
                rowDoorApproachSkipped = PlanarDistance(mount.Position, doorNearPoint) < MinimumRadialDistance - 1.0f;
                if (rowDoorApproachSkipped)
                {
                    BeginExactNavigation(NavigationMode.UnmountedControl, doorFarPoint, true, "door-control");
                    rowPhase = 2;
                }
                else
                {
                    BeginExactNavigation(NavigationMode.UnmountedControl, doorNearPoint, false, "door-control");
                    rowPhase = 1;
                }
                return;
            }
            if (rowPhase == 1 && PollNavigation())
            {
                BeginExactNavigation(NavigationMode.UnmountedControl, doorFarPoint, true, "door-control");
                rowPhase = 2;
                return;
            }
            if (rowPhase == 2 && PollNavigation())
            {
                rowUnmountedDoorControlPassed = true;
                assertions.Check(selectedDoor != null && selectedDoor.isActiveAndEnabled && selectedDoor.IsOpen,
                    "Unmounted Mammoth control traversed an unchanged active open StandardDoor.",
                    "Door state changed during the unmounted Mammoth control.");
                if (!MountPair())
                {
                    BeginCleanup(CleanupTrigger.Exception);
                    return;
                }
                SelectOnly(rider);
                CaptureMilestone("door-mounted");
                BeginExactNavigation(NavigationMode.Normal, doorNearPoint, true, "door-mounted");
                rowPhase = 3;
                return;
            }
            if (rowPhase == 3 && PollNavigation())
            {
                assertions.Check(rowUnmountedDoorControlPassed,
                    "Doorway comparison retained its exact unmounted control.",
                    "Mounted doorway run lacked a successful unmounted Mammoth control.");
                assertions.Check(selectedDoor != null && selectedDoor.isActiveAndEnabled && selectedDoor.IsOpen,
                    "Mounted pair traversed the same unchanged active open StandardDoor.",
                    "Selected StandardDoor was no longer active and open after mounted traversal.");
                AssertRowMovementQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvanceDistanceDoorInteraction()
        {
            if (rowPhase == 101) { if (!PollChunk4BlockedDoor()) return; rowPhase = 102; }
            if (rowPhase == 0)
            {
                DoorCandidate candidate;
                string reason;
                if (!TrySelectOpenDoorCandidate(out candidate, out reason, true))
                {
                    assertions.Fail(reason);
                    BeginCleanup(CleanupTrigger.Manual);
                    return;
                }
                selectedDoor = candidate.Door;
                doorNearPoint = candidate.Near;
                doorFarPoint = candidate.Far;
                distanceDoorFixtureLeaseCaptured = true;
                distanceDoorFixtureOriginalOpen = selectedDoor.GetState();
                distanceDoorFixtureOriginalEnabled = selectedDoor.Enabled;
                distanceDoorFixtureDisableOnOpen = selectedDoor.DisableOnOpen;
                distanceDoorDisableNavmeshCutWhenOpen = selectedDoor.DisableNavmeshCutWhenOpen;
                distanceDoorNavmeshCut = selectedDoor.GetComponentInChildren<Pathfinding.NavmeshCut>();
                if (!selectedDoor.CanInteract() && MountedDistanceDoorFixturePolicy.CanTemporarilyEnable(
                        selectedDoor.CanInteract(),
                        selectedDoor.Enabled,
                        selectedDoor.DisableOnOpen,
                        Game.Instance.Player.IsInCombat))
                {
                    selectedDoor.Enabled = true;
                    distanceDoorFixtureTemporaryEnableUsed = true;
                }
                assertions.Check(selectedDoor.GetState() && selectedDoor.CanInteract(),
                    "The distance-interaction setup selected one active stock open StandardDoor.",
                    "The selected distance-interaction door was not an active interactable open StandardDoor.");
                if (assertions.FailureCount != 0)
                {
                    BeginCleanup(CleanupTrigger.Manual);
                    return;
                }
                selectedDoor.Interact(rider);
                if (IsChunk4Traversal)
                {
                    chunk4DoorClosingInitial = CaptureChunk4DoorPlayback();
                    chunk4DoorClosingStarted = suiteClock.Elapsed.TotalSeconds;
                }
                rowPhase = 1;
                return;
            }

            if (rowPhase == 1)
            {
                if (selectedDoor.GetState())
                {
                    return;
                }
                if (!selectedDoor.CanInteract() && MountedDistanceDoorFixturePolicy.CanTemporarilyEnable(
                        selectedDoor.CanInteract(),
                        selectedDoor.Enabled,
                        selectedDoor.DisableOnOpen,
                        Game.Instance.Player.IsInCombat))
                {
                    selectedDoor.Enabled = true;
                    distanceDoorFixtureTemporaryEnableUsed = true;
                }
                assertions.Check(selectedDoor.CanInteract(),
                    "The closed stock door was interactable before the mounted player click.",
                    "The closed selected door could not be admitted after exact fixture preparation.");
                if (assertions.FailureCount != 0)
                {
                    BeginCleanup(CleanupTrigger.Manual);
                    return;
                }
                rowUnmountedDoorControlPassed = true;
                assertions.Check(rowUnmountedDoorControlPassed,
                    "The unmounted stock setup closed exactly the selected door without KMC routing.",
                    "The stock setup did not leave the selected closed door interactable.");
                if (!MountPair())
                {
                    BeginCleanup(CleanupTrigger.Exception);
                    return;
                }
                SelectOnly(rider);
                var initialDistance = PlanarDistance(mount.Position, selectedDoor.transform.position);
                assertions.Check(initialDistance > selectedDoor.ProximityRadius + 0.5f,
                    "The ordinary player door click began outside exact immediate interaction range.",
                    "The selected door was not far enough away to prove approach-plus-interaction: distance=" +
                    initialDistance.ToString("0.000", CultureInfo.InvariantCulture) +
                    "; radius=" + selectedDoor.ProximityRadius.ToString("0.000", CultureInfo.InvariantCulture) + ".");
                if (assertions.FailureCount != 0)
                {
                    BeginCleanup(CleanupTrigger.Manual);
                    return;
                }

                if (IsChunk4Traversal) { rowPhase = 101; return; }
            }
            if (rowPhase == 1 || rowPhase == 102)
            {
                doorInteractionRiderStart = rider.Position;
                doorInteractionMountStart = mount.Position;
                var clickAccepted = new ClickMapObjectHandler().OnClick(
                    selectedDoor.gameObject,
                    selectedDoor.transform.position,
                    0,
                    false,
                    false);
                assertions.Check(clickAccepted && combat.HasActiveDoorInteraction,
                    "Ordinary ClickMapObjectHandler input admitted the exact mounted distance-door command.",
                    "Ordinary door click did not admit the mounted approach-plus-interaction command. Feedback=" +
                    combat.LastFeedback + ".");
                rowPhase = 2;
                return;
            }

            if (rowPhase == 2)
            {
                if (combat.HasActiveDoorInteraction || combat.LastDoorInteractionOutcome == null)
                {
                    return;
                }
                if (!selectedDoor.GetState())
                {
                    return;
                }
                var outcome = combat.LastDoorInteractionOutcome;
                var selected = SelectionManager.Instance?.SelectedUnits;
                assertions.Check(string.Equals(outcome.Result, "Success", StringComparison.Ordinal) &&
                        outcome.InteractionCount == 1 && outcome.DelegatedMoveStartCount == 1 &&
                        outcome.DoorStateChanged && outcome.RiderPathSuppressed && outcome.MountMoveSlotRestored,
                    "The exact door opened once after one Mammoth-owned approach and restored its Move slot.",
                    "Mounted door outcome was not exact: result=" + outcome.Result +
                    "; interactions=" + outcome.InteractionCount +
                    "; moveStarts=" + outcome.DelegatedMoveStartCount +
                    "; stateChanged=" + outcome.DoorStateChanged +
                    "; riderPathSuppressed=" + outcome.RiderPathSuppressed +
                    "; slotRestored=" + outcome.MountMoveSlotRestored + ".");
                assertions.Check(selectedDoor.GetState() && selectedDoor.IsOpen &&
                        relationship.State == RelationshipState.Mounted &&
                        selected != null && selected.Count == 1 && selected[0] == rider &&
                        relationship.Runtime.PoseHealthy,
                    "Door opening retained the exact pair, rider selection, and accepted Mammoth pose.",
                    "Door opening lost pair, selection, pose, or exact open state.");
                distanceDoorFixtureRestored = MountedDistanceDoorFixturePolicy.IsExactlyRestored(
                    distanceDoorFixtureLeaseCaptured,
                    distanceDoorFixtureOriginalOpen,
                    distanceDoorFixtureOriginalEnabled,
                    selectedDoor.GetState(),
                    selectedDoor.Enabled);
                assertions.Check(distanceDoorFixtureRestored,
                    "The bounded door fixture lease returned to its exact captured open/enabled state.",
                    "The door fixture retained changed open or enabled state after the mounted interaction.");
                assertions.Check(PlanarDistance(doorInteractionMountStart, mount.Position) >= 0.5f &&
                        PlanarDistance(doorInteractionRiderStart, rider.Position) >= 0.5f,
                    "Both pair members moved measurably during the Mammoth-authoritative door approach.",
                    "Door interaction completed without a measurable approach by both synchronized pair members.");
                if (assertions.FailureCount != 0)
                {
                    BeginCleanup(CleanupTrigger.Manual);
                    return;
                }
                distanceDoorTraversalReadinessStartedAt = suiteClock.Elapsed.TotalSeconds;
                rowPhase = 3;
                return;
            }

            if (rowPhase == 3)
            {
                var cutPresent = distanceDoorNavmeshCut != null;
                var cutEnabled = cutPresent && distanceDoorNavmeshCut.enabled;
                var cutRequiresUpdate = cutPresent && distanceDoorNavmeshCut.RequiresUpdate();
                if (!distanceDoorInitialCutRequiresUpdate.HasValue)
                {
                    distanceDoorInitialCutRequiresUpdate = cutRequiresUpdate;
                }
                distanceDoorFinalCutRequiresUpdate = cutRequiresUpdate;
                distanceDoorTraversalReadinessObservationCount++;
                distanceDoorTraversalReadinessElapsedSeconds =
                    suiteClock.Elapsed.TotalSeconds - distanceDoorTraversalReadinessStartedAt;
                distanceDoorTraversalReadinessQualified = MountedDistanceDoorTraversalReadinessPolicy.IsReady(
                    selectedDoor.GetState(),
                    distanceDoorDisableNavmeshCutWhenOpen,
                    cutPresent,
                    cutEnabled,
                    cutRequiresUpdate);
                if (distanceDoorTraversalReadinessQualified)
                {
                    var astarPath = AstarPath.active;
                    WriteEvidence(new DoorTraversalReadinessRecord
                    {
                        kind = "door-traversal-readiness",
                        door = BuildHierarchyName(selectedDoor.transform),
                        doorOpen = selectedDoor.GetState(),
                        disableNavmeshCutWhenOpen = distanceDoorDisableNavmeshCutWhenOpen,
                        navmeshCutPresent = cutPresent,
                        navmeshCutEnabled = cutEnabled,
                        initialNavmeshCutRequiresUpdate = distanceDoorInitialCutRequiresUpdate,
                        finalNavmeshCutRequiresUpdate = cutRequiresUpdate,
                        astarPathPresent = astarPath != null,
                        astarGraphUpdatesQueued = astarPath == null ? (bool?)null : astarPath.IsAnyGraphUpdatesQueued,
                        unityFrameCount = Time.frameCount,
                        tileHandlerLastUpdateFrame = Pathfinding.Util.TileHandler.LastUpdateFrame,
                        unityFrameStrictlyAfterTileHandlerLastUpdate =
                            Time.frameCount > Pathfinding.Util.TileHandler.LastUpdateFrame,
                        observationCount = distanceDoorTraversalReadinessObservationCount,
                        elapsedSeconds = distanceDoorTraversalReadinessElapsedSeconds,
                        ready = true
                    });
                    BeginExactNavigation(NavigationMode.Normal, doorFarPoint, true, "door-mounted");
                    rowPhase = 4;
                    return;
                }
                if (distanceDoorTraversalReadinessElapsedSeconds > DoorTraversalReadinessTimeoutSeconds)
                {
                    assertions.Fail(
                        "The exact opened door did not reach stock navmesh-cut readiness within " +
                        DoorTraversalReadinessTimeoutSeconds.ToString("0", CultureInfo.InvariantCulture) +
                        " seconds: disableWhenOpen=" + distanceDoorDisableNavmeshCutWhenOpen +
                        "; cutPresent=" + cutPresent +
                        "; cutEnabled=" + cutEnabled +
                        "; cutRequiresUpdate=" + cutRequiresUpdate + ".");
                    BeginCleanup(CleanupTrigger.Exception);
                }
                return;
            }

            if (rowPhase == 4 && PollNavigation())
            {
                assertions.Check(selectedDoor.GetState() && selectedDoor.IsOpen &&
                        relationship.State == RelationshipState.Mounted,
                    "The mounted pair traversed the exact door after opening it once.",
                    "The pair or open-door state was lost during post-interaction traversal.");
                AssertRowMovementQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvanceSelection()
        {
            if (rowPhase == 0)
            {
                var selection = RequireSelectionManager();
                selection.SelectUnit(mount.View, true, false, false);
                rowSelectionMountNormalized = selection.SelectedUnits.Count == 1 && selection.SelectedUnits[0] == rider && !selection.SelectedUnits.Contains(mount);
                assertions.Check(rowSelectionMountNormalized,
                    "Selecting the mounted Mammoth normalized to the rider.",
                    "Mounted mount-to-rider selection normalization failed.");
                nonPairUnit = FindIdleNonPairControllable();
                assertions.Check(nonPairUnit != null,
                    "A directly controllable non-pair unit was available for selection switching.",
                    "No directly controllable non-pair unit was available for the required away/back selection switch.");
                if (nonPairUnit == null)
                {
                    BeginCleanup(CleanupTrigger.Manual);
                    return;
                }
                nonPairSnapshot = NonPairSnapshot.Capture(nonPairUnit);
                assertions.Check(nonPairSnapshot != null,
                    "Idle non-pair movement snapshot was captured before selection switching.",
                    "Idle non-pair movement snapshot could not be captured.");
                selection.SelectUnit(nonPairUnit.View, true, false, false);
                rowSelectionSwitchedAway = selection.SelectedUnits.Count == 1 && selection.SelectedUnits[0] == nonPairUnit;
                assertions.Check(rowSelectionSwitchedAway,
                    "Selection switched away from the mounted pair.",
                    "Selection did not switch to the non-pair unit.");
                selection.SelectUnit(rider.View, true, false, false);
                rowSelectionSwitchedBack = selection.SelectedUnits.Count == 1 && selection.SelectedUnits[0] == rider;
                assertions.Check(rowSelectionSwitchedBack,
                    "Selection switched back to the rider.",
                    "Selection did not switch back to the rider.");
                CaptureMilestone("selection");
                BeginRadialNavigation(NavigationMode.Normal, null, "moving");
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1 && PollNavigation())
            {
                var selection = RequireSelectionManager();
                assertions.Check(selection.SelectedUnits.Contains(rider) && !selection.SelectedUnits.Contains(mount),
                    "Rider selection remained stable through routed movement.",
                    "Rider selection was lost or replaced by the mount during movement.");
                AssertRowMovementQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvanceFormation()
        {
            if (rowPhase == 0)
            {
                nonPairUnit = FindIdleNonPairControllable();
                assertions.Check(nonPairUnit != null,
                    "A directly controllable non-pair formation member was available.",
                    "No directly controllable non-pair unit was available for formation qualification.");
                if (nonPairUnit == null)
                {
                    BeginCleanup(CleanupTrigger.Manual);
                    return;
                }
                nonPairSnapshot = NonPairSnapshot.Capture(nonPairUnit);
                assertions.Check(nonPairSnapshot != null,
                    "Idle non-pair movement snapshot was captured before formation movement.",
                    "Idle non-pair movement snapshot could not be captured.");
                requiredPairNonPairSeparation = Math.Max(0.10d, mount.Corpulence + nonPairUnit.Corpulence);

                RequireSelectionManager().MultiSelect(new[] { rider.View, nonPairUnit.View }, false);
                rowFormationSelectionNormalized = RequireSelectionManager().SelectedUnits.Contains(rider) && RequireSelectionManager().SelectedUnits.Contains(nonPairUnit) && !RequireSelectionManager().SelectedUnits.Contains(mount);
                assertions.Check(rowFormationSelectionNormalized,
                    "Formation selection contains rider and one non-pair unit, not the mount.",
                    "Formation selection was not normalized to rider plus one non-pair unit.");
                uninvolvedCommands = CaptureUninvolvedMoveCommands(nonPairUnit);
                CaptureMilestone("formation");
                BeginRadialNavigation(NavigationMode.Formation, null, "formation");
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1 && PollNavigation())
            {
                assertions.Check(nonPairMovedDistance >= 1.0d,
                    "Selected non-pair formation member made measurable progress.",
                    "Selected non-pair formation member did not make measurable progress.");
                assertions.Check(rowNonPairInterferenceCount == 0,
                    "No unselected non-pair movement command was changed.",
                    "Observed " + rowNonPairInterferenceCount + " unselected non-pair command interference event(s).");
                assertions.Check(
                    mountFinalTargetDistance <= ReachTolerance &&
                    navigationEndpointDistance.MinimumObservedDistance <= ReachTolerance,
                    "Authoritative mount finished within the calibrated formation target tolerance.",
                    "Authoritative mount formation target distances were final=" + mountFinalTargetDistance.ToString("0.000", CultureInfo.InvariantCulture) +
                    ", best=" + navigationEndpointDistance.MinimumObservedDistance.ToString("0.000", CultureInfo.InvariantCulture) + ".");
                assertions.Check(nonPairFinalTargetDistance <= ReachTolerance && nonPairBestTargetDistance <= ReachTolerance,
                    "Selected non-pair member finished within the calibrated formation target tolerance.",
                    "Non-pair formation target distances were final=" + nonPairFinalTargetDistance.ToString("0.000", CultureInfo.InvariantCulture) +
                    ", best=" + nonPairBestTargetDistance.ToString("0.000", CultureInfo.InvariantCulture) + ".");
                assertions.Check(minimumPairNonPairSeparation >= requiredPairNonPairSeparation,
                    "Formation members retained non-overlap clearance derived from both units' corpulence.",
                    "Minimum pair/non-pair separation was " + minimumPairNonPairSeparation.ToString("0.000", CultureInfo.InvariantCulture) +
                    " but combined corpulence requires " + requiredPairNonPairSeparation.ToString("0.000", CultureInfo.InvariantCulture) + ".");
                AssertRowMovementQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvancePauseUnpause()
        {
            if (rowPhase == 0)
            {
                BeginRadialNavigation(NavigationMode.PauseResume, null, "moving");
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1 && PollNavigation())
            {
                assertions.Check(rowPauseMaximumDrift <= StationaryTolerance,
                    "Mounted pair remained stationary during the real-clock pause window.",
                    "Mounted pair drifted " + rowPauseMaximumDrift.ToString("0.000", CultureInfo.InvariantCulture) + " world units while paused.");
                rowPauseExited = !Game.Instance.IsPaused;
                assertions.Check(rowPauseExited,
                    "Game returned to unpaused state and the mounted move completed.",
                    "Game remained paused after the pause/unpause movement exercise.");
                AssertRowMovementQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvanceDestinationCancel()
        {
            if (rowPhase == 0)
            {
                BeginRadialNavigation(NavigationMode.StopEarly, null, "moving");
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1 && PollNavigation())
            {
                CaptureMilestone("cancelled");
                rowDestinationCancelCommandAbsent = mount.Commands.Move == null && !mount.View.AgentASP.WantsToMove;
                assertions.Check(rowDestinationCancelCommandAbsent,
                    "SelectionManager.Stop cancelled the authoritative mount destination.",
                    "Authoritative mount retained a movement command or destination after cancellation.");
                assertions.Check(navigationMaximumStationaryDrift <= StationaryTolerance,
                    "Cancelled pair remained stationary.",
                    "Cancelled pair drifted " + navigationMaximumStationaryDrift.ToString("0.000", CultureInfo.InvariantCulture) + " world units.");
                rowDestinationCancelRelationshipPreserved = relationship.State == RelationshipState.Mounted;
                assertions.Check(rowDestinationCancelRelationshipPreserved,
                    "Destination cancellation preserved the mounted relationship.",
                    "Destination cancellation changed relationship state to " + relationship.State + ".");
                AssertRowMovementQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvancePoseIdle()
        {
            if (rowPhase == 0)
            {
                CaptureMilestone("pose-idle");
                phaseClock.Restart();
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1 && phaseClock.Elapsed.TotalSeconds >= PoseIdleObservationSeconds)
            {
                assertions.Check(mount.Commands.Move == null && !mount.View.AgentASP.WantsToMove && !mount.View.AgentASP.IsReallyMoving,
                    "Mounted pair remained stationary through the bounded idle wait.",
                    "Mounted pair acquired movement state during the idle pose observation.");
                assertions.Check(rowPoseMaximumPelvisLocalFrameDelta <= MaximumIdlePoseFrameDeltaWorldUnits &&
                        rowPoseMaximumLeftFootLocalFrameDelta <= MaximumIdlePoseFrameDeltaWorldUnits &&
                        rowPoseMaximumRightFootLocalFrameDelta <= MaximumIdlePoseFrameDeltaWorldUnits,
                    "Idle pelvis and foot frame deltas remained within the gross-oscillation bound.",
                    "Idle pose frame delta exceeded the gross-oscillation bound: pelvis/left/right=" +
                        rowPoseMaximumPelvisLocalFrameDelta.ToString("0.000000", CultureInfo.InvariantCulture) + "/" +
                        rowPoseMaximumLeftFootLocalFrameDelta.ToString("0.000000", CultureInfo.InvariantCulture) + "/" +
                        rowPoseMaximumRightFootLocalFrameDelta.ToString("0.000000", CultureInfo.InvariantCulture) + ".");
                AssertPoseTechnicalQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvancePoseWalkRun()
        {
            if (rowPhase == 0)
            {
                AcquireMountSpeedLease();
                var walkingSpeed = Math.Max(0.60f, Math.Min(1.25f, originalMountEffectiveMaxSpeed * 0.45f));
                mount.View.AgentASP.MaxSpeedOverride = walkingSpeed;
                BeginRadialNavigation(NavigationMode.Normal, null, "pose-walk", true);
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1 && PollNavigation())
            {
                previousLegDirection = PlanarDirection(navigationStart, navigationDestination);
                CaptureMilestone("pose-stopped");
                mount.View.AgentASP.MaxSpeedOverride = originalMountMaxSpeedOverride;
                BeginRadialNavigation(
                    NavigationMode.Normal,
                    candidate => Vector3.Dot(previousLegDirection, PlanarDirection(mount.Position, candidate)) < 0.35f,
                    "pose-run",
                    true);
                rowPhase = 2;
                return;
            }
            if (rowPhase == 2 && PollNavigation())
            {
                assertions.Check(rowWalkMovingSampleCount > 0 && rowRunMovingSampleCount > 0,
                    "Both bounded walk and ordinary-run legs produced moving pose samples.",
                    "Walk/run moving sample coverage was incomplete: walk/run=" + rowWalkMovingSampleCount + "/" + rowRunMovingSampleCount + ".");
                assertions.Check(rowRunMaximumSpeed >= rowWalkMaximumSpeed + 0.35d,
                    "Ordinary-run speed was measurably greater than the scoped walking speed.",
                    "Walk/run speed separation was insufficient: walk/run=" +
                        rowWalkMaximumSpeed.ToString("0.000", CultureInfo.InvariantCulture) + "/" +
                        rowRunMaximumSpeed.ToString("0.000", CultureInfo.InvariantCulture) + ".");
                AssertRowMovementQuality();
                AssertPoseTechnicalQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvancePoseTurnStop()
        {
            if (rowPhase == 0)
            {
                BeginRadialNavigation(NavigationMode.StopEarly, null, "pose-stop-motion", true);
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1 && PollNavigation())
            {
                assertions.Check(rowStopCommandIssuedCount > 0,
                    "Scoped stop routing interrupted the authoritative Mammoth during motion.",
                    "Pose turn/stop row did not issue its routed stop command.");
                CaptureMilestone("pose-stopped");
                previousLegDirection = PlanarDirection(navigationStart, navigationDestination);
                BeginRadialNavigation(NavigationMode.Normal, candidate =>
                {
                    var dot = Vector3.Dot(previousLegDirection, PlanarDirection(mount.Position, candidate));
                    return dot > -0.35f && dot < 0.35f;
                }, "pose-turn", true);
                rowPhase = 2;
                return;
            }
            if (rowPhase == 2 && PollNavigation())
            {
                var direction = PlanarDirection(navigationStart, navigationDestination);
                rowMaximumTurnDegrees = Math.Max(rowMaximumTurnDegrees, Vector3.Angle(previousLegDirection, direction));
                previousLegDirection = direction;
                BeginRadialNavigation(
                    NavigationMode.Normal,
                    candidate => Vector3.Dot(previousLegDirection, PlanarDirection(mount.Position, candidate)) < -0.55f,
                    "pose-reversal",
                    true);
                rowPhase = 3;
                return;
            }
            if (rowPhase == 3 && PollNavigation())
            {
                var direction = PlanarDirection(navigationStart, navigationDestination);
                rowMaximumTurnDegrees = Math.Max(rowMaximumTurnDegrees, Vector3.Angle(previousLegDirection, direction));
                assertions.Check(rowMaximumTurnDegrees >= 75.0d,
                    "Pose remained active through a substantial turn and reversal.",
                    "Pose turn/stop route reached only " + rowMaximumTurnDegrees.ToString("0.0", CultureInfo.InvariantCulture) + " degrees.");
                CaptureMilestone("pose-stopped");
                AssertRowMovementQuality();
                AssertPoseTechnicalQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvancePoseDoorwayFormation()
        {
            if (rowPhase == 0)
            {
                DoorCandidate candidate;
                string reason;
                if (!TrySelectOpenDoorCandidate(out candidate, out reason))
                {
                    assertions.Fail(reason);
                    BeginCleanup(CleanupTrigger.Manual);
                    return;
                }
                selectedDoor = candidate.Door;
                doorNearPoint = candidate.Near;
                doorFarPoint = candidate.Far;
                SelectOnly(mount);
                rowDoorApproachSkipped = PlanarDistance(mount.Position, doorNearPoint) < MinimumRadialDistance - 1.0f;
                BeginExactNavigation(
                    NavigationMode.UnmountedControl,
                    rowDoorApproachSkipped ? doorFarPoint : doorNearPoint,
                    rowDoorApproachSkipped,
                    "door-control");
                rowPhase = rowDoorApproachSkipped ? 2 : 1;
                return;
            }
            if (rowPhase == 1 && PollNavigation())
            {
                BeginExactNavigation(NavigationMode.UnmountedControl, doorFarPoint, true, "door-control");
                rowPhase = 2;
                return;
            }
            if (rowPhase == 2 && PollNavigation())
            {
                rowUnmountedDoorControlPassed = true;
                assertions.Check(selectedDoor != null && selectedDoor.isActiveAndEnabled && selectedDoor.IsOpen,
                    "Unmounted Mammoth control traversed the unchanged active open StandardDoor.",
                    "Door state changed during the unmounted Mammoth control.");
                if (!MountPair())
                {
                    BeginCleanup(CleanupTrigger.Exception);
                    return;
                }
                SelectOnly(rider);
                CaptureMilestone("door-mounted");
                BeginExactNavigation(NavigationMode.Normal, doorNearPoint, true, "door-mounted");
                rowPhase = 3;
                return;
            }
            if (rowPhase == 3 && PollNavigation())
            {
                assertions.Check(rowUnmountedDoorControlPassed && selectedDoor != null && selectedDoor.isActiveAndEnabled && selectedDoor.IsOpen,
                    "Mounted pose traversed the same unchanged doorway after its exact unmounted control.",
                    "Mounted doorway traversal lost its matched open-door control.");
                if (!BeginFormationExercise())
                {
                    BeginCleanup(CleanupTrigger.Manual);
                    return;
                }
                rowPhase = 4;
                return;
            }
            if (rowPhase == 4 && PollNavigation())
            {
                AssertFormationExercise();
                AssertRowMovementQuality();
                AssertPoseTechnicalQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvancePoseEquipmentVariants()
        {
            if (rowPhase == 0)
            {
                var body = rider.Body;
                if (body == null || body.HandsEquipmentSets == null)
                {
                    assertions.Fail("Exact rider body/equipment-set surface was unavailable.");
                    BeginCleanup(CleanupTrigger.Exception);
                    return;
                }

                originalEquipmentSetIndex = body.CurrentHandEquipmentSetIndex;
                equipmentSetLeaseOwned = true;
                equipmentSetIndices = Enumerable.Range(0, body.HandsEquipmentSets.Count)
                    .Where(index => index == originalEquipmentSetIndex || !body.HandsEquipmentSets[index].IsEmpty())
                    .Distinct()
                    .ToArray();
                assertions.Check(equipmentSetIndices.Length > 0,
                    "At least the exact active rider equipment set was available for pose observation.",
                    "No bounded rider equipment set was available.");
                if (equipmentSetIndices.Length == 0)
                {
                    BeginCleanup(CleanupTrigger.Exception);
                    return;
                }
                equipmentSetCursor = 0;
                body.CurrentHandEquipmentSetIndex = equipmentSetIndices[equipmentSetCursor];
                phaseClock.Restart();
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1 && phaseClock.Elapsed.TotalSeconds >= EquipmentSettleSeconds)
            {
                var index = equipmentSetIndices[equipmentSetCursor];
                equipmentSets.Add(CaptureEquipmentSetEvidence(index));
                CaptureMilestone("pose-equipment");
                equipmentSetCursor++;
                if (equipmentSetCursor < equipmentSetIndices.Length)
                {
                    rider.Body.CurrentHandEquipmentSetIndex = equipmentSetIndices[equipmentSetCursor];
                    phaseClock.Restart();
                    return;
                }

                rider.Body.CurrentHandEquipmentSetIndex = originalEquipmentSetIndex;
                assertions.Check(rider.Body.CurrentHandEquipmentSetIndex == originalEquipmentSetIndex,
                    "Exact active rider equipment-set index was restored before cleanup.",
                    "Rider equipment-set index did not restore to its captured value.");
                if (rider.Body.CurrentHandEquipmentSetIndex == originalEquipmentSetIndex)
                {
                    equipmentSetLeaseOwned = false;
                }
                phaseClock.Restart();
                rowPhase = 2;
                return;
            }
            if (rowPhase == 2 && phaseClock.Elapsed.TotalSeconds >= PresentationUiSettleSeconds)
            {
                assertions.Check(equipmentSets.Count == equipmentSetIndices.Length,
                    "Every bounded active/nonempty rider equipment set was observed.",
                    "Equipment-set observation count did not match its bounded inventory.");
                assertions.Check(!string.IsNullOrEmpty(rowPoseBoneInventory) &&
                        rowPoseBoneInventory.IndexOf("Spine", StringComparison.Ordinal) < 0 &&
                        rowPoseBoneInventory.IndexOf("arm", StringComparison.OrdinalIgnoreCase) < 0 &&
                        rowPoseBoneInventory.IndexOf("hand", StringComparison.OrdinalIgnoreCase) < 0,
                    "Procedural pose ownership excluded spine, arms, hands, weapons, and shields.",
                    "Procedural pose inventory unexpectedly included upper-body/equipment transforms: " + rowPoseBoneInventory + ".");
                AssertPoseTechnicalQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvanceUiSelectionPortraitActionBar()
        {
            if (rowPhase == 0)
            {
                RequireSelectionManager().SelectUnit(rider.View, true, true, false);
                phaseClock.Restart();
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1 && phaseClock.Elapsed.TotalSeconds >= PresentationUiSettleSeconds)
            {
                var observation = ObserveUiOwnership("rider-selected", rider);
                rowUiRiderPortraitSelected = observation.PortraitSelected;
                rowUiRiderSelectionCircleSelected = observation.SelectionCircleSelected;
                rowUiRiderActionBarOwned = observation.ActionBarOwned;
                CaptureMilestone("ui-rider");

                RequireSelectionManager().SelectUnit(mount.View, true, true, false);
                rowUiMountNormalized = RequireSelectionManager().SelectedUnits.Count == 1 &&
                    RequireSelectionManager().SelectedUnits[0] == rider && !RequireSelectionManager().SelectedUnits.Contains(mount);
                phaseClock.Restart();
                rowPhase = 2;
                return;
            }
            if (rowPhase == 2 && phaseClock.Elapsed.TotalSeconds >= PresentationUiSettleSeconds)
            {
                var normalized = ObserveUiOwnership("mount-selection-normalized-to-rider", rider);
                rowUiMountNormalized = rowUiMountNormalized && normalized.IsExactlySelected &&
                    normalized.PortraitSelected && normalized.SelectionCircleSelected && normalized.ActionBarOwned;
                CaptureMilestone("ui-mount-normalized");

                nonPairUnit = FindIdleNonPairControllable();
                assertions.Check(nonPairUnit != null,
                    "A directly controllable non-pair unit was available for UI ownership switching.",
                    "No directly controllable non-pair UI comparison unit was available.");
                if (nonPairUnit == null)
                {
                    BeginCleanup(CleanupTrigger.Manual);
                    return;
                }
                nonPairSnapshot = NonPairSnapshot.Capture(nonPairUnit);
                RequireSelectionManager().SelectUnit(nonPairUnit.View, true, true, false);
                phaseClock.Restart();
                rowPhase = 3;
                return;
            }
            if (rowPhase == 3 && phaseClock.Elapsed.TotalSeconds >= PresentationUiSettleSeconds)
            {
                var away = ObserveUiOwnership("selection-away", nonPairUnit);
                rowUiAwayOwned = away.IsExactlySelected && away.PortraitSelected && away.SelectionCircleSelected && away.ActionBarOwned;
                CaptureMilestone("ui-away");
                RequireSelectionManager().SelectUnit(rider.View, true, true, false);
                phaseClock.Restart();
                rowPhase = 4;
                return;
            }
            if (rowPhase == 4 && phaseClock.Elapsed.TotalSeconds >= PresentationUiSettleSeconds)
            {
                var back = ObserveUiOwnership("selection-back", rider);
                rowUiBackOwned = back.IsExactlySelected && back.PortraitSelected && back.SelectionCircleSelected && back.ActionBarOwned;
                CaptureMilestone("ui-back");
                rowOverlayRepaintCountAfter = playerAction.OverlayRepaintCount;
                rowOverlayEvidence = new PresentationOverlayEvidence(
                    rowOverlayRepaintCountBefore,
                    rowOverlayRepaintCountAfter,
                    playerAction.OverlayPresent,
                    playerAction.LastOverlayVisible,
                    playerAction.LastOverlayEnabled,
                    playerAction.LastOverlayLabel,
                    playerAction.LastOverlayRect.width,
                    playerAction.LastOverlayRect.height,
                    playerAction.OverlayButtonActivationCount);
                rowUiOverlayRendered = rowOverlayEvidence.IsQualifiedDismountOverlay;

                assertions.Check(rowUiRiderPortraitSelected && rowUiRiderSelectionCircleSelected && rowUiRiderActionBarOwned,
                    "Selected rider owned the native portrait highlight, selection circle, and action bar.",
                    "Selected rider did not own every native portrait/circle/action-bar surface.");
                assertions.Check(rowUiMountNormalized,
                    "Selecting the mounted Mammoth normalized all principal UI ownership to the rider.",
                    "Mounted Mammoth selection did not normalize portrait/circle/action-bar ownership to the rider.");
                assertions.Check(rowUiAwayOwned && rowUiBackOwned,
                    "Native portrait, circle, and action-bar ownership switched away and back coherently.",
                    "UI ownership did not switch away/back coherently.");
                assertions.Check(rowUiOverlayRendered,
                    "Actual IMGUI repaint delivery rendered an enabled Dismount overlay inside the active screen.",
                    "Actual IMGUI repaint telemetry did not prove the mounted Dismount overlay.");
                AssertPoseTechnicalQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private void AdvanceCameraFollowAndCommandRouting()
        {
            if (rowPhase == 0)
            {
                if (!RunMountedRiderGroundingRegressionProbe())
                {
                    BeginCleanup(CleanupTrigger.Exception);
                    return;
                }
                RequireSelectionManager().SelectUnit(rider.View, true, true, false);
                rowCameraFollowAccepted = Game.Instance.CameraController != null &&
                    Game.Instance.CameraController.Follower != null &&
                    Game.Instance.CameraController.Follower.Follow(rider);
                assertions.Check(rowCameraFollowAccepted,
                    "Native camera follower accepted the selected rider principal.",
                    "Native camera follower rejected the selected rider; verify the exact camera-follow setting/state.");
                cameraExpectedUnit = rider;
                BeginRadialNavigation(NavigationMode.Normal, null, "camera-moving", true);
                rowPhase = 1;
                return;
            }
            if (rowPhase == 1)
            {
                ObserveCamera(cameraExpectedUnit);
                if (!PollNavigation())
                {
                    return;
                }
                nonPairUnit = FindIdleNonPairControllable();
                assertions.Check(nonPairUnit != null,
                    "A directly controllable non-pair unit was available for camera selection switching.",
                    "No directly controllable non-pair camera comparison unit was available.");
                if (nonPairUnit == null)
                {
                    BeginCleanup(CleanupTrigger.Manual);
                    return;
                }
                nonPairSnapshot = NonPairSnapshot.Capture(nonPairUnit);
                RequireSelectionManager().SelectUnit(nonPairUnit.View, true, true, false);
                Game.Instance.CameraController.Follower.Follow(nonPairUnit);
                cameraExpectedUnit = nonPairUnit;
                ResetCameraObservationWindow();
                phaseClock.Restart();
                rowPhase = 2;
                return;
            }
            if (rowPhase == 2)
            {
                ObserveCamera(cameraExpectedUnit);
                if (phaseClock.Elapsed.TotalSeconds < PresentationUiSettleSeconds)
                {
                    return;
                }
                rowCameraAwayObserved = rowCameraObservationCount > 0 && rowCameraFinalTargetResidual <= 0.50d;
                CaptureMilestone("camera-away");

                RequireSelectionManager().SelectUnit(mount.View, true, true, false);
                rowSelectionMountNormalized = RequireSelectionManager().SelectedUnits.Count == 1 &&
                    RequireSelectionManager().SelectedUnits[0] == rider;
                Game.Instance.CameraController.Follower.Follow(rider);
                cameraExpectedUnit = rider;
                ResetCameraObservationWindow();
                phaseClock.Restart();
                rowPhase = 3;
                return;
            }
            if (rowPhase == 3)
            {
                ObserveCamera(cameraExpectedUnit);
                if (phaseClock.Elapsed.TotalSeconds < PresentationUiSettleSeconds)
                {
                    return;
                }
                rowCameraBackObserved = rowCameraObservationCount > 0 && rowCameraFinalTargetResidual <= 0.50d;
                CaptureMilestone("camera-back");
                assertions.Check(rowCameraAwayObserved && rowCameraBackObserved && rowSelectionMountNormalized,
                    "Native camera target followed selection away and returned to the rider after mounted-Mammoth normalization.",
                    "Camera target or mounted-Mammoth selection normalization did not complete away/back coherently.");
                assertions.Check(rowCameraMaximumTargetResidual <= 1.50d,
                    "Native camera target remained within the bounded moving-follow residual.",
                    "Camera target residual reached " + rowCameraMaximumTargetResidual.ToString("0.000", CultureInfo.InvariantCulture) + " world units.");
                AssertRowMovementQuality();
                AssertPoseTechnicalQuality();
                BeginCleanup(CleanupTrigger.Manual);
            }
        }

        private bool RunMountedRiderGroundingRegressionProbe()
        {
            var failuresBefore = assertions.FailureCount;
            var suppressionCountBefore = relationship.RiderGroundPlacementSuppressionCount;
            var riderViewPositionBefore = rider.View.transform.position;
            var riderEntityPositionBefore = rider.Position;

            rider.View.ForcePlaceAboveGround();

            var suppressionCountAfter = relationship.RiderGroundPlacementSuppressionCount;
            var viewDelta = Vector3.Distance(riderViewPositionBefore, rider.View.transform.position);
            var entityDelta = Vector3.Distance(riderEntityPositionBefore, rider.Position);
            assertions.Check(suppressionCountAfter == suppressionCountBefore + 1L,
                "The exact mounted-rider grounding call was intercepted once.",
                "The exact mounted-rider grounding call was not intercepted exactly once; before/after=" +
                suppressionCountBefore + "/" + suppressionCountAfter + ".");
            assertions.Check(viewDelta <= 0.000001f && entityDelta <= 0.000001f,
                "The intercepted grounding call left rider view and entity positions unchanged.",
                "The intercepted grounding call changed rider view/entity position by " +
                viewDelta.ToString("0.000000", CultureInfo.InvariantCulture) + "/" +
                entityDelta.ToString("0.000000", CultureInfo.InvariantCulture) + " world units.");
            logger.Info("Mounted-rider grounding regression probe: suppression before/after=" +
                suppressionCountBefore + "/" + suppressionCountAfter +
                ", view/entity delta=" + viewDelta.ToString("0.000000", CultureInfo.InvariantCulture) + "/" +
                entityDelta.ToString("0.000000", CultureInfo.InvariantCulture) + ".");
            return assertions.FailureCount == failuresBefore;
        }

        private bool BeginFormationExercise()
        {
            nonPairUnit = FindIdleNonPairControllable();
            assertions.Check(nonPairUnit != null,
                "A directly controllable non-pair formation member was available.",
                "No directly controllable non-pair unit was available for formation qualification.");
            if (nonPairUnit == null)
            {
                return false;
            }
            nonPairSnapshot = NonPairSnapshot.Capture(nonPairUnit);
            assertions.Check(nonPairSnapshot != null,
                "Idle non-pair movement snapshot was captured before formation movement.",
                "Idle non-pair movement snapshot could not be captured.");
            if (nonPairSnapshot == null)
            {
                return false;
            }
            requiredPairNonPairSeparation = Math.Max(0.10d, mount.Corpulence + nonPairUnit.Corpulence);
            RequireSelectionManager().MultiSelect(new[] { rider.View, nonPairUnit.View }, false);
            rowFormationSelectionNormalized = RequireSelectionManager().SelectedUnits.Contains(rider) &&
                RequireSelectionManager().SelectedUnits.Contains(nonPairUnit) &&
                !RequireSelectionManager().SelectedUnits.Contains(mount);
            assertions.Check(rowFormationSelectionNormalized,
                "Formation selection contains rider and one non-pair unit, not the mount.",
                "Formation selection was not normalized to rider plus one non-pair unit.");
            uninvolvedCommands = CaptureUninvolvedMoveCommands(nonPairUnit);
            CaptureMilestone("formation");
            BeginRadialNavigation(NavigationMode.Formation, null, "formation");
            return true;
        }

        private void AssertFormationExercise()
        {
            assertions.Check(nonPairMovedDistance >= 1.0d,
                "Selected non-pair formation member made measurable progress.",
                "Selected non-pair formation member did not make measurable progress.");
            assertions.Check(rowNonPairInterferenceCount == 0,
                "No unselected non-pair movement command was changed.",
                "Observed " + rowNonPairInterferenceCount + " unselected non-pair command interference event(s).");
            assertions.Check(mountFinalTargetDistance <= ReachTolerance &&
                    navigationEndpointDistance.MinimumObservedDistance <= ReachTolerance &&
                    nonPairFinalTargetDistance <= ReachTolerance && nonPairBestTargetDistance <= ReachTolerance,
                "Both authoritative mount and selected non-pair member finished within formation target tolerance.",
                "Formation target residuals exceeded tolerance: mount final/best=" +
                    mountFinalTargetDistance.ToString("0.000", CultureInfo.InvariantCulture) + "/" +
                    navigationEndpointDistance.MinimumObservedDistance.ToString("0.000", CultureInfo.InvariantCulture) +
                    ", non-pair final/best=" + nonPairFinalTargetDistance.ToString("0.000", CultureInfo.InvariantCulture) + "/" +
                    nonPairBestTargetDistance.ToString("0.000", CultureInfo.InvariantCulture) + ".");
            assertions.Check(minimumPairNonPairSeparation >= requiredPairNonPairSeparation,
                "Formation members retained non-overlap clearance derived from both units' corpulence.",
                "Formation separation was " + minimumPairNonPairSeparation.ToString("0.000", CultureInfo.InvariantCulture) +
                    " but requires " + requiredPairNonPairSeparation.ToString("0.000", CultureInfo.InvariantCulture) + ".");
        }

        private void ObservePose()
        {
            var runtime = relationship.Runtime;
            rowPoseObservationCount++;
            if (runtime.PoseHealthy)
            {
                rowPoseHealthyObservationCount++;
            }
            if (runtime.PoseFrameApplied)
            {
                rowPoseFrameAppliedObservationCount++;
            }
            var poseApplicationFrameCount = runtime.PoseApplicationFrameCount;
            rowPoseAverageApplyMicroseconds = PresentationRuntimeEvidencePolicy.SelectLatestCumulativeAverage(
                rowPoseApplicationFrameCount,
                rowPoseAverageApplyMicroseconds,
                poseApplicationFrameCount,
                runtime.PoseAverageApplyMicroseconds);
            rowPoseApplicationFrameCount = Math.Max(rowPoseApplicationFrameCount, poseApplicationFrameCount);
            rowPoseFootTargetClampCount = Math.Max(rowPoseFootTargetClampCount, runtime.PoseFootTargetClampCount);
            rowPoseMaximumFootTargetResidual = Math.Max(rowPoseMaximumFootTargetResidual, runtime.PoseMaximumFootTargetResidualWorldUnits);
            rowPoseMaximumKneeTargetResidual = Math.Max(rowPoseMaximumKneeTargetResidual, runtime.PoseMaximumKneeTargetResidualWorldUnits);
            rowPoseMaximumSegmentLengthResidual = Math.Max(rowPoseMaximumSegmentLengthResidual, runtime.PoseMaximumSegmentLengthResidualWorldUnits);
            rowPoseMaximumApplyMicroseconds = Math.Max(rowPoseMaximumApplyMicroseconds, runtime.PoseMaximumApplyMicroseconds);
            rowPoseProfileId = runtime.PoseProfileId ?? rowPoseProfileId;
            rowPoseBoneInventory = runtime.PoseBoneInventory ?? rowPoseBoneInventory;
            rowPoseFailure = runtime.PoseFailure ?? rowPoseFailure;
            rowPoseMaximumComponentCount = Math.Max(rowPoseMaximumComponentCount, runtime.PoseComponentCount);
            rowPoseMaximumBoneCount = Math.Max(rowPoseMaximumBoneCount, runtime.PoseBoneCount);

            var view = rider?.View;
            var avatar = view?.CharacterAvatar;
            if (view == null || avatar == null)
            {
                return;
            }
            var root = avatar.transform;
            var pelvisTransform = FindUniqueTransform(root, "Pelvis");
            var leftFoot = FindUniqueTransform(root, "L_foot");
            var rightFoot = FindUniqueTransform(root, "R_foot");
            if (pelvisTransform == null || leftFoot == null || rightFoot == null)
            {
                return;
            }

            var pelvisLocal = view.transform.InverseTransformPoint(pelvisTransform.position);
            var leftLocal = view.transform.InverseTransformPoint(leftFoot.position);
            var rightLocal = view.transform.InverseTransformPoint(rightFoot.position);
            if (previousPoseSampleAvailable)
            {
                rowPoseMaximumPelvisLocalFrameDelta = Math.Max(rowPoseMaximumPelvisLocalFrameDelta, Vector3.Distance(previousPosePelvisLocal, pelvisLocal));
                rowPoseMaximumLeftFootLocalFrameDelta = Math.Max(rowPoseMaximumLeftFootLocalFrameDelta, Vector3.Distance(previousPoseLeftFootLocal, leftLocal));
                rowPoseMaximumRightFootLocalFrameDelta = Math.Max(rowPoseMaximumRightFootLocalFrameDelta, Vector3.Distance(previousPoseRightFootLocal, rightLocal));
            }
            previousPosePelvisLocal = pelvisLocal;
            previousPoseLeftFootLocal = leftLocal;
            previousPoseRightFootLocal = rightLocal;
            previousPoseSampleAvailable = true;
        }

        private void AssertPoseTechnicalQuality()
        {
            var runtime = relationship.Runtime;
            assertions.Check(rowPoseObservationCount > 0 && rowPoseHealthyObservationCount == rowPoseObservationCount &&
                    rowPoseApplicationFrameCount > 0 && string.IsNullOrEmpty(rowPoseFailure),
                "Pose adapter remained healthy and produced applied-frame telemetry throughout the mounted observation.",
                "Pose health/frame telemetry was incomplete: observations/healthy/applied=" +
                    rowPoseObservationCount + "/" + rowPoseHealthyObservationCount + "/" + rowPoseApplicationFrameCount +
                    ", failure=" + (rowPoseFailure ?? "none") + ".");
            assertions.Check(runtime.PoseConfigured && runtime.PoseHealthy &&
                    rowPoseMaximumComponentCount == pairSnapshot.RiderPoseComponentCount + 1 &&
                    rowPoseMaximumBoneCount == 7 &&
                    string.Equals(rowPoseProfileId, "medium-humanoid-mammoth-v1", StringComparison.Ordinal),
                "Pose ownership stayed scoped to one exact seven-bone deterministic profile.",
                "Pose ownership/profile changed during observation: components/bones/profile=" +
                    rowPoseMaximumComponentCount + "/" + rowPoseMaximumBoneCount + "/" + (rowPoseProfileId ?? "null") + ".");
            assertions.Check(rowPoseMaximumFootTargetResidual <= MaximumPoseTargetResidualWorldUnits &&
                    rowPoseMaximumKneeTargetResidual <= MaximumPoseTargetResidualWorldUnits &&
                    rowPoseMaximumSegmentLengthResidual <= MaximumPoseSegmentResidualWorldUnits,
                "Analytical leg targets and segment lengths remained within bounded residuals.",
                "Pose residual exceeded its bound: foot/knee/segment=" +
                    rowPoseMaximumFootTargetResidual.ToString("0.000000", CultureInfo.InvariantCulture) + "/" +
                    rowPoseMaximumKneeTargetResidual.ToString("0.000000", CultureInfo.InvariantCulture) + "/" +
                    rowPoseMaximumSegmentLengthResidual.ToString("0.000000", CultureInfo.InvariantCulture) + ".");
            assertions.Check(rowPoseMaximumApplyMicroseconds <= MaximumPoseApplyMicroseconds &&
                    rowPoseAverageApplyMicroseconds <= MaximumPoseAverageApplyMicroseconds,
                "Procedural pose frame cost remained within the technical bound.",
                "Pose frame cost exceeded its bound: max/average=" +
                    rowPoseMaximumApplyMicroseconds.ToString("0.0", CultureInfo.InvariantCulture) + "/" +
                    rowPoseAverageApplyMicroseconds.ToString("0.0", CultureInfo.InvariantCulture) + " microseconds.");
        }

        private void AcquireMountSpeedLease()
        {
            if (mountSpeedLeaseOwned)
            {
                throw new InvalidOperationException("A mount-speed observation lease is already active.");
            }
            var agent = mount?.View?.AgentASP;
            if (agent == null)
            {
                throw new InvalidOperationException("The exact Mammoth stock movement agent is unavailable for walk/run observation.");
            }
            originalMountMaxSpeedOverride = agent.MaxSpeedOverride;
            originalMountEffectiveMaxSpeed = agent.MaxSpeed;
            mountSpeedLeaseOwned = true;
        }

        private EquipmentSetEvidence CaptureEquipmentSetEvidence(int index)
        {
            var set = rider.Body.HandsEquipmentSets[index];
            var primaryItem = set.PrimaryHand.MaybeItem;
            var secondaryItem = set.SecondaryHand.MaybeItem;
            var primaryWeapon = set.PrimaryHand.MaybeWeapon;
            return new EquipmentSetEvidence
            {
                Index = index,
                IsOriginal = index == originalEquipmentSetIndex,
                IsEmpty = set.IsEmpty(),
                PrimaryType = primaryItem == null ? null : primaryItem.GetType().FullName,
                PrimaryBlueprintGuid = primaryItem?.Blueprint?.AssetGuid,
                SecondaryType = secondaryItem == null ? null : secondaryItem.GetType().FullName,
                SecondaryBlueprintGuid = secondaryItem?.Blueprint?.AssetGuid,
                OneHandedWeapon = primaryWeapon != null && !primaryWeapon.Blueprint.IsTwoHanded && !primaryWeapon.Blueprint.IsNatural,
                TwoHandedWeapon = primaryWeapon != null && primaryWeapon.Blueprint.IsTwoHanded,
                Shield = set.SecondaryHand.HasShield,
                PoseHealthy = relationship.Runtime.PoseHealthy,
                PoseFrameCount = relationship.Runtime.PoseApplicationFrameCount
            };
        }

        private UiOwnershipEvidence ObserveUiOwnership(string phase, UnitEntityData expected)
        {
            var observation = new UiOwnershipEvidence
            {
                Phase = phase,
                ExpectedUnitId = expected == null ? null : expected.UniqueId
            };
            try
            {
                var selection = RequireSelectionManager();
                observation.IsExactlySelected = expected != null && selection.SelectedUnits.Count == 1 && selection.SelectedUnits[0] == expected;

                var actionBar = ActionBarManager.Instance;
                var selectedField = typeof(ActionBarManager).GetField("m_Selected", BindingFlags.Instance | BindingFlags.NonPublic);
                var actionBarSelected = selectedField == null || actionBar == null ? null : selectedField.GetValue(actionBar) as UnitEntityData;
                observation.ActionBarSelectedUnitId = actionBarSelected == null ? null : actionBarSelected.UniqueId;
                observation.ActionBarActive = actionBar != null && actionBar.isActiveAndEnabled && actionBar.gameObject.activeInHierarchy;
                observation.ActionBarOwned = actionBarSelected == expected && observation.ActionBarActive;

                var portraitUnitField = typeof(GroupCharacterPortraitController).GetField("m_Unit", BindingFlags.Instance | BindingFlags.NonPublic);
                var portraitSelectionSpriteField = typeof(GroupCharacterPortraitController).GetField("m_SelectionSprite", BindingFlags.Instance | BindingFlags.NonPublic);
                var portraitFrameField = typeof(GroupCharacterPortraitController).GetField("Frame", BindingFlags.Instance | BindingFlags.Public);
                var portrait = Resources.FindObjectsOfTypeAll<GroupCharacterPortraitController>()
                    .FirstOrDefault(candidate => candidate != null && portraitUnitField != null && portraitUnitField.GetValue(candidate) == expected);
                observation.PortraitControllerCount = Resources.FindObjectsOfTypeAll<GroupCharacterPortraitController>()
                    .Count(candidate => candidate != null && portraitUnitField != null && portraitUnitField.GetValue(candidate) == expected);
                var selectedSprite = portrait == null || portraitSelectionSpriteField == null
                    ? null
                    : portraitSelectionSpriteField.GetValue(portrait) as Sprite;
                var frame = portrait == null || portraitFrameField == null ? null : portraitFrameField.GetValue(portrait) as Component;
                var currentSprite = frame == null ? null : frame.GetType().GetProperty("sprite", BindingFlags.Instance | BindingFlags.Public)?.GetValue(frame, null) as Sprite;
                observation.PortraitSelected = portrait != null && frame != null && portrait.gameObject.activeInHierarchy &&
                    selectedSprite != null && currentSprite == selectedSprite;

                var decal = expected?.View == null
                    ? null
                    : expected.View.GetComponentsInChildren<CharacterUIDecal>(true).FirstOrDefault(candidate => candidate != null && candidate.Unit == expected);
                observation.SelectionCircleCount = expected?.View == null
                    ? 0
                    : expected.View.GetComponentsInChildren<CharacterUIDecal>(true).Count(candidate => candidate != null && candidate.Unit == expected);
                observation.SelectionCircleSelected = decal != null && decal.Select != null && decal.Select.activeInHierarchy &&
                    decal.transform.IsChildOf(expected.View.transform);
            }
            catch (Exception exception)
            {
                observation.Error = exception.GetType().Name + ": " + exception.Message;
                rowUiObservationFailure = rowUiObservationFailure ?? observation.Error;
            }
            uiObservations.Add(observation);
            return observation;
        }

        private void ObserveCamera(UnitEntityData expected)
        {
            if (expected == null || Game.Instance?.UI == null)
            {
                return;
            }
            var rig = Game.Instance.UI.GetCameraRig();
            if (rig == null)
            {
                return;
            }
            var targetResidual = PlanarDistance(rig.GetPosition(), expected.Position);
            var rigResidual = PlanarDistance(rig.transform.position, expected.Position);
            rowCameraObservationCount++;
            rowCameraTotalObservationCount++;
            rowCameraMinimumTargetResidual = Math.Min(rowCameraMinimumTargetResidual, targetResidual);
            rowCameraMaximumTargetResidual = Math.Max(rowCameraMaximumTargetResidual, targetResidual);
            rowCameraFinalTargetResidual = targetResidual;
            rowCameraMinimumRigResidual = Math.Min(rowCameraMinimumRigResidual, rigResidual);
            rowCameraMaximumRigResidual = Math.Max(rowCameraMaximumRigResidual, rigResidual);
        }

        private void ResetCameraObservationWindow()
        {
            rowCameraObservationCount = 0;
            rowCameraMinimumTargetResidual = double.MaxValue;
            rowCameraFinalTargetResidual = double.MaxValue;
            rowCameraMinimumRigResidual = double.MaxValue;
        }

        private bool RestoreDistanceDoorFixtureLease()
        {
            if (!distanceDoorFixtureLeaseCaptured)
            {
                return true;
            }
            if (selectedDoor == null)
            {
                RecordPresentationLeaseFailure("Distance-door fixture lease lost its exact StandardDoor reference.");
                return false;
            }

            try
            {
                if (selectedDoor.GetState() != distanceDoorFixtureOriginalOpen)
                {
                    if (!selectedDoor.Enabled)
                    {
                        selectedDoor.Enabled = true;
                    }
                    selectedDoor.Open();
                }
                selectedDoor.Enabled = distanceDoorFixtureOriginalEnabled;
                distanceDoorFixtureRestored = MountedDistanceDoorFixturePolicy.IsExactlyRestored(
                    distanceDoorFixtureLeaseCaptured,
                    distanceDoorFixtureOriginalOpen,
                    distanceDoorFixtureOriginalEnabled,
                    selectedDoor.GetState(),
                    selectedDoor.Enabled);
                if (!distanceDoorFixtureRestored)
                {
                    RecordPresentationLeaseFailure("Distance-door fixture lease did not restore exact open/enabled state.");
                }
                return distanceDoorFixtureRestored;
            }
            catch (Exception exception)
            {
                RecordPresentationLeaseFailure("Distance-door fixture lease restoration failed: " +
                    exception.GetType().Name + ": " + exception.Message);
                return false;
            }
        }

        private bool RestorePresentationTestLeases()
        {
            var restored = true;
            if (equipmentSetLeaseOwned)
            {
                try
                {
                    if (rider?.Body == null)
                    {
                        throw new InvalidOperationException("Rider body disappeared before equipment-set restoration.");
                    }
                    rider.Body.CurrentHandEquipmentSetIndex = originalEquipmentSetIndex;
                    if (rider.Body.CurrentHandEquipmentSetIndex != originalEquipmentSetIndex)
                    {
                        throw new InvalidOperationException("Rider equipment-set index did not match its captured value.");
                    }
                    equipmentSetLeaseOwned = false;
                }
                catch (Exception exception)
                {
                    restored = false;
                    RecordPresentationLeaseFailure("Equipment-set observation lease restoration failed: " + exception.GetType().Name + ": " + exception.Message);
                }
            }
            if (mountSpeedLeaseOwned)
            {
                try
                {
                    if (mount?.View?.AgentASP == null)
                    {
                        throw new InvalidOperationException("Mammoth movement agent disappeared before speed restoration.");
                    }
                    mount.View.AgentASP.MaxSpeedOverride = originalMountMaxSpeedOverride;
                    if (mount.View.AgentASP.MaxSpeedOverride != originalMountMaxSpeedOverride)
                    {
                        throw new InvalidOperationException("Mammoth MaxSpeedOverride did not match its captured value.");
                    }
                    mountSpeedLeaseOwned = false;
                }
                catch (Exception exception)
                {
                    restored = false;
                    RecordPresentationLeaseFailure("Walk/run speed lease restoration failed: " + exception.GetType().Name + ": " + exception.Message);
                }
            }
            if (cameraFollowerLeaseOwned)
            {
                try
                {
                    cameraFollowerSnapshot.Restore();
                    cameraFollowerLeaseOwned = false;
                }
                catch (Exception exception)
                {
                    restored = false;
                    RecordPresentationLeaseFailure("Native camera-follower lease restoration failed: " + exception.GetType().Name + ": " + exception.Message);
                }
            }
            return restored;
        }

        private void RecordPresentationLeaseFailure(string message)
        {
            if (assertions != null && currentRow != null)
            {
                assertions.Fail(message);
            }
            else
            {
                errors.Add(message);
            }
        }

        private bool MountPair()
        {
            var result = relationship.MountAutomationPair();
            assertions.Check(result.Succeeded,
                "Exact automation pair mounted.",
                "Exact automation pair mount failed: " + FormatTransitionErrors(result));
            assertions.Check(relationship.State == RelationshipState.Mounted,
                "Relationship entered Mounted.",
                "Relationship state after mount was " + relationship.State + ".");
            if (!result.Succeeded || relationship.State != RelationshipState.Mounted)
            {
                return false;
            }
            rowMountedAtLeastOnce = true;

            var runtime = relationship.Runtime;
            assertions.Check(pairSnapshot.RiderView.AgentASP == pairSnapshot.RiderStockAgent && !pairSnapshot.RiderStockAgent.enabled,
                "Rider exact stock agent is disabled while mounted.",
                "Rider stock movement authority was not disabled.");
            assertions.Check(pairSnapshot.RiderStockAgent.AvoidanceDisabled,
                "Rider avoidance is disabled under the mounted lease.",
                "Rider avoidance lease was not acquired.");
            assertions.Check(pairSnapshot.RiderView.AgentOverride == runtime.MovementAgent && runtime.MovementAgent != null,
                "Rider owns only the scoped synchronization override.",
                "Rider synchronization override is missing or replaced.");
            assertions.Check(runtime.PresentationAttachmentLeaseActive && runtime.RiderParentMatchesAttachment,
                "Rider view owns one scoped root-projected position attachment lease.",
                "Rider view position attachment lease is missing or has the wrong parent.");
            assertions.Check(runtime.PoseConfigured && runtime.PoseHealthy &&
                    runtime.PoseComponentCount == pairSnapshot.RiderPoseComponentCount + 1 &&
                    runtime.PoseBoneCount == 7 &&
                    string.Equals(runtime.PoseProfileId, "medium-humanoid-mammoth-v1", StringComparison.Ordinal),
                "Rider view owns exactly one healthy seven-bone Medium-humanoid Mammoth pose adapter.",
                "Rider pose adapter count, health, profile, or typed bone inventory was not exact: " +
                    (runtime.PoseFailure ?? "no adapter failure detail"));
            assertions.Check(pairSnapshot.MountView.AgentASP == pairSnapshot.MountStockAgent && pairSnapshot.MountStockAgent.enabled && pairSnapshot.MountView.AgentOverride == null,
                "Mammoth stock agent is the sole authoritative mover.",
                "Mammoth stock movement authority is unavailable or overridden.");
            return true;
        }

        private void BeginRadialNavigation(
            NavigationMode mode,
            Func<Vector3, bool> directionFilter,
            string movingMilestone,
            bool preferLocalCandidates = false)
        {
            var candidates = BuildRadialCandidates(mount.Position, mount.Orientation, preferLocalCandidates);
            BeginNavigation(mode, candidates, directionFilter, false, movingMilestone);
        }

        private void BeginExactNavigation(NavigationMode mode, Vector3 destination, bool strictDoorPath, string movingMilestone)
        {
            BeginNavigation(mode, new[] { destination }, null, strictDoorPath, movingMilestone);
        }

        private void BeginNavigation(NavigationMode mode, IEnumerable<Vector3> candidates, Func<Vector3, bool> directionFilter, bool strictDoorPath, string movingMilestone)
        {
            if (navigationStage != NavigationStage.None && navigationStage != NavigationStage.Complete)
            {
                throw new InvalidOperationException("A navigation leg is already active.");
            }
            ResetNavigationMetrics();
            navigationMode = mode;
            navigationStage = NavigationStage.Searching;
            probeCandidates.Clear();
            probeCandidates.AddRange(candidates.Where(candidate => directionFilter == null || directionFilter(candidate)));
            probeDirectionFilter = directionFilter;
            probeDoorStrict = strictDoorPath;
            probeIndex = 0;
            probeGeneration++;
            probePending = false;
            probeCallbackReady = false;
            probeRejections.Clear();
            phaseClock.Restart();
            navigationMovingCaptureTaken = false;
            stopEarlyCaptureBoundary.Reset();
            navigationMilestone = movingMilestone;
            if (probeCandidates.Count == 0)
            {
                FailCurrent("No deterministic navigation candidate satisfied the requested direction constraint.");
                navigationStage = NavigationStage.Failed;
            }
        }

        private string navigationMilestone;

        private bool PollNavigation()
        {
            if (!ContinueAfterNavigationBoundary())
            {
                return false;
            }

            if (navigationStage == NavigationStage.Failed)
            {
                BeginCleanup(CleanupTrigger.Exception);
                return false;
            }

            if (navigationStage == NavigationStage.Searching)
            {
                if (!PollPathProbe())
                {
                    return false;
                }
                navigationDestination = probeEndpoint;
                IssueSelectedMovementCommand();
                if (navigationStage == NavigationStage.Failed)
                {
                    BeginCleanup(CleanupTrigger.Exception);
                    return false;
                }
                return false;
            }

            if (navigationStage == NavigationStage.Moving || navigationStage == NavigationStage.Pausing || navigationStage == NavigationStage.Stabilizing)
            {
                ObserveNavigation();
            }

            if (navigationStage == NavigationStage.Moving)
            {
                if (suiteClock.Elapsed.TotalSeconds - navigationStartedAt > MovementTimeoutSeconds)
                {
                    FailCurrent("Authoritative mount movement exceeded its " + MovementTimeoutSeconds.ToString("0", CultureInfo.InvariantCulture) + " second monotonic deadline.");
                    navigationStage = NavigationStage.Failed;
                    BeginCleanup(CleanupTrigger.Exception);
                    return false;
                }

                if (navigationMode == NavigationMode.StopEarly && navigationMovedDistance >= 0.75d)
                {
                    var stopCaptureDecision = stopEarlyCaptureBoundary.Observe(true, navigationMovingCaptureTaken);
                    if (stopCaptureDecision == StopEarlyCaptureDecision.CaptureAndWait)
                    {
                        navigationMovingCaptureTaken = true;
                        CaptureMilestone(navigationMilestone);
                    }
                    if (stopCaptureDecision != StopEarlyCaptureDecision.Stop)
                    {
                        return false;
                    }
                    RequireSelectionManager().Stop();
                    rowStopCommandIssuedCount++;
                    navigationStablePosition = mount.Position;
                    navigationStableStartedAt = suiteClock.Elapsed.TotalSeconds;
                    navigationStage = NavigationStage.Stabilizing;
                    return false;
                }

                if (navigationMode == NavigationMode.PauseResume && !navigationPauseRequested && navigationMovedDistance >= 0.75d)
                {
                    navigationPauseRequested = true;
                    Game.Instance.IsPaused = true;
                    rowPauseEntered = Game.Instance.IsPaused;
                    navigationPauseStartedAt = suiteClock.Elapsed.TotalSeconds;
                    navigationPausePosition = mount.Position;
                    navigationStage = NavigationStage.Pausing;
                    CaptureMilestone("paused");
                    return false;
                }

                if (HasReachedNavigationDestination())
                {
                    RequireSelectionManager().Stop();
                    navigationStablePosition = mount.Position;
                    navigationStableStartedAt = suiteClock.Elapsed.TotalSeconds;
                    navigationStage = NavigationStage.Stabilizing;
                }
                return false;
            }

            if (navigationStage == NavigationStage.Pausing)
            {
                navigationPauseDrift = Math.Max(navigationPauseDrift, PlanarDistance(navigationPausePosition, mount.Position));
                rowPauseMaximumDrift = Math.Max(rowPauseMaximumDrift, navigationPauseDrift);
                if (!Game.Instance.IsPaused)
                {
                    if (suiteClock.Elapsed.TotalSeconds - navigationPauseStartedAt > 2.0d)
                    {
                        FailCurrent("Game did not enter Pause within the bounded real-clock window.");
                        navigationStage = NavigationStage.Failed;
                        BeginCleanup(CleanupTrigger.Exception);
                    }
                    return false;
                }
                if (suiteClock.Elapsed.TotalSeconds - navigationPauseStartedAt < PauseObservationSeconds)
                {
                    return false;
                }
                rowPauseObservationSeconds = suiteClock.Elapsed.TotalSeconds - navigationPauseStartedAt;
                Game.Instance.IsPaused = false;
                rowPauseExited = !Game.Instance.IsPaused;
                navigationStage = NavigationStage.Moving;
                return false;
            }

            if (navigationStage == NavigationStage.Stabilizing)
            {
                navigationMaximumStationaryDrift = Math.Max(navigationMaximumStationaryDrift, PlanarDistance(navigationStablePosition, mount.Position));
                if (suiteClock.Elapsed.TotalSeconds - navigationStableStartedAt < StableWindowSeconds)
                {
                    return false;
                }
                CompleteNavigationLeg();
                return true;
            }

            return navigationStage == NavigationStage.Complete;
        }

        private bool PollPathProbe()
        {
            if (phaseClock.Elapsed.TotalSeconds > PathProbeTimeoutSeconds)
            {
                FailCurrent("Path probe exceeded its " + PathProbeTimeoutSeconds.ToString("0", CultureInfo.InvariantCulture) + " second monotonic deadline. Rejections: " + FormatProbeRejections());
                navigationStage = NavigationStage.Failed;
                return false;
            }

            if (probeCallbackReady)
            {
                probeCallbackReady = false;
                probePending = false;
                if (probeCallbackAccepted)
                {
                    WriteEvidence(new PathProbeRecord
                    {
                        kind = "path-probe",
                        requested = PositionEvidence.From(probeRequested),
                        endpoint = PositionEvidence.From(probeEndpoint),
                        pathLength = probePathLength,
                        accepted = true,
                        strictDoor = probeDoorStrict
                    });
                    return true;
                }
                probeRejections.Add(probeCallbackReason ?? "path callback rejected without a reason");
            }

            if (probePending)
            {
                return false;
            }

            while (probeIndex < probeCandidates.Count)
            {
                var candidate = probeCandidates[probeIndex++];
                if (probeDirectionFilter != null && !probeDirectionFilter(candidate))
                {
                    continue;
                }
                var agent = mount?.View?.AgentASP;
                if (agent == null || !agent.enabled)
                {
                    FailCurrent("Mammoth stock movement agent became unavailable during path probing.");
                    navigationStage = NavigationStage.Failed;
                    return false;
                }
                probeRequested = candidate;
                probePending = true;
                var generation = probeGeneration;
                var returned = agent.FindPath(candidate, path => OnPathProbeCompleted(generation, candidate, path));
                if (returned == null)
                {
                    probePending = false;
                    probeRejections.Add("candidate " + FormatPosition(candidate) + " could not start because the stock agent had a pending path");
                    continue;
                }
                return false;
            }

            FailCurrent("No deterministic Mammoth navigation candidate passed bounded path validation. Rejections: " + FormatProbeRejections());
            navigationStage = NavigationStage.Failed;
            return false;
        }

        private bool ContinueAfterNavigationBoundary()
        {
            var transition = relationship.LastTransition;
            var pairUnitInCombat = (rider != null && rider.IsInCombat) || (mount != null && mount.IsInCombat);
            var partyInCombat = Game.Instance != null && Game.Instance.Player != null && Game.Instance.Player.IsInCombat;
            var relationshipMounted = relationship.State == RelationshipState.Mounted;
            var action = MovementNavigationBoundaryPolicy.Classify(
                navigationMode != NavigationMode.UnmountedControl,
                relationshipMounted,
                pairUnitInCombat,
                partyInCombat,
                transition != null && transition.Succeeded,
                transition == null ? (CleanupTrigger?)null : transition.Trigger);
            if (action == MovementNavigationBoundaryAction.Continue)
            {
                return true;
            }

            navigationBoundaryAction = action;
            navigationStage = NavigationStage.Failed;
            if (action == MovementNavigationBoundaryAction.AbortExternalCombat)
            {
                abortAfterExternalCombatCleanup =
                    MovementNavigationBoundaryPolicy.SuppressesRemainingOutOfCombatRows(action);
                FailCurrent(
                    "Out-of-combat movement was invalidated by proven CombatStarted cleanup; pairCombat=" + pairUnitInCombat +
                    ", partyCombat=" + partyInCombat + ", lastResult=" + relationship.LastResult + ".");
                BeginCleanup(CleanupTrigger.CombatStarted);
                return false;
            }

            FailCurrent("Expected-mounted navigation lost its mounted relationship; lastResult=" + relationship.LastResult + ".");
            BeginCleanup(CleanupTrigger.Exception);
            return false;
        }

        private void OnPathProbeCompleted(int generation, Vector3 requested, Pathfinding.Path path)
        {
            if (generation != probeGeneration || completed || disposed)
            {
                return;
            }

            probeCallbackAccepted = false;
            probePathLength = 0.0d;
            chunk4SlopeGroundProbe = null;
            if (path == null)
            {
                probeCallbackReason = "candidate " + FormatPosition(requested) + " returned a null path";
            }
            else if (path.error)
            {
                probeCallbackReason = "candidate " + FormatPosition(requested) + " returned path error: " + (path.errorLog ?? "unspecified") ;
            }
            else if (path.vectorPath == null || path.vectorPath.Count < 2)
            {
                probeCallbackReason = "candidate " + FormatPosition(requested) + " returned fewer than two path points";
            }
            else
            {
                for (var index = 1; index < path.vectorPath.Count; index++)
                {
                    probePathLength += PlanarDistance(path.vectorPath[index - 1], path.vectorPath[index]);
                }
                var endpoint = path.vectorPath[path.vectorPath.Count - 1];
                var direct = PlanarDistance(mount.Position, endpoint);
                var endpointError = PlanarDistance(requested, endpoint);
                var maximumDetour = probeDoorStrict ? direct * 2.5d + 3.0d : direct * 4.0d + 4.0d;
                if (!probeDoorStrict && direct < MinimumRadialDistance - 1.0f)
                {
                    probeCallbackReason = "candidate " + FormatPosition(requested) + " was too short (" + direct.ToString("0.00", CultureInfo.InvariantCulture) + ")";
                }
                else if (direct > MaximumRadialDistance * 3.0f)
                {
                    probeCallbackReason = "candidate " + FormatPosition(requested) + " endpoint was an outlier (" + direct.ToString("0.00", CultureInfo.InvariantCulture) + ")";
                }
                else if (endpointError > EndpointTolerance)
                {
                    probeCallbackReason = "candidate " + FormatPosition(requested) + " endpoint error was " + endpointError.ToString("0.00", CultureInfo.InvariantCulture);
                }
                else if (probePathLength > maximumDetour)
                {
                    probeCallbackReason = "candidate " + FormatPosition(requested) + " path detour was " + probePathLength.ToString("0.00", CultureInfo.InvariantCulture);
                }
                else if (currentRow == Chunk4SlopeRow && !Chunk4PathContainsSlope(path.vectorPath))
                {
                    probeCallbackReason = "Native ground projection has less than half a metre of elevation; not a slope candidate.";
                }
                else if (probeDoorStrict && selectedDoor != null && !PathCrossesSelectedDoor(path.vectorPath))
                {
                    probeCallbackReason = "candidate " + FormatPosition(requested) + " path did not cross the selected open StandardDoor plane within the bounded aperture proxy";
                }
                else
                {
                    probeEndpoint = endpoint;
                    probeCallbackAccepted = true;
                    probeCallbackReason = null;
                }
            }
            ObserveChunk4SlopeProbe(requested, path);
            probeCallbackReady = true;
        }

        private void IssueSelectedMovementCommand()
        {
            var mounted = relationship.State == RelationshipState.Mounted;
            var riderMoveBefore = rider.Commands.Move;
            var mountMoveBefore = mount.Commands.Move;
            if (navigationMode == NavigationMode.Formation)
            {
                nonPairStart = nonPairUnit.Position;
            }

            ClickGroundHandler.MoveSelectedUnitsToPoint(navigationDestination, false);
            TrackTouched(mount);
            ObserveUninvolvedCommands();
            navigationCommand = mount.Commands.Move;
            if (mount.Commands.Move != null)
            {
                navigationDestination = mount.Commands.Move.Target;
            }
            navigationStart = mount.Position;
            var initialTargetDistance = PlanarDistance(mount.Position, navigationDestination);
            navigationEndpointDistance.Start(initialTargetDistance, suiteClock.Elapsed.TotalSeconds);
            navigationPreviousDistance = initialTargetDistance;
            navigationStartedAt = suiteClock.Elapsed.TotalSeconds;
            navigationPath = mount.View.AgentASP.Path;
            navigationPathFirstObservedFrame = navigationPath == null ? -1 : Time.frameCount;

            if (mounted)
            {
                assertions.Check(rider.Commands.Move == null && riderMoveBefore == null,
                    "Rider received no ordinary UnitMoveTo command.",
                    "Rider received or retained an ordinary movement command.");
                assertions.Check(navigationCommand != null && !ReferenceEquals(navigationCommand, mountMoveBefore),
                    "Stock click routing issued a new UnitMoveTo to the Mammoth.",
                    "Stock click routing did not issue a new Mammoth UnitMoveTo.");
                AssertLiveMovementAuthority();
            }
            else
            {
                assertions.Check(relationship.State == RelationshipState.Unmounted,
                    "Door control remained unmounted.",
                    "Door control unexpectedly changed relationship state.");
                assertions.Check(navigationCommand != null && !ReferenceEquals(navigationCommand, mountMoveBefore),
                    "Stock click issued the unmounted Mammoth control command.",
                    "Unmounted Mammoth control command was not issued.");
                assertions.Check(rider.Commands.Move == riderMoveBefore,
                    "Unmounted Mammoth control did not command the rider.",
                    "Unmounted Mammoth control unexpectedly changed the rider command.");
            }

            if (navigationMode == NavigationMode.Formation)
            {
                TrackTouched(nonPairUnit);
                nonPairCommand = nonPairUnit.Commands.Move;
                assertions.Check(nonPairCommand != null,
                    "Selected non-pair member received its stock formation command.",
                    "Selected non-pair member did not receive a formation movement command.");
                if (nonPairUnit.Commands.Move != null)
                {
                    nonPairTarget = nonPairUnit.Commands.Move.Target;
                    nonPairBestTargetDistance = PlanarDistance(nonPairUnit.Position, nonPairTarget);
                }
            }

            navigationStage = navigationCommand == null ? NavigationStage.Failed : NavigationStage.Moving;
            if (navigationStage == NavigationStage.Failed)
            {
                FailCurrent("Movement command was absent immediately after stock click routing.");
            }
        }

        private void ObserveNavigation()
        {
            if (mount == null || mount.View == null || mount.View.AgentASP == null)
            {
                FailCurrent("Mammoth view or stock movement agent disappeared during navigation.");
                navigationStage = NavigationStage.Failed;
                return;
            }

            ObserveChunk4Slope();
            var position = mount.Position;
            var distance = PlanarDistance(position, navigationDestination);
            if (string.Equals(currentRow, "pose-walk-run", StringComparison.Ordinal) && mount.View.AgentASP.IsReallyMoving)
            {
                if (rowPhase == 1)
                {
                    rowWalkMovingSampleCount++;
                    rowWalkMaximumSpeed = Math.Max(rowWalkMaximumSpeed, mount.View.AgentASP.Speed);
                }
                else if (rowPhase == 2)
                {
                    rowRunMovingSampleCount++;
                    rowRunMaximumSpeed = Math.Max(rowRunMaximumSpeed, mount.View.AgentASP.Speed);
                }
            }
            navigationMovedDistance = Math.Max(navigationMovedDistance, PlanarDistance(navigationStart, position));
            navigationEndpointDistance.Observe(distance, suiteClock.Elapsed.TotalSeconds);
            if (distance + 0.05d < navigationPreviousDistance)
            {
                navigationWasApproaching = true;
                navigationAwayFrameRun = 0;
            }
            else if (distance > navigationPreviousDistance + 0.12d)
            {
                navigationAwayFrameRun++;
                if (navigationWasApproaching && navigationAwayFrameRun == 3)
                {
                    navigationOscillations++;
                    navigationWasApproaching = false;
                }
            }
            else
            {
                navigationAwayFrameRun = 0;
            }
            navigationPreviousDistance = distance;

            var currentPath = mount.View.AgentASP.Path;
            if (currentPath != null && navigationPath == null)
            {
                navigationPath = currentPath;
                navigationPathFirstObservedFrame = Time.frameCount;
            }
            else if (currentPath != null && navigationPath != null && !ReferenceEquals(currentPath, navigationPath))
            {
                var previousPath = navigationPath as Pathfinding.Path;
                var currentCommandAtReplacement = mount.Commands.Move;
                var astarPathAtReplacement = AstarPath.active;
                var tileHandlerLastUpdateFrame = Pathfinding.Util.TileHandler.LastUpdateFrame;
                var replacementObservedFrame = Time.frameCount;
                var previousPathFirstObservedNotNewerThanTileUpdateFrame =
                    navigationPathFirstObservedFrame >= 0 &&
                    navigationPathFirstObservedFrame <= tileHandlerLastUpdateFrame;
                var astarGraphUpdatesQueued = astarPathAtReplacement == null
                    ? (bool?)null
                    : astarPathAtReplacement.IsAnyGraphUpdatesQueued;
                var agentRepathNeeded = mount.View.AgentASP.RepathNeeded;
                var pathFailed = mount.View.AgentASP.PathFailed;
                var pathError = currentPath.error;
                var commandReferenceRetained = currentCommandAtReplacement != null &&
                    navigationCommand != null &&
                    ReferenceEquals(currentCommandAtReplacement, navigationCommand);
                var tileFrameAttributedRefresh =
                    (string.Equals(currentRow, "mounted-distance-door-interaction", StringComparison.Ordinal) ||
                     string.Equals(currentRow, "mounted-pair-doorway", StringComparison.Ordinal)) &&
                    previousPathFirstObservedNotNewerThanTileUpdateFrame &&
                    replacementObservedFrame > tileHandlerLastUpdateFrame &&
                    astarPathAtReplacement != null &&
                    astarGraphUpdatesQueued.HasValue &&
                    !astarGraphUpdatesQueued.Value &&
                    !agentRepathNeeded &&
                    !pathFailed &&
                    !pathError &&
                    commandReferenceRetained;
                navigationRepaths++;
                if (!tileFrameAttributedRefresh)
                {
                    navigationUnattributedRepaths++;
                }
                WriteEvidence(new NavigationPathReplacementRecord
                {
                    kind = "navigation-path-replacement",
                    replacementIndex = navigationRepaths,
                    previousPathId = previousPath == null ? (uint?)null : previousPath.pathID,
                    newPathId = currentPath.pathID,
                    previousPathFirstObservedFrame = navigationPathFirstObservedFrame,
                    replacementObservedFrame = replacementObservedFrame,
                    tileHandlerLastUpdateFrame = tileHandlerLastUpdateFrame,
                    previousPathFirstObservedNotNewerThanTileUpdateFrame = previousPathFirstObservedNotNewerThanTileUpdateFrame,
                    astarPathPresent = astarPathAtReplacement != null,
                    astarGraphUpdatesQueued = astarGraphUpdatesQueued,
                    agentRepathNeeded = agentRepathNeeded,
                    pathFailed = pathFailed,
                    pathError = pathError,
                    commandReferenceRetained = commandReferenceRetained,
                    commandType = currentCommandAtReplacement == null
                        ? null
                        : currentCommandAtReplacement.GetType().FullName
                });
                navigationPath = currentPath;
                navigationPathFirstObservedFrame = Time.frameCount;
            }

            var currentCommand = mount.Commands.Move;
            if (currentCommand != null && navigationCommand != null && !ReferenceEquals(currentCommand, navigationCommand))
            {
                navigationCommandReplacements++;
                navigationCommand = currentCommand;
            }

            if ((mount.View.AgentASP.WantsToMove || mount.View.AgentASP.IsReallyMoving) &&
                suiteClock.Elapsed.TotalSeconds - navigationEndpointDistance.LastProgressAtSeconds > 2.0d)
            {
                navigationMaximumStuckSeconds = Math.Max(
                    navigationMaximumStuckSeconds,
                    suiteClock.Elapsed.TotalSeconds - navigationEndpointDistance.LastProgressAtSeconds);
            }

            ObserveExpectedSelection();
            ObserveUninvolvedCommands();
            if (navigationMode == NavigationMode.Formation && nonPairUnit != null)
            {
                nonPairMovedDistance = Math.Max(nonPairMovedDistance, PlanarDistance(nonPairStart, nonPairUnit.Position));
                nonPairBestTargetDistance = Math.Min(nonPairBestTargetDistance, PlanarDistance(nonPairUnit.Position, nonPairTarget));
                minimumPairNonPairSeparation = Math.Min(minimumPairNonPairSeparation, PlanarDistance(mount.Position, nonPairUnit.Position));
            }

            if (!navigationMovingCaptureTaken && mount.View.AgentASP.IsReallyMoving)
            {
                navigationMovingCaptureTaken = true;
                CaptureMilestone(navigationMilestone);
            }
        }

        private bool HasReachedNavigationDestination()
        {
            if (navigationMode == NavigationMode.Formation)
            {
                if (nonPairUnit == null)
                {
                    return false;
                }
                mountFinalTargetDistance = PlanarDistance(mount.Position, navigationDestination);
                nonPairFinalTargetDistance = PlanarDistance(nonPairUnit.Position, nonPairTarget);
                var mountReached = mountFinalTargetDistance <= ReachTolerance &&
                    navigationEndpointDistance.MinimumObservedDistance <= ReachTolerance;
                var otherReached = nonPairFinalTargetDistance <= ReachTolerance && nonPairBestTargetDistance <= ReachTolerance;
                return mountReached && otherReached && navigationMovedDistance >= 1.0d && nonPairMovedDistance >= 1.0d;
            }
            return PlanarDistance(mount.Position, navigationDestination) <= ReachTolerance ||
                (mount.Commands.Move == null && navigationEndpointDistance.MinimumObservedDistance <= EndpointTolerance);
        }

        private void CompleteNavigationLeg()
        {
            if (navigationMode == NavigationMode.PauseResume && Game.Instance.IsPaused)
            {
                Game.Instance.IsPaused = false;
            }
            rowOscillations += navigationOscillations;
            rowUnexpectedRepaths += navigationRepaths;
            rowUnattributedRepaths += navigationUnattributedRepaths;
            rowCommandReplacements += navigationCommandReplacements;
            rowSelectionLosses += navigationSelectionLosses;
            rowMaximumStationaryDrift = Math.Max(rowMaximumStationaryDrift, navigationMaximumStationaryDrift);
            rowMaximumStuckSeconds = Math.Max(rowMaximumStuckSeconds, navigationMaximumStuckSeconds);
            rowWaypointCount++;
            mountFinalTargetDistance = PlanarDistance(mount.Position, navigationDestination);
            navigationEndpointDistance.Observe(mountFinalTargetDistance, suiteClock.Elapsed.TotalSeconds);
            if (navigationMode == NavigationMode.Formation && nonPairUnit != null)
            {
                nonPairFinalTargetDistance = PlanarDistance(nonPairUnit.Position, nonPairTarget);
                nonPairBestTargetDistance = Math.Min(nonPairBestTargetDistance, nonPairFinalTargetDistance);
                minimumPairNonPairSeparation = Math.Min(
                    minimumPairNonPairSeparation,
                    PlanarDistance(mount.Position, nonPairUnit.Position));
            }
            if (navigationMode != NavigationMode.StopEarly)
            {
                rowEndpointQualifiedWaypointCount++;
                rowMaximumCompletedLegFinalTargetDistance = Math.Max(
                    rowMaximumCompletedLegFinalTargetDistance,
                    mountFinalTargetDistance);
                rowMaximumCompletedLegBestTargetDistance = Math.Max(
                    rowMaximumCompletedLegBestTargetDistance,
                    navigationEndpointDistance.MinimumObservedDistance);
                assertions.Check(
                    mountFinalTargetDistance <= ReachTolerance &&
                    navigationEndpointDistance.MinimumObservedDistance <= ReachTolerance,
                    "Movement leg finished within the calibrated final and best target-distance tolerance.",
                    "Movement leg target distances exceeded the calibrated tolerance: final=" +
                    mountFinalTargetDistance.ToString("0.000", CultureInfo.InvariantCulture) +
                    ", best=" + navigationEndpointDistance.MinimumObservedDistance.ToString("0.000", CultureInfo.InvariantCulture) + ".");
            }
            if (previousLegDirection.sqrMagnitude > 0.01f)
            {
                rowMaximumTurnDegrees = Math.Max(rowMaximumTurnDegrees, Vector3.Angle(previousLegDirection, PlanarDirection(navigationStart, navigationDestination)));
            }
            assertions.Check(navigationMovedDistance >= (navigationMode == NavigationMode.StopEarly ? 0.75d : 1.0d),
                "Movement leg made measurable progress.",
                "Movement leg made only " + navigationMovedDistance.ToString("0.00", CultureInfo.InvariantCulture) + " world units of progress.");
            assertions.Check(navigationOscillations <= MaximumOscillations,
                "Movement leg remained within the oscillation bound.",
                "Movement leg observed " + navigationOscillations + " oscillations.");
            assertions.Check(navigationUnattributedRepaths <= MaximumUnexpectedRepaths,
                "Movement leg path replacements were frame-attributed or remained within the unexpected-repath bound.",
                "Movement leg observed " + navigationUnattributedRepaths + " unattributed path replacements (" +
                navigationRepaths + " raw).");
            assertions.Check(navigationCommandReplacements == 0,
                "Movement command was not unexpectedly replaced.",
                "Movement command was unexpectedly replaced " + navigationCommandReplacements + " time(s).");
            assertions.Check(navigationMaximumStuckSeconds <= 3.0d,
                "Movement leg remained within the stuck-duration bound.",
                "Movement leg was stuck for at least " + navigationMaximumStuckSeconds.ToString("0.00", CultureInfo.InvariantCulture) + " seconds.");
            assertions.Check(navigationMaximumStationaryDrift <= StationaryTolerance,
                "Post-stop drift remained within the calibrated bound.",
                "Post-stop drift reached " + navigationMaximumStationaryDrift.ToString("0.000", CultureInfo.InvariantCulture) + " world units.");
            navigationStage = NavigationStage.Complete;
        }

        private MovementSynchronizationSample rowFirstPhaseViolation;
        private long rowNativeMovementControllerUpdates;
        private long rowNativeMovingTicks;

        private void ObserveSynchronization()
        {
            var agent = relationship.Runtime.MovementAgent;
            if (agent == null)
            {
                return;
            }
            rowSynchronizationObservationCount++;
            if (rowFirstPhaseViolation == null) rowFirstPhaseViolation = agent.FirstPhaseViolation;
            rowNativeMovementControllerUpdates = agent.NativeMovementControllerUpdateCount;
            rowNativeMovingTicks = agent.NativeMovingTickCount;
            rowMaximumPreCorrectionResidual = Math.Max(rowMaximumPreCorrectionResidual, agent.MaximumPreCorrectionPositionResidualWorldUnits);
            rowMaximumInitialConfigurationResidual = Math.Max(rowMaximumInitialConfigurationResidual,
                agent.MaximumInitialConfigurationPreCorrectionPositionResidualWorldUnits);
            rowMaximumUpdatePreCorrectionResidual = Math.Max(rowMaximumUpdatePreCorrectionResidual, agent.MaximumUpdatePreCorrectionPositionResidualWorldUnits);
            rowMaximumLateUpdatePreCorrectionResidual = Math.Max(rowMaximumLateUpdatePreCorrectionResidual, agent.MaximumLateUpdatePreCorrectionPositionResidualWorldUnits);
            rowMaximumUpdatePreCorrectionRotation = Math.Max(rowMaximumUpdatePreCorrectionRotation, agent.MaximumUpdatePreCorrectionRotationResidualDegrees);
            rowMaximumLateUpdatePreCorrectionRotation = Math.Max(rowMaximumLateUpdatePreCorrectionRotation, agent.MaximumLateUpdatePreCorrectionRotationResidualDegrees);
            rowMaximumPostCorrectionResidual = Math.Max(rowMaximumPostCorrectionResidual, agent.MaximumPostCorrectionPositionResidualWorldUnits);
            rowMaximumPostCorrectionRotation = Math.Max(rowMaximumPostCorrectionRotation, agent.MaximumPostCorrectionRotationResidualDegrees);
            rowMaximumRawCurrentPositionResidual = Math.Max(rowMaximumRawCurrentPositionResidual, agent.MaximumPreCorrectionRawCurrentPositionResidualWorldUnits);
            rowMaximumUpdateRawCurrentPositionResidual = Math.Max(rowMaximumUpdateRawCurrentPositionResidual, agent.MaximumUpdatePreCorrectionRawCurrentPositionResidualWorldUnits);
            rowMaximumLateUpdateRawCurrentPositionResidual = Math.Max(rowMaximumLateUpdateRawCurrentPositionResidual, agent.MaximumLateUpdatePreCorrectionRawCurrentPositionResidualWorldUnits);
            rowMaximumViewCurrentPositionResidual = Math.Max(rowMaximumViewCurrentPositionResidual, agent.MaximumCalibratedViewCurrentPositionResidualWorldUnits);
            rowMaximumEntityRawCurrentPositionResidual = Math.Max(rowMaximumEntityRawCurrentPositionResidual, agent.MaximumCalibratedEntityRawCurrentPositionResidualWorldUnits);
            rowMaximumEntityPreviousAuthoritativePositionResidual = Math.Max(rowMaximumEntityPreviousAuthoritativePositionResidual, agent.MaximumCalibratedEntityPreviousAuthoritativePositionResidualWorldUnits);
            rowMaximumEntityPhaseAdjustedPositionResidual = Math.Max(rowMaximumEntityPhaseAdjustedPositionResidual, agent.MaximumCalibratedEntityPhaseAdjustedPositionResidualWorldUnits);
            rowMaximumAuthoritativePositionDelta = Math.Max(rowMaximumAuthoritativePositionDelta, agent.MaximumAuthoritativePositionDeltaWorldUnits);
            rowMaximumEntityRawPositionLagExcess = Math.Max(rowMaximumEntityRawPositionLagExcess, agent.MaximumEntityRawPositionLagExcessWorldUnits);
            rowPositionPhaseLagObservedCount = agent.PositionPhaseLagObservedCount;
            rowPositionPhaseLagPermittedCount = agent.PositionPhaseLagPermittedCount;
            rowPositionPhaseLagSameFrameUpdateReferenceCount = agent.PositionPhaseLagSameFrameUpdateReferenceCount;
            rowPositionPhaseLagEligibleReferenceCount = agent.PositionPhaseLagEligibleReferenceCount;
            rowPositionPhaseLagViolationCount = agent.PositionPhaseLagViolationCount;
            rowPositionPhaseLagRecoveryRequiredCount = agent.PositionPhaseLagRecoveryRequiredCount;
            rowPositionPhaseLagRecoveryUpdateCount = agent.PositionPhaseLagRecoveryUpdateCount;
            rowPositionPhaseLagRecoverySatisfiedCount = agent.PositionPhaseLagRecoverySatisfiedCount;
            rowPositionPhaseLagRecoveryRequiredEffectiveCount = agent.EffectivePositionPhaseLagRecoveryRequiredCount;
            rowPositionPhaseLagRecoveryUpdateOrBoundaryEffectiveCount = agent.EffectivePositionPhaseLagRecoveryUpdateOrBoundaryCount;
            rowPositionPhaseLagRecoverySatisfiedEffectiveCount = agent.EffectivePositionPhaseLagRecoverySatisfiedCount;
            rowPositionPhaseLagRecoveryViolationCount = agent.PositionPhaseLagRecoveryViolationCount;
            rowStationaryPositionCorrectionViolationCount = agent.StationaryPositionCorrectionViolationCount;
            rowOutstandingPositionPhaseLagRecoveryCount = agent.OutstandingPositionPhaseLagRecoveryCount;
            rowMaximumConsecutiveUnrecoveredPositionPhaseLagCount = agent.MaximumConsecutiveUnrecoveredPositionPhaseLagCount;
            rowMaximumViewCurrentYawResidual = Math.Max(rowMaximumViewCurrentYawResidual, agent.MaximumCalibratedViewCurrentYawResidualDegrees);
            rowMaximumFullViewCurrentRotationResidual = Math.Max(
                rowMaximumFullViewCurrentRotationResidual,
                agent.MaximumCalibratedFullViewCurrentRotationResidualDegrees);
            rowMaximumMountEntityRootYawResidual = Math.Max(rowMaximumMountEntityRootYawResidual, agent.MaximumCalibratedMountEntityRootYawResidualDegrees);
            rowMaximumEntityRawCurrentYawResidual = Math.Max(rowMaximumEntityRawCurrentYawResidual, agent.MaximumCalibratedEntityRawCurrentYawResidualDegrees);
            rowMaximumEntityPreviousAuthoritativeYawResidual = Math.Max(rowMaximumEntityPreviousAuthoritativeYawResidual, agent.MaximumCalibratedEntityPreviousAuthoritativeYawResidualDegrees);
            rowMaximumEntityPhaseAdjustedYawResidual = Math.Max(rowMaximumEntityPhaseAdjustedYawResidual, agent.MaximumCalibratedEntityPhaseAdjustedYawResidualDegrees);
            rowMaximumAuthoritativeYawDelta = Math.Max(rowMaximumAuthoritativeYawDelta, agent.MaximumAuthoritativeYawDeltaDegrees);
            rowMaximumEntityRawLagExcess = Math.Max(rowMaximumEntityRawLagExcess, agent.MaximumEntityRawLagExcessDegrees);
            rowPhaseLagObservedCount = agent.PhaseLagObservedCount;
            rowPhaseLagPermittedCount = agent.PhaseLagPermittedCount;
            rowPhaseLagSameFrameUpdateReferenceCount = agent.PhaseLagSameFrameUpdateReferenceCount;
            rowPhaseLagEligibleReferenceCount = agent.PhaseLagEligibleReferenceCount;
            rowPhaseLagViolationCount = agent.PhaseLagViolationCount;
            rowPhaseLagRecoveryRequiredCount = agent.PhaseLagRecoveryRequiredCount;
            rowPhaseLagRecoveryUpdateCount = agent.PhaseLagRecoveryUpdateCount;
            rowPhaseLagRecoverySatisfiedCount = agent.PhaseLagRecoverySatisfiedCount;
            rowPhaseLagRecoveryRequiredEffectiveCount = agent.EffectivePhaseLagRecoveryRequiredCount;
            rowPhaseLagRecoveryUpdateOrBoundaryEffectiveCount = agent.EffectivePhaseLagRecoveryUpdateOrBoundaryCount;
            rowPhaseLagRecoverySatisfiedEffectiveCount = agent.EffectivePhaseLagRecoverySatisfiedCount;
            rowPhaseLagRecoveryViolationCount = agent.PhaseLagRecoveryViolationCount;
            rowStationaryYawCorrectionViolationCount = agent.StationaryYawCorrectionViolationCount;
            rowOutstandingPhaseLagRecoveryCount = agent.OutstandingPhaseLagRecoveryCount;
            rowMaximumConsecutiveUnrecoveredPhaseLagCount = agent.MaximumConsecutiveUnrecoveredPhaseLagCount;
            rowStationaryBoundaryClosureAttemptCount = agent.StationaryBoundaryClosureAttemptCount;
            rowStationaryBoundaryClosureSucceededCount = agent.StationaryBoundaryClosureSucceededCount;
            rowStationaryBoundaryClosureFailedCount = agent.StationaryBoundaryClosureFailedCount;
            rowYawPhaseLagStationaryBoundaryClosureCount = agent.YawPhaseLagStationaryBoundaryClosureCount;
            rowPositionPhaseLagStationaryBoundaryClosureCount = agent.PositionPhaseLagStationaryBoundaryClosureCount;
            rowUpdateSampleCount = agent.UpdateSampleCount;
            rowLateUpdateSampleCount = agent.LateUpdateSampleCount;
            rowUpdateCorrectionCount = agent.UpdateCorrectionCount;
            rowLateUpdateCorrectionCount = agent.LateUpdateCorrectionCount;
            var qualification = agent.QualifySynchronization(
                rowSynchronizationObservationCount,
                settings.MaximumAnchorResidualWorldUnits,
                MaximumPostCorrectionRotationResidualDegrees);
            if (!rowSynchronizationFailureRecorded && (!qualification.PhaseOrderPositionSafetyPassed || !qualification.PhaseOrderYawSafetyPassed ||
                !qualification.PostCorrectionPositionPassed || !qualification.PostCorrectionRotationPassed))
            {
                rowSynchronizationFailureRecorded = true;
                FailCurrent("Calibrated synchronization residual gate failed: Update=" +
                    agent.MaximumUpdatePreCorrectionPositionResidualWorldUnits.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", LateUpdate=" + agent.MaximumLateUpdatePreCorrectionPositionResidualWorldUnits.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", raw Update/LateUpdate position=" + agent.MaximumUpdatePreCorrectionRawCurrentPositionResidualWorldUnits.ToString("0.000000", CultureInfo.InvariantCulture) + "/" +
                    agent.MaximumLateUpdatePreCorrectionRawCurrentPositionResidualWorldUnits.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", view-current position=" + agent.MaximumCalibratedViewCurrentPositionResidualWorldUnits.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", entity-raw-current position=" + agent.MaximumCalibratedEntityRawCurrentPositionResidualWorldUnits.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", entity-phase-adjusted position=" + agent.MaximumCalibratedEntityPhaseAdjustedPositionResidualWorldUnits.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", position raw-lag excess=" + agent.MaximumEntityRawPositionLagExcessWorldUnits.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", position lag observed/permitted/violations=" + agent.PositionPhaseLagObservedCount + "/" + agent.PositionPhaseLagPermittedCount + "/" + agent.PositionPhaseLagViolationCount +
                    ", position recovery raw required/satisfied/violations=" + agent.PositionPhaseLagRecoveryRequiredCount + "/" + agent.PositionPhaseLagRecoverySatisfiedCount + "/" + agent.PositionPhaseLagRecoveryViolationCount +
                    ", Update rotation=" + agent.MaximumUpdatePreCorrectionRotationResidualDegrees.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", LateUpdate rotation=" + agent.MaximumLateUpdatePreCorrectionRotationResidualDegrees.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", view-current yaw=" + agent.MaximumCalibratedViewCurrentYawResidualDegrees.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", full-view-current rotation=" + agent.MaximumCalibratedFullViewCurrentRotationResidualDegrees.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", mount-entity/root yaw=" + agent.MaximumCalibratedMountEntityRootYawResidualDegrees.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", entity-raw-current yaw=" + agent.MaximumCalibratedEntityRawCurrentYawResidualDegrees.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", entity-phase-adjusted yaw=" + agent.MaximumCalibratedEntityPhaseAdjustedYawResidualDegrees.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", raw-lag excess=" + agent.MaximumEntityRawLagExcessDegrees.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", phase-lag observed/permitted/violations=" + agent.PhaseLagObservedCount + "/" + agent.PhaseLagPermittedCount + "/" + agent.PhaseLagViolationCount +
                    ", same-frame/eligible references=" + agent.PhaseLagSameFrameUpdateReferenceCount + "/" + agent.PhaseLagEligibleReferenceCount +
                    ", recovery required/satisfied/violations=" + agent.PhaseLagRecoveryRequiredCount + "/" + agent.PhaseLagRecoverySatisfiedCount + "/" + agent.PhaseLagRecoveryViolationCount +
                    ", stationary-yaw violations=" + agent.StationaryYawCorrectionViolationCount +
                    ", post-position=" + agent.MaximumPostCorrectionPositionResidualWorldUnits.ToString("0.000000", CultureInfo.InvariantCulture) +
                    ", post-rotation=" + agent.MaximumPostCorrectionRotationResidualDegrees.ToString("0.000000", CultureInfo.InvariantCulture) + ".");
                navigationStage = NavigationStage.Failed;
            }
        }

        private void AssertLiveMovementAuthority()
        {
            var runtime = relationship.Runtime;
            assertions.Check(rider.View.AgentASP == pairSnapshot.RiderStockAgent && !rider.View.AgentASP.enabled && rider.View.AgentASP.AvoidanceDisabled,
                "Rider stock pathing and avoidance remain suppressed.",
                "Rider stock pathing or avoidance suppression changed during movement.");
            assertions.Check(rider.View.AgentOverride == runtime.MovementAgent && runtime.MovementAgent != null,
                "Rider synchronization override remains scoped and active.",
                "Rider synchronization override changed during movement.");
            assertions.Check(runtime.PresentationAttachmentLeaseActive && runtime.RiderParentMatchesAttachment,
                "Rider root-projected position attachment remains scoped and active.",
                "Rider position attachment lease changed during movement.");
            assertions.Check(mount.View.AgentASP == pairSnapshot.MountStockAgent && mount.View.AgentASP.enabled && mount.View.AgentOverride == null,
                "Mammoth stock agent remains authoritative.",
                "Mammoth movement authority changed during movement.");
        }

        private void AssertRowMovementQuality()
        {
            var agent = relationship.Runtime.MovementAgent;
            var qualification = agent == null
                ? null
                : agent.QualifySynchronization(
                    rowSynchronizationObservationCount,
                    settings.MaximumAnchorResidualWorldUnits,
                    MaximumPostCorrectionRotationResidualDegrees);
            assertions.Check(rowWaypointCount > 0,
                "At least one validated navigation leg completed.",
                "No validated navigation leg completed.");
            assertions.Check(qualification != null && qualification.PhaseOrderPositionSafetyPassed &&
                rowMaximumUpdatePreCorrectionResidual <= settings.MaximumAnchorResidualWorldUnits &&
                rowMaximumLateUpdatePreCorrectionResidual <= settings.MaximumAnchorResidualWorldUnits &&
                rowMaximumViewCurrentPositionResidual <= settings.MaximumAnchorResidualWorldUnits &&
                rowMaximumEntityPhaseAdjustedPositionResidual <= settings.MaximumAnchorResidualWorldUnits &&
                rowMaximumEntityRawPositionLagExcess <= MovementPositionPhaseTracker.RawLagArithmeticCoherenceEpsilonWorldUnits &&
                rowPositionPhaseLagViolationCount == 0L &&
                rowPositionPhaseLagRecoveryViolationCount == 0L &&
                rowStationaryPositionCorrectionViolationCount == 0L &&
                rowMaximumConsecutiveUnrecoveredPositionPhaseLagCount <= 1L &&
                rowOutstandingPositionPhaseLagRecoveryCount <= 1L &&
                rowPositionPhaseLagObservedCount == rowPositionPhaseLagPermittedCount &&
                rowPositionPhaseLagPermittedCount == rowPositionPhaseLagSameFrameUpdateReferenceCount &&
                rowPositionPhaseLagPermittedCount == rowPositionPhaseLagEligibleReferenceCount &&
                rowPositionPhaseLagRecoveryRequiredCount == rowPositionPhaseLagRecoveryUpdateCount &&
                rowPositionPhaseLagRecoveryUpdateCount == rowPositionPhaseLagRecoverySatisfiedCount &&
                rowPositionPhaseLagPermittedCount == rowPositionPhaseLagRecoverySatisfiedCount + rowOutstandingPositionPhaseLagRecoveryCount,
                "Visible rider position remained current; logical entity position was current or the immediately previous same-frame anchor with bounded raw lag and at most one pending recovery.",
                "Phase-aware position gate failed: effective Update/LateUpdate=" + rowMaximumUpdatePreCorrectionResidual.ToString("0.000000", CultureInfo.InvariantCulture) + "/" +
                rowMaximumLateUpdatePreCorrectionResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", raw Update/LateUpdate=" + rowMaximumUpdateRawCurrentPositionResidual.ToString("0.000000", CultureInfo.InvariantCulture) + "/" +
                rowMaximumLateUpdateRawCurrentPositionResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", view-current=" + rowMaximumViewCurrentPositionResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", entity-raw-current=" + rowMaximumEntityRawCurrentPositionResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", entity-previous=" + rowMaximumEntityPreviousAuthoritativePositionResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", entity-adjusted=" + rowMaximumEntityPhaseAdjustedPositionResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", authority-delta=" + rowMaximumAuthoritativePositionDelta.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", raw-lag-excess=" + rowMaximumEntityRawPositionLagExcess.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", lag observed/permitted/violations=" + rowPositionPhaseLagObservedCount + "/" + rowPositionPhaseLagPermittedCount + "/" + rowPositionPhaseLagViolationCount +
                ", recovery raw required/update/satisfied/violations=" + rowPositionPhaseLagRecoveryRequiredCount + "/" + rowPositionPhaseLagRecoveryUpdateCount + "/" + rowPositionPhaseLagRecoverySatisfiedCount + "/" + rowPositionPhaseLagRecoveryViolationCount +
                ", stationary violations=" + rowStationaryPositionCorrectionViolationCount +
                ", outstanding/max-consecutive=" + rowOutstandingPositionPhaseLagRecoveryCount + "/" + rowMaximumConsecutiveUnrecoveredPositionPhaseLagCount + ".");
            assertions.Check(qualification != null && qualification.PhaseOrderYawSafetyPassed &&
                rowMaximumUpdatePreCorrectionRotation <= MaximumPostCorrectionRotationResidualDegrees &&
                rowMaximumLateUpdatePreCorrectionRotation <= MaximumPostCorrectionRotationResidualDegrees &&
                rowMaximumViewCurrentYawResidual <= MaximumPostCorrectionRotationResidualDegrees &&
                rowMaximumFullViewCurrentRotationResidual <= MaximumPostCorrectionRotationResidualDegrees &&
                rowMaximumMountEntityRootYawResidual <= MaximumPostCorrectionRotationResidualDegrees &&
                rowMaximumEntityPhaseAdjustedYawResidual <= MaximumPostCorrectionRotationResidualDegrees &&
                rowMaximumEntityRawLagExcess <= MovementYawPhaseTracker.RawLagArithmeticCoherenceEpsilonDegrees &&
                rowPhaseLagViolationCount == 0L &&
                rowPhaseLagRecoveryViolationCount == 0L &&
                rowStationaryYawCorrectionViolationCount == 0L &&
                rowMaximumConsecutiveUnrecoveredPhaseLagCount <= 1L &&
                rowOutstandingPhaseLagRecoveryCount <= 1L &&
                rowPhaseLagObservedCount == rowPhaseLagPermittedCount &&
                rowPhaseLagPermittedCount == rowPhaseLagSameFrameUpdateReferenceCount &&
                rowPhaseLagPermittedCount == rowPhaseLagEligibleReferenceCount &&
                rowPhaseLagRecoveryRequiredCount == rowPhaseLagRecoveryUpdateCount &&
                rowPhaseLagRecoveryUpdateCount == rowPhaseLagRecoverySatisfiedCount &&
                rowPhaseLagPermittedCount == rowPhaseLagRecoverySatisfiedCount + rowOutstandingPhaseLagRecoveryCount,
                "Visible rider yaw remained current; logical entity yaw was current or the immediately previous same-frame authority value with bounded raw lag and at most one pending recovery.",
                "Phase-aware yaw gate failed: adjusted Update=" + rowMaximumUpdatePreCorrectionRotation.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", adjusted LateUpdate=" + rowMaximumLateUpdatePreCorrectionRotation.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", view-current=" + rowMaximumViewCurrentYawResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", full-view-current=" + rowMaximumFullViewCurrentRotationResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", mount-entity/root=" + rowMaximumMountEntityRootYawResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", entity-raw-current=" + rowMaximumEntityRawCurrentYawResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", entity-previous=" + rowMaximumEntityPreviousAuthoritativeYawResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", entity-adjusted=" + rowMaximumEntityPhaseAdjustedYawResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", authority-delta=" + rowMaximumAuthoritativeYawDelta.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", raw-lag-excess=" + rowMaximumEntityRawLagExcess.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", lag observed/permitted/violations=" + rowPhaseLagObservedCount + "/" + rowPhaseLagPermittedCount + "/" + rowPhaseLagViolationCount +
                ", same-frame/eligible references=" + rowPhaseLagSameFrameUpdateReferenceCount + "/" + rowPhaseLagEligibleReferenceCount +
                ", recovery required/updates/satisfied/violations=" + rowPhaseLagRecoveryRequiredCount + "/" + rowPhaseLagRecoveryUpdateCount + "/" + rowPhaseLagRecoverySatisfiedCount + "/" + rowPhaseLagRecoveryViolationCount +
                ", stationary violations=" + rowStationaryYawCorrectionViolationCount +
                ", outstanding/max-consecutive=" + rowOutstandingPhaseLagRecoveryCount + "/" + rowMaximumConsecutiveUnrecoveredPhaseLagCount + ".");
            assertions.Check(qualification != null && qualification.PostCorrectionPositionPassed && rowMaximumPostCorrectionResidual <= settings.MaximumAnchorResidualWorldUnits,
                "Maximum post-correction anchor residual remained within the configured threshold.",
                "Maximum post-correction anchor residual was " + rowMaximumPostCorrectionResidual.ToString("0.000000", CultureInfo.InvariantCulture) + ".");
            assertions.Check(qualification != null && qualification.PostCorrectionRotationPassed && rowMaximumPostCorrectionRotation <= MaximumPostCorrectionRotationResidualDegrees,
                "Maximum post-correction rotation residual remained within 0.10 degrees.",
                "Maximum post-correction rotation residual was " + rowMaximumPostCorrectionRotation.ToString("0.000000", CultureInfo.InvariantCulture) + " degrees.");
            assertions.Check(agent != null && agent.UpdateSampleCount > 0 && agent.LateUpdateSampleCount > 0,
                "Synchronization was sampled in both Update and LateUpdate phases.",
                "Synchronization did not produce both Update and LateUpdate samples.");
            assertions.Check(qualification != null && qualification.CorrectionCadencePassed,
                "Synchronization samples and corrections remained within the bounded once-per-phase callback cadence.",
                "Synchronization cadence exceeded its bound: observations=" + rowSynchronizationObservationCount +
                ", Update samples/corrections=" + (agent == null ? "missing" : agent.UpdateSampleCount + "/" + agent.UpdateCorrectionCount) +
                ", LateUpdate samples/corrections=" + (agent == null ? "missing" : agent.LateUpdateSampleCount + "/" + agent.LateUpdateCorrectionCount) + ".");
            assertions.Check(rowOscillations <= MaximumOscillations * Math.Max(1, rowWaypointCount),
                "Row oscillation count remained bounded.",
                "Row oscillation count was " + rowOscillations + ".");
            assertions.Check(rowUnattributedRepaths <= MaximumUnexpectedRepaths * Math.Max(1, rowWaypointCount),
                "Row path replacements were frame-attributed or remained within the unexpected-repath bound.",
                "Row unattributed/raw path-replacement counts were " + rowUnattributedRepaths + "/" +
                rowUnexpectedRepaths + ".");
            assertions.Check(rowCommandReplacements == 0,
                "No routed Mammoth command was unexpectedly replaced.",
                "Observed " + rowCommandReplacements + " routed-command replacements.");
            assertions.Check(rowSelectionLosses == 0,
                "No unrequested selection loss occurred.",
                "Observed " + rowSelectionLosses + " unrequested selection-loss frame(s).");
            AssertLiveMovementAuthority();
        }

        private void BeginCleanup(CleanupTrigger trigger)
        {
            if (step == EngineStep.AwaitPreCleanupCaptures || step == EngineStep.AwaitCleanupFrame || step == EngineStep.AwaitFinalCaptures)
            {
                return;
            }
            pendingCleanupTrigger = trigger;
            cleanupBefore = CleanupStateEvidence.Capture(trigger, relationship, rider, mount, Game.Instance);
            step = EngineStep.AwaitPreCleanupCaptures;
            if (screenshotCapture.PendingCount == 0)
            {
                ContinueCleanupAfterCaptures();
            }
        }

        private void ContinueCleanupAfterCaptures()
        {
            if (screenshotCapture.PendingCount != 0)
            {
                return;
            }
            if (!cleanupMovementStoppedBeforeFinalSynchronization)
            {
                probeGeneration++;
                probePending = false;
                navigationStage = NavigationStage.None;
                StopTouchedMovement();
                cleanupMovementStoppedBeforeFinalSynchronization = true;
            }
            if (!RestoreDistanceDoorFixtureLease())
            {
                fatalResidue = true;
            }
            if (!RestorePresentationTestLeases())
            {
                fatalResidue = true;
            }
            if (!FreezeFinalSynchronizationAtCleanupBoundary())
            {
                return;
            }
            cleanupBefore = CleanupStateEvidence.Capture(pendingCleanupTrigger, relationship, rider, mount, Game.Instance);
            var clean = BestEffortDismount(pendingCleanupTrigger);
            RestorePause();
            RestoreSelection();
            selectionRestoredAtCleanupBoundary = SelectionMatchesSnapshot();
            cleanupAfter = CleanupStateEvidence.Capture(pendingCleanupTrigger, relationship, rider, mount, Game.Instance);
            cleanupResidual = !clean || cleanupAfter.HasMountedResidual;
            cleanupFrame = frameNumber;
            step = EngineStep.AwaitCleanupFrame;
            if (!clean)
            {
                fatalResidue = true;
            }
        }

        private bool FreezeFinalSynchronizationAtCleanupBoundary()
        {
            if (relationship.State != RelationshipState.Mounted)
            {
                return true;
            }

            var agent = relationship.Runtime.MovementAgent;
            if (agent == null)
            {
                finalSynchronizationSnapshotCaptured = true;
                finalSynchronizationSnapshotFrame = frameNumber;
                finalSynchronizationAgentFrame = 0L;
                finalSynchronizationSampleCount = 0L;
                finalSynchronizationOutstandingRecoveryCount = 0L;
                finalSynchronizationOutstandingPositionRecoveryCount = 0L;
                finalSynchronizationQualificationPassed = false;
                assertions.Fail("Final pre-dismount synchronization snapshot could not resolve the mounted RiderMovementAgent.");
                return true;
            }

            ObserveSynchronization();
            MovementSynchronizationBoundarySnapshot boundary;
            try
            {
                boundary = agent.CaptureBoundarySnapshot();
            }
            catch (Exception exception)
            {
                finalSynchronizationSnapshotCaptured = true;
                finalSynchronizationSnapshotFrame = frameNumber;
                finalSynchronizationAgentFrame = agent.LatestYawObservation == null ? 0L : agent.LatestYawObservation.Frame;
                finalSynchronizationSampleCount = agent.SampleCount;
                finalSynchronizationOutstandingRecoveryCount = agent.OutstandingPhaseLagRecoveryCount;
                finalSynchronizationOutstandingPositionRecoveryCount = agent.OutstandingPositionPhaseLagRecoveryCount;
                finalSynchronizationQualificationPassed = false;
                assertions.Fail("Final pre-dismount synchronization boundary capture threw " + exception.GetType().Name + ": " + exception.Message);
                return true;
            }

            var closure = agent.ClosePendingRecoveryAtStationaryBoundary(
                boundary,
                settings.MaximumAnchorResidualWorldUnits,
                MaximumPostCorrectionRotationResidualDegrees);
            rowOutstandingPhaseLagRecoveryCount = agent.OutstandingPhaseLagRecoveryCount;
            rowOutstandingPositionPhaseLagRecoveryCount = agent.OutstandingPositionPhaseLagRecoveryCount;
            rowPhaseLagRecoveryRequiredEffectiveCount = agent.EffectivePhaseLagRecoveryRequiredCount;
            rowPhaseLagRecoveryUpdateOrBoundaryEffectiveCount = agent.EffectivePhaseLagRecoveryUpdateOrBoundaryCount;
            rowPhaseLagRecoverySatisfiedEffectiveCount = agent.EffectivePhaseLagRecoverySatisfiedCount;
            rowPositionPhaseLagRecoveryRequiredEffectiveCount = agent.EffectivePositionPhaseLagRecoveryRequiredCount;
            rowPositionPhaseLagRecoveryUpdateOrBoundaryEffectiveCount = agent.EffectivePositionPhaseLagRecoveryUpdateOrBoundaryCount;
            rowPositionPhaseLagRecoverySatisfiedEffectiveCount = agent.EffectivePositionPhaseLagRecoverySatisfiedCount;
            rowStationaryBoundaryClosureAttemptCount = agent.StationaryBoundaryClosureAttemptCount;
            rowStationaryBoundaryClosureSucceededCount = agent.StationaryBoundaryClosureSucceededCount;
            rowStationaryBoundaryClosureFailedCount = agent.StationaryBoundaryClosureFailedCount;
            rowYawPhaseLagStationaryBoundaryClosureCount = agent.YawPhaseLagStationaryBoundaryClosureCount;
            rowPositionPhaseLagStationaryBoundaryClosureCount = agent.PositionPhaseLagStationaryBoundaryClosureCount;
            var qualification = agent.QualifySynchronization(
                rowSynchronizationObservationCount,
                settings.MaximumAnchorResidualWorldUnits,
                MaximumPostCorrectionRotationResidualDegrees);

            finalSynchronizationSnapshotCaptured = true;
            finalSynchronizationSnapshotFrame = frameNumber;
            finalSynchronizationAgentFrame = agent.LatestYawObservation == null ? 0L : agent.LatestYawObservation.Frame;
            finalSynchronizationSampleCount = agent.SampleCount;
            finalSynchronizationOutstandingRecoveryCount = agent.OutstandingPhaseLagRecoveryCount;
            finalSynchronizationOutstandingPositionRecoveryCount = agent.OutstandingPositionPhaseLagRecoveryCount;
            finalSynchronizationBoundaryPositionResidual = boundary.PositionResidualWorldUnits;
            finalSynchronizationBoundaryViewPositionResidual = boundary.ViewCurrentPositionResidualWorldUnits;
            finalSynchronizationBoundaryEntityPositionResidual = boundary.EntityCurrentPositionResidualWorldUnits;
            finalSynchronizationBoundaryFullViewRotationResidual = boundary.FullViewCurrentRotationResidualDegrees;
            finalSynchronizationBoundaryViewYawResidual = boundary.ViewCurrentYawResidualDegrees;
            finalSynchronizationBoundaryEntityCurrentYawResidual = boundary.EntityCurrentYawResidualDegrees;
            finalSynchronizationBoundaryMountEntityRootYawResidual = boundary.MountEntityRootYawResidualDegrees;
            finalSynchronizationBoundaryAuthoritativePositionAdvance = boundary.AuthoritativePositionAdvanceWorldUnits;
            finalSynchronizationBoundaryAuthoritativeYawAdvance = boundary.AuthoritativeYawAdvanceDegrees;
            finalSynchronizationBoundaryMovementCommandAbsent = boundary.MovementCommandAbsent;
            finalSynchronizationBoundaryWantsToMove = boundary.WantsToMove;
            finalSynchronizationBoundaryIsReallyMoving = boundary.IsReallyMoving;
            finalSynchronizationBoundaryClosureAttempted = closure.Attempted;
            finalSynchronizationBoundaryClosureSucceeded = closure.Succeeded;
            finalSynchronizationBoundaryClosureReason = closure.Reason;
            finalSynchronizationBoundaryYawPendingBefore = closure.YawPendingBefore;
            finalSynchronizationBoundaryPositionPendingBefore = closure.PositionPendingBefore;
            finalSynchronizationBoundaryYawClosedCount = closure.YawClosedCount;
            finalSynchronizationBoundaryPositionClosedCount = closure.PositionClosedCount;
            finalSynchronizationBoundaryYawPendingAfter = closure.YawPendingAfter;
            finalSynchronizationBoundaryPositionPendingAfter = closure.PositionPendingAfter;
            finalSynchronizationQualificationPassed = closure.Succeeded && IsStrictSynchronizationQualificationPassed(agent, qualification) &&
                finalSynchronizationBoundaryPositionResidual <= settings.MaximumAnchorResidualWorldUnits &&
                finalSynchronizationBoundaryFullViewRotationResidual <= MaximumPostCorrectionRotationResidualDegrees &&
                finalSynchronizationBoundaryViewYawResidual <= MaximumPostCorrectionRotationResidualDegrees &&
                finalSynchronizationBoundaryEntityCurrentYawResidual <= MaximumPostCorrectionRotationResidualDegrees &&
                finalSynchronizationBoundaryMountEntityRootYawResidual <= MaximumPostCorrectionRotationResidualDegrees &&
                finalSynchronizationBoundaryMovementCommandAbsent &&
                !finalSynchronizationBoundaryWantsToMove &&
                !finalSynchronizationBoundaryIsReallyMoving &&
                finalSynchronizationBoundaryAuthoritativePositionAdvance <= MovementPositionPhaseTracker.StationaryAuthorityEpsilonWorldUnits &&
                finalSynchronizationBoundaryAuthoritativeYawAdvance <= MovementYawPhaseTracker.StationaryAuthorityEpsilonDegrees;
            assertions.Check(
                finalSynchronizationQualificationPassed,
                "Final synchronization snapshot was frozen at the stopped stationary boundary; any single pending position/yaw lag was closed separately before immediate dismount.",
                "Final pre-dismount synchronization snapshot failed: samples=" + finalSynchronizationSampleCount +
                ", agent-frame=" + finalSynchronizationAgentFrame +
                ", full-view-current=" + rowMaximumFullViewCurrentRotationResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", boundary position=" + finalSynchronizationBoundaryPositionResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                " (view/entity=" + finalSynchronizationBoundaryViewPositionResidual.ToString("0.000000", CultureInfo.InvariantCulture) + "/" +
                finalSynchronizationBoundaryEntityPositionResidual.ToString("0.000000", CultureInfo.InvariantCulture) + ")" +
                ", boundary full-view/current-entity=" + finalSynchronizationBoundaryFullViewRotationResidual.ToString("0.000000", CultureInfo.InvariantCulture) + "/" +
                finalSynchronizationBoundaryEntityCurrentYawResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", adjusted entity=" + rowMaximumEntityPhaseAdjustedYawResidual.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", raw-lag excess=" + rowMaximumEntityRawLagExcess.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", authority position/yaw advance=" + finalSynchronizationBoundaryAuthoritativePositionAdvance.ToString("0.000000", CultureInfo.InvariantCulture) + "/" +
                finalSynchronizationBoundaryAuthoritativeYawAdvance.ToString("0.000000", CultureInfo.InvariantCulture) +
                ", stopped command/wants/really=" + finalSynchronizationBoundaryMovementCommandAbsent + "/" + finalSynchronizationBoundaryWantsToMove + "/" + finalSynchronizationBoundaryIsReallyMoving +
                ", closure=" + finalSynchronizationBoundaryClosureAttempted + "/" + finalSynchronizationBoundaryClosureSucceeded + "/" + finalSynchronizationBoundaryClosureReason +
                ", yaw pending/closed/after=" + finalSynchronizationBoundaryYawPendingBefore + "/" + finalSynchronizationBoundaryYawClosedCount + "/" + finalSynchronizationBoundaryYawPendingAfter +
                ", position pending/closed/after=" + finalSynchronizationBoundaryPositionPendingBefore + "/" + finalSynchronizationBoundaryPositionClosedCount + "/" + finalSynchronizationBoundaryPositionPendingAfter +
                ", outstanding yaw/position=" + finalSynchronizationOutstandingRecoveryCount + "/" + finalSynchronizationOutstandingPositionRecoveryCount + ".");
            return true;
        }

        private bool IsStrictSynchronizationQualificationPassed(
            RiderMovementAgent agent,
            MovementSynchronizationQualification qualification)
        {
            return agent != null && qualification != null &&
                qualification.PreCorrectionPositionPassed &&
                qualification.PreCorrectionRotationPassed &&
                qualification.PostCorrectionPositionPassed &&
                qualification.PostCorrectionRotationPassed &&
                qualification.CorrectionCadencePassed &&
                PresentationRuntimeEvidencePolicy.HasRequiredSynchronizationPhaseCoverage(
                    currentRow,
                    agent.UpdateSampleCount,
                    agent.LateUpdateSampleCount) &&
                rowMaximumUpdatePreCorrectionResidual <= settings.MaximumAnchorResidualWorldUnits &&
                rowMaximumLateUpdatePreCorrectionResidual <= settings.MaximumAnchorResidualWorldUnits &&
                rowMaximumViewCurrentPositionResidual <= settings.MaximumAnchorResidualWorldUnits &&
                rowMaximumEntityPhaseAdjustedPositionResidual <= settings.MaximumAnchorResidualWorldUnits &&
                rowMaximumEntityRawPositionLagExcess <= MovementPositionPhaseTracker.RawLagArithmeticCoherenceEpsilonWorldUnits &&
                rowPositionPhaseLagViolationCount == 0L &&
                rowPositionPhaseLagRecoveryViolationCount == 0L &&
                rowStationaryPositionCorrectionViolationCount == 0L &&
                rowMaximumConsecutiveUnrecoveredPositionPhaseLagCount <= 1L &&
                rowOutstandingPositionPhaseLagRecoveryCount == 0L &&
                rowPositionPhaseLagObservedCount == rowPositionPhaseLagPermittedCount &&
                rowPositionPhaseLagPermittedCount == rowPositionPhaseLagSameFrameUpdateReferenceCount &&
                rowPositionPhaseLagPermittedCount == rowPositionPhaseLagEligibleReferenceCount &&
                rowPositionPhaseLagRecoveryRequiredCount == rowPositionPhaseLagRecoveryUpdateCount &&
                rowPositionPhaseLagRecoveryUpdateCount == rowPositionPhaseLagRecoverySatisfiedCount &&
                rowPositionPhaseLagPermittedCount == agent.EffectivePositionPhaseLagRecoveryRequiredCount &&
                rowPositionPhaseLagPermittedCount == agent.EffectivePositionPhaseLagRecoveryUpdateOrBoundaryCount &&
                rowPositionPhaseLagPermittedCount == agent.EffectivePositionPhaseLagRecoverySatisfiedCount &&
                rowMaximumUpdatePreCorrectionRotation <= MaximumPostCorrectionRotationResidualDegrees &&
                rowMaximumLateUpdatePreCorrectionRotation <= MaximumPostCorrectionRotationResidualDegrees &&
                rowMaximumViewCurrentYawResidual <= MaximumPostCorrectionRotationResidualDegrees &&
                rowMaximumFullViewCurrentRotationResidual <= MaximumPostCorrectionRotationResidualDegrees &&
                rowMaximumMountEntityRootYawResidual <= MaximumPostCorrectionRotationResidualDegrees &&
                rowMaximumEntityPhaseAdjustedYawResidual <= MaximumPostCorrectionRotationResidualDegrees &&
                rowMaximumEntityRawLagExcess <= MovementYawPhaseTracker.RawLagArithmeticCoherenceEpsilonDegrees &&
                rowPhaseLagViolationCount == 0L &&
                rowPhaseLagRecoveryViolationCount == 0L &&
                rowStationaryYawCorrectionViolationCount == 0L &&
                rowMaximumConsecutiveUnrecoveredPhaseLagCount <= 1L &&
                rowOutstandingPhaseLagRecoveryCount == 0L &&
                rowPhaseLagObservedCount == rowPhaseLagPermittedCount &&
                rowPhaseLagPermittedCount == rowPhaseLagSameFrameUpdateReferenceCount &&
                rowPhaseLagPermittedCount == rowPhaseLagEligibleReferenceCount &&
                rowPhaseLagRecoveryRequiredCount == rowPhaseLagRecoveryUpdateCount &&
                rowPhaseLagRecoveryUpdateCount == rowPhaseLagRecoverySatisfiedCount &&
                rowPhaseLagPermittedCount == agent.EffectivePhaseLagRecoveryRequiredCount &&
                rowPhaseLagPermittedCount == agent.EffectivePhaseLagRecoveryUpdateOrBoundaryCount &&
                rowPhaseLagPermittedCount == agent.EffectivePhaseLagRecoverySatisfiedCount &&
                agent.StationaryBoundaryClosureAttemptCount == agent.StationaryBoundaryClosureSucceededCount + agent.StationaryBoundaryClosureFailedCount &&
                agent.StationaryBoundaryClosureFailedCount == 0L &&
                agent.StationaryBoundaryClosureSucceededCount <= 1L &&
                agent.YawPhaseLagStationaryBoundaryClosureCount <= 1L &&
                agent.PositionPhaseLagStationaryBoundaryClosureCount <= 1L;
        }

        private bool BestEffortDismount(CleanupTrigger trigger)
        {
            if (relationship.State == RelationshipState.Unmounted)
            {
                cleanupAttemptSucceeded = true;
                cleanupResult = "Already Unmounted; idempotent cleanup required no transition.";
                return true;
            }
            if (relationship.State == RelationshipState.Disposed)
            {
                RecordCleanupFailure("Cleanup could not run because the relationship owner was already Disposed.");
                return false;
            }
            try
            {
                var result = relationship.Dismount(trigger);
                cleanupAttemptSucceeded = result.Succeeded;
                cleanupResult = FormatTransitionErrors(result);
                if (!result.Succeeded || result.MovementAuthorityResidual || result.PresentationResidual)
                {
                    RecordCleanupFailure("Cleanup retained mounted movement or presentation residue: " + FormatTransitionErrors(result));
                    return false;
                }
                return true;
            }
            catch (Exception exception)
            {
                RecordCleanupFailure("Cleanup threw " + exception.GetType().Name + ": " + exception.Message);
                cleanupAttemptSucceeded = false;
                cleanupResult = exception.GetType().Name + ": " + exception.Message;
                logger.Exception("Movement cleanup threw", exception);
                return false;
            }
        }

        private void VerifyCleanupAndFinishRow()
        {
            if (frameNumber <= cleanupFrame)
            {
                return;
            }
            try
            {
                // Unity destroys the disabled owned components at the render
                // boundary after dismount. Publish cleanup-after evidence from
                // this verified later frame, not from the transition frame.
                cleanupAfter = CleanupStateEvidence.Capture(pendingCleanupTrigger, relationship, rider, mount, Game.Instance);
                cleanupResidual = cleanupResidual || cleanupAfter.HasMountedResidual;
                var failuresBeforeCleanupVerification = assertions.FailureCount;
                var clean = relationship.State == RelationshipState.Unmounted && relationship.Rider == null && relationship.Mount == null && relationship.Runtime.MovementAgent == null;
                assertions.Check(clean,
                    "Post-cleanup frame retained no mounted relationship references.",
                    "Post-cleanup frame retained relationship or movement-override residue.");
                if (pairSnapshot != null)
                {
                    assertions.Check(pairSnapshot.RiderStateRestored(),
                        "Rider stock movement, avoidance, view, and override state were restored exactly.",
                        "Rider retained post-cleanup movement, avoidance, view, or override residue, or its Unity view/agent was destroyed.");
                    assertions.Check(pairSnapshot.MountStateRestored(),
                        "Mammoth stock movement, avoidance, view, and override state were restored exactly.",
                        "Mammoth retained post-cleanup movement, avoidance, view, or override residue, or its Unity view/agent was destroyed.");
                    assertions.Check(pairSnapshot.RiderOverrideComponentCountRestored(),
                        "Owned RiderMovementAgent component count returned to its exact prior value.",
                        "A RiderMovementAgent component remained/disappeared, or its Unity view was destroyed after cleanup.");
                    assertions.Check(pairSnapshot.RiderPoseComponentCountRestored() &&
                            (!rowMountedAtLeastOnce || relationship.Runtime.PoseBaselineRestoreVerified),
                        "Owned pose component count returned to its exact prior value and the bone baseline restoration was verified.",
                        "A MountedRiderPoseAdapter component or unverified pose baseline remained after cleanup.");
                    assertions.Check(pairSnapshot.RiderAttachmentStateRestored() &&
                        (!rowMountedAtLeastOnce || relationship.Runtime.PresentationAttachmentRestoreVerified) &&
                        !relationship.Runtime.PresentationAttachmentLeaseActive && !relationship.Runtime.HasPresentationAttachmentResidue,
                        "Rider attachment restored its exact parent, sibling index, and local scale; the lease verified captured world pose before nav-safe dismount placement.",
                        "Rider attachment retained parent/carrier residue, lost its Unity view, or did not verify the captured transform state.");
                }
                assertions.Check(PauseMatchesSnapshot(),
                    "Pause state was restored.",
                    "Pause state was not restored after movement cleanup.");
                var selectionMatchesAfterCleanupFrame = SelectionMatchesSnapshot();
                var combatControllerRewroteSelection = MovementNavigationBoundaryPolicy.IsCombatControllerSelectionRewrite(
                    navigationBoundaryAction,
                    selectionRestoredAtCleanupBoundary,
                    selectionMatchesAfterCleanupFrame);
                assertions.Check(selectionMatchesAfterCleanupFrame || combatControllerRewroteSelection,
                    combatControllerRewroteSelection
                        ? "Selection snapshot was restored at the cleanup boundary before the proven active-combat controller rewrote it."
                        : "Selection state was restored.",
                    "Selection state was not restored after movement cleanup.");
                if (combatControllerRewroteSelection)
                {
                    logger.Info("Movement cleanup restored its selection snapshot; the proven active-combat controller owned the subsequent next-frame selection rewrite.");
                }
                if (nonPairSnapshot != null)
                {
                    assertions.Check(nonPairSnapshot.MatchesRestoredStoppedState(),
                        "Chosen idle non-pair unit returned to its captured movement lease state and remained stopped.",
                        "Chosen non-pair unit retained movement, a changed agent/avoidance/override state, or a destroyed Unity view after cleanup.");
                }
                AssertTouchedMovementStopped();
                if (assertions.FailureCount != failuresBeforeCleanupVerification)
                {
                    fatalResidue = true;
                    cleanupResidual = true;
                }
                CaptureMilestone("dismounted");
                if (!clean)
                {
                    fatalResidue = true;
                }
                if (screenshotCapture.PendingCount != 0)
                {
                    step = EngineStep.AwaitFinalCaptures;
                    return;
                }
                FinishRowAfterCaptures();
            }
            catch (Exception exception)
            {
                // A destroyed Unity object can throw MissingReferenceException
                // during a post-cleanup observation. That is failed cleanup
                // evidence, not permission to re-enter BeginCleanup forever.
                FailCurrent("Post-cleanup verification threw " + exception.GetType().Name + ": " + exception.Message);
                cleanupResidual = true;
                fatalResidue = true;
                screenshotCapture.CancelPending("Screenshot capture was cancelled after post-cleanup verification threw.");
                FinishCurrentRow();
                CompleteRemainingAsNotRun("Further movement was suppressed because post-cleanup verification could not prove restoration.");
                Complete();
            }
        }

        private void FinishRowAfterCaptures()
        {
            if (screenshotCapture.PendingCount != 0)
            {
                return;
            }
            FinishCurrentRow();
            if (abortAfterExternalCombatCleanup)
            {
                CompleteRemainingAsNotRun("Further out-of-combat movement was suppressed after a proven CombatStarted invalidation and verified cleanup.");
                Complete();
                return;
            }
            if (abortAfterVerifiedCleanup)
            {
                CompleteRemainingAsNotRun("Further movement was suppressed after the suite deadline and verified cleanup.");
                Complete();
                return;
            }
            if (fatalResidue)
            {
                CompleteRemainingAsNotRun("Further movement was suppressed because cleanup residue was observed.");
                Complete();
            }
        }

        // Diagnostic JSON evidence records written by WriteEvidence (EvidenceJsonSettings). Public object fields in the original
        // anonymous member order serialize exactly as the former anonymous types did; Test-DiagnosticRecordShapes.ps1 pins both.
        private sealed class DoorTraversalReadinessRecord
        {
            public object kind, door, doorOpen, disableNavmeshCutWhenOpen, navmeshCutPresent, navmeshCutEnabled;
            public object initialNavmeshCutRequiresUpdate, finalNavmeshCutRequiresUpdate, astarPathPresent, astarGraphUpdatesQueued;
            public object unityFrameCount, tileHandlerLastUpdateFrame, unityFrameStrictlyAfterTileHandlerLastUpdate;
            public object observationCount, elapsedSeconds, ready;
        }

        private sealed class NavigationPathReplacementRecord
        {
            public object kind, replacementIndex, previousPathId, newPathId, previousPathFirstObservedFrame, replacementObservedFrame;
            public object tileHandlerLastUpdateFrame, previousPathFirstObservedNotNewerThanTileUpdateFrame, astarPathPresent;
            public object astarGraphUpdatesQueued, agentRepathNeeded, pathFailed, pathError, commandReferenceRetained, commandType;
        }

        private sealed class PathProbeRecord
        {
            public object kind, requested, endpoint, pathLength, accepted, strictDoor;
        }

        // Diagnostic JSON record (one instance per sample). Public object fields in the original member order serialize
        // exactly as the former anonymous type did (camel-case resolver, no type names or converters); a named class
        // avoids the compiler-generated Equals/GetHashCode/ToString and per-member generic machinery of a large anonymous type.
        private sealed class MovementRowEvidenceRecord
        {
            public object kind, status, assertionPassCount, assertionFailCount, maximumPreCorrectionResidualWorldUnits;
            public object maximumInitialConfigurationResidualWorldUnits, maximumUpdatePreCorrectionResidualWorldUnits;
            public object maximumLateUpdatePreCorrectionResidualWorldUnits, maximumUpdatePreCorrectionRotationResidualDegrees;
            public object maximumLateUpdatePreCorrectionRotationResidualDegrees, maximumPostCorrectionResidualWorldUnits;
            public object maximumPostCorrectionRotationResidualDegrees, maximumRawCurrentPositionResidualWorldUnits;
            public object maximumUpdateRawCurrentPositionResidualWorldUnits, maximumLateUpdateRawCurrentPositionResidualWorldUnits;
            public object maximumViewCurrentPositionResidualWorldUnits, maximumEntityRawCurrentPositionResidualWorldUnits;
            public object maximumEntityPreviousAuthoritativePositionResidualWorldUnits;
            public object maximumEntityPhaseAdjustedPositionResidualWorldUnits, maximumAuthoritativePositionDeltaWorldUnits;
            public object maximumEntityRawPositionLagExcessWorldUnits, entityRawPositionLagArithmeticCoherenceEpsilonWorldUnits;
            public object positionPhaseLagObservedCount, positionPhaseLagPermittedCount;
            public object positionPhaseLagSameFrameUpdateReferenceCount, positionPhaseLagEligibleReferenceCount;
            public object positionPhaseLagViolationCount, positionPhaseLagRecoveryRequiredRawCount;
            public object positionPhaseLagRecoveryUpdateRawCount, positionPhaseLagRecoverySatisfiedRawCount;
            public object positionPhaseLagRecoveryRequiredEffectiveCount, positionPhaseLagRecoveryUpdateOrBoundaryEffectiveCount;
            public object positionPhaseLagRecoverySatisfiedEffectiveCount, positionPhaseLagRecoveryViolationCount;
            public object stationaryPositionCorrectionViolationCount, outstandingPositionPhaseLagRecoveryCount;
            public object maximumConsecutiveUnrecoveredPositionPhaseLagCount, maximumViewCurrentYawResidualDegrees;
            public object maximumFullViewCurrentRotationResidualDegrees, maximumMountEntityRootYawResidualDegrees;
            public object maximumEntityRawCurrentYawResidualDegrees, maximumEntityPreviousAuthoritativeYawResidualDegrees;
            public object maximumEntityPhaseAdjustedYawResidualDegrees, maximumAuthoritativeYawDeltaDegrees;
            public object maximumEntityRawLagExcessDegrees, entityRawLagArithmeticCoherenceEpsilonDegrees, phaseLagObservedCount;
            public object phaseLagPermittedCount, phaseLagSameFrameUpdateReferenceCount, phaseLagEligibleReferenceCount;
            public object phaseLagViolationCount, phaseLagRecoveryRequiredCount, phaseLagRecoveryUpdateCount;
            public object phaseLagRecoverySatisfiedCount, phaseLagRecoveryRequiredRawCount, phaseLagRecoveryUpdateRawCount;
            public object phaseLagRecoverySatisfiedRawCount, phaseLagRecoveryRequiredEffectiveCount;
            public object phaseLagRecoveryUpdateOrBoundaryEffectiveCount, phaseLagRecoverySatisfiedEffectiveCount;
            public object phaseLagRecoveryViolationCount, stationaryYawCorrectionViolationCount, outstandingPhaseLagRecoveryCount;
            public object maximumConsecutiveUnrecoveredPhaseLagCount, finalSynchronizationSnapshotCaptured;
            public object finalSynchronizationSnapshotStage, finalSynchronizationSnapshotFrame, finalSynchronizationAgentFrame;
            public object finalSynchronizationSampleCount, finalSynchronizationOutstandingRecoveryCount;
            public object finalSynchronizationOutstandingPositionRecoveryCount, finalSynchronizationQualificationPassed;
            public object finalSynchronizationMovementStoppedBeforeSnapshot;
            public object finalSynchronizationBoundaryPositionResidualWorldUnits;
            public object finalSynchronizationBoundaryViewPositionResidualWorldUnits;
            public object finalSynchronizationBoundaryEntityPositionResidualWorldUnits;
            public object finalSynchronizationBoundaryFullViewRotationResidualDegrees;
            public object finalSynchronizationBoundaryViewYawResidualDegrees;
            public object finalSynchronizationBoundaryEntityCurrentYawResidualDegrees;
            public object finalSynchronizationBoundaryMountEntityRootYawResidualDegrees;
            public object finalSynchronizationBoundaryAuthoritativePositionAdvanceWorldUnits;
            public object finalSynchronizationBoundaryAuthoritativeYawAdvanceDegrees;
            public object finalSynchronizationBoundaryMovementCommandAbsent, finalSynchronizationBoundaryWantsToMove;
            public object finalSynchronizationBoundaryIsReallyMoving, finalSynchronizationBoundaryClosureAttempted;
            public object finalSynchronizationBoundaryClosureSucceeded, finalSynchronizationBoundaryClosureReason;
            public object finalSynchronizationBoundaryYawPendingBefore, finalSynchronizationBoundaryPositionPendingBefore;
            public object finalSynchronizationBoundaryYawClosedCount, finalSynchronizationBoundaryPositionClosedCount;
            public object finalSynchronizationBoundaryYawPendingAfter, finalSynchronizationBoundaryPositionPendingAfter;
            public object stationaryBoundaryClosureAttemptCount, stationaryBoundaryClosureSucceededCount;
            public object stationaryBoundaryClosureFailedCount, yawPhaseLagStationaryBoundaryClosureCount;
            public object positionPhaseLagStationaryBoundaryClosureCount, synchronizationObservationCount;
            public object updateSynchronizationSampleCount, lateUpdateSynchronizationSampleCount;
            public object updateSynchronizationCorrectionCount, lateUpdateSynchronizationCorrectionCount;
            public object maximumStationaryDriftWorldUnits, maximumStuckSeconds, oscillationCount, unexpectedRepathCount;
            public object commandReplacementCount, selectionLossCount, waypointCount, endpointQualifiedWaypointCount;
            public object maximumCompletedLegFinalTargetDistanceWorldUnits, maximumCompletedLegBestTargetDistanceWorldUnits;
            public object maximumTurnDegrees, nonPairInterferenceCount, nonPairUnitId, mountFinalTargetDistanceWorldUnits;
            public object nonPairBestTargetDistanceWorldUnits, nonPairFinalTargetDistanceWorldUnits;
            public object minimumPairNonPairSeparationWorldUnits, requiredPairNonPairSeparationWorldUnits;
            public object unmountedDoorControlPassed, doorFixtureLeaseCaptured, doorFixtureOriginalOpen;
            public object doorFixtureOriginalEnabled, doorFixtureDisableOnOpen, doorFixtureTemporaryEnableUsed;
            public object doorFixtureRestored, doorDisableNavmeshCutWhenOpen, doorNavmeshCutPresent, doorNavmeshCutEnabled;
            public object doorInitialNavmeshCutRequiresUpdate, doorFinalNavmeshCutRequiresUpdate, doorTraversalReadinessQualified;
            public object doorTraversalReadinessObservationCount, doorTraversalReadinessElapsedSeconds, doorApproachSkipped;
            public object stopCommandIssuedCount, restartCompleted, selectionMountNormalized, selectionSwitchedAway;
            public object selectionSwitchedBack, formationSelectionNormalized, pauseEntered, pauseObservationSeconds;
            public object pauseMaximumDriftWorldUnits, pauseExited, destinationCancelCommandAbsent;
            public object destinationCancelRelationshipPreserved, poseProfileId, poseBoneInventory, poseObservationCount;
            public object poseHealthyObservationCount, poseFrameAppliedObservationCount, poseApplicationFrameCount;
            public object poseFootTargetClampCount, poseMaximumFootTargetResidualWorldUnits;
            public object poseMaximumKneeTargetResidualWorldUnits, poseMaximumSegmentLengthResidualWorldUnits;
            public object poseMaximumApplyMicroseconds, poseAverageApplyMicroseconds, poseMaximumPelvisLocalFrameDeltaWorldUnits;
            public object poseMaximumLeftFootLocalFrameDeltaWorldUnits, poseMaximumRightFootLocalFrameDeltaWorldUnits;
            public object poseMaximumComponentCount, poseMaximumBoneCount, poseFailure, walkMovingSampleCount;
            public object runMovingSampleCount, walkMaximumSpeedWorldUnitsPerSecond, runMaximumSpeedWorldUnitsPerSecond;
            public object equipmentSets, uiObservations, uiRiderPortraitSelected, uiRiderSelectionCircleSelected;
            public object uiRiderActionBarOwned, uiMountNormalized, uiAwayOwned, uiBackOwned, uiOverlayRendered;
            public object uiOverlayRepaintCountBefore, uiOverlayRepaintCountAfter, uiOverlayLabel, uiOverlayEnabled;
            public object uiOverlayVisible, uiOverlayButtonActivationCount, uiObservationFailure, cameraFollowAccepted;
            public object cameraObservationCount, cameraMinimumTargetResidualWorldUnits, cameraMaximumTargetResidualWorldUnits;
            public object cameraFinalTargetResidualWorldUnits, cameraMinimumRigResidualWorldUnits;
            public object cameraMaximumRigResidualWorldUnits, cameraAwayObserved, cameraBackObserved, cleanupTrigger;
            public object cleanupSucceeded, cleanupResult, cleanupResidual, cleanupBefore, cleanupAfter, selectionCoverage;
            public object poseCoverage, formationCoverage, door, doorNear, doorFar, screenshots, screenshotCaptureErrors, errors;
        }

        private void FinishCurrentRow()
        {
            var result = new RuntimeSubscenarioResult
            {
                Name = currentRow,
                Status = assertions.FailureCount == 0 ? "PASS" : "FAIL",
                AssertionPassCount = assertions.PassCount,
                AssertionFailCount = assertions.FailureCount,
                Errors = assertions.Errors
            };
            results.Add(result);
            foreach (var error in assertions.Errors)
            {
                errors.Add(currentRow + ": " + error);
            }

            WriteEvidence(new MovementRowEvidenceRecord
            {
                kind = "movement-row-result",
                status = result.Status,
                assertionPassCount = result.AssertionPassCount,
                assertionFailCount = result.AssertionFailCount,
                maximumPreCorrectionResidualWorldUnits = rowMaximumPreCorrectionResidual,
                maximumInitialConfigurationResidualWorldUnits = rowMaximumInitialConfigurationResidual,
                maximumUpdatePreCorrectionResidualWorldUnits = rowMaximumUpdatePreCorrectionResidual,
                maximumLateUpdatePreCorrectionResidualWorldUnits = rowMaximumLateUpdatePreCorrectionResidual,
                maximumUpdatePreCorrectionRotationResidualDegrees = rowMaximumUpdatePreCorrectionRotation,
                maximumLateUpdatePreCorrectionRotationResidualDegrees = rowMaximumLateUpdatePreCorrectionRotation,
                maximumPostCorrectionResidualWorldUnits = rowMaximumPostCorrectionResidual,
                maximumPostCorrectionRotationResidualDegrees = rowMaximumPostCorrectionRotation,
                maximumRawCurrentPositionResidualWorldUnits = rowMaximumRawCurrentPositionResidual,
                maximumUpdateRawCurrentPositionResidualWorldUnits = rowMaximumUpdateRawCurrentPositionResidual,
                maximumLateUpdateRawCurrentPositionResidualWorldUnits = rowMaximumLateUpdateRawCurrentPositionResidual,
                maximumViewCurrentPositionResidualWorldUnits = rowMaximumViewCurrentPositionResidual,
                maximumEntityRawCurrentPositionResidualWorldUnits = rowMaximumEntityRawCurrentPositionResidual,
                maximumEntityPreviousAuthoritativePositionResidualWorldUnits = rowMaximumEntityPreviousAuthoritativePositionResidual,
                maximumEntityPhaseAdjustedPositionResidualWorldUnits = rowMaximumEntityPhaseAdjustedPositionResidual,
                maximumAuthoritativePositionDeltaWorldUnits = rowMaximumAuthoritativePositionDelta,
                maximumEntityRawPositionLagExcessWorldUnits = rowMaximumEntityRawPositionLagExcess,
                entityRawPositionLagArithmeticCoherenceEpsilonWorldUnits = MovementPositionPhaseTracker.RawLagArithmeticCoherenceEpsilonWorldUnits,
                positionPhaseLagObservedCount = rowPositionPhaseLagObservedCount,
                positionPhaseLagPermittedCount = rowPositionPhaseLagPermittedCount,
                positionPhaseLagSameFrameUpdateReferenceCount = rowPositionPhaseLagSameFrameUpdateReferenceCount,
                positionPhaseLagEligibleReferenceCount = rowPositionPhaseLagEligibleReferenceCount,
                positionPhaseLagViolationCount = rowPositionPhaseLagViolationCount,
                positionPhaseLagRecoveryRequiredRawCount = rowPositionPhaseLagRecoveryRequiredCount,
                positionPhaseLagRecoveryUpdateRawCount = rowPositionPhaseLagRecoveryUpdateCount,
                positionPhaseLagRecoverySatisfiedRawCount = rowPositionPhaseLagRecoverySatisfiedCount,
                positionPhaseLagRecoveryRequiredEffectiveCount = rowPositionPhaseLagRecoveryRequiredEffectiveCount,
                positionPhaseLagRecoveryUpdateOrBoundaryEffectiveCount = rowPositionPhaseLagRecoveryUpdateOrBoundaryEffectiveCount,
                positionPhaseLagRecoverySatisfiedEffectiveCount = rowPositionPhaseLagRecoverySatisfiedEffectiveCount,
                positionPhaseLagRecoveryViolationCount = rowPositionPhaseLagRecoveryViolationCount,
                stationaryPositionCorrectionViolationCount = rowStationaryPositionCorrectionViolationCount,
                outstandingPositionPhaseLagRecoveryCount = rowOutstandingPositionPhaseLagRecoveryCount,
                maximumConsecutiveUnrecoveredPositionPhaseLagCount = rowMaximumConsecutiveUnrecoveredPositionPhaseLagCount,
                maximumViewCurrentYawResidualDegrees = rowMaximumViewCurrentYawResidual,
                maximumFullViewCurrentRotationResidualDegrees = rowMaximumFullViewCurrentRotationResidual,
                maximumMountEntityRootYawResidualDegrees = rowMaximumMountEntityRootYawResidual,
                maximumEntityRawCurrentYawResidualDegrees = rowMaximumEntityRawCurrentYawResidual,
                maximumEntityPreviousAuthoritativeYawResidualDegrees = rowMaximumEntityPreviousAuthoritativeYawResidual,
                maximumEntityPhaseAdjustedYawResidualDegrees = rowMaximumEntityPhaseAdjustedYawResidual,
                maximumAuthoritativeYawDeltaDegrees = rowMaximumAuthoritativeYawDelta,
                maximumEntityRawLagExcessDegrees = rowMaximumEntityRawLagExcess,
                entityRawLagArithmeticCoherenceEpsilonDegrees = MovementYawPhaseTracker.RawLagArithmeticCoherenceEpsilonDegrees,
                phaseLagObservedCount = rowPhaseLagObservedCount,
                phaseLagPermittedCount = rowPhaseLagPermittedCount,
                phaseLagSameFrameUpdateReferenceCount = rowPhaseLagSameFrameUpdateReferenceCount,
                phaseLagEligibleReferenceCount = rowPhaseLagEligibleReferenceCount,
                phaseLagViolationCount = rowPhaseLagViolationCount,
                phaseLagRecoveryRequiredCount = rowPhaseLagRecoveryRequiredCount,
                phaseLagRecoveryUpdateCount = rowPhaseLagRecoveryUpdateCount,
                phaseLagRecoverySatisfiedCount = rowPhaseLagRecoverySatisfiedCount,
                phaseLagRecoveryRequiredRawCount = rowPhaseLagRecoveryRequiredCount,
                phaseLagRecoveryUpdateRawCount = rowPhaseLagRecoveryUpdateCount,
                phaseLagRecoverySatisfiedRawCount = rowPhaseLagRecoverySatisfiedCount,
                phaseLagRecoveryRequiredEffectiveCount = rowPhaseLagRecoveryRequiredEffectiveCount,
                phaseLagRecoveryUpdateOrBoundaryEffectiveCount = rowPhaseLagRecoveryUpdateOrBoundaryEffectiveCount,
                phaseLagRecoverySatisfiedEffectiveCount = rowPhaseLagRecoverySatisfiedEffectiveCount,
                phaseLagRecoveryViolationCount = rowPhaseLagRecoveryViolationCount,
                stationaryYawCorrectionViolationCount = rowStationaryYawCorrectionViolationCount,
                outstandingPhaseLagRecoveryCount = rowOutstandingPhaseLagRecoveryCount,
                maximumConsecutiveUnrecoveredPhaseLagCount = rowMaximumConsecutiveUnrecoveredPhaseLagCount,
                finalSynchronizationSnapshotCaptured = finalSynchronizationSnapshotCaptured,
                finalSynchronizationSnapshotStage = finalSynchronizationSnapshotCaptured ? "pre-dismount-after-captures" : "not-captured",
                finalSynchronizationSnapshotFrame = finalSynchronizationSnapshotFrame,
                finalSynchronizationAgentFrame = finalSynchronizationAgentFrame,
                finalSynchronizationSampleCount = finalSynchronizationSampleCount,
                finalSynchronizationOutstandingRecoveryCount = finalSynchronizationOutstandingRecoveryCount,
                finalSynchronizationOutstandingPositionRecoveryCount = finalSynchronizationOutstandingPositionRecoveryCount,
                finalSynchronizationQualificationPassed = finalSynchronizationQualificationPassed,
                finalSynchronizationMovementStoppedBeforeSnapshot = cleanupMovementStoppedBeforeFinalSynchronization,
                finalSynchronizationBoundaryPositionResidualWorldUnits = finalSynchronizationBoundaryPositionResidual,
                finalSynchronizationBoundaryViewPositionResidualWorldUnits = finalSynchronizationBoundaryViewPositionResidual,
                finalSynchronizationBoundaryEntityPositionResidualWorldUnits = finalSynchronizationBoundaryEntityPositionResidual,
                finalSynchronizationBoundaryFullViewRotationResidualDegrees = finalSynchronizationBoundaryFullViewRotationResidual,
                finalSynchronizationBoundaryViewYawResidualDegrees = finalSynchronizationBoundaryViewYawResidual,
                finalSynchronizationBoundaryEntityCurrentYawResidualDegrees = finalSynchronizationBoundaryEntityCurrentYawResidual,
                finalSynchronizationBoundaryMountEntityRootYawResidualDegrees = finalSynchronizationBoundaryMountEntityRootYawResidual,
                finalSynchronizationBoundaryAuthoritativePositionAdvanceWorldUnits = finalSynchronizationBoundaryAuthoritativePositionAdvance,
                finalSynchronizationBoundaryAuthoritativeYawAdvanceDegrees = finalSynchronizationBoundaryAuthoritativeYawAdvance,
                finalSynchronizationBoundaryMovementCommandAbsent = finalSynchronizationBoundaryMovementCommandAbsent,
                finalSynchronizationBoundaryWantsToMove = finalSynchronizationBoundaryWantsToMove,
                finalSynchronizationBoundaryIsReallyMoving = finalSynchronizationBoundaryIsReallyMoving,
                finalSynchronizationBoundaryClosureAttempted = finalSynchronizationBoundaryClosureAttempted,
                finalSynchronizationBoundaryClosureSucceeded = finalSynchronizationBoundaryClosureSucceeded,
                finalSynchronizationBoundaryClosureReason = finalSynchronizationBoundaryClosureReason,
                finalSynchronizationBoundaryYawPendingBefore = finalSynchronizationBoundaryYawPendingBefore,
                finalSynchronizationBoundaryPositionPendingBefore = finalSynchronizationBoundaryPositionPendingBefore,
                finalSynchronizationBoundaryYawClosedCount = finalSynchronizationBoundaryYawClosedCount,
                finalSynchronizationBoundaryPositionClosedCount = finalSynchronizationBoundaryPositionClosedCount,
                finalSynchronizationBoundaryYawPendingAfter = finalSynchronizationBoundaryYawPendingAfter,
                finalSynchronizationBoundaryPositionPendingAfter = finalSynchronizationBoundaryPositionPendingAfter,
                stationaryBoundaryClosureAttemptCount = rowStationaryBoundaryClosureAttemptCount,
                stationaryBoundaryClosureSucceededCount = rowStationaryBoundaryClosureSucceededCount,
                stationaryBoundaryClosureFailedCount = rowStationaryBoundaryClosureFailedCount,
                yawPhaseLagStationaryBoundaryClosureCount = rowYawPhaseLagStationaryBoundaryClosureCount,
                positionPhaseLagStationaryBoundaryClosureCount = rowPositionPhaseLagStationaryBoundaryClosureCount,
                synchronizationObservationCount = rowSynchronizationObservationCount,
                updateSynchronizationSampleCount = rowUpdateSampleCount,
                lateUpdateSynchronizationSampleCount = rowLateUpdateSampleCount,
                updateSynchronizationCorrectionCount = rowUpdateCorrectionCount,
                lateUpdateSynchronizationCorrectionCount = rowLateUpdateCorrectionCount,
                maximumStationaryDriftWorldUnits = rowMaximumStationaryDrift,
                maximumStuckSeconds = rowMaximumStuckSeconds,
                oscillationCount = rowOscillations,
                // This schema-v1 field remains the raw replacement count so every native path identity
                // change stays present and independently auditable in historical and forward evidence.
                unexpectedRepathCount = rowUnexpectedRepaths,
                commandReplacementCount = rowCommandReplacements,
                selectionLossCount = rowSelectionLosses,
                waypointCount = rowWaypointCount,
                endpointQualifiedWaypointCount = rowEndpointQualifiedWaypointCount,
                maximumCompletedLegFinalTargetDistanceWorldUnits = rowMaximumCompletedLegFinalTargetDistance,
                maximumCompletedLegBestTargetDistanceWorldUnits = rowMaximumCompletedLegBestTargetDistance,
                maximumTurnDegrees = rowMaximumTurnDegrees,
                nonPairInterferenceCount = rowNonPairInterferenceCount,
                nonPairUnitId = nonPairUnit == null ? null : nonPairUnit.UniqueId,
                mountFinalTargetDistanceWorldUnits = mountFinalTargetDistance,
                nonPairBestTargetDistanceWorldUnits = nonPairBestTargetDistance,
                nonPairFinalTargetDistanceWorldUnits = nonPairFinalTargetDistance,
                minimumPairNonPairSeparationWorldUnits = minimumPairNonPairSeparation,
                requiredPairNonPairSeparationWorldUnits = requiredPairNonPairSeparation,
                unmountedDoorControlPassed = rowUnmountedDoorControlPassed,
                doorFixtureLeaseCaptured = distanceDoorFixtureLeaseCaptured,
                doorFixtureOriginalOpen = distanceDoorFixtureOriginalOpen,
                doorFixtureOriginalEnabled = distanceDoorFixtureOriginalEnabled,
                doorFixtureDisableOnOpen = distanceDoorFixtureDisableOnOpen,
                doorFixtureTemporaryEnableUsed = distanceDoorFixtureTemporaryEnableUsed,
                doorFixtureRestored = distanceDoorFixtureRestored,
                doorDisableNavmeshCutWhenOpen = distanceDoorDisableNavmeshCutWhenOpen,
                doorNavmeshCutPresent = distanceDoorNavmeshCut != null,
                doorNavmeshCutEnabled = distanceDoorNavmeshCut != null && distanceDoorNavmeshCut.enabled,
                doorInitialNavmeshCutRequiresUpdate = distanceDoorInitialCutRequiresUpdate,
                doorFinalNavmeshCutRequiresUpdate = distanceDoorFinalCutRequiresUpdate,
                doorTraversalReadinessQualified = distanceDoorTraversalReadinessQualified,
                doorTraversalReadinessObservationCount = distanceDoorTraversalReadinessObservationCount,
                doorTraversalReadinessElapsedSeconds = distanceDoorTraversalReadinessElapsedSeconds,
                doorApproachSkipped = rowDoorApproachSkipped,
                stopCommandIssuedCount = rowStopCommandIssuedCount,
                restartCompleted = rowRestartCompleted,
                selectionMountNormalized = rowSelectionMountNormalized,
                selectionSwitchedAway = rowSelectionSwitchedAway,
                selectionSwitchedBack = rowSelectionSwitchedBack,
                formationSelectionNormalized = rowFormationSelectionNormalized,
                pauseEntered = rowPauseEntered,
                pauseObservationSeconds = rowPauseObservationSeconds,
                pauseMaximumDriftWorldUnits = rowPauseMaximumDrift,
                pauseExited = rowPauseExited,
                destinationCancelCommandAbsent = rowDestinationCancelCommandAbsent,
                destinationCancelRelationshipPreserved = rowDestinationCancelRelationshipPreserved,
                poseProfileId = rowPoseProfileId,
                poseBoneInventory = rowPoseBoneInventory,
                poseObservationCount = rowPoseObservationCount,
                poseHealthyObservationCount = rowPoseHealthyObservationCount,
                poseFrameAppliedObservationCount = rowPoseFrameAppliedObservationCount,
                poseApplicationFrameCount = rowPoseApplicationFrameCount,
                poseFootTargetClampCount = rowPoseFootTargetClampCount,
                poseMaximumFootTargetResidualWorldUnits = rowPoseMaximumFootTargetResidual,
                poseMaximumKneeTargetResidualWorldUnits = rowPoseMaximumKneeTargetResidual,
                poseMaximumSegmentLengthResidualWorldUnits = rowPoseMaximumSegmentLengthResidual,
                poseMaximumApplyMicroseconds = rowPoseMaximumApplyMicroseconds,
                poseAverageApplyMicroseconds = rowPoseAverageApplyMicroseconds,
                poseMaximumPelvisLocalFrameDeltaWorldUnits = rowPoseMaximumPelvisLocalFrameDelta,
                poseMaximumLeftFootLocalFrameDeltaWorldUnits = rowPoseMaximumLeftFootLocalFrameDelta,
                poseMaximumRightFootLocalFrameDeltaWorldUnits = rowPoseMaximumRightFootLocalFrameDelta,
                poseMaximumComponentCount = rowPoseMaximumComponentCount,
                poseMaximumBoneCount = rowPoseMaximumBoneCount,
                poseFailure = rowPoseFailure,
                walkMovingSampleCount = rowWalkMovingSampleCount,
                runMovingSampleCount = rowRunMovingSampleCount,
                walkMaximumSpeedWorldUnitsPerSecond = rowWalkMaximumSpeed,
                runMaximumSpeedWorldUnitsPerSecond = rowRunMaximumSpeed,
                equipmentSets = equipmentSets.ToArray(),
                uiObservations = uiObservations.ToArray(),
                uiRiderPortraitSelected = rowUiRiderPortraitSelected,
                uiRiderSelectionCircleSelected = rowUiRiderSelectionCircleSelected,
                uiRiderActionBarOwned = rowUiRiderActionBarOwned,
                uiMountNormalized = rowUiMountNormalized,
                uiAwayOwned = rowUiAwayOwned,
                uiBackOwned = rowUiBackOwned,
                uiOverlayRendered = rowUiOverlayRendered,
                uiOverlayRepaintCountBefore = rowOverlayRepaintCountBefore,
                uiOverlayRepaintCountAfter = rowOverlayRepaintCountAfter,
                uiOverlayLabel = rowOverlayEvidence.Label,
                uiOverlayEnabled = rowOverlayEvidence.Enabled,
                uiOverlayVisible = rowOverlayEvidence.Visible,
                uiOverlayButtonActivationCount = rowOverlayEvidence.ButtonActivationCount,
                uiObservationFailure = rowUiObservationFailure,
                cameraFollowAccepted = rowCameraFollowAccepted,
                cameraObservationCount = rowCameraTotalObservationCount,
                cameraMinimumTargetResidualWorldUnits = rowCameraMinimumTargetResidual,
                cameraMaximumTargetResidualWorldUnits = rowCameraMaximumTargetResidual,
                cameraFinalTargetResidualWorldUnits = rowCameraFinalTargetResidual,
                cameraMinimumRigResidualWorldUnits = rowCameraMinimumRigResidual,
                cameraMaximumRigResidualWorldUnits = rowCameraMaximumRigResidual,
                cameraAwayObserved = rowCameraAwayObserved,
                cameraBackObserved = rowCameraBackObserved,
                cleanupTrigger = pendingCleanupTrigger.ToString(),
                cleanupSucceeded = cleanupAttemptSucceeded,
                cleanupResult = cleanupResult,
                cleanupResidual = cleanupResidual,
                cleanupBefore = cleanupBefore,
                cleanupAfter = cleanupAfter,
                selectionCoverage = IsPresentationRow(currentRow)
                    ? "Exact SelectionManager identities plus native portrait controller, CharacterUIDecal selection circle, ActionBarManager owner, IMGUI repaint, and/or native CameraUnitFollower observations as applicable; physical pointer injection remains reserved for manual review."
                    : "SelectionManager.SelectedUnits and scoped mount-to-rider normalization only; active portrait and camera-follow state are not asserted by this row.",
                poseCoverage = "Exact supported seven-bone profile, analytical target/segment residuals, local per-frame deltas, frame cost, component ownership, and baseline cleanup; subjective visual acceptability remains manual-review-only.",
                formationCoverage = "Stock group-command recipients, final/best target distance, corpulence clearance, and uninvolved command identity only; authored formation-slot persistence is not asserted.",
                door = selectedDoor == null ? null : BuildHierarchyName(selectedDoor.transform),
                doorNear = PositionEvidence.From(doorNearPoint),
                doorFar = PositionEvidence.From(doorFarPoint),
                screenshots = screenshots.ToArray(),
                screenshotCaptureErrors = captureErrors.ToArray(),
                errors = assertions.Errors
            });

            if (string.Equals(result.Status, "PASS", StringComparison.Ordinal))
            {
                logger.Info("Movement runtime row PASS: " + currentRow + " (" + assertions.PassCount + " assertions).");
            }
            else
            {
                logger.Warning("Movement runtime row FAIL: " + currentRow + " (" + assertions.FailureCount + " failed assertions).");
            }

            rowIndex++;
            currentRow = null;
            assertions = null;
            pairSnapshot = null;
            selectionSnapshot = null;
            rider = null;
            mount = null;
            nonPairUnit = null;
            touchedUnits.Clear();
            rowClock.Reset();
            phaseClock.Reset();
            step = EngineStep.BeginRow;
        }

        private void CompleteRemainingAsNotRun(string reason)
        {
            while (rowIndex < selectedRows.Count)
            {
                var row = selectedRows[rowIndex++];
                results.Add(new RuntimeSubscenarioResult
                {
                    Name = row,
                    Status = "FAIL",
                    AssertionPassCount = 0,
                    AssertionFailCount = 1,
                    Errors = new[] { reason }
                });
                errors.Add(row + ": " + reason);
            }
        }

        private void Complete()
        {
            StopTouchedMovement();
            BestEffortDismount(CleanupTrigger.Exception);
            RestorePause();
            RestoreSelection();
            CloseEvidenceWriter();
            RestoreSettings();
            suiteClock.Stop();
            rowClock.Stop();
            phaseClock.Stop();
            completed = true;
            logger.Info("Movement runtime engine completed with " + results.Count + " row result(s).");
        }

        private void CloseEvidenceWriter()
        {
            if (evidenceWriter == null) { return; }
            try
            {
                evidenceWriter.Flush();
                evidenceWriter.Dispose();
            }
            catch (Exception exception)
            {
                errors.Add("Movement evidence finalization threw " + exception.GetType().Name + ": " + exception.Message);
                logger.Exception("Movement evidence finalization threw", exception);
            }
            finally
            {
                evidenceWriter = null;
            }
        }

        private void AssertExpectedSelection(bool condition)
        {
            if (!condition)
            {
                navigationSelectionLosses++;
            }
        }

        private void ObserveExpectedSelection()
        {
            var selected = RequireSelectionManager().SelectedUnits;
            if (navigationMode == NavigationMode.UnmountedControl)
            {
                AssertExpectedSelection(selected.Count == 1 && selected[0] == mount);
            }
            else if (navigationMode == NavigationMode.Formation)
            {
                AssertExpectedSelection(selected.Contains(rider) && selected.Contains(nonPairUnit) && !selected.Contains(mount));
            }
            else
            {
                AssertExpectedSelection(selected.Contains(rider) && !selected.Contains(mount));
            }
        }

        private void ObserveUninvolvedCommands()
        {
            if (uninvolvedCommands == null)
            {
                return;
            }
            var changed = new List<UnitEntityData>();
            foreach (var pair in uninvolvedCommands)
            {
                if (!ReferenceEquals(pair.Key.Commands.Move, pair.Value))
                {
                    rowNonPairInterferenceCount++;
                    TrackTouched(pair.Key);
                    changed.Add(pair.Key);
                }
            }
            foreach (var unit in changed)
            {
                uninvolvedCommands[unit] = unit.Commands.Move;
            }
        }

        private Dictionary<UnitEntityData, object> CaptureUninvolvedMoveCommands(UnitEntityData selectedNonPair)
        {
            var captured = new Dictionary<UnitEntityData, object>();
            var controllable = Game.Instance?.Player?.ControllableCharacters;
            if (controllable == null)
            {
                return captured;
            }
            foreach (var unit in controllable)
            {
                if (unit != null && unit != rider && unit != mount && unit != selectedNonPair && unit.Commands.Move == null)
                {
                    captured[unit] = unit.Commands.Move;
                }
            }
            return captured;
        }

        private UnitEntityData FindIdleNonPairControllable()
        {
            var controllable = Game.Instance?.Player?.ControllableCharacters;
            if (controllable == null)
            {
                return null;
            }
            foreach (var unit in controllable)
            {
                var agent = unit?.View?.AgentASP;
                if (unit != null && unit != rider && unit != mount && unit.IsInGame && unit.IsDirectlyControllable &&
                    unit.Commands != null && unit.Commands.Move == null && agent != null && agent.enabled &&
                    !agent.WantsToMove && !agent.IsReallyMoving)
                {
                    return unit;
                }
            }
            return null;
        }

        private bool TrySelectOpenDoorCandidate(
            out DoorCandidate selected,
            out string reason,
            bool requireOutsideInteractionRange = false)
        {
            selected = null;
            reason = null;
            var doors = UnityEngine.Object.FindObjectsOfType<StandardDoor>()
                .Where(door => door != null && door.isActiveAndEnabled && door.gameObject.activeInHierarchy)
                .OrderBy(door => PlanarDistance(mount.Position, door.transform.position))
                .ThenBy(door => BuildHierarchyName(door.transform), StringComparer.Ordinal)
                .ToArray();
            var openCount = 0;
            foreach (var door in doors)
            {
                bool isOpen;
                try
                {
                    isOpen = door.IsOpen;
                }
                catch
                {
                    continue;
                }
                if (!isOpen)
                {
                    continue;
                }
                openCount++;
                var centerDistance = PlanarDistance(mount.Position, door.transform.position);
                if (centerDistance > 28.0d)
                {
                    continue;
                }
                if (requireOutsideInteractionRange && centerDistance <= door.ProximityRadius + 0.5f)
                {
                    continue;
                }
                var clearance = Math.Max(3.5f, mount.Corpulence * 2.0f + 1.0f);
                var doorToMount = PlanarDirection(door.transform.position, mount.Position);
                var axes = new[] { PlanarNormalized(door.transform.forward), PlanarNormalized(door.transform.right) }
                    .OrderByDescending(axis => Math.Abs(Vector3.Dot(axis, doorToMount)))
                    .ToArray();
                foreach (var axis in axes)
                {
                    if (axis.sqrMagnitude < 0.5f)
                    {
                        continue;
                    }
                    var first = door.transform.position - axis * clearance;
                    var second = door.transform.position + axis * clearance;
                    if (PlanarDistance(mount.Position, second) < PlanarDistance(mount.Position, first))
                    {
                        var temporary = first;
                        first = second;
                        second = temporary;
                    }
                    var directCrossing = PlanarDistance(first, second);
                    if (directCrossing < MinimumRadialDistance || directCrossing > MaximumRadialDistance * 2.0f)
                    {
                        continue;
                    }
                    selected = new DoorCandidate(door, first, second);
                    return true;
                }
            }
            reason = openCount == 0
                ? "Doorway row found no active open StandardDoor; no door was mutated and no mounted inference was made."
                : "Doorway row found " + openCount + " active open StandardDoor object(s), but none had a bounded nearby geometry candidate" +
                    (requireOutsideInteractionRange ? " outside immediate interaction range" : string.Empty) +
                    " for the Mammoth control.";
            return false;
        }

        private IReadOnlyList<Vector3> BuildRadialCandidates(Vector3 origin, float orientation, bool preferLocalCandidates)
        {
            var forward = Quaternion.Euler(0f, orientation, 0f) * Vector3.forward;
            forward = PlanarNormalized(forward);
            var right = new Vector3(forward.z, 0f, -forward.x);
            var directions = new[]
            {
                forward,
                PlanarNormalized(forward + right),
                right,
                PlanarNormalized(-forward + right),
                -forward,
                PlanarNormalized(-forward - right),
                -right,
                PlanarNormalized(forward - right)
            };
            var candidates = new List<Vector3>();
            // BD measured the nearby 5/8/11 metre routes as physically level.
            // The slope fixture alone searches farther inside the existing
            // 33 metre endpoint limit; all native path/motion checks still apply.
            var distances = currentRow == Chunk4SlopeRow
                ? new[] { 32.0f, 22.0f, MaximumRadialDistance }
                : preferLocalCandidates
                ? MovementRadialDistanceOrder.CreateLocalFirst(MinimumRadialDistance, 8.0f, MaximumRadialDistance)
                : new[] { MaximumRadialDistance, 8.0f, MinimumRadialDistance };
            foreach (var distance in distances)
            {
                foreach (var direction in directions)
                {
                    candidates.Add(origin + direction * distance);
                }
            }
            return candidates;
        }

        private bool PathCrossesSelectedDoor(IList<Vector3> points)
        {
            if (selectedDoor == null || points == null || points.Count < 2)
            {
                return false;
            }

            var center = selectedDoor.transform.position;
            var normal = PlanarDirection(doorNearPoint, doorFarPoint);
            if (normal.sqrMagnitude < 0.5f)
            {
                return false;
            }

            var minimumSide = double.MaxValue;
            var maximumSide = double.MinValue;
            var minimumSegmentDistance = double.MaxValue;
            for (var index = 0; index < points.Count; index++)
            {
                var relative = points[index] - center;
                var side = relative.x * normal.x + relative.z * normal.z;
                minimumSide = Math.Min(minimumSide, side);
                maximumSide = Math.Max(maximumSide, side);
                if (index > 0)
                {
                    minimumSegmentDistance = Math.Min(minimumSegmentDistance, SegmentPlanarDistance(center, points[index - 1], points[index]));
                }
            }

            var apertureProxy = Math.Max(2.5d, mount.Corpulence + 1.0d);
            return minimumSide < -0.25d && maximumSide > 0.25d && minimumSegmentDistance <= apertureProxy;
        }

        private static double SegmentPlanarDistance(Vector3 point, Vector3 segmentStart, Vector3 segmentEnd)
        {
            var dx = (double)segmentEnd.x - segmentStart.x;
            var dz = (double)segmentEnd.z - segmentStart.z;
            var lengthSquared = dx * dx + dz * dz;
            if (lengthSquared <= 0.000001d)
            {
                return PlanarDistance(point, segmentStart);
            }
            var px = (double)point.x - segmentStart.x;
            var pz = (double)point.z - segmentStart.z;
            var amount = Math.Max(0.0d, Math.Min(1.0d, (px * dx + pz * dz) / lengthSquared));
            var closest = new Vector3((float)(segmentStart.x + dx * amount), point.y, (float)(segmentStart.z + dz * amount));
            return PlanarDistance(point, closest);
        }

        private void SelectOnly(UnitEntityData unit)
        {
            if (unit == null || unit.View == null)
            {
                throw new InvalidOperationException("Cannot select a missing unit/view.");
            }
            RequireSelectionManager().SelectUnit(unit.View, true, false, false);
        }

        private SelectionManager RequireSelectionManager()
        {
            var selection = SelectionManager.Instance;
            if (selection == null)
            {
                throw new InvalidOperationException("Kingmaker SelectionManager is unavailable.");
            }
            return selection;
        }

        private void StopTouchedMovement()
        {
            foreach (var unit in touchedUnits)
            {
                try
                {
                    unit?.Commands?.InterruptMove();
                    unit?.View?.StopMoving();
                }
                catch (Exception exception)
                {
                    var message = "Best-effort touched-unit stop failed for " + (unit == null ? "<missing>" : unit.UniqueId) +
                        ": " + exception.GetType().Name + ": " + exception.Message;
                    if (assertions != null) { assertions.Fail(message); }
                    else { errors.Add(message); }
                    logger.Warning("Best-effort touched-unit stop failed: " + exception.GetType().Name + ": " + exception.Message);
                }
            }
        }

        private void AssertTouchedMovementStopped()
        {
            foreach (var unit in touchedUnits)
            {
                try
                {
                    if (unit == null || unit.View == null || unit.View.AgentASP == null || unit.Commands == null)
                    {
                        FailCurrent("A test-issued movement recipient disappeared before stop verification.");
                        continue;
                    }
                    assertions.Check(unit.Commands.Move == null && !unit.View.AgentASP.WantsToMove && !unit.View.AgentASP.IsReallyMoving,
                        "Test-issued movement was stopped for " + unit.UniqueId + ".",
                        "Test-issued movement or destination remained active for " + unit.UniqueId + ".");
                }
                catch (Exception exception)
                {
                    FailCurrent("Touched-unit stop verification threw " + exception.GetType().Name + ": " + exception.Message);
                }
            }
        }

        private void TrackTouched(UnitEntityData unit)
        {
            if (unit != null && !touchedUnits.Contains(unit))
            {
                touchedUnits.Add(unit);
            }
        }

        private void RestorePause()
        {
            if (!pauseLeaseOwned || Game.Instance == null)
            {
                return;
            }
            if (Game.Instance.IsPaused != originalPause)
            {
                Game.Instance.IsPaused = originalPause;
            }
            pauseLeaseOwned = false;
        }

        private bool PauseMatchesSnapshot()
        {
            return Game.Instance != null && Game.Instance.IsPaused == originalPause;
        }

        private void RestoreSelection()
        {
            if (selectionSnapshot == null)
            {
                return;
            }
            selectionSnapshot.Restore();
        }

        private bool SelectionMatchesSnapshot()
        {
            return selectionSnapshot == null || selectionSnapshot.MatchesCurrent();
        }

        private void RestoreSettings()
        {
            if (!settingLeaseOwned)
            {
                return;
            }
            settings.EnableUnsafeMovementExperiment = originalUnsafeMovementSetting;
            settings.EnablePairedActivation = originalPairedActivationSetting;
            settingLeaseOwned = false;
        }

        private void CaptureMilestone(string milestone)
        {
            if (!CaptureMilestones.Contains(milestone) || currentRow == null)
            {
                return;
            }
            screenshotCapture.Enqueue(currentRow, milestone, frameNumber + 1);
        }

        private void CommitScreenshot(MovementScreenshotCaptureRequest request, byte[] bytes)
        {
            if (request == null)
            {
                throw new ArgumentNullException(nameof(request));
            }
            if (bytes == null || bytes.Length == 0)
            {
                throw new ArgumentException("Screenshot bytes are required.", nameof(bytes));
            }
            if (!string.Equals(currentRow, request.Row, StringComparison.Ordinal) || !CaptureMilestones.Contains(request.Milestone))
            {
                throw new InvalidOperationException("Screenshot completion does not belong to the active allowlisted movement row and milestone.");
            }

            int captureCount;
            captureCounts.TryGetValue(request.Milestone, out captureCount);
            captureCount++;
            captureCounts[request.Milestone] = captureCount;
            var fileName = GetRowToken(request.Row) + "-" + request.Milestone + "-" + captureCount.ToString("00", CultureInfo.InvariantCulture) + ".png";
            var visualsRoot = Path.Combine(evidenceRoot, "movement-visuals");
            Directory.CreateDirectory(visualsRoot);
            var path = Path.Combine(visualsRoot, fileName);
            using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.Read))
            {
                stream.Write(bytes, 0, bytes.Length);
                stream.Flush();
            }
            screenshots.Add(new ScreenshotEvidence
            {
                Milestone = request.Milestone,
                RelativePath = "movement-visuals/" + fileName,
                Length = bytes.LongLength,
                Sha256 = ComputeSha256(bytes)
            });
        }

        private void RecordScreenshotFailure(MovementScreenshotCaptureRequest request, string reason)
        {
            var row = request == null ? currentRow : request.Row;
            var milestone = request == null ? "unknown" : request.Milestone;
            var error = "Screenshot evidence failed for " + (row ?? "unknown-row") + "/" + milestone + ": " + (reason ?? "unknown failure");
            captureErrors.Add(error);
            if (assertions != null && string.Equals(currentRow, row, StringComparison.Ordinal))
            {
                assertions.Fail(error);
            }
            else
            {
                errors.Add(error);
            }
            logger.Warning(error);
        }

        private void WriteEvidence(object value)
        {
            if (evidenceWriter == null)
            {
                return;
            }
            var serializer = JsonSerializer.Create(EvidenceJsonSettings);
            var payload = JObject.FromObject(value, serializer);
            var record = new JObject
            {
                { "schemaVersion", 1 },
                { "runId", request.RunId },
                { "scenario", request.Scenario },
                { "row", currentRow },
                { "branch", request.Branch },
                { "commit", request.Commit },
                { "productVersion", request.ProductVersion },
                { "dllSha256", request.DllSha256 },
                { "dllMvid", request.DllMvid },
                { "sequence", evidenceSequence++ },
                { "utcTimestamp", DateTimeOffset.UtcNow.ToString("o", CultureInfo.InvariantCulture) }
            };
            if (IsChunk4Traversal) record["pairedConfiguration"] = CaptureChunk4TraversalConfiguration();
            if (IsChunk4Traversal && (string)payload["kind"] == "movement-row-result")
            {
                record["firstPhaseViolation"] = rowFirstPhaseViolation == null ? JValue.CreateNull() : JToken.FromObject(rowFirstPhaseViolation, serializer);
                record["nativeMovementControllerUpdates"] = rowNativeMovementControllerUpdates;
                record["nativeMovingTicks"] = rowNativeMovingTicks;
            }
            if (IsChunk4Traversal && currentRow == "mounted-distance-door-interaction" && (string)payload["kind"] == "movement-row-result") record["nativeBlockedDoor"] = chunk4BlockedDoorEvidence;
            if (currentRow == Chunk4SlopeRow && (string)payload["kind"] == "movement-row-result") record["nativeSlope"] = CaptureChunk4Slope();
            foreach (var property in payload.Properties())
            {
                if (record.Property(property.Name) != null)
                {
                    throw new InvalidOperationException("Movement evidence payload duplicated an owned identity field: " + property.Name + ".");
                }
                record.Add(property.Name, property.Value);
            }
            evidenceWriter.WriteLine(record.ToString(Formatting.None));
            evidenceWriter.Flush();
        }

        private void ResetRowMetrics()
        {
            rowFirstPhaseViolation = null;
            rowNativeMovementControllerUpdates = 0L;
            rowNativeMovingTicks = 0L;
            if (mountSpeedLeaseOwned || equipmentSetLeaseOwned || cameraFollowerLeaseOwned)
            {
                throw new InvalidOperationException("A prior presentation observation lease remained active at row reset.");
            }
            rowMaximumPreCorrectionResidual = 0.0d;
            rowMaximumInitialConfigurationResidual = 0.0d;
            rowMaximumUpdatePreCorrectionResidual = 0.0d;
            rowMaximumLateUpdatePreCorrectionResidual = 0.0d;
            rowMaximumUpdatePreCorrectionRotation = 0.0d;
            rowMaximumLateUpdatePreCorrectionRotation = 0.0d;
            rowMaximumPostCorrectionResidual = 0.0d;
            rowMaximumPostCorrectionRotation = 0.0d;
            rowMaximumRawCurrentPositionResidual = 0.0d;
            rowMaximumUpdateRawCurrentPositionResidual = 0.0d;
            rowMaximumLateUpdateRawCurrentPositionResidual = 0.0d;
            rowMaximumViewCurrentPositionResidual = 0.0d;
            rowMaximumEntityRawCurrentPositionResidual = 0.0d;
            rowMaximumEntityPreviousAuthoritativePositionResidual = 0.0d;
            rowMaximumEntityPhaseAdjustedPositionResidual = 0.0d;
            rowMaximumAuthoritativePositionDelta = 0.0d;
            rowMaximumEntityRawPositionLagExcess = 0.0d;
            rowPositionPhaseLagObservedCount = 0L;
            rowPositionPhaseLagPermittedCount = 0L;
            rowPositionPhaseLagSameFrameUpdateReferenceCount = 0L;
            rowPositionPhaseLagEligibleReferenceCount = 0L;
            rowPositionPhaseLagViolationCount = 0L;
            rowPositionPhaseLagRecoveryRequiredCount = 0L;
            rowPositionPhaseLagRecoveryUpdateCount = 0L;
            rowPositionPhaseLagRecoverySatisfiedCount = 0L;
            rowPositionPhaseLagRecoveryRequiredEffectiveCount = 0L;
            rowPositionPhaseLagRecoveryUpdateOrBoundaryEffectiveCount = 0L;
            rowPositionPhaseLagRecoverySatisfiedEffectiveCount = 0L;
            rowPositionPhaseLagRecoveryViolationCount = 0L;
            rowStationaryPositionCorrectionViolationCount = 0L;
            rowOutstandingPositionPhaseLagRecoveryCount = 0L;
            rowMaximumConsecutiveUnrecoveredPositionPhaseLagCount = 0L;
            rowMaximumViewCurrentYawResidual = 0.0d;
            rowMaximumFullViewCurrentRotationResidual = 0.0d;
            rowMaximumMountEntityRootYawResidual = 0.0d;
            rowMaximumEntityRawCurrentYawResidual = 0.0d;
            rowMaximumEntityPreviousAuthoritativeYawResidual = 0.0d;
            rowMaximumEntityPhaseAdjustedYawResidual = 0.0d;
            rowMaximumAuthoritativeYawDelta = 0.0d;
            rowMaximumEntityRawLagExcess = 0.0d;
            rowPhaseLagObservedCount = 0L;
            rowPhaseLagPermittedCount = 0L;
            rowPhaseLagSameFrameUpdateReferenceCount = 0L;
            rowPhaseLagEligibleReferenceCount = 0L;
            rowPhaseLagViolationCount = 0L;
            rowPhaseLagRecoveryRequiredCount = 0L;
            rowPhaseLagRecoveryUpdateCount = 0L;
            rowPhaseLagRecoverySatisfiedCount = 0L;
            rowPhaseLagRecoveryRequiredEffectiveCount = 0L;
            rowPhaseLagRecoveryUpdateOrBoundaryEffectiveCount = 0L;
            rowPhaseLagRecoverySatisfiedEffectiveCount = 0L;
            rowPhaseLagRecoveryViolationCount = 0L;
            rowStationaryYawCorrectionViolationCount = 0L;
            rowOutstandingPhaseLagRecoveryCount = 0L;
            rowMaximumConsecutiveUnrecoveredPhaseLagCount = 0L;
            rowStationaryBoundaryClosureAttemptCount = 0L;
            rowStationaryBoundaryClosureSucceededCount = 0L;
            rowStationaryBoundaryClosureFailedCount = 0L;
            rowYawPhaseLagStationaryBoundaryClosureCount = 0L;
            rowPositionPhaseLagStationaryBoundaryClosureCount = 0L;
            finalSynchronizationSnapshotCaptured = false;
            finalSynchronizationSnapshotFrame = 0L;
            finalSynchronizationAgentFrame = 0L;
            finalSynchronizationSampleCount = 0L;
            finalSynchronizationOutstandingRecoveryCount = 0L;
            finalSynchronizationOutstandingPositionRecoveryCount = 0L;
            finalSynchronizationQualificationPassed = false;
            finalSynchronizationBoundaryPositionResidual = 0.0d;
            finalSynchronizationBoundaryFullViewRotationResidual = 0.0d;
            finalSynchronizationBoundaryViewYawResidual = 0.0d;
            finalSynchronizationBoundaryEntityCurrentYawResidual = 0.0d;
            finalSynchronizationBoundaryMountEntityRootYawResidual = 0.0d;
            finalSynchronizationBoundaryViewPositionResidual = 0.0d;
            finalSynchronizationBoundaryEntityPositionResidual = 0.0d;
            finalSynchronizationBoundaryAuthoritativePositionAdvance = 0.0d;
            finalSynchronizationBoundaryAuthoritativeYawAdvance = 0.0d;
            finalSynchronizationBoundaryMovementCommandAbsent = false;
            finalSynchronizationBoundaryWantsToMove = false;
            finalSynchronizationBoundaryIsReallyMoving = false;
            finalSynchronizationBoundaryClosureAttempted = false;
            finalSynchronizationBoundaryClosureSucceeded = false;
            finalSynchronizationBoundaryClosureReason = "not-captured";
            finalSynchronizationBoundaryYawPendingBefore = 0L;
            finalSynchronizationBoundaryPositionPendingBefore = 0L;
            finalSynchronizationBoundaryYawClosedCount = 0L;
            finalSynchronizationBoundaryPositionClosedCount = 0L;
            finalSynchronizationBoundaryYawPendingAfter = 0L;
            finalSynchronizationBoundaryPositionPendingAfter = 0L;
            cleanupMovementStoppedBeforeFinalSynchronization = false;
            rowMaximumStationaryDrift = 0.0d;
            rowMaximumStuckSeconds = 0.0d;
            rowOscillations = 0;
            rowUnexpectedRepaths = 0;
            rowUnattributedRepaths = 0;
            rowCommandReplacements = 0;
            rowSelectionLosses = 0;
            rowWaypointCount = 0;
            rowEndpointQualifiedWaypointCount = 0;
            rowMaximumCompletedLegFinalTargetDistance = 0.0d;
            rowMaximumCompletedLegBestTargetDistance = 0.0d;
            rowMaximumTurnDegrees = 0.0d;
            rowNonPairInterferenceCount = 0;
            rowSynchronizationObservationCount = 0L;
            rowUpdateSampleCount = 0L;
            rowLateUpdateSampleCount = 0L;
            rowUpdateCorrectionCount = 0L;
            rowLateUpdateCorrectionCount = 0L;
            rowSynchronizationFailureRecorded = false;
            rowUnmountedDoorControlPassed = false;
            rowDoorApproachSkipped = false;
            rowStopCommandIssuedCount = 0;
            rowRestartCompleted = false;
            rowSelectionMountNormalized = false;
            rowSelectionSwitchedAway = false;
            rowSelectionSwitchedBack = false;
            rowFormationSelectionNormalized = false;
            rowPauseEntered = false;
            rowPauseObservationSeconds = 0.0d;
            rowPauseMaximumDrift = 0.0d;
            rowPauseExited = false;
            rowDestinationCancelCommandAbsent = false;
            rowDestinationCancelRelationshipPreserved = false;
            rowPoseObservationCount = 0L;
            rowPoseHealthyObservationCount = 0L;
            rowPoseFrameAppliedObservationCount = 0L;
            rowPoseApplicationFrameCount = 0L;
            rowPoseFootTargetClampCount = 0L;
            rowPoseMaximumFootTargetResidual = 0.0d;
            rowPoseMaximumKneeTargetResidual = 0.0d;
            rowPoseMaximumSegmentLengthResidual = 0.0d;
            rowPoseMaximumApplyMicroseconds = 0.0d;
            rowPoseAverageApplyMicroseconds = 0.0d;
            rowPoseMaximumPelvisLocalFrameDelta = 0.0d;
            rowPoseMaximumLeftFootLocalFrameDelta = 0.0d;
            rowPoseMaximumRightFootLocalFrameDelta = 0.0d;
            previousPosePelvisLocal = Vector3.zero;
            previousPoseLeftFootLocal = Vector3.zero;
            previousPoseRightFootLocal = Vector3.zero;
            previousPoseSampleAvailable = false;
            rowPoseProfileId = null;
            rowPoseBoneInventory = null;
            rowPoseFailure = null;
            rowPoseMaximumComponentCount = 0;
            rowPoseMaximumBoneCount = 0;
            rowWalkMaximumSpeed = 0.0d;
            rowRunMaximumSpeed = 0.0d;
            rowWalkMovingSampleCount = 0;
            rowRunMovingSampleCount = 0;
            originalMountMaxSpeedOverride = null;
            originalMountEffectiveMaxSpeed = 0f;
            originalEquipmentSetIndex = 0;
            equipmentSetIndices = null;
            equipmentSetCursor = 0;
            equipmentSets.Clear();
            cameraFollowerSnapshot = null;
            cameraExpectedUnit = null;
            rowCameraObservationCount = 0;
            rowCameraTotalObservationCount = 0;
            rowCameraMinimumTargetResidual = double.MaxValue;
            rowCameraMaximumTargetResidual = 0.0d;
            rowCameraFinalTargetResidual = double.MaxValue;
            rowCameraMinimumRigResidual = double.MaxValue;
            rowCameraMaximumRigResidual = 0.0d;
            rowCameraFollowAccepted = false;
            rowCameraAwayObserved = false;
            rowCameraBackObserved = false;
            rowOverlayRepaintCountBefore = 0L;
            rowOverlayRepaintCountAfter = 0L;
            rowOverlayEvidence = default(PresentationOverlayEvidence);
            rowUiRiderPortraitSelected = false;
            rowUiRiderSelectionCircleSelected = false;
            rowUiRiderActionBarOwned = false;
            rowUiMountNormalized = false;
            rowUiAwayOwned = false;
            rowUiBackOwned = false;
            rowUiOverlayRendered = false;
            rowUiObservationFailure = null;
            uiObservations.Clear();
            previousLegDirection = Vector3.zero;
            selectedDoor = null;
            doorNearPoint = Vector3.zero;
            doorFarPoint = Vector3.zero;
            doorInteractionRiderStart = Vector3.zero;
            doorInteractionMountStart = Vector3.zero;
            rowMountedAtLeastOnce = false;
            distanceDoorFixtureLeaseCaptured = false;
            distanceDoorFixtureOriginalOpen = false;
            distanceDoorFixtureOriginalEnabled = false;
            distanceDoorFixtureDisableOnOpen = false;
            distanceDoorFixtureTemporaryEnableUsed = false;
            distanceDoorFixtureRestored = false;
            distanceDoorNavmeshCut = null;
            distanceDoorDisableNavmeshCutWhenOpen = false;
            distanceDoorInitialCutRequiresUpdate = null;
            distanceDoorFinalCutRequiresUpdate = false;
            distanceDoorTraversalReadinessQualified = false;
            distanceDoorTraversalReadinessObservationCount = 0;
            distanceDoorTraversalReadinessStartedAt = 0.0d;
            distanceDoorTraversalReadinessElapsedSeconds = 0.0d;
            uninvolvedCommands = null;
            requiredPairNonPairSeparation = 0.0d;
        }

        private void ResetNavigationMetrics()
        {
            navigationDestination = Vector3.zero;
            navigationStart = Vector3.zero;
            navigationStablePosition = Vector3.zero;
            navigationCommand = null;
            navigationPath = null;
            navigationPathFirstObservedFrame = -1;
            navigationStartedAt = 0.0d;
            navigationStableStartedAt = 0.0d;
            navigationEndpointDistance.Reset();
            navigationPreviousDistance = double.MaxValue;
            navigationMovedDistance = 0.0d;
            navigationMaximumStationaryDrift = 0.0d;
            navigationMaximumStuckSeconds = 0.0d;
            navigationAwayFrameRun = 0;
            navigationWasApproaching = false;
            navigationOscillations = 0;
            navigationRepaths = 0;
            navigationUnattributedRepaths = 0;
            navigationCommandReplacements = 0;
            navigationSelectionLosses = 0;
            navigationPauseRequested = false;
            navigationPauseStartedAt = 0.0d;
            navigationPausePosition = Vector3.zero;
            navigationPauseDrift = 0.0d;
            nonPairCommand = null;
            nonPairStart = Vector3.zero;
            nonPairTarget = Vector3.zero;
            nonPairMovedDistance = 0.0d;
            nonPairBestTargetDistance = double.MaxValue;
            nonPairFinalTargetDistance = double.MaxValue;
            mountFinalTargetDistance = double.MaxValue;
            minimumPairNonPairSeparation = double.MaxValue;
        }

        private void ResetPathProbe()
        {
            probeCandidates.Clear();
            probeRejections.Clear();
            probeIndex = 0;
            probeGeneration++;
            probePending = false;
            probeCallbackReady = false;
            probeCallbackAccepted = false;
            probeCallbackReason = null;
            probeRequested = Vector3.zero;
            probeEndpoint = Vector3.zero;
            probePathLength = 0.0d;
            probeDirectionFilter = null;
            probeDoorStrict = false;
        }

        private void FailCurrent(string message)
        {
            if (assertions == null)
            {
                assertions = new AssertionRecorder();
            }
            assertions.Fail(message);
        }

        private void RecordCleanupFailure(string message)
        {
            if (assertions != null && currentRow != null)
            {
                assertions.Fail(message);
            }
            else
            {
                errors.Add(message);
            }
        }

        private static IReadOnlyList<string> SelectRows(string scenario)
        {
            var chunk4Rows = SelectChunk4TraversalRows(scenario);
            if (chunk4Rows != null) return chunk4Rows;
            if (string.Equals(scenario, "movement-suite", StringComparison.Ordinal))
            {
                return SuiteRows;
            }
            if (string.Equals(scenario, "presentation-suite", StringComparison.Ordinal))
            {
                return PresentationRows;
            }
            if (string.Equals(scenario, "mounted-distance-door-interaction", StringComparison.Ordinal))
            {
                return new[] { scenario };
            }
            foreach (var row in SuiteRows)
            {
                if (string.Equals(row, scenario, StringComparison.Ordinal))
                {
                    return new[] { row };
                }
            }
            foreach (var row in PresentationRows)
            {
                if (string.Equals(row, scenario, StringComparison.Ordinal))
                {
                    return new[] { row };
                }
            }
            return null;
        }

        private static bool IsPresentationRow(string row)
        {
            return Array.IndexOf(PresentationRows, row) >= 0;
        }

        private static bool IsDoorwayPresentationRow(string row)
        {
            return string.Equals(row, "mounted-pair-doorway", StringComparison.Ordinal) ||
                string.Equals(row, "pose-doorway-formation", StringComparison.Ordinal) ||
                string.Equals(row, "mounted-distance-door-interaction", StringComparison.Ordinal);
        }

        private static string FormatTransitionErrors(TransitionResult result)
        {
            if (result == null)
            {
                return "transition result was null";
            }
            return result.Errors == null || result.Errors.Count == 0
                ? "state=" + result.State
                : string.Join(" | ", result.Errors);
        }

        private string FormatProbeRejections()
        {
            return probeRejections.Count == 0 ? "none recorded" : string.Join("; ", probeRejections.Take(8).ToArray());
        }

        private static double PlanarDistance(Vector3 first, Vector3 second)
        {
            var x = (double)first.x - second.x;
            var z = (double)first.z - second.z;
            return Math.Sqrt(x * x + z * z);
        }

        private static Vector3 PlanarDirection(Vector3 from, Vector3 to)
        {
            return PlanarNormalized(new Vector3(to.x - from.x, 0f, to.z - from.z));
        }

        private static Vector3 PlanarNormalized(Vector3 vector)
        {
            vector.y = 0f;
            return vector.sqrMagnitude <= 0.0001f ? Vector3.zero : vector.normalized;
        }

        private static Transform FindUniqueTransform(Transform root, string exactName)
        {
            Transform found = null;
            var count = 0;
            FindTransforms(root, exactName, ref found, ref count);
            return count == 1 ? found : null;
        }

        private static void FindTransforms(Transform current, string exactName, ref Transform found, ref int count)
        {
            if (current == null || count > 1)
            {
                return;
            }
            if (string.Equals(current.name, exactName, StringComparison.Ordinal))
            {
                found = current;
                count++;
            }
            for (var index = 0; index < current.childCount; index++)
            {
                FindTransforms(current.GetChild(index), exactName, ref found, ref count);
            }
        }

        private static string FormatPosition(Vector3 position)
        {
            return "(" + position.x.ToString("0.00", CultureInfo.InvariantCulture) + "," +
                position.y.ToString("0.00", CultureInfo.InvariantCulture) + "," +
                position.z.ToString("0.00", CultureInfo.InvariantCulture) + ")";
        }

        private static string BuildHierarchyName(Transform transform)
        {
            if (transform == null)
            {
                return "<missing>";
            }
            var names = new List<string>();
            for (var current = transform; current != null; current = current.parent)
            {
                names.Add(current.name ?? "<unnamed>");
            }
            names.Reverse();
            return string.Join("/", names.ToArray());
        }

        private static string GetRowToken(string row)
        {
            foreach (var allowed in SuiteRows)
            {
                if (string.Equals(row, allowed, StringComparison.Ordinal))
                {
                    return row.Substring("mounted-pair-".Length);
                }
            }
            foreach (var allowed in PresentationRows)
            {
                if (string.Equals(row, allowed, StringComparison.Ordinal))
                {
                    return row;
                }
            }
            if (string.Equals(row, "mounted-distance-door-interaction", StringComparison.Ordinal))
            {
                return row;
            }
            if (row == Chunk4SlopeRow) return "slope";
            throw new InvalidOperationException("Screenshot row is outside the fixed movement allowlist.");
        }

        private static string ComputeSha256(byte[] bytes)
        {
            using (var sha = SHA256.Create())
            {
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private void ThrowIfDisposed()
        {
            if (disposed)
            {
                throw new ObjectDisposedException(nameof(RuntimeMovementScenarioEngine));
            }
        }

        private enum EngineStep
        {
            BeginRow,
            PrepareSlopeLocation,
            ExecuteRow,
            AwaitPreCleanupCaptures,
            AwaitCleanupFrame,
            AwaitFinalCaptures
        }

        private enum NavigationMode
        {
            Normal,
            StopEarly,
            PauseResume,
            Formation,
            UnmountedControl
        }

        private enum NavigationStage
        {
            None,
            Searching,
            Moving,
            Pausing,
            Stabilizing,
            Complete,
            Failed
        }

        private sealed class CleanupStateEvidence
        {
            public string Trigger { get; set; }
            public string RelationshipState { get; set; }
            public bool HasMountedResidual { get; set; }
            public bool? RiderStockAgentEnabled { get; set; }
            public bool? MountStockAgentEnabled { get; set; }
            public bool? RiderAvoidanceDisabled { get; set; }
            public bool? MountAvoidanceDisabled { get; set; }
            public bool RiderOverridePresent { get; set; }
            public bool MountOverridePresent { get; set; }
            public bool RiderSelected { get; set; }
            public bool MountSelected { get; set; }
            public string[] SelectedUnitIds { get; set; }
            public bool? Paused { get; set; }
            public bool? RiderForbidRotation { get; set; }
            public bool AttachmentLeaseActive { get; set; }
            public bool AttachmentRestoreVerified { get; set; }
            public bool AttachmentResidue { get; set; }
            public bool RiderParentMatchesAttachment { get; set; }
            public string RiderParent { get; set; }
            public string AttachmentParent { get; set; }
            public string SourceAnchor { get; set; }
            public string AttachmentRiskState { get; set; }
            public bool PoseConfigured { get; set; }
            public bool PoseHealthy { get; set; }
            public bool PoseFrameApplied { get; set; }
            public bool PoseBaselineRestoreVerified { get; set; }
            public int? PoseComponentCount { get; set; }
            public int PoseBoneCount { get; set; }
            public string PoseProfileId { get; set; }
            public string PoseBoneInventory { get; set; }
            public string PoseFailure { get; set; }

            public static CleanupStateEvidence Capture(
                CleanupTrigger trigger,
                GameMountedRelationshipService relationship,
                UnitEntityData rider,
                UnitEntityData mount,
                Game game)
            {
                var selected = SelectionManager.Instance?.SelectedUnits;
                return new CleanupStateEvidence
                {
                    Trigger = trigger.ToString(),
                    RelationshipState = relationship.State.ToString(),
                    HasMountedResidual = relationship.State != KingmakerMountedCombat.Domain.RelationshipState.Unmounted || relationship.Rider != null ||
                        relationship.Mount != null || relationship.Runtime.MovementAgent != null || relationship.Runtime.HasPresentationAttachmentResidue,
                    RiderStockAgentEnabled = rider?.View?.AgentASP?.enabled,
                    MountStockAgentEnabled = mount?.View?.AgentASP?.enabled,
                    RiderAvoidanceDisabled = rider?.View?.AgentASP?.AvoidanceDisabled,
                    MountAvoidanceDisabled = mount?.View?.AgentASP?.AvoidanceDisabled,
                    RiderOverridePresent = rider?.View?.AgentOverride != null,
                    MountOverridePresent = mount?.View?.AgentOverride != null,
                    RiderSelected = selected != null && rider != null && selected.Contains(rider),
                    MountSelected = selected != null && mount != null && selected.Contains(mount),
                    SelectedUnitIds = selected == null ? new string[0] : selected.Where(unit => unit != null).Select(unit => unit.UniqueId).ToArray(),
                    Paused = game == null ? (bool?)null : game.IsPaused,
                    RiderForbidRotation = rider?.View == null ? (bool?)null : rider.View.ForbidRotation,
                    AttachmentLeaseActive = relationship.Runtime.PresentationAttachmentLeaseActive,
                    AttachmentRestoreVerified = relationship.Runtime.PresentationAttachmentRestoreVerified,
                    AttachmentResidue = relationship.Runtime.HasPresentationAttachmentResidue,
                    RiderParentMatchesAttachment = relationship.Runtime.RiderParentMatchesAttachment,
                    RiderParent = rider?.View?.transform.parent == null ? null : BuildHierarchyName(rider.View.transform.parent),
                    AttachmentParent = relationship.Runtime.PresentationAttachmentParentName,
                    SourceAnchor = relationship.Runtime.PresentationSourceAnchorName,
                    AttachmentRiskState = relationship.Runtime.PresentationAttachmentRiskState,
                    PoseConfigured = relationship.Runtime.PoseConfigured,
                    PoseHealthy = relationship.Runtime.PoseHealthy,
                    PoseFrameApplied = relationship.Runtime.PoseFrameApplied,
                    PoseBaselineRestoreVerified = relationship.Runtime.PoseBaselineRestoreVerified,
                    PoseComponentCount = rider?.View == null ? (int?)null : rider.View.GetComponents<MountedRiderPoseAdapter>().Length,
                    PoseBoneCount = relationship.Runtime.PoseBoneCount,
                    PoseProfileId = relationship.Runtime.PoseProfileId,
                    PoseBoneInventory = relationship.Runtime.PoseBoneInventory,
                    PoseFailure = relationship.Runtime.PoseFailure
                };
            }
        }

        private sealed class NonPairSnapshot
        {
            private UnitEntityData Unit { get; set; }
            private UnitMovementAgent Agent { get; set; }
            private bool AgentEnabled { get; set; }
            private bool AvoidanceDisabled { get; set; }
            private object Override { get; set; }

            public static NonPairSnapshot Capture(UnitEntityData unit)
            {
                if (unit?.View?.AgentASP == null || unit.Commands == null)
                {
                    return null;
                }
                return new NonPairSnapshot
                {
                    Unit = unit,
                    Agent = unit.View.AgentASP,
                    AgentEnabled = unit.View.AgentASP.enabled,
                    AvoidanceDisabled = unit.View.AgentASP.AvoidanceDisabled,
                    Override = unit.View.AgentOverride
                };
            }

            public bool MatchesRestoredStoppedState()
            {
                try
                {
                    return Unit != null && Unit.View != null && Unit.Commands != null &&
                        ReferenceEquals(Unit.View.AgentASP, Agent) && Agent != null &&
                        Agent.enabled == AgentEnabled && Agent.AvoidanceDisabled == AvoidanceDisabled &&
                        ReferenceEquals(Unit.View.AgentOverride, Override) && Unit.Commands.Move == null &&
                        !Agent.WantsToMove && !Agent.IsReallyMoving;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        private sealed class PairSnapshot
        {
            public UnitEntityData Rider { get; private set; }
            public UnitEntityData Mount { get; private set; }
            public UnitEntityView RiderView { get; private set; }
            public UnitEntityView MountView { get; private set; }
            public UnitMovementAgent RiderStockAgent { get; private set; }
            public UnitMovementAgent MountStockAgent { get; private set; }
            public bool RiderAgentWasEnabled { get; private set; }
            public bool MountAgentWasEnabled { get; private set; }
            public bool RiderAvoidanceWasDisabled { get; private set; }
            public bool MountAvoidanceWasDisabled { get; private set; }
            public object RiderOverride { get; private set; }
            public object MountOverride { get; private set; }
            public int RiderOverrideComponentCount { get; private set; }
            public int RiderPoseComponentCount { get; private set; }
            public Transform RiderParent { get; private set; }
            public int RiderSiblingIndex { get; private set; }
            public Vector3 RiderLocalScale { get; private set; }
            public bool RiderForbidRotationWasEnabled { get; private set; }

            public static PairSnapshot Capture(UnitEntityData rider, UnitEntityData mount)
            {
                if (rider == null || mount == null || rider.View == null || mount.View == null ||
                    rider.View.AgentASP == null || mount.View.AgentASP == null)
                {
                    return null;
                }
                return new PairSnapshot
                {
                    Rider = rider,
                    Mount = mount,
                    RiderView = rider.View,
                    MountView = mount.View,
                    RiderStockAgent = rider.View.AgentASP,
                    MountStockAgent = mount.View.AgentASP,
                    RiderAgentWasEnabled = rider.View.AgentASP.enabled,
                    MountAgentWasEnabled = mount.View.AgentASP.enabled,
                    RiderAvoidanceWasDisabled = rider.View.AgentASP.AvoidanceDisabled,
                    MountAvoidanceWasDisabled = mount.View.AgentASP.AvoidanceDisabled,
                    RiderOverride = rider.View.AgentOverride,
                    MountOverride = mount.View.AgentOverride,
                    RiderOverrideComponentCount = rider.View.GetComponents<RiderMovementAgent>().Length,
                    RiderPoseComponentCount = rider.View.GetComponents<MountedRiderPoseAdapter>().Length,
                    RiderParent = rider.View.transform.parent,
                    RiderSiblingIndex = rider.View.transform.GetSiblingIndex(),
                    RiderLocalScale = rider.View.transform.localScale,
                    RiderForbidRotationWasEnabled = rider.View.ForbidRotation
                };
            }

            public bool RiderStateRestored()
            {
                try
                {
                    return Rider != null && RiderView != null && RiderStockAgent != null &&
                        Rider.View == RiderView && RiderView.AgentASP == RiderStockAgent &&
                        RiderStockAgent.enabled == RiderAgentWasEnabled &&
                        RiderStockAgent.AvoidanceDisabled == RiderAvoidanceWasDisabled &&
                        ReferenceEquals(RiderView.AgentOverride, RiderOverride) &&
                        RiderView.ForbidRotation == RiderForbidRotationWasEnabled;
                }
                catch (Exception)
                {
                    return false;
                }
            }

            public bool MountStateRestored()
            {
                try
                {
                    return Mount != null && MountView != null && MountStockAgent != null &&
                        Mount.View == MountView && MountView.AgentASP == MountStockAgent &&
                        MountStockAgent.enabled == MountAgentWasEnabled &&
                        MountStockAgent.AvoidanceDisabled == MountAvoidanceWasDisabled &&
                        ReferenceEquals(MountView.AgentOverride, MountOverride);
                }
                catch (Exception)
                {
                    return false;
                }
            }

            public bool RiderOverrideComponentCountRestored()
            {
                try
                {
                    return RiderView != null && RiderView.GetComponents<RiderMovementAgent>().Length == RiderOverrideComponentCount;
                }
                catch (Exception)
                {
                    return false;
                }
            }

            public bool RiderPoseComponentCountRestored()
            {
                try
                {
                    return RiderView != null && RiderView.GetComponents<MountedRiderPoseAdapter>().Length == RiderPoseComponentCount;
                }
                catch (Exception)
                {
                    return false;
                }
            }

            public bool RiderAttachmentStateRestored()
            {
                try
                {
                    return RiderView != null && RiderView.transform.parent == RiderParent &&
                        RiderView.transform.GetSiblingIndex() == RiderSiblingIndex &&
                        RiderView.transform.localScale == RiderLocalScale;
                }
                catch (Exception)
                {
                    return false;
                }
            }
        }

        private sealed class SelectionSnapshot
        {
            private readonly List<UnitEntityData> units;

            private SelectionSnapshot(List<UnitEntityData> units)
            {
                this.units = units;
            }

            public static SelectionSnapshot Capture()
            {
                var manager = SelectionManager.Instance;
                return new SelectionSnapshot(manager == null ? new List<UnitEntityData>() : new List<UnitEntityData>(manager.SelectedUnits));
            }

            public void Restore()
            {
                var manager = SelectionManager.Instance;
                if (manager == null)
                {
                    return;
                }
                manager.MultiSelect(units.Where(unit => unit != null && unit.IsInGame && unit.IsDirectlyControllable && unit.View != null).Select(unit => unit.View).ToArray(), false);
            }

            public bool MatchesCurrent()
            {
                var manager = SelectionManager.Instance;
                if (manager == null)
                {
                    return false;
                }
                var expected = units.Where(unit => unit != null && unit.IsInGame && unit.IsDirectlyControllable && unit.View != null).ToArray();
                return manager.SelectedUnits.Count == expected.Length && expected.All(manager.SelectedUnits.Contains);
            }
        }

        private sealed class DoorCandidate
        {
            public DoorCandidate(StandardDoor door, Vector3 near, Vector3 far)
            {
                Door = door;
                Near = near;
                Far = far;
            }

            public StandardDoor Door { get; }
            public Vector3 Near { get; }
            public Vector3 Far { get; }
        }

        private sealed class EquipmentSetEvidence
        {
            public int Index { get; set; }
            public bool IsOriginal { get; set; }
            public bool IsEmpty { get; set; }
            public string PrimaryType { get; set; }
            public string PrimaryBlueprintGuid { get; set; }
            public string SecondaryType { get; set; }
            public string SecondaryBlueprintGuid { get; set; }
            public bool OneHandedWeapon { get; set; }
            public bool TwoHandedWeapon { get; set; }
            public bool Shield { get; set; }
            public bool PoseHealthy { get; set; }
            public long PoseFrameCount { get; set; }
        }

        private sealed class UiOwnershipEvidence
        {
            public string Phase { get; set; }
            public string ExpectedUnitId { get; set; }
            public bool IsExactlySelected { get; set; }
            public string ActionBarSelectedUnitId { get; set; }
            public bool ActionBarActive { get; set; }
            public bool ActionBarOwned { get; set; }
            public int PortraitControllerCount { get; set; }
            public bool PortraitSelected { get; set; }
            public int SelectionCircleCount { get; set; }
            public bool SelectionCircleSelected { get; set; }
            public string Error { get; set; }
        }

        private sealed class CameraFollowerSnapshot
        {
            private readonly object follower;
            private readonly FieldInfo isOnField;
            private readonly FieldInfo unitField;
            private readonly bool isOn;
            private readonly UnitEntityData unit;

            private CameraFollowerSnapshot(
                object follower,
                FieldInfo isOnField,
                FieldInfo unitField,
                bool isOn,
                UnitEntityData unit)
            {
                this.follower = follower;
                this.isOnField = isOnField;
                this.unitField = unitField;
                this.isOn = isOn;
                this.unit = unit;
            }

            public static CameraFollowerSnapshot TryCapture(Game game, out string error)
            {
                error = null;
                try
                {
                    var exactFollower = game?.CameraController?.Follower;
                    if (exactFollower == null)
                    {
                        error = "Game.CameraController.Follower is unavailable.";
                        return null;
                    }
                    var type = exactFollower.GetType();
                    var exactIsOn = type.GetField("m_IsOn", BindingFlags.Instance | BindingFlags.NonPublic);
                    var exactUnit = type.GetField("m_Unit", BindingFlags.Instance | BindingFlags.NonPublic);
                    if (exactIsOn == null || exactIsOn.FieldType != typeof(bool) ||
                        exactUnit == null || exactUnit.FieldType != typeof(UnitEntityData))
                    {
                        error = "Exact native camera-follower fields did not match their pinned contract.";
                        return null;
                    }
                    return new CameraFollowerSnapshot(
                        exactFollower,
                        exactIsOn,
                        exactUnit,
                        (bool)exactIsOn.GetValue(exactFollower),
                        exactUnit.GetValue(exactFollower) as UnitEntityData);
                }
                catch (Exception exception)
                {
                    error = exception.GetType().Name + ": " + exception.Message;
                    return null;
                }
            }

            public void Restore()
            {
                unitField.SetValue(follower, unit);
                isOnField.SetValue(follower, isOn);
                if ((bool)isOnField.GetValue(follower) != isOn || unitField.GetValue(follower) != unit)
                {
                    throw new InvalidOperationException("Native camera-follower fields did not restore to their captured values.");
                }
            }
        }

        private sealed class AssertionRecorder
        {
            private readonly List<string> errors = new List<string>();

            public int PassCount { get; private set; }
            public int FailureCount { get; private set; }
            public IReadOnlyList<string> Errors => errors;

            public void Check(bool condition, string success, string failure)
            {
                if (condition)
                {
                    PassCount++;
                }
                else
                {
                    Fail(failure);
                }
            }

            public void Fail(string message)
            {
                FailureCount++;
                errors.Add(message);
            }
        }

        private sealed class ScreenshotEvidence
        {
            public string Milestone { get; set; }
            public string RelativePath { get; set; }
            public long Length { get; set; }
            public string Sha256 { get; set; }
        }

        private sealed class PositionEvidence
        {
            public float X { get; set; }
            public float Y { get; set; }
            public float Z { get; set; }

            public static PositionEvidence From(Vector3 value)
            {
                return new PositionEvidence { X = value.x, Y = value.y, Z = value.z };
            }
        }
    }
}
