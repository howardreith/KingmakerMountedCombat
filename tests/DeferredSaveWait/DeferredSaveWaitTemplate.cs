// Focused regression for the 2026-11-22 post-combat save and door incident.
// The production members marked __...__ are spliced in verbatim by
// scripts/Test-DeferredSaveWait.ps1: the deferred wait itself, its readiness
// result type and observers, the native loading-queue adapter (activation,
// tick retirement, Waiting) and the command hold. Only game objects and the
// readiness evaluation are fakes. No native gameplay claim is made here.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using KingmakerMountedCombat.Domain;

namespace Kingmaker.GameModes { enum GameModeType { None, Default, GlobalMap, Dialog, Pause, FullScreenUi, EscMode, Cutscene, Rest } }

namespace KingmakerMountedCombat.Integration
{
    using Kingmaker.GameModes;

    class Player { internal bool IsInCombat; }
    class Game
    {
        internal static Game Instance = new Game();
        internal Player Player = new Player();
        internal GameModeType CurrentMode = GameModeType.Default;
        internal bool IsPaused;
    }
    class ILoadingScreen { }
    class LoadingProcess
    {
        internal static LoadingProcess Instance = new LoadingProcess();
        internal bool IsManualLoadingScreenActive;
        internal object CurrentProcess;
        internal bool IsLoadingInProcess
        {
            get { var result = CurrentProcess != null; PatchMethods.DeferredSaveLoadingPostfix(this, ref result); return result; }
        }
    }
    class UnitEntityData { }
    class UnitCommand { }
    class DoorCommand : UnitCommand { }
    class ReactionCommand : UnitCommand { }
    class SaveInfo { internal enum SaveType { Manual, Quick, Auto } internal SaveType Type = SaveType.Quick; internal string Name = "Quicksave1"; }
    class SaveScope { internal Action RequireOwnBattle, RecoverRefusedHeader; internal bool Began; internal string Json; internal SaveInfo Requested = new SaveInfo(), Prepared; }
    class SaveWaitFault { internal bool Active; }
    class Logger
    {
        internal readonly List<string> Lines = new List<string>();
        internal bool Throws;
        internal void Exception(string line, Exception error) => Info(line + ": " + error.Message);
        internal void Info(string line) { if (Throws) throw new InvalidOperationException("logger failed"); Lines.Add(line); }
    }

    // Writer stands in for the native SaveRoutine wrapped by the scope; its
    // first step marks the scope begun exactly as the production scope does.
    static class Clock { internal static double Now; }

    class Writer : IEnumerator<object>
    {
        private readonly SaveScope scope;
        internal int Moves, Disposals;
        internal bool ThrowOnMove, ThrowOnDispose;
        internal Writer(SaveScope scope) { this.scope = scope; }
        public object Current => null;
        public bool MoveNext() { if (ThrowOnMove) throw new InvalidOperationException("native writer step failed"); scope.Began = true; return ++Moves < 2; }
        public void Reset() { throw new NotSupportedException(); }
        public void Dispose() { Disposals++; if (ThrowOnDispose) throw new InvalidOperationException("writer dispose failed"); }
    }

    class Persistence
    {
        internal int DeferredSaveCount, Released, Fences;
        internal readonly List<string> Notices = new List<string>();
        internal readonly Logger logger = new Logger();
        internal SaveWaitBlockerKind Blocker;
        internal object Subject;
        internal string Reason;
        internal string Summary = "current actions";
        internal string Condition = "condition";
        internal bool ThrowReadiness, ThrowNotice;
        private long saveWaitSequence;

        // The production clock is a Stopwatch per request; this one is deterministic.
        private Func<double> SaveWaitClock() => () => Clock.Now;
        private bool AcquireWorldSaveFence(SaveScope scope) { Fences++; return true; }
        private void ReleaseUnstartedSaveFence(SaveScope scope) { Released++; }
        private void NotifySaveStatus(string message) { if (ThrowNotice) throw new InvalidOperationException("notice failed"); Notices.Add(message); }
        private SaveReadiness EvaluateSaveEffects()
        {
            if (ThrowReadiness) throw new InvalidOperationException("readiness probe failed");
            return Blocker == SaveWaitBlockerKind.None ? default(SaveReadiness) : new SaveReadiness { Kind = Blocker, Subject = Subject, Reason = Reason };
        }
        // The retirement itself runs on the actual route in StrandedCommandTemplate.cs. Here it stands for "other code ran".
        internal Func<bool> Retire;
        private bool RetireStrandedCommands() => Retire?.Invoke() ?? false;
        private SaveReadiness EvaluateSnapshotReadiness() => EvaluateSaveEffects();
        private string SummarizeReadiness(SaveReadiness readiness) => Summary;
        private string DescribeReadiness(SaveReadiness readiness) => "fake=" + readiness.Kind + "; at=" + Clock.Now.ToString("0.00");
        private string ConditionOfReadiness(SaveReadiness readiness) => Condition;

        internal DeferredSaveEnumerator<object> Wrap(out Writer writer, SaveInfo.SaveType type = SaveInfo.SaveType.Quick)
        {
            var scope = new SaveScope { Requested = new SaveInfo { Type = type, Name = type == SaveInfo.SaveType.Quick ? "Quicksave1" : type + "1" } };
            writer = new Writer(scope);
            return (DeferredSaveEnumerator<object>)DeferNativeSave(writer, null, scope);
        }

__READINESS_TYPE__
__COMBAT_MEMBERS__
        private SaveScope drainingSave = null;
        private Exception DescribeOutcome(SaveScope scope, string detail) => new Exception("of no interest here");
__DEFER_METHOD__
__OBSERVE_METHOD__
__END_METHOD__
__OUTCOME_PROPERTY__
    }

