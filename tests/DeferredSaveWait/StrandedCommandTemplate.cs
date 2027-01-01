// X05 (Hunting Grounds, 2026-12-22): an attacker killed between two hits of its full attack, saved through the whole route.
// scripts/Test-DeferredSaveWait.ps1 splices the production members in verbatim: the save wrapper and its scope, the deferred
// wait, the readiness evaluation, the command predicate and retirement, the loading queue adapter, the command hold, the
// header hook and the snapshot barrier. The engine is a model of Kingmaker 2.1.7b: command ticking, death, the interruption
// that skips an acted command, resurrection, the loading queue (an unknown failure drops every queued operation and returns
// to the main menu) and SaveRoutine (its header block rethrows). scripts/Test-PersistenceContracts.ps1 checks the same facts
// on the real native types. Archives are real files. Induced stall, never a natural reproduction or gameplay evidence.
using System;
using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using Kingmaker.GameModes;
using System.Collections.Generic;
using System.Linq;
using KingmakerMountedCombat.Domain;

namespace Kingmaker.EntitySystem { class SceneEntitiesState { } }
namespace Kingmaker.GameModes { enum GameModeType { None, Default, GlobalMap, Dialog, Pause, FullScreenUi, EscMode, Cutscene, Rest } }

namespace KingmakerMountedCombat.Integration
{
    enum UnitLifeState { Conscious, Unconscious, Dead }
    class UnitState
    {
        internal UnitLifeState LifeState;
        internal bool IsFinallyDead;
        internal bool IsDead => LifeState == UnitLifeState.Dead;
    }
    class UnitDescriptor { internal UnitState State = new UnitState(); }
    class Animation { internal bool IsFinished; }

    class UnitCommand
    {
        internal enum ResultType { None, Success, Interrupt }
        internal UnitEntityData Executor, TargetUnit;
        internal int Slot;
        internal bool IsStarted, IsActed, IsFinished;
        internal ResultType Result;
        internal Animation Animation;
        internal int Owed = 1, Delivered;
        internal bool IsRunning => IsStarted && !IsFinished;
        internal bool IsInterruptible => !(IsStarted && IsActed && Animation != null) || Animation.IsFinished;
        // One native step: a hit whose animation then has to finish before the next one starts.
        internal void Tick()
        {
            if (Animation != null && !Animation.IsFinished) { Animation.IsFinished = true; return; }
            if (Delivered < Owed) { Delivered++; IsActed = true; Animation = new Animation(); if (Delivered == Owed) Result = ResultType.Success; return; }
            IsFinished = true;
        }
        internal void Interrupt() { if (IsFinished || Result == ResultType.Interrupt) return; Result = ResultType.Interrupt; IsFinished = true; Program.CommandDidEnd(this); }
    }
    class UnitMoveContiniously : UnitCommand { }
    class UnitAttack : UnitCommand { }
    class UnitAttackOfOpportunity : UnitCommand { }
    enum AbilityEffectOnUnit { None, Harmful, Helpful }
    class BlueprintAbility { internal AbilityEffectOnUnit EffectOnEnemy, EffectOnAlly; }
    class AbilityData { internal BlueprintAbility Blueprint = new BlueprintAbility(); }
    // Isolated automation: a write lease that only a worker's end, or a refusal, gives back.
    static class NativePersistenceIsolation
    {
        internal static readonly HashSet<SaveInfo> Leases = new HashSet<SaveInfo>();
        internal static void ObserveWorkerComplete(SaveInfo save) { Leases.Remove(save); }
    }
    class Ability { internal AbilityData Data; }
    class UnitPartTouch { internal Ability Ability; }
    class UnitUseAbility : UnitCommand { internal AbilityData Spell; }
    class MountedPairAttackCommand : UnitAttack { internal bool NativeSequenceStarted; }

    class UnitCommands
    {
        internal readonly UnitCommand[] Raw = new UnitCommand[4];
        internal readonly LinkedList<UnitCommand> Queue = new LinkedList<UnitCommand>();
        // Native death: an acted command whose animation still plays is skipped.
        // The queue is cleared only when nothing was skipped.
        internal void InterruptAll()
        {
            var skipped = false;
            for (var i = 0; i < Raw.Length; i++)
            {
                if (Raw[i] == null || Raw[i].IsFinished) continue;
                if (!Raw[i].IsInterruptible) { skipped = true; continue; }
                Raw[i].Interrupt(); Raw[i] = null;
            }
            if (!skipped) Queue.Clear();
        }
        // The interruption raises native events; these stand in for their handlers and for its own failure.
        internal Action OnInterrupt, AfterInterrupt;
        internal bool SkipInterrupt;
        internal void InterruptAll(Func<UnitCommand, bool> pred)
        {
            OnInterrupt?.Invoke();
            if (SkipInterrupt) return;
            for (var i = 0; i < Raw.Length; i++)
                if (Raw[i] != null && pred(Raw[i])) { Raw[i].Interrupt(); Raw[i] = null; }
            for (var node = Queue.First; node != null;)
            {
                var next = node.Next;
                if (pred(node.Value)) { node.Value.Interrupt(); Queue.Remove(node); }
                node = next;
            }
            AfterInterrupt?.Invoke();
        }
    }

    class UnitEntityData
    {
        internal readonly string Name;
        internal readonly UnitDescriptor Descriptor = new UnitDescriptor();
        internal readonly UnitCommands Commands = new UnitCommands();
        internal UnitPartTouch Touch;
        internal bool IsPlayerFaction, Neutral;
        internal bool IsEnemy(UnitEntityData unit) => !Neutral && !unit.Neutral && IsPlayerFaction != unit.IsPlayerFaction;
        internal UnitEntityData(string name) { Name = name; }
        internal T Get<T>() where T : class => Touch as T;
        internal TCommand Run<TCommand>(TCommand command, int slot = 0) where TCommand : UnitCommand
        {
            if (Descriptor.State.LifeState != UnitLifeState.Conscious) throw new InvalidOperationException("native Run refuses a unit that is not conscious");
            command.Executor = this; command.Slot = slot; command.IsStarted = true; Commands.Raw[slot] = command;
            return command;
        }
        internal TCommand Enqueue<TCommand>(TCommand command, int slot = 0) where TCommand : UnitCommand
        {
            command.Executor = this; command.Slot = slot; Commands.Queue.AddLast(command);
            return command;
        }
        internal void Kill(bool final)
        {
            Descriptor.State.LifeState = UnitLifeState.Dead; Descriptor.State.IsFinallyDead = final;
            Commands.InterruptAll();
        }
        internal void Resurrect() { Descriptor.State.IsFinallyDead = false; Descriptor.State.LifeState = UnitLifeState.Conscious; }
        // UnitActionController skips the dead; UnitLifeController skips only the finally dead and repeats the interruption.
        internal void NativeTick()
        {
            var state = Descriptor.State;
            if (state.IsDead) { foreach (var c in Commands.Raw) if (c?.Animation != null && !state.IsFinallyDead) c.Animation.IsFinished = true; if (!state.IsFinallyDead) Commands.InterruptAll(); return; }
            for (var i = 0; i < Commands.Raw.Length; i++)
            {
                if (Commands.Raw[i] == null) continue;
                Commands.Raw[i].Tick();
                if (Commands.Raw[i].IsFinished) Commands.Raw[i] = null;
            }
            var first = Commands.Queue.First?.Value;
            if (first != null && Commands.Raw[first.Slot] == null) { Commands.Queue.RemoveFirst(); Run(first, first.Slot); }
        }
    }

    class Player { internal bool IsInCombat; internal Kingmaker.EntitySystem.SceneEntitiesState CrossSceneState = new Kingmaker.EntitySystem.SceneEntitiesState(); }
    class WorldState { internal List<UnitEntityData> Units = new List<UnitEntityData>(); }
    class Game
    {
        internal static Game Instance = new Game();
        internal Player Player = new Player();
        internal WorldState State = new WorldState();
        internal SaveManager SaveManager = new SaveManager();
        internal GameModeType CurrentMode = GameModeType.Default;
        internal bool IsPaused;
        internal string MainMenu, Place = "the old area";
        // One frame: the world runs unless the loading queue owns the game, and then the queue advances.
        internal void Frame()
        {
            if (!LoadingProcess.Instance.IsLoadingInProcess) foreach (var unit in State.Units.ToArray()) unit.NativeTick();
            LoadingProcess.Instance.Update();
        }
    }

