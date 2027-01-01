using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using KingmakerMountedCombat.Logging;
using KingmakerMountedCombat.Integration;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json;
using Newtonsoft.Json.Serialization;
using UnityEngine;
using UnityModManagerNet;

namespace KingmakerMountedCombat.Diagnostics
{
    internal sealed partial class RuntimeAutomationHost : IDisposable
    {
        private const string RequestArgument = "-kmcRuntimeRequest";
        private const string TokenArgument = "-kmcRuntimeToken";
        private const string RequestHashArgument = "-kmcRuntimeRequestSha256";
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            Formatting = Formatting.Indented,
            MissingMemberHandling = MissingMemberHandling.Error,
            MetadataPropertyHandling = MetadataPropertyHandling.Ignore,
            PreserveReferencesHandling = PreserveReferencesHandling.None,
            ReferenceLoopHandling = ReferenceLoopHandling.Error,
            TypeNameHandling = TypeNameHandling.None
        };

        private readonly IModLogger logger;
        private readonly RuntimeRequest request;
        private readonly string loadedModId;
        private readonly Func<string> relationshipStateProvider;
        private readonly Func<bool> movementExperimentProvider;
        private readonly RuntimeSaveAuthorization saveAuthorization;
        private readonly Func<MovementTelemetryWriter> optionalTelemetry;
        private readonly GameMountedRelationshipService relationship;
        private readonly MountedLifecycleSubscriber lifecycle;
        private readonly MountedPlayerActionController playerAction;
        private readonly MountedCombatController combat;
        private readonly HorseCompanionBlueprintService horseCompanion;
        private readonly NativeMountedControlService nativeControls;
        private readonly MountedAnimationAdapter animation;
        private readonly MountedDollRoomIkAdapter dollRoomIk;
        private readonly DiagnosticSettings diagnosticSettings;
        // No-save smoke scoping: applied once, with the shipped defaults it replaced
        // recorded so the evidence still carries them.
        private readonly Func<bool> pairedActivationPresentProvider;
        private readonly Func<bool> pairedPartnerContextPresentProvider;
        private ModLoadSmokeObservation smokeObservation;
        private readonly Func<bool, bool> registeredToggle;
        private readonly Func<bool> detachIntegration;
        private readonly MountedRemovalPreparation removal;
        private bool integrationDetached;
        private readonly string resultPath;
        private readonly DateTimeOffset startedAt;
        private readonly Stopwatch runtimeClock;
        private readonly RuntimeStartupTrace startupTrace;
        private readonly NativeEngineLogTail engineLogTail;
        private int frameCount;
        private double elapsedSeconds;
        private bool completed;
        private bool disposed;
        private Exception deferredNativeRefreshError;
        private bool nativeRefreshErrorRaised;
        private int saveRequestCount;
        private int loadRequestCount;
        private IDisposable saveAuthorizationLease;
        private WorkingFixtureLoader fixtureLoader;
        private PersistenceIsolationBootstrap persistenceBootstrap;
        private readonly MountedPersistenceService persistence;
        private RuntimePersistenceScenario persistenceEngine;
        private NativeModeTransitionProbe persistenceMode;
        private bool fixtureLoaderStarted;
        private bool fixtureIdentityVerified;
        private bool fixtureScenarioCompleted;
        private IReadOnlyList<RuntimeSubscenarioResult> subscenarioResults;
        private RuntimeLifecycleScenarioEngine lifecycleEngine;
        private RuntimeManualReviewSession manualReviewSession;
        private RuntimeMovementScenarioEngine movementEngine;
        private RuntimeBoundaryScenarioEngine boundaryEngine;
        private RuntimeCombatControlScenarioEngine combatControlEngine;
        private RuntimeCombatScenarioEngine combatEngine;
        private HorseCompanionUnmountedScenarioEngine horseCompanionEngine;
        private Chunk6aMammothScenarioEngine mammothEngine;
        private Chunk7OrdinaryAcquisitionScenario ordinaryEngine;
        private Chunk7OrdinaryFieldScenario ordinaryFieldEngine;
        private Chunk7SmallCalibrationScenario smallCalibrationEngine;
        private Chunk7SmallFixtureScenario smallFixtureEngine;
        private Chunk7StockMammothFixtureScenario stockMammothFixtureEngine;
        private Chunk7NativeBootstrapScenario nativeBootstrapEngine;
        private Chunk7AssistedFixtureScenario assistedFixtureEngine;
        private Chunk7BootstrapDialogueObservation bootstrapDialogue;
        private Chunk7BootstrapInventoryScenario bootstrapInventoryEngine;
        private Chunk7AssistedColdInventoryScenario assistedColdInventoryEngine;
        private Chunk7ManualSeedScenario manualSeedEngine;
        private Chunk7ManualDerivedScenario manualDerivedEngine;
        private Chunk7AcquiredManualScenario acquiredManualEngine;
        private Chunk7ProgressionScenario progressionEngine;
        private Chunk7WorldScenarioEngine worldEngine;
        private Chunk7PersistenceScenario worldPersistenceEngine;
        private Chunk7CombatScenario worldCombatEngine;
        private readonly List<string> scenarioEngineErrors = new List<string>();
        private readonly BoundaryFailureDrain saveBackedFailureDrain = new BoundaryFailureDrain();
        private IReadOnlyList<string> saveBackedFailureErrors;
        private bool completionStarted;
        private readonly Chunk7HostCompletionGate chunk7Completion = new Chunk7HostCompletionGate();
        private string chunk7CompletionStatus;
        private IReadOnlyList<string> chunk7CompletionErrors;

        private static RuntimeAutomationHost active;

        public string EvidenceRoot => request.EvidenceRoot;

        public string Scenario => request.Scenario;

        internal bool RequiresLegacyDiagnosticOverlay =>
            // The mod-load smoke is observational and asserts that no overlay object
            // exists, so it must never be the reason one is created.
            request.Scenario != ModLoadSmokePolicy.ScenarioId &&
            !IsCavalierPublicationScenario(request.Scenario) &&
            !IsCavalierIsolatedCreateScenario(request.Scenario) &&
            !IsCavalierIsolatedColdScenario(request.Scenario) &&
            !Chunk7SmallFixtureScenario.SupportsScenario(request.Scenario) &&
            !Chunk7StockMammothFixtureScenario.SupportsScenario(request.Scenario) &&
            !Chunk7AcquiredManualScenario.SupportsScenario(request.Scenario) &&
            !Chunk7ManualDerivedScenario.SupportsScenario(request.Scenario) &&
            !Chunk7ManualSeedScenario.SupportsScenario(request.Scenario) &&
            !Chunk7AssistedColdInventoryScenario.SupportsScenario(request.Scenario) &&
            !Chunk7BootstrapInventoryScenario.SupportsScenario(request.Scenario) &&
            !Chunk7SmallCalibrationScenario.SupportsScenario(request.Scenario) &&
            !Chunk7ProgressionScenario.SupportsScenario(request.Scenario) &&
            !Chunk7OrdinaryFieldScenario.SupportsScenario(request.Scenario) &&
            !Chunk7OrdinaryAcquisitionScenario.SupportsScenario(request.Scenario) &&
            !Chunk7WorldScenarioEngine.SupportsRequest(request) &&
            !Chunk7PersistenceScenario.SupportsRequest(request) &&
            !Chunk7CombatScenario.SupportsRequest(request) &&
            !Chunk6aMammothScenarioEngine.SupportsScenario(request.Scenario) &&
            request.Scenario != PersistenceIsolationBootstrap.Scenario &&
            request.Scenario != Phase3dHorseScenarioTranche.RealTimeScenario &&
            request.Scenario != Phase3dHorseScenarioTranche.Phase3gRealTimeScenario &&
            request.Scenario != Phase3dHorseScenarioTranche.Phase3gTurnBasedScenario &&
            request.Scenario != Phase3dHorseScenarioTranche.PresentationScenario &&
            request.Scenario != "mounted-mammoth-primary-hit-rt" &&
            request.Scenario != "mounted-mammoth-primary-hit-tb" &&
            request.Scenario != "mounted-pair-party-formation" &&
            request.Scenario != "combat-lifecycle-suite" &&
            request.Scenario != "chunk4-area-cleanup" &&
            request.Scenario != "chunk4-traversal-core" &&
            request.Scenario != "chunk4-traversal-slope" && !PersistenceIsolationBootstrap.Supports(request.Scenario);

        public string RunId => request.RunId;

        public bool IsCompleted => completed;

        internal bool IsManualReview => RuntimeRequest.IsManualReviewScenario(request.Scenario);

        internal RuntimeRequest Request => request;

        internal string CurrentMovementRow => movementEngine == null ? null : movementEngine.CurrentRow;

        internal bool IsSaveBackedFailurePending => request.SchemaVersion == RuntimeRequest.SaveBackedSchemaVersion &&
            !completed && (!saveBackedFailureDrain.MayAdvanceScenario ||
                (boundaryEngine != null && boundaryEngine.IsFailurePending));

        public void Abort(Exception exception)
        {
            if (disposed || completed)
            {
                return;
            }

            // The failure may come before this frame's host: every wait that starts here starts now, not at the host's last frame.
            if (DrainsSaves) elapsedSeconds = Now;
            TryCompleteFailure(exception ?? new InvalidOperationException("Runtime automation was aborted after an unspecified update failure."));
        }

        private RuntimeAutomationHost(
            IModLogger logger,
            RuntimeRequest request,
            string loadedModId,
            Func<string> relationshipStateProvider,
            Func<bool> movementExperimentProvider,
            RuntimeSaveAuthorization saveAuthorization,
            GameMountedRelationshipService relationship,
            MountedLifecycleSubscriber lifecycle,
            MountedPlayerActionController playerAction,
            MountedCombatController combat,
            HorseCompanionBlueprintService horseCompanion,
            NativeMountedControlService nativeControls,
            MountedPersistenceService persistence,
            MountedRemovalPreparation removal,
            MountedAnimationAdapter animation,
            MountedDollRoomIkAdapter dollRoomIk,
            DiagnosticSettings diagnosticSettings,
            Func<bool, bool> registeredToggle,
            Func<bool> detachIntegration,
            Func<bool> pairedActivationPresentProvider,
            Func<bool> pairedPartnerContextPresentProvider,
            Func<MovementTelemetryWriter> optionalTelemetry = null)
        {
            this.logger = logger;
            this.request = request;
            this.optionalTelemetry = optionalTelemetry;
            this.pairedActivationPresentProvider = pairedActivationPresentProvider ??
                throw new ArgumentNullException(nameof(pairedActivationPresentProvider));
            this.pairedPartnerContextPresentProvider = pairedPartnerContextPresentProvider ??
                throw new ArgumentNullException(nameof(pairedPartnerContextPresentProvider));
            this.removal = removal ?? throw new ArgumentNullException(nameof(removal));
            this.detachIntegration = detachIntegration ?? throw new ArgumentNullException(nameof(detachIntegration));
            this.loadedModId = loadedModId;
            this.relationshipStateProvider = relationshipStateProvider;
            this.movementExperimentProvider = movementExperimentProvider;
            this.saveAuthorization = saveAuthorization ?? throw new ArgumentNullException(nameof(saveAuthorization));
            this.relationship = relationship ?? throw new ArgumentNullException(nameof(relationship));
            this.lifecycle = lifecycle ?? throw new ArgumentNullException(nameof(lifecycle));
            this.playerAction = playerAction ?? throw new ArgumentNullException(nameof(playerAction));
            this.combat = combat ?? throw new ArgumentNullException(nameof(combat));
            this.horseCompanion = horseCompanion ?? throw new ArgumentNullException(nameof(horseCompanion));
            this.nativeControls = nativeControls ?? throw new ArgumentNullException(nameof(nativeControls));
            this.persistence = persistence ?? throw new ArgumentNullException(nameof(persistence));
            this.animation = animation ?? throw new ArgumentNullException(nameof(animation));
            this.dollRoomIk = dollRoomIk ?? throw new ArgumentNullException(nameof(dollRoomIk));
            this.diagnosticSettings = diagnosticSettings ?? throw new ArgumentNullException(nameof(diagnosticSettings));
            this.registeredToggle = registeredToggle ?? throw new ArgumentNullException(nameof(registeredToggle));
            resultPath = Path.Combine(request.EvidenceRoot, "runtime-game-result.json");
            startedAt = DateTimeOffset.UtcNow;
            runtimeClock = Stopwatch.StartNew();
            startupTrace = new RuntimeStartupTrace(Stopwatch.Frequency,
                () => runtimeClock.ElapsedTicks, () => Time.frameCount,
                () => Application.isFocused, () => Application.runInBackground);
            engineLogTail = new NativeEngineLogTail(logger);
            try
            {
                if (request.SchemaVersion == RuntimeRequest.SaveBackedSchemaVersion)
                {
                    ActivateSaveBackedBoundary();
                }
                engineLogTail.Register();
                active = this;
            }
            catch
            {
                engineLogTail.Dispose();
                saveAuthorizationLease?.Dispose();
                saveAuthorizationLease = null;
                throw;
            }
        }