    static class MountedPatchController
    {
        internal static readonly List<string> NativeLoadingFailures = new List<string>();
        internal static void ReportFailedNativeLoading(Exception exception) { NativeLoadingFailures.Add(exception.Message); }
    }

    // The opening attack runs on the actual route in StrandedCommandTemplate.cs.
    class BridgePersistence { internal bool Enabled = true, CombatRestorationPending; internal bool YieldToOpeningAttack(UnitCommand command) => false; }
    class BridgeControls { internal bool OwnsUnsettledRelationshipShell(UnitCommand command) => false; }
    class BridgeTurn { internal bool MayStartNativePreparationDuringSave(UnitCommand command) => false; }
    static class PatchBridge
    {
        internal static BridgePersistence Persistence = new BridgePersistence();
        internal static BridgeControls NativeControls = new BridgeControls();
        internal static BridgeTurn UnifiedTurn = new BridgeTurn();
    }
    static class NativeSaveEffectBoundary { internal static bool MayStartDuringWait(UnitCommand command) => command is ReactionCommand; }

    static class PatchMethods
    {
        internal static bool ChargeExecutionPrefix(UnitCommand command) => true;
__PATCH_METHODS__
    }

    // The native LoadingProcess adapter. The queue record is the enumerator
    // itself here, so Enumerator() is the identity and retirement mirrors the
    // production condition without the reflective callback write.
    static class NativeDeferredSave
    {
        internal static int Screens;
        internal static bool ThrowScreen;
        internal static readonly List<string> Retired = new List<string>();
        private static readonly FieldInfo Current = typeof(LoadingProcess).GetField("CurrentProcess", BindingFlags.Instance | BindingFlags.NonPublic);
        private static readonly MethodInfo ShowScreen = typeof(NativeDeferredSave).GetMethod("Screen", BindingFlags.Static | BindingFlags.NonPublic);
        private static void Screen(ILoadingScreen screen) { if (ThrowScreen) throw new InvalidOperationException("loading screen start failed"); Screens++; }
        private static IEnumerator Enumerator(object queued) => queued as IEnumerator;
        private static bool RetireFailedSave(object record, DeferredSaveEnumerator<object> operation, Exception exception)
        {
            if (record == null || operation == null || (!operation.FailedBeforeSerialization && !operation.FailedAfterNativeCleanup) ||
                !ReferenceEquals(Enumerator(record), operation)) return false;
            Retired.Add(exception.Message);
            return true;
        }
__NATIVE_METHODS__
    }

    static class Program
    {
        static int pass, fail;

        static void Check(string name, Action test)
        {
            Game.Instance = new Game();
            LoadingProcess.Instance = new LoadingProcess();
            PatchBridge.Persistence = new BridgePersistence();
            NativeDeferredSave.Screens = 0;
            NativeDeferredSave.ThrowScreen = false;
            Clock.Now = 0;
            NativeDeferredSave.Retired.Clear();
            MountedPatchController.NativeLoadingFailures.Clear();
            try { test(); pass++; Console.WriteLine("PASS " + name); }
            catch (Exception exception) { fail++; Console.WriteLine("FAIL " + name + " :: " + exception.Message); }
        }

        static void True(bool condition, string message) { if (!condition) throw new Exception(message); }

        // Native StartLoadingProcessInternal: the (transpiled) screen call, then m_CurrentProcess.
        static void Activate(DeferredSaveEnumerator<object> operation)
        {
            NativeDeferredSave.StartScreen(LoadingProcess.Instance, new ILoadingScreen(), operation);
            LoadingProcess.Instance.CurrentProcess = operation;
        }

        // Native TickLoading's MoveNext through the production adapter; false ends the record.
        static bool Tick(DeferredSaveEnumerator<object> operation)
        {
            var running = NativeDeferredSave.MoveNext(operation, LoadingProcess.Instance);
            if (!running) LoadingProcess.Instance.CurrentProcess = null;
            return running;
        }

        static bool DoorAdmitted() => PatchMethods.SaveCommandStartPrefix(new DoorCommand());
        static string Lines(Persistence persistence) => string.Join(" | ", persistence.logger.Lines);

