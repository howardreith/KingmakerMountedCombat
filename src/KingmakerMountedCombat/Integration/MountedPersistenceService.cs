using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using KingmakerMountedCombat.Diagnostics;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // Game-thread serialization/rehydration service. Archive metadata never owns
    // an actor, command, view or scheduler object across a world boundary.
    internal sealed partial class MountedPersistenceService
    {
        private readonly GameMountedRelationshipService relationship;
        private readonly NativeMountedControlService controls;
        private readonly MountedCombatController combat;
        private readonly DiagnosticSettings settings;
        private readonly IModLogger logger;
        private SaveScope activeSave;
        // A save whose wrapper was disposed early while its archive worker was
        // still able to commit. Its protections stay held until the worker
        // settles, so this is never null at the same time as a released scope.
        private SaveScope drainingSave;

        internal int DeferredSaveCancellationCount { get; private set; }
        internal int DrainedSaveCount { get; private set; }
        internal bool LastDrainedSaveCommitted { get; private set; }
        // False when a commit landed that was not this operation's: the outcome
        // is then reported as unconfirmed rather than as either success or an
        // unchanged previous archive.
        internal bool LastDrainedSaveOutcomeEstablished { get; private set; } = true;
        // Where the interrupted save actually landed. The commit replaces the
        // target archive in place and rebinds the path, so this is not the
        // prepared leaf name joined to the save root.
        internal string LastDrainedSavePath { get; private set; }
        internal bool SaveDraining => drainingSave != null;
        // The overlap guard reads this. A draining save must still own it, so a
        // second serialization cannot begin over a worker that can still commit.
        internal bool HasActiveSaveScope => activeSave != null;
        // The descriptor the running native save was requested with (null outside a save).
        internal SaveInfo ActiveSaveRequested => activeSave?.Requested;
        // Per-operation identity, so a test can prove THIS save's worker was
        // still running when interruption was requested rather than relying on a
        // cumulative count.
        internal string ActiveSaveLeaf => (activeSave ?? drainingSave)?.Prepared?.FileName;
        internal int ActiveSaveWorkerId
        {
            get { System.Threading.Tasks.Task task; ResolveWorker(activeSave ?? drainingSave, out task); return task == null ? -1 : task.Id; }
        }
        internal bool ActiveSaveWorkerRunning
        {
            get { System.Threading.Tasks.Task task; ResolveWorker(activeSave ?? drainingSave, out task); return task != null && !task.IsCompleted; }
        }
        // The RAW latch, with no resolution. A test uses this to prove an
        // interruption was requested while the worker was live but had not yet
        // been observed by the wrapper, which is the window a cached-null read
        // would have released.
        internal bool ActiveSaveWorkerCached => (activeSave ?? drainingSave)?.Worker != null;
        internal int TeardownDrainCount { get; private set; }
        internal bool LastTeardownDrainSettled { get; private set; } = true;
        // True only while an owned world replacement is actually in flight: this
        // service holds a load scope AND the engine reports the load running.
        // Cleanup here would tear down the pair across a world that is being
        // replaced underneath it. Once the engine finishes loading this goes
        // false even if presentation is still pending, because a disable then is
        // safe: Update refuses to present into a disabled mod.
        // The Instance null check is not redundant: this is read from the disable
        // and session-stop paths, which can run when the engine is already gone,
        // and an exception there would be caught as "cleanup retained residue"
        // and block the very teardown it is meant to protect.
        internal bool LoadInFlight =>
            restoreLoad != null && LoadingProcess.Instance != null && LoadingProcess.Instance.IsLoadingInProcess;
        internal bool ControlPlacementSettled => !presentationPending && !LoadInFlight;
        private long loadSequence;
        private LoadScope restoreLoad;
        private MountedSaveReadResult loaded;
        private string selectedCampaign;
        private bool presentationPending;
        private readonly Dictionary<string, UnitEntityData> restoredActors =
            new Dictionary<string, UnitEntityData>(StringComparer.Ordinal);

        private bool enabled;
        internal bool Enabled
        {
            get => enabled;
            set
            {
                enabled = value;
                // Disable can happen after native loading finishes but before the riders reattach.
                if (!value && restoreLoad != null) restoreLoad.RangedTravel = null;
            }
        }
        internal bool SaveSuspended => WorldRelationships.Any(r => r.SaveSerializationSuspended);
        internal bool FeedbackIsRoutine { get; private set; } = true;
        internal string Feedback { get; private set; } = "No mounted save has been loaded.";
        internal int SnapshotCount { get; private set; }
        // The ordinary completion record, per operation. Set only on the path
        // that saw this service's own wrapper end its native routine, its
        // archive worker settle without fault and its prepared descriptor read
        // complete (OperationState None, archive present), and recorded before
        // the scope is released. This is the ONLY completion fact for a
        // first-ever save: the installed worker (SerializeAndSaveThread
        // 0x0600802A) reaches the Clear/RenameFile replacement site KMC
        // transpiles only when an original archive is passed (IL_031C brfalse),
        // so a first-ever save writes its zip in place at the leaf PrepareSave
        // minted and records no replacement commit. A caller that must know
        // which archive its own request produced binds to this record by the
        // requested descriptor's identity, never by name.
        internal int CompletedSaveCount { get; private set; }
        internal NativeSaveCompletion LastCompletedSave { get; private set; }
        // Read-only diagnostic view of the exact active native operation. It
        // grants no save admission and cannot manufacture completion or a worker.
        internal void ObserveActiveSaveHeader(out object operation, out SaveInfo requested, out SaveInfo prepared)
        {
            var scope = activeSave;
            if (scope == null || !scope.Began || scope.Released || scope.Completed || scope.Requested == null ||
                scope.Prepared == null || scope.Routine == null || !ReferenceEquals(scope.World, Game.Instance?.Player))
                throw new InvalidOperationException("The native header has no exact active requested/prepared save scope.");
            operation = scope; requested = scope.Requested; prepared = scope.Prepared;
        }
        internal event Action SaveSnapshotStarting;
        internal event Action SaveSnapshotStaged;
        internal int SemanticRestoreCount { get; private set; }
        internal int PresentationRestoreCount { get; private set; }
        // A native load that throws after Game.DisposeState has already destroyed
        // the previous world leaves no completed world behind. Record that it
        // happened so a failed load can never be accounted as a finished one; the
        // native error itself is preserved and rethrown untouched.
        internal int NativeLoadFailureCount { get; private set; }
        internal string NativeLoadFailure { get; private set; }
        internal MountedSaveData LoadedData => loaded?.Data;
        // The current archive member (schema 3). The legacy DTO above is only the migrated
        // view of an older schema-1/2 member, so a current-format archive leaves it null.
        internal MountedArchiveData LoadedArchiveData => loadedArchive?.Data;

        internal MountedPersistenceService(GameMountedRelationshipService relationship,
            NativeMountedControlService controls, UnifiedMountedTurnCoordinator unifiedTurn,
            DiagnosticSettings settings, IModLogger logger, MountedCombatController combat)
        {
            this.relationship = relationship;
            this.controls = controls;
            // F2 CTRL-03: first placement waits for the selected load's own restored control bindings.
            if (controls != null) controls.PlacementSettled = () => ControlPlacementSettled;
            this.unifiedTurn = unifiedTurn;
            this.settings = settings;
            this.logger = logger;
            this.combat = combat ?? throw new ArgumentNullException(nameof(combat));
        }

        internal IEnumerator<object> WrapSaveRoutine(IEnumerator<object> routine, SaveInfo requestedSave)
        {
            var scope = new SaveScope { Requested = requestedSave, RequestedPath = requestedSave?.FolderName };
            scope.BeforeNativeStep = () =>
            {
                RequireChargeSaveBarrier(scope);
                // Until the snapshot is captured, a battle that begins still overtakes this save. Afterwards nothing does.
                if (scope.Json == null) scope.RequireOwnBattle?.Invoke();
            };
            scope.RecoverRefusedHeader = () =>
            {
                try { NativeRefusedSaveRecovery.Restore(Game.Instance?.SaveManager, scope.Requested, scope.Prepared); }
                catch (Exception error) { logger.Exception("A refused save could not be taken back out of the native save list", error); }
                // Isolated automation only: no worker will end this write, so its lease ends here.
                NativePersistenceIsolation.ObserveWorkerComplete(scope.Prepared);
            };
            var scoped = new ScopedEnumerator<object>(TrackNativeSave(routine, scope), () =>
            {
                if (activeSave != null) throw new InvalidOperationException("Overlapping native save enumerations.");
                // The operation starts here, after every earlier queued save has
                // finished, so this is where its commit bracket and the state of
                // its slot are taken.
                scope.Began = true;
                scope.CommitsAtStart = NativeMountedArchiveCommit.CommitCount;
                scope.PreviousExisted = !string.IsNullOrEmpty(scope.RequestedPath) &&
                    System.IO.File.Exists(scope.RequestedPath);
                activeSave = scope;
                ReportBegunSave(scope);
            }, () =>
            {
                scope.EnumerationRetired = true;
                // A native StopAll disposes this wrapper without the archive
                // worker having finished, and disposal never reaches the
                // completion path's wait. Releasing here would resume AI,
                // controls and serialization while the worker can still commit,
                // and would clear the overlap guard. Nothing can cancel a started
                // worker, so defer the release and let Update drain it; the
                // outcome is only reported once the worker settles.
                System.Threading.Tasks.Task pending;
                var settled = ResolveWorker(scope, out pending);
                if (ReferenceEquals(activeSave, scope) && !NativeSaveWorkerBoundary.CanReleaseScope(settled, pending))
                {
                    if (drainingSave == null)
                    {
                        drainingSave = scope;
                        DeferredSaveCancellationCount++;
                        HoldWorldForDrain();
                        NotifySaveStatus("This save is already writing and cannot be canceled; " +
                            "finishing it before mounted controls resume.");
                    }
                    return;
                }
                ReleaseSaveScope(scope);
            });
            var fault = diagnosticWait?.TryClaim(requestedSave) == true ? diagnosticWait : null;
            var operation = Enabled ? DeferNativeSave(scoped, fault, scope) : AdmitNativeSave(scoped);
            // The object handed to the native queue is the key a retired failure
            // comes back with, so its outcome is described from its own scope.
            ScopesByOperation.Add(operation, scope);
            return operation;
        }

        // Operation-keyed, never process-global: queued saves are wrapped long
        // before they run, and only the wrapper the native queue retires can say
        // which operation actually failed.
        private System.Runtime.CompilerServices.ConditionalWeakTable<object, SaveScope> scopesByOperation;
        private System.Runtime.CompilerServices.ConditionalWeakTable<object, SaveScope> ScopesByOperation =>
            scopesByOperation ?? (scopesByOperation = new System.Runtime.CompilerServices.ConditionalWeakTable<object, SaveScope>());

        // Saves whose archive was committed and whose later cleanup, descriptor
        // rebinding or notification then failed. They are reported as written,
        // not as failed, and are counted here rather than in FailedSaveCount.
        internal int CommittedThenFailedCount { get; private set; }

        // ---- Holding the world while an abandoned worker can still commit ----
        //
        // The worker serializes the LIVE Player, cross-scene state and loaded
        // area on its own thread. Static inspection settles who can abandon it:
        // LoadingProcess.StopAll has exactly two native callers,
        // Game.ResetToMainMenu (0x06000CDD) and Runner.ReportException
        // (0x06000E05). The first is deferred below so that in gameplay the save
        // is never abandoned at all. For an actual abandonment the engine's own
        // suspension ends with StopAll: entity execution stays off (the abandoned
        // iterator never reaches TurnOn) but the clock runs and input can still
        // queue commands into the graphs being written. So the world is held --
        // paused, with every unit command refused at UnitCommands -- until the
        // worker settles, and the user's prior pause state is then restored.
        // Pause is a counted, asynchronously switched game mode: Game.set_IsPaused
        // only requests StartMode/StopMode, both are queued while the game-mode
        // tick runs, DoStopMode pops only the mode on top, and IsModeActive is
        // m_ModesCount[Pause] > 0. StopAll ending the loading process also lets
        // the engine push its own post-load pause next to ours. So the hold is
        // judged and undone by DEPTH -- restore exactly the depth the user had,
        // one pop per frame until it is reached, bounded -- never by a single
        // same-frame IsPaused read.
        private static readonly System.Reflection.FieldInfo ModesCount =
            NativeCombatActorPersistence.Field(typeof(Game), "m_ModesCount", 0x040006AE, typeof(int[]));
        private bool drainPauseCaptured;
        private bool drainPausedBefore;
        private int drainPauseDepthBefore;
        private Player drainPauseWorld;
        private bool worldReleasePending;
        private int worldReleaseFrames;
        internal int WorldHoldDepthBefore => drainPauseDepthBefore;
        internal bool WorldHoldReleasePending => worldReleasePending;
        internal int WorldHoldReleasedCount { get; private set; }
        internal int WorldReleasePops { get; private set; }

        internal static int NativePauseDepth()
        {
            var game = Game.Instance;
            if (game == null) return 0;
            var counts = (int[])ModesCount.GetValue(game);
            var index = (int)Kingmaker.GameModes.GameModeType.Pause;
            return counts != null && index < counts.Length ? counts[index] : 0;
        }
        internal int ResetToMainMenuDeferredCount { get; private set; }
        internal bool ResetToMainMenuPending => resetPending;
        private bool resetPending;
        private string resetMessage;
        private Kingmaker.Blueprints.Area.BlueprintAreaPreset resetPreset;

        private void HoldWorldForDrain()
        {
            var game = Game.Instance;
            if (game == null || drainPauseCaptured) return;
            drainPauseCaptured = true;
            drainPauseWorld = game.Player;
            drainPausedBefore = game.IsPaused;
            drainPauseDepthBefore = NativePauseDepth();
            try { game.IsPaused = true; }
            catch (Exception exception) { logger.Exception("Drain could not pause the world", exception); }
        }

        // Begins the restore; ContinueWorldRelease finishes it over the following
        // frames, because a StopMode issued during the game-mode tick is queued
        // and because more than one Pause may be on the count.
        private void ReleaseWorldAfterDrain()
        {
            if (!drainPauseCaptured || worldReleasePending) return;
            worldReleasePending = true;
            worldReleaseFrames = 0;
            ContinueWorldRelease();
        }

        private void ContinueWorldRelease()
        {
            if (!worldReleasePending) return;
            var game = Game.Instance;
            // Restore the user's prior state only into the same world; a replaced
            // world has its own pause semantics.
            var sameWorld = game != null && ReferenceEquals(game.Player, drainPauseWorld);
            var depth = sameWorld ? NativePauseDepth() : drainPauseDepthBefore;
            if (!sameWorld || depth <= drainPauseDepthBefore || ++worldReleaseFrames > 30)
            {
                worldReleasePending = false;
                drainPauseCaptured = false;
                drainPauseWorld = null;
                WorldHoldReleasedCount++;
                if (sameWorld && depth > drainPauseDepthBefore)
                    logger.Warning("Drain could not restore the prior pause depth within its bound; the game remains paused.");
                return;
            }
            // One pop per frame: DoStopMode pops only the mode on top, and a
            // request made while the mode tick runs is applied next frame.
            if (game.CurrentMode != Kingmaker.GameModes.GameModeType.Pause) return;
            try { game.IsPaused = false; WorldReleasePops++; }
            catch (Exception exception) { logger.Exception("Drain could not restore the prior pause state", exception); }
        }

        // Prefix decision for Game.ResetToMainMenu: while an owned worker can
        // still commit, the reset is deferred -- not refused forever -- and
        // replayed by Update once the whole save has finished, so the save is
        // never abandoned mid-write in this flow. The arguments are the exact
        // ones the caller passed.
        internal bool DeferResetToMainMenu(string message, Kingmaker.Blueprints.Area.BlueprintAreaPreset preset)
        {
            if (activeSave == null && drainingSave == null && !AnyChargeFence && DrainWorldCharge("return-to-main-menu")) return false;
            resetPending = true;
            resetMessage = message;
            resetPreset = preset;
            ResetToMainMenuDeferredCount++;
            NotifySaveStatus("Finishing pending mounted cleanup and save work before leaving for the main menu.");
            return true;
        }

        private void ReplayDeferredResetIfSettled()
        {
            if (!resetPending || ActiveSaveWorkerRunning || activeSave != null || drainingSave != null ||
                AnyChargeFence || !DrainWorldCharge("deferred-return-to-main-menu")) return;
            resetPending = false;
            var message = resetMessage; var preset = resetPreset;
            resetMessage = null; resetPreset = null;
            var game = Game.Instance;
            if (game == null) return;
            try { game.ResetToMainMenu(message, preset); }
            catch (Exception exception) { logger.Exception("Deferred return to the main menu failed", exception); }
        }

        // Diagnostic only: an isolated run proves the deferral natively and then
        // keeps its world instead of letting the replay open the main menu.
        internal void DiscardDeferredResetForAutomation()
        {
            if (!NativePersistenceIsolation.IsIsolated)
                throw new InvalidOperationException("Discarding a deferred reset requires the isolated save authority.");
            resetPending = false; resetMessage = null; resetPreset = null;
        }

        // The single factual description shared by ordinary completion, an
        // abandoned operation that drained, and a commit whose cleanup failed.
        private NativeSaveOutcomeReport DescribeOutcome(SaveScope scope, string detail)
        {
            // An operation that never began its routine cannot have committed,
            // and the state of its slot now IS its previous state.
            System.Threading.Tasks.Task worker = null;
            var kind = !scope.Began
                ? NativeSaveCommitKind.NotWritten
                : scope.FirstWrite
                ? NativeSaveCommitOutcome.DecideFirstWrite(ResolveWorker(scope, out worker), worker, scope.Prepared?.FolderName,
                    scope.Prepared?.OperationState == SaveInfo.StateType.None, System.IO.File.Exists)
                : NativeSaveCommitOutcome.Decide(scope.CommitsAtStart, NativeMountedArchiveCommit.CommitCount,
                    NativeMountedArchiveCommit.LastCommittedDestination, scope.RequestedPath,
                    scope.Prepared?.FolderName, System.IO.File.Exists);
            var present = !string.IsNullOrEmpty(scope.RequestedPath) && System.IO.File.Exists(scope.RequestedPath);
            var previousExisted = scope.Began ? scope.PreviousExisted : present;
            return NativeSaveOutcomeReport.Describe(kind, previousExisted, present, detail);
        }

        internal NativeSaveOutcomeReport DescribeFailedOperation(object operation, Exception exception)
        {
            SaveScope scope;
            if (operation == null || !ScopesByOperation.TryGetValue(operation, out scope))
            {
                // Not an operation this service wrapped: nothing about its
                // archive is known, and nothing about it may be promised.
                return NativeSaveOutcomeReport.Describe(NativeSaveCommitKind.Unconfirmed, false, false, exception?.Message);
            }
            return DescribeOutcome(scope, exception?.Message);
        }

        private static IEnumerator<object> TrackNativeSave(IEnumerator<object> routine, SaveScope scope)
        {
            scope.Routine = routine;
            using (routine)
            {
                while (true)
                {
                    // Outside SaveRoutine's header block, before even ISaver.Clear. That block logs and rethrows.
                    try { scope.BeforeNativeStep?.Invoke(); }
                    catch (CompletedSaveFailureException) { scope.RecoverRefusedHeader?.Invoke(); throw; }
                    NativeSaveWorkerBoundary.RestoreCompletedPlayerReference(routine, scope.World, scope.PartyState);
                    // The step itself publishes the worker, so the cache is
                    // refreshed on BOTH sides of it. Reading only before MoveNext
                    // leaves a window where the worker exists but the cache is
                    // still null, and an early disposal in that window would
                    // treat "no cached task" as "no worker" and release.
                    CaptureWorker(routine, scope);
                    bool moved;
                    // The publishing store happens inside this step, so the latch
                    // is taken in a finally: a step that creates the worker and
                    // then throws must not leave ownership unobserved.
                    try { moved = routine.MoveNext(); }
                    catch (CompletedSaveFailureException)
                    {
                        // The header hook refused: nothing is serialized or turned off, and no worker exists.
                        if (scope.HeaderRefused) scope.RecoverRefusedHeader?.Invoke();
                        throw;
                    }
                    finally { CaptureWorker(routine, scope); }
                    if (!moved) break;
                    yield return routine.Current;
                }
            }
            if (scope.Json == null)
                throw new CompletedSaveFailureException("Native save ended before its snapshot; no completed write is reported.");
            // Native SaveRoutine can finish its TurnOn phase while the archive
            // worker is still committing. Keep completion/controls scoped until
            // the real worker has finished, rather than reporting that callback.
            var task = NativeSaveWorkerBoundary.TaskOf(routine);
            if (task == null) throw new InvalidOperationException("Native snapshot did not start its save worker.");
            while (!task.IsCompleted) yield return null;
            NativeSaveWorkerBoundary.RestoreCompletedPlayerReference(routine, scope.World, scope.PartyState);
            if (!ReferenceEquals(Game.Instance?.Player, scope.World))
                throw new InvalidOperationException("Native save world changed before completion.");
            if (task.IsFaulted || task.IsCanceled || scope.Prepared.OperationState != SaveInfo.StateType.None ||
                string.IsNullOrEmpty(scope.Prepared.FolderName) || !System.IO.File.Exists(scope.Prepared.FolderName))
                throw new CompletedSaveFailureException("The native archive worker did not commit the requested save.");
            // Established, and only here: the routine ended, the worker settled
            // without fault and the prepared descriptor reads complete with its
            // archive on disk. The scope's release records it for this operation.
            scope.Completed = true;
        }

        // Latching: once a worker has been seen it is never forgotten, so a later
        // unreadable routine cannot turn established ownership back into "none".
        private static void CaptureWorker(IEnumerator<object> routine, SaveScope scope)
        {
            if (scope.Worker != null) return;
            System.Threading.Tasks.Task worker;
            if (NativeSaveWorkerBoundary.TryReadWorker(routine, out worker) && worker != null)
                scope.Worker = worker;
        }

        // Resolved at the decision point, not trusted from the cache: the step
        // that publishes the worker may have run since the cache was last
        // refreshed, so a null cached task is never proof that no worker exists.
        // Reports whether the answer was actually established; an unreadable
        // routine yields false so the caller defers rather than releasing.
        private static bool ResolveWorker(SaveScope scope, out System.Threading.Tasks.Task worker)
        {
            worker = scope?.Worker;
            if (worker != null) return true;
            // No scope, or one whose enumeration never began, cannot own a
            // worker: that is established, not unknown. Only a read that fails
            // leaves the question open.
            if (scope?.Routine == null) return true;
            if (!NativeSaveWorkerBoundary.TryReadWorker(scope.Routine, out worker)) return false;
            if (worker != null) scope.Worker = worker;
            return true;
        }

        // Recorded once per completed operation, before the scope is released,
        // so a poll that sees no active scope also sees this record.
        private void RecordCompletedSave(SaveScope scope)
        {
            CompletedSaveCount++;
            LastCompletedSave = new NativeSaveCompletion(CompletedSaveCount, scope.Requested, scope.Prepared, scope.Prepared?.FolderName);
        }

        // Save/load repair diagnostic: the terminal success of one save operation. Emitted only AFTER the scope's
        // ownership was cleared, and isolated (review of PR #31, P2): the logger has no exception guard, and a
        // throw here before cleanup left the scope marked Released while activeSave and serialization suspension
        // stayed owned, so every later release returned early and saving and loading stayed blocked.
        private void ReportCompletedSave(SaveScope scope)
        {
            try
            {
                logger.Info("Mounted save completed: count=" + CompletedSaveCount + "; requested=" + (scope.Requested?.Name ?? "none") +
                    "; type=" + (scope.Requested?.Type.ToString() ?? "none") + "; archive=" + (System.IO.Path.GetFileName(scope.Prepared?.FolderName ?? "") ?? "") +
                    "; commitsDuringOperation=" + (NativeMountedArchiveCommit.CommitCount - scope.CommitsAtStart) + ".");
            }
            catch (Exception) { CompletedSaveReportFailureCount++; }
        }

        internal int CompletedSaveReportFailureCount { get; private set; }

        // Known issues S01 diagnostic: the first native step of one save operation, after this scope owns the save.
        // A request line with no begin line is an operation the native queue never started (or one this mod's deferral
        // is still holding, which reports itself); a begin line with no serialization or completion line is an
        // operation that started and did not reach the native header. Isolated like the completion report: a logger
        // that throws changes nothing about the operation.
        private void ReportBegunSave(SaveScope scope)
        {
            BegunSaveCount++;
            try
            {
                logger.Info("Mounted save began: count=" + BegunSaveCount + "; requested=" + (scope.Requested?.Name ?? "none") +
                    "; type=" + (scope.Requested?.Type.ToString() ?? "none") + "; slotExisted=" + scope.PreviousExisted + ".");
            }
            catch (Exception) { BegunSaveReportFailureCount++; }
        }

        internal int BegunSaveCount { get; private set; }
        internal int BegunSaveReportFailureCount { get; private set; }

        private void ReleaseSaveScope(SaveScope scope)
        {
            if (scope == null || scope.Released) return;
            var errors = new List<Exception>();
            // Each pair's AI lease is independently released exactly once; failed
            // releases retain their callback and the world fence for later retry.
            if (scope.RestoreAi != null)
                try { scope.RestoreAi(); scope.RestoreAi = null; } catch (Exception error) { errors.Add(error); }
            foreach (var restore in scope.RestoreAiOwners.ToArray())
                try { restore(); scope.RestoreAiOwners.Remove(restore); } catch (Exception error) { errors.Add(error); }
            if (scope.ControlsSuspended)
                try { controls.EndSaveSerializationScope(); scope.ControlsSuspended = false; } catch (Exception error) { errors.Add(error); }
            if (errors.Count == 0)
                try { ReleaseWorldSaveFence(scope); } catch (Exception error) { errors.Add(error); }
            if (errors.Count != 0)
            {
                releasingSave = scope;
                throw new AggregateException("Native save worker settled but mounted scope cleanup remains owned.", errors);
            }
            scope.Released = true;
            if (scope.Completed) RecordCompletedSave(scope);
            foreach (var owner in scope.Relationships ?? new GameMountedRelationshipService[0]) owner.SaveSerializationSuspended = false;
            if (scope.Relationships == null && relationship != null) relationship.SaveSerializationSuspended = false;
            if (ReferenceEquals(activeSave, scope)) activeSave = null;
            if (ReferenceEquals(drainingSave, scope)) drainingSave = null;
            if (ReferenceEquals(releasingSave, scope)) releasingSave = null;
            if (scope.Completed) ReportCompletedSave(scope);
        }

        // Teardown only. Disposal unpatches the archive-commit transpiler and
        // runs a full cleanup over the exact live graphs an owned worker is
        // serializing, and unlike the per-frame drain there is no later frame in
        // which to finish. Nothing can cancel a started worker, so wait for it —
        // bounded, so a stuck worker can never hang the game's own unload, and
        // reporting whether it actually settled rather than assuming it did.
        // The verdict must be CONSUMED by the caller: Refused means nothing was
        // released and nothing may be unpatched or cleaned up. A bounded wait
        // expiring is not evidence that cleanup is safe, and ownership that could
        // not be established never authorizes it. Logger-free on purpose, so the
        // decision is testable on a bare service; the caller reports.
        internal OwnedWorkerTeardownVerdict DrainForTeardown(int milliseconds)
        {
            var scope = activeSave ?? drainingSave;
            if (scope == null && (HasSaveAdmissionFence || AnyChargeFence)) return RefuseTeardown(null);
            // A native iterator paused before publishing its worker can still write on its next
            // frame. A settled worker also does not retire that iterator. Only its wrapper's
            // terminal/disposal callback establishes that it can never resume after unpatching.
            if (scope != null && scope.Began && !scope.EnumerationRetired) return RefuseTeardown(scope);
            System.Threading.Tasks.Task worker = null;
            var established = scope != null && ResolveWorker(scope, out worker);
            if (scope != null) TeardownDrainCount++;
            var verdict = OwnedWorkerTeardownPolicy.Decide(scope != null, established, worker,
                NativeSaveWorkerBoundary.WaitForWorkerSettlement, milliseconds);
            LastTeardownDrainSettled = verdict != OwnedWorkerTeardownVerdict.Refused;
            if (verdict == OwnedWorkerTeardownVerdict.Settled)
            {
                try { FinalizeSettledScope(scope); }
                catch { LastTeardownDrainSettled = false; return OwnedWorkerTeardownVerdict.Refused; }
            }
            return verdict;
        }

        private OwnedWorkerTeardownVerdict RefuseTeardown(SaveScope scope)
        {
            if (scope != null) TeardownDrainCount++;
            LastTeardownDrainSettled = false;
            return OwnedWorkerTeardownVerdict.Refused;
        }

        // KI03B4: asked before anything is taken away. A save that waits or stands in the queue has no worker to drain, and still needs the hooks.
        // One that is being written is refused and counted here as the drain itself would.
        internal bool RefusesTeardownForUnendedSave() =>
            NativeDeferredSave.HasOwned(LoadingProcess.Instance) && RefuseTeardown(activeSave ?? drainingSave) == OwnedWorkerTeardownVerdict.Refused;

        // The worker, if there was one, has settled, so nothing on another
        // thread reads the live graphs any more. Finalize exactly once whichever
        // scope owns the operation: a draining one reports its truthful outcome;
        // an active one that was never abandoned is released here, because
        // teardown leaves no later frame for its own end action, which then
        // finds the scope already released and does nothing.
        private void FinalizeSettledScope(SaveScope scope)
        {
            if (scope == null || scope.Released) return;
            if (ReferenceEquals(drainingSave, scope))
            {
                DrainAbandonedSave();
                if (!scope.Released) throw new InvalidOperationException("Drained save cleanup remains owned.");
                return;
            }
            ReleaseSaveScope(scope);
        }

        // Non-blocking: called once per frame so required completion work keeps
        // running while the abandoned worker finishes on its own thread.
        private void DrainAbandonedSave()
        {
            var scope = drainingSave;
            // Nothing is draining on an ordinary frame, and that is not the same
            // question as whether a scope owns a worker: resolving a null scope
            // legitimately answers "no worker", so this must return before that.
            if (scope == null) return;
            if (ReferenceEquals(releasingSave, scope)) { RetrySaveRelease(); return; }
            System.Threading.Tasks.Task worker;
            var established = ResolveWorker(scope, out worker);
            // A deferral taken while ownership was unknown resolves here: once it
            // is established that no worker was ever created, waiting can never
            // settle anything, so release instead of holding the scope forever.
            if (established && worker == null) { ReleaseSaveScope(scope); return; }
            if (worker == null || !worker.IsCompleted) return;
            // Whether the archive was written is decided at the actual commit
            // boundary, not inferred from the task. A worker that committed and
            // then faulted in cleanup, descriptor rebinding or notification has
            // still written the save, and a faulted task alone never establishes
            // that the previous archive is untouched.
            var landed = NativeMountedArchiveCommit.LastCommittedDestination;
            var report = DescribeOutcome(scope, null);
            var committed = report.Kind == NativeSaveCommitKind.Committed;
            var outcomeEstablished = report.Kind != NativeSaveCommitKind.Unconfirmed;
            try
            {
                // The worker temporarily clears this reference; the completion
                // path restores it, and an abandoned one must do the same.
                if (scope.Routine != null)
                    NativeSaveWorkerBoundary.RestoreCompletedPlayerReference(scope.Routine, scope.World, scope.PartyState);
            }
            catch (Exception exception) { logger.Exception("Abandoned save could not restore its native world reference", exception); }
            DrainedSaveCount++;
            LastDrainedSaveCommitted = committed;
            LastDrainedSaveOutcomeEstablished = outcomeEstablished;
            // Where the save actually landed, which the commit boundary knows and
            // the prepared leaf does not: the commit replaces its target in place
            // and rebinds the path.
            // A first write has no replacement: it stays at its own leaf.
            LastDrainedSavePath = !committed ? null : scope.FirstWrite ? scope.Prepared.FolderName : landed;
            if (report.CountsAsFailed) FailedSaveCount++;
            try
            {
                ReleaseSaveScope(scope);
                ReleaseWorldAfterDrain();
            }
            finally
            {
                // Same factual report as the ordinary completion path; only the
                // prefix says this one was interrupted. Said once, here, also when
                // the release failed: its retry has no outcome left to tell.
                NotifySaveStatus("Interrupted save: " + report.Message);
            }
        }

        internal void ObservePreparedSave(SaveInfo save)
        {
            if (activeSave == null) return;
            if (activeSave.Prepared != null)
                throw new InvalidOperationException("A native save enumeration allocated two descriptors.");
            activeSave.Prepared = save;
            // The same step in which the native routine has just asked the same question (isNewSave), and its own condition.
            activeSave.FirstWrite = activeSave.Requested != null && !activeSave.Requested.IsActuallySaved;
        }

        // A management save or departure can precede the first Default frame. Seed only the
        // placement records, once per completed load, before either boundary observes the bar.
        private void EnsureLoadedPlacement(Player world)
        {
            var scope = restoreLoad;
            if (!Enabled || !presentationPending || scope == null || scope.PlacementSeeded ||
                scope.Sequence != loadSequence || !scope.World.CanPresent(world)) return;
            var archive = RestorableArchive;
            if (archive == null || archive.CampaignId != selectedCampaign) return;
            scope.PlacementSeeded = controls.SeedLoadedPlacement(archive, world.GameId, Game.Instance.CurrentlyLoadedArea?.AssetGuidThreadSafe);
        }

        internal void BeforeNativeHeader(ISaver saver, string name)
        {
            var scope = activeSave;
            if (scope == null || name != "header" || !ReferenceEquals(scope.Prepared?.Saver, saver)) return;
            if (scope.Json != null) throw new InvalidOperationException("A native save crossed the snapshot barrier twice.");
            // Native SaveRoutine rethrows from its header block, and the loading queue answers an unknown failure by dropping
            // every queued operation and returning to the main menu. Nothing has been written, serialized or turned off yet,
            // so any failure here refuses only this save (CompletedSaveFailureException, NativeDeferredSave).
            try { CaptureNativeHeader(scope, saver); }
            catch (Exception error)
            {
                scope.HeaderRefused = true;
                if (error is CompletedSaveFailureException) throw;
                try { logger.Exception("Mounted Combat could not prepare its part of a save", error); } catch { }
                throw new CompletedSaveFailureException("Save was not written: Mounted Combat could not prepare its part of it. " + error.Message);
            }
        }

        private void CaptureNativeHeader(SaveScope scope, ISaver saver)
        {
            RequireChargeSaveBarrier(scope);
            // This call is in SaveRoutine's game-thread header block, before
            // TurnOff/PreSave or any entity serialization worker is started.
            scope.World = Game.Instance.Player;
            scope.PartyState = scope.World.CrossSceneState;
            EnsureLoadedPlacement(scope.World);
            SaveSnapshotStarting?.Invoke();
            RequireChargeSaveBarrier(scope);
            PinWorldSaveScope(scope);
            // A preserved unknown archive never gets history from the current world.
            MountedArchiveData captured = null;
            scope.Json = ArchiveNativeEnabled
                ? NativeMountedSaveFormat.CaptureOrPreserve(loadedArchive, () => captured = CaptureArchive())
                : NativeMountedSaveFormat.CaptureOrPreserve(loaded, Capture);
            var travel = CaptureRangedTravel(captured, scope.Json);
            scope.ControlsSuspended = true;
            // Every owner pinned at the header remains suspended until this exact worker settles.
            if (!controls.BeginSaveSerializationScope())
                throw new InvalidOperationException("Mounted controls could not enter native serialization scope.");
            SuspendWorldSaveAi(scope);
            NativeMountedSaveStorage.Stage(saver, scope.Json);
            if (travel != null) NativeMountedSaveStorage.StageRangedTravel(saver, travel);
            // Review finding 2: suspended mounted intent is captured at the same barrier, in its own member.
            var retainedRecord = CaptureRetainedIntentRecord();
            if (retainedRecord != null) NativeMountedSaveStorage.StageRetainedIntent(saver, retainedRecord);
            SnapshotCount++;
            SaveSnapshotStaged?.Invoke();
            try { logger.Info("Mounted immutable snapshot staged at native header barrier; capture=" + SnapshotCount + "."); } catch { }
        }

        private MountedSaveData Capture()
        {
            var game = Game.Instance;
            if (game?.Player == null || game.CurrentlyLoadedArea == null)
                throw new InvalidOperationException("No native world exists at the mounted save barrier.");
            var mounted = Enabled && relationship.State == RelationshipState.Mounted;
            if (mounted && (!settings.EnablePairedActivation || settings.EnableUnifiedMountedTurn || settings.EnablePairedCommandScheduler))
                throw new InvalidOperationException("Mounted saving requires the qualified paired policy.");
            var combat = Enabled && game.Player.IsInCombat ? CaptureCombat() : null;
            return new MountedSaveData
            {
                SchemaVersion = NativeMountedSaveFormat.WriterSchema,
                CampaignId = game.Player.GameId,
                AreaId = game.CurrentlyLoadedArea.AssetGuidThreadSafe,
                GameTimeTicks = game.TimeController.GameTime.Ticks,
                Policy = MountedSaveData.PairedPolicy,
                RulesId = MountedSaveData.Rules,
                Mounted = mounted,
                ProfileId = mounted ? relationship.Runtime.MountProfileId : null,
                Rider = mounted ? CaptureActor(relationship.Rider) : null,
                Mount = mounted ? CaptureActor(relationship.Mount) : null,
                Slots = controls.CapturePersistentSlots(true),
                Combat = combat
            };
        }

        internal static SavedNativeActor CaptureActor(UnitEntityData unit)
        {
            var state = unit.CombatState;
            return new SavedNativeActor
            {
                Id = unit.UniqueId,
                Standard = state.Cooldown.StandardAction,
                Move = state.Cooldown.MoveAction,
                Swift = state.Cooldown.SwiftAction,
                Initiative = state.Cooldown.Initiative,
                Reaction = state.Cooldown.AttackOfOpportunity,
                ReactionsRemaining = state.AttackOfOpportunityCount,
                LastSurpriseTicks = state.LastSurpriseActionTime.Ticks
            };
        }

        internal IEnumerator<object> WrapLoadRoutine(IEnumerator<object> routine, SaveInfo save)
        {
            CancelAreaTransition();
            var scope = new LoadScope { Sequence = ++loadSequence };
            // Queueing B invalidates unfinished restoration of A immediately.
            // A completed world's save semantics remain valid until B actually
            // starts; disposing an unstarted iterator cannot erase that world.
            if (restoreLoad != null && (!restoreLoad.World.NativeCompleted || presentationPending))
            {
                FenceAbandonedCombat();
                restoreLoad.World.Close();
                restoreLoad = null;
                presentationPending = false;
                restoredActors.Clear();
                loaded = null;
                ClearArchiveRestoration();
            }
            return new ScopedEnumerator<object>(TrackNativeLoad(routine, scope), () =>
            {
                if (scope.Sequence != loadSequence) return;
                restoreLoad?.World.Close();
                presentationPending = false;
                restoredActors.Clear();
                loaded = null;
                ClearArchiveRestoration();
                restoreLoad = scope;
                scope.World.Begin(Game.Instance?.Player);
                BeginLoadHousekeeping();
                controls?.BeginSelectedLoad(scope);
                relationship?.World?.Presentation?.ReleaseAtWorldBoundary("load");
                SelectLoad(save);
            }, () =>
            {
                // A superseded scope still releases its own control fence (a newer started scope owns its own; an
                // unstarted one armed none), so the continuing world never stays fenced.
                if (scope.Sequence != loadSequence) { controls?.AbandonLoadedWorld(scope); scope.World.Close(); return; }
                if (!scope.World.NativeCompleted)
                {
                    FenceAbandonedCombat();
                    controls?.AbandonLoadedWorld(scope);
                    scope.World.Close();
                    presentationPending = false;
                    restoredActors.Clear();
                    loaded = null;
                ClearArchiveRestoration();
                    if (combatRestoreFailure == null)
                        Report("Native load was canceled or failed; unfinished mounted restoration discarded.");
                }
            });
        }

        private IEnumerator<object> TrackNativeLoad(IEnumerator<object> routine, LoadScope scope)
        {
            using (routine)
            {
                while (true)
                {
                    bool moved;
                    // Only the native step is guarded, and the original exception
                    // is rethrown unchanged: observing a failure must not alter
                    // it, swallow it, or let the scope complete.
                    try { moved = routine.MoveNext(); }
                    catch (Exception exception) { ObserveNativeLoadFailure(exception); throw; }
                    if (!moved) break;
                    yield return routine.Current;
                }
            }
            // A failing native Dispose cannot turn an abandoned load into a
            // completed presentation scope.
            if (scope.Sequence == loadSequence) scope.World.Complete(Game.Instance?.Player);
        }

        internal void ObserveNativeLoadFailure(Exception exception)
        {
            NativeLoadFailureCount++;
            NativeLoadFailure = exception.GetType().Name + ": " + exception.Message;
            logger.Exception("Native load failed after the previous world was disposed", exception);
        }

        private void SelectLoad(SaveInfo save)
        {
            selectedCampaign = save.GameId;
            SelectRetainedIntentRecord(save);
            if (ArchiveNativeEnabled)
            {
                loadedArchive = NativeMountedSaveStorage.ReadArchive(save.Saver);
                if (NativeMountedSaveFormat.CanRestore(loadedArchive) &&
                    (loadedArchive.Data.CampaignId != save.GameId || loadedArchive.Data.AreaId != save.Area?.AssetGuidThreadSafe))
                    loadedArchive = new MountedArchiveReadResult { Kind = MountedSaveReadKind.Invalid,
                        OriginalJson = loadedArchive.OriginalJson,
                        Feedback = "Mounted metadata campaign/area differs from the selected native archive." };
                loaded = new MountedSaveReadResult(loadedArchive.Kind, loadedArchive.HistoricalData,
                    loadedArchive.OriginalJson, loadedArchive.Feedback, loadedArchive.SourceSchema);
                presentationPending = NativeMountedSaveFormat.CanRestore(loadedArchive);
                if (presentationPending && loadedArchive.SourceSchema == MountedArchiveData.Schema &&
                    loadedArchive.Data.Combat?.TurnBased == false)
                {
                    try
                    {
                        restoreLoad.RangedTravel = MountedRangedTravelRecord.Decode(loadedArchive.Data,
                            loadedArchive.OriginalJson, NativeMountedSaveStorage.ReadRangedTravel(save.Saver));
                    }
                    catch (Exception error)
                    {
                        new MountedBoundedFaultReport().Report(logger.Exception, "Ignoring unreadable optional mounted movement history", error);
                    }
                }
                FeedbackIsRoutine = false;
                Feedback = loadedArchive.Feedback ?? "Mounted world selected; awaiting all native entities.";
                logger.Info(Feedback);
                return;
            }
            loaded = NativeMountedSaveStorage.Read(save.Saver);
            if (NativeMountedSaveFormat.CanRestore(loaded) &&
                (loaded.Data.CampaignId != save.GameId || loaded.Data.AreaId != save.Area?.AssetGuidThreadSafe))
                loaded = new MountedSaveReadResult(MountedSaveReadKind.Invalid, null, loaded.OriginalJson,
                    "Mounted metadata campaign/area differs from the selected native archive.");
            presentationPending = NativeMountedSaveFormat.CanRestore(loaded);
            FeedbackIsRoutine = false;
            Feedback = loaded.Feedback ?? "Mounted save selected; awaiting native entities.";
            logger.Info(Feedback);
        }

        internal void RestoreActorAfterPostLoad(UnitEntityData unit)
        {
            if (ArchiveNativeEnabled) { RestoreArchiveActorAfterPostLoad(unit); return; }
            var data = NativeMountedSaveFormat.CanRestore(loaded) ? loaded.Data : null;
            if (!Enabled || data == null || (!data.Mounted && data.Combat == null) || unit == null || restoreLoad == null ||
                restoreLoad.Sequence != loadSequence || !restoreLoad.World.TryBind(Game.Instance?.Player)) return;
            // SaveManager publishes GameId only AFTER PlayerState.PostLoad. The
            // selected archive/header and newly deserialized world own this phase;
            // the published campaign is checked before presentation/admission.
            var combatActor = data.Combat?.Actors.SingleOrDefault(a => a.Native.Id == unit.UniqueId);
            var saved = combatActor?.Native ?? (unit.UniqueId == data.Rider?.Id ? data.Rider :
                unit.UniqueId == data.Mount?.Id ? data.Mount : null);
            if (saved == null) return;
            if (restoredActors.TryGetValue(unit.UniqueId, out var prior))
            {
                if (!ReferenceEquals(prior, unit))
                    throw new InvalidOperationException("Loaded mounted actor ID is not unique.");
                return;
            }
            if (combatActor != null)
            {
                try { NativeCombatActorPersistence.RestoreActor(unit, combatActor, data.GameTimeTicks); }
                catch (System.IO.InvalidDataException exception)
                {
                    // Installed semantic validation precedes JoinCombat/Prepare.
                    // Preserve independently valid expenditure without accepting
                    // an unknown AI action or granting native participation.
                    NativeCombatActorPersistence.RestoreDebt(unit, saved);
                    BlockCombatRestoration("An actor's saved semantic references are incompatible: " + exception.Message);
                }
            }
            else NativeCombatActorPersistence.RestoreDebt(unit, saved);
            restoredActors.Add(unit.UniqueId, unit);
            SemanticRestoreCount++;
            logger.Info("Mounted native actor current debt restored after PostLoad: " + unit.UniqueId + ".");
        }

        internal void Update()
        {
            RetrySaveRelease();
            DrainAbandonedSave();
            ReplayDeferredResetIfSettled();
            ContinueWorldRelease();
            CompleteAreaTransitionIfReady();
            ObserveMechanicsReloadLoader();
            try { ObserveScenePlacements(); }
            catch (Exception error) { logger.Exception("Scene placement observation failed", error); }
            TryRestoreRetainedIntent();
            TryRestoreCombat();
            if (CombatSemanticRestorationPending) return;
            if (!Enabled || !presentationPending || SaveSuspended || restoreLoad == null ||
                !restoreLoad.World.CanPresent(Game.Instance?.Player) ||
                Game.Instance?.CurrentlyLoadedArea == null || LoadingProcess.Instance.IsLoadingInProcess) return;
            var game = Game.Instance;
            if (game.CurrentMode != Kingmaker.GameModes.GameModeType.Default) return;
            if (ArchiveNativeEnabled)
            {
                var archive = RestorableArchive;
                if (archive == null || game.Player.GameId != selectedCampaign || game.Player.GameId != archive.CampaignId ||
                    game.CurrentlyLoadedArea.AssetGuidThreadSafe != archive.AreaId)
                { BlockCombatRestoration("Loaded world changed before all-pair presentation."); return; }
                try
                {
                    if (!RestoreArchivePresentation()) return;
                    presentationPending = false; restoreLoad.World.Close();
                }
                catch (Exception error) { BlockCombatRestoration("All-pair presentation failed: " + error.Message); }
                return;
            }
            presentationPending = false;
            restoreLoad.World.Close();
            var data = loaded.Data;
            if (game.Player.GameId != selectedCampaign || game.Player.GameId != data.CampaignId ||
                game.CurrentlyLoadedArea.AssetGuidThreadSafe != data.AreaId)
            {
                Report("Loaded world changed before mounted restoration; source metadata remains intact.");
                return;
            }
            if (!data.Mounted)
            {
                controls.RestorePersistentSlots(data.Slots, true);
                Report("Native unmounted save restored without inventing a pair.", true);
                return;
            }
            var riders = game.State.Units.Where(u => u.UniqueId == data.Rider.Id).ToArray();
            var mounts = game.State.Units.Where(u => u.UniqueId == data.Mount.Id).ToArray();
            if (riders.Length != 1 || mounts.Length != 1 ||
                !restoredActors.TryGetValue(data.Rider.Id, out var restoredRider) || riders[0] != restoredRider ||
                !restoredActors.TryGetValue(data.Mount.Id, out var restoredMount) || mounts[0] != restoredMount)
            {
                Report("Saved pair did not resolve to two uniquely restored native actors; rider=" + riders.Length +
                    "; mount=" + mounts.Length + "; early=" + restoredActors.Count + "; relationship remains unmounted.");
                return;
            }
            var result = relationship.RestoreSavedPair(riders[0], mounts[0], data.ProfileId);
            if (!result.Succeeded)
            {
                // Size alone (growth ended, a resized rider) is named as such; the rider is on foot either way.
                var sizeExpiry = SupportedMountedProfiles.OrdinarySizeExpiry(riders[0], mounts[0], data.ProfileId);
                if (sizeExpiry != null && relationship.State == RelationshipState.Unmounted)
                {
                    // As an unmounted save: the rider on the ground beside its companion, its control rows where they were.
                    PlaceUnseatedRider(riders[0], mounts[0]);
                    controls.RestorePersistentSlots(data.Slots, true);
                }
                Report(sizeExpiry != null ? "On foot after loading: " + sizeExpiry + " Mount again when the size allows."
                    : "Saved relationship was not eligible: " + string.Join("; ", result.Errors));
                return;
            }
            controls.RestorePersistentSlots(data.Slots, true);
            PresentationRestoreCount++;
            Report("Saved mounted relationship restored once without Mount execution or a new activation.", true);
        }

        private void Report(string feedback, bool routine = false) { Feedback = feedback; FeedbackIsRoutine = routine; logger.Info(feedback); }

        private sealed class LoadScope
        {
            internal long Sequence;
            internal Dictionary<string, double[]> RangedTravel;
            internal double RangedTravelElapsed;
            internal int RangedTravelFrame = -1;
            internal bool PlacementSeeded;
            internal readonly NativeLoadWorld<Player> World = new NativeLoadWorld<Player>();
        }

        private sealed class SaveScope
        {
            internal Action BeforeNativeStep;
            // Set by DeferNativeSave: throws once another battle has begun since the request.
            internal Action RequireOwnBattle;
            internal Action RecoverRefusedHeader;
            internal bool HeaderRefused;
            internal SaveInfo Prepared;
            // The descriptor the native routine was asked to write. The engine
            // works on a copy (Prepared) and, for a first-ever save, this one
            // never learns the archive path.
            internal SaveInfo Requested;
            // Set by the ordinary completion path only, after its checks.
            internal bool Completed;
            internal Player World;
            internal Kingmaker.EntitySystem.SceneEntitiesState PartyState;
            internal string Json;
            internal bool ControlsSuspended;
            internal Action RestoreAi; // compatibility with existing detached worker probes
            internal GameMountedRelationshipService[] Relationships;
            internal readonly List<Action> RestoreAiOwners = new List<Action>();
            internal readonly List<MountedCombatController> ChargeOwners = new List<MountedCombatController>();
            // Captured once the native iterator starts its archive worker, so an
            // early disposal can tell whether that worker can still commit.
            internal System.Threading.Tasks.Task Worker;
            // Captured when the operation actually BEGINS its native routine, not
            // when it is wrapped: queued saves are wrapped long before they run,
            // and an earlier queued save committing to the same slot in between
            // would otherwise be attributed to this one. Lets the outcome tell a
            // commit of ITS own from any other, and say whether a previous
            // archive existed at all rather than promising one that never did.
            internal bool Began;
            internal bool EnumerationRetired;
            internal int CommitsAtStart;
            internal string RequestedPath;
            internal bool PreviousExisted;
            // No original archive: the engine writes this one in place and never reaches the replacement that records a commit.
            internal bool FirstWrite;
            internal IEnumerator<object> Routine;
            // Exactly-once finalization across every path that can end the
            // scope: ordinary completion, StopAll, disable, unload, update
            // failure and session stop.
            internal bool Released;
        }
    }

    // One completed native save operation, as the persistence service
    // established it: which descriptor was requested and which registered
    // descriptor the engine actually wrote, at which path. SaveInfo identity,
    // so a caller binds its own request by reference and never by name.
    internal sealed class NativeSaveCompletion
    {
        internal readonly int Sequence;
        internal readonly SaveInfo Requested;
        internal readonly SaveInfo Written;
        internal readonly string Path;

        internal NativeSaveCompletion(int sequence, SaveInfo requested, SaveInfo written, string path)
        {
            Sequence = sequence; Requested = requested; Written = written; Path = path;
        }
    }
}
