using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UI.Selection;
using Kingmaker.UnitLogic.Commands;
using KingmakerMountedCombat.Diagnostics;
using KingmakerMountedCombat.Domain;
using KingmakerMountedCombat.Logging;

namespace KingmakerMountedCombat.Integration
{
    // A pair owns only its relationship and local adapters. The world owns the
    // ledger, subscriptions, native controls and archive/transition operations.
    internal sealed class MountedPairServices
    {
        internal GameMountedRelationshipService Relationship;
        internal MountedCombatController Combat;
        internal MountedPlayerActionController PlayerActions;
        internal MountedPairTurnParticipant Participant;
        internal MountedPairCommandScheduler Scheduler;
        internal HorsePrimaryAttackAnimationAdapter HorseAnimation;
        internal MountedAnimationAdapter Animation;
        internal MountedDollRoomIkAdapter DollRoomIk;
        internal UnitEntityData AdmissionRider, AdmissionMount;
        internal object AdmissionSession;
        internal long UpdateFailureCount;
        internal string LastUpdateFailure, LastCleanupFailure;
    }

    internal sealed class MountedWorldService : IDisposable
    {
        private readonly IModLogger logger;
        private readonly DiagnosticSettings settings;
        private readonly List<MountedPairServices> pairs = new List<MountedPairServices>();
        // The published roster only grows. Keep a stable frame snapshot so an
        // admission during a callback cannot change the current traversal.
        private MountedPairServices[] pairSnapshot;
        private bool disposed;
        private bool constructingPair;
        private readonly List<FailedPairConstruction> failedConstructions = new List<FailedPairConstruction>();
        private Func<bool> admissionFenced = () => false;
        private readonly Func<bool> combinedAdmissionFence;
        internal Action<string> BeforePairConstructionStep { get; set; }
        internal int FailedConstructionCount => failedConstructions.Count;
        private string lastRetirementFailure;
        internal readonly MountedPairRegistry<UnitEntityData, GameMountedRelationshipService> Registry;
        internal readonly UnifiedMountedTurnCoordinator UnifiedTurn;
        internal MountedPairServices Primary => pairs[0];
        internal MountedPairServices[] Pairs => pairs.ToArray();
        // The same roster read in place (no copy), for a caller that reads it at once.
        internal int PairCount => pairs.Count;
        internal MountedPairServices PairAt(int index) => pairs[index];
        private MountedPairServices[] PairSnapshot => pairSnapshot ?? (pairSnapshot = pairs.ToArray());
        internal NativeMountedControlService NativeControls { get; private set; }
        internal Func<bool> AdmissionFenced
        {
            get => combinedAdmissionFence;
            set => admissionFenced = value ?? throw new ArgumentNullException(nameof(value));
        }
        private bool IsAdmissionFenced() => constructingPair || failedConstructions.Count != 0 || admissionFenced();
        internal Func<bool> ArchiveWorkerRunning { get; set; } = () => false;
        internal event Action<GameMountedRelationshipService, CleanupTrigger> PairDismounting;
        internal int BoundaryCount => pairs.Count;

        internal MountedWorldService(IModLogger logger, DiagnosticSettings settings) : this(logger, settings, null) { }
        internal MountedWorldService(IModLogger logger, DiagnosticSettings settings, Action<string> beforeConstruction)
        {
            this.logger = logger ?? throw new ArgumentNullException(nameof(logger));
            this.settings = settings ?? throw new ArgumentNullException(nameof(settings));
            BeforePairConstructionStep = beforeConstruction;
            combinedAdmissionFence = IsAdmissionFenced;
            Registry = new MountedPairRegistry<UnitEntityData, GameMountedRelationshipService>(unit => unit.UniqueId);
            var primary = new MountedPairServices();
            constructingPair = true;
            try
            {
                CreateRelationship(primary);
                UnifiedTurn = new UnifiedMountedTurnCoordinator(primary.Relationship, settings, primary.Scheduler, logger);
                primary.Participant = UnifiedTurn.Primary;
                CompletePair(primary, primary.Participant);
                BeforePairConstructionStep?.Invoke("publish");
                pairs.Add(primary);
                pairSnapshot = null;
                UnifiedTurn.ParticipantUpdateFailed = (participant, error) => HandlePairFailure(Find(participant.Relationship), error);
            }
            catch (Exception error)
            {
                var failures = CleanupUnpublishedPair(primary);
                throw new AggregateException("Primary mounted services could not be constructed.", new[] { error }.Concat(failures));
            }
            finally { constructingPair = false; }
        }

