using System;
using System.Collections.Generic;
using System.Linq;
using Kingmaker.Blueprints.Area;
using Kingmaker.EntitySystem;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.GameModes;
using Kingmaker.PubSubSystem;
using Kingmaker.UnitLogic;
using KingmakerMountedCombat.Diagnostics;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    internal sealed class MountedLifecycleSubscriber : IUnitCombatHandler, IPartyCombatHandler, IUnitLifeStateChanged, IPartyLeaveAreaHandler, ITurnBasedModeEnabledHandler, IGameModeHandler, ISceneHandler, IAreaLoadingStagesHandler, IUnitViewAttachedUIHandler, IUnitFinallyDeadHandler, IUnitHandler, IPartyHandler, IInGameHandler, IUnitFallProneHandler, ITeleportHandler, IDisposable
    {
        private readonly GameMountedRelationshipService service;
        private readonly NativeLifecycleDeliveryLedger ledger;
        private readonly MountedCombatController combat;
        private readonly UnifiedMountedTurnCoordinator unifiedTurn;
        private readonly MountedPersistenceService persistence;
        private readonly MountedRiderFallService falls;
        private readonly IDisposable subscription;
        private readonly object lifeTransitionGate = new object();
        private readonly List<NativePairLifeStateObservation> pairLifeTransitions = new List<NativePairLifeStateObservation>();
        private long pairLifeTransitionSequence;
        private bool disposed;

        public MountedLifecycleSubscriber(GameMountedRelationshipService service, NativeLifecycleDeliveryLedger ledger, MountedCombatController combat, UnifiedMountedTurnCoordinator unifiedTurn, MountedPersistenceService persistence, MountedRiderFallService falls)
        {
            this.service = service ?? throw new ArgumentNullException(nameof(service));
            this.ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
            this.combat = combat ?? throw new ArgumentNullException(nameof(combat));
            this.unifiedTurn = unifiedTurn ?? throw new ArgumentNullException(nameof(unifiedTurn));
            this.persistence = persistence ?? throw new ArgumentNullException(nameof(persistence));
            this.falls = falls ?? throw new ArgumentNullException(nameof(falls));
            subscription = EventBus.Subscribe(this);
            combat.ChargeNativeModeResumed += CompleteNativeModeObservation;
            NativePartyReinitScope.Completed += CompletePartyReinitialisation;
        }

        private readonly List<UnitEntityData> deferredPartyRemovals = new List<UnitEntityData>();

        public void HandleUnitJoinCombat(UnitEntityData unit)
        {
            if (IsPairUnit(unit)) { Observe(NativeLifecycleBoundary.CombatStarted, "IUnitCombatHandler.HandleUnitJoinCombat"); }
        }

        public void HandleUnitLeaveCombat(UnitEntityData unit)
        {
            var owner = service.ResolveActorOwner(unit);
            if (owner != null)
            {
                // Either actor can leave and rejoin while the pair is still mounted and the party is fighting.
                // Movement history follows party combat, just like the movement and attack readers.
                owner.CombatOwner.Cancel("unit left combat");
                Observe(NativeLifecycleBoundary.CombatEnded, "IUnitCombatHandler.HandleUnitLeaveCombat");
            }
        }

        public void HandlePartyCombatStateChanged(bool inCombat)
        {
            persistence.ObservePartyCombat(inCombat);
            if (inCombat) { Observe(NativeLifecycleBoundary.CombatStarted, "IPartyCombatHandler.HandlePartyCombatStateChanged(true)"); }
            else
            {
                MountedRangedMovementService.Current?.ResetRealTime();
                persistence.ClearPendingRangedTravel();
                VisitCombatOwners(owner => owner.Cancel("party combat ended"));
                Observe(NativeLifecycleBoundary.CombatEnded, "IPartyCombatHandler.HandlePartyCombatStateChanged(false)");
            }
        }

        public void HandleUnitLifeStateChanged(UnitEntityData unit, UnitLifeState prevLifeState)
        {
            if (!IsPairUnit(unit)) { return; }
            lock (lifeTransitionGate)
            {
                pairLifeTransitionSequence++;
                pairLifeTransitions.Add(new NativePairLifeStateObservation
                {
                    Sequence = pairLifeTransitionSequence,
                    ActorId = unit.UniqueId,
                    PreviousLifeState = prevLifeState.ToString(),
                    CurrentLifeState = unit.Descriptor.State.LifeState.ToString()
                });
                if (pairLifeTransitions.Count > 32) { pairLifeTransitions.RemoveAt(0); }
            }
            if (!unit.Descriptor.State.IsConscious)
            {
                CleanupActor(unit, NativeLifecycleBoundary.UnitIncapacitated, "IUnitLifeStateChanged.HandleUnitLifeStateChanged", CleanupTrigger.Incapacitated,
                    MountedRiderFallPolicy.CauseOfLifeTransition(prevLifeState.ToString(), unit.Descriptor.State.LifeState.ToString()));
            }
        }

        // FALL-02: the native prone controller raises this once, when the unit newly enters prone (death and
        // unconsciousness included, which by then have already unseated the rider and so find no mounted pair).
        // A prone rider (a trip, or the hard landing this service imposes) or an unmounted pet is not a fall and starts no cleanup.
        public void HandleUnitFallProne(UnitEntityData unit)
        {
            var owner = unit == null ? null : service.ResolveActorOwner(unit);
            if (owner == null || owner.State != RelationshipState.Mounted || !ReferenceEquals(owner.Mount, unit)) return;
            CleanupActor(unit, NativeLifecycleBoundary.MountFellProne, "IUnitFallProneHandler.HandleUnitFallProne", CleanupTrigger.MountFellProne, MountedRiderFallCause.MountFellProne);
        }

        public void HandlePartyLeaveArea(BlueprintArea currentArea, BlueprintAreaEnterPoint targetArea)
        {
            // The native route is not known yet: ExecuteTransition dispatches it right after this event, either as the
            // full LoadArea or, for an enter point of the loaded area, as Game.Teleport (Ratnook door repair).
            persistence.BeginAreaTransition(targetArea?.Area, null, false, targetArea);
            SuspendArea("IPartyLeaveAreaHandler.HandlePartyLeaveArea");
        }

        // Native TeleportParty, after Player.MoveCharacters placed the party: the placement of a local door transfer.
        public void HandlePartyTeleport()
        {
            persistence.CompleteLocalTeleportPlacement();
        }

        public void HandleTurnBasedModeStateChanged(bool enabled)
        {
            // CombatController's exact outer prefix owns admission and its postfix
            // completes this notification. EventBus subscriber order cannot move
            // these observations before an unresolved charge boundary.
        }

        private void CompleteNativeModeObservation(bool enabled)
        {
            // Native switches its turn-based controller off and on again around a mechanics reload that kept its pairs. The mode
            // did not change: nothing of the pair, a scene's order on its mount included, is cancelled.
            if (persistence.MechanicsReloadReannouncesMode)
            {
                Observe(enabled ? NativeLifecycleBoundary.TurnBasedEnabled : NativeLifecycleBoundary.RealtimeEnabled,
                    "ITurnBasedModeEnabledHandler.HandleTurnBasedModeStateChanged(" + enabled + "; area mechanics reload, mode unchanged)");
                return;
            }
            persistence.ClearPendingRangedTravel();
            VisitCombatOwners(owner => owner.Cancel("real-time/turn-based mode changed"));
            if (service.World != null)
            {
                var errors = service.World.Visit(pair => pair.Relationship.ObserveNativeTurnBasedModeChanged(enabled));
                if (errors.Length != 0) throw new AggregateException("Native mode observation retained failures.", errors);
            }
            else service.ObserveNativeTurnBasedModeChanged(enabled);
            unifiedTurn.ObserveModeChanged(enabled);
            Observe(
                enabled ? NativeLifecycleBoundary.TurnBasedEnabled : NativeLifecycleBoundary.RealtimeEnabled,
                "ITurnBasedModeEnabledHandler.HandleTurnBasedModeStateChanged(" + enabled + ")");
        }

        public void OnGameModeStart(GameModeType gameMode)
        {
            ObserveOrCleanupGameMode(NativeLifecycleBoundary.GameModeStarted, "IGameModeHandler.OnGameModeStart(" + gameMode + ")", gameMode);
        }

        public void OnGameModeStop(GameModeType gameMode)
        {
            ObserveOrCleanupGameMode(NativeLifecycleBoundary.GameModeStopped, "IGameModeHandler.OnGameModeStop(" + gameMode + ")", gameMode);
        }

        public void OnAreaBeginUnloading()
        {
            CavalierOpportunity.Clear();
            const string source = "ISceneHandler.OnAreaBeginUnloading";
            // First World fog repair: a reload of the loaded area's mechanics raises this event without any area change.
            switch (ClassifyMechanicsReload())
            {
                case MountedMechanicsReloadDisposition.KeepAttached:
                case MountedMechanicsReloadDisposition.NothingMounted:
                    Observe(NativeLifecycleBoundary.AreaBeginUnload, source + "(area mechanics reload: no pair is detached)");
                    return;
                case MountedMechanicsReloadDisposition.HardCleanup:
                    Cleanup(NativeLifecycleBoundary.AreaBeginUnload, source, CleanupTrigger.AreaUnloading);
                    return;
            }
            SuspendArea(source);
        }

        // A decision that fails keeps the outcome every unload had before: the hard cleanup.
        private MountedMechanicsReloadDisposition ClassifyMechanicsReload()
        {
            try { return persistence.ObserveMechanicsReload(); }
            catch (Exception exception)
            {
                Observe(NativeLifecycleBoundary.AreaBeginUnload, "Game.ReloadAreaMechanic(decision failed)", exception.GetType().Name + ": " + exception.Message);
                return MountedMechanicsReloadDisposition.HardCleanup;
            }
        }

        public void OnAreaDidLoad()
        {
            persistence.ObserveAreaDidLoad();
            Observe(NativeLifecycleBoundary.AreaDidLoad, "ISceneHandler.OnAreaDidLoad");
        }

        public void OnAreaScenesLoaded()
        {
            Observe(NativeLifecycleBoundary.AreaScenesLoaded, "IAreaLoadingStagesHandler.OnAreaScenesLoaded");
        }

        public void OnAreaLoadingComplete()
        {
            Observe(NativeLifecycleBoundary.AreaLoadingComplete, "IAreaLoadingStagesHandler.OnAreaLoadingComplete");
        }

        public void HandleUnitViewAttached(UnitEntityData unit)
        {
            var owner = service.ResolveActorOwner(unit);
            if (owner != null)
            {
                var observation = owner.CapturePresentationObservation();
                var disposition = MountedViewAttachmentPolicy.Classify(
                    owner.State == RelationshipState.Mounted,
                    true,
                    owner.IsExactCapturedView(unit),
                    owner.IsChangedViewChildOfOwnedAnchor(unit));
                if (disposition == MountedViewAttachmentDisposition.ObserveExactView)
                {
                    Observe(NativeLifecycleBoundary.ViewAttached, "IUnitViewAttachedUIHandler.HandleUnitViewAttached(exact mounted view)", observation);
                }
                else if (disposition == MountedViewAttachmentDisposition.IgnoreNonPair)
                {
                    Observe(NativeLifecycleBoundary.ViewAttached, "IUnitViewAttachedUIHandler.HandleUnitViewAttached(inactive pair)", observation);
                }
                else
                {
                    CleanupOwner(owner, NativeLifecycleBoundary.ViewAttached, "IUnitViewAttachedUIHandler.HandleUnitViewAttached(" + disposition + ")", CleanupTrigger.ViewReplaced, observation);
                }
            }
            else if (IsCandidatePairUnit(unit))
            {
                Observe(NativeLifecycleBoundary.ViewAttached, "IUnitViewAttachedUIHandler.HandleUnitViewAttached(candidate pair)");
            }
        }

        public void HandleUnitSpawned(UnitEntityData entityData) { }

        public void HandleUnitDestroyed(UnitEntityData entityData)
        {
            BardingCustody.Current?.Destroyed(entityData);
            var owner = service.Ownership.FindOwner(entityData);
            (owner?.Boundary.CombatOwner ?? combat).RetainDestroyedActorBoundary(entityData, () => CompleteUnitDestroyed(entityData, owner));
        }

        private void CompleteUnitDestroyed(UnitEntityData entityData,
            MountedPairOwner<UnitEntityData, GameMountedRelationshipService> owner)
        {
            unifiedTurn.RetireDestroyedActor(entityData);
            if (service.Ownership.Owns(owner)) { CleanupOwner(owner.Boundary, NativeLifecycleBoundary.ViewDetachedOrUnitDestroyed, "IUnitHandler.HandleUnitDestroyed", CleanupTrigger.ViewDetached); }
            else if (IsCandidatePairUnit(entityData)) { Observe(NativeLifecycleBoundary.ViewDetachedOrUnitDestroyed, "IUnitHandler.HandleUnitDestroyed(candidate pair)"); }
        }

        public void HandleUnitDeath(UnitEntityData entityData)
        {
            // Native OnUnitDeath raises this before the life-state event, so the death is captured here first.
            if (IsPairUnit(entityData)) { CleanupActor(entityData, NativeLifecycleBoundary.UnitDeath, "IUnitHandler.HandleUnitDeath", CleanupTrigger.Death, MountedRiderFallCause.MountDied); }
        }

        public void HandleUnitBecameFinallyDead(UnitEntityData unit)
        {
            if (IsPairUnit(unit)) { CleanupActor(unit, NativeLifecycleBoundary.UnitFinallyDead, "IUnitFinallyDeadHandler.HandleUnitBecameFinallyDead", CleanupTrigger.Death); }
        }

        public void HandleAddCompanion(UnitEntityData unit) { }

        public void HandleCompanionActivated(UnitEntityData unit)
        {
            service.ResolveActorOwner(unit)?.ValidateActivePair();
        }

        public void HandleCompanionRemoved(UnitEntityData unit)
        {
            // A deferral left by a scope that never closed is decided before any later removal.
            if (!NativePartyReinitScope.IsActive) CompletePartyReinitialisation();
            if (!IsPairUnit(unit)) return;
            if (PartyReinitialisationRetentionPolicy.OnRemoved(NativePartyReinitScope.IsActive, unit.IsInGame) ==
                PartyRemovalDisposition.DeferUntilReinitialisationEnds)
            {
                if (!deferredPartyRemovals.Contains(unit)) deferredPartyRemovals.Add(unit);
                Observe(NativeLifecycleBoundary.PartyRemoved, "IPartyHandler.HandleCompanionRemoved(deferred: native party re-initialisation)", unit.UniqueId);
                return;
            }
            CleanupActor(unit, NativeLifecycleBoundary.PartyRemoved, "IPartyHandler.HandleCompanionRemoved", CleanupTrigger.CompanionInvalidated);
        }

        internal long PartyReinitialisationRetainedCount { get; private set; }

        // The end of native ReInitPartyCharacters (or a later scope that found it never closed).
        private void CompletePartyReinitialisation()
        {
            if (disposed || deferredPartyRemovals.Count == 0) return;
            var deferred = deferredPartyRemovals.ToArray();
            deferredPartyRemovals.Clear();
            var party = Kingmaker.Game.Instance?.Player?.PartyCharacters;
            foreach (var unit in deferred)
            {
                try
                {
                    if (!IsPairUnit(unit)) continue;
                    var backInParty = party != null && party.Any(reference => reference.Value == unit);
                    if (PartyReinitialisationRetentionPolicy.RetainAtEnd(backInParty, unit.IsInGame))
                    {
                        PartyReinitialisationRetainedCount++;
                        Observe(NativeLifecycleBoundary.PartyRemoved, "Player.ReInitPartyCharacters(retained: back in the party)", unit.UniqueId);
                        service.ResolveActorOwner(unit)?.ValidateActivePair();
                        continue;
                    }
                    CleanupActor(unit, NativeLifecycleBoundary.PartyRemoved, "IPartyHandler.HandleCompanionRemoved(after native party re-initialisation)", CleanupTrigger.CompanionInvalidated);
                }
                catch (Exception exception)
                {
                    // One unit's failure never strands the others; the ledger keeps it.
                    Observe(NativeLifecycleBoundary.PartyRemoved, "Player.ReInitPartyCharacters(decision failed)", unit?.UniqueId + ": " + exception.GetType().Name + ": " + exception.Message);
                }
            }
        }

        public void HandleObjectInGameChaged(EntityDataBase entityData)
        {
            var owner = service.ResolveActorOwner(entityData as UnitEntityData);
            if (owner != null)
            {
                var before = owner.State;
                // Cutscene continuity repair: a scene that takes a living, still reciprocal pair member out of the game
                // stages it; the pair is handed off with its intent retained instead of being invalidated.
                if (persistence.ObserveSceneInGameChange(owner, entityData as UnitEntityData))
                {
                    ledger.Record(NativeLifecycleBoundary.InGameStateChanged, "IInGameHandler.HandleObjectInGameChaged(scene staging handoff)",
                        before, owner.State, CleanupTrigger.EventSuspension, true, owner.State == RelationshipState.Unmounted);
                    return;
                }
                owner.ValidateActivePair();
                var after = owner.State;
                var attempted = before == RelationshipState.Mounted && after != RelationshipState.Mounted;
                ledger.Record(
                    NativeLifecycleBoundary.InGameStateChanged,
                    "IInGameHandler.HandleObjectInGameChaged",
                    before,
                    after,
                    attempted ? (CleanupTrigger?)CleanupTrigger.CompanionInvalidated : null,
                    attempted,
                    !attempted || after == RelationshipState.Unmounted);
            }
        }

        internal bool HandleModDisable()
        {
            // PR #70 R12-F4 (round 13): one drain of outstanding owned cleanup first; anything still outstanding keeps teardown not ready, so the
            // disable or unload is refused here, before any patch or observer is removed (the per-frame drive keeps retrying it).
            // Round 14: the drain's own verdict is consumed (not only the readiness that includes it). Work created by the cleanup's own
            // cancellation (a carrier stop or target clear that failed) is drained once more and otherwise keeps the request refused and
            // retryable: the caller reports not ready and nothing is unpatched.
            // Round 15: the order is the production sequence MountedServiceTeardownSequence.ModDisable (executed offline by the harness).
            return MountedServiceTeardownSequence.ModDisable(modDisableSteps ?? (modDisableSteps = new ModDisableSteps(this)));
        }

        private ModDisableSteps modDisableSteps;

        // The services HandleModDisable ran before the round-15 extraction, in the order MountedServiceTeardownSequence.ModDisable keeps.
        private sealed class ModDisableSteps : MountedServiceTeardownSequence.IModDisableSteps
        {
            private readonly MountedLifecycleSubscriber owner;
            internal ModDisableSteps(MountedLifecycleSubscriber owner) { this.owner = owner; }
            public bool TeardownOwnersReady => owner.service.AllTeardownOwnersReady;
            public bool AdmissionFenced => owner.combat.ChargeAdmissionFenced || owner.service.World?.AdmissionFenced() == true;
            public bool DrainOutstandingPairCleanup() => owner.service.World?.SettleOutstandingPairCleanup() ?? true;
            public bool DrainChargeOwnership()
            {
                var service = owner.service;
                var drained = true;
                var errors = service.World != null ? service.World.Visit(pair =>
                {
                    if (!pair.Combat.TryDrainChargeOwnership("mod disable")) drained = false;
                }) : service.Ownership.VisitOwners(o =>
                {
                    if (!o.Boundary.CombatOwner.TryDrainChargeOwnership("mod disable")) drained = false;
                });
                return errors.Length == 0 && drained && !(service.Ownership.Owners.Length == 0 && !owner.combat.TryDrainChargeOwnership("mod disable"));
            }
            public bool CleanupPairs()
            {
                owner.unifiedTurn.EndPairedServiceParticipation();
                owner.persistence.DropRetainedIntent("Kingmaker Mounted Combat was disabled");
                return owner.Cleanup(NativeLifecycleBoundary.ModDisable, "UnityModManager.ModEntry.OnToggle(false)/shutdown", CleanupTrigger.ModDisabled);
            }
        }

        internal IReadOnlyList<NativeLifecycleDeliveryRecord> SnapshotNativeDeliveries()
        {
            return ledger.Snapshot();
        }

        internal IReadOnlyList<NativePairLifeStateObservation> SnapshotPairLifeTransitions()
        {
            lock (lifeTransitionGate) { return pairLifeTransitions.ToArray(); }
        }

        public void Dispose()
        {
            if (disposed) { return; }
            subscription.Dispose();
            combat.ChargeNativeModeResumed -= CompleteNativeModeObservation;
            NativePartyReinitScope.Completed -= CompletePartyReinitialisation;
            disposed = true;
        }

        private bool IsPairUnit(UnitEntityData unit)
        {
            return unit != null && service.ResolveActorOwner(unit) != null;
        }

        private static bool IsCandidatePairUnit(UnitEntityData unit)
        {
            if (unit == null)
            {
                return false;
            }

            var unitIsSupportedMount = SupportedMountedProfiles.IsSupported(unit);
            var pet = unit.Descriptor?.Pet;
            var ownsSupportedMount = SupportedMountedProfiles.IsSupported(pet);
            return unitIsSupportedMount || ownsSupportedMount;
        }

        private void SuspendArea(string source)
        {
            if (persistence.SuspendAreaPair())
                Observe(NativeLifecycleBoundary.AreaBeginUnload, source + "(mounted area suspension)");
            else Cleanup(NativeLifecycleBoundary.AreaBeginUnload, source, CleanupTrigger.AreaUnloading);
        }

        private void VisitCombatOwners(Action<MountedCombatController> action)
        {
            if (service.World == null && service.Ownership.Owners.Length == 0) { action(combat); return; }
            var errors = service.World != null ? service.World.Visit(pair => action(pair.Combat)) :
                service.Ownership.VisitOwners(owner => action(owner.Boundary.CombatOwner));
            if (errors.Length != 0) throw new AggregateException("Mounted owner boundary did not settle.", errors);
        }

        // A fall cause is captured only for the exact ridden mount of a mounted pair, before cleanup ends the association,
        // and resolved once the rider is actually unseated. Every other cleanup (and the rider's own incapacity) has none.
        private bool CleanupActor(UnitEntityData actor, NativeLifecycleBoundary boundary, string source, CleanupTrigger trigger,
            MountedRiderFallCause fallCause = MountedRiderFallCause.None)
        {
            var owner = service.ResolveActorOwner(actor);
            if (owner == null) return true;
            if (fallCause != MountedRiderFallCause.None) falls.Capture(owner, actor, fallCause);
            var succeeded = CleanupOwner(owner, boundary, source, trigger);
            falls.Complete(owner);
            return succeeded;
        }

        private bool Cleanup(NativeLifecycleBoundary boundary, string source, CleanupTrigger trigger, string detail = null)
        {
            var succeeded = true;
            var owners = service.Ownership.Owners;
            if (service.World == null && owners.Length == 0) return CleanupOwner(service, boundary, source, trigger, detail);
            var errors = service.World != null ? service.World.Visit(pair =>
            {
                if (!CleanupOwner(pair.Relationship, boundary, source, trigger, detail)) succeeded = false;
            }) : service.Ownership.VisitOwners(owner =>
            {
                if (!CleanupOwner(owner.Boundary, boundary, source, trigger, detail)) succeeded = false;
            });
            return succeeded && errors.Length == 0;
        }

        private bool CleanupOwner(GameMountedRelationshipService owner, NativeLifecycleBoundary boundary, string source,
            CleanupTrigger trigger, string detail = null)
        {
            var before = owner.State;
            var result = owner.Dismount(trigger);
            var succeeded = MountedCleanupCompletionPolicy.IsComplete(result, owner.State);
            ledger.Record(boundary, source, before, owner.State, trigger, true, succeeded, result.Errors, detail);
            return succeeded;
        }

        private void Observe(NativeLifecycleBoundary boundary, string source, string detail = null)
        {
            var state = service.State;
            ledger.Record(boundary, source, state, state, null, false, true, null, detail);
        }

        private void ObserveOrCleanupGameMode(NativeLifecycleBoundary boundary, string source, GameModeType gameMode)
        {
            // Review finding 3: an event mode that begins after the pairs were already suspended (Rest after a dialog)
            // updates the retained intent of this world even though nothing is physically mounted any more.
            if (MountedRetainedIntentPolicy.SuspendsForEvent(gameMode.ToString()))
                persistence.PromoteRetainedIntent(MountedRetainedIntentKind.Camp);
            // Travel-encounter repair (review R2 F5): a scene or Rest that starts after an encounter arrival spends its
            // travel evidence at the mode start itself, however briefly it runs.
            if (boundary == NativeLifecycleBoundary.GameModeStarted &&
                MountedTravelEncounterPolicy.SpentByNativeScene(MountedSceneContinuityPolicy.IsSceneMode(gameMode.ToString()), gameMode == GameModeType.Rest))
                persistence.SpendFreshTravelAtScenePlacement("IGameModeHandler.OnGameModeStart(" + gameMode + ")");
            // Cutscene continuity repair: Dialog and Cutscene only take the camera and input, so the attachment is kept
            // (MountedGameModeDisposition.PreserveScriptedScene). Staging of a pair member is handed off at its own
            // native operation (UnitCommands.Run, IInGameHandler), never at the mode boundary.
            if (MountedSceneContinuityPolicy.IsSceneMode(gameMode.ToString()))
                persistence.ObserveScenePreserved(gameMode.ToString(), boundary == NativeLifecycleBoundary.GameModeStarted);
            if (persistence.SaveSuspended ||
                (gameMode == GameModeType.None && persistence.AreaTransitionPending) ||
                MountedGameModePolicy.CanRetainMountedRelationship(gameMode.ToString()) ||
                !(service.World?.Pairs.Any(pair => pair.Relationship.State == RelationshipState.Mounted) ?? service.State == RelationshipState.Mounted))
            {
                Observe(boundary, source, service.CapturePresentationObservation(false));
                return;
            }

            // Exploration repair (issue 4): Rest suspends the attachment with the pair's mounted intent retained, and the
            // pair remounts once ordinary play resumes. A refused suspension (combat, an owned save, unsettled
            // participation) keeps the clean dismount below.
            if (MountedRetainedIntentPolicy.SuspendsForEvent(gameMode.ToString()) &&
                persistence.TrySuspendForEvent(MountedRetainedIntentKind.Camp, source))
            {
                Observe(boundary, source + "(mounted intent retained)", service.CapturePresentationObservation(false));
                return;
            }
            Cleanup(boundary, source, CleanupTrigger.GameModeBoundary, service.CapturePresentationObservation(false));
        }
    }

    internal sealed class NativePairLifeStateObservation
    {
        public long Sequence { get; set; }
        public string ActorId { get; set; }
        public string PreviousLifeState { get; set; }
        public string CurrentLifeState { get; set; }
    }

    // F4 (WORLD-01): the synchronous scope of one native Player.ReInitPartyCharacters call (prefix and postfix of the
    // exact native method). A scope that never closed (an exception inside the native call) is completed by the next
    // Enter, so a deferred removal is never left without its decision.
    internal static class NativePartyReinitScope
    {
        private static int depth;
        private static int frame = -1;

        internal static event Action Completed;

        // Review MINOR-3: the native call is synchronous, so a scope is only ever live on the frame it opened; a scope that an
        // exception left open is never treated as live on a later frame.
        internal static bool IsActive => depth > 0 && frame == UnityEngine.Time.frameCount;

        internal static string LastCompletionError { get; private set; }

        internal static void Enter()
        {
            if (depth > 0) { depth = 0; RaiseCompleted(); }
            depth = 1; frame = UnityEngine.Time.frameCount;
        }

        internal static void Exit()
        {
            if (depth == 0) return;
            depth = 0;
            RaiseCompleted();
        }

        // Each subscriber in isolation, as EventBus isolated the removal handler: a failure never escapes into native SetGroup.
        private static void RaiseCompleted()
        {
            var handlers = Completed;
            if (handlers == null) return;
            foreach (Action handler in handlers.GetInvocationList())
            {
                try { handler(); }
                catch (Exception exception) { LastCompletionError = exception.GetType().Name + ": " + exception.Message; }
            }
        }
    }
}