        public static RuntimeAutomationHost CreateFromCommandLine(
            IModLogger logger,
            string loadedModId,
            Func<string> relationshipStateProvider,
            Func<bool> movementExperimentProvider,
            RuntimeSaveAuthorization saveAuthorization,
            GameMountedRelationshipService relationship,
            MountedLifecycleSubscriber lifecycle,
            MountedPlayerActionController playerAction,
            MountedCombatController combat,
            HorseCompanionBlueprintService horseCompanion,
            NativeMountedControlService nativeControls,
            MountedPersistenceService persistence,
            MountedRemovalPreparation removal,
            MountedAnimationAdapter animation,
            MountedDollRoomIkAdapter dollRoomIk,
            DiagnosticSettings diagnosticSettings,
            Func<bool, bool> registeredToggle,
            Func<bool> detachIntegration,
            Func<bool> pairedActivationPresentProvider,
            Func<bool> pairedPartnerContextPresentProvider,
            Func<MovementTelemetryWriter> optionalTelemetry = null)
        {
            if (logger == null)
            {
                throw new ArgumentNullException(nameof(logger));
            }
            if (string.IsNullOrWhiteSpace(loadedModId) || relationshipStateProvider == null || movementExperimentProvider == null)
            {
                throw new ArgumentException("Observed runtime providers and mod identity are required.");
            }

            var arguments = Environment.GetCommandLineArgs();
            var requestPath = FindSingleArgument(arguments, RequestArgument);
            if (requestPath == null)
            {
                return null;
            }

            var fullRequestPath = Path.GetFullPath(requestPath);
            if (!string.Equals(Path.GetFileName(fullRequestPath), "runtime-request.json", StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Runtime request must use the exact runtime-request.json filename.");
            }

            var requestBytes = File.ReadAllBytes(fullRequestPath);
            var commandLineRequestHash = FindSingleArgument(arguments, RequestHashArgument);
            if (commandLineRequestHash == null || !string.Equals(commandLineRequestHash, ComputeSha256(requestBytes), StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Runtime request bytes do not match the command-line SHA-256 binding.");
            }
            var json = new UTF8Encoding(false, true).GetString(requestBytes);
            AssertWorkingObservationToken(json);
            var request = JsonConvert.DeserializeObject<RuntimeRequest>(json, JsonSettings);
            if (request == null)
            {
                throw new InvalidOperationException("Runtime request deserialized to null.");
            }

            var errors = request.Validate();
            if (errors.Count != 0)
            {
                throw new InvalidOperationException("Runtime request is invalid: " + string.Join("; ", errors));
            }

            var commandLineToken = FindSingleArgument(arguments, TokenArgument);
            if (commandLineToken == null || !string.Equals(commandLineToken, request.TransactionToken, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("Runtime transaction token is missing or does not match the request.");
            }

            var evidenceRoot = Path.GetFullPath(request.EvidenceRoot).TrimEnd(Path.DirectorySeparatorChar);
            var requestRoot = Path.GetDirectoryName(fullRequestPath).TrimEnd(Path.DirectorySeparatorChar);
            if (!string.Equals(evidenceRoot, requestRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Runtime request evidenceRoot does not match its own directory.");
            }

            var assembly = typeof(Main).Assembly;
            var observedHash = ComputeSha256(assembly.Location);
            var observedMvid = assembly.ManifestModule.ModuleVersionId.ToString();
            if (!string.Equals(request.DllSha256, observedHash, StringComparison.Ordinal) ||
                !string.Equals(request.DllMvid, observedMvid, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Loaded KMC assembly does not match the requested SHA-256 and MVID.");
            }

            logger.Info("Runtime automation request accepted: " + request.RunId + " / " + request.Scenario);
            return new RuntimeAutomationHost(logger, request, loadedModId, relationshipStateProvider, movementExperimentProvider,
                saveAuthorization, relationship, lifecycle, playerAction, combat, horseCompanion, nativeControls, persistence,
                removal, animation, dollRoomIk, diagnosticSettings, registeredToggle, detachIntegration,
                pairedActivationPresentProvider, pairedPartnerContextPresentProvider, optionalTelemetry);
        }

        internal static void ObserveSaveRequest()
        {
            if (active != null) { active.saveRequestCount++; }
        }

        internal static void ObserveLoadRequest()
        {
            if (active != null) { active.loadRequestCount++; }
        }

        // Expensive interruption forensics are opt-in to the exact live automation
        // host. Retained cleanup may still report until that host completes.
        internal static bool ShouldCaptureMountedPreStartInterruption(GameMountedRelationshipService owner)
        {
            var host = active;
            if (host == null || host.disposed || host.completed || owner == null) return false;
            if (ReferenceEquals(host.relationship, owner)) return true;
            var world = host.relationship?.World;
            return world != null && ReferenceEquals(world, owner.World) && world.Find(owner) != null;
        }

        internal static bool ShouldCapturePersistenceWorldDiscard(MountedPairTurnParticipant participant)
        {
            var host = active;
            if (host == null || host.disposed || host.completed || participant == null || participant.IsDisposed ||
                !ReferenceEquals(participant, host.combat.TurnParticipant) ||
                !ReferenceEquals(participant.Relationship, host.relationship)) return false;
            // Initial cold-load discards precede construction of the legacy scenario. Its
            // selected request and exact future participant are already owned by this host.
            if (host.persistenceEngine == null)
                return !host.completionStarted && RuntimePersistenceScenario.ConsumesPersistenceWorldDiscard(host.request);
            return host.persistenceEngine.CanObservePersistenceWorldDiscard(participant);
        }

        internal static RuntimeCombatScenarioEngine GetCombatCooldownConsumer(
            Kingmaker.EntitySystem.Entities.UnitEntityData unit)
        {
            var host = active;
            if (host == null || host.disposed || host.completed) return null;
            var consumer = host.combatEngine;
            return consumer != null && consumer.CanObserveCombatCooldownTick(unit) ? consumer : null;
        }

        internal static bool IsCurrentCombatCooldownConsumer(
            RuntimeCombatScenarioEngine consumer,
            Kingmaker.EntitySystem.Entities.UnitEntityData unit)
        {
            return consumer != null && ReferenceEquals(consumer, GetCombatCooldownConsumer(unit));
        }

        internal static void ObserveCombatCooldownTick(
            RuntimeCombatScenarioEngine consumer,
            Kingmaker.EntitySystem.Entities.UnitEntityData unit,
            float prefixInitiative,
            float postfixInitiative,
            float gameDeltaTime,
            bool prepared,
            bool inCombat,
            bool awake)
        {
            if (!IsCurrentCombatCooldownConsumer(consumer, unit)) return;
            consumer.ObserveCombatCooldownTick(
                unit,
                prefixInitiative,
                postfixInitiative,
                gameDeltaTime,
                prepared,
                inCombat,
                awake);
        }

        internal static void ReapplyDeclaredPersistenceMode()
        {
            var host = active;
            if (host?.worldPersistenceEngine != null && !host.completed)
            {
                // This runs inside the native settings-refresh postfix. An exception must not
                // escape into the native coroutine: after a canceled load it repeated on every
                // main-menu refresh and no result was ever committed (observed natively in
                // 20261018-c7b-world25-ownerseed-b3s2-load). The host fails the run instead.
                try
                {
                    if (host.worldPersistenceEngine.ReapplyModeAfterNativeRefresh())
                        host.logger.Info("Declared Chunk 7 persistence mode reapplied after native settings refresh.");
                }
                catch (Exception exception)
                {
                    // Latched: the failure is committed once; later refreshes during the drain are ignored.
                    if (!host.nativeRefreshErrorRaised && host.deferredNativeRefreshError == null) host.deferredNativeRefreshError = exception;
                }
                return;
            }
            if (host != null && !host.completed && host.ClosingReload)
            {
                // The same boundary for the load of a closing save (RuntimeAutomationHost.ClosingSave.cs), and the same containment.
                try { if (host.ClosingRefreshed()) host.logger.Info("The lent combat mode of the saved fight was put back after a native settings refresh; no setting was written."); }
                catch (Exception exception) { if (!host.nativeRefreshErrorRaised && host.deferredNativeRefreshError == null) host.deferredNativeRefreshError = exception; }
                return;
            }
            if (host?.persistenceMode == null || host.completed ||
                host.request.Scenario != "persistence-p02-save" && host.request.Scenario != "persistence-p02-load" &&
                host.request.Scenario != "persistence-p03-save" && host.request.Scenario != "persistence-p03-load" &&
                host.request.Scenario != "persistence-p04-save" && host.request.Scenario != "persistence-p04-load" &&
                !(host.request.Scenario == "persistence-p06-load" && RuntimePersistenceScenario.IsCombatValidation(host.request.PersistenceCase))) return;
            if (host.persistenceMode.ReapplyTemporaryCacheAfterNativeRefresh())
                host.logger.Info("Declared persistence combat mode cache reapplied after native settings refresh; no persisted setting or gameplay state written.");
        }

        internal static void ObserveNativeTurnBasedCommandEligibility(
            Kingmaker.UnitLogic.Commands.Base.UnitCommand command,
            bool stockEligible)
        {
            active?.horseCompanionEngine?.ObserveNativeTurnBasedCommandEligibility(command, stockEligible);
            active?.mammothEngine?.ObserveNativeTurnBasedCommandEligibility(command, stockEligible);
        }

        internal static bool TryReportBootstrapFailure(IModLogger logger, string loadedModId, Exception exception)
        {
            try
            {
                var arguments = Environment.GetCommandLineArgs();
                var requestPath = FindSingleArgument(arguments, RequestArgument);
                var token = FindSingleArgument(arguments, TokenArgument);
                var requestHash = FindSingleArgument(arguments, RequestHashArgument);
                if (requestPath == null || token == null || requestHash == null)
                {
                    return false;
                }

                var fullRequestPath = Path.GetFullPath(requestPath);
                var requestBytes = File.ReadAllBytes(fullRequestPath);
                if (!string.Equals(requestHash, ComputeSha256(requestBytes), StringComparison.Ordinal))
                {
                    return false;
                }
                var requestJson = new UTF8Encoding(false, true).GetString(requestBytes);
                AssertWorkingObservationToken(requestJson);
                var request = JsonConvert.DeserializeObject<RuntimeRequest>(requestJson, JsonSettings);
                if (request == null || request.Validate().Count != 0 || !string.Equals(token, request.TransactionToken, StringComparison.Ordinal) ||
                    !string.Equals(Path.GetFullPath(request.EvidenceRoot).TrimEnd(Path.DirectorySeparatorChar), Path.GetDirectoryName(fullRequestPath).TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                var modAssembly = typeof(Main).Assembly;
                if (!string.Equals(request.DllSha256, ComputeSha256(modAssembly.Location), StringComparison.Ordinal) ||
                    !string.Equals(request.DllMvid, modAssembly.ManifestModule.ModuleVersionId.ToString(), StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                var gameAssembly = typeof(Kingmaker.Game).Assembly;
                var ummAssembly = typeof(UnityModManager).Assembly;
                var harmonyPath = Path.Combine(Path.GetDirectoryName(ummAssembly.Location), "0Harmony12.dll");
                var now = DateTimeOffset.UtcNow;
                if (request.SchemaVersion == RuntimeRequest.SaveBackedSchemaVersion)
                {
                    if (RuntimeRequest.IsManualReviewScenario(request.Scenario))
                    {
                        WriteJsonAtomic(Path.Combine(request.EvidenceRoot, RuntimeManualReviewSession.FailureFileName), new ManualVisualReviewFailureRecord
                        {
                            schemaVersion = 1,
                            evidenceKind = "manual-visual-review-failure",
                            runId = request.RunId,
                            scenario = request.Scenario,
                            status = "FAIL",
                            transactionToken = request.TransactionToken,
                            failedAtUtc = now.ToString("o"),
                            processId = Process.GetCurrentProcess().Id,
                            reason = exception.GetType().FullName + ": " + exception.Message
                        });
                        logger.Warning("Manual review bootstrap failure evidence committed; requesting clean process exit.");
                        return true;
                    }

                    var failureName = RuntimeRequest.IsMissionScenario(request.Scenario)
                        ? request.Scenario
                        : "observe-mount-diagnostic-availability";
                    var failureText = exception.GetType().FullName + ": " + exception.Message;
                    var resultV2 = CreateBootstrapFailureV2(request, loadedModId, modAssembly, gameAssembly, ummAssembly, harmonyPath, now, failureName, failureText);
                    WriteJsonAtomic(Path.Combine(request.EvidenceRoot, "runtime-game-result.json"), resultV2);
                    logger.Warning("Runtime bootstrap failure evidence committed; requesting clean process exit.");
                    return true;
                }

                var result = new RuntimeGameResult
                {
                    SchemaVersion = 1,
                    RunId = request.RunId,
                    Scenario = request.Scenario,
                    Status = "FAIL",
                    Branch = request.Branch,
                    Commit = request.Commit,
                    ProductVersion = request.ProductVersion,
                    DllSha256 = ComputeSha256(modAssembly.Location),
                    DllMvid = modAssembly.ManifestModule.ModuleVersionId.ToString(),
                    TransactionToken = request.TransactionToken,
                    StartedAtUtc = now.ToString("o"),
                    CompletedAtUtc = now.ToString("o"),
                    LoadedModId = loadedModId,
                    GameVersion = Kingmaker.GameVersion.GetVersion(),
                    GameAssemblySha256 = ComputeSha256(gameAssembly.Location),
                    GameAssemblyMvid = gameAssembly.ManifestModule.ModuleVersionId.ToString(),
                    UmmVersion = ummAssembly.GetName().Version.ToString(),
                    UmmSha256 = ComputeSha256(ummAssembly.Location),
                    Harmony12Version = File.Exists(harmonyPath) ? AssemblyName.GetAssemblyName(harmonyPath).Version.ToString() : "Unavailable",
                    Harmony12Sha256 = File.Exists(harmonyPath) ? ComputeSha256(harmonyPath) : new string('0', 64),
                    RelationshipState = "Unmounted",
                    MovementExperimentEnabled = false,
                    // A bootstrap failure means the composition root never finished, so
                    // there are no settings and no services to read. Every observational
                    // field is therefore NOT OBSERVED rather than false: publishing false
                    // here would claim defaults this run never looked at, and the
                    // validator accepts nulls only on a FAIL result like this one.
                    ExpectedModId = "KingmakerMountedCombat",
                    ExpectedProductVersion = request.ProductVersion,
                    GamePresent = Kingmaker.Game.Instance != null,
                    ShippedMovementExperimentEnabled = null,
                    ShippedPairedActivationEnabled = null,
                    ShippedUnifiedMountedTurnEnabled = null,
                    ShippedPairedCommandSchedulerEnabled = null,
                    ShippedDiagnosticOverlayEnabled = null,
                    SettingsMutatedByScenario = false,
                    RelationshipTransitionInFlight = null,
                    RegisteredRelationshipShellCount = null,
                    RelationshipProcessBindingCount = null,
                    PoisonedExecutionContextCount = null,
                    NativeCastRequestCount = null,
                    DispatchAcceptedCount = null,
                    DispatchRejectedCount = null,
                    PairedActivationPresent = null,
                    PairedPartnerContextPresent = null,
                    ManagedControlFactCount = null,
                    DuplicateControlFactCount = null,
                    ManagedHotbarSlotCount = null,
                    OverlayObjectPresent = null,
                    ControlServiceSerializationSuspended = null,
                    ProcessId = Process.GetCurrentProcess().Id,
                    CurrentGameMode = Kingmaker.Game.Instance == null ? "Unavailable" : Kingmaker.Game.Instance.CurrentMode.ToString(),
                    LoadedAreaPresent = Kingmaker.Game.Instance != null && Kingmaker.Game.Instance.CurrentlyLoadedArea != null,
                    SaveRequestCount = 0,
                    LoadRequestCount = 0,
                    FrameCount = 0,
                    ElapsedSeconds = 0,
                    Errors = new[] { exception.GetType().FullName + ": " + exception.Message }
                };
                WriteJsonAtomic(Path.Combine(request.EvidenceRoot, "runtime-game-result.json"), result);
                logger.Warning("Runtime bootstrap failure evidence committed; requesting clean process exit.");
                return true;
            }
            catch (Exception reportingException)
            {
                logger.Exception("Runtime bootstrap failure reporting", reportingException);
                return false;
            }
            finally
            {
                if (Array.Exists(Environment.GetCommandLineArgs(), argument => string.Equals(argument, RequestArgument, StringComparison.Ordinal)))
                {
                    Application.Quit();
                }
            }
        }

        internal void ObserveStartupCallbackEntry() => startupTrace.BeginCallback();
        internal void ObserveStartupCallbackExit() => startupTrace.EndCallback();
        internal void ObserveStartupPreHostStart() => startupTrace.PreHostStart();
        internal void ObserveStartupPreHostEnd() => startupTrace.PreHostEnd();

        public void Update(float deltaTime)
        {
            // A Cavalier publication whose withdrawal kept failing past the bound is still withdrawn on every later update until
            // the process exits (the result is already committed as a failure).
            if (completed && !disposed && (IsCavalierPublicationScenario(request.Scenario) || IsCavalierIsolatedCreateScenario(request.Scenario) ||
                request.Scenario == RuntimeRequest.CavalierDemandingOverlapScenario || request.Scenario == "cavalier-strike-dual" || RuntimeRequest.IsCavalierTactician(request.Scenario) ||
                request.Scenario == RuntimeRequest.CavalierBannerAuraScenario || request.Scenario == RuntimeRequest.PartySave || request.Scenario == RuntimeRequest.CavalierPlanScenario)) RetryCavalierWithdrawalAfterCompletion();
            if (completed && !disposed && CavalierPublic.IsCold(request.Scenario)) RetryCavalierWithdrawalAfterCompletion();
            if (disposed || completed)
            {
                return;
            }

            startupTrace.HostEntry();
            frameCount++;
            elapsedSeconds = runtimeClock.Elapsed.TotalSeconds;
            try
            {
                if (deferredNativeRefreshError != null)
                {
                    var refreshError = deferredNativeRefreshError;
                    deferredNativeRefreshError = null; nativeRefreshErrorRaised = true;
                    throw new InvalidOperationException("Declared persistence mode could not be reapplied after a native settings refresh: " +
                        refreshError.Message, refreshError);
                }
                if (workingLoadCompletionPending) { DrainWorkingLoadCompletion(); return; }
                if (chunk7Completion.Pending) { DrainChunk7Completion(); return; }
                if (request.SchemaVersion == RuntimeRequest.SaveBackedSchemaVersion && !saveBackedFailureDrain.MayAdvanceScenario)
                {
                    DrainSaveBackedFailure();
                    return;
                }
                if (frameCount < 10 || elapsedSeconds < 1.0d)
                {
                    return;
                }
                var hostDeadline = HorseCompanionScenarioDeadlinePolicy.HostDeadlineSeconds(
                    Phase3dHorseScenarioTranche.IsActorAllocationScenario(request.Scenario),
                    request.Scenario == Phase3dHorseScenarioTranche.OrdinaryAttackControlsScenario
                        ? Phase3dHorseScenarioTranche.OrdinaryScenarioDeadlineSeconds : 0.0);
                if (Phase3dHorseScenarioTranche.IsSprint4NaturalScenario(request.Scenario)) hostDeadline = request.Scenario == Phase3dHorseScenarioTranche.Finalize4AiRealTime ? Phase3dHorseScenarioTranche.Finalize4AiHostDeadlineSeconds : Phase3dHorseScenarioTranche.Sprint4HostDeadlineSeconds;
                if (Phase3dHorseScenarioTranche.IsSprint6FeatScenario(request.Scenario)) hostDeadline = Phase3dHorseScenarioTranche.IsSprint6ShieldScenario(request.Scenario) ?
                    Phase3dHorseScenarioTranche.Sprint6ShieldHostDeadlineSeconds : Phase3dHorseScenarioTranche.Sprint6HostDeadlineSeconds;
                if (Phase3dHorseScenarioTranche.IsSprint8PaladinScenario(request.Scenario)) hostDeadline = Phase3dHorseScenarioTranche.Sprint8HostDeadlineSeconds;
                if (Phase3dHorseScenarioTranche.IsFinalize2ControlsScenario(request.Scenario)) hostDeadline = Phase3dHorseScenarioTranche.Finalize2HostDeadlineSeconds;
                if (Phase3dHorseScenarioTranche.IsFinalize3EconomyScenario(request.Scenario)) hostDeadline = Phase3dHorseScenarioTranche.Finalize3HostDeadlineSeconds;
                if (Phase3dHorseScenarioTranche.IsSprint7ChargeScenario(request.Scenario)) hostDeadline = Phase3dHorseScenarioTranche.Sprint7HostDeadlineSeconds;
                if (Phase3dHorseScenarioTranche.IsSprint5SmallScenario(request.Scenario)) hostDeadline = Phase3dHorseScenarioTranche.Sprint5HostDeadlineSeconds;
                if (Chunk7NativeBootstrapScenario.SupportsScenario(request.Scenario)) hostDeadline = 420.0;
                if (Chunk7AssistedFixtureScenario.SupportsScenario(request.Scenario)) hostDeadline = 600.0;
                if (Chunk7AssistedColdInventoryScenario.SupportsScenario(request.Scenario)) hostDeadline = 240.0;
                if (Chunk7BootstrapInventoryScenario.SupportsScenario(request.Scenario)) hostDeadline = 240.0;
                if (Chunk7ManualSeedScenario.SupportsScenario(request.Scenario)) hostDeadline = 300.0;
                if (Chunk7ManualDerivedScenario.SupportsScenario(request.Scenario)) hostDeadline = 1050.0;
                if (Chunk7AcquiredManualScenario.SupportsScenario(request.Scenario)) hostDeadline = 300.0;
                if (Chunk7SmallFixtureScenario.SupportsScenario(request.Scenario)) hostDeadline = 780.0;
                if (Chunk7StockMammothFixtureScenario.SupportsScenario(request.Scenario)) hostDeadline = 1050.0;
                else if (Chunk7OrdinaryAcquisitionScenario.SupportsScenario(request.Scenario)) hostDeadline = 780.0;
                else if (Chunk7CombatScenario.SupportsRequest(request)) hostDeadline = 480.0;
                else if (Chunk7PersistenceScenario.SupportsRequest(request) || Chunk7WorldScenarioEngine.SupportsRequest(request))
                    hostDeadline = request.OwnedPairs?.OwnerSeedSetup == true || request.OwnedPairs?.SmallThirdHorseSetup == true ||
                        request.OwnedPairs?.IsFourthHorse == true ? 780.0 : 420.0; // Native fixture setup adds bounded ordinary level-up choices.
                if (request.Scenario == "finalize-f1-creation-ui") hostDeadline = 1100.0;
                if (request.Scenario == RuntimeRequest.CavalierOutfitScenario) hostDeadline = 480.0;
                if (IsCavalierIsolatedCreateScenario(request.Scenario)) hostDeadline = 540.0;
                if (IsCavalierIsolatedColdScenario(request.Scenario)) hostDeadline = request.Scenario == RuntimeRequest.CavalierPlanScenario ? 480.0 : 360.0;
                if (CavalierPublic.Is(request.Scenario)) hostDeadline = 600.0;
                // A Bear and Boar cold run waits its declared game seconds (at most 120) on top of the ordinary cold load.
                if (BearBoarReload && request.BearBoarCold != null) hostDeadline = 360.0 + request.BearBoarCold.WaitSeconds;
                if (!IsManualReview && elapsedSeconds > hostDeadline)
                {
                    // A public run ends here even while it loads, and gives its result only when nothing is loading or saving any more.
                    if (CavalierPublic.Is(request.Scenario) || savesWaiting)
                    {
                        if (!runEnding) PublicFailures.Add("Runtime automation exceeded the bounded " + hostDeadline + "-second in-process deadline.");
                        if (CavalierPublic.IsCreate(request.Scenario)) FinishCavalierIsolatedCreate(CavalierClass); else FinishCavalierIsolatedCold();
                        return;
                    }
                    // A Cavalier publication run past its deadline reports an unexpected native dialog even while loading (nobody is
                    // there to answer it), withdrawing and verifying first.
                    if (IsCavalierPublicationScenario(request.Scenario) && CavalierDialogShown())
                    {
                        var dialogText = "Runtime automation exceeded its deadline with an unexpected native dialog shown.";
                        if (!cavalierFailures.Contains(dialogText)) cavalierFailures.Add(dialogText);
                        FinishCavalierPublication(CavalierClass);
                        return;
                    }
                    if (IsLoadingProcessActive())
                    {
                        return;
                    }
                    if (IsCavalierIsolatedColdScenario(request.Scenario))
                    {
                        // An ending that already waits for a plan's one save is only continued (RuntimeAutomationHost.BearBoarSave.cs).
                        if (!runEnding) coldFailures.Add("Runtime automation exceeded the bounded " + hostDeadline + "-second in-process deadline at stage " + coldStage + ".");
                        FinishCavalierIsolatedCold();
                        return;
                    }
                    if (IsCavalierIsolatedCreateScenario(request.Scenario))
                    {
                        // A held publication is withdrawn before the failure completes; isolation stays bound until the process exits.
                        createFailures.Add("Runtime automation exceeded the bounded " + hostDeadline + "-second in-process deadline at stage " + createStage + ".");
                        FinishCavalierIsolatedCreate(CavalierClass);
                        return;
                    }
                    if (IsCavalierPublicationScenario(request.Scenario))
                    {
                        // A held publication is withdrawn and its restoration verified before the failure completes.
                        var deadlineText = "Runtime automation exceeded the bounded " + hostDeadline + "-second in-process deadline.";
                        if (!cavalierFailures.Contains(deadlineText)) cavalierFailures.Add(deadlineText);
                        FinishCavalierPublication(CavalierClass);
                        return;
                    }
                    Complete("FAIL", new[] { "Runtime automation exceeded the bounded " + hostDeadline + "-second in-process deadline." });
                    return;
                }

                if (request.SchemaVersion == RuntimeRequest.SaveBackedSchemaVersion)
                {
                    UpdateSaveBackedScenario();
                    return;
                }

                if (IsCavalierPublicationScenario(request.Scenario))
                {
                    UpdateCavalierPublication();
                    return;
                }

                if (IsCavalierIsolatedCreateScenario(request.Scenario))
                {
                    UpdateCavalierIsolatedCreate();
                    return;
                }

                if (IsCavalierIsolatedColdScenario(request.Scenario))
                {
                    UpdateCavalierIsolatedCold();
                    return;
                }

                if (!string.Equals(request.Scenario, ModLoadSmokePolicy.ScenarioId, StringComparison.Ordinal))
                {
                    Complete("FAIL", new[] { "Schema-v1 diagnostic build implements only mod-load-smoke and the Cavalier publication scenarios." });
                    return;
                }

                // A no-save smoke proves one thing: this exact DLL loads cleanly at the
                // main menu and nothing gameplay-bearing is live. It is purely
                // OBSERVATIONAL. The earlier version switched every experiment off for
                // its own duration and then asserted they were off, which meant the run
                // produced the state it reported; and because it wrote to
                // DiagnosticSettings it could not honestly describe the product's real
                // defaults. It now reads the live settings, publishes them verbatim, and
                // asserts the absence of gameplay state directly.
                //
                // The mounted movement feature ships ENABLED. That is a
                // fact about the product, not a safety failure at a menu with no area
                // loaded, so it is recorded rather than suppressed.
                smokeObservation = ObserveModLoadSmoke();
                var smokeErrors = ModLoadSmokePolicy.Validate(smokeObservation);
                Complete(smokeErrors.Count == 0 ? "PASS" : "FAIL", smokeErrors);
            }
            catch (Exception exception)
            {
                logger.Exception("Runtime automation", exception);
                TryCompleteFailure(exception);
            }
        }

        // Reads only. Nothing here writes a setting, leases a fact, creates an overlay,
        // enters an area, or requests a save; the snapshot the control service returns is
        // itself a read-only capture.
        private ModLoadSmokeObservation ObserveModLoadSmoke()
        {
            var game = Kingmaker.Game.Instance;
            var controls = nativeControls.CaptureSnapshot();
            return new ModLoadSmokeObservation
            {
                LoadedModId = loadedModId,
                ExpectedModId = "KingmakerMountedCombat",
                ProductVersion = BuildIdentity.ProductVersion,
                ExpectedProductVersion = request.ProductVersion,
                GamePresent = game != null,
                LoadedAreaPresent = game != null && game.CurrentlyLoadedArea != null,
                CurrentGameMode = game == null ? null : game.CurrentMode.ToString(),

                ShippedMovementExperimentEnabled = diagnosticSettings.EnableUnsafeMovementExperiment,
                ShippedPairedActivationEnabled = diagnosticSettings.EnablePairedActivation,
                ShippedUnifiedMountedTurnEnabled = diagnosticSettings.EnableUnifiedMountedTurn,
                ShippedPairedCommandSchedulerEnabled = diagnosticSettings.EnablePairedCommandScheduler,
                ShippedDiagnosticOverlayEnabled = diagnosticSettings.EnableDiagnosticOverlay,
                SettingsMutatedByScenario = false,

                RelationshipState = relationshipStateProvider(),
                SaveRequestCount = saveRequestCount,
                LoadRequestCount = loadRequestCount,
                RelationshipTransitionInFlight = nativeControls.HasUnsettledRelationshipTransition,
                RegisteredRelationshipShellCount = nativeControls.NativeRelationshipShellCount,
                RelationshipProcessBindingCount = nativeControls.NativeRelationshipProcessBindingCount,
                PoisonedExecutionContextCount = nativeControls.PoisonedExecutionContextCount,
                NativeCastRequestCount = controls.NativeCastRequestCount,
                DispatchAcceptedCount = controls.DispatchAcceptedCount,
                DispatchRejectedCount = controls.DispatchRejectedCount,
                PairedActivationPresent = pairedActivationPresentProvider(),
                PairedPartnerContextPresent = pairedPartnerContextPresentProvider(),
                ManagedControlFactCount = controls.ExactFactCount,
                DuplicateControlFactCount = controls.DuplicateFactCount,
                ManagedHotbarSlotCount = controls.ManagedHotbarSlotCount,
                OverlayObjectPresent = playerAction.OverlayPresent,
                ControlServiceSerializationSuspended = controls.SerializationSuspended
            };
        }

        private void UpdateSaveBackedScenario()
        {
            if (saveAuthorizationLease == null || fixtureLoader == null)
            {
                throw new InvalidOperationException("Save-backed authorization was not activated during host construction.");
            }

            if (request.Scenario == "finalize-f1-creation-ui") { UpdateFinalizeF1Creation(); return; }
            // This exact opt-in owns its own pre-fixture native new-game path.
            // The historical Working loader remains unstarted, not "verified".
            if (Chunk7AssistedFixtureScenario.SupportsScenario(request.Scenario))
            {
                UpdateAssistedFixture(); return;
            }
            if (Chunk7NativeBootstrapScenario.SupportsScenario(request.Scenario))
            {
                UpdateNativeBootstrap();
                return;
            }
            if (!fixtureLoaderStarted)
            {
                if (persistenceBootstrap != null)
                {
                    if (!persistenceBootstrap.TryPrepare()) return;
                    saveAuthorizationLease.Dispose();
                    saveAuthorizationLease = saveAuthorization.Activate(request.Fixture, persistenceBootstrap.SaveRoot, false);
                    saveAuthorization.BindPersistenceScope(persistenceBootstrap.Authority);
                }
                if (request.Scenario == "persistence-p02-save" || request.Scenario == "persistence-p02-load" || request.Scenario == "persistence-p03-save" || request.Scenario == "persistence-p03-load" || request.Scenario == "persistence-p04-save" || request.Scenario == "persistence-p04-load" ||
                    request.Scenario == "persistence-p06-load" && RuntimePersistenceScenario.IsCombatValidation(request.PersistenceCase))
                {
                    // Test configuration only, chosen before reading the selected archive.
                    persistenceMode = new NativeModeTransitionProbe(request.Scenario != "persistence-p04-save" && request.Scenario != "persistence-p04-load");
                    persistenceMode.DispatchTemporaryValueIfRequired();
                    logger.Info("Declared persistence combat mode before native load: " + persistenceMode.CurrentValue + ".");
                }
                // The integration-absent cold load: KMC's gameplay and persistence
                // guards are removed and its services switched off BEFORE the
                // native load, so the engine opens the archive with no KMC
                // restoration at all. The run-scoped save isolation stays.
                if (RuntimePersistenceScenario.IsIntegrationAbsentCase(request))
                {
                    integrationDetached = detachIntegration();
                    if (!integrationDetached)
                        throw new InvalidOperationException("KMC integration could not be detached before the integration-absent load.");
                }
                if (Chunk7PersistenceScenario.SupportsRequest(request))
                {
                    worldPersistenceEngine = new Chunk7PersistenceScenario(request, relationship, nativeControls, persistence, horseCompanion, diagnosticSettings, logger, saveAuthorization, persistenceBootstrap.Authority, fixtureLoader);
                    worldPersistenceEngine.BeginBeforeLoad();
                }
                if (Chunk7ProgressionScenario.SupportsScenario(request.Scenario))
                {
                    progressionEngine = new Chunk7ProgressionScenario(request, saveAuthorization, persistenceBootstrap.Authority, relationship, persistence, horseCompanion);
                    progressionEngine.BeginBeforeLoad();
                }
                if (Chunk7AssistedColdInventoryScenario.SupportsScenario(request.Scenario))
                {
                    assistedColdInventoryEngine = new Chunk7AssistedColdInventoryScenario(request, saveAuthorization, persistenceBootstrap.Authority,
                        relationship, nativeControls, persistence, fixtureLoader, horseCompanion);
                    assistedColdInventoryEngine.BeginBeforeLoad();
                }
                if (Chunk7BootstrapInventoryScenario.SupportsScenario(request.Scenario))
                {
                    bootstrapInventoryEngine = new Chunk7BootstrapInventoryScenario(request, saveAuthorization, persistenceBootstrap.Authority,
                        relationship, nativeControls, persistence);
                    bootstrapInventoryEngine.BeginBeforeLoad();
                }
                if (Chunk7SmallFixtureScenario.SupportsScenario(request.Scenario))
                {
                    smallFixtureEngine = new Chunk7SmallFixtureScenario(request, saveAuthorization, persistenceBootstrap.Authority,
                        fixtureLoader, relationship, nativeControls, persistence, horseCompanion);
                    smallFixtureEngine.BeginBeforeLoad();
                }
                if (Chunk7StockMammothFixtureScenario.SupportsScenario(request.Scenario))
                {
                    stockMammothFixtureEngine = new Chunk7StockMammothFixtureScenario(request, saveAuthorization,
                        persistenceBootstrap.Authority, fixtureLoader, relationship, nativeControls, persistence);
                    stockMammothFixtureEngine.BeginBeforeLoad();
                }
                if (Chunk7AcquiredManualScenario.SupportsScenario(request.Scenario))
                {
                    acquiredManualEngine = new Chunk7AcquiredManualScenario(request, saveAuthorization, persistenceBootstrap.Authority,
                        relationship, nativeControls, persistence, horseCompanion);
                    acquiredManualEngine.BeginBeforeLoad();
                }
                if (Chunk7ManualDerivedScenario.SupportsScenario(request.Scenario))
                {
                    manualDerivedEngine = request.Scenario == Chunk7CumulativeAcquisitionSelection.Scenario
                        ? Chunk7ManualDerivedScenario.CreateCumulative(request, saveAuthorization, persistenceBootstrap.Authority, relationship, nativeControls, persistence, horseCompanion)
                        : new Chunk7ManualDerivedScenario(request, saveAuthorization, persistenceBootstrap.Authority, relationship, nativeControls, persistence, horseCompanion);
                    manualDerivedEngine.BeginBeforeLoad();
                }
                if (Chunk7ManualSeedScenario.SupportsScenario(request.Scenario))
                {
                    manualSeedEngine = new Chunk7ManualSeedScenario(request, saveAuthorization, persistenceBootstrap.Authority,
                        relationship, nativeControls, persistence);
                    manualSeedEngine.BeginBeforeLoad();
                }
                if (request.Scenario == Chunk7SmallCalibrationSelection.Scenario && request.SmallCalibration.UsesColdManualField)
                {
                    smallCalibrationEngine = new Chunk7SmallCalibrationScenario(request, saveAuthorization, persistenceBootstrap.Authority, relationship, nativeControls, persistence, horseCompanion, diagnosticSettings, logger);
                    smallCalibrationEngine.BeginBeforeLoad();
                }
                fixtureLoaderStarted = true;
                fixtureLoader.Start(request.ObserveWorkingDeserialization == true
                    ? (Action<Kingmaker.Game, Kingmaker.EntitySystem.Persistence.SaveManager, Kingmaker.EntitySystem.Persistence.SaveInfo>)BeginWorkingLoadObservation : null);
                return;
            }

            if (saveAuthorization.FatalViolationCount != 0)
            {
                if (IsManualReview)
                {
                    FailManualReviewAndQuit(saveAuthorization.LastFatalViolation ?? "Runtime save authorization reported an unspecified fatal violation.");
                    return;
                }
                Complete("FAIL", new[] { saveAuthorization.LastFatalViolation ?? "Runtime save authorization reported an unspecified fatal violation." });
                return;
            }

            if (fixtureLoader == null || !fixtureLoader.TryCompleteVerification())
            {
                return;
            }

            fixtureIdentityVerified = true;
            if (IsManualReview)
            {
                UpdateManualReview();
                return;
            }
            if (fixtureScenarioCompleted)
            {
                return;
            }

            if (Chunk7PersistenceScenario.SupportsRequest(request))
            {
                if (worldPersistenceEngine == null) throw new InvalidOperationException("Chunk 7 native observer was not installed before load.");
                worldPersistenceEngine.Update();
                if (!worldPersistenceEngine.IsCompleted) return;
                subscenarioResults = worldPersistenceEngine.Results;
                CollectEngineErrors(worldPersistenceEngine.Errors, "Chunk 7 persistence");
                // Completion owns asynchronous cleanup; a terminal assertion alone
                // cannot release this engine or authorize process teardown.
            }
            else if (Chunk7SmallFixtureScenario.SupportsScenario(request.Scenario))
            {
                if (smallFixtureEngine == null) throw new InvalidOperationException("F09 observer was not owned before native load.");
                smallFixtureEngine.Update();
                if (!smallFixtureEngine.IsCompleted) return;
                subscenarioResults = smallFixtureEngine.Results;
                CollectEngineErrors(smallFixtureEngine.Errors, "Chunk 7 F09 unmounted Small fixture");
            }
            else if (Chunk7StockMammothFixtureScenario.SupportsScenario(request.Scenario))
            {
                if (stockMammothFixtureEngine == null) throw new InvalidOperationException("Stock Mammoth fixture observer was not owned before native load.");
                stockMammothFixtureEngine.Update();
                if (!stockMammothFixtureEngine.IsCompleted) return;
                subscenarioResults = stockMammothFixtureEngine.Results;
                CollectEngineErrors(stockMammothFixtureEngine.Errors, "Chunk 7 stock Mammoth fixture");
            }
            else if (Chunk7AcquiredManualScenario.SupportsScenario(request.Scenario))
            {
                if (acquiredManualEngine == null) throw new InvalidOperationException("Acquired Manual observer was not owned before native load.");
                acquiredManualEngine.Update();
                if (!acquiredManualEngine.IsCompleted) return;
                subscenarioResults = acquiredManualEngine.Results;
                CollectEngineErrors(acquiredManualEngine.Errors, "Chunk 7 Acquired Manual derivative");
            }
            else if (Chunk7ManualDerivedScenario.SupportsScenario(request.Scenario))
            {
                if (manualDerivedEngine == null) throw new InvalidOperationException("Manual-derived observer was not owned before native load.");
                manualDerivedEngine.Update();
                if (!manualDerivedEngine.IsCompleted) return;
                subscenarioResults = manualDerivedEngine.Results;
                CollectEngineErrors(manualDerivedEngine.Errors, "Chunk 7 Manual-derived acquisition");
            }
            else if (Chunk7ManualSeedScenario.SupportsScenario(request.Scenario))
            {
                if (manualSeedEngine == null) throw new InvalidOperationException("Manual seed observer was not owned before native load.");
                manualSeedEngine.Update();
                if (!manualSeedEngine.IsCompleted) return;
                subscenarioResults = manualSeedEngine.Results;
                CollectEngineErrors(manualSeedEngine.Errors, "Chunk 7 native Manual seed");
            }
            else if (Chunk7AssistedColdInventoryScenario.SupportsScenario(request.Scenario))
            {
                if (assistedColdInventoryEngine == null) throw new InvalidOperationException("Assisted cold observer was not owned before native load.");
                assistedColdInventoryEngine.Update();
                if (!assistedColdInventoryEngine.IsCompleted) return;
                subscenarioResults = assistedColdInventoryEngine.Results;
                CollectEngineErrors(assistedColdInventoryEngine.Errors, "Chunk 7 assisted cold inventory");
            }
            else if (Chunk7BootstrapInventoryScenario.SupportsScenario(request.Scenario))
            {
                if (bootstrapInventoryEngine == null) throw new InvalidOperationException("Bootstrap cold observer was not owned before native load.");
                bootstrapInventoryEngine.Update();
                if (!bootstrapInventoryEngine.IsCompleted) return;
                subscenarioResults = bootstrapInventoryEngine.Results;
                CollectEngineErrors(bootstrapInventoryEngine.Errors, "Chunk 7 bootstrap cold inventory");
            }
            else if (Chunk7SmallCalibrationScenario.SupportsScenario(request.Scenario))
            {
                if (smallCalibrationEngine == null) smallCalibrationEngine = new Chunk7SmallCalibrationScenario(request, saveAuthorization, persistenceBootstrap.Authority, relationship, nativeControls, persistence, horseCompanion, diagnosticSettings, logger);
                smallCalibrationEngine.Update();
                if (!smallCalibrationEngine.IsCompleted) return;
                subscenarioResults = smallCalibrationEngine.Results;
                CollectEngineErrors(smallCalibrationEngine.Errors, "Chunk 7 compiled Small calibration");
            }
            else if (Chunk7ProgressionScenario.SupportsScenario(request.Scenario))
            {
                if (progressionEngine == null) throw new InvalidOperationException("Native progression observer was not owned before load.");
                progressionEngine.Update();
                if (!progressionEngine.IsCompleted) return;
                subscenarioResults = progressionEngine.Results;
                CollectEngineErrors(progressionEngine.Errors, "Chunk 7 native progression");
            }
            else if (Chunk7OrdinaryFieldScenario.SupportsScenario(request.Scenario))
            {
                if (ordinaryFieldEngine == null)
                    ordinaryFieldEngine = new Chunk7OrdinaryFieldScenario(request, saveAuthorization, persistenceBootstrap.Authority,
                        relationship, nativeControls, persistence, horseCompanion);
                ordinaryFieldEngine.Update();
                if (!ordinaryFieldEngine.IsCompleted) return;
                subscenarioResults = ordinaryFieldEngine.Results;
                CollectEngineErrors(ordinaryFieldEngine.Errors, "Chunk 7 ordinary field admission");
            }
            else if (Chunk7OrdinaryAcquisitionScenario.SupportsScenario(request.Scenario))
            {
                if (ordinaryEngine == null)
                    ordinaryEngine = new Chunk7OrdinaryAcquisitionScenario(request, request.OrdinaryAcquisition,
                        saveAuthorization, persistenceBootstrap.Authority, relationship, nativeControls, persistence, horseCompanion);
                ordinaryEngine.Update();
                if (!ordinaryEngine.IsCompleted) return;
                subscenarioResults = ordinaryEngine.Results;
                CollectEngineErrors(ordinaryEngine.Errors, "Chunk 7 ordinary acquisition");
            }
            else if (Chunk7CombatScenario.SupportsRequest(request))
            {
                if (worldCombatEngine == null)
                {
                    worldCombatEngine = new Chunk7CombatScenario(request, relationship, nativeControls, horseCompanion, diagnosticSettings, logger, lifecycle, persistence, saveAuthorization, persistenceBootstrap?.Authority, fixtureLoader, removal, registeredToggle);
                    worldCombatEngine.Start();
                }
                worldCombatEngine.Update();
                if (!worldCombatEngine.IsCompleted) return;
                subscenarioResults = worldCombatEngine.Results;
                CollectEngineErrors(worldCombatEngine.Errors, "Chunk 7 combat");
                // Completion owns asynchronous cleanup; a terminal assertion alone
                // cannot release this engine or authorize process teardown.
            }
            else if (Chunk7WorldScenarioEngine.SupportsRequest(request))
            {
                if (worldEngine == null)
                {
                    worldEngine = new Chunk7WorldScenarioEngine(request, relationship, nativeControls, horseCompanion, diagnosticSettings, logger, optionalTelemetry, persistence, saveAuthorization, persistenceBootstrap?.Authority, fixtureLoader);
                    worldEngine.Start();
                }
                worldEngine.Update();
                if (!worldEngine.IsCompleted) return;
                subscenarioResults = worldEngine.Results;
                CollectEngineErrors(worldEngine.Errors, "Chunk 7 world");
                // The host completion gate retains the exact world engine until
                // command/process, pair, progression and lease cleanup is proven.
            }
            else if (Chunk6aMammothScenarioEngine.SupportsScenario(request.Scenario))
            {
                if (mammothEngine == null)
                {
                    mammothEngine = new Chunk6aMammothScenarioEngine(request, relationship, playerAction, combat, nativeControls, horseCompanion, diagnosticSettings, logger);
                    mammothEngine.Start();
                }
                mammothEngine.Update();
                if (!mammothEngine.IsCompleted) return;
                subscenarioResults = mammothEngine.Results;
                CollectEngineErrors(mammothEngine.Errors, "Native Mammoth");
                try { mammothEngine.Dispose(); }
                catch (Exception exception) { scenarioEngineErrors.Add("Native Mammoth engine disposal failed: " + exception); }
                CollectEngineErrors(mammothEngine.Errors, "Native Mammoth");
                mammothEngine = null;
            }
            else if (HorseCompanionUnmountedScenarioEngine.SupportsScenario(request.Scenario))
            {
                if (horseCompanionEngine == null)
                {
                    horseCompanionEngine = new HorseCompanionUnmountedScenarioEngine(
                        request,
                        horseCompanion,
                        relationship,
                        playerAction,
                        combat,
                        nativeControls,
                        animation,
                        dollRoomIk,
                        diagnosticSettings,
                        logger);
                    horseCompanionEngine.Start();
                }
                horseCompanionEngine.Update();
                if (!horseCompanionEngine.IsCompleted)
                {
                    return;
                }
                subscenarioResults = horseCompanionEngine.Results;
                CollectEngineErrors(horseCompanionEngine.Errors, "Horse companion");
                try { horseCompanionEngine.Dispose(); }
                catch (Exception exception) { scenarioEngineErrors.Add("Horse-companion engine disposal failed: " + exception.GetType().Name + ": " + exception.Message); }
                CollectEngineErrors(horseCompanionEngine.Errors, "Horse companion");
                horseCompanionEngine = null;
            }
            else if (RuntimeCombatControlScenarioEngine.SupportsScenario(request.Scenario))
            {
                if (combatControlEngine == null)
                {
                    combatControlEngine = new RuntimeCombatControlScenarioEngine(
                        request, relationship, combat, diagnosticSettings, logger);
                    combatControlEngine.Start();
                }
                combatControlEngine.Update();
                if (!combatControlEngine.IsCompleted)
                {
                    return;
                }
                subscenarioResults = combatControlEngine.Results;
                CollectEngineErrors(combatControlEngine.Errors, "Combat control");
                try { combatControlEngine.Dispose(); }
                catch (Exception exception) { scenarioEngineErrors.Add("Combat-control engine disposal failed: " + exception.GetType().Name + ": " + exception.Message); }
                CollectEngineErrors(combatControlEngine.Errors, "Combat control");
                combatControlEngine = null;
            }
            else if (RuntimeCombatScenarioEngine.SupportsScenario(request.Scenario))
            {
                if (combatEngine == null)
                {
                    combatEngine = new RuntimeCombatScenarioEngine(request, relationship, playerAction, combat, lifecycle, diagnosticSettings, logger);
                    combatEngine.Start();
                }
                combatEngine.Update();
                if (!combatEngine.IsCompleted)
                {
                    return;
                }
                subscenarioResults = combatEngine.Results;
                CollectEngineErrors(combatEngine.Errors, "Combat");
                try { combatEngine.Dispose(); }
                catch (Exception exception) { scenarioEngineErrors.Add("Combat engine disposal failed: " + exception.GetType().Name + ": " + exception.Message); }
                CollectEngineErrors(combatEngine.Errors, "Combat");
                combatEngine = null;
            }
            else if (RuntimeLifecycleScenarioEngine.SupportsScenario(request.Scenario))
            {
                if (lifecycleEngine == null)
                {
                    lifecycleEngine = new RuntimeLifecycleScenarioEngine(request, relationship, lifecycle, playerAction, diagnosticSettings, logger);
                    lifecycleEngine.Start();
                }
                lifecycleEngine.Update();
                if (!lifecycleEngine.IsCompleted)
                {
                    return;
                }
                subscenarioResults = lifecycleEngine.Results;
                CollectEngineErrors(lifecycleEngine.Errors, "Lifecycle");
                try { lifecycleEngine.Dispose(); }
                catch (Exception exception) { scenarioEngineErrors.Add("Lifecycle engine disposal failed: " + exception.GetType().Name + ": " + exception.Message); }
                CollectEngineErrors(lifecycleEngine.Errors, "Lifecycle");
                lifecycleEngine = null;
            }
            else if (RuntimeMovementScenarioEngine.SupportsScenario(request.Scenario))
            {
                if (movementEngine == null)
                {
                    movementEngine = new RuntimeMovementScenarioEngine(request, relationship, playerAction, combat, diagnosticSettings,
                        logger, request.EvidenceRoot);
                    movementEngine.Start();
                }
                movementEngine.Update();
                if (!movementEngine.IsCompleted)
                {
                    return;
                }
                subscenarioResults = movementEngine.Results;
                CollectEngineErrors(movementEngine.Errors, "Movement");
                try { movementEngine.Dispose(); }
                catch (Exception exception) { scenarioEngineErrors.Add("Movement engine disposal failed: " + exception.GetType().Name + ": " + exception.Message); }
                CollectEngineErrors(movementEngine.Errors, "Movement");
                movementEngine = null;
            }
            else if (RuntimeBoundaryScenarioEngine.SupportsScenario(request.Scenario))
            {
                if (boundaryEngine == null)
                {
                    boundaryEngine = new RuntimeBoundaryScenarioEngine(request, relationship, lifecycle, saveAuthorization,
                        fixtureLoader, playerAction, combat, diagnosticSettings, registeredToggle, logger);
                    boundaryEngine.Start();
                }
                boundaryEngine.Update();
                if (!boundaryEngine.IsCompleted)
                {
                    return;
                }
                subscenarioResults = boundaryEngine.Results;
                CollectEngineErrors(boundaryEngine.Errors, "Boundary");
                try { boundaryEngine.Dispose(); }
                catch (Exception exception) { scenarioEngineErrors.Add("Boundary engine disposal failed: " + exception.GetType().Name + ": " + exception.Message); }
                CollectEngineErrors(boundaryEngine.Errors, "Boundary");
                boundaryEngine = null;
            }
            else if (request.Scenario == "persistence-p07-save" || request.Scenario == "persistence-p07-load" || request.Scenario == "persistence-p06-load" || request.Scenario == "persistence-p05-save" || request.Scenario == "persistence-p05-load" ||
                request.Scenario == "persistence-p01-save" || request.Scenario == "persistence-p01-load" ||
                request.Scenario == "persistence-p02-save" || request.Scenario == "persistence-p02-load" || request.Scenario == "persistence-p03-save" || request.Scenario == "persistence-p03-load" || request.Scenario == "persistence-p04-save" || request.Scenario == "persistence-p04-load")
            {
                if (persistenceEngine == null)
                    persistenceEngine = new RuntimePersistenceScenario(request, relationship, nativeControls, persistence, combat, diagnosticSettings, logger, removal, horseCompanion, integrationDetached);
                persistenceEngine.Update();
                if (!persistenceEngine.Completed) return;
                subscenarioResults = new[] { persistenceEngine.Result };
            }
            else if (string.Equals(request.Scenario, "fixture-intake", StringComparison.Ordinal) || PersistenceIsolationBootstrap.Supports(request.Scenario))
            {
                subscenarioResults = new[]
                {
                    EvaluateMountedContracts(),
                    EvaluateCandidateRig(),
                    EvaluateDiagnosticAvailability()
                };
            }
            else if (string.Equals(request.Scenario, "export-mounted-contracts", StringComparison.Ordinal))
            {
                subscenarioResults = new[] { EvaluateMountedContracts() };
            }
            else if (string.Equals(request.Scenario, "export-candidate-mount-rigs", StringComparison.Ordinal))
            {
                subscenarioResults = new[] { EvaluateCandidateRig() };
            }
            else if (string.Equals(request.Scenario, "observe-mount-diagnostic-availability", StringComparison.Ordinal))
            {
                subscenarioResults = new[] { EvaluateDiagnosticAvailability() };
            }
            else if (string.Equals(request.Scenario, HorseNativeAssetAuditService.ScenarioName, StringComparison.Ordinal))
            {
                subscenarioResults = new[] { HorseNativeAssetAuditService.Run(request, horseCompanion, nativeControls, logger) };
            }
            else if (string.Equals(request.Scenario, HorseCompanionBlueprintRegistrationAuditService.ScenarioName, StringComparison.Ordinal))
            {
                subscenarioResults = new[] { HorseCompanionBlueprintRegistrationAuditService.Run(request, horseCompanion, logger) };
            }
            else
            {
                var name = RuntimeRequest.IsMissionScenario(request.Scenario)
                    ? request.Scenario
                    : "observe-mount-diagnostic-availability";
                subscenarioResults = new[]
                {
                    new RuntimeSubscenarioResult
                    {
                        Name = name,
                        Status = "FAIL",
                        AssertionPassCount = 0,
                        AssertionFailCount = 1,
                        Errors = new[] { "This diagnostic build does not yet implement the requested save-backed scenario engine." }
                    }
                };
            }

            fixtureScenarioCompleted = true;

            var failures = new List<string>();
            foreach (var result in subscenarioResults)
            {
                if (!string.Equals(result.Status, "PASS", StringComparison.Ordinal))
                {
                    failures.AddRange(result.Errors);
                }
            }
            failures.AddRange(scenarioEngineErrors);
            Complete(failures.Count == 0 ? "PASS" : "FAIL", failures);
        }

        private void UpdateAssistedFixture()
        {
            if (fixtureScenarioCompleted) return;
            if (assistedFixtureEngine == null)
            {
                assistedFixtureEngine = new Chunk7AssistedFixtureScenario(request, saveAuthorization, relationship, nativeControls, persistence, horseCompanion);
            }
            var engine = assistedFixtureEngine;
            if (!engine.PreflightReady && !engine.IsCompleted) engine.Preflight();
            if (engine.PreflightReady && !engine.IsBound && !engine.IsCompleted)
            {
                if (persistenceBootstrap == null) throw new InvalidOperationException("Native bootstrap lost its selected isolation constructor.");
                if (!persistenceBootstrap.TryPrepare()) return;
                saveAuthorizationLease.Dispose();
                saveAuthorizationLease = saveAuthorization.Activate(request.Fixture, persistenceBootstrap.SaveRoot, false);
                saveAuthorization.BindPersistenceScope(persistenceBootstrap.Authority);
                engine.BindAndStart(persistenceBootstrap.Authority);
                return;
            }
            if (engine.IsBound && !engine.IsCompleted) engine.Update();
            if (!engine.IsCompleted) return;
            subscenarioResults = engine.Results;
            CollectEngineErrors(engine.Errors, "Chunk 7 assisted fixture");
            fixtureScenarioCompleted = true;
            Complete(engine.Errors.Count == 0 && scenarioEngineErrors.Count == 0 ? "PASS" : "FAIL", scenarioEngineErrors);
        }

        private void UpdateNativeBootstrap()
        {
            if (fixtureScenarioCompleted) return;
            if (nativeBootstrapEngine == null)
            {
                nativeBootstrapEngine = new Chunk7NativeBootstrapScenario(request, saveAuthorization, relationship, nativeControls, persistence, horseCompanion);
                bootstrapDialogue = nativeBootstrapEngine.DialogueObservation;
            }
            var engine = nativeBootstrapEngine;
            if (!engine.PreflightReady && !engine.IsCompleted) engine.Preflight();
            if (engine.PreflightReady && !engine.IsBound && !engine.IsCompleted)
            {
                if (persistenceBootstrap == null) throw new InvalidOperationException("Native bootstrap lost its selected isolation constructor.");
                if (!persistenceBootstrap.TryPrepare()) return;
                saveAuthorizationLease.Dispose();
                saveAuthorizationLease = saveAuthorization.Activate(request.Fixture, persistenceBootstrap.SaveRoot, false);
                saveAuthorization.BindPersistenceScope(persistenceBootstrap.Authority);
                engine.BindAndStart(persistenceBootstrap.Authority);
                return;
            }
            if (engine.IsBound && !engine.IsCompleted) engine.Update();
            if (!engine.IsCompleted) return;
            subscenarioResults = engine.Results;
            CollectEngineErrors(engine.Errors, "Chunk 7 native bootstrap");
            fixtureScenarioCompleted = true;
            Complete(engine.Errors.Count == 0 && scenarioEngineErrors.Count == 0 ? "PASS" : "FAIL", scenarioEngineErrors);
        }

        private void CollectEngineErrors(IReadOnlyList<string> source, string prefix)
        {
            if (source == null)
            {
                return;
            }
            foreach (var error in source)
            {
                var message = prefix + " engine: " + error;
                if (!scenarioEngineErrors.Contains(message))
                {
                    scenarioEngineErrors.Add(message);
                }
            }
        }

        private void UpdateManualReview()
        {
            if (manualReviewSession == null)
            {
                manualReviewSession = new RuntimeManualReviewSession(
                    request,
                    loadedModId,
                    saveAuthorization,
                    relationship,
                    playerAction,
                    diagnosticSettings,
                    logger,
                    () => loadRequestCount,
                    () => saveRequestCount);
            }

            manualReviewSession.Update();
            if (manualReviewSession.HasFailed)
            {
                completed = true;
            }
        }

        private void FailManualReviewAndQuit(string reason)
        {
            if (manualReviewSession == null)
            {
                manualReviewSession = new RuntimeManualReviewSession(
                    request,
                    loadedModId,
                    saveAuthorization,
                    relationship,
                    playerAction,
                    diagnosticSettings,
                    logger,
                    () => loadRequestCount,
                    () => saveRequestCount);
            }
            manualReviewSession.FailAndQuit(reason);
            completed = true;
        }

        private void ActivateSaveBackedBoundary()
        {
            var game = Kingmaker.Game.Instance;
            if (game == null || game.SaveManager == null || game.CurrentlyLoadedArea != null)
            {
                throw new InvalidOperationException("Save-backed automation must start at the main menu with no loaded area.");
            }

            // Phase 1 never invokes Kingmaker's stock SaveRoutine. That routine writes a
            // newly allocated temporary save leaf before replacing the requested slot,
            // which is not a crash-safe exact-path write boundary. Loads may update the
            // already-transactional Working header; every SaveRoutine request stays denied.
            saveAuthorizationLease = saveAuthorization.Activate(request.Fixture, game.SaveManager.SavePath, false);
            fixtureLoader = new WorkingFixtureLoader(request, logger);
            if (PersistenceIsolationBootstrap.Supports(request.Scenario))
            {
                diagnosticSettings.EnablePairedActivation = true;
                diagnosticSettings.EnableUnsafeMovementExperiment = request.Scenario != PersistenceIsolationBootstrap.Scenario;
                diagnosticSettings.EnableUnifiedMountedTurn = false;
                diagnosticSettings.EnablePairedCommandScheduler = false;
                diagnosticSettings.EnableDiagnosticOverlay = false;
                persistenceBootstrap = new PersistenceIsolationBootstrap(request);
            }
        }

        private RuntimeSubscenarioResult EvaluateMountedContracts()
        {
            var errors = new List<string>();
            var passed = 0;
            var failed = 0;
            AssertRuntime(errors, typeof(Kingmaker.Game).Assembly.ManifestModule.ModuleVersionId == new Guid("07fa1e4d-8618-41b3-9b8d-faa17d3b26f7"),
                "Loaded Kingmaker Assembly-CSharp MVID differs from the qualified contract.", ref passed, ref failed);
            AssertRuntime(errors, typeof(Kingmaker.EntitySystem.Persistence.SaveManager).GetMethod("LoadZipSave", new[] { typeof(string) }) != null,
                "Exact SaveManager.LoadZipSave(string) seam is unavailable.", ref passed, ref failed);
            AssertRuntime(errors, typeof(Kingmaker.Controllers.Units.UnitMoveController).GetMethod("Tick", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic) != null,
                "Exact Kingmaker unit-movement controller seam is unavailable.", ref passed, ref failed);
            if (persistenceBootstrap != null)
                AssertRuntime(errors, persistenceBootstrap.VerifyLoaded(fixtureLoader.WorkingPath),
                    "Isolated save/stash root, exact loaded archive or source bytes changed.", ref passed, ref failed);
            return BuildSubscenario("export-mounted-contracts", passed, failed, errors);
        }

        private RuntimeSubscenarioResult EvaluateCandidateRig()
        {
            var errors = new List<string>();
            var passed = 0;
            var failed = 0;
            Kingmaker.EntitySystem.Entities.UnitEntityData rider;
            Kingmaker.EntitySystem.Entities.UnitEntityData mount;
            string pairError;
            var pairResolved = relationship.TryResolveAutomationPair(out rider, out mount, out pairError);
            AssertRuntime(errors, pairResolved, pairError ?? "Exact Mammoth pair was not resolved.", ref passed, ref failed);
            if (pairResolved)
            {
                AssertRuntime(errors, mount.Blueprint != null && string.Equals(mount.Blueprint.AssetGuid, KingmakerMountedPairRuntime.MammothBlueprintGuid, StringComparison.Ordinal),
                    "Resolved mount is not the exact Mammoth blueprint.", ref passed, ref failed);
                AssertRuntime(errors, mount.View != null && mount.View.AgentASP != null && mount.View.AgentASP.enabled,
                    "Mammoth stock movement agent is unavailable or disabled.", ref passed, ref failed);
                AssertRuntime(errors, mount.View != null && FindTransform(mount.View.transform, "Spine") != null,
                    "Mammoth runtime view has no exact Spine anchor.", ref passed, ref failed);
            }
            return BuildSubscenario("export-candidate-mount-rigs", passed, failed, errors);
        }

        private RuntimeSubscenarioResult EvaluateDiagnosticAvailability()
        {
            var errors = new List<string>();
            var passed = 0;
            var failed = 0;
            Kingmaker.EntitySystem.Entities.UnitEntityData rider;
            Kingmaker.EntitySystem.Entities.UnitEntityData mount;
            string pairError;
            var resolved = relationship.TryResolveAutomationPair(out rider, out mount, out pairError);
            AssertRuntime(errors, resolved, pairError ?? "Exact automation pair is unavailable.", ref passed, ref failed);
            if (resolved)
            {
                AssertRuntime(errors, rider != mount, "Resolved rider and mount are the same unit.", ref passed, ref failed);
                AssertRuntime(errors, (int)rider.Descriptor.State.Size == 4,
                    "Resolved rider is not currently Medium.", ref passed, ref failed);
                AssertRuntime(errors, (int)mount.Descriptor.State.Size > (int)rider.Descriptor.State.Size,
                    "Resolved Mammoth is not currently larger than the rider.", ref passed, ref failed);
                AssertRuntime(errors, !rider.IsInCombat && !mount.IsInCombat && !(Kingmaker.Game.Instance.Player?.IsInCombat ?? false),
                    "Resolved pair or party is in combat.", ref passed, ref failed);
                AssertRuntime(errors, Kingmaker.Game.Instance.CurrentMode == Kingmaker.GameModes.GameModeType.Default,
                    "Loaded fixture is not in Default game mode.", ref passed, ref failed);
            }
            return BuildSubscenario("observe-mount-diagnostic-availability", passed, failed, errors);
        }

        private static RuntimeSubscenarioResult BuildSubscenario(string name, int passed, int failed, IReadOnlyList<string> errors)
        {
            return new RuntimeSubscenarioResult
            {
                Name = name,
                Status = failed == 0 ? "PASS" : "FAIL",
                AssertionPassCount = passed,
                AssertionFailCount = failed,
                Errors = errors
            };
        }

        private static void AssertRuntime(List<string> errors, bool condition, string message, ref int passed, ref int failed)
        {
            if (condition) { passed++; }
            else { failed++; errors.Add(message); }
        }

        private static Transform FindTransform(Transform current, string exactName)
        {
            if (current == null) { return null; }
            if (string.Equals(current.name, exactName, StringComparison.Ordinal)) { return current; }
            for (var index = 0; index < current.childCount; index++)
            {
                var found = FindTransform(current.GetChild(index), exactName);
                if (found != null) { return found; }
            }
            return null;
        }

        public void Dispose()
        {
            finalizeF1Timing?.Dispose();
            if (disposed) return;
            RequireWorkingObserverReleasedForDispose();
            ReleaseComparisonOnDispose();
            createProbe?.Dispose();
            SettleChallengeFixture();
            if (IsChunk7NativeFamily && !chunk7Completion.Settled)
            {
                BeginChunk7Completion("FAIL", new[] { "Chunk 7 host disposal requested before proven native cleanup." });
                if (!TrySettleChunk7Custody())
                    throw new InvalidOperationException("Chunk 7 host retains its engine, observers and authorization while native cleanup is pending.");
            }
            disposed = true;
            engineLogTail.Dispose();
            worldCombatEngine?.Dispose();
            worldCombatEngine = null;
            worldPersistenceEngine?.Dispose();
            worldPersistenceEngine = null;
            persistenceEngine?.Dispose();
            persistenceMode?.Dispose();
            manualReviewSession?.Dispose();
            manualReviewSession = null;
            lifecycleEngine?.Dispose();
            lifecycleEngine = null;
            movementEngine?.Dispose();
            movementEngine = null;
            boundaryEngine?.Dispose();
            boundaryEngine = null;
            worldEngine?.Dispose();
            worldEngine = null;
            mammothEngine?.Dispose();
            mammothEngine = null;
            horseCompanionEngine?.Dispose();
            horseCompanionEngine = null;
            saveAuthorizationLease?.Dispose();
            saveAuthorizationLease = null;
            bootstrapDialogue?.Dispose();
            if (ReferenceEquals(active, this)) { active = null; }
        }

        private void Complete(string status, IReadOnlyList<string> errors)
        {
            if (completed)
            {
                return;
            }

            PartyPeace(false);
            if (IsManualReview)
            {
                FailManualReviewAndQuit(errors == null || errors.Count == 0
                    ? "Manual review requested terminal completion without an exact cause."
                    : string.Join("; ", errors));
                return;
            }

            if (request.SchemaVersion == RuntimeRequest.SaveBackedSchemaVersion)
            {
                CompleteSaveBackedSafely(status, errors);
                return;
            }

            CompleteNoSaveSafely(status, errors);
        }

        private void CompleteNoSaveSafely(string status, IReadOnlyList<string> errors)
        {
            if (completionStarted)
            {
                return;
            }

            completionStarted = true;
            try
            {
                PublishRuntimeArtifactManifest();
                WriteJsonAtomic(resultPath, CreateNoSaveResult(status, errors));
                logger.Info("Runtime automation result committed: " + status);
            }
            catch (Exception exception)
            {
                logger.Exception("No-save runtime completion", exception);
                if (!File.Exists(resultPath))
                {
                    try
                    {
                        WriteJsonAtomic(resultPath, CreateNoSaveResult("FAIL", new[]
                        {
                            "Runtime completion failed: " + exception.GetType().FullName + ": " + exception.Message
                        }));
                    }
                    catch (Exception writeException)
                    {
                        logger.Exception("Emergency no-save runtime result", writeException);
                    }
                }
            }
            finally
            {
                completed = true;
                try { Application.Quit(); }
                catch (Exception exception) { logger.Exception("No-save runtime quit", exception); }
            }
        }

        private RuntimeGameResult CreateNoSaveResult(string status, IReadOnlyList<string> errors)
        {
            // The observation the decision was made from, so the evidence and the verdict
            // can never describe different states. A failure reached before the scenario
            // ran observes now rather than publishing defaults it never read.
            var smoke = smokeObservation ?? ObserveModLoadSmoke();
            // Leave the presence flag intact. A paused OWN reload can retain a finalized
            // identity. Reobserve terminal state synchronously with the final flags.
            if (OwnReload && RuntimeRequest.OwnTurns(request.RunId) && status == "PASS" &&
                smokeObservation == null && smoke.PairedActivationPresent == true &&
                Kingmaker.Game.Instance.IsPaused && Kingmaker.Game.Instance.Player.IsInCombat)
                OwnPairEnded("finishPair");
            var modAssembly = typeof(Main).Assembly;
            var gameAssembly = typeof(Kingmaker.Game).Assembly;
            var ummAssembly = typeof(UnityModManager).Assembly;
            var ummDirectory = Path.GetDirectoryName(ummAssembly.Location);
            var harmonyPath = Path.Combine(ummDirectory, "0Harmony12.dll");
            return new RuntimeGameResult
            {
                SchemaVersion = 1,
                StartupTrace = startupTrace.Capture(),
                EngineLogTail = engineLogTail.Capture(),
                RunId = request.RunId,
                Scenario = request.Scenario,
                Status = status,
                Branch = request.Branch,
                Commit = request.Commit,
                ProductVersion = request.ProductVersion,
                DllSha256 = ComputeSha256(modAssembly.Location),
                DllMvid = modAssembly.ManifestModule.ModuleVersionId.ToString(),
                TransactionToken = request.TransactionToken,
                StartedAtUtc = startedAt.ToString("o"),
                CompletedAtUtc = DateTimeOffset.UtcNow.ToString("o"),
                LoadedModId = loadedModId,
                GameVersion = Kingmaker.GameVersion.GetVersion(),
                GameAssemblySha256 = ComputeSha256(gameAssembly.Location),
                GameAssemblyMvid = gameAssembly.ManifestModule.ModuleVersionId.ToString(),
                UmmVersion = ummAssembly.GetName().Version.ToString(),
                UmmSha256 = ComputeSha256(ummAssembly.Location),
                Harmony12Version = File.Exists(harmonyPath) ? AssemblyName.GetAssemblyName(harmonyPath).Version.ToString() : null,
                Harmony12Sha256 = File.Exists(harmonyPath) ? ComputeSha256(harmonyPath) : null,
                RelationshipState = relationshipStateProvider(),
                MovementExperimentEnabled = movementExperimentProvider(),
                ExpectedModId = smoke.ExpectedModId,
                ExpectedProductVersion = smoke.ExpectedProductVersion,
                GamePresent = smoke.GamePresent,
                ShippedMovementExperimentEnabled = smoke.ShippedMovementExperimentEnabled,
                ShippedPairedActivationEnabled = smoke.ShippedPairedActivationEnabled,
                ShippedUnifiedMountedTurnEnabled = smoke.ShippedUnifiedMountedTurnEnabled,
                ShippedPairedCommandSchedulerEnabled = smoke.ShippedPairedCommandSchedulerEnabled,
                ShippedDiagnosticOverlayEnabled = smoke.ShippedDiagnosticOverlayEnabled,
                SettingsMutatedByScenario = smoke.SettingsMutatedByScenario,
                RelationshipTransitionInFlight = smoke.RelationshipTransitionInFlight,
                RegisteredRelationshipShellCount = smoke.RegisteredRelationshipShellCount,
                RelationshipProcessBindingCount = smoke.RelationshipProcessBindingCount,
                PoisonedExecutionContextCount = smoke.PoisonedExecutionContextCount,
                NativeCastRequestCount = smoke.NativeCastRequestCount,
                DispatchAcceptedCount = smoke.DispatchAcceptedCount,
                DispatchRejectedCount = smoke.DispatchRejectedCount,
                PairedActivationPresent = smoke.PairedActivationPresent,
                PairedPartnerContextPresent = smoke.PairedPartnerContextPresent,
                ManagedControlFactCount = smoke.ManagedControlFactCount,
                DuplicateControlFactCount = smoke.DuplicateControlFactCount,
                ManagedHotbarSlotCount = smoke.ManagedHotbarSlotCount,
                OverlayObjectPresent = smoke.OverlayObjectPresent,
                ControlServiceSerializationSuspended = smoke.ControlServiceSerializationSuspended,
                ProcessId = Process.GetCurrentProcess().Id,
                // The observation the verdict was made from (read again, defensively, only when it holds no mode).
                CurrentGameMode = smoke.CurrentGameMode ?? SafeCurrentGameMode(),
                LoadedAreaPresent = smoke.CurrentGameMode != null ? smoke.LoadedAreaPresent : SafeLoadedAreaPresent(),
                SaveRequestCount = saveRequestCount,
                LoadRequestCount = loadRequestCount,
                FrameCount = frameCount,
                ElapsedSeconds = elapsedSeconds,
                Errors = errors,
                CavalierPublication = IsCavalierPublicationScenario(request.Scenario) ? cavalierEvidence : null,
                CavalierIsolatedCreate = IsCavalierIsolatedCreateScenario(request.Scenario) ? createEvidence : null,
                CavalierIsolatedCold = IsCavalierIsolatedColdScenario(request.Scenario) ? coldEvidence : null
            };
        }

        // Read defensively: a fault in either read must not stop the result from being written.
        private static string SafeCurrentGameMode()
        {
            try { return Kingmaker.Game.Instance == null ? "Unavailable" : Kingmaker.Game.Instance.CurrentMode.ToString(); }
            catch (Exception exception) { return "Unreadable: " + exception.GetType().Name; }
        }

        private static bool SafeLoadedAreaPresent()
        {
            try { return Kingmaker.Game.Instance != null && Kingmaker.Game.Instance.CurrentlyLoadedArea != null; }
            catch (Exception) { return false; }
        }

        private bool IsChunk7NativeFamily => Chunk7StockMammothFixtureScenario.SupportsScenario(request.Scenario) || Chunk7SmallFixtureScenario.SupportsScenario(request.Scenario) || Chunk7AssistedColdInventoryScenario.SupportsScenario(request.Scenario) || Chunk7AssistedFixtureScenario.SupportsScenario(request.Scenario) || Chunk7AcquiredManualScenario.SupportsScenario(request.Scenario) || Chunk7ManualDerivedScenario.SupportsScenario(request.Scenario) || Chunk7ManualSeedScenario.SupportsScenario(request.Scenario) || Chunk7BootstrapInventoryScenario.SupportsScenario(request.Scenario) || Chunk7NativeBootstrapScenario.SupportsScenario(request.Scenario) || Chunk7ProgressionScenario.SupportsScenario(request.Scenario) || Chunk7SmallCalibrationScenario.SupportsScenario(request.Scenario) || Chunk7OrdinaryFieldScenario.SupportsScenario(request.Scenario) || Chunk7OrdinaryAcquisitionScenario.SupportsScenario(request.Scenario) || Chunk7WorldScenarioEngine.SupportsRequest(request) ||
            Chunk7PersistenceScenario.SupportsRequest(request) ||
            Chunk7CombatScenario.SupportsRequest(request);

        private void BeginChunk7Completion(string status, IReadOnlyList<string> errors)
        {
            if (chunk7CompletionStatus == null) chunk7CompletionStatus = status;
            if (status == "FAIL") chunk7CompletionStatus = "FAIL";
            var retained = new List<string>(chunk7CompletionErrors ?? new string[0]);
            foreach (var error in errors ?? new string[0]) if (!retained.Contains(error)) retained.Add(error);
            chunk7CompletionErrors = retained.ToArray();
            chunk7Completion.Request(runtimeClock.Elapsed.TotalSeconds);
        }
        private void RecordChunk7CleanupFailure(string error)
        {
            chunk7CompletionStatus = "FAIL";
            if (!scenarioEngineErrors.Contains(error))
            {
                scenarioEngineErrors.Add(error);
                logger.Info(error);
            }
        }
        private bool TrySettleChunk7Custody()
        {
            var loading = Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance;
            return chunk7Completion.Poll(runtimeClock.Elapsed.TotalSeconds,
                loading != null && (loading.IsLoadingInProcess || loading.QueuedNames.Any()),
                () => !NativePersistenceIsolation.HasPendingWrites && !persistence.AreaTransitionPending &&
                    persistence.DrainForTeardown(0) != OwnedWorkerTeardownVerdict.Refused &&
                    !persistence.HasActiveSaveScope && !persistence.HasSaveAdmissionFence,
                () =>
                {
                    if (worldPersistenceEngine == null) return true;
                    var engine = worldPersistenceEngine;
                    if (!engine.DrainForHost()) return false;
                    subscenarioResults = engine.Results;
                    CollectEngineErrors(engine.Errors, "Chunk 7 persistence");
                    engine.Dispose(); worldPersistenceEngine = null; return true;
                },
                () =>
                {
                    if (worldCombatEngine == null) return true;
                    var engine = worldCombatEngine;
                    if (!engine.DrainForHost()) return false;
                    subscenarioResults = engine.Results;
                    CollectEngineErrors(engine.Errors, "Chunk 7 combat");
                    engine.Dispose(); worldCombatEngine = null; return true;
                },
                () =>
                {
                    if (worldEngine != null)
                    {
                        var engine = worldEngine;
                        if (!engine.DrainForHost()) return false;
                        subscenarioResults = engine.Results;
                        CollectEngineErrors(engine.Errors, "Chunk 7 world");
                        engine.Dispose(); worldEngine = null;
                    }
                    return SettleChunk7World();
                }, RecordChunk7CleanupFailure,
                () =>
                {
                    if (smallFixtureEngine != null)
                    {
                        var smallFixture = smallFixtureEngine;
                        if (!smallFixture.DrainForHost()) return false;
                        subscenarioResults = smallFixture.Results;
                        CollectEngineErrors(smallFixture.Errors, "Chunk 7 F09 unmounted Small fixture");
                        smallFixture.Dispose(); smallFixtureEngine = null;
                    }
                    if (stockMammothFixtureEngine != null)
                    {
                        var stockFixture = stockMammothFixtureEngine;
                        if (!stockFixture.DrainForHost()) return false;
                        subscenarioResults = stockFixture.Results;
                        CollectEngineErrors(stockFixture.Errors, "Chunk 7 stock Mammoth fixture");
                        stockFixture.Dispose(); stockMammothFixtureEngine = null;
                    }
                    if (acquiredManualEngine != null)
                    {
                        var acquiredEngine = acquiredManualEngine;
                        if (!acquiredEngine.DrainForHost()) return false;
                        subscenarioResults = acquiredEngine.Results;
                        CollectEngineErrors(acquiredEngine.Errors, "Chunk 7 Acquired Manual derivative");
                        acquiredEngine.Dispose(); acquiredManualEngine = null;
                    }
                    if (manualDerivedEngine != null)
                    {
                        var derivedEngine = manualDerivedEngine;
                        if (!derivedEngine.DrainForHost()) return false;
                        subscenarioResults = derivedEngine.Results;
                        CollectEngineErrors(derivedEngine.Errors, "Chunk 7 Manual-derived acquisition");
                        derivedEngine.Dispose(); manualDerivedEngine = null;
                    }
                    if (manualSeedEngine != null)
                    {
                        var seedEngine = manualSeedEngine;
                        if (!seedEngine.DrainForHost()) return false;
                        subscenarioResults = seedEngine.Results;
                        CollectEngineErrors(seedEngine.Errors, "Chunk 7 native Manual seed");
                        seedEngine.Dispose(); manualSeedEngine = null;
                    }
                    if (assistedColdInventoryEngine != null)
                    {
                        var coldEngine = assistedColdInventoryEngine;
                        if (!coldEngine.DrainForHost()) return false;
                        subscenarioResults = coldEngine.Results;
                        CollectEngineErrors(coldEngine.Errors, "Chunk 7 assisted cold inventory");
                        coldEngine.Dispose(); assistedColdInventoryEngine = null;
                    }
                    if (bootstrapInventoryEngine != null)
                    {
                        var inventoryEngine = bootstrapInventoryEngine;
                        if (!inventoryEngine.DrainForHost()) return false;
                        subscenarioResults = inventoryEngine.Results;
                        CollectEngineErrors(inventoryEngine.Errors, "Chunk 7 bootstrap cold inventory");
                        inventoryEngine.Dispose(); bootstrapInventoryEngine = null;
                    }
                    if (assistedFixtureEngine != null)
                    {
                        var assisted = assistedFixtureEngine;
                        if (!assisted.DrainForHost()) return false;
                        subscenarioResults = assisted.Results;
                        CollectEngineErrors(assisted.Errors, "Chunk 7 assisted fixture");
                        assisted.Dispose(); assistedFixtureEngine = null;
                    }
                    if (nativeBootstrapEngine != null)
                    {
                        var bootstrapEngine = nativeBootstrapEngine;
                        if (!bootstrapEngine.DrainForHost()) return false;
                        subscenarioResults = bootstrapEngine.Results;
                        CollectEngineErrors(bootstrapEngine.Errors, "Chunk 7 native bootstrap");
                        bootstrapEngine.Dispose(); nativeBootstrapEngine = null;
                    }
                    if (smallCalibrationEngine != null)
                    {
                        var smallEngine = smallCalibrationEngine;
                        if (!smallEngine.DrainForHost()) return false;
                        subscenarioResults = smallEngine.Results;
                        CollectEngineErrors(smallEngine.Errors, "Chunk 7 compiled Small calibration");
                        smallEngine.Dispose(); smallCalibrationEngine = null;
                    }
                    if (progressionEngine != null)
                    {
                        var progressing = progressionEngine;
                        if (!progressing.DrainForHost()) return false;
                        subscenarioResults = progressing.Results;
                        CollectEngineErrors(progressing.Errors, "Chunk 7 native progression");
                        progressing.Dispose(); progressionEngine = null;
                    }
                    if (ordinaryFieldEngine != null)
                    {
                        var fieldEngine = ordinaryFieldEngine;
                        if (!fieldEngine.DrainForHost()) return false;
                        subscenarioResults = fieldEngine.Results;
                        CollectEngineErrors(fieldEngine.Errors, "Chunk 7 ordinary field admission");
                        fieldEngine.Dispose(); ordinaryFieldEngine = null;
                    }
                    if (ordinaryEngine == null) return true;
                    var engine = ordinaryEngine;
                    if (!engine.DrainForHost()) return false;
                    subscenarioResults = engine.Results;
                    CollectEngineErrors(engine.Errors, "Chunk 7 ordinary acquisition");
                    engine.Dispose(); ordinaryEngine = null; return true;
                });
        }
        private bool SettleChunk7World()
        {
            var world = relationship.World;
            if (world == null) throw new InvalidOperationException("Chunk 7 completion lost its native world owner.");
            if (world.SerializationBusy) return false;
            var errors = world.Visit(pair =>
            {
                pair.Combat.Cancel("Chunk 7 host final owner drain");
                if (!pair.Combat.HasActiveCommand && !pair.Combat.HasActiveGroundMovement && !pair.Combat.HasChargeOwnership &&
                    !nativeControls.HasUnsettledShellFor(pair.Relationship) &&
                    (pair.Relationship.State != RelationshipState.Unmounted || pair.Relationship.PairOwner != null))
                    pair.Relationship.Dismount(CleanupTrigger.Exception);
            });
            foreach (var error in errors) RecordChunk7CleanupFailure("Chunk 7 final pair cleanup: " + error);
            return errors.Length == 0 && !world.SerializationBusy && !world.UnifiedTurn.HasUnsettledPreparation &&
                !nativeControls.HasUnsettledRelationshipTransition && world.Pairs.All(pair =>
                    pair.Relationship.State == RelationshipState.Unmounted && pair.Relationship.PairOwner == null &&
                    pair.Relationship.Runtime.NoPreparedPairResidue && !pair.Combat.HasActiveCommand &&
                    !pair.Combat.HasActiveGroundMovement && !pair.Combat.HasChargeOwnership &&
                    !nativeControls.HasUnsettledShellFor(pair.Relationship));
        }
        private void DrainChunk7Completion()
        {
            if (!TrySettleChunk7Custody()) { TryQuitRetainedSixPairFailure(); return; }
            CompleteSaveBackedWhenIdle(chunk7CompletionStatus ?? "FAIL", chunk7CompletionErrors);
        }

        private void CompleteSaveBackedSafely(string status, IReadOnlyList<string> errors)
        {
            if (completionStarted)
            {
                return;
            }

            if (workingLoadObservation != null && !workingLoadObservation.Released)
            {
                BeginWorkingLoadCompletion(status, errors);
                DrainWorkingLoadCompletion();
                return;
            }

            if (IsChunk7NativeFamily)
            {
                BeginChunk7Completion(status, errors);
                DrainChunk7Completion();
                return;
            }
            if (saveBackedFailureDrain.IsLatched)
            {
                DrainSaveBackedFailure();
                return;
            }
            if (IsLoadingProcessActive())
            {
                RequestSaveBackedFailureDrain(status, errors);
                return;
            }

            CompleteSaveBackedWhenIdle(status, errors);
        }

        private void RequestSaveBackedFailureDrain(string requestedStatus, IReadOnlyList<string> errors)
        {
            if (!saveBackedFailureDrain.IsLatched)
            {
                var retainedErrors = new List<string>();
                if (errors != null)
                {
                    foreach (var error in errors)
                    {
                        if (!string.IsNullOrWhiteSpace(error))
                        {
                            retainedErrors.Add(error);
                        }
                    }
                }
                if (retainedErrors.Count == 0)
                {
                    retainedErrors.Add("Save-backed runtime requested " + requestedStatus + " completion while Kingmaker loading was active.");
                }
                retainedErrors.Add("Save-backed completion, cleanup, engine disposal, and process quit are deferred until the active Kingmaker loading pipeline stops.");
                saveBackedFailureErrors = retainedErrors.ToArray();
                saveBackedFailureDrain.Request(retainedErrors[0], IsLoadingProcessActive());
            }

            DrainSaveBackedFailure();
        }

        private void DrainSaveBackedFailure()
        {
            if (saveBackedFailureDrain.Observe(IsLoadingProcessActive()) == BoundaryFailureDrainState.DrainingActiveLoad)
            {
                return;
            }
            if (saveBackedFailureDrain.State != BoundaryFailureDrainState.ReadyToFinalize)
            {
                return;
            }

            var retainedErrors = saveBackedFailureErrors ?? (IReadOnlyList<string>)new[]
            {
                saveBackedFailureDrain.Failure ?? "Save-backed runtime failure drain did not retain an exact cause."
            };
            CompleteSaveBackedWhenIdle("FAIL", retainedErrors);
        }

        private void CompleteSaveBackedWhenIdle(string status, IReadOnlyList<string> errors)
        {
            if (completionStarted)
            {
                return;
            }
            if (IsLoadingProcessActive())
            {
                throw new InvalidOperationException("Save-backed runtime completion was invoked while Kingmaker loading was active.");
            }

            if (IsChunk7NativeFamily && !chunk7Completion.Settled)
            {
                BeginChunk7Completion(status, errors);
                DrainChunk7Completion();
                return;
            }
            completionStarted = true;
            try
            {
                CompleteSaveBackedCore(status, errors);
            }
            catch (Exception exception)
            {
                logger.Exception("Save-backed runtime completion", exception);
                if (!File.Exists(resultPath))
                {
                    TryWriteEmergencySaveBackedFailure(exception);
                }
            }
            finally
            {
                // Passive references must not outlive even a failed terminal read/publication.
                bootstrapDialogue?.Dispose();
                completed = true;
                try { Application.Quit(); }
                catch (Exception exception) { logger.Exception("Save-backed runtime quit", exception); }
            }
        }

        private static bool IsLoadingProcessActive()
        {
            var loading = Kingmaker.EntitySystem.Persistence.LoadingProcess.Instance;
            return loading != null && loading.IsLoadingInProcess;
        }

        private void CompleteSaveBackedCore(string status, IReadOnlyList<string> errors)
        {
            finalizeF1Timing?.Dispose();
            var finalErrors = errors == null ? new List<string>() : new List<string>(errors);
            FinalizeActiveScenarioEngines(finalErrors);
            // Chunk 7 reaches this method only after every native owner/worker has
            // settled. Keep its diagnostic movement available during that drain,
            // then shut down the host-owned setting before terminal observation.
            diagnosticSettings.EnableUnsafeMovementExperiment = false;
            if (!IsChunk7NativeFamily)
            {
                var cleanup = relationship.Dismount(Domain.CleanupTrigger.Exception);
                if (!cleanup.Succeeded || cleanup.MovementAuthorityResidual || cleanup.PresentationResidual ||
                    relationship.State != Domain.RelationshipState.Unmounted)
                {
                    finalErrors.Add("Final runtime cleanup retained mounted movement or presentation residue.");
                    status = "FAIL";
                }
            }

            var results = subscenarioResults;
            if (results == null || results.Count == 0)
            {
                var name = RuntimeRequest.IsMissionScenario(request.Scenario)
                    ? request.Scenario
                    : "observe-mount-diagnostic-availability";
                results = new[]
                {
                    new RuntimeSubscenarioResult
                    {
                        Name = name,
                        Status = "FAIL",
                        AssertionPassCount = 0,
                        AssertionFailCount = 1,
                        Errors = finalErrors.Count == 0
                            ? (IReadOnlyList<string>)new[] { "Save-backed runtime failed before producing a named result." }
                            : finalErrors
                    }
                };
            }

            var modAssembly = typeof(Main).Assembly;
            var gameAssembly = typeof(Kingmaker.Game).Assembly;
            var ummAssembly = typeof(UnityModManager).Assembly;
            var harmonyPath = Path.Combine(Path.GetDirectoryName(ummAssembly.Location), "0Harmony12.dll");
            var evidenceManifestSha256 = workingLoadObservation == null ? PublishRuntimeArtifactManifest() : null;
            var game = Kingmaker.Game.Instance;
            var terminalMovementExperimentEnabled = movementExperimentProvider();
            var terminalGameMode = game == null ? null : game.CurrentMode.ToString();
            var terminalLoadedAreaPresent = game != null && game.CurrentlyLoadedArea != null;
            var terminalBootstrapDialogue = bootstrapDialogue?.CaptureTerminal(game);
            if (IsChunk7NativeFamily && string.Equals(status, "PASS", StringComparison.Ordinal) &&
                (terminalMovementExperimentEnabled || !terminalLoadedAreaPresent || terminalGameMode != "Default"))
            {
                finalErrors.Add("Chunk 7 terminal boundary did not settle: movementExperimentEnabled=" +
                    terminalMovementExperimentEnabled + ", loadedAreaPresent=" + terminalLoadedAreaPresent +
                    ", currentGameMode=" + (terminalGameMode ?? "<no game>") + ". Native mode and story state are unchanged.");
                status = "FAIL";
            }

            if (finalErrors.Count != 0 && string.Equals(status, "PASS", StringComparison.Ordinal))
            {
                status = "FAIL";
            }

            if (string.Equals(status, "FAIL", StringComparison.Ordinal))
            {
                var hasFailedResult = false;
                for (var index = 0; index < results.Count; index++)
                {
                    if (!string.Equals(results[index].Status, "PASS", StringComparison.Ordinal))
                    {
                        hasFailedResult = true;
                        break;
                    }
                }
                if (!hasFailedResult)
                {
                    var first = results[0];
                    results = ReplaceFirstWithFailure(results, first, finalErrors.Count == 0
                        ? (IReadOnlyList<string>)new[] { "Runtime ended in FAIL without a prior failed named assertion." }
                        : finalErrors);
                }
            }

            var subscenarioPassCount = 0;
            var subscenarioFailCount = 0;
            var assertionPassCount = 0;
            var assertionFailCount = 0;
            foreach (var result in results)
            {
                if (string.Equals(result.Status, "PASS", StringComparison.Ordinal)) { subscenarioPassCount++; }
                else { subscenarioFailCount++; }
                assertionPassCount += result.AssertionPassCount;
                assertionFailCount += result.AssertionFailCount;
            }

            if (workingLoadObservation != null)
            {
                PublishWorkingObservation(status);
                evidenceManifestSha256 = PublishRuntimeArtifactManifest();
            }
            var resultPayload = new RuntimeGameResultV2
            {
                SchemaVersion = RuntimeRequest.SaveBackedSchemaVersion,
                StartupTrace = startupTrace.Capture(),
                EngineLogTail = engineLogTail.Capture(),
                RunId = request.RunId,
                Scenario = request.Scenario,
                Status = status,
                Branch = request.Branch,
                Commit = request.Commit,
                ProductVersion = request.ProductVersion,
                DllSha256 = ComputeSha256(modAssembly.Location),
                DllMvid = modAssembly.ManifestModule.ModuleVersionId.ToString(),
                TransactionToken = request.TransactionToken,
                StartedAtUtc = startedAt.ToString("o"),
                CompletedAtUtc = DateTimeOffset.UtcNow.ToString("o"),
                LoadedModId = loadedModId,
                GameVersion = Kingmaker.GameVersion.GetVersion(),
                GameAssemblySha256 = ComputeSha256(gameAssembly.Location),
                GameAssemblyMvid = gameAssembly.ManifestModule.ModuleVersionId.ToString(),
                UmmVersion = ummAssembly.GetName().Version.ToString(),
                UmmSha256 = ComputeSha256(ummAssembly.Location),
                Harmony12Version = File.Exists(harmonyPath) ? AssemblyName.GetAssemblyName(harmonyPath).Version.ToString() : null,
                Harmony12Sha256 = File.Exists(harmonyPath) ? ComputeSha256(harmonyPath) : null,
                RelationshipState = relationshipStateProvider(),
                MovementExperimentEnabled = terminalMovementExperimentEnabled,
                BootstrapDialogue = terminalBootstrapDialogue,
                ProcessId = Process.GetCurrentProcess().Id,
                CurrentGameMode = terminalGameMode,
                LoadedAreaPresent = terminalLoadedAreaPresent,
                SaveRequestCount = saveRequestCount,
                LoadRequestCount = loadRequestCount,
                FrameCount = frameCount,
                ElapsedSeconds = elapsedSeconds,
                Errors = finalErrors,
                Fixture = request.Fixture,
                FixtureIdentityVerified = fixtureIdentityVerified,
                BaselineLoadRequestCount = saveAuthorization.BaselineLoadRequestCount,
                WorkingLoadRequestCount = saveAuthorization.AuthorizedLoadCount,
                WorkingSaveRequestCount = saveAuthorization.AuthorizedWriteCount,
                SuppressedWorkingSaveRequestCount = saveAuthorization.SuppressedWorkingWriteCount,
                UnauthorizedLoadRequestCount = saveAuthorization.UnauthorizedLoadCount,
                UnauthorizedSaveRequestCount = saveAuthorization.UnauthorizedWriteCount,
                SubscenarioTotal = results.Count,
                SubscenarioPassCount = subscenarioPassCount,
                SubscenarioFailCount = subscenarioFailCount,
                AssertionPassCount = assertionPassCount,
                AssertionFailCount = assertionFailCount,
                EvidenceManifestSha256 = evidenceManifestSha256,
                SubscenarioResults = results
            };

            WriteJsonAtomic(resultPath, resultPayload);
            logger.Info("Runtime automation result committed: " + status);
        }

        private void FinalizeActiveScenarioEngines(List<string> finalErrors)
        {
            if (worldEngine != null && Chunk7WorldScenarioEngine.SupportsRequest(request) ||
                smallFixtureEngine != null || stockMammothFixtureEngine != null || progressionEngine != null || assistedColdInventoryEngine != null || bootstrapInventoryEngine != null || nativeBootstrapEngine != null || assistedFixtureEngine != null || smallCalibrationEngine != null || ordinaryFieldEngine != null || ordinaryEngine != null || worldPersistenceEngine != null || worldCombatEngine != null || IsChunk7NativeFamily && !chunk7Completion.Settled)
                throw new InvalidOperationException("A Chunk 7 native owner reached finalization before its cleanup gate settled.");
            if (worldEngine != null)
            {
                var engine = worldEngine; worldEngine = null;
                if (!engine.IsCompleted) finalErrors.Add("Chunk 7 world engine interrupted before terminal evidence.");
                try { engine.Dispose(); }
                catch (Exception exception) { finalErrors.Add("Chunk 7 world cleanup failed: " + exception); }
                if ((subscenarioResults == null || subscenarioResults.Count == 0) && engine.Results.Count != 0) subscenarioResults = engine.Results;
                CollectEngineErrors(engine.Errors, "Chunk 7 world");
            }
            if (mammothEngine != null)
            {
                var engine = mammothEngine; mammothEngine = null;
                if (!engine.IsCompleted) finalErrors.Add("Native Mammoth engine interrupted before its terminal result.");
                try { engine.Dispose(); }
                catch (Exception exception) { finalErrors.Add("Native Mammoth engine disposal failed: " + exception); }
                if ((subscenarioResults == null || subscenarioResults.Count == 0) && engine.Results.Count != 0) subscenarioResults = engine.Results;
                CollectEngineErrors(engine.Errors, "Native Mammoth");
            }
            if (horseCompanionEngine != null)
            {
                var engine = horseCompanionEngine;
                horseCompanionEngine = null;
                if (!engine.IsCompleted) { finalErrors.Add("Horse-companion engine was interrupted before completing its selected rows."); }
                if ((subscenarioResults == null || subscenarioResults.Count == 0) && engine.Results.Count != 0) { subscenarioResults = engine.Results; }
                CollectEngineErrors(engine.Errors, "Horse companion");
                try { engine.Dispose(); }
                catch (Exception exception) { finalErrors.Add("Horse-companion engine disposal failed: " + exception.GetType().Name + ": " + exception.Message); }
                CollectEngineErrors(engine.Errors, "Horse companion");
            }
            if (combatControlEngine != null)
            {
                var engine = combatControlEngine;
                combatControlEngine = null;
                if (!engine.IsCompleted) { finalErrors.Add("Combat-control engine was interrupted before completing its selected rows."); }
                if ((subscenarioResults == null || subscenarioResults.Count == 0) && engine.Results.Count != 0) { subscenarioResults = engine.Results; }
                CollectEngineErrors(engine.Errors, "Combat control");
                try { engine.Dispose(); }
                catch (Exception exception) { finalErrors.Add("Combat-control engine disposal failed: " + exception.GetType().Name + ": " + exception.Message); }
                CollectEngineErrors(engine.Errors, "Combat control");
            }
            if (combatEngine != null)
            {
                var engine = combatEngine;
                combatEngine = null;
                if (!engine.IsCompleted) { finalErrors.Add("Combat engine was interrupted before completing its selected rows."); }
                if ((subscenarioResults == null || subscenarioResults.Count == 0) && engine.Results.Count != 0) { subscenarioResults = engine.Results; }
                CollectEngineErrors(engine.Errors, "Combat");
                try { engine.Dispose(); }
                catch (Exception exception) { finalErrors.Add("Combat engine disposal failed: " + exception.GetType().Name + ": " + exception.Message); }
                CollectEngineErrors(engine.Errors, "Combat");
            }
            if (lifecycleEngine != null)
            {
                var engine = lifecycleEngine;
                lifecycleEngine = null;
                if (!engine.IsCompleted) { finalErrors.Add("Lifecycle engine was interrupted before completing its selected rows."); }
                if ((subscenarioResults == null || subscenarioResults.Count == 0) && engine.Results.Count != 0) { subscenarioResults = engine.Results; }
                CollectEngineErrors(engine.Errors, "Lifecycle");
                try { engine.Dispose(); }
                catch (Exception exception) { finalErrors.Add("Lifecycle engine disposal failed: " + exception.GetType().Name + ": " + exception.Message); }
                CollectEngineErrors(engine.Errors, "Lifecycle");
            }
            if (movementEngine != null)
            {
                var engine = movementEngine;
                movementEngine = null;
                if (!engine.IsCompleted) { finalErrors.Add("Movement engine was interrupted before completing its selected rows."); }
                if ((subscenarioResults == null || subscenarioResults.Count == 0) && engine.Results.Count != 0) { subscenarioResults = engine.Results; }
                CollectEngineErrors(engine.Errors, "Movement");
                try { engine.Dispose(); }
                catch (Exception exception) { finalErrors.Add("Movement engine disposal failed: " + exception.GetType().Name + ": " + exception.Message); }
                CollectEngineErrors(engine.Errors, "Movement");
            }
            if (boundaryEngine != null)
            {
                var engine = boundaryEngine;
                boundaryEngine = null;
                if (!engine.IsCompleted) { finalErrors.Add("Boundary engine was interrupted before completing its selected rows."); }
                if ((subscenarioResults == null || subscenarioResults.Count == 0) && engine.Results.Count != 0) { subscenarioResults = engine.Results; }
                CollectEngineErrors(engine.Errors, "Boundary");
                try { engine.Dispose(); }
                catch (Exception exception) { finalErrors.Add("Boundary engine disposal failed: " + exception.GetType().Name + ": " + exception.Message); }
                CollectEngineErrors(engine.Errors, "Boundary");
            }
            foreach (var engineError in scenarioEngineErrors)
            {
                if (!finalErrors.Contains(engineError)) { finalErrors.Add(engineError); }
            }
        }

        private void TryWriteEmergencySaveBackedFailure(Exception exception)
        {
            try
            {
                var modAssembly = typeof(Main).Assembly;
                var gameAssembly = typeof(Kingmaker.Game).Assembly;
                var ummAssembly = typeof(UnityModManager).Assembly;
                var harmonyPath = Path.Combine(Path.GetDirectoryName(ummAssembly.Location), "0Harmony12.dll");
                var now = DateTimeOffset.UtcNow;
                var failureText = "Runtime completion failed: " + exception.GetType().FullName + ": " + exception.Message;
                var failureName = RuntimeRequest.IsMissionScenario(request.Scenario)
                    ? request.Scenario
                    : "observe-mount-diagnostic-availability";
                var emergency = CreateBootstrapFailureV2(request, loadedModId, modAssembly, gameAssembly, ummAssembly,
                    harmonyPath, now, failureName, failureText);
                emergency.StartedAtUtc = startedAt.ToString("o");
                emergency.FrameCount = frameCount;
                emergency.ElapsedSeconds = elapsedSeconds;
                emergency.SaveRequestCount = saveRequestCount;
                emergency.LoadRequestCount = loadRequestCount;
                emergency.FixtureIdentityVerified = fixtureIdentityVerified;
                emergency.BaselineLoadRequestCount = saveAuthorization.BaselineLoadRequestCount;
                emergency.WorkingLoadRequestCount = saveAuthorization.AuthorizedLoadCount;
                emergency.WorkingSaveRequestCount = saveAuthorization.AuthorizedWriteCount;
                emergency.SuppressedWorkingSaveRequestCount = saveAuthorization.SuppressedWorkingWriteCount;
                emergency.UnauthorizedLoadRequestCount = saveAuthorization.UnauthorizedLoadCount;
                emergency.UnauthorizedSaveRequestCount = saveAuthorization.UnauthorizedWriteCount;
                emergency.EvidenceManifestSha256 = PublishRuntimeArtifactManifest();
                try { emergency.RelationshipState = relationshipStateProvider() ?? "Unavailable"; } catch { emergency.RelationshipState = "Unavailable"; }
                try { emergency.MovementExperimentEnabled = movementExperimentProvider(); } catch { emergency.MovementExperimentEnabled = false; }
                WriteJsonAtomic(resultPath, emergency);
            }
            catch (Exception writeException)
            {
                logger.Exception("Emergency save-backed runtime result", writeException);
            }
        }

        private static IReadOnlyList<RuntimeSubscenarioResult> ReplaceFirstWithFailure(
            IReadOnlyList<RuntimeSubscenarioResult> source,
            RuntimeSubscenarioResult first,
            IReadOnlyList<string> failureErrors)
        {
            var replaced = new List<RuntimeSubscenarioResult>(source.Count);
            replaced.Add(new RuntimeSubscenarioResult
            {
                Name = first.Name,
                Status = "FAIL",
                AssertionPassCount = first.AssertionPassCount,
                AssertionFailCount = Math.Max(1, first.AssertionFailCount),
                Errors = failureErrors
            });
            for (var index = 1; index < source.Count; index++)
            {
                replaced.Add(source[index]);
            }
            return replaced;
        }

        private static RuntimeGameResultV2 CreateBootstrapFailureV2(
            RuntimeRequest request,
            string loadedModId,
            Assembly modAssembly,
            Assembly gameAssembly,
            Assembly ummAssembly,
            string harmonyPath,
            DateTimeOffset now,
            string failureName,
            string failureText)
        {
            var failedSubscenario = new RuntimeSubscenarioResult
            {
                Name = failureName,
                Status = "FAIL",
                AssertionPassCount = 0,
                AssertionFailCount = 1,
                Errors = new[] { failureText }
            };
            var game = Kingmaker.Game.Instance;
            return new RuntimeGameResultV2
            {
                SchemaVersion = RuntimeRequest.SaveBackedSchemaVersion,
                RunId = request.RunId,
                Scenario = request.Scenario,
                Status = "FAIL",
                Branch = request.Branch,
                Commit = request.Commit,
                ProductVersion = request.ProductVersion,
                DllSha256 = ComputeSha256(modAssembly.Location),
                DllMvid = modAssembly.ManifestModule.ModuleVersionId.ToString(),
                TransactionToken = request.TransactionToken,
                StartedAtUtc = now.ToString("o"),
                CompletedAtUtc = now.ToString("o"),
                LoadedModId = loadedModId,
                GameVersion = Kingmaker.GameVersion.GetVersion(),
                GameAssemblySha256 = ComputeSha256(gameAssembly.Location),
                GameAssemblyMvid = gameAssembly.ManifestModule.ModuleVersionId.ToString(),
                UmmVersion = ummAssembly.GetName().Version.ToString(),
                UmmSha256 = ComputeSha256(ummAssembly.Location),
                Harmony12Version = File.Exists(harmonyPath) ? AssemblyName.GetAssemblyName(harmonyPath).Version.ToString() : "Unavailable",
                Harmony12Sha256 = File.Exists(harmonyPath) ? ComputeSha256(harmonyPath) : new string('0', 64),
                RelationshipState = "Unavailable",
                MovementExperimentEnabled = false,
                ProcessId = Process.GetCurrentProcess().Id,
                CurrentGameMode = game == null ? "Unavailable" : game.CurrentMode.ToString(),
                LoadedAreaPresent = game != null && game.CurrentlyLoadedArea != null,
                SaveRequestCount = 0,
                LoadRequestCount = 0,
                FrameCount = 0,
                ElapsedSeconds = 0.0d,
                Errors = new[] { failureText },
                Fixture = request.Fixture,
                FixtureIdentityVerified = false,
                BaselineLoadRequestCount = 0,
                WorkingLoadRequestCount = 0,
                WorkingSaveRequestCount = 0,
                SuppressedWorkingSaveRequestCount = 0,
                UnauthorizedLoadRequestCount = 0,
                UnauthorizedSaveRequestCount = 0,
                SubscenarioTotal = 1,
                SubscenarioPassCount = 0,
                SubscenarioFailCount = 1,
                AssertionPassCount = 0,
                AssertionFailCount = 1,
                EvidenceManifestSha256 = PublishRuntimeArtifactManifest(request),
                SubscenarioResults = new[] { failedSubscenario }
            };
        }

        // An update can fail in every frame of a wait; the result names each reason once.
        private static void AbortedOnce(List<string> failures, string reason) { if (!failures.Contains(reason)) failures.Add(reason); }

        private void TryCompleteFailure(Exception exception)
        {
            // A Cavalier publication run withdraws (and verifies the restoration) before its failure is committed.
            if (IsCavalierPublicationScenario(request.Scenario))
            {
                WithdrawCavalierPublicationOnAbort(exception);
                if (completed) return;
            }
            if (IsCavalierIsolatedColdScenario(request.Scenario) && !coldFinished)
            {
                AbortedOnce(coldFailures, "Cavalier isolated cold aborted: " + exception.GetType().Name + ": " + exception.Message);
                FinishCavalierIsolatedCold();
                // A plan's own cleanup may need more frames after the wait for saves: the finish alone ends such a run, not the fallback below.
                if (completed || OnlyFinish || DrainsSaves && !coldFinished) return;
            }
            if (IsCavalierIsolatedCreateScenario(request.Scenario) && !createFinished)
            {
                AbortedOnce(createFailures, "Cavalier isolated create aborted: " + exception.GetType().Name + ": " + exception.Message);
                FinishCavalierIsolatedCreate(CavalierClass);
                if (completed || OnlyFinish) return;
            }
            try
            {
                if (IsManualReview)
                {
                    FailManualReviewAndQuit(exception.GetType().FullName + ": " + exception.Message);
                    return;
                }
                Complete("FAIL", new[] { exception.GetType().FullName + ": " + exception.Message });
            }
            catch (Exception writeException)
            {
                logger.Exception("Runtime automation failure result", writeException);
            }
        }

        private static string FindSingleArgument(string[] arguments, string name)
        {
            string found = null;
            for (var index = 0; index < arguments.Length; index++)
            {
                if (!string.Equals(arguments[index], name, StringComparison.Ordinal))
                {
                    continue;
                }

                if (found != null || index + 1 >= arguments.Length || string.IsNullOrWhiteSpace(arguments[index + 1]))
                {
                    throw new InvalidOperationException(name + " command-line argument is missing or ambiguous.");
                }

                found = arguments[++index];
            }

            return found;
        }

        private static string ComputeSha256(string path)
        {
            using (var algorithm = SHA256.Create())
            using (var stream = File.OpenRead(path))
            {
                return BitConverter.ToString(algorithm.ComputeHash(stream)).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private static string ComputeSha256(byte[] bytes)
        {
            using (var algorithm = SHA256.Create())
            {
                return BitConverter.ToString(algorithm.ComputeHash(bytes)).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private string PublishRuntimeArtifactManifest()
        {
            return PublishRuntimeArtifactManifest(request);
        }

        private static string PublishRuntimeArtifactManifest(RuntimeRequest request)
        {
            RuntimeLoaderInventory.EnsureWritten(request);
            var manifestPath = Path.Combine(request.EvidenceRoot, "runtime-artifacts.json");
            var artifacts = new List<RuntimeArtifactRecord>();
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, RuntimeLoaderInventory.EvidenceFileName, RuntimeLoaderInventory.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, WorkingLoadDiagnosticSession.EvidenceFileName, WorkingLoadDiagnosticSession.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, WorkingLoadDiagnosticSession.PendingFileName, WorkingLoadDiagnosticSession.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7AssistedFixtureScenario.EvidenceFileName, Chunk7AssistedFixtureScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7AssistedFixtureScenario.PendingFileName, Chunk7AssistedFixtureScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7NativeBootstrapScenario.EvidenceFileName, Chunk7NativeBootstrapScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7NativeBootstrapScenario.PendingFileName, Chunk7NativeBootstrapScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7SmallFixtureScenario.EvidenceFileName, Chunk7SmallFixtureScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7SmallFixtureScenario.PendingFileName, Chunk7SmallFixtureScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7StockMammothFixtureScenario.EvidenceFileName, Chunk7StockMammothFixtureScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7StockMammothFixtureScenario.PendingFileName, Chunk7StockMammothFixtureScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7AcquiredManualScenario.EvidenceFileName, Chunk7AcquiredManualScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7AcquiredManualScenario.PendingFileName, Chunk7AcquiredManualScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7ManualDerivedScenario.EvidenceFileName, Chunk7ManualDerivedScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7ManualDerivedScenario.PendingFileName, Chunk7ManualDerivedScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7ManualDerivedScenario.CumulativeEvidenceFileName, Chunk7ManualDerivedScenario.CumulativeEvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7ManualDerivedScenario.CumulativePendingFileName, Chunk7ManualDerivedScenario.CumulativePendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7ManualSeedScenario.EvidenceFileName, Chunk7ManualSeedScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7ManualSeedScenario.PendingFileName, Chunk7ManualSeedScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7AssistedColdInventoryScenario.EvidenceFileName, Chunk7AssistedColdInventoryScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7AssistedColdInventoryScenario.PendingFileName, Chunk7AssistedColdInventoryScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7BootstrapInventoryScenario.EvidenceFileName, Chunk7BootstrapInventoryScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7BootstrapInventoryScenario.PendingFileName, Chunk7BootstrapInventoryScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7SmallCalibrationScenario.EvidenceFileName, Chunk7SmallCalibrationScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7SmallCalibrationScenario.PendingFileName, Chunk7SmallCalibrationScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7ProgressionScenario.EvidenceFileName, Chunk7ProgressionScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7ProgressionScenario.PendingFileName, Chunk7ProgressionScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7OrdinaryFieldScenario.EvidenceFileName, Chunk7OrdinaryFieldScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7OrdinaryFieldScenario.PendingFileName, Chunk7OrdinaryFieldScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7OrdinaryAcquisitionScenario.EvidenceFileName, Chunk7OrdinaryAcquisitionScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7OrdinaryAcquisitionScenario.PendingFileName, Chunk7OrdinaryAcquisitionScenario.PendingKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7WorldScenarioEngine.EvidenceFileName, Chunk7WorldScenarioEngine.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7MatchedPoolCollector.FileName, Chunk7MatchedPoolCollector.Kind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7PersistenceScenario.EvidenceFileName, Chunk7PersistenceScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, Chunk7CombatScenario.EvidenceFileName, Chunk7CombatScenario.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, "chunk7-realtime-evidence.json", "chunk7-realtime-evidence");
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, "chunk7-world-cleanup-pending.json", "chunk7-world-cleanup-pending");
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, "chunk7-persistence-cleanup-pending.json", "chunk7-persistence-cleanup-pending");
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, "chunk7-combat-cleanup-pending.json", "chunk7-combat-cleanup-pending");
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, "chunk7-native-life-evidence.json", "chunk7-native-life-evidence");
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, "lifecycle-scenario-evidence.jsonl", "scenario-evidence");
            AddRuntimeArtifactIfPresent(
                artifacts,
                request.EvidenceRoot,
                BoundaryScenarioEvidenceContract.EvidenceFileName,
                "boundary-evidence");
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, "persistence-observations.jsonl", "persistence-evidence");
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, "movement-telemetry.jsonl", "telemetry");
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, "movement-scenario-evidence.jsonl", "scenario-evidence");
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, "combat-scenario-evidence.jsonl", "combat-evidence");
            AddRuntimeArtifactIfPresent(
                artifacts,
                request.EvidenceRoot,
                HorseNativeAssetAuditService.EvidenceFileName,
                HorseNativeAssetAuditService.EvidenceKind);
            AddRuntimeArtifactIfPresent(
                artifacts,
                request.EvidenceRoot,
                HorseCompanionBlueprintRegistrationAuditService.EvidenceFileName,
                HorseCompanionBlueprintRegistrationAuditService.EvidenceKind);
            AddRuntimeArtifactIfPresent(
                artifacts,
                request.EvidenceRoot,
                HorseCompanionUnmountedScenarioEngine.EvidenceFileName,
                HorseCompanionUnmountedScenarioEngine.EvidenceKind);
            AddRuntimeArtifactIfPresent(
                artifacts,
                request.EvidenceRoot,
                HorseCompanionUnmountedScenarioEngine.MountedEvidenceFileName,
                HorseCompanionUnmountedScenarioEngine.MountedEvidenceKind);
            AddRuntimeArtifactIfPresent(
                artifacts,
                request.EvidenceRoot,
                HorseCompanionUnmountedScenarioEngine.NativeControlsEvidenceFileName,
                HorseCompanionUnmountedScenarioEngine.NativeControlsEvidenceKind);
            // The narrow Mount preamble writes its own evidence kind, so it needs its own
            // manifest record. Registering the leaf with the validators alone is not
            // enough: an evidence file the producer never records is rejected as an
            // unmanifested artifact after the run has already finished.
            AddRuntimeArtifactIfPresent(
                artifacts,
                request.EvidenceRoot,
                HorseCompanionUnmountedScenarioEngine.PreambleEvidenceFileName,
                HorseCompanionUnmountedScenarioEngine.PreambleEvidenceKind);
            AddRuntimeArtifactIfPresent(
                artifacts,
                request.EvidenceRoot,
                Phase3dHorseScenarioTranche.EvidenceFileName,
                Phase3dHorseScenarioTranche.EvidenceKind);
            AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot,
                Chunk6aMammothScenarioEngine.EvidenceFileName, Chunk6aMammothScenarioEngine.EvidenceKind);
            if (request.Scenario == RuntimeRequest.CavalierPlanScenario && RuntimeRequest.FrameRun(request.RunId))
                AddRuntimeArtifactIfPresent(artifacts, request.EvidenceRoot, FrameRecorder.EvidenceFileName, FrameRecorder.EvidenceKind);

            var visualRoot = Path.Combine(request.EvidenceRoot, "movement-visuals");
            if (Directory.Exists(visualRoot))
            {
                if ((File.GetAttributes(visualRoot) & FileAttributes.ReparsePoint) != 0)
                {
                    throw new InvalidOperationException("Movement visual evidence directory is a reparse point.");
                }
                foreach (var path in Directory.GetFiles(visualRoot).OrderBy(value => value, StringComparer.Ordinal))
                {
                    var leaf = Path.GetFileName(path);
                    if (!leaf.EndsWith(".png", StringComparison.Ordinal) ||
                        leaf.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                    {
                        throw new InvalidOperationException("Movement visual evidence contains a non-allowlisted file.");
                    }
                    AddRuntimeArtifact(artifacts, path, "movement-visuals/" + leaf, "screenshot");
                }
                if (Directory.GetDirectories(visualRoot).Length != 0)
                {
                    throw new InvalidOperationException("Movement visual evidence contains a nested directory.");
                }
            }

            var manifest = new RuntimeArtifactManifest
            {
                SchemaVersion = 1,
                RunId = request.RunId,
                Scenario = request.Scenario,
                CreatedAtUtc = DateTimeOffset.UtcNow.ToString("o"),
                Artifacts = artifacts
            };
            WriteJsonReplacingAtomic(manifestPath, manifest);
            return ComputeSha256(manifestPath);
        }

        private static void AddRuntimeArtifactIfPresent(List<RuntimeArtifactRecord> records, string root, string leaf, string kind)
        {
            var path = Path.Combine(root, leaf);
            if (File.Exists(path))
            {
                AddRuntimeArtifact(records, path, leaf, kind);
            }
        }

        private static void AddRuntimeArtifact(List<RuntimeArtifactRecord> records, string path, string relativePath, string kind)
        {
            var item = new FileInfo(path);
            if (!item.Exists || (item.Attributes & FileAttributes.ReparsePoint) != 0 || item.Length <= 0)
            {
                throw new InvalidOperationException("Runtime artifact is missing, empty, or a reparse point: " + relativePath + ".");
            }
            records.Add(new RuntimeArtifactRecord
            {
                RelativePath = relativePath,
                Kind = kind,
                Length = item.Length,
                Sha256 = ComputeSha256(item.FullName)
            });
        }

        // Manual review bootstrap failure record written by WriteJsonAtomic (JsonSettings). Public object fields in the original
        // anonymous member order serialize exactly as the former anonymous type did; Test-DiagnosticRecordShapes.ps1 pins both.
        private sealed class ManualVisualReviewFailureRecord
        {
            public object schemaVersion, evidenceKind, runId, scenario, status, transactionToken, failedAtUtc, processId, reason;
        }

        private static void WriteJsonAtomic(string path, object value)
        {
            if (File.Exists(path))
            {
                throw new InvalidOperationException("Runtime result path already exists.");
            }

            var directory = Path.GetDirectoryName(path);
            if (!Directory.Exists(directory))
            {
                throw new DirectoryNotFoundException("Runtime evidence directory is missing.");
            }

            var temporary = Path.Combine(directory, ".runtime-game-result." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(temporary, JsonConvert.SerializeObject(value, JsonSettings));
                File.Move(temporary, path);
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    File.Delete(temporary);
                }
            }
        }

        private static void WriteJsonReplacingAtomic(string path, object value)
        {
            var directory = Path.GetDirectoryName(path);
            if (!Directory.Exists(directory))
            {
                throw new DirectoryNotFoundException("Runtime evidence directory is missing.");
            }
            if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            {
                throw new InvalidOperationException("Runtime artifact manifest is a reparse point.");
            }

            var temporary = Path.Combine(directory, ".runtime-artifacts." + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                File.WriteAllText(temporary, JsonConvert.SerializeObject(value, JsonSettings));
                if (File.Exists(path))
                {
                    File.Replace(temporary, path, null, true);
                }
                else
                {
                    File.Move(temporary, path);
                }
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    File.Delete(temporary);
                }
            }
        }

        // This private write-only envelope uses fields for the same JSON. Test-DiagnosticRecordShapes
        // compares the original properties and every combination of conditional sections.
        private sealed class RuntimeGameResult
        {
            // Only the Cavalier publication scenarios carry it (the mod-load smoke's result is unchanged).
            public object CavalierPublication;
            public bool ShouldSerializeCavalierPublication() => CavalierPublication != null;
            public object CavalierIsolatedCreate;
            public bool ShouldSerializeCavalierIsolatedCreate() => CavalierIsolatedCreate != null;
            public object CavalierIsolatedCold;
            public bool ShouldSerializeCavalierIsolatedCold() => CavalierIsolatedCold != null;
            public object StartupTrace;
            public bool ShouldSerializeStartupTrace() => StartupTrace != null;
            public object EngineLogTail;
            public bool ShouldSerializeEngineLogTail() => EngineLogTail != null;
            public int SchemaVersion;
            public string RunId;
            public string Scenario;
            public string Status;
            public string Branch;
            public string Commit;
            public string ProductVersion;
            public string DllSha256;
            public string DllMvid;
            public string TransactionToken;
            public string StartedAtUtc;
            public string CompletedAtUtc;
            public string LoadedModId;
            public string GameVersion;
            public string GameAssemblySha256;
            public string GameAssemblyMvid;
            public string UmmVersion;
            public string UmmSha256;
            public string Harmony12Version;
            public string Harmony12Sha256;
            public string RelationshipState;
            public bool MovementExperimentEnabled;
            // The complete mod-load-smoke observation. The smoke changes nothing, so every
            // field here is a fact read from live state and published verbatim; a null is
            // "not observed" and is lawful only on a bootstrap failure, where the
            // composition root never finished building. ModLoadSmokePolicy.PublishedFields
            // pins this same set for the validator.
            public string ExpectedModId;
            public string ExpectedProductVersion;
            public bool GamePresent;
            public bool? ShippedMovementExperimentEnabled;
            public bool? ShippedPairedActivationEnabled;
            public bool? ShippedUnifiedMountedTurnEnabled;
            public bool? ShippedPairedCommandSchedulerEnabled;
            public bool? ShippedDiagnosticOverlayEnabled;
            public bool SettingsMutatedByScenario;
            public bool? RelationshipTransitionInFlight;
            public long? RegisteredRelationshipShellCount;
            public long? RelationshipProcessBindingCount;
            public long? PoisonedExecutionContextCount;
            public long? NativeCastRequestCount;
            public long? DispatchAcceptedCount;
            public long? DispatchRejectedCount;
            public bool? PairedActivationPresent;
            public bool? PairedPartnerContextPresent;
            public long? ManagedControlFactCount;
            public long? DuplicateControlFactCount;
            public long? ManagedHotbarSlotCount;
            public bool? OverlayObjectPresent;
            public bool? ControlServiceSerializationSuspended;
            public int ProcessId;
            public string CurrentGameMode;
            public bool LoadedAreaPresent;
            public int SaveRequestCount;
            public int LoadRequestCount;
            public int FrameCount;
            public double ElapsedSeconds;
            public IReadOnlyList<string> Errors;
        }

        private sealed class RuntimeGameResultV2
        {
            public object StartupTrace { get; set; }
            public bool ShouldSerializeStartupTrace() => StartupTrace != null;
            // The engine's own error channel while this request was active (UberLogger
            // warnings and errors); the shipped game forwards none of it to the player log.
            public object EngineLogTail { get; set; }
            public bool ShouldSerializeEngineLogTail() => EngineLogTail != null;
            public int SchemaVersion { get; set; }
            public string RunId { get; set; }
            public string Scenario { get; set; }
            public string Status { get; set; }
            public string Branch { get; set; }
            public string Commit { get; set; }
            public string ProductVersion { get; set; }
            public string DllSha256 { get; set; }
            public string DllMvid { get; set; }
            public string TransactionToken { get; set; }
            public string StartedAtUtc { get; set; }
            public string CompletedAtUtc { get; set; }
            public string LoadedModId { get; set; }
            public string GameVersion { get; set; }
            public string GameAssemblySha256 { get; set; }
            public string GameAssemblyMvid { get; set; }
            public string UmmVersion { get; set; }
            public string UmmSha256 { get; set; }
            public string Harmony12Version { get; set; }
            public string Harmony12Sha256 { get; set; }
            public string RelationshipState { get; set; }
            public bool MovementExperimentEnabled { get; set; }
            public object BootstrapDialogue { get; set; }
            public bool ShouldSerializeBootstrapDialogue() => BootstrapDialogue != null;
            public int ProcessId { get; set; }
            public string CurrentGameMode { get; set; }
            public bool LoadedAreaPresent { get; set; }
            public int SaveRequestCount { get; set; }
            public int LoadRequestCount { get; set; }
            public int FrameCount { get; set; }
            public double ElapsedSeconds { get; set; }
            public IReadOnlyList<string> Errors { get; set; }
            public RuntimeFixtureIdentity Fixture { get; set; }
            public bool FixtureIdentityVerified { get; set; }
            public int BaselineLoadRequestCount { get; set; }
            public int WorkingLoadRequestCount { get; set; }
            public int WorkingSaveRequestCount { get; set; }
            public int SuppressedWorkingSaveRequestCount { get; set; }
            public int UnauthorizedLoadRequestCount { get; set; }
            public int UnauthorizedSaveRequestCount { get; set; }
            public int SubscenarioTotal { get; set; }
            public int SubscenarioPassCount { get; set; }
            public int SubscenarioFailCount { get; set; }
            public int AssertionPassCount { get; set; }
            public int AssertionFailCount { get; set; }
            public string EvidenceManifestSha256 { get; set; }
            public IReadOnlyList<RuntimeSubscenarioResult> SubscenarioResults { get; set; }
        }

        private sealed class RuntimeArtifactManifest
        {
            public int SchemaVersion { get; set; }
            public string RunId { get; set; }
            public string Scenario { get; set; }
            public string CreatedAtUtc { get; set; }
            public IReadOnlyList<RuntimeArtifactRecord> Artifacts { get; set; }
        }

        private sealed class RuntimeArtifactRecord
        {
            public string RelativePath { get; set; }
            public string Kind { get; set; }
            public long Length { get; set; }
            public string Sha256 { get; set; }
        }
    }
}