    interface ISaver { void SaveJson(string name, string json); }
    class ZipSaver : ISaver
    {
        internal readonly List<string> Members = new List<string>();
        public void SaveJson(string name, string json) { PatchMethods.NativeSaveHeaderPrefix(this, name); Members.Add(name); }
    }
    class SaveInfo
    {
        internal enum SaveType { Manual, Quick, Auto }
        internal enum StateType { None, Saving }
        internal SaveType Type; internal string Name, FolderName; internal ISaver Saver = new ZipSaver(); internal StateType OperationState;
        internal bool IsActuallySaved => !string.IsNullOrEmpty(FolderName);
    }
    // Native SaveRoutine 2.1.7b, reduced to its order: list replacement, header block (logs and rethrows), snapshot, worker.
    class SaveManager
    {
        internal static string Root;
        internal readonly List<SaveInfo> Saves = new List<SaveInfo>();
        internal readonly List<string> Warnings = new List<string>(), Places = new List<string>();
        internal bool WorkerFails;
        // Set: the archive worker is still running when the routine has nothing left to do, and ends when the case says so.
        internal bool WorkerHeld; internal Action FinishWorker; internal Exception WorkerFault; internal bool OutputLost;
        internal int Sequence, Snapshots, Written; internal bool? PairsSuspended;
        internal SaveInfo Existing(SaveInfo.SaveType type)
        {
            var save = new SaveInfo { Type = type, Name = type + "1", FolderName = System.IO.Path.Combine(Root, Guid.NewGuid().ToString("N") + ".zks") };
            System.IO.File.WriteAllText(save.FolderName, "previous archive"); Saves.Add(save);
            return save;
        }
        internal IEnumerator<object> SaveRoutine(SaveInfo requested)
        {
            IEnumerator<object> routine = Body(requested);
            PatchMethods.SavePostfix(requested, ref routine, true);
            return routine;
        }
        private IEnumerator<object> Body(SaveInfo requested)
        {
            yield return null;
            var isNew = !requested.IsActuallySaved;
            LoadingProcess.Instance.LockedNotification = true;
            var prepared = new SaveInfo { Type = requested.Type, Name = requested.Name, FolderName = System.IO.Path.Combine(Root, "new-" + ++Sequence + ".zks") };
            PatchBridge.Persistence.ObservePreparedSave(prepared); NativePersistenceIsolation.Leases.Add(prepared);
            Saves.Remove(requested); Saves.Add(prepared);
            if (requested.Type == SaveInfo.SaveType.Auto) yield return null;
            try { prepared.Saver.SaveJson("header", "{}"); }
            catch (Exception) { throw; }
            // What this archive leaves out: every command that native code could still resume.
            Places.Add(Game.Instance.Place); Snapshots++; PairsSuspended = PatchBridge.Persistence.WorldRelationships.All(p => p.SaveSerializationSuspended);
            var omitted = Game.Instance.State.Units.SelectMany(u => u.Commands.Raw.Concat(u.Commands.Queue)).Count(c => c != null && !c.IsFinished && !(c is UnitMoveContiniously));
            var worker = new System.Threading.Tasks.TaskCompletionSource<int>(); NativeSaveWorkerBoundary.Task = worker.Task;
            prepared.OperationState = SaveInfo.StateType.Saving;
            Action work = () =>
            {
                FinishWorker = null;
                if (WorkerFails)
                {
                    prepared.FolderName = null; Saves.Remove(prepared); if (!isNew) Saves.Add(requested);
                    prepared.OperationState = SaveInfo.StateType.None; Warnings.Add("SavingError");
                }
                else
                {
                    System.IO.File.WriteAllText(prepared.FolderName, "omitted=" + omitted);
                    // Native replaces only when there was an archive before (IL_031C). The first one is written in place, and no replacement is counted.
                    if (!isNew)
                    {
                        System.IO.File.Delete(requested.FolderName); System.IO.File.Move(prepared.FolderName, requested.FolderName); prepared.FolderName = requested.FolderName;
                        NativeMountedArchiveCommit.LastCommittedDestination = requested.FolderName; NativeMountedArchiveCommit.CommitCount++;
                    }
                    if (OutputLost) System.IO.File.Delete(prepared.FolderName);
                    if (WorkerFault == null) prepared.OperationState = SaveInfo.StateType.None;
                    Written++; Warnings.Add("GameSaved");
                }
                LoadingProcess.Instance.LockedNotification = false; NativePersistenceIsolation.ObserveWorkerComplete(prepared);
                if (WorkerFault == null) worker.SetResult(0); else worker.SetException(WorkerFault);
            };
            if (WorkerHeld) FinishWorker = work; else work();
            yield return null;
        }
    }
    static class NativeMountedArchiveCommit { internal static int CommitCount; internal static string LastCommittedDestination; }
    static class NativeSaveWorkerBoundary
    {
        internal static System.Threading.Tasks.Task Task;
        internal static System.Threading.Tasks.Task TaskOf(object routine) => Task;
        internal static bool TryReadWorker(object routine, out System.Threading.Tasks.Task worker) { worker = Task; return true; }
        internal static void RestoreCompletedPlayerReference(object routine, Player world, object party) { }
        internal static bool CanReleaseScope(bool settled, System.Threading.Tasks.Task worker) => settled && (worker == null || worker.IsCompleted);
    }
    // The production recovery writes the private native list; Test-PersistenceContracts.ps1 runs it on the real type.
    static class NativeRefusedSaveRecovery
    {
        internal static void Restore(SaveManager manager, SaveInfo requested, SaveInfo prepared)
        {
            manager.Saves.Remove(prepared); prepared.FolderName = null;
            if (requested.IsActuallySaved && !manager.Saves.Contains(requested)) manager.Saves.Add(requested);
            LoadingProcess.Instance.LockedNotification = false;
        }
    }

    class ILoadingScreen { }
    class QueuedProcess { internal IEnumerator Process; internal Action Callback; }
    class LoadingProcess
    {
        internal static LoadingProcess Instance = new LoadingProcess();
        internal bool IsManualLoadingScreenActive, LockedNotification;
        internal object CurrentProcess;
        internal readonly Queue<QueuedProcess> Queue = new Queue<QueuedProcess>();
        internal bool IsLoadingInProcess
        {
            get { var result = CurrentProcess != null || Queue.Count > 0; PatchMethods.DeferredSaveLoadingPostfix(this, ref result); return result; }
        }
        internal void StartLoadingProcess(IEnumerator process, Action callback)
        {
            var queued = new QueuedProcess { Process = process, Callback = callback };
            if (CurrentProcess != null || Queue.Count > 0) { Queue.Enqueue(queued); return; }
            Start(queued);
        }
        // Back to the main menu: native drops the whole queue; the production prefix ends the saves in it first.
        internal void StopAll() { NativeDeferredSave.AbandonOwned(this, error => PatchBridge.Persistence.Failures.Add("abandoned: " + error.Message)); CurrentProcess = null; Queue.Clear(); IsManualLoadingScreenActive = false; }
        private void Start(QueuedProcess queued) { NativeDeferredSave.StartScreen(this, new ILoadingScreen(), queued); CurrentProcess = queued; }
        internal void Update()
        {
            try
            {
                if (CurrentProcess == null) return;
                var current = (QueuedProcess)CurrentProcess;
                if (NativeDeferredSave.MoveNext(current.Process, this)) return;
                CurrentProcess = null;
                current.Callback?.Invoke();
                if (CurrentProcess == null && Queue.Count > 0) Start(Queue.Dequeue());
            }
            catch (Exception error)
            {
                // Native's own order: the queue is emptied here, in front of the way to the main menu, whose StopAll then finds it empty.
                CurrentProcess = null; PatchMethods.EmptyQueue(Queue); Game.Instance.MainMenu = error.Message; StopAll();
            }
        }
    }

    class GameMountedRelationshipService { internal bool SaveSerializationSuspended; internal string PairSaveRefusal; }
    class MountedPairOwner<TActor, TBoundary> where TActor : class where TBoundary : class { internal TBoundary Boundary; }
    class Relationship { internal bool SaveSerializationSuspended; internal MountedPairOwner<UnitEntityData, GameMountedRelationshipService> FirstUnreadySaveOwner => null; }
    class UnifiedTurn { internal bool HasUnsettledPreparation; internal bool MayStartNativePreparationDuringSave(UnitCommand command) => false; }
    class MountedCombatController { }
    class Controls
    {
        internal bool HasUnsettledRelationshipTransition, Serializing;
        internal bool HasUnsettledShellFor(GameMountedRelationshipService boundary) => false;
        internal bool OwnsUnsettledRelationshipShell(UnitCommand command) => false;
        internal bool BeginSaveSerializationScope() => Serializing = true;
        internal int EndFails; // how many times ending the serialization scope fails
        internal void EndSaveSerializationScope() { if (EndFails > 0) { EndFails--; throw new InvalidOperationException("the controls were not released"); } Serializing = false; }
        internal IEnumerator<object> WrapSaveRoutine(IEnumerator<object> routine) => routine;
    }
    class Logger
    {
        internal readonly List<string> Lines = new List<string>();
        internal bool Throws;
        internal void Info(string line) { if (Throws) throw new InvalidOperationException("logger failed"); Lines.Add(line); }
        internal void Exception(string line, Exception error) { if (Throws) throw new InvalidOperationException("logger failed"); Lines.Add("ERROR " + line + ": " + error.Message); }
    }
    class MountedArchiveData { }
    static class NativeMountedSaveFormat { internal static string CaptureOrPreserve(object loaded, Func<MountedArchiveData> capture) { capture(); return "{}"; } }
    static class NativeMountedSaveStorage
    {
        internal static void Stage(ISaver saver, string json) { ((ZipSaver)saver).Members.Add("mounted"); }
        internal static void StageRangedTravel(ISaver saver, string json) { }
        internal static void StageRetainedIntent(ISaver saver, string json) { }
    }

    static class NativeSaveEffectBoundary
    {
        internal static object Projectile, Process;
        internal static bool FailDescription;
        internal static object FirstUnresolvedProjectile(out bool pending) { pending = false; return Projectile; }
        internal static object FirstUnresolvedAbility() => Process;
        internal static string DescribeCommand(UnitEntityData owner, UnitCommand command, bool queued) =>
            FailDescription ? throw new InvalidOperationException("diagnostic failed") : owner.Name + "'s " + command.GetType().Name;
__PREDICATE_METHODS__
    }