        private void CreateRelationship(MountedPairServices pair)
        {
            BeforePairConstructionStep?.Invoke("relationship");
            pair.Relationship = new GameMountedRelationshipService(logger, settings, Registry) { World = this };
            BeforePairConstructionStep?.Invoke("scheduler");
            pair.Scheduler = new MountedPairCommandScheduler(pair.Relationship, settings, logger);
        }

        private MountedPairServices ConstructPair()
        {
            if (constructingPair || failedConstructions.Count != 0 ||
                pairs.Count >= MountedPairRegistry<UnitEntityData, GameMountedRelationshipService>.MaximumOwners)
                throw new InvalidOperationException("Mounted world construction is retained or at capacity.");
            var pair = new MountedPairServices();
            constructingPair = true;
            try
            {
                CreateRelationship(pair);
                BeforePairConstructionStep?.Invoke("participant");
                pair.Participant = UnifiedTurn.CreateUnpublishedParticipant(pair.Relationship, pair.Scheduler);
                CompletePair(pair, pair.Participant);
                BeforePairConstructionStep?.Invoke("publish");
                UnifiedTurn.PublishParticipant(pair.Participant);
                pairs.Add(pair);
                pairSnapshot = null;
                return pair;
            }
            catch (Exception error)
            {
                var failures = CleanupUnpublishedPair(pair);
                if (failures.Length != 0)
                    failedConstructions.Add(new FailedPairConstruction { Pair = pair, Cause = error, Failures = failures });
                throw new AggregateException("Additional mounted services could not be constructed.", new[] { error }.Concat(failures));
            }
            finally { constructingPair = false; }
        }

        private Exception[] CleanupUnpublishedPair(MountedPairServices pair)
        {
            var failures = new List<Exception>();
            if (pair.Relationship != null) pair.Relationship.World = null;
            var names = new[] { "player-actions", "combat", "scheduler", "participant", "relationship" };
            var actions = new Action[] {
                () => pair.PlayerActions?.Dispose(), () => pair.Combat?.Dispose(), () => pair.Scheduler?.Dispose(),
                () => UnifiedTurn?.AbandonUnpublishedParticipant(pair.Participant), () => pair.Relationship?.Dispose()
            };
            for (var index = 0; index < actions.Length; index++)
            {
                try { BeforePairConstructionStep?.Invoke("rollback-" + names[index]); actions[index](); }
                catch (Exception failure) { failures.Add(failure); }
            }
            return failures.ToArray();
        }

        private void RetryFailedConstructionCleanup()
        {
            if (failedConstructions.Count == 0) return;
            foreach (var failure in failedConstructions.ToArray())
            {
                var errors = CleanupUnpublishedPair(failure.Pair);
                if (errors.Length == 0) { failedConstructions.Remove(failure); continue; }
                failure.Failures = errors;
            }
        }
        private sealed class FailedPairConstruction
        {
            internal MountedPairServices Pair;
            internal Exception Cause;
            internal Exception[] Failures;
        }