        static int Main()
        {
            Check("an idle world serializes at once: no wait, no notice, no hold once it writes, no wait lines", () =>
            {
                var persistence = new Persistence();
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                True(!operation.Waiting && operation.SerializationStarted && NativeDeferredSave.Screens == 1, "idle save did not serialize at once");
                True(persistence.DeferredSaveCount == 0 && persistence.Notices.Count == 0 && persistence.logger.Lines.Count == 0,
                    "idle save waited, notified or logged a wait: " + Lines(persistence));
                // Until the writer's first step an order is held (StrandedCommandTemplate.cs); from then on it is not.
                True(Tick(operation) && writer.Moves == 1 && DoorAdmitted(), "a door command was held although no save waits");
                while (Tick(operation)) { }
                True(writer.Disposals == 1 && persistence.Released == 0 && persistence.LastSaveWaitOutcome == SaveWaitOutcome.ReadyToSerialize &&
                    persistence.logger.Lines.Count == 0, "idle save cleanup changed or a settled-at-once wait logged");
            });

            Check("a menu opened during the wait refuses before serialization and names the menu and the blocker", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Projectile, Subject = new object(), Summary = "Leinna's AcidSplash projectile" };
                Game.Instance.IsPaused = true;
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                True(operation.Waiting && NativeDeferredSave.Screens == 0 && persistence.DeferredSaveCount == 1 && persistence.Notices.Count == 1,
                    "blocked save did not enter its wait");
                True(!Game.Instance.IsPaused && !LoadingProcess.Instance.IsLoadingInProcess, "waiting world was paused or reported as loading");
                True(!DoorAdmitted() && PatchMethods.SaveCommandStartPrefix(new ReactionCommand()),
                    "the hold did not hold an ordinary door command while still admitting a charged reaction");
                True(Tick(operation) && operation.Waiting, "the wait ended while its blocker remained");
                Game.Instance.CurrentMode = GameModeType.EscMode;
                True(!Tick(operation), "refused wait kept its native record running");
                True(NativeDeferredSave.Retired.Count == 1, "the refusal was not retired as a failed save");
                var message = NativeDeferredSave.Retired[0];
                True(message.Contains("the game menu opened") && message.Contains("Leinna's AcidSplash projectile") &&
                    message.IndexOf("native world changed", StringComparison.Ordinal) < 0, "refusal misnamed: " + message);
                True(writer.Moves == 0 && writer.Disposals == 1 && persistence.Released == 1 && persistence.LastSaveWaitOutcome == SaveWaitOutcome.ModeChanged,
                    "the refused request serialized, leaked its fence or recorded the wrong outcome");
                True(Game.Instance.IsPaused, "an initially paused save did not restore the pause");
                True(DoorAdmitted(), "a door command stayed held after the request retired");
                True(persistence.logger.Lines.Count == 2 && persistence.logger.Lines[0].StartsWith("Mounted save wait: request=1; name=Quick:Quicksave1;") &&
                    persistence.logger.Lines[0].Contains("blocker=Projectile") && persistence.logger.Lines[1].Contains("outcome=ModeChanged") &&
                    persistence.logger.Lines[1].Contains("mode=EscMode"), "wait lines: " + Lines(persistence));
            });