    static class MountedPatchController
    {
        internal static void ReportFailedNativeLoading(Exception exception) { }
        internal static void ReportFailedSave(Exception exception, object operation) => PatchBridge.Persistence.Failures.Add(exception.Message);
        internal static void ReportAbandonedSave(Exception exception) => PatchBridge.Persistence.Failures.Add("abandoned: " + exception.Message);
    }
    static class PatchBridge
    {
        internal static Persistence Persistence;
        internal static Controls NativeControls => Persistence.controls;
        internal static UnifiedTurn UnifiedTurn => Persistence.unifiedTurn;
    }
    static class PatchMethods
    {
        internal static bool ChargeRefuses;
        internal static bool ChargeExecutionPrefix(UnitCommand command) => !ChargeRefuses;
        internal static void EmptyQueue(Queue<QueuedProcess> queue) => __EMPTY_QUEUE__;
__PATCH_METHODS__
    }
    static class NativeDeferredSave
    {
        private static readonly FieldInfo Current = typeof(LoadingProcess).GetField("CurrentProcess", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo Queue = typeof(LoadingProcess).GetField("Queue", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly FieldInfo Callback = typeof(QueuedProcess).GetField("Callback", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo ShowScreen = typeof(NativeDeferredSave).GetMethod("Screen", BindingFlags.Static | BindingFlags.NonPublic);
        private static void Screen(ILoadingScreen screen) { }
        private static IEnumerator Enumerator(object queued) => (queued as QueuedProcess)?.Process;
__NATIVE_METHODS__
    }

    class SaveWaitFault { internal bool Active; internal bool TryClaim(SaveInfo save) => false; }

    class Persistence
    {
        internal bool Enabled = true, CombatRestorationPending = false;
        internal Relationship relationship = new Relationship();
        internal UnifiedTurn unifiedTurn = new UnifiedTurn();
        internal Controls controls = new Controls();
        internal GameMountedRelationshipService[] WorldRelationships = new GameMountedRelationshipService[0];
        internal readonly Logger logger = new Logger();
        internal readonly List<string> Failures = new List<string>(), Notices = new List<string>();
        internal int DeferredSaveCount, DeferredSaveCancellationCount, Fences, Completed, SnapshotCount;
        internal SaveWaitFault diagnosticWait = null;
        internal Action BeforeHeader;
        private readonly object loadedArchive = null, loaded = null;
        private bool ArchiveNativeEnabled => true;
        private SaveScope activeSave, drainingSave, releasingSave;
        private readonly ConditionalWeakTable<object, SaveScope> ScopesByOperation = new ConditionalWeakTable<object, SaveScope>();
        internal event Action SaveSnapshotStarting, SaveSnapshotStaged;
        private long saveWaitSequence;
        private static double seconds;
        private static Func<double> SaveWaitClock() => () => seconds += 0.01;
        internal bool FenceRefused;
        private bool AcquireWorldSaveFence(SaveScope scope) { if (FenceRefused) return false; Fences = 1; return true; }
        private bool ContinueWorldSaveFence(SaveScope scope) => true;
        private void ReleaseWorldSaveFence(SaveScope scope) { Fences = 0; }
        private void ReleaseUnstartedSaveFence(SaveScope scope) { Fences = 0; }
        private void ReportBegunSave(SaveScope scope) { }
        private void HoldWorldForDrain() { }
        private void RecordCompletedSave(SaveScope scope) { Completed++; }
        private int FailedSaveCount, DrainedSaveCount; private bool LastDrainedSaveCommitted, LastDrainedSaveOutcomeEstablished;
        internal string LastDrainedSavePath { get; private set; }
        private void ReleaseWorldAfterDrain() { }
        // What the production update does each frame for a save whose worker outlived it.
        internal void Drain() { RetrySaveRelease(); try { DrainAbandonedSave(); } catch (AggregateException) { } }
        private void ReportCompletedSave(SaveScope scope) { }
        private void NotifySaveStatus(string message) { Notices.Add(message); }
        private void EnsureLoadedPlacement(Player world) { BeforeHeader?.Invoke(); }
        private MountedArchiveData CaptureArchive() => new MountedArchiveData();
        private MountedArchiveData Capture() => new MountedArchiveData();
        private string CaptureRangedTravel(MountedArchiveData archive, string json) => null;
        private string CaptureRetainedIntentRecord() => null;
        private void SuspendWorldSaveAi(SaveScope scope) { }
        private string SummarizeReadiness(SaveReadiness readiness) => readiness.Kind.ToString();
        private string DescribeReadiness(SaveReadiness readiness) => readiness.Kind.ToString();
        private string ConditionOfReadiness(SaveReadiness readiness) => readiness.Kind.ToString();
        internal bool Idle => activeSave == null && drainingSave == null && releasingSave == null && Fences == 0 && !controls.Serializing;

        // One save as the game asks for it, run until the queue is empty. Throws unless its archive was committed.
        internal void Snapshot()
        {
            var request = Request(SaveInfo.SaveType.Quick);
            for (var i = 0; i < 40 && LoadingProcess.Instance.CurrentProcess != null; i++) Game.Instance.Frame();
            if (!request.Succeeded) throw new InvalidOperationException("not written: " + string.Join(" | ", Failures) + (Game.Instance.MainMenu == null ? "" : "; MAIN MENU " + Game.Instance.MainMenu));
        }
        internal Requested Request(SaveInfo.SaveType type, bool existing = true)
        {
            var manager = Game.Instance.SaveManager;
            var request = new Requested { Save = existing ? manager.Existing(type) : new SaveInfo { Type = type, Name = "new" } };
            request.Path = request.Save.FolderName;
            request.Told = Program.Asked(type.ToString(), request.Path);
            LoadingProcess.Instance.StartLoadingProcess(manager.SaveRoutine(request.Save), () => request.Succeeded = true);
            return request;
        }
        // The player asks for the same slot again.
        internal Requested Again(Requested refused)
        {
            var request = new Requested { Save = refused.Save, Path = refused.Path, Told = Program.Asked(refused.Save.Type.ToString(), refused.Save.FolderName) };
            LoadingProcess.Instance.StartLoadingProcess(Game.Instance.SaveManager.SaveRoutine(request.Save), () => request.Succeeded = true);
            return request;
        }
__SERVICE_METHODS__
__READINESS_TYPE__
__READY_METHOD__
__EVALUATE_METHOD__
__RETIRE_METHOD__
__COMBAT_MEMBERS__
__DEFER_METHODS__
__SCOPE_TYPE__
    }
    // One request, numbered before it enters the game's queue, with its slot and what came of it.
    class Attempt { internal int Id; internal string Slot, Outcome; public override string ToString() => "attempt " + Id + ", " + Slot + ": " + Outcome; }
    class Requested
    {
        internal SaveInfo Save; internal string Path; internal bool Succeeded; internal Attempt Told;
        internal string Archive => System.IO.File.Exists(Path) ? System.IO.File.ReadAllText(Path) : null;
    }

    static class Program
    {
        internal static readonly List<UnitCommand> Ended = new List<UnitCommand>();
        static int pass, fail, asked;
        static readonly List<string> told = new List<string>(), slots = new List<string>();
        // The same file is the same slot, whatever descriptor asks for it.
        internal static Attempt Asked(string type, string path)
        {
            var file = path ?? "new"; if (!slots.Contains(file)) slots.Add(file);
            return new Attempt { Id = ++asked, Slot = type + " slot " + (slots.IndexOf(file) + 1), Outcome = "asked" };
        }
        static Persistence save;
        static UnitEntityData Unit(string name) { var unit = new UnitEntityData(name); Game.Instance.State.Units.Add(unit); return unit; }
        static void Ticks(int count) { for (var i = 0; i < count; i++) foreach (var unit in Game.Instance.State.Units) unit.NativeTick(); }
        static void Reset()
        {
            Game.Instance = new Game(); LoadingProcess.Instance = new LoadingProcess(); save = PatchBridge.Persistence = new Persistence(); Ended.Clear();
            NativePersistenceIsolation.Leases.Clear(); NativeSaveWorkerBoundary.Task = null; NativeMountedArchiveCommit.CommitCount = 0; NativeMountedArchiveCommit.LastCommittedDestination = null;
            NativeSaveEffectBoundary.Projectile = null; NativeSaveEffectBoundary.Process = null; NativeSaveEffectBoundary.FailDescription = false; AutoPause = false;
        }
        static IEnumerator<object> Failing() { if (Game.Instance != null) throw new InvalidOperationException("the area is broken"); yield break; }
        private sealed class Foreign : IEnumerator<object>
        {
            internal bool Disposed;
            public object Current => null; public bool MoveNext() => false; public void Reset() { } public void Dispose() { Disposed = true; }
        }
        static void Frames(int count) { for (var i = 0; i < count; i++) Game.Instance.Frame(); }
        static bool Admitted() => PatchMethods.SaveCommandStartPrefix(new UnitAttack());
        // A refused save: its old archive is untouched and still listed, nothing claims success, nothing stays held, and the
        // player is still in the same world with whatever was queued behind it.
        static void Refused(Requested request, string because)
        {
            var manager = Game.Instance.SaveManager;
            True(!request.Succeeded && manager.Warnings.Count == 0 && NativeMountedArchiveCommit.CommitCount == 0 && save.Completed == 0, because + ": reported as written");
            True(Game.Instance.MainMenu == null, because + ": returned to the main menu: " + Game.Instance.MainMenu);
            True(save.Failures.Count == 1 && save.Failures[0].StartsWith("Save was not written"), because + ": failures " + string.Join(" | ", save.Failures));
            True(request.Archive == "previous archive" && manager.Saves.Count == 1 && ReferenceEquals(manager.Saves[0], request.Save), because + ": the previous archive or its listing changed");
            True(NativePersistenceIsolation.Leases.Count == 0, because + ": the isolated write lease was kept");
            True(save.Idle && Admitted() && !LoadingProcess.Instance.LockedNotification, because + ": something stayed held");
            request.Told.Outcome = "refused, " + save.Failures[0]; told.Add(because + ": " + request.Told);
        }
        static void True(bool condition, string message) { if (!condition) throw new Exception(message); }
        static void Check(string name, Action test)
        {
            Reset();
            told.Clear(); slots.Clear(); asked = 0;
            try { test(); pass++; Console.WriteLine("PASS " + name); foreach (var line in told) Console.WriteLine("    " + line); }
            catch (Exception exception) { fail++; Console.WriteLine("FAIL " + name + " :: " + exception.Message); }
        }
        // The attacker has delivered one of its hits and that hit's animation still plays.
        // The very slot of a refused save, asked for again: written once, readable, at its old place, and listed once.
        static void Retried(Requested request, string because)
        {
            var manager = Game.Instance.SaveManager; var before = NativeMountedArchiveCommit.CommitCount;
            True(request.Save.FolderName == request.Path && manager.Saves.Count(s => ReferenceEquals(s, request.Save)) == 1, because + ": the slot was not given back");
            save.Failures.Clear(); var again = save.Again(request); True(again.Told.Id > request.Told.Id && again.Told.Slot == request.Told.Slot && again.Told.Outcome == "asked", because + ": not a second request for the same slot"); Frames(10);
            True(again.Succeeded && save.Failures.Count == 0 && again.Archive == "omitted=0" && NativeMountedArchiveCommit.CommitCount == before + 1, because + ": the same slot was not written once: " + string.Join(" | ", save.Failures));
            True(manager.Saves.Count == 1 && manager.Saves[0].FolderName == request.Path && System.IO.Directory.GetFiles(SaveManager.Root, "new-*").Length == 0, because + ": the slot is listed " + manager.Saves.Count + " times, or a second file stayed");
            again.Told.Outcome = "written once"; told.Add(because + ": " + again.Told);
        }
        // The game's own answer to an interrupted spell, for a player who asked for it: AutoPauseController.HandleUnitCommandDidEnd behind the production hook.
        internal static bool AutoPause;
        internal static void CommandDidEnd(UnitCommand command) { Ended.Add(command); if (AutoPause && command is UnitUseAbility && PatchMethods.InterruptedSpellPausePrefix(command)) Game.Instance.IsPaused = true; }
        static UnitAttack MidSwing(UnitEntityData unit, int owed = 3)
        {
            var attack = unit.Run(new UnitAttack { Owed = owed });
            attack.Tick();
            True(attack.IsActed && attack.Delivered == 1 && attack.IsRunning && attack.Result == UnitCommand.ResultType.None, "fixture is not between two hits");
            return attack;
        }

        static int Main()
        {
            SaveManager.Root = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "archives");
            System.IO.Directory.CreateDirectory(SaveManager.Root);
            Check("an attacker killed for good between two hits no longer blocks a save", () =>
            {
                var attack = MidSwing(Unit("wyvern"));
                True(!save.SaveEffectsReady(), "the live attack did not hold the save");
                attack.Executor.Kill(true);
                Ticks(1000);
                True(attack.IsRunning && attack.Delivered == 1, "the fixture did not strand the attack");
                True(save.SaveEffectsReady(), "the stranded attack still blocks: " + save.EvaluateSaveEffects().Kind);
                save.Snapshot();
            });
            Check("a living attacker with the same visible state holds the save until every owed hit lands exactly once", () =>
            {
                var attack = MidSwing(Unit("hunter"));
                for (var i = 0; i < 1000; i++) True(!save.SaveEffectsReady(), "a paused live attack stopped holding the save");
                var held = 0;
                while (!save.SaveEffectsReady()) { Ticks(1); True(++held < 50, "the live attack never settled"); }
                save.Snapshot();
                True(attack.Delivered == 3 && attack.Result == UnitCommand.ResultType.Success && Ended.Count == 0, "owed hits: " + attack.Delivered);
            });
            Check("a second live attacker behind the stranded one stays protected and is the one named", () =>
            {
                var stranded = MidSwing(Unit("wyvern")); stranded.Executor.Kill(true);
                var live = MidSwing(Unit("hunter"));
                var readiness = save.EvaluateSaveEffects();
                True(!readiness.Ready && ReferenceEquals(readiness.Subject, live) && ReferenceEquals(readiness.Unit, live.Executor), "the live attack hid behind the stranded one");
                Ticks(10);
                True(save.SaveEffectsReady() && live.Delivered == 3 && stranded.Delivered == 1, "delivery changed");
            });
            Check("effects a dead unit already launched, and its mounted wrapper, stay protected", () =>
            {
                var rider = Unit("rider");
                var mounted = rider.Run(new MountedPairAttackCommand { NativeSequenceStarted = true, Owed = 3 }); mounted.Tick();
                rider.Kill(true);
                True(ReferenceEquals(save.EvaluateSaveEffects().Subject, mounted), "a mounted wrapper was skipped");
                rider.Commands.Raw[0] = null;
                MidSwing(Unit("wyvern")).Executor.Kill(true);
                NativeSaveEffectBoundary.Projectile = new object();
                True(save.EvaluateSaveEffects().Kind == SaveWaitBlockerKind.Projectile, "a projectile in flight was skipped");
                NativeSaveEffectBoundary.Projectile = null; NativeSaveEffectBoundary.Process = new object();
                True(save.EvaluateSaveEffects().Kind == SaveWaitBlockerKind.Ability, "a running ability was skipped");
            });
            Check("a reaction queued behind the stranded attack is stranded with it, and is protected while its unit lives", () =>
            {
                foreach (var final in new[] { true, false })
                {
                    Reset();
                    var attack = MidSwing(Unit("wyvern")); var wyvern = attack.Executor;
                    var reaction = wyvern.Enqueue(new UnitAttackOfOpportunity());
                    attack.Animation.IsFinished = true; attack.IsFinished = true; wyvern.Commands.Raw[0] = null;
                    True(ReferenceEquals(save.EvaluateSaveEffects().Subject, reaction), "a living unit's queued reaction was skipped");
                    attack.IsFinished = false; attack.Animation.IsFinished = false; wyvern.Commands.Raw[0] = attack;
                    if (final)
                    {
                        wyvern.Kill(true); Ticks(100);
                        True(wyvern.Commands.Queue.Contains(reaction) && !reaction.IsStarted, "the fixture did not strand the queue");
                        True(save.SaveEffectsReady(), "the queued reaction of a finally dead unit still blocks: " + save.EvaluateSaveEffects().Subject);
                        save.Snapshot();
                        True(wyvern.Commands.Queue.Count == 0 && reaction.Delivered == 0 && Ended.Count == 2, "the queue was not ended with it");
                        wyvern.Resurrect(); Ticks(10);
                        True(reaction.Delivered == 0 && attack.Delivered == 1, "a revived unit resumed the queue");
                        continue;
                    }
                    Ticks(20);
                    True(reaction.Delivered == 1 && attack.Delivered == 3 && save.SaveEffectsReady(), "the living unit's owed effects changed");
                }
            });
            Check("a committed touch whose clip outlived its caster is stranded, and is protected while the caster lives", () =>
            {
                var caster = Unit("caster"); var data = new AbilityData(); caster.Touch = new UnitPartTouch { Ability = new Ability { Data = data } };
                var touch = caster.Run(new UnitUseAbility { Spell = data }); touch.Tick();
                True(ReferenceEquals(save.EvaluateSaveEffects().Subject, touch), "a living caster's touch was skipped");
                caster.Kill(true); Ticks(100);
                True(touch.IsRunning && save.SaveEffectsReady(), "the touch of a finally dead caster still blocks");
                save.Snapshot();
                True(touch.IsFinished && caster.Commands.Raw[0] == null && touch.Delivered == 1, "the touch was not ended once");
            });
            Check("a dead unit that is not finally dead holds the save until native death settles it", () =>
            {
                var companion = MidSwing(Unit("companion")); companion.Executor.Kill(false);
                True(!save.SaveEffectsReady(), "a recoverable unit's attack stopped holding the save");
                Ticks(1);
                True(save.SaveEffectsReady() && companion.Result == UnitCommand.ResultType.Interrupt && companion.Delivered == 1, "native death did not settle it");
            });
            Check("the snapshot ends the stranded attack once, so a revived unit resumes nothing", () =>
            {
                var attack = MidSwing(Unit("wyvern")); var wyvern = attack.Executor; wyvern.Kill(true);
                var bystander = Unit("bystander"); var walk = bystander.Run(new UnitMoveContiniously(), 1);
                save.Snapshot();
                True(attack.IsFinished && attack.Result == UnitCommand.ResultType.Interrupt && wyvern.Commands.Raw[0] == null && Ended.Count == 1, "not ended exactly once");
                True(walk.IsRunning && ReferenceEquals(bystander.Commands.Raw[1], walk), "an unrelated command was ended");
                True(save.logger.Lines.Count(l => l.Contains("wyvern's UnitAttack")) == 1, "not reported: " + string.Join(" | ", save.logger.Lines));
                wyvern.Resurrect(); Ticks(10);
                True(attack.Delivered == 1 && save.SaveEffectsReady(), "a revived unit resumed hits the save had left out");
                save.Snapshot();
                True(Ended.Count == 1 && save.logger.Lines.Count(l => l.Contains("wyvern's UnitAttack")) == 1, "retired twice");
            });
            Check("a unit revived before any save resumes natively and holds the save again", () =>
            {
                var attack = MidSwing(Unit("wyvern")); attack.Executor.Kill(true);
                True(save.SaveEffectsReady() && attack.IsRunning, "reading readiness ended the attack or still blocked");
                attack.Executor.Resurrect();
                True(!save.SaveEffectsReady(), "a revived unit's live attack did not hold the save");
                Ticks(10);
                True(attack.Delivered == 3 && save.SaveEffectsReady(), "native resumption changed");
            });

            // Pro review R1 of af4108c6, findings 1, 2 and 4, on the actual route.
            Check("a failed description or logger cannot leave an omitted attack resumable", () =>
            {
                foreach (var logging in new[] { false, true })
                {
                    Reset();
                    var attack = MidSwing(Unit("wyvern")); attack.Executor.Kill(true);
                    if (logging) save.logger.Throws = true; else NativeSaveEffectBoundary.FailDescription = true;
                    save.Snapshot();
                    True(attack.IsFinished && Game.Instance.SaveManager.Saves.Count == 1, "not ended; logging=" + logging);
                    attack.Executor.Resurrect(); Ticks(10);
                    True(attack.Delivered == 1, "delivered after revival=" + attack.Delivered + " of " + attack.Owed + "; logging=" + logging);
                }
            });
            foreach (var throws in new[] { true, false })
            Check("a native interruption that ends nothing refuses the save before it starts, throws=" + throws, () =>
            {
                var attack = MidSwing(Unit("wyvern")); attack.Executor.Kill(true);
                attack.Executor.Commands.OnInterrupt = () => { if (throws) throw new InvalidOperationException("event failed"); };
                attack.Executor.Commands.SkipInterrupt = true;
                var request = save.Request(SaveInfo.SaveType.Quick); var travelled = false;
                LoadingProcess.Instance.StartLoadingProcess(Enumerable.Empty<object>().GetEnumerator(), () => travelled = true);
                Frames(10);
                Refused(request, "unended command");
                True(Game.Instance.SaveManager.Snapshots == 0 && attack.IsRunning && travelled, "the native routine started, or the operation queued behind was lost");
                True(!save.logger.Lines.Any(l => l.Contains("ended=1")) && save.logger.Lines.Any(l => l.Contains("ended=0 of 1; stillStranded=1")), "a false outcome was logged: " + string.Join(" | ", save.logger.Lines));
                attack.Executor.Commands.OnInterrupt = null; attack.Executor.Commands.SkipInterrupt = false; save.Failures.Clear();
                save.Snapshot();
                True(attack.IsFinished, "a later save did not recover");
            });
            Check("an interruption whose handler throws after the command ended is judged by the command", () =>
            {
                var attack = MidSwing(Unit("wyvern")); attack.Executor.Kill(true);
                attack.Executor.Commands.AfterInterrupt = () => throw new InvalidOperationException("late handler failed");
                save.Snapshot();
                True(attack.IsFinished && save.logger.Lines.Any(l => l.StartsWith("ERROR") && l.Contains("late handler failed")), "ended command refused, or its error hidden");
            });
            Check("a projectile launched by a command's end is waited for, once, before the snapshot", () =>
            {
                var attack = MidSwing(Unit("wyvern")); attack.Executor.Kill(true);
                attack.Executor.Commands.AfterInterrupt = () => NativeSaveEffectBoundary.Projectile = new object();
                var request = save.Request(SaveInfo.SaveType.Quick);
                Frames(20);
                True(!request.Succeeded && Game.Instance.SaveManager.Snapshots == 0 && save.Failures.Count == 0 && save.EvaluateSaveEffects().Kind == SaveWaitBlockerKind.Projectile, "a projectile in flight was left out");
                NativeSaveEffectBoundary.Projectile = null; Frames(10);
                True(request.Succeeded && request.Archive == "omitted=0" && Ended.Count == 1, "not written once it settled: " + request.Archive);
            });
            Check("another attacker revived by a command's end finishes its own attack before the snapshot", () =>
            {
                var first = MidSwing(Unit("first")); first.Executor.Kill(true);
                var other = MidSwing(Unit("other")); other.Executor.Kill(true);
                first.Executor.Commands.AfterInterrupt = () => other.Executor.Resurrect();
                var request = save.Request(SaveInfo.SaveType.Quick);
                True(!request.Succeeded && Game.Instance.SaveManager.Snapshots == 0 && !save.EvaluateSaveEffects().Ready, "the revived attack was left out");
                Frames(30);
                True(request.Succeeded && request.Archive == "omitted=0" && other.Delivered == 3 && first.Delivered == 1, "owed hits=" + other.Delivered + "; archive=" + request.Archive);
            });
            Check("an attack stranded by a command's end is ended on the next step, without a loop", () =>
            {
                var first = MidSwing(Unit("first")); first.Executor.Kill(true); UnitAttack second = null;
                first.Executor.Commands.AfterInterrupt = () => { if (second == null) { second = MidSwing(Unit("second")); second.Executor.Kill(true); } };
                var request = save.Request(SaveInfo.SaveType.Quick);
                True(Game.Instance.SaveManager.Snapshots == 0 && first.IsFinished && second.IsRunning && Ended.Count == 1, "not left for the next step; ended=" + Ended.Count);
                Frames(10);
                True(request.Succeeded && request.Archive == "omitted=0" && second.IsFinished && Ended.Count == 2, "archive=" + request.Archive + "; ended=" + Ended.Count);
            });
            Check("every finally dead unit and every command of each is ended, or the save is refused", () =>
            {
                foreach (var stuck in new[] { -1, 0, 1, 2 })
                {
                    Reset();
                    var attacks = new[] { MidSwing(Unit("a")), MidSwing(Unit("b")), MidSwing(Unit("c")) };
                    foreach (var attack in attacks) { attack.Executor.Kill(true); attack.Executor.Commands.Queue.AddLast(new UnitAttackOfOpportunity { Executor = attack.Executor }); }
                    if (stuck >= 0) attacks[stuck].Executor.Commands.SkipInterrupt = true;
                    var request = save.Request(SaveInfo.SaveType.Quick); var refusals = save.Failures.Count; Frames(10);
                    if (stuck < 0) { True(request.Succeeded && request.Archive == "omitted=0" && Ended.Count == 6, "archive=" + request.Archive + "; ended=" + Ended.Count); continue; }
                    Refused(request, "unit " + stuck + " kept its commands"); True(refusals == 1, "not refused at once"); True(Game.Instance.SaveManager.Snapshots == 0 && Ended.Count == 4, "ended=" + Ended.Count);
                }
            });
            Check("a pair fence that is refused holds the save, and the save writes once it is granted", () =>
            {
                save.FenceRefused = true; var request = save.Request(SaveInfo.SaveType.Quick); Frames(5);
                True(!request.Succeeded && Game.Instance.SaveManager.Snapshots == 0 && save.Failures.Count == 0, "written without its fence");
                save.FenceRefused = false; Frames(10); True(request.Succeeded, "not written once granted");
                Reset(); var attack = MidSwing(Unit("wyvern")); attack.Executor.Kill(true);
                attack.Executor.Commands.AfterInterrupt = () => save.FenceRefused = true;
                request = save.Request(SaveInfo.SaveType.Quick); Frames(5);
                True(Game.Instance.SaveManager.Snapshots == 0 && save.Failures.Count == 0, "the fence was not read again after native events");
                save.FenceRefused = false; Frames(10); True(request.Succeeded, "not written once granted again");
            });
            Check("every pair is suspended for the snapshot and released after it", () =>
            {
                var pair = new GameMountedRelationshipService(); save.WorldRelationships = new[] { pair };
                save.Snapshot();
                True(Game.Instance.SaveManager.PairsSuspended == true && !pair.SaveSerializationSuspended, "snapshot suspension");
            });
            foreach (var type in new[] { SaveInfo.SaveType.Quick, SaveInfo.SaveType.Manual, SaveInfo.SaveType.Auto })
            Check("a world unsettled between the wait and the header refuses only that " + type + " save", () =>
            {
                var request = save.Request(type); var travelled = false;
                LoadingProcess.Instance.StartLoadingProcess(Enumerable.Empty<object>().GetEnumerator(), () => travelled = true);
                save.BeforeHeader = () => NativeSaveEffectBoundary.Projectile = new object();
                Frames(10);
                Refused(request, "late effect"); True(travelled, "the operation queued behind the save was lost");
                save.BeforeHeader = null; NativeSaveEffectBoundary.Projectile = null; save.Failures.Clear();
                var next = save.Request(type, existing: false); Frames(10);
                True(!next.Succeeded || Game.Instance.SaveManager.Warnings.Count == 1, "unreachable");
                True(next.Succeeded && Game.Instance.SaveManager.Written == 1 && NativeMountedArchiveCommit.CommitCount == 0 && save.Idle, "the next save did not recover");
            });
            Check("a stranded attack that appears after the wait is never ended at the header, only refused", () =>
            {
                var attack = MidSwing(Unit("wyvern")); attack.Executor.Descriptor.State.LifeState = UnitLifeState.Conscious;
                attack.IsFinished = true; Game.Instance.State.Units.Insert(0, new UnitEntityData("bystander")); var request = save.Request(SaveInfo.SaveType.Quick);
                save.BeforeHeader = () => { attack.IsFinished = false; attack.Executor.Kill(true); };
                Frames(10);
                Refused(request, "late stranding");
                True(attack.IsRunning && Ended.Count == 0, "the header ended a command");
            });
            Check("a disabled mod leaves a stranded attack alone and saves past it; enabled again, it ends it once", () =>
            {
                var attack = MidSwing(Unit("wyvern")); attack.Executor.Kill(true); save.Enabled = false;
                var request = save.Request(SaveInfo.SaveType.Quick); Frames(10);
                True(request.Succeeded && request.Archive == "omitted=1" && Ended.Count == 0 && attack.IsRunning && save.DeferredSaveCount == 0,
                    "disabled: interrupts=" + Ended.Count + "; archive=" + request.Archive + "; menu=" + Game.Instance.MainMenu);
                True(!save.logger.Lines.Any(l => l.Contains("ended=")) && save.Idle && Admitted(), "disabled: reported or held something");
                save.Enabled = true; save.Snapshot();
                True(Ended.Count == 1 && attack.IsFinished, "enabled again: interrupts=" + Ended.Count);
                save.Enabled = false; save.Snapshot();
                True(Ended.Count == 1, "disabled again: interrupts=" + Ended.Count);
            });
            Check("a mod disabled while a save waits ends nothing and that save still completes", () =>
            {
                var attack = MidSwing(Unit("wyvern")); attack.Executor.Kill(true); NativeSaveEffectBoundary.Projectile = new object();
                var request = save.Request(SaveInfo.SaveType.Quick); Frames(3);
                True(!request.Succeeded && !Admitted(), "precondition");
                save.Enabled = false; NativeSaveEffectBoundary.Projectile = null; Frames(10);
                True(request.Succeeded && request.Archive == "omitted=1" && Ended.Count == 0 && save.Idle, "interrupts=" + Ended.Count + "; failures=" + string.Join(" | ", save.Failures));
            });
            Check("a world replaced, or a battle begun, by a command's end refuses the save before it starts", () =>
            {
                foreach (var replaced in new[] { true, false })
                {
                    Reset();
                    var attack = MidSwing(Unit("wyvern")); attack.Executor.Kill(true);
                    attack.Executor.Commands.AfterInterrupt = () => { if (replaced) Game.Instance.Player = new Player(); else Game.Instance.Player.IsInCombat = true; };
                    var request = save.Request(SaveInfo.SaveType.Quick); Frames(10);
                    Refused(request, "replaced=" + replaced);
                    True(Game.Instance.SaveManager.Snapshots == 0 && save.LastSaveWaitOutcome.ToString() == (replaced ? "WorldReplaced" : "CombatStarted"), "outcome " + save.LastSaveWaitOutcome);
                }
            });
            // Claude review of 2c03c2cd: the disabled route, the rest of the tick that admits a save, and other header failures.
            Check("a disabled mod's save refused during a live effect costs only that save, and the next one is written", () =>
            {
                foreach (var projectile in new[] { true, false })
                {
                    Reset(); save.Enabled = false;
                    var attack = MidSwing(Unit("hunter")); if (projectile) { attack.IsFinished = true; NativeSaveEffectBoundary.Projectile = new object(); }
                    var request = save.Request(SaveInfo.SaveType.Quick); var travelled = false;
                    LoadingProcess.Instance.StartLoadingProcess(Enumerable.Empty<object>().GetEnumerator(), () => travelled = true);
                    Frames(5);
                    Refused(request, "disabled, projectile=" + projectile); True(travelled && Ended.Count == 0, "the operation queued behind was lost");
                    NativeSaveEffectBoundary.Projectile = null; save.Failures.Clear(); Frames(30); save.Snapshot();
                }
            });
            Check("a long cast under way: a disabled mod's save is refused and its slot written once the cast is over, an enabled one waits for it, and with nothing under way both write at once", () =>
            {
                foreach (var enabled in new[] { false, true })
                    foreach (var busy in new[] { true, false })
                    {
                        Reset(); save.Enabled = enabled; var what = "enabled=" + enabled + ", casting=" + busy; UnitUseAbility cast = null;
                        if (busy) { cast = Unit("wizard").Run(new UnitUseAbility { Spell = new AbilityData(), Owed = 4 }); cast.Tick(); }
                        var request = save.Request(SaveInfo.SaveType.Quick); Frames(4);
                        if (!busy) { True(request.Succeeded && request.Archive == "omitted=0", what + ": not written at once"); continue; }
                        if (enabled) { True(!request.Succeeded && save.Failures.Count == 0 && Game.Instance.SaveManager.Snapshots == 0 && !Admitted(), what + ": it does not wait"); Frames(20); True(request.Succeeded && request.Archive == "omitted=0", what + ": not written afterwards"); }
                        else { Refused(request, what); Frames(20); Retried(request, what); }
                        True(cast.Delivered == 4 && cast.Result == UnitCommand.ResultType.Success && Ended.Count == 0, what + ": the cast was changed: " + cast.Delivered);
                    }
            });
            Check("a manual save refused from an open window is written at its old place once the window is closed and all is settled", () =>
            {
                NativeSaveEffectBoundary.Projectile = new object(); Game.Instance.CurrentMode = GameModeType.FullScreenUi;
                var request = save.Request(SaveInfo.SaveType.Manual); Frames(4);
                True(save.Failures.Count == 1 && save.Failures[0].EndsWith("while this window is open. Close it and save again."), "told: " + string.Join(" | ", save.Failures));
                Refused(request, "a manual save from an open window");
                Game.Instance.CurrentMode = GameModeType.Default; NativeSaveEffectBoundary.Projectile = null; Frames(2);
                Retried(request, "after the window was closed");
            });
            Check("a save requested while disabled and refused after enabling costs only that save", () =>
            {
                var attack = MidSwing(Unit("wyvern")); attack.Executor.Kill(true); save.Enabled = false;
                var request = save.Request(SaveInfo.SaveType.Quick); save.Enabled = true; Frames(10);
                Refused(request, "enabled before the header"); True(Ended.Count == 0, "ended outside a wait");
                save.Failures.Clear(); save.Snapshot(); True(attack.IsFinished, "the next save did not end it");
            });
            Check("orders stay held for the rest of the tick that admits a save, and a disabled mod holds none", () =>
            {
                var request = save.Request(SaveInfo.SaveType.Quick);
                True(!Admitted(), "an order could start behind the last readiness check");
                Frames(10); True(request.Succeeded && Admitted(), "the hold outlived the save");
                save.Enabled = false; request = save.Request(SaveInfo.SaveType.Quick); True(Admitted(), "a disabled mod held an order"); Frames(10); True(request.Succeeded, "disabled save");
            });
            foreach (var over in new[] { false, true })
            Check("a battle that begins after a save is admitted refuses it up to the snapshot, already over=" + over, () =>
            {
                foreach (var type in new[] { SaveInfo.SaveType.Quick, SaveInfo.SaveType.Auto })
                    for (var frames = 0; frames < (type == SaveInfo.SaveType.Auto ? 3 : 2); frames++)
                    {
                        Reset();
                        var request = save.Request(type); Frames(frames);
                        Game.Instance.Player.IsInCombat = true; save.ObservePartyCombat(true);
                        True(Admitted(), "the new battle is held");
                        if (over) { Game.Instance.Player.IsInCombat = false; save.ObservePartyCombat(false); }
                        Frames(10); Refused(request, type + " after " + frames + " frame(s)");
                        True(save.Failures[0].Contains("combat began") && Game.Instance.SaveManager.Snapshots == 0, "wrong reason: " + save.Failures[0]);
                    }
            });
            Check("a battle that begins once the snapshot is captured cancels nothing", () =>
            {
                var request = save.Request(SaveInfo.SaveType.Quick);
                while (Game.Instance.SaveManager.Snapshots == 0) Frames(1);
                Game.Instance.Player.IsInCombat = true; save.ObservePartyCombat(true); Frames(10);
                True(request.Succeeded && request.Archive == "omitted=0" && NativeMountedArchiveCommit.CommitCount == 1, "a started writer was cancelled: " + string.Join(" | ", save.Failures));
            });
            foreach (var fence in new[] { false, true })
            Check("any failure while Mounted Combat prepares its part refuses only that save, fence=" + fence, () =>
            {
                var request = save.Request(SaveInfo.SaveType.Quick); var travelled = false;
                LoadingProcess.Instance.StartLoadingProcess(Enumerable.Empty<object>().GetEnumerator(), () => travelled = true);
                save.BeforeHeader = () => { if (fence) save.FenceRefused = true; else throw new InvalidOperationException("capture failed"); };
                Frames(10);
                Refused(request, "header failure"); True(travelled, "the operation queued behind was lost");
                save.BeforeHeader = null; save.FenceRefused = false; save.Failures.Clear(); save.Snapshot();
            });
            Check("a failure after the capture, or while its own error cannot be logged, still restores the previous save", () =>
            {
                foreach (var enabled in new[] { true, false })
                    foreach (var logging in new[] { true, false })
                    {
                        Reset(); save.Enabled = enabled; save.logger.Throws = !logging; Action staged = () => throw new InvalidOperationException("staging failed");
                        save.SaveSnapshotStaged += staged;
                        var request = save.Request(enabled ? SaveInfo.SaveType.Quick : SaveInfo.SaveType.Auto); Frames(10);
                        Refused(request, "staging, enabled=" + enabled + ", logging=" + logging);
                        save.SaveSnapshotStaged -= staged; save.Failures.Clear(); save.Snapshot();
                    }
            });
            Check("a fence lost between admission and the header refuses only that save", () =>
            {
                foreach (var type in new[] { SaveInfo.SaveType.Quick, SaveInfo.SaveType.Auto })
                    for (var frames = 0; frames < (type == SaveInfo.SaveType.Auto ? 3 : 2); frames++)
                    {
                        Reset();
                        var request = save.Request(type); Frames(frames); save.FenceRefused = true; Frames(10);
                        save.FenceRefused = false; Refused(request, type + " after " + frames + " frame(s)"); save.Failures.Clear(); save.Snapshot();
                    }
            });
            // Review of e924463f: the party opens the battle itself, and nobody has noticed yet.
            Func<string, UnitEntityData, UnitEntityData, UnitCommand> order = (kind, by, at) =>
            {
                var command = kind == "attack" ? new UnitAttack() : kind == "other" ? new UnitCommand() : (UnitCommand)new UnitUseAbility { Spell = new AbilityData() };
                if (kind == "harmful") ((UnitUseAbility)command).Spell.Blueprint.EffectOnEnemy = AbilityEffectOnUnit.Harmful;
                command.Executor = by; command.TargetUnit = at; return command;
            };
            Check("the party's opening blow starts at once and retires every exploration save made before it", () =>
            {
                foreach (var kind in new[] { "attack", "attack neutral", "attacked", "harmful", "harmful at a place", "touch" })
                    foreach (var settledFirst in new[] { false, true })
                    {
                        Reset();
                        var hero = Unit("hero"); hero.IsPlayerFaction = true; var foe = Unit("foe"); foe.Neutral = kind == "attack neutral";
                        if (!settledFirst) NativeSaveEffectBoundary.Projectile = new object();
                        var first = save.Request(SaveInfo.SaveType.Quick); var queued = save.Request(SaveInfo.SaveType.Auto);
                        if (!settledFirst) Frames(3);
                        True(!Admitted() && !PatchMethods.SaveCommandStartPrefix(order("other", hero, foe)), kind + ": precondition");
                        True(PatchMethods.SaveCommandStartPrefix(order(kind.Split(' ')[0].Replace("attacked", "attack"), kind == "attacked" ? foe : hero,
                            kind == "attacked" ? hero : kind == "harmful at a place" ? null : foe)), kind + ": the opening blow was held");
                        True(Admitted(), kind + ": the rest of the party stayed held");
                        NativeSaveEffectBoundary.Projectile = null; Frames(20);
                        True(!first.Succeeded && !queued.Succeeded && Game.Instance.SaveManager.Snapshots == 0 && save.Failures.Count == 2 && save.Failures.All(f => f.Contains("combat began")) &&
                            save.Idle && Game.Instance.MainMenu == null && NativePersistenceIsolation.Leases.Count == 0, kind + ": " + string.Join(" | ", save.Failures));
                        Game.Instance.Player.IsInCombat = true; save.ObservePartyCombat(true); save.Failures.Clear(); save.Snapshot();
                    }
            });
            Check("orders that open no battle stay held and cost the save nothing", () =>
            {
                var hero = Unit("hero"); hero.IsPlayerFaction = true; var friend = Unit("friend"); friend.IsPlayerFaction = true; var foe = Unit("foe"); var other = Unit("other");
                NativeSaveEffectBoundary.Projectile = new object(); var request = save.Request(SaveInfo.SaveType.Quick); Frames(2);
                // Healing carries the harmful mark too, for the undead: a cure on oneself, a channel, a mass cure at a place.
                var massCure = order("harmful", hero, null); ((UnitUseAbility)massCure).Spell.Blueprint.EffectOnAlly = AbilityEffectOnUnit.Helpful;
                foreach (var command in new[] { massCure, order("harmful", hero, hero), order("other", hero, foe), order("helpful", hero, null), order("harmful", hero, friend), order("helpful", hero, hero), order("attack", foe, other), order("harmful", foe, null), order("attack", hero, null) })
                    True(!PatchMethods.SaveCommandStartPrefix(command), "admitted " + command.GetType().Name + " by " + command.Executor.Name);
                NativeSaveEffectBoundary.Projectile = null; Frames(10); True(request.Succeeded && save.Failures.Count == 0, "the save was lost");
            });
            Check("a save made during combat keeps its hold on that battle's attacks", () =>
            {
                var hero = Unit("hero"); hero.IsPlayerFaction = true; Game.Instance.Player.IsInCombat = true; save.ObservePartyCombat(true);
                NativeSaveEffectBoundary.Projectile = new object(); var request = save.Request(SaveInfo.SaveType.Quick); Frames(2);
                True(!PatchMethods.SaveCommandStartPrefix(order("attack", hero, Unit("foe"))), "a deliberate combat save lost its hold");
                NativeSaveEffectBoundary.Projectile = null; Frames(10); True(request.Succeeded, "the combat save was lost");
            });
            Check("a failed travel autosave reports once, claims nothing and leaves the area unload queued", () =>
            {
                Game.Instance.SaveManager.WorkerFails = true;
                var request = save.Request(SaveInfo.SaveType.Auto); var travelled = false;
                LoadingProcess.Instance.StartLoadingProcess(Enumerable.Empty<object>().GetEnumerator(), () => travelled = true);
                Frames(10);
                True(!request.Succeeded && save.Failures.Count == 1 && NativeMountedArchiveCommit.CommitCount == 0 && request.Archive == "previous archive" && travelled && save.Idle &&
                    Game.Instance.MainMenu == null, "failures=" + save.Failures.Count + "; travelled=" + travelled + "; menu=" + Game.Instance.MainMenu);
            });
            // KI03B2: one row for each order the player can give while a save waits outside combat.
            Check("the waiting order table: what starts, what is held, and what each costs the save", () =>
            {
                foreach (var row in new[] { "attack|foe|yields", "attack|neutral|yields", "harmful|foe|yields", "touch|foe|starts", "harmful|place|yields", "warding|place|yields", "challenge|foe|yields",
                    "healing|friend|holds", "harmful|friend|holds", "healing|place|holds", "channel|self|holds", "burst|self|holds", "harmful|neutral|holds", "walk|foe|holds", "scripted|foe|holds", "reaction|foe|starts" })
                {
                    Reset(); var cell = row.Split('|');
                    var hero = Unit("hero"); hero.IsPlayerFaction = true; var friend = Unit("friend"); friend.IsPlayerFaction = true; var foe = Unit("foe"); var neutral = Unit("neutral"); neutral.Neutral = true;
                    var at = cell[1] == "foe" ? foe : cell[1] == "neutral" ? neutral : cell[1] == "friend" ? friend : cell[1] == "self" ? hero : null;
                    var command = cell[0] == "reaction" ? new UnitAttackOfOpportunity { Executor = hero, TargetUnit = foe } : cell[0] == "scripted" ? order("attack", foe, neutral) :
                        order(cell[0] == "attack" ? "attack" : cell[0] == "walk" ? "other" : cell[0] == "challenge" ? "ability" : "harmful", hero, at);
                    // The second half of a spell already cast: the game's own held touch with this very ability.
                    if (cell[0] == "touch") hero.Touch = new UnitPartTouch { Ability = new Ability { Data = ((UnitUseAbility)command).Spell } };
                    if (cell[0] == "healing" || cell[0] == "channel") ((UnitUseAbility)command).Spell.Blueprint.EffectOnAlly = AbilityEffectOnUnit.Helpful;
                    NativeSaveEffectBoundary.Projectile = new object(); var request = save.Request(SaveInfo.SaveType.Quick); Frames(2);
                    var started = PatchMethods.SaveCommandStartPrefix(command);
                    True(started == (cell[2] != "holds"), row + ": started=" + started);
                    if (cell[2] == "starts")
                    {
                        hero.Run(command); True(!Admitted(), row + ": the rest is no longer held");
                        NativeSaveEffectBoundary.Projectile = null; Frames(1); True(!request.Succeeded && !command.IsFinished && Game.Instance.SaveManager.Snapshots == 0, row + ": the save did not wait for it");
                        Frames(10); True(command.Delivered == 1 && command.IsFinished && request.Succeeded && request.Archive == "omitted=0", row + ": delivered " + command.Delivered + ", written=" + request.Succeeded);
                    }
                    NativeSaveEffectBoundary.Projectile = null; Frames(10);
                    True(request.Succeeded == (cell[2] != "yields") && save.Idle && Admitted(), row + ": written=" + request.Succeeded + "; " + string.Join(" | ", save.Failures));
                    True(cell[2] != "yields" || save.Failures.Count == 1 && save.Failures[0].Contains("combat began"), row + ": the player is not told");
                }
            });
            Check("an opening attack that a later guard refuses still ends the waiting save, which is said, and the retry is written", () =>
            {
                var hero = Unit("hero"); hero.IsPlayerFaction = true; var foe = Unit("foe"); NativeSaveEffectBoundary.Projectile = new object();
                var request = save.Request(SaveInfo.SaveType.Quick); Frames(2);
                PatchMethods.ChargeRefuses = true;
                try { True(!PatchMethods.SaveCommandStartPrefix(order("attack", hero, foe)), "the guard was passed over"); } finally { PatchMethods.ChargeRefuses = false; }
                NativeSaveEffectBoundary.Projectile = null; Frames(10); Refused(request, "a refused opener");
                Retried(request, "after a refused opener");
            });
            Check("a reaction that starts in the tick that admits a save is kept: that save is refused, the blow lands once and the retry is written", () =>
            {
                // At once: nothing waited, the save is admitted and its writer has not made a step. Late: as the header is being written.
                foreach (var late in new[] { false, true })
                {
                    Reset(); var hero = Unit("hero"); hero.IsPlayerFaction = true; UnitAttackOfOpportunity reaction = null;
                    Action react = () => { if (reaction != null) return; reaction = new UnitAttackOfOpportunity(); True(PatchMethods.SaveCommandStartPrefix(reaction), "the reaction was held, late=" + late); hero.Run(reaction); };
                    var request = save.Request(SaveInfo.SaveType.Quick);
                    if (late) save.BeforeHeader = react;
                    else { True(!Admitted() && Game.Instance.SaveManager.Sequence == 0, "an ordinary order is not held between admission and the first step"); react(); True(!Admitted(), "the reaction lifted the hold for others"); }
                    Frames(4); True(!request.Succeeded && save.Failures.Count == 1 && !reaction.IsFinished && reaction.Result != UnitCommand.ResultType.Interrupt, "the reaction was cut short, or the save claims success, late=" + late);
                    True(request.Archive == "previous archive" && save.Idle && Game.Instance.MainMenu == null, "the refusal left something behind, late=" + late);
                    Frames(6); True(reaction.Delivered == 1 && reaction.IsFinished, "the reaction landed " + reaction.Delivered + " times, late=" + late);
                    Refused(request, "a reaction, late=" + late);
                    Retried(request, "after a reaction, late=" + late);
                }
            });
            Check("ending a dead caster's spell asks for no pause, and every other pause stays", () =>
            {
                Func<UnitEntityData, UnitUseAbility> casting = by => { var spell = by.Run(new UnitUseAbility { Spell = new AbilityData(), Owed = 3 }); spell.Tick(); return spell; };
                foreach (var pause in new[] { "nobody", "the player", "a handler", "a battle" })
                {
                    Reset(); AutoPause = true; var caster = Unit("caster"); var spell = casting(caster); caster.Kill(final: true);
                    if (pause == "a handler") caster.Commands.AfterInterrupt = () => Game.Instance.IsPaused = true;
                    if (pause == "a battle") caster.Commands.AfterInterrupt = () => Game.Instance.IsPaused = Game.Instance.Player.IsInCombat = true;
                    Game.Instance.IsPaused = pause == "the player"; var request = save.Request(SaveInfo.SaveType.Quick); Frames(10);
                    True(spell.IsFinished && Ended.Count == 1 && Game.Instance.IsPaused == (pause != "nobody"), pause + ": paused=" + Game.Instance.IsPaused);
                    True(request.Succeeded == (pause != "a battle"), pause + ": written=" + request.Succeeded);
                    // The player's wish counts again for the next spell, of the same caster too.
                    Game.Instance.IsPaused = false; caster.Resurrect(); casting(caster).Interrupt(); True(Game.Instance.IsPaused, pause + ": a later interruption asks for no pause");
                }
            });
            Check("the guard of the unload sees a save that waits, writes or stands in the queue, and nothing else", () =>
            {
                Func<bool> refused = () => NativeDeferredSave.HasOwned(LoadingProcess.Instance);
                True(!refused(), "refused in peace");
                NativeSaveEffectBoundary.Projectile = new object(); save.Request(SaveInfo.SaveType.Quick); True(refused(), "allowed while a save waits");
                NativeSaveEffectBoundary.Projectile = null; Frames(1); True(refused(), "allowed while a save is written"); Frames(10); True(!refused(), "refused after the save");
                LoadingProcess.Instance.StartLoadingProcess(new object[3].AsEnumerable().GetEnumerator(), null); True(!refused(), "refused for the game's own loading");
                save.Request(SaveInfo.SaveType.Auto); True(refused(), "allowed while a save is queued"); LoadingProcess.Instance.StopAll(); True(!refused(), "refused after the queue was dropped");
            });
            // KI03A2: a scene puts up its own loading screen, or fades out, while two saves wait.
            foreach (var died in new[] { false, true })
                Check(died ? "a dead attacker holds neither of two autosaves when a scene puts up a loading screen" :
                    "two autosaves that wait for a living attacker are refused by name when a scene puts up a loading screen, and neither reaches the writer", () =>
                {
                    var manager = Game.Instance.SaveManager; var amiri = Unit("Amiri"); var attack = MidSwing(amiri);
                    if (died) amiri.Kill(final: true);
                    Requested first = save.Request(SaveInfo.SaveType.Auto), second = save.Request(SaveInfo.SaveType.Auto);
                    LoadingProcess.Instance.IsManualLoadingScreenActive = true; Frames(12);
                    if (died) { True(first.Succeeded && second.Succeeded && manager.Snapshots == 2 && save.Failures.Count == 0 && attack.IsFinished, "written=" + manager.Snapshots + "; " + string.Join(" | ", save.Failures)); return; }
                    True(!first.Succeeded && !second.Succeeded && manager.Sequence == 0 && manager.Snapshots == 0 && first.Archive == "previous archive" && second.Archive == "previous archive" && manager.Saves.Count == 2,
                        "a request reached the writer: " + manager.Sequence);
                    True(save.Failures.Count == 2 && save.Failures.All(f => f.Contains("loading screen") && f.Contains("Command")) && save.logger.Lines.Count(l => l.Contains("outcome=LoadingScreen")) == 2 &&
                        save.logger.Lines.Any(l => l.Contains("ended: request=1;")) && save.logger.Lines.Any(l => l.Contains("ended: request=2;")), "outcomes: " + string.Join(" | ", save.Failures.Concat(save.logger.Lines)));
                    True(save.Idle && Admitted() && Game.Instance.MainMenu == null && !LoadingProcess.Instance.LockedNotification, "something stayed held");
                    // The way back: the scene ends, the attack lands every hit it owed, and the next save and the next fight are ordinary.
                    LoadingProcess.Instance.IsManualLoadingScreenActive = false; Frames(10);
                    True(attack.Delivered == 3 && attack.IsFinished, "the attack lost a hit: " + attack.Delivered);
                    var retry = save.Request(SaveInfo.SaveType.Quick); Frames(10);
                    True(retry.Succeeded && manager.Snapshots == 1 && retry.Archive == "omitted=0" && manager.Saves.Count == 3, "the retry was not written once");
                    Game.Instance.Player.IsInCombat = true; save.ObservePartyCombat(true);
                    True(Admitted(), "the next fight could not start an order");
                    var fight = save.Request(SaveInfo.SaveType.Quick); Frames(10);
                    True(fight.Succeeded && manager.Snapshots == 2, "a save in the next fight was lost");
                });
            Check("saves the game drops on the way to the main menu each end by name, the queued one too, and free everything", () =>
            {
                var manager = Game.Instance.SaveManager; MidSwing(Unit("Amiri"));
                Requested first = save.Request(SaveInfo.SaveType.Quick), second = save.Request(SaveInfo.SaveType.Manual);
                Frames(2); LoadingProcess.Instance.StopAll();
                True(!first.Succeeded && !second.Succeeded && manager.Sequence == 0 && first.Archive == "previous archive" && second.Archive == "previous archive", "a dropped save was written");
                True(save.logger.Lines.Count(l => l.Contains("ended: request=1;") && l.Contains("outcome=Cancelled")) == 1 && save.logger.Lines.Count(l => l.Contains("before its turn: request=2;")) == 1 &&
                    !save.logger.Lines.Any(l => l.Contains("before its turn: request=1;")), "ends: " + string.Join(" | ", save.logger.Lines));
                True(save.Idle && Admitted() && save.Failures.Count == 0, "something stayed held");
                Game.Instance.State.Units.Clear(); save.Snapshot();
                True(!save.logger.Lines.Any(l => l.Contains("request=3;") && (l.Contains("before its turn") || l.Contains("dropped"))), "a written save was reported as dropped");
            });
            // KI03A3: between the end of the wait and the first member of the archive there is a whole frame, for an autosave a second one.
            foreach (var died in new[] { false, true })
                foreach (var auto in new[] { false, true })
                    foreach (var frames in new[] { 0, 1, 2 })
                        Check("a save dropped " + frames + " frame(s) after its wait ends once, by name, and the old one is listed again, auto=" + auto + ", dead attacker=" + died, () =>
                        {
                            var manager = Game.Instance.SaveManager;
                            if (died) { var amiri = Unit("Amiri"); MidSwing(amiri); amiri.Kill(final: true); }
                            var request = save.Request(auto ? SaveInfo.SaveType.Auto : SaveInfo.SaveType.Quick); Frames(frames);
                            var written = NativeMountedArchiveCommit.CommitCount == 1;
                            True(written == (frames == 2 && !auto), "another moment than this case is about");
                            if (frames == 2 && auto) True(!manager.Saves.Contains(request.Save) && LoadingProcess.Instance.LockedNotification && manager.Saves.Count == 1, "the new save is not listed yet");
                            LoadingProcess.Instance.StopAll();
                            var ends = save.logger.Lines.Where(l => l.Contains("request=1;") && (l.Contains("dropped") || l.Contains("ended"))).ToArray();
                            True(ends.Length == 1 && ends[0].Contains("was dropped by the game after its wait") && (written ? ends[0].Contains("; The save was written and that archive is complete") : ends[0].EndsWith("; nothing was written.")), "ends: " + string.Join(" | ", ends));
                            True(!request.Succeeded && save.Idle && Admitted() && save.Failures.Count == 0 && !LoadingProcess.Instance.LockedNotification && NativePersistenceIsolation.Leases.Count == 0, "something stayed held");
                            if (written) return;
                            True(request.Archive == "previous archive" && manager.Saves.Count == 1 && ReferenceEquals(manager.Saves[0], request.Save) && manager.Snapshots == 0 && manager.Warnings.Count == 0, "the old save is not as it was");
                            var retry = save.Request(SaveInfo.SaveType.Quick); Frames(10);
                            True(retry.Succeeded && manager.Snapshots == 1 && manager.Saves.Count == 2, "the retry was not written once");
                        });
            // KI03A3: a first save has no archive to replace. The game writes it in place and counts no replacement, so its outcome is read from its own worker.
            foreach (var first in new[] { true, false })
                foreach (var held in new[] { false, true })
                    foreach (var end in new[] { "written", "failed", "fault", "lost" })
                        Check("a save dropped while or after it is written is told by what its worker did, first=" + first + ", still writing=" + held + ", " + end, () =>
                        {
                            var manager = Game.Instance.SaveManager; manager.WorkerHeld = held; manager.WorkerFails = end == "failed"; manager.OutputLost = end == "lost";
                            if (end == "fault") manager.WorkerFault = new InvalidOperationException("the worker broke after its write");
                            var request = save.Request(SaveInfo.SaveType.Manual, existing: !first); Frames(2);
                            True(held == (manager.FinishWorker != null) && manager.Snapshots == 1, "another moment than this case is about");
                            LoadingProcess.Instance.StopAll();
                            Func<string, int> told = text => save.logger.Lines.Count(l => l.Contains("request=1;") && l.Contains(text));
                            True(told("was dropped by the game after its wait") == 1, "ends: " + string.Join(" | ", save.logger.Lines));
                            if (held)
                            {
                                True(told("is being written and cannot be stopped") == 1 && !save.Idle, "the worker was let go");
                                save.Drain(); True(!save.Idle && !save.Notices.Any(n => n.StartsWith("Interrupted save")), "an outcome before the worker ended");
                                manager.FinishWorker(); save.Drain(); save.Drain();
                            }
                            var said = held ? string.Join(" | ", save.Notices.Where(n => n.StartsWith("Interrupted save"))) : save.logger.Lines.Single(l => l.Contains("was dropped"));
                            var is_written = said.Contains("The save was written and that archive is complete"); var unsure = said.Contains("could not be confirmed");
                            // A replacement is its own proof: what its worker does afterwards un-writes nothing. A first write has only its worker and its file.
                            var expected = end == "failed" ? "not" : end == "lost" ? "unsure" : end == "fault" && first ? "unsure" : "written";
                            True(expected == (is_written ? "written" : unsure ? "unsure" : "not") && (is_written || unsure || said.Contains("Save did not complete")), expected + " was told as: " + said);
                            True(!said.Contains(" | ") && NativeMountedArchiveCommit.CommitCount == (first || end == "failed" ? 0 : 1) && !request.Succeeded && save.Completed == 0, "told twice, counted wrongly or called a success");
                            if (held) True(save.LastDrainedSavePath == (is_written ? manager.Saves.Single().FolderName : null), "the path: " + save.LastDrainedSavePath);
                            if (is_written) True(System.IO.File.ReadAllText(manager.Saves.Single().FolderName) == "omitted=0", "the archive is not the one that was told");
                            if (end == "failed" && !first) True(request.Archive == "previous archive" && said.Contains("the previous complete save is unchanged"), "the old save is not as it was");
                            True(save.Idle && Admitted() && save.Failures.Count == 0, "something stayed held");
                            manager.WorkerHeld = manager.WorkerFails = manager.OutputLost = false; manager.WorkerFault = null; save.Snapshot();
                        });
            // The same save when letting go of the controls fails once: the outcome is told all the same, once, and only what failed is tried again.
            foreach (var first in new[] { true, false })
                foreach (var held in new[] { false, true })
                    Check("a dropped save whose cleanup fails once is still told by name, once, and is released later, first=" + first + ", still writing=" + held, () =>
                    {
                        var manager = Game.Instance.SaveManager; manager.WorkerHeld = held;
                        var request = save.Request(SaveInfo.SaveType.Manual, existing: !first); Frames(2); save.controls.EndFails = 1;
                        LoadingProcess.Instance.StopAll();
                        if (held) { manager.FinishWorker(); save.Drain(); }
                        Func<string[]> outcomes = () => save.logger.Lines.Concat(save.Notices).Where(l => l.Contains("The save was written and that archive is complete")).ToArray();
                        True(outcomes().Length == 1 && save.controls.EndFails == 0, "outcomes: " + string.Join(" | ", save.logger.Lines.Concat(save.Notices).Concat(save.Failures)));
                        True(!save.Idle && save.controls.Serializing && !request.Succeeded && save.Completed == 0, "the failed cleanup was forgotten, or the save called a success");
                        True(save.Failures.Count == (held ? 0 : 1), "the failure of the cleanup: " + string.Join(" | ", save.Failures));
                        save.Drain(); save.Drain();
                        True(save.Idle && Admitted() && outcomes().Length == 1 && save.Completed == 0, "not released once, or told again");
                        manager.WorkerHeld = false; save.Snapshot();
                    });
            // Before the controls are held there is nothing to let go of; afterwards letting go can fail as well.
            foreach (var held in new[] { false, true })
                Check("a save whose own writer fails is a fault, not a drop, " + (held ? "after the controls are held, and the cleanup fails with it" : "before the controls are held"), () =>
                {
                    Action fails = () => { throw new NullReferenceException("the header broke"); };
                    if (held) { save.SaveSnapshotStaged += fails; save.controls.EndFails = 1; } else save.BeforeHeader = fails;
                    var request = save.Request(SaveInfo.SaveType.Manual); Frames(4);
                    // The injections are checked before anything is put back.
                    True(save.controls.EndFails == 0 && save.controls.Serializing == held, "the cleanup did not fail as meant: " + save.controls.EndFails + ", held=" + save.controls.Serializing);
                    True(!request.Succeeded && save.Completed == 0 && save.Failures.Concat(save.logger.Lines).Any(l => l.Contains("the header broke")), "the fault was not told: " + string.Join(" | ", save.Failures.Concat(save.logger.Lines)));
                    True(!save.logger.Lines.Concat(save.Notices).Any(l => l.Contains("dropped")), "a fault was told as a drop: " + string.Join(" | ", save.logger.Lines));
                    True(save.Idle != held, "the cleanup is " + (held ? "no longer owned" : "still owned"));
                    save.BeforeHeader = null; save.SaveSnapshotStaged -= fails; save.Drain();
                    True(save.Idle && !save.controls.Serializing && Admitted(), "something stayed held");
                });
            foreach (var late in new[] { false, true })
                Check("saves queued behind a loading that fails each end by name and nothing is written, in its callback=" + late, () =>
                {
                    var manager = Game.Instance.SaveManager; var foreign = new Foreign();
                    LoadingProcess.Instance.StartLoadingProcess(late ? Enumerable.Empty<object>().GetEnumerator() : Failing(), () => { throw new InvalidOperationException("the area is broken"); });
                    Requested first = save.Request(SaveInfo.SaveType.Auto), second = save.Request(SaveInfo.SaveType.Manual);
                    LoadingProcess.Instance.StartLoadingProcess(foreign, null);
                    Frames(1);
                    True(Game.Instance.MainMenu == "the area is broken", "the game's own failure changed: " + Game.Instance.MainMenu);
                    True(Enumerable.Range(1, 2).All(n => save.logger.Lines.Count(l => l.Contains("before its turn: request=" + n + ";")) == 1) && save.logger.Lines.Count == 2, "ends: " + string.Join(" | ", save.logger.Lines));
                    True(!first.Succeeded && !second.Succeeded && manager.Sequence == 0 && first.Archive == "previous archive" && second.Archive == "previous archive" && manager.Saves.Count == 2 && !foreign.Disposed, "a dropped save was written, or a foreign loading was touched");
                    True(save.Idle && Admitted() && save.Failures.Count == 0 && !LoadingProcess.Instance.IsLoadingInProcess, "something stayed held");
                    Game.Instance.MainMenu = null; save.Snapshot();
                });
            Check("a travel save holds the area it was made in, whether it is written before the exit, after the arrival, or refused", () =>
            {
                Action<string> travel = to => LoadingProcess.Instance.StartLoadingProcess(Enumerable.Empty<object>().GetEnumerator(), () => Game.Instance.Place = to);
                var manager = Game.Instance.SaveManager; var attack = MidSwing(Unit("Amiri"));
                var departure = save.Request(SaveInfo.SaveType.Auto); travel("the new area"); var late = save.Request(SaveInfo.SaveType.Quick);
                Frames(2); True(!departure.Succeeded && Game.Instance.Place == "the old area", "the area was left before its save was written");
                Frames(20); True(departure.Succeeded && late.Succeeded && attack.Delivered == 3 && string.Join(",", manager.Places) == "the old area,the new area", "places: " + string.Join(",", manager.Places));
                // The departure save is refused: the party still travels, and nothing of the area left behind is written afterwards.
                MidSwing(Unit("Valerie")); var refused = save.Request(SaveInfo.SaveType.Auto); travel("the third area"); var arrival = save.Request(SaveInfo.SaveType.Auto);
                Game.Instance.CurrentMode = GameModeType.Dialog; Frames(1); Game.Instance.CurrentMode = GameModeType.Default; Frames(20);
                True(!refused.Succeeded && refused.Archive == "previous archive" && save.Failures.Count == 1 && Game.Instance.Place == "the third area" && arrival.Succeeded &&
                    manager.Places.Count == 3 && manager.Places[2] == "the third area", "places: " + string.Join(",", manager.Places) + "; " + string.Join(" | ", save.Failures));
            });
            Console.WriteLine("STRANDED COMMAND ACTUAL METHODS PASS=" + pass + " FAIL=" + fail + "; induced stall over a modelled engine; no native gameplay claim");
            return fail == 0 ? 0 : 1;
        }
    }
}