        private void CompletePair(MountedPairServices pair, MountedPairTurnParticipant participant)
        {
            pair.Participant = participant;
            BeforePairConstructionStep?.Invoke("combat");
            pair.HorseAnimation = new HorsePrimaryAttackAnimationAdapter(pair.Relationship, logger);
            pair.Combat = new MountedCombatController(pair.Relationship, settings, pair.HorseAnimation,
                participant, pair.Scheduler, logger);
            participant.BindCombat(pair.Combat);
            pair.Animation = new MountedAnimationAdapter(pair.Relationship, pair.Combat, pair.HorseAnimation, logger);
            pair.DollRoomIk = new MountedDollRoomIkAdapter(pair.Relationship, logger);
            BeforePairConstructionStep?.Invoke("player-actions");
            pair.PlayerActions = new MountedPlayerActionController(pair.Relationship, settings, logger, pair.Combat);
            pair.Combat.ChargeArchiveWorkerRunning = () => ArchiveWorkerRunning();
            pair.Relationship.Dismounting += trigger => PairDismounting?.Invoke(pair.Relationship, trigger);
            pair.Relationship.BindOwnershipReadiness(participant.RetainsPairParticipation,
                () => pair.Combat.HasRetainedPairCommands || NativeControls?.HasUnsettledShellFor(pair.Relationship) == true,
                // The deferred wait and snapshot barrier both consult this owner before suspending pair updates.
                () => participant.HasUnsettledPreparation ? "native paired preparation is unsettled" :
                    pair.PlayerActions.HasVoluntaryTransitionInFlight ? "a voluntary Mount/Dismount is in flight" :
                    pair.Combat.HasChargeOwnership ? "Mounted Charge ownership is unresolved" :
                    pair.Combat.ChargeNativeBoundaryPending ? "a Mounted Charge native boundary is pending" :
                    NativeControls?.HasUnsettledShellFor(pair.Relationship) == true ? "a Mount/Dismount command shell is unsettled" :
                    MountedSizeExpiryPolicy.ShouldWaitForDismount(Game.Instance?.Player?.IsInCombat == true,
                        pair.Relationship.State == RelationshipState.Mounted,
                        (int?)pair.Relationship.Rider?.Descriptor?.State?.Size, (int?)pair.Relationship.Mount?.Descriptor?.State?.Size)
                        ? SaveWaitWorldPolicy.SizeDismountReason : null,
                () => !pair.Combat.ChargeAdmissionFenced && !participant.HasUnsettledPreparation &&
                    NativeControls?.HasUnsettledShellFor(pair.Relationship) != true && !pair.Combat.HasOutstandingCleanup);
        }

        // Known issues Sprint 7 (U04, review of 292cd23c): transient pair presentation, released at each world boundary.
        internal MountedPairPresentation Presentation { get; private set; }
        internal void BindPresentation(MountedPairPresentation presentation)
        {
            if (Presentation != null || presentation == null) throw new InvalidOperationException("World presentation binds once.");
            Presentation = presentation;
        }

        internal void BindControls(NativeMountedControlService controls)
        {
            if (NativeControls != null || controls == null) throw new InvalidOperationException("World controls bind once.");
            NativeControls = controls;
        }

        internal MountedPairServices Find(GameMountedRelationshipService relationship)
        {
            if (relationship == null) return null;
            for (var index = 0; index < pairs.Count; index++) if (ReferenceEquals(pairs[index].Relationship, relationship)) return pairs[index];
            return null;
        }

        internal MountedPairServices ForActor(UnitEntityData actor)
        {
            if (actor == null) return null;
            var owned = Registry.FindOwner(actor);
            if (owned != null) return Find(owned.Boundary);
            var session = Game.Instance?.Player;
            for (var index = 0; index < pairs.Count; index++)
            {
                var pair = pairs[index];
                if (ReferenceEquals(pair.AdmissionSession, session) &&
                    (ReferenceEquals(pair.AdmissionRider, actor) || ReferenceEquals(pair.AdmissionMount, actor))) return pair;
            }
            return null;
        }

        // The pair whose owner's rider or mount has this exact command list, or null.
        internal MountedPairServices ForCommands(UnitCommands commands)
        {
            if (commands == null) return null;
            for (var index = 0; index < pairs.Count; index++)
            {
                var owner = pairs[index].Relationship.PairOwner;
                if (owner != null && (ReferenceEquals(owner.Rider?.Commands, commands) || ReferenceEquals(owner.Mount?.Commands, commands))) return pairs[index];
            }
            return null;
        }

        // Presentation may follow selection; admitted work uses its captured
        // boundary or ForActor and never this projection.
        internal MountedPairServices Selected
        {
            get
            {
                var selection = SelectionManager.Instance?.SelectedUnits;
                var actor = selection != null && selection.Count == 1 ? selection[0] : null;
                return ForActor(actor);
            }
        }

        internal GameMountedRelationshipService GetOrCreateAdmission(UnitEntityData rider, UnitEntityData mount) =>
            GetOrCreateAdmissionForSession(Game.Instance?.Player, rider, mount);