            Check("queued requests during the menu each retire with their own named refusal and nothing holds afterwards", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack" };
                var first = persistence.Wrap(out var w1); var second = persistence.Wrap(out var w2); var third = persistence.Wrap(out var w3);
                Activate(first);
                True(first.Waiting, "first request did not wait");
                Game.Instance.CurrentMode = GameModeType.EscMode;
                True(!Tick(first), "first refusal kept running");
                foreach (var queued in new[] { second, third })
                {
                    Activate(queued);
                    True(!queued.Waiting && !queued.SerializationStarted, "a queued request waited or serialized in the menu");
                    True(!Tick(queued), "a retired queued request restarted");
                }
                True(NativeDeferredSave.Retired.Count == 3 && NativeDeferredSave.Retired.All(m => m.Contains("the game menu opened") && m.Contains("Akasa's UnitAttack")),
                    "queued refusals: " + string.Join(" | ", NativeDeferredSave.Retired));
                True(persistence.Released == 3 && w1.Moves + w2.Moves + w3.Moves == 0 && w1.Disposals + w2.Disposals + w3.Disposals == 3,
                    "a queued request serialized or leaked its fence");
                foreach (var request in new[] { 1, 2, 3 })
                    True(persistence.logger.Lines.Count(l => l.StartsWith("Mounted save wait ended: request=" + request + ";") && l.Contains("outcome=ModeChanged")) == 1,
                        "request " + request + " did not report its own end: " + Lines(persistence));
                Game.Instance.CurrentMode = GameModeType.Default;
                True(DoorAdmitted() && LoadingProcess.Instance.CurrentProcess == null, "a door command stayed held after the last request retired");
                persistence.Blocker = SaveWaitBlockerKind.None;
                var next = persistence.Wrap(out var w4);
                Activate(next);
                True(next.SerializationStarted && !next.Waiting && persistence.DeferredSaveCount == 3, "a later settled save waited again");
            });

            Check("a loading screen during the wait is named", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Ability, Subject = new object(), Summary = "Fireball cast by Leinna" };
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                LoadingProcess.Instance.IsManualLoadingScreenActive = true;
                True(!Tick(operation) && NativeDeferredSave.Retired.Count == 1, "loading screen did not refuse the wait");
                True(NativeDeferredSave.Retired[0].Contains("a loading screen started while it waited for Fireball cast by Leinna") &&
                    persistence.LastSaveWaitOutcome == SaveWaitOutcome.LoadingScreen && persistence.Released == 1, "loading refusal: " + NativeDeferredSave.Retired[0]);
            });

            Check("a replaced native world is named", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Projectile, Subject = new object(), Summary = "a projectile" };
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                Game.Instance.Player = new Player();
                True(!Tick(operation) && NativeDeferredSave.Retired.Count == 1, "foreign world did not refuse the wait");
                True(NativeDeferredSave.Retired[0].Contains("its native world was replaced") && writer.Moves == 0 &&
                    persistence.LastSaveWaitOutcome == SaveWaitOutcome.WorldReplaced && persistence.Released == 1, "world refusal: " + NativeDeferredSave.Retired[0]);
            });

            Check("each blocker change is reported once and a settled wait serializes with its pause restored", () =>
            {
                var a = new object(); var b = new object();
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = a, Summary = "Akasa's UnitAttack" };
                Game.Instance.IsPaused = true;
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                Tick(operation); Tick(operation);
                True(persistence.logger.Lines.Count == 1, "an unchanged blocker was reported again: " + Lines(persistence));
                persistence.Subject = b; persistence.Blocker = SaveWaitBlockerKind.Projectile; persistence.Summary = "Leinna's AcidSplash projectile";
                Tick(operation);
                True(persistence.logger.Lines.Count == 2 && persistence.logger.Lines[1].Contains("change=2"), "a changed blocker was not reported once");
                persistence.Blocker = SaveWaitBlockerKind.None;
                True(Tick(operation) && operation.SerializationStarted && NativeDeferredSave.Screens == 1 && Game.Instance.IsPaused,
                    "a settled wait did not serialize with the player's pause restored");
                while (Tick(operation)) { }
                True(persistence.logger.Lines.Count == 3 && persistence.logger.Lines[2].Contains("outcome=ReadyToSerialize") &&
                    persistence.logger.Lines[2].Contains("blockerChanges=2") && persistence.LastSaveWaitOutcome == SaveWaitOutcome.ReadyToSerialize &&
                    writer.Disposals == 1 && persistence.Released == 0, "settled wait end: " + Lines(persistence));
                True(DoorAdmitted(), "a door command stayed held after serialization finished");
            });

            Check("native cancellation while waiting reports Cancelled and releases the fence, pause and hold", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack" };
                Game.Instance.IsPaused = true;
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                operation.Dispose();
                LoadingProcess.Instance.CurrentProcess = null;
                True(!operation.Waiting && writer.Disposals == 1 && persistence.Released == 1 && Game.Instance.IsPaused &&
                    persistence.LastSaveWaitOutcome == SaveWaitOutcome.Cancelled && persistence.logger.Lines.Last().Contains("outcome=Cancelled"),
                    "cancellation: " + Lines(persistence));
                True(DoorAdmitted(), "a door command stayed held after cancellation");
            });

            Check("a readiness fault refuses before serialization and is reported as Faulted", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack" };
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                persistence.ThrowReadiness = true;
                True(!Tick(operation) && NativeDeferredSave.Retired.Count == 1 && writer.Moves == 0 && persistence.Released == 1, "fault reached serialization");
                True(persistence.LastSaveWaitOutcome == SaveWaitOutcome.Faulted && persistence.logger.Lines.Last().Contains("readiness probe failed"),
                    "fault outcome: " + Lines(persistence));
            });

            Check("a failing logger changes no refusal, outcome, fence or pause", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Projectile, Subject = new object(), Summary = "Leinna's AcidSplash projectile" };
                persistence.logger.Throws = true;
                Game.Instance.IsPaused = true;
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                Game.Instance.CurrentMode = GameModeType.Dialog;
                True(!Tick(operation) && NativeDeferredSave.Retired.Count == 1 && NativeDeferredSave.Retired[0].Contains("a dialog started"),
                    "logger failure changed the refusal");
                True(persistence.Released == 1 && Game.Instance.IsPaused && persistence.LastSaveWaitOutcome == SaveWaitOutcome.ModeChanged,
                    "logger failure skipped cleanup");
                Game.Instance.CurrentMode = GameModeType.Default;
                var settled = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object() };
                settled.logger.Throws = true;
                var next = settled.Wrap(out var w2);
                Activate(next);
                settled.Blocker = SaveWaitBlockerKind.None;
                True(Tick(next) && next.SerializationStarted, "logger failure prevented a settled save");
            });

            Check("the wait observer keeps no blocking object alive", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Projectile, Summary = "a projectile" };
                var operation = persistence.Wrap(out var writer);
                var weak = ObserveTransient(persistence, operation);
                persistence.Subject = new object(); persistence.Blocker = SaveWaitBlockerKind.Command;
                Tick(operation);
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                True(operation.Waiting && !weak.IsAlive, "the waiting save retained a blocking object it no longer reads");
                operation.Dispose();
            });

            // Review of 0b4b8fa4 (F2), the reviewer's three outcome probes.
            Check("a loading screen that fails to start after the wait settles is Faulted, never ReadyToSerialize", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack" };
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                persistence.Blocker = SaveWaitBlockerKind.None;
                NativeDeferredSave.ThrowScreen = true;
                True(!Tick(operation) && !operation.SerializationStarted && operation.FailedBeforeSerialization && writer.Moves == 0,
                    "a failed screen start reached serialization");
                True(persistence.LastSaveWaitOutcome == SaveWaitOutcome.Faulted && persistence.logger.Lines.Count(l => l.Contains("ended")) == 1 &&
                    persistence.logger.Lines.Last().Contains("outcome=Faulted") && persistence.logger.Lines.Last().Contains("loading screen start failed") &&
                    !persistence.logger.Lines.Any(l => l.Contains("ReadyToSerialize")) && persistence.Released == 1, "screen fault: " + Lines(persistence));
            });

            Check("a first native writer step that throws after the wait settled leaves exactly one ReadyToSerialize report", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Projectile, Subject = new object(), Summary = "a projectile" };
                var operation = persistence.Wrap(out var writer);
                writer.ThrowOnMove = true;
                Activate(operation);
                persistence.Blocker = SaveWaitBlockerKind.None;
                var threw = false;
                try { Tick(operation); } catch (InvalidOperationException) { threw = true; }
                True(threw && operation.SerializationStarted && writer.Moves == 0, "the writer fault was not native flow after serialization started");
                True(persistence.logger.Lines.Count(l => l.Contains("ended")) == 1 && persistence.logger.Lines.Last().Contains("outcome=ReadyToSerialize") &&
                    persistence.LastSaveWaitOutcome == SaveWaitOutcome.ReadyToSerialize, "writer fault: " + Lines(persistence));
            });

            Check("a begin-wait notification that throws is Faulted, not Cancelled", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack", ThrowNotice = true };
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                True(NativeDeferredSave.Retired.Count == 1 && !operation.SerializationStarted && persistence.Released == 1, "notice fault reached serialization");
                True(persistence.LastSaveWaitOutcome == SaveWaitOutcome.Faulted && persistence.logger.Lines.Last().Contains("outcome=Faulted") &&
                    persistence.logger.Lines.Last().Contains("notice failed") && !persistence.logger.Lines.Any(l => l.Contains("Cancelled")),
                    "notice fault: " + Lines(persistence));
            });

            // Review of 0b4b8fa4 (F3), the reviewer's deterministic-clock probe, through the real timeout.
            Check("a request queued 20 s then waiting 30.01 s times out with active-wait times and its blocker named", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Projectile, Subject = new object(), Summary = "Leinna's AcidSplash projectile" };
                var operation = persistence.Wrap(out var writer);
                Clock.Now = 20;
                Activate(operation);
                Clock.Now = 30; True(Tick(operation), "the wait ended before its bound");
                Clock.Now = 50.01;
                True(!Tick(operation) && operation.TimedOut && NativeDeferredSave.Retired.Count == 1 && writer.Moves == 0 && persistence.Released == 1,
                    "the bounded wait did not time out before serialization");
                True(NativeDeferredSave.Retired[0] == "Save was not written: Leinna's AcidSplash projectile did not finish within 30 seconds.",
                    "timeout text: " + NativeDeferredSave.Retired[0]);
                True(persistence.logger.Lines[0].Contains("t=0.00s; queuedFor=20.00s") && persistence.logger.Lines.Last().Contains("outcome=TimedOut") &&
                    persistence.logger.Lines.Last().Contains("waited=30.01s; queuedFor=20.00s") && persistence.LastSaveWaitOutcome == SaveWaitOutcome.TimedOut,
                    "timing: " + Lines(persistence));
            });

            // Review of 0b4b8fa4 (F1), through the production observer.
            Check("the same blocking owner changing its refusing condition is reported and the end carries the latest snapshot", () =>
            {
                var subject = new object();
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.PairOwnership, Subject = subject, Summary = "Akasa's mounted pair to settle",
                    Condition = "refusal=native paired preparation is unsettled" };
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                Clock.Now = 0.1; Tick(operation);
                Clock.Now = 1; persistence.Condition = "refusal=a voluntary Mount/Dismount is in flight"; Tick(operation);
                Clock.Now = 2; Tick(operation);
                Clock.Now = 30.01; Tick(operation);
                True(persistence.logger.Lines.Count == 3 && persistence.logger.Lines[1].Contains("sameOwnerConditionChanged") &&
                    persistence.logger.Lines[1].Contains("refusal=a voluntary Mount/Dismount is in flight"), "condition change: " + Lines(persistence));
                var end = persistence.logger.Lines[2];
                True(end.Contains("outcome=TimedOut") && end.Contains("condition=[refusal=a voluntary Mount/Dismount is in flight]") &&
                    end.Contains("detail=[fake=PairOwnership; at=30.01]") && end.Contains("snapshotAt=30.01s") &&
                    end.IndexOf("native paired preparation", StringComparison.Ordinal) < 0, "stale end: " + end);
            });

            // Pro review of 079f4e9e, note 1: the reviewer's probe, a waiting operation disposed while its writer's cleanup throws.
            Check("a waiting operation disposed while its writer cleanup throws is Faulted, not Cancelled", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack" };
                var operation = persistence.Wrap(out var writer);
                writer.ThrowOnDispose = true;
                Activate(operation);
                var threw = false;
                try { operation.Dispose(); } catch (InvalidOperationException) { threw = true; }
                True(threw && persistence.Released == 1 && persistence.LastSaveWaitOutcome == SaveWaitOutcome.Faulted &&
                    persistence.logger.Lines.Last().Contains("outcome=Faulted") && persistence.logger.Lines.Last().Contains("writer dispose failed"),
                    "cleanup fault: " + Lines(persistence));
            });

            // X05 (Hunting Grounds, 2026-12-22): a pending exploration save must never stop a new battle.
            Check("combat that begins while exploration saves wait frees orders at once and retires every one of them", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Ancient Wyvern's UnitAttack" };
                var first = persistence.Wrap(out var w1); var second = persistence.Wrap(out var w2); var third = persistence.Wrap(out var w3);
                Activate(first);
                True(Tick(first) && !DoorAdmitted(), "the exploration wait did not hold");
                Game.Instance.Player.IsInCombat = true;
                True(DoorAdmitted() && !LoadingProcess.Instance.IsLoadingInProcess, "the first combat tick still refused an order or suspended the world");
                True(!Tick(first), "the overtaken save kept waiting");
                foreach (var queued in new[] { second, third })
                {
                    Activate(queued);
                    True(DoorAdmitted() && !queued.Waiting && !queued.SerializationStarted, "a queued exploration save renewed the hold or serialized in combat");
                    True(!Tick(queued), "a retired queued save restarted");
                }
                True(NativeDeferredSave.Retired.Count == 3 && NativeDeferredSave.Retired.All(m => m.Contains("combat began")) &&
                    NativeDeferredSave.Retired[0].Contains("Ancient Wyvern's UnitAttack"), "outcomes: " + string.Join(" | ", NativeDeferredSave.Retired));
                True(w1.Moves + w2.Moves + w3.Moves == 0 && w1.Disposals + w2.Disposals + w3.Disposals == 3 && persistence.Released == 3 &&
                    Clock.Now == 0 && persistence.LastSaveWaitOutcome.ToString() == "CombatStarted", "an overtaken save wrote, leaked or waited");
                Game.Instance.Player.IsInCombat = false; persistence.Blocker = SaveWaitBlockerKind.None;
                var later = persistence.Wrap(out var w4);
                Activate(later); while (Tick(later)) { }
                True(w4.Moves == 2 && w4.Disposals == 1 && DoorAdmitted() && LoadingProcess.Instance.CurrentProcess == null, "a later save did not complete");
            });

            Check("the step on which the last blocker settles as combat begins retires the save", () =>
            {
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack" };
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                persistence.Blocker = SaveWaitBlockerKind.None; Game.Instance.Player.IsInCombat = true;
                True(!Tick(operation) && !operation.SerializationStarted && NativeDeferredSave.Screens == 0 && writer.Moves == 0, "the save was written into the new battle");
                True(NativeDeferredSave.Retired.Count == 1 && persistence.Released == 1 && DoorAdmitted(), "the save was not retired cleanly");
            });

            Check("a queued exploration save activated in combat retires although nothing blocks it", () =>
            {
                var persistence = new Persistence();
                var operation = persistence.Wrap(out var writer);
                Game.Instance.Player.IsInCombat = true;
                Activate(operation);
                True(!operation.Waiting && !operation.SerializationStarted && NativeDeferredSave.Screens == 0 && writer.Moves == 0 && writer.Disposals == 1,
                    "a ready exploration save serialized in combat");
                True(NativeDeferredSave.Retired.Count == 1 && NativeDeferredSave.Retired[0] == "Save was not written: combat began before it could start." &&
                    persistence.Notices.Count == 0 && persistence.Released == 1, "outcome: " + string.Join(" | ", NativeDeferredSave.Retired));
            });

            Check("a size dismount preserves combat pause while a later projectile still gets game time", () =>
            {
                foreach (var next in new[] { "write", "cancel", "projectile", "other pair" })
                {
                    Game.Instance = new Game { IsPaused = true, CurrentMode = GameModeType.Pause };
                    Game.Instance.Player.IsInCombat = true;
                    var persistence = new Persistence { Blocker = SaveWaitBlockerKind.PairOwnership, Subject = new object(),
                        Reason = "dismount after a size change is pending" };
                    var operation = persistence.Wrap(out var writer);
                    Activate(operation);
                    True(Game.Instance.IsPaused && Tick(operation) && Game.Instance.IsPaused && writer.Moves == 0 && !DoorAdmitted(),
                        "the dismount advanced combat, wrote early or lost its hold");
                    if (next == "cancel")
                    {
                        operation.Dispose();
                        LoadingProcess.Instance.CurrentProcess = null;
                        True(Game.Instance.IsPaused && writer.Moves == 0 && persistence.Released == 1 && DoorAdmitted(),
                            "cancelling the wait changed pause or leaked the fence");
                        continue;
                    }
                    if (next != "write")
                    {
                        persistence.Subject = new object();
                        persistence.Blocker = next == "projectile" ? SaveWaitBlockerKind.Projectile : SaveWaitBlockerKind.PairOwnership;
                        persistence.Reason = next == "projectile" ? null : "native paired preparation is unsettled";
                        True(Tick(operation) && !Game.Instance.IsPaused && writer.Moves == 0, next + " could not settle");
                        if (next == "projectile")
                        {
                            persistence.Blocker = SaveWaitBlockerKind.PairOwnership;
                            persistence.Reason = "dismount after a size change is pending";
                            True(Tick(operation) && Game.Instance.IsPaused && writer.Moves == 0, "a second dismount left combat running");
                        }
                    }
                    persistence.Blocker = SaveWaitBlockerKind.None;
                    True(Tick(operation) && Game.Instance.IsPaused && writer.Moves == 1 && !Tick(operation) && DoorAdmitted(),
                        "writing after " + next + " lost the pause or the save");
                }
            });

            Check("a deliberate combat save keeps its wait, its hold and its write in the same battle", () =>
            {
                Game.Instance.Player.IsInCombat = true;
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack" };
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                True(Tick(operation) && operation.Waiting && !DoorAdmitted() && PatchMethods.SaveCommandStartPrefix(new ReactionCommand()), "the combat save lost its wait or hold");
                persistence.Blocker = SaveWaitBlockerKind.None;
                while (Tick(operation)) { }
                True(writer.Moves == 2 && NativeDeferredSave.Retired.Count == 0 && persistence.LastSaveWaitOutcome == SaveWaitOutcome.ReadyToSerialize && DoorAdmitted(),
                    "the combat save was not written");
            });

            Check("a combat save that outlives its battle is written after it, or retired by the next one", () =>
            {
                foreach (var nextBattle in new[] { false, true })
                {
                    Game.Instance.Player.IsInCombat = true; NativeDeferredSave.Retired.Clear();
                    var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack" };
                    var operation = persistence.Wrap(out var writer);
                    Activate(operation);
                    Game.Instance.Player.IsInCombat = false;
                    True(Tick(operation) && operation.Waiting, "the end of its battle ended the save");
                    if (nextBattle)
                    {
                        Game.Instance.Player.IsInCombat = true;
                        True(DoorAdmitted() && !Tick(operation) && writer.Moves == 0 && NativeDeferredSave.Retired.Count == 1, "an old save held the next battle");
                        continue;
                    }
                    persistence.Blocker = SaveWaitBlockerKind.None;
                    while (Tick(operation)) { }
                    True(writer.Moves == 2 && NativeDeferredSave.Retired.Count == 0, "the save was not written after its battle");
                }
            });

            // The peace between two battles is seen by the save at the head of the queue, or only reported by the native
            // end of party combat when a load or another mod's process is at the head.
            foreach (var reported in new[] { false, true })
            Check("a combat save still queued when its battle ends never holds or enters the next one; peace " + (reported ? "reported by the end of combat" : "seen by the save ahead"), () =>
            {
                Game.Instance.Player.IsInCombat = true;
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack" };
                var first = persistence.Wrap(out var w1); var second = persistence.Wrap(out var w2);
                if (!reported) { Activate(first); True(Tick(first) && first.Waiting, "the combat save did not wait in its own battle"); }
                Game.Instance.Player.IsInCombat = false;
                if (reported) persistence.ObservePartyCombat(false); else True(Tick(first), "the end of its battle ended the save");
                Game.Instance.Player.IsInCombat = true;
                if (!reported) True(!Tick(first), "the active save held the next battle");
                Activate(second);
                True(DoorAdmitted() && !second.Waiting, "a queued save from the last battle held the next one");
                persistence.Blocker = SaveWaitBlockerKind.None;
                True(!Tick(second) && w1.Moves + w2.Moves == 0 && persistence.LastSaveWaitOutcome.ToString() == "CombatStarted", "a save from the last battle was written into the next one");
                var current = persistence.Wrap(out var w3);
                Activate(current); while (Tick(current)) { }
                True(w3.Moves == 2, "a save requested in the new battle was refused");
            });

            Check("two combat saves requested in one battle are both written in it", () =>
            {
                Game.Instance.Player.IsInCombat = true;
                var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack" };
                var first = persistence.Wrap(out var w1); var second = persistence.Wrap(out var w2);
                Activate(first); True(Tick(first) && first.Waiting, "the first save did not wait");
                persistence.Blocker = SaveWaitBlockerKind.None;
                while (Tick(first)) { }
                Activate(second); while (Tick(second)) { }
                True(w1.Moves == 2 && w2.Moves == 2 && NativeDeferredSave.Retired.Count == 0, "a deliberate combat save was dropped");
            });

            Check("an overtaken save restores only its own pause, and never pauses another world", () =>
            {
                foreach (var paused in new[] { true, false })
                {
                    Game.Instance = new Game { IsPaused = paused };
                    var persistence = new Persistence { Blocker = SaveWaitBlockerKind.Projectile, Subject = new object(), Summary = "a projectile" };
                    var operation = persistence.Wrap(out var writer);
                    Activate(operation);
                    True(!Game.Instance.IsPaused, "the wait kept the world paused");
                    Game.Instance.Player.IsInCombat = true;
                    True(!Tick(operation) && Game.Instance.IsPaused == paused, "pause ownership changed; paused=" + paused);
                }
                Game.Instance = new Game { IsPaused = true };
                var replaced = new Persistence { Blocker = SaveWaitBlockerKind.Projectile, Subject = new object(), Summary = "a projectile" };
                var old = replaced.Wrap(out var oldWriter);
                Activate(old);
                Game.Instance.Player = new Player { IsInCombat = true };
                True(!Tick(old) && !Game.Instance.IsPaused && replaced.LastSaveWaitOutcome == SaveWaitOutcome.WorldReplaced && oldWriter.Moves == 0, "a replaced world was paused or misnamed");
            });

            Check("combat that begins after the writer started never stops it", () =>
            {
                var persistence = new Persistence();
                var operation = persistence.Wrap(out var writer);
                Activate(operation);
                Game.Instance.Player.IsInCombat = true;
                while (Tick(operation)) { }
                True(writer.Moves == 2 && writer.Disposals == 1 && NativeDeferredSave.Retired.Count == 0 && persistence.Released == 0, "a started writer was stopped");
            });

            foreach (var type in new[] { SaveInfo.SaveType.Manual, SaveInfo.SaveType.Quick, SaveInfo.SaveType.Auto })
            Check("a settled " + type + " save in a full-screen window is written; an unsettled one is refused and holds nothing", () =>
            {
                Game.Instance.CurrentMode = GameModeType.FullScreenUi;
                var settled = new Persistence();
                var written = settled.Wrap(out var w1, type);
                Activate(written); while (Tick(written)) { }
                True(w1.Moves == 2 && NativeDeferredSave.Retired.Count == 0, "a settled full-screen save was refused");
                var unsettled = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack" };
                var refused = unsettled.Wrap(out var w2, type);
                Activate(refused);
                True(!refused.Waiting && w2.Moves == 0 && NativeDeferredSave.Retired.Count == 1 && unsettled.LastSaveWaitOutcome == SaveWaitOutcome.ModeChanged &&
                    unsettled.Released == 1 && DoorAdmitted(), "an unsettled full-screen save was admitted or left a hold");
                True(unsettled.logger.Lines.Any(l => l.Contains("name=" + type + ":")), "the request type was lost: " + Lines(unsettled));
            });


            Check("a save asked for from an open window that cannot wait there says so, and asks to close it", () =>
            {
                foreach (var window in new[] { GameModeType.FullScreenUi, GameModeType.EscMode })
                foreach (var type in new[] { SaveInfo.SaveType.Quick, SaveInfo.SaveType.Manual, SaveInfo.SaveType.Auto })
                {
                    NativeDeferredSave.Retired.Clear(); Game.Instance.CurrentMode = window;
                    var p = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object(), Summary = "Akasa's UnitAttack" };
                    Activate(p.Wrap(out var writer, type));
                    True(writer.Moves == 0 && NativeDeferredSave.Retired.Count == 1 &&
                        NativeDeferredSave.Retired[0] == "Save was not written: it cannot wait for Akasa's UnitAttack while this window is open. Close it and save again.", type + " in " + window + " was told: " + string.Join(" | ", NativeDeferredSave.Retired));
                }
            });

            // Pro review R1 of af4108c6, finding 3: a battle that has begun overtakes an exploration save for good.
            Check("a save that released orders for combat cannot write when peace returns before its next tick", () =>
            {
                var p = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object() };
                var op = p.Wrap(out var writer); Activate(op);
                True(op.Waiting && !DoorAdmitted(), "precondition");
                Game.Instance.Player.IsInCombat = true;
                True(DoorAdmitted(), "combat not observed");
                Game.Instance.Player.IsInCombat = false; p.ObservePartyCombat(false);
                p.Blocker = SaveWaitBlockerKind.None;
                while (Tick(op)) { }
                True(!op.SerializationStarted && writer.Moves == 0 && NativeDeferredSave.Retired.Count == 1,
                     "stale write, writer moves=" + writer.Moves + ", retirements=" + NativeDeferredSave.Retired.Count);
            });
            Check("an overtaken save cannot restore its command hold between combat end and queue tick", () =>
            {
                var p = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object() };
                var op = p.Wrap(out var writer); Activate(op);
                Game.Instance.Player.IsInCombat = true;
                True(DoorAdmitted(), "combat not observed");
                Game.Instance.Player.IsInCombat = false; p.ObservePartyCombat(false);
                var admittedAfter = DoorAdmitted();
                var more = Tick(op);
                True(admittedAfter && !more && writer.Moves == 0, "door admitted=" + admittedAfter + ", still waiting=" + op.Waiting);
            });
            Check("an exploration retry cannot write after an intervening battle while still queued", () =>
            {
                var p = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object() };
                var lead = p.Wrap(out var first); var retry = p.Wrap(out var second);
                Activate(lead);
                Game.Instance.Player.IsInCombat = true;
                True(!Tick(lead) && NativeDeferredSave.Retired.Count == 1, "precondition");
                Game.Instance.Player.IsInCombat = false; p.ObservePartyCombat(false);
                p.Blocker = SaveWaitBlockerKind.None;
                Activate(retry); while (Tick(retry)) { }
                True(!retry.SerializationStarted && second.Moves == 0 && NativeDeferredSave.Retired.Count == 2,
                     "retry writer moves=" + second.Moves + ", total retirements=" + NativeDeferredSave.Retired.Count);
            });
            Check("a whole battle seen only through its native events overtakes active and queued exploration saves", () =>
            {
                var p = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object() };
                var active = p.Wrap(out var w1); var queued = p.Wrap(out var w2); Activate(active);
                p.ObservePartyCombat(true); p.ObservePartyCombat(false);
                True(DoorAdmitted(), "the finished battle left the hold");
                p.Blocker = SaveWaitBlockerKind.None;
                True(!Tick(active), "the active save survived the battle"); Activate(queued); while (Tick(queued)) { }
                True(w1.Moves + w2.Moves == 0 && NativeDeferredSave.Retired.Count == 2, "written after an unseen battle");
                var fresh = p.Wrap(out var w3); Activate(fresh); while (Tick(fresh)) { }
                True(w3.Moves == 2, "a save requested after the battle was refused");
            });
            Check("one battle reported again and again is still one battle for its own save", () =>
            {
                var p = new Persistence { Blocker = SaveWaitBlockerKind.Command, Subject = new object() };
                Game.Instance.Player.IsInCombat = true; p.ObservePartyCombat(true);
                var op = p.Wrap(out var writer); Activate(op);
                p.ObservePartyCombat(true); True(Tick(op) && !DoorAdmitted(), "a repeated report ended a deliberate combat save");
                p.Blocker = SaveWaitBlockerKind.None; while (Tick(op)) { }
                True(writer.Moves == 2 && NativeDeferredSave.Retired.Count == 0, "a deliberate combat save was dropped");
            });
            Check("a combat save queued behind a load is not written into the loaded battle", () =>
            {
                Game.Instance.Player.IsInCombat = true;
                var p = new Persistence(); var op = p.Wrap(out var writer);
                Game.Instance.Player = new Player { IsInCombat = true };
                Activate(op); while (Tick(op)) { }
                True(writer.Moves == 0 && NativeDeferredSave.Retired.Count == 1, "written into another world's battle");
            });
            Check("readiness is read again after other code ran, and a new effect is waited for within the same bound", () =>
            {
                var p = new Persistence(); var ran = 0;
                p.Retire = () => { if (ran++ != 0) return false; p.Blocker = SaveWaitBlockerKind.Projectile; p.Subject = new object(); return true; };
                var op = p.Wrap(out var writer); Activate(op);
                True(op.Waiting && !op.SerializationStarted && Tick(op) && writer.Moves == 0, "a new effect was left out");
                Clock.Now = 31; True(!Tick(op) && op.TimedOut && writer.Moves == 0 && DoorAdmitted() && p.Released == 1, "the wait lost its bound");
                p.Blocker = SaveWaitBlockerKind.None; ran = 0; p.Retire = () => throw new InvalidOperationException("Save was not written: unended");
                var refused = p.Wrap(out var w2); Activate(refused);
                True(w2.Moves == 0 && p.LastSaveWaitOutcome == SaveWaitOutcome.Faulted && DoorAdmitted() && NativeDeferredSave.Retired.Last().EndsWith("unended"), "a failed retirement was admitted");
            });
            Console.WriteLine("DEFERRED SAVE WAIT ACTUAL METHODS PASS=" + pass + " FAIL=" + fail +
                "; game objects and the readiness evaluation are fakes; no native gameplay claim");
            return fail == 0 ? 0 : 1;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        static WeakReference ObserveTransient(Persistence persistence, DeferredSaveEnumerator<object> operation)
        {
            var subject = new object();
            persistence.Subject = subject;
            Activate(operation);
            Tick(operation);
            persistence.Subject = null;
            return new WeakReference(subject);
        }
    }
}
