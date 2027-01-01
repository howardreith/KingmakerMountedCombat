using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.GameModes;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    internal sealed partial class MountedPersistenceService
    {
        internal int DeferredSaveCount { get; private set; }
        internal int FailedSaveCount { get; private set; }

        private SaveWaitFault diagnosticWait;

        // The fixture owns one exact already-authorized native save request.
        // This does not authorize storage or synthesize gameplay/load state.
        internal IDisposable ArmOwnedSaveWait(SaveInfo save)
        {
            NativePersistenceIsolation.RequireOwnedWrite(save);
            if (diagnosticWait != null) throw new InvalidOperationException("An owned wait fault is already armed.");
            diagnosticWait = new SaveWaitFault(this, save);
            return diagnosticWait;
        }

        private sealed class SaveWaitFault : IDisposable
        {
            private readonly MountedPersistenceService owner;
            internal readonly SaveInfo Save;
            internal bool Active = true;
            private bool claimed;
            internal SaveWaitFault(MountedPersistenceService owner, SaveInfo save) { this.owner = owner; Save = save; }
            internal bool TryClaim(SaveInfo request)
            {
                if (!Active || claimed || !ReferenceEquals(Save, request)) return false;
                claimed = true;
                return true;
            }
            public void Dispose()
            {
                Active = false;
                if (ReferenceEquals(owner.diagnosticWait, this)) owner.diagnosticWait = null;
            }
        }

        // One production readiness result. SaveEffectsReady, the header barrier
        // (PinWorldSaveScope) and the deferred wait's diagnostics all read it; the
        // diagnostics never re-derive a term. Subject is read in the same frame
        // only and never stored.
        internal struct SaveReadiness
        {
            internal SaveWaitBlockerKind Kind;
            internal object Subject;
            internal UnitEntityData Unit;
            internal bool Queued;
            internal string Reason;
            internal bool Ready => Kind == SaveWaitBlockerKind.None;
        }

        internal bool SaveEffectsReady() => EvaluateSaveEffects().Ready;

        // Movement/approach intent is transient; its position and accrued
        // native debt are captured at the real header barrier. A running
        // action or undelivered projectile must first resolve natively.
        //
        // The two relationship-transition terms are exact queries, not an
        // argument from game-thread atomicity: an unsettled Mount/Dismount shell
        // defers the save even while it is only queued, and the transition
        // ledger's own admit-to-settle window defers it as well. Together they
        // make the documented claim true by construction rather than by
        // reasoning about when a frame boundary can be observed.
        //
        // The terms and their order are those of the former single expression;
        // the first refusing term is returned with the object that refused.
        internal SaveReadiness EvaluateSaveEffects()
        {
            var game = Game.Instance;
            if (game?.Player == null || game.State == null)
                throw new InvalidOperationException("Native save has no active world.");
            var unready = relationship.FirstUnreadySaveOwner;
            if (unready != null)
                return new SaveReadiness { Kind = SaveWaitBlockerKind.PairOwnership, Subject = unready, Reason = unready.Boundary?.PairSaveRefusal };
            if (unifiedTurn.HasUnsettledPreparation)
                return new SaveReadiness { Kind = SaveWaitBlockerKind.NativePreparation };
            var transitionSettled = !controls.HasUnsettledRelationshipTransition;
            if (!transitionSettled)
                return new SaveReadiness { Kind = SaveWaitBlockerKind.RelationshipTransition };
            var shellsSettled = !WorldRelationships.Any(controls.HasUnsettledShellFor);
            if (!shellsSettled)
                return new SaveReadiness
                {
                    Kind = SaveWaitBlockerKind.RelationshipShell, Subject = WorldRelationships.FirstOrDefault(controls.HasUnsettledShellFor)
                };
            foreach (var unit in game.State.Units)
            {
                var command = unit.Commands.Raw.Concat(unit.Commands.Queue).FirstOrDefault(NativeSaveEffectBoundary.CommandNeedsSettlement);
                if (command != null)
                    return new SaveReadiness { Kind = SaveWaitBlockerKind.Command, Subject = command, Unit = unit, Queued = unit.Commands.Queue.Contains(command) };
            }
            foreach (var unit in game.State.Units)
            {
                if (!unit.Commands.Raw.Concat(unit.Commands.Queue).Any(controls.OwnsUnsettledRelationshipShell)) continue;
                var shell = unit.Commands.Raw.Concat(unit.Commands.Queue).First(controls.OwnsUnsettledRelationshipShell);
                return new SaveReadiness { Kind = SaveWaitBlockerKind.RelationshipShellCommand, Subject = shell, Unit = unit, Queued = unit.Commands.Queue.Contains(shell) };
            }
            var projectile = NativeSaveEffectBoundary.FirstUnresolvedProjectile(out var pending);
            if (projectile != null)
                return new SaveReadiness { Kind = SaveWaitBlockerKind.Projectile, Subject = projectile, Queued = pending };
            var process = NativeSaveEffectBoundary.FirstUnresolvedAbility();
            if (process != null)
                return new SaveReadiness { Kind = SaveWaitBlockerKind.Ability, Subject = process };
            return default(SaveReadiness);
        }

        // X05: which battle this is. Every request compares the number of battles begun with its own, so a battle that
        // begins after it, even one that is over before the request is looked at again, overtakes it for good. Party combat
        // events report here (MountedLifecycleSubscriber), and so does every request and every held save.
        private bool partyFighting;
        private int battlesBegun;
        internal void ObservePartyCombat(bool fighting)
        {
            if (fighting && !partyFighting) battlesBegun++;
            partyFighting = fighting;
        }

        // X05: whether a held order opens a battle. It then begins here, before native code has noticed: every request made
        // before it is overtaken, and the order may start. A save requested during combat keeps its hold in that battle.
        internal bool YieldToOpeningAttack(UnitCommand command)
        {
            if (Game.Instance?.Player?.IsInCombat != false || !NativeSaveEffectBoundary.OpensBattle(command)) return false;
            battlesBegun++;
            return true;
        }

        // X05: readiness for the snapshot itself. The effects above do not wait for a finally dead unit's stranded command,
        // but the snapshot leaves commands out, so none of them may still be resumable. Read only. A disabled mod ends
        // nothing (RetireStrandedCommands), so it does not refuse a save for a stranded command either.
        internal SaveReadiness EvaluateSnapshotReadiness()
        {
            var readiness = EvaluateSaveEffects();
            if (!readiness.Ready || !Enabled) return readiness;
            foreach (var unit in Game.Instance.State.Units)
            {
                var command = NativeSaveEffectBoundary.StrandedCommands(unit).FirstOrDefault();
                if (command != null)
                    return new SaveReadiness { Kind = SaveWaitBlockerKind.Command, Subject = command, Unit = unit, Queued = unit.Commands.Queue.Contains(command) };
            }
            return readiness;
        }

        // X05: ends every stranded command while the save is still only waiting, so that a failure can refuse it before the
        // native routine has started. True when it ended something: ending a command raises native events, and what the
        // caller read before is then out of date. Only the commands' own state afterwards counts as success. Describing and
        // logging them can neither stop the work nor stand in for it.
        private bool RetireStrandedCommands()
        {
            if (!Enabled) return false;
            // Collected first: a handler may change the unit pool.
            var stranded = new List<KeyValuePair<UnitEntityData, UnitCommand[]>>();
            foreach (var unit in Game.Instance.State.Units)
            {
                var commands = NativeSaveEffectBoundary.StrandedCommands(unit);
                if (commands.Length != 0) stranded.Add(new KeyValuePair<UnitEntityData, UnitCommand[]>(unit, commands));
            }
            if (stranded.Count == 0) return false;
            var left = 0;
            Exception fault = null;
            foreach (var owed in stranded)
            {
                string detail;
                try { detail = string.Join(" | ", owed.Value.Select(c => NativeSaveEffectBoundary.DescribeCommand(owed.Key, c, owed.Key.Commands.Queue.Contains(c))).ToArray()); }
                catch (Exception error) { detail = "undescribed (" + error.GetType().Name + ")"; }
                Exception failure = null;
                var paused = Game.Instance.IsPaused;
                try { NativeSaveEffectBoundary.EndStrandedCommands(owed.Key); }
                catch (Exception error) { failure = error; fault = fault ?? error; }
                // KI03B3: the game pauses for an interrupted spell if the player wants that. This one ended with its caster, long before the save.
                if (!paused && Game.Instance.IsPaused) Game.Instance.IsPaused = false;
                var remaining = owed.Value.Count(NativeSaveEffectBoundary.IsStrandedByFinalDeath);
                left += remaining;
                try
                {
                    logger.Info("Mounted save wait: a finally dead unit's commands ended=" + owed.Value.Count(c => c.IsFinished) + " of " +
                        owed.Value.Length + "; stillStranded=" + remaining + "; nothing is written yet; " + detail + ".");
                    if (failure != null) logger.Exception("Ending a finally dead unit's command raised an error", failure);
                }
                catch { /* An unloggable retirement is judged by the commands alone. */ }
            }
            if (left != 0)
                throw new InvalidOperationException("Save was not written: an action left behind by a dead unit could not be ended.", fault);
            return true;
        }

        // Player-facing short name and full log detail of one readiness result.
        // Called only when the observed blocker changes, in the frame it was read.
        private string SummarizeReadiness(SaveReadiness readiness)
        {
            switch (readiness.Kind)
            {
                case SaveWaitBlockerKind.AdmissionFence: return "Mounted Charge cleanup";
                case SaveWaitBlockerKind.DiagnosticFault: return "a diagnostic wait fault";
                case SaveWaitBlockerKind.PairOwnership:
                    var owner = readiness.Subject as MountedPairOwner<UnitEntityData, GameMountedRelationshipService>;
                    return (owner?.Rider?.CharacterName ?? "a rider") + "'s mounted pair to settle (" + (readiness.Reason ?? "unnamed refusal") + ")";
                case SaveWaitBlockerKind.NativePreparation: return "native turn preparation";
                case SaveWaitBlockerKind.RelationshipTransition: return "a Mount or Dismount to finish";
                case SaveWaitBlockerKind.RelationshipShell: return "a Mount or Dismount command to settle";
                case SaveWaitBlockerKind.Command:
                case SaveWaitBlockerKind.RelationshipShellCommand:
                    return NativeSaveEffectBoundary.SummarizeCommand((UnitCommand)readiness.Subject);
                case SaveWaitBlockerKind.Projectile:
                    return NativeSaveEffectBoundary.SummarizeProjectile((Kingmaker.Controllers.Projectiles.Projectile)readiness.Subject);
                case SaveWaitBlockerKind.Ability:
                    return NativeSaveEffectBoundary.SummarizeAbility((Kingmaker.Controllers.AbilityExecutionProcess)readiness.Subject);
                default: return "current actions";
            }
        }

        private string DescribeReadiness(SaveReadiness readiness)
        {
            switch (readiness.Kind)
            {
                case SaveWaitBlockerKind.AdmissionFence:
                    return string.Join(" | ", WorldCombats.Select((c, i) => "owner" + i + ": chargeOwnership=" + c.HasChargeOwnership +
                        "; nativeBoundaryPending=" + c.ChargeNativeBoundaryPending + "; fenced=" + c.ChargeAdmissionFenced).ToArray());
                case SaveWaitBlockerKind.PairOwnership:
                    var owner = readiness.Subject as MountedPairOwner<UnitEntityData, GameMountedRelationshipService>;
                    return owner == null ? "owner=<none>" : "pair=" + owner.Id.ToString("N") + "; generation=" + owner.Generation +
                        "; state=" + owner.State + "; rider=" + NativeSaveEffectBoundary.NameOf(owner.Rider) + "; mount=" +
                        NativeSaveEffectBoundary.NameOf(owner.Mount) + "; refusal=" + (readiness.Reason ?? "<unnamed>");
                case SaveWaitBlockerKind.NativePreparation:
                    return "unifiedTurn.HasUnsettledPreparation=True";
                case SaveWaitBlockerKind.RelationshipTransition:
                    return "controls.HasUnsettledRelationshipTransition=True";
                case SaveWaitBlockerKind.RelationshipShell:
                    var shellOwner = readiness.Subject as GameMountedRelationshipService;
                    return "rider=" + NativeSaveEffectBoundary.NameOf(shellOwner?.Rider) + "; mount=" + NativeSaveEffectBoundary.NameOf(shellOwner?.Mount);
                case SaveWaitBlockerKind.Command:
                case SaveWaitBlockerKind.RelationshipShellCommand:
                    return NativeSaveEffectBoundary.DescribeCommand(readiness.Unit, (UnitCommand)readiness.Subject, readiness.Queued);
                case SaveWaitBlockerKind.Projectile:
                    return NativeSaveEffectBoundary.DescribeProjectile((Kingmaker.Controllers.Projectiles.Projectile)readiness.Subject, readiness.Queued);
                case SaveWaitBlockerKind.Ability:
                    return NativeSaveEffectBoundary.DescribeAbility((Kingmaker.Controllers.AbilityExecutionProcess)readiness.Subject);
                default: return readiness.Kind.ToString();
            }
        }

        // The refusing condition of one owner, without timing: a change here is a
        // reported transition even when the owner object stays the same (review of
        // 0b4b8fa4, F1); the timed detail is refreshed without a line.
        private string ConditionOfReadiness(SaveReadiness readiness)
        {
            switch (readiness.Kind)
            {
                case SaveWaitBlockerKind.PairOwnership: return "refusal=" + (readiness.Reason ?? "<unnamed>");
                case SaveWaitBlockerKind.AdmissionFence:
                    return string.Join(" | ", WorldCombats.Select((c, i) => "owner" + i + ": " + c.HasChargeOwnership + "/" +
                        c.ChargeNativeBoundaryPending).ToArray());
                case SaveWaitBlockerKind.RelationshipShell:
                    var shellOwner = readiness.Subject as GameMountedRelationshipService;
                    return "pairState=" + (shellOwner?.State.ToString() ?? "<none>");
                case SaveWaitBlockerKind.Command:
                case SaveWaitBlockerKind.RelationshipShellCommand:
                    return NativeSaveEffectBoundary.ConditionOfCommand((UnitCommand)readiness.Subject, readiness.Queued);
                case SaveWaitBlockerKind.Projectile:
                    return NativeSaveEffectBoundary.ConditionOfProjectile((Kingmaker.Controllers.Projectiles.Projectile)readiness.Subject, readiness.Queued);
                case SaveWaitBlockerKind.Ability:
                    return "ended=" + ((Kingmaker.Controllers.AbilityExecutionProcess)readiness.Subject).IsEnded;
                default: return readiness.Kind.ToString();
            }
        }

        // Diagnostics must never change the save's outcome: every failure here is contained.
        // What the last decision on a save waited for, for the diagnostics; null once it may be written.
        internal string LastSaveWaitBlocker { get; private set; }

        private void ObserveSaveWait(SaveWaitObservation observation, SaveReadiness readiness, double now)
        {
            LastSaveWaitBlocker = readiness.Ready ? null : readiness.Kind + ": " + readiness.Reason;
            try
            {
                var line = observation.Observe(readiness.Kind,
                    readiness.Subject == null ? 0 : RuntimeHelpers.GetHashCode(readiness.Subject),
                    () => SummarizeReadiness(readiness), () => ConditionOfReadiness(readiness), () => DescribeReadiness(readiness), now);
                if (line != null) logger.Info(line);
            }
            catch { /* An unloggable observation leaves the save decision untouched. */ }
        }

        private void RequireChargeSaveBarrier(SaveScope scope)
        {
            if (scope.Released || scope.EnumerationRetired)
                throw new InvalidOperationException("A retired save operation cannot resume native serialization.");
            // After this exact scope captured its header, queued lifecycle notifications
            // must wait for serialization to finish. They must not abort its worker or
            // start cleanup against the live graph. New captures still require no queue.
            if (scope.Json == null)
            {
                // Before the snapshot this refuses only this save, wherever the native routine stands.
                if (!AcquireWorldSaveFence(scope)) throw new CompletedSaveFailureException("Save was not written: charge cleanup ownership is unresolved.");
            }
            else if (!ContinueWorldSaveFence(scope))
                throw new InvalidOperationException("Save deferred: charge cleanup ownership is unresolved.");
        }

        private long saveWaitSequence;

        // Seconds on one monotonic clock per request, started when it is wrapped.
        // The deferred-save regression substitutes a deterministic clock here.
        private static Func<double> SaveWaitClock()
        {
            var timer = Stopwatch.StartNew();
            return () => timer.Elapsed.TotalSeconds;
        }

        // A disabled mod neither waits nor holds anything, but its header hook can still refuse. The queue then has to retire
        // that one save, as it does for a deferred one, instead of ending the session.
        private static IEnumerator<object> AdmitNativeSave(IEnumerator<object> routine)
        {
            Action nothing = () => { };
            return new DeferredSaveEnumerator<object>(routine, () => true, SaveWaitClock(), nothing, nothing, nothing, SaveWaitWorldPolicy.MaximumWaitSeconds);
        }

        private IEnumerator<object> DeferNativeSave(IEnumerator<object> routine, SaveWaitFault fault, SaveScope scope)
        {
            var clock = SaveWaitClock();
            var wrappedAt = clock();
            Player world = null;
            var restorePause = false;
            var waitingForSizeDismount = false;
            var request = ++saveWaitSequence;
            var label = (scope.Requested?.Type.ToString() ?? "none") + ":" + (scope.Requested?.Name ?? "none");
            // Created at activation (the first readiness read, inside Activate), so
            // every wait time is measured as the timeout measures it, not from the
            // time this request spent queued behind another (review of 0b4b8fa4, F3).
            SaveWaitObservation observation = null;
            SaveWaitOutcome? refused = null;
            string refusedReason = null;
            DeferredSaveEnumerator<object> operation = null;
            // X05: this runs when the save is requested. A save asked for outside combat, or whose own battle has since
            // ended, must neither hold a later battle's orders nor be written in or after it. That is settled once: when
            // another battle has begun, the request stays overtaken, queued or active, whether or not that battle lasts.
            var requestedIn = Game.Instance?.Player;
            var requestedMode = Game.Instance?.CurrentMode;
            ObservePartyCombat(requestedIn?.IsInCombat == true);
            var battleAtRequest = battlesBegun;
            Func<bool> overtaken = () =>
            {
                var player = Game.Instance?.Player;
                var fighting = player?.IsInCombat == true;
                ObservePartyCombat(fighting);
                return battlesBegun != battleAtRequest || fighting && !ReferenceEquals(player, requestedIn);
            };
            scope.RequireOwnBattle = () =>
            {
                if (!overtaken()) return;
                throw new CompletedSaveFailureException(SaveWaitWorldPolicy.CombatStartedMessage(observation?.WaitingFor));
            };
            Action tick = () =>
            {
                var game = Game.Instance;
                var mode = game.CurrentMode;
                var manualScreen = LoadingProcess.Instance.IsManualLoadingScreenActive;
                // The same refusal as before (world replaced, manual loading screen,
                // or any mode but Default/Pause); only its reason is now named.
                var state = SaveWaitWorldPolicy.Decide(world != null, ReferenceEquals(game.Player, world), manualScreen,
                    mode == GameModeType.Default || mode == GameModeType.Pause);
                if (state != SaveWaitWorldState.Unchanged)
                {
                    refused = SaveWaitWorldPolicy.Outcome(state);
                    refusedReason = "mode=" + mode + "; manualLoadingScreen=" + manualScreen + "; worldBound=" + (world != null);
                    throw new InvalidOperationException(SaveWaitWorldPolicy.FailureMessage(state, mode.ToString(), observation?.WaitingFor, mode == requestedMode));
                }
                // Pair validation runs on the mod update even in Pause. Only native effects need combat to advance.
                if (waitingForSizeDismount)
                {
                    if (restorePause) { game.IsPaused = true; restorePause = false; }
                }
                else if (game.IsPaused) { restorePause = true; game.IsPaused = false; }
            };
            Func<bool> ready = () =>
            {
                var now = clock();
                if (observation == null) observation = new SaveWaitObservation(request, label, wrappedAt, now);
                // Read by both ways into serialization (activation and every later step) before anything is fenced, so the
                // tick on which the last blocker settles as combat begins retires the save too.
                Action<Player> requireSameWorldAndBattle = bound =>
                {
                    if (bound != null && !ReferenceEquals(Game.Instance?.Player, bound))
                    {
                        refused = SaveWaitOutcome.WorldReplaced;
                        refusedReason = "player replaced";
                        throw new InvalidOperationException(SaveWaitWorldPolicy.FailureMessage(
                            SaveWaitWorldState.WorldReplaced, null, observation.WaitingFor));
                    }
                    if (overtaken())
                    {
                        refused = SaveWaitOutcome.CombatStarted;
                        refusedReason = "another battle began after the request";
                        throw new InvalidOperationException(SaveWaitWorldPolicy.CombatStartedMessage(observation.WaitingFor));
                    }
                };
                requireSameWorldAndBattle(world);
                // Same order and short-circuit as before: the admission fence, then
                // the diagnostic fault, then the effect terms. An exception here ends
                // the wait as Faulted through the operation's recorded Failure.
                var readiness = !AcquireWorldSaveFence(scope) ? new SaveReadiness { Kind = SaveWaitBlockerKind.AdmissionFence } :
                    fault?.Active == true ? new SaveReadiness { Kind = SaveWaitBlockerKind.DiagnosticFault } :
                    EvaluateSaveEffects();
                if (readiness.Ready)
                {
                    // The last act before serialization, and the last that can run other code. Everything is read again
                    // after it, once: an effect it caused is waited for like any other, within the same bound.
                    var player = Game.Instance?.Player;
                    if (RetireStrandedCommands())
                    {
                        requireSameWorldAndBattle(player);
                        readiness = !AcquireWorldSaveFence(scope) ? new SaveReadiness { Kind = SaveWaitBlockerKind.AdmissionFence } :
                            EvaluateSnapshotReadiness();
                    }
                }
                waitingForSizeDismount = readiness.Kind == SaveWaitBlockerKind.PairOwnership &&
                    readiness.Reason == SaveWaitWorldPolicy.SizeDismountReason;
                ObserveSaveWait(observation, readiness, now);
                return readiness.Ready;
            };
            operation = new DeferredSaveEnumerator<object>(routine, ready, clock,
                () =>
                {
                    world = Game.Instance.Player;
                    DeferredSaveCount++;
                    NotifySaveStatus(waitingForSizeDismount ? "Saving after the rider dismounts." :
                        "Saving after current actions and projectiles finish; new actions are briefly held.");
                    tick();
                }, tick, () =>
                {
                    if (restorePause && ReferenceEquals(Game.Instance?.Player, world)) Game.Instance.IsPaused = true;
                    world = null;
                }, SaveWaitWorldPolicy.MaximumWaitSeconds, () =>
                {
                    // Every disposal reaches here once, after a fault has been recorded
                    // on the operation. A wait that reached serialization was already
                    // reported as ReadyToSerialize, so this reports only the other ends.
                    if (observation == null) ReportNeverStarted(request, label);
                    ReportSaveWaitEnd(observation, operation, refused, refusedReason, clock());
                    if (operation?.Dropped == true && operation.SerializationStarted) SettleDropped(scope, request, label);
                    // ready() precedes the inner scope's begin. Cancellation/timeout there
                    // still releases this exact operation's fence. A started worker retains it
                    // through ReleaseSaveScope/the existing deferred-worker drain.
                    if (!scope.Began) ReleaseUnstartedSaveFence(scope);
                }, () => SaveWaitWorldPolicy.TimeoutMessage(SaveWaitWorldPolicy.MaximumWaitSeconds, observation?.WaitingFor),
                () => ReportSaveWaitEnd(observation, operation, refused, refusedReason, clock()), overtaken);
            return operation;
        }

        // KI03A3: the game dropped its whole queue (the way back to the main menu, or a loading that failed) before this request had its turn.
        private void ReportNeverStarted(long request, string label)
        {
            try { logger.Info("Mounted save request ended before its turn: request=" + request + "; name=" + label + "; the game dropped it while it was queued; nothing was written."); }
            catch { /* An unloggable end changes nothing. */ }
        }

        // KI03A3: the game dropped a save whose wait was over. Until the header nothing is written and there is no worker, but native
        // has already listed the new descriptor in place of the old one and shows "saving"; an autosave stands there for a whole frame.
        private void SettleDropped(SaveScope scope, long request, string label)
        {
            try
            {
                string outcome;
                if (scope.Json == null)
                {
                    if (scope.Prepared != null) scope.RecoverRefusedHeader?.Invoke();
                    outcome = "nothing was written.";
                }
                else if (ReferenceEquals(drainingSave, scope)) outcome = "its archive is being written and cannot be stopped; its outcome follows as an interrupted save.";
                else outcome = DescribeOutcome(scope, null).Message;
                logger.Info("Mounted save request was dropped by the game after its wait: request=" + request + "; name=" + label + "; " + outcome);
            }
            catch (Exception exception) { try { logger.Exception("A dropped save could not be settled", exception); } catch { /* Its fence is released regardless. */ } }
        }

        // Called after native serialization actually started (ReadyToSerialize) and
        // from the operation's terminal (every other end). The outcome describes the
        // wait only; the archive's outcome stays with the existing commit machinery.
        // Precedence: a recorded refusal, the bounded timeout, a recorded fault, and
        // only then a cancellation nobody faulted. Contained: a logging failure
        // cannot skip the fence release that follows it.
        private void ReportSaveWaitEnd(SaveWaitObservation observation, DeferredSaveEnumerator<object> operation,
            SaveWaitOutcome? refused, string refusedReason, double now)
        {
            try
            {
                if (observation == null || observation.Ended || operation == null) return;
                SaveWaitOutcome outcome;
                string reason = null;
                if (operation.SerializationStarted && !operation.Disposed) outcome = SaveWaitOutcome.ReadyToSerialize;
                else if (refused != null) { outcome = refused.Value; reason = refusedReason; }
                else if (operation.TimedOut) outcome = SaveWaitOutcome.TimedOut;
                else if (operation.Failure != null)
                {
                    outcome = SaveWaitOutcome.Faulted;
                    // The native screen start is a reflected call: name what actually failed.
                    var failure = operation.Failure;
                    while (failure is System.Reflection.TargetInvocationException && failure.InnerException != null) failure = failure.InnerException;
                    reason = failure.GetType().Name + ": " + failure.Message;
                }
                else outcome = SaveWaitOutcome.Cancelled;
                LastSaveWaitOutcome = outcome;
                var line = observation.End(outcome, reason, now);
                if (line != null) logger.Info(line);
            }
            catch { /* The wait's cleanup continues regardless. */ }
        }

        internal SaveWaitOutcome? LastSaveWaitOutcome { get; private set; }

        // The ordinary completion path's failure report. What is said depends on
        // what happened to THIS operation's archive, decided at the commit
        // boundary: a worker that committed and then failed in cleanup has still
        // written the save, and "the previous save is unchanged" is only said
        // when one existed and is still there.
        internal void ReportFailedSave(Exception exception, object operation)
        {
            var report = DescribeFailedOperation(operation, exception);
            if (report.CountsAsFailed) FailedSaveCount++; else CommittedThenFailedCount++;
            NotifySaveStatus(report.Message);
        }

        private void NotifySaveStatus(string message)
        {
            Report(message);
            try { Kingmaker.PubSubSystem.EventBus.RaiseEvent<Kingmaker.PubSubSystem.IWarningNotificationUIHandler>(
                handler => handler.HandleWarning(message, true)); }
            catch (Exception display) { logger.Exception("Save failure notification could not be displayed", display); }
        }

        internal void ReportAbandonedSave(Exception exception) =>
            Report("Native operation was canceled; owned save/load cleanup reported: " + exception.Message);
    }
}