        // Session is observed once at the native boundary; detached contract probes
        // supply that external observation without constructing a Unity world.
        internal GameMountedRelationshipService GetOrCreateAdmissionForSession(object session, UnitEntityData rider, UnitEntityData mount)
        {
            if (disposed || constructingPair || failedConstructions.Count != 0 || rider == null || mount == null) return null;
            var owner = Registry.FindOwner(rider) ?? Registry.FindOwner(mount);
            if (owner != null) return owner.Boundary;
            if (!NativeMountedSaveFormat.ArchiveNativeSupportEnabled) return Primary.Relationship;
            if (session == null) return null;
            var existing = pairs.FirstOrDefault(candidate => ReferenceEquals(candidate.AdmissionSession, session) &&
                ReferenceEquals(candidate.AdmissionRider, rider) && ReferenceEquals(candidate.AdmissionMount, mount));
            if (existing != null) return existing.Relationship;
            if (AdmissionFenced()) return null;
            ReleaseSettledAdmissions();
            var pair = AcquireEmptyBoundary();
            if (pair == null) return null;
            pair.AdmissionSession = session; pair.AdmissionRider = rider; pair.AdmissionMount = mount;
            return pair.Relationship;
        }

        // Called only after the entire archive graph has validated and resolved.
        // It allocates adapters, never native resources, preparation or Mount.
        internal MountedPairServices CreateRestoredBoundary()
        {
            if (constructingPair || failedConstructions.Count != 0)
                throw new InvalidOperationException("Pair construction cleanup must settle before archive restoration.");
            var pair = AcquireEmptyBoundary();
            if (pair == null) throw new InvalidOperationException("No settled boundary is available for archive restoration.");
            // Prevent a second record from acquiring this boundary before import.
            pair.AdmissionSession = new object();
            return pair;
        }

        private MountedPairServices AcquireEmptyBoundary()
        {
            var pair = pairs.FirstOrDefault(candidate => candidate.AdmissionSession == null &&
                candidate.Relationship.PairOwner == null && candidate.Relationship.State == RelationshipState.Unmounted &&
                candidate.Relationship.Runtime.NoPreparedPairResidue && !candidate.Relationship.ContinuousDriveCleanupPending &&
                !candidate.Combat.HasRetainedPairCommands && candidate.Participant.CanReleaseBoundary);
            if (pair != null) return pair;
            if (pairs.Count >= MountedPairRegistry<UnitEntityData, GameMountedRelationshipService>.MaximumOwners) return null;
            return ConstructPair();
        }

        internal void ReleaseSettledAdmissions()
        {
            try { Registry.RetireSettled(); lastRetirementFailure = null; }
            catch (Exception error)
            {
                // The registry retains a failed owner's indexes and attempts all
                // other owners. A bad local predicate must not tear down the world.
                var detail = error.ToString();
                if (lastRetirementFailure != detail) logger.Error("Mounted custody retirement retained a failed owner: " + detail);
                lastRetirementFailure = detail;
            }
            foreach (var pair in PairSnapshot)
            {
                try
                {
                    pair.Relationship.RefreshRetiredOwnership();
                    if (pair.AdmissionSession == null || pair.Relationship.PairOwner != null ||
                        pair.Relationship.State != RelationshipState.Unmounted || !pair.Relationship.Runtime.NoPreparedPairResidue ||
                        pair.Relationship.ContinuousDriveCleanupPending ||
                        pair.Combat.HasRetainedPairCommands || !pair.Participant.CanReleaseBoundary ||
                        NativeControls?.HasUnsettledShellFor(pair.Relationship) == true) continue;
                    pair.Participant.ReleaseSettledParticipation();
                    pair.Relationship.AdvanceIdleBoundaryGeneration();
                    pair.AdmissionRider = null; pair.AdmissionMount = null; pair.AdmissionSession = null;
                }
                catch (Exception error) { HandlePairFailure(pair, error); }
            }
        }

        internal void DiscardAdmissionBindings()
        {
            // Known issues sprint 3 (review of fe22563a): a detached owner that owes only the stick-movement cleanup its
            // boundary keeps does not hold the world; it stays registered, with its actors and identity.
            if (SerializationBusy || !Registry.SettledForAdmissionDiscard())
                throw new InvalidOperationException("Old-world custody has not settled before admission discard.");
            NativeControls?.RetireWorldControlBindings();
            Presentation?.ReleaseAtWorldBoundary("world-discarded");
            ReleaseSettledAdmissions();
        }

        // A load replaces the world: after the discard, owners that still owe detached cleanup leave the old session,
        // so the new world's owners are admitted and imported under their own session.
        internal void DiscardAdmissionBindingsForWorldReplacement()
        {
            DiscardAdmissionBindings();
            var moved = Registry.SetAsideEarlierWorldCleanup();
            if (moved != 0)
                logger.Warning("World replacement continues while " + moved + " earlier mounted pair" + (moved == 1 ? " still owes" : "s still owe") +
                    " stick-movement cleanup; that cleanup keeps its exact references and boundary and retires on its own.");
        }

        // Some pair still owes the retirement of its stick movement.
        internal bool AnyContinuousDriveCleanupPending
        {
            get
            {
                foreach (var pair in PairSnapshot)
                    if (pair.Relationship.ContinuousDriveCleanupPending) return true;
                return false;
            }
        }

        internal Exception[] Visit(Action<MountedPairServices> action)
        {
            List<Exception> errors = null;
            foreach (var pair in PairSnapshot)
                try { action(pair); } catch (Exception error)
                {
                    if (errors == null) errors = new List<Exception>();
                    errors.Add(error);
                }
            return errors == null ? Array.Empty<Exception>() : errors.ToArray();
        }

        internal bool HoldsOpeningShell
        {
            get
            {
                var held = false;
                foreach (var pair in PairSnapshot) if (pair.Combat.HoldsOpeningShell) held = true;
                if (held) foreach (var pair in PairSnapshot) pair.Combat.HoldRunningShell();
                return held;
            }
        }

        internal bool DrainChargeOwnership(string reason)
        {
            var ready = true;
            var errors = Visit(pair => { if (!pair.Combat.TryDrainChargeOwnership(reason)) ready = false; });
            return ready && errors.Length == 0;
        }

        // PR #70 R12-F4 (round 13): the lifecycle's teardown drain: one retry of every pair's outstanding owned cleanup; true when none remains.
        internal bool SettleOutstandingPairCleanup()
        {
            var settled = true;
            foreach (var pair in PairSnapshot)
                if (pair.Combat != null && !pair.Combat.TrySettleOutstandingCleanup()) settled = false;
            return settled;
        }

        internal bool SerializationBusy => ArchiveWorkerRunning() || pairs.Any(pair => pair.Relationship.SaveSerializationSuspended);
        internal bool AnyChargeFenced => pairs.Any(pair => pair.Combat.ChargeAdmissionFenced);

        // An individual runtime failure services that owner's cleanup and keeps
        // healthy pairs running. Failed cleanup retains its registry and retries.
        internal void UpdatePairs()
        {
            RetryFailedConstructionCleanup();
            foreach (var pair in PairSnapshot)
            {
                try { pair.Combat.Update(); pair.Relationship.ValidateActivePair(); }
                catch (Exception error) { HandlePairFailure(pair, error); }
            }
            ReleaseSettledAdmissions();
        }

        private void HandlePairFailure(MountedPairServices pair, Exception error)
        {
            if (pair == null) throw new InvalidOperationException("Pair update failed without its exact owner.", error);
            pair.UpdateFailureCount++;
            var message = error.ToString();
            if (pair.LastUpdateFailure != message)
            {
                pair.LastUpdateFailure = message;
                logger.Error("Mounted pair update failed; retained local cleanup: " + message);
            }
            try { pair.Combat.Cancel("pair update failure"); pair.Relationship.Dismount(CleanupTrigger.Exception); }
            catch (Exception cleanup)
            {
                var detail = cleanup.ToString();
                if (pair.LastCleanupFailure != detail) logger.Error("Mounted pair cleanup remains retained: " + cleanup);
                pair.LastCleanupFailure = detail;
            }
        }

        public void Dispose()
        {
            if (disposed) return;
            RetryFailedConstructionCleanup();
            if (constructingPair || failedConstructions.Count != 0)
                throw new InvalidOperationException("Unpublished pair cleanup remains owned by this world.");
            if (!Registry.AllTeardownReady() || AnyChargeFenced || SerializationBusy || UnifiedTurn.HasUnsettledPreparation)
                throw new InvalidOperationException("World teardown retains an unfinished operation.");
            UnifiedTurn.EndPairedServiceParticipation();
            var errors = Visit(pair =>
            {
                var local = new List<Exception>();
                foreach (var service in new IDisposable[] { pair.PlayerActions, pair.Combat, pair.Scheduler, pair.Relationship })
                    try { service?.Dispose(); } catch (Exception error) { local.Add(error); }
                if (local.Count != 0) throw new AggregateException("Pair service teardown retained obligations.", local);
            });
            if (errors.Length != 0) throw new AggregateException("World pair teardown retains failed owners.", errors);
            UnifiedTurn.Dispose();
            disposed = true;
        }
    }
}
