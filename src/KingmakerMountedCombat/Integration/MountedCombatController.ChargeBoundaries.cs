using System;
using System.Reflection;
using System.Linq;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.EntitySystem.Persistence;
using Kingmaker.UI.SettingsUI;
using KingmakerMountedCombat.Domain;
using Newtonsoft.Json.Linq;
using TurnBased.Controllers;

namespace KingmakerMountedCombat.Integration
{
    internal sealed partial class MountedCombatController
    {
        private static readonly FieldInfo NativeModeEnabled = NativeCombatActorPersistence.Field(
            typeof(CombatController), "m_Enabled", 0x04000649, typeof(bool));
        // Only the world's primary combat adapter owns the native replay queue.
        // Other pair controllers delegate before touching permits or queue state.
        private MountedChargeBoundaryQueue chargeBoundaries;
        private MountedCombatController BoundaryCoordinator => relationship?.World?.Primary.Combat ?? this;
        private MountedChargeBoundaryQueue ChargeBoundaries => chargeBoundaries ?? (chargeBoundaries = new MountedChargeBoundaryQueue());
        private bool DrainBoundaryOwners(string reason) => relationship?.World?.DrainChargeOwnership(reason) ?? TryDrainChargeOwnership(reason);

        // A party start is the sole boundary which need not end a newly admitted opener, and only one
        // ordered for that kind of battle. Neither a queued replay nor an arbitrary mode change qualifies.
        private bool SettleCombatStart(CombatController controller, string reason)
        {
            if (controller == null || !ReferenceEquals(controller, Game.Instance?.TurnBasedCombatController) ||
                Game.Instance.Player?.IsInCombat != true)
                return DrainBoundaryOwners(reason);
            var turnBased = SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue;
            var world = relationship?.World;
            if (world == null) return KeepOrDrainOpeningCharge(turnBased, reason);
            var ready = true;
            var errors = world.Visit(pair =>
            {
                if (!pair.Combat.KeepOrDrainOpeningCharge(turnBased, reason)) ready = false;
            });
            return ready && errors.Length == 0;
        }

        private bool KeepOpeningCharge(bool turnBased)
        {
            var owner = chargeOwner;
            if (!HasLiveOpeningCharge(owner) || owner.Opening.TurnBased != turnBased ||
                turnBased && !CombatController.IsInTurnBasedCombat() ||
                !owner.Opening.TryJoin(Game.Instance.Player, owner.Shell)) return false;
            if (!turnBased) return true;
            // Its battle has begun and nothing has moved yet: from here on this is a turn-based charge.
            owner.AdmittedTurnBased = true;
            owner.WaitStarted = null;
            LogOpening("the battle was joined", owner);
            return true;
        }

        private bool KeepOrDrainOpeningCharge(bool turnBased, string reason)
        {
            if (KeepOpeningCharge(turnBased)) return true;
            var owner = chargeOwner;
            if (owner?.Opening?.TurnBased == true && !owner.Ownership.CleanupRequested)
                LoseOpeningCharge(owner, owner.Opening.Announced ? MountedChargeOpening.Interrupted : MountedChargeOpening.BattleBeganFirst,
                    owner.Opening.Announced ? "not-live" : "battle-first");
            return TryDrainChargeOwnership(reason);
        }

        // Update sees "out of combat" for every pre-aggro frame. Only a pending
        // opener with its exact paid command still in the rider's queue may wait.
        private bool HasPendingOpeningCharge()
        {
            var owner = chargeOwner;
            return owner?.Command != null && HasLiveOpeningCharge(owner) &&
                owner.Opening.Pending(Game.Instance.Player, owner.Shell);
        }

        private bool HasLiveOpeningCharge(ChargeOwner owner)
        {
            if (owner?.Opening == null || owner.AdmittedTurnBased || disposed || ChargeAdmissionFenced ||
                ChargeNativeWorldLoading || !settings.EnableMountedCharge || !settings.EnableUnsafeMovementExperiment ||
                !ChargeLive(owner) || owner.NativeActionFailed || owner.AdmissionCompensation ||
                owner.Generation != relationship.MountedPairGeneration || !IsCurrentChargePair(owner) ||
                !ReferenceEquals(owner.Rider, relationship.Rider) || !ReferenceEquals(owner.Mount, relationship.Mount) ||
                !ReferenceEquals(owner.Rider.Commands, owner.RiderCommands) || !ReferenceEquals(owner.Mount.Commands, owner.MountCommands) ||
                !ReferenceEquals(owner.Shell.Executor, owner.Rider) || !ReferenceEquals(owner.Shell.Target?.Unit, owner.Target) ||
                owner.Target == null || !owner.Target.IsInState || !owner.Target.IsVisibleForPlayer ||
                !owner.Target.Descriptor.State.IsConscious || !owner.Rider.IsEnemy(owner.Target) || !owner.Rider.CanAttack(owner.Target))
                return false;
            // A turn-based opener is only ever its paid, still running shell: native finds the opener by it.
            if (owner.Opening.TurnBased && (!owner.Committed || owner.Shell.IsFinished)) return false;
            // Aggro can arrive between Run installing the native Standard and
            // its first Start. Preserve that exact slot, never a waiting order.
            // After delivery only the exact resident follow-up qualifies.
            return MountedChargeOpening.CanContinue(
                owner.Command != null && ReferenceEquals(activeCommand, owner.Command) && !Absent(owner.RiderCommands, owner.Command),
                owner.Command == null && !owner.Shell.IsFinished &&
                    ReferenceEquals(owner.RiderCommands.Standard, owner.Shell) && !owner.RiderCommands.Queue.Contains(owner.Shell),
                owner.Command == null && owner.Context != null && (owner.NativeActionInProgress ||
                    owner.Committed && owner.Process != null && !owner.ProcessObservationPending && !ChargeProcessesEnded(owner)));
        }
        private bool replayingChargeBoundary;
        private CombatController chargeBoundaryPermitController;
        private MountedChargeBoundaryKind chargeBoundaryPermitKind;
        private bool chargeBoundaryPermitValue, chargeBoundaryPermit;
        private UnitEntityData chargeRemovalPermit;
        internal Func<bool> ChargeArchiveWorkerRunning { private get; set; }
        private bool ChargeSerializationBusy => relationship?.World?.SerializationBusy ??
            (relationship?.SaveSerializationSuspended == true || ChargeArchiveWorkerRunning?.Invoke() == true);
        internal bool ChargeNativeBoundaryPending => ReferenceEquals(BoundaryCoordinator, this) ? chargeBoundaries?.Pending == true :
            BoundaryCoordinator.ChargeNativeBoundaryPending;
        private static bool ChargeNativeWorldLoading => LoadingProcess.Instance.IsLoadingInProcess || LoadingProcess.Instance.QueuedNames.Any();
        internal event Action<bool> ChargeNativeModeResumed;
        internal void CompleteChargeNativeMode(bool enabled)
        {
            if (!ReferenceEquals(BoundaryCoordinator, this)) { BoundaryCoordinator.CompleteChargeNativeMode(enabled); return; }
            ChargeNativeModeResumed?.Invoke(enabled);
        }

        // Native Activate refreshes the current setting through the same handler
        // as a real mode change. Enable/Disable return immediately when this
        // exact native field already matches; that refresh owns no transition.
        internal static bool NativeModeChanges(CombatController controller, bool enabled) =>
            (bool)NativeModeEnabled.GetValue(controller) != enabled;

        internal bool AdmitChargeNativeBoundary(CombatController controller, MountedChargeBoundaryKind kind, bool value)
        {
            if (!ReferenceEquals(BoundaryCoordinator, this)) return BoundaryCoordinator.AdmitChargeNativeBoundary(controller, kind, value);
            if (chargeBoundaryPermit && ReferenceEquals(controller, chargeBoundaryPermitController) &&
                kind == chargeBoundaryPermitKind && value == chargeBoundaryPermitValue)
            { chargeBoundaryPermit = false; rollsOwedTo = null; return true; }
            if (!ChargeSerializationBusy && !ChargeNativeBoundaryPending &&
                (kind == MountedChargeBoundaryKind.PartyCombat && value
                    ? SettleCombatStart(controller, "native-" + kind)
                    : DrainBoundaryOwners("native-" + kind)))
            {
                rollsOwedTo = null;
                if (kind == MountedChargeBoundaryKind.PartyCombat) ForgetHeldStart();
                return true;
            }
            var world = Game.Instance.Player;
            // A notice that contradicts the party is out of date already. It would be dropped in the end, but must not push out the one that waits.
            if (kind == MountedChargeBoundaryKind.PartyCombat && world.IsInCombat != value) return false;
            if (kind == MountedChargeBoundaryKind.PartyCombat && (!value || !ChargeBoundaries.Contains(kind, controller))) ForgetHeldStart();
            ChargeBoundaries.Enqueue(kind, controller, () => ReferenceEquals(world, Game.Instance?.Player) &&
                ReferenceEquals(controller, Game.Instance.TurnBasedCombatController) &&
                (kind == MountedChargeBoundaryKind.Mode ? SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue == value :
                 kind != MountedChargeBoundaryKind.PartyCombat || world.IsInCombat == value), () =>
            {
                replayingChargeBoundary = true;
                chargeBoundaryPermitController = controller; chargeBoundaryPermitKind = kind;
                chargeBoundaryPermitValue = value; chargeBoundaryPermit = true;
                try
                {
                    if (kind == MountedChargeBoundaryKind.Mode)
                    {
                        controller.HandleTurnBasedModeStateChanged(value);
                    }
                    else
                    {
                        controller.HandlePartyCombatStateChanged(value);
                        if (value) rollsOwedTo = controller;
                    }
                }
                finally
                {
                    replayingChargeBoundary = false; chargeBoundaryPermit = false; chargeBoundaryPermitController = null;
                    if (kind == MountedChargeBoundaryKind.PartyCombat) ForgetHeldStart();
                }
            });
            // Turns may have been switched off already.
            if (kind == MountedChargeBoundaryKind.PartyCombat) ObserveHeldStart();
            return false;
        }

        // Turns switched off and on again while the start of a fight waits: the turn controller never learns of it and takes the start, told late, for
        // that of a new fight. If the game's time went on meanwhile, the fight has already run in real time and must not count as new for the pair.
        // Asked at every notice of the mode and when a start begins to wait, by the game's clock: one frame is enough.
        private bool heldStartRanInRealTime;
        private TimeSpan? heldStartRealTimeFrom;
        internal bool HeldStartRanInRealTime => ReferenceEquals(BoundaryCoordinator, this) ? heldStartRanInRealTime : BoundaryCoordinator.HeldStartRanInRealTime;
        private void ForgetHeldStart() { heldStartRanInRealTime = false; heldStartRealTimeFrom = null; }
        internal void ObserveHeldStart()
        {
            if (!ReferenceEquals(BoundaryCoordinator, this)) { BoundaryCoordinator.ObserveHeldStart(); return; }
            if (chargeBoundaries?.Pending != true) return;
            var waits = chargeBoundaries.Contains(MountedChargeBoundaryKind.PartyCombat, Game.Instance.TurnBasedCombatController) && Game.Instance.Player.IsInCombat;
            var now = Game.Instance.TimeController.GameTime;
            if (waits && heldStartRealTimeFrom != null && now > heldStartRealTimeFrom) heldStartRanInRealTime = true;
            heldStartRealTimeFrom = waits && !SettingsRoot.Instance.EnableTurnBasedMode.CurrentValue ? heldStartRealTimeFrom ?? now : (TimeSpan?)null;
        }

        // While the start of a fight was held back the game has rolled for it, and its turn controller wrote the rolls down for the old fight. Told again
        // they give the first round its order, as in any fight; otherwise it is the order of the game's list of units. Nobody rolls again. The controller
        // listens only outside a scene, so the rolls wait for its next tick there, which comes before it asks anybody. Any newer start, end or mode cancels them.
        // A save keeps the roster but not this debt: it tells them first, and waits for the end of a scene. True when nothing is owed any more.
        private CombatController rollsOwedTo;
        internal bool TellRolledInitiative()
        {
            if (!ReferenceEquals(BoundaryCoordinator, this)) return BoundaryCoordinator.TellRolledInitiative();
            var controller = rollsOwedTo;
            if (controller == null) return true;
            var stands = ReferenceEquals(controller, Game.Instance.TurnBasedCombatController) && controller.Initialized;
            if (stands && !CombatController.IsInTurnBasedCombat()) return false;
            rollsOwedTo = null;
            if (!stands) return true;
            try
            {
                foreach (var info in NativeCombatTurnPersistence.Order(controller).Where(info => info.Unit.CombatState.Prepared && !info.InitiativeProcessed).ToArray())
                    controller.HandleUnitRollsInitiative(new Kingmaker.RuleSystem.Rules.RuleInitiativeRoll(info.Unit, info.Unit.CombatState.Initiative));
            }
            catch (Exception error) { TryLogException("Telling the first round its rolls; whoever was not told keeps their place", error); }
            return true;
        }

        internal bool AdmitChargeActorRemoval(CombatController controller, UnitEntityData unit)
        {
            if (!ReferenceEquals(BoundaryCoordinator, this)) return BoundaryCoordinator.AdmitChargeActorRemoval(controller, unit);
            if (ReferenceEquals(unit, chargeRemovalPermit) && ReferenceEquals(controller, chargeBoundaryPermitController))
            { chargeRemovalPermit = null; return true; }
            if (unit != null && (ChargeBoundaries.Contains(MountedChargeBoundaryKind.RiderRemoval, unit) ||
                ChargeBoundaries.Contains(MountedChargeBoundaryKind.MountRemoval, unit))) return false;
            var pairCombat = relationship?.World?.ForActor(unit)?.Combat ?? this;
            var owner = pairCombat.chargeOwner;
            var exactRider = owner?.Rider ?? pairCombat.relationship?.PairOwner?.Rider ?? pairCombat.relationship?.Rider;
            var exactMount = owner?.Mount ?? pairCombat.relationship?.PairOwner?.Mount ?? pairCombat.relationship?.Mount;
            if (unit == null || unit != exactRider && unit != exactMount) return true;
            var kind = unit == exactRider ? MountedChargeBoundaryKind.RiderRemoval : MountedChargeBoundaryKind.MountRemoval;
            if (!ChargeSerializationBusy && pairCombat.TryDrainChargeOwnership("native-pair-actor-removal")) return true;
            var world = Game.Instance.Player;
            ChargeBoundaries.Enqueue(kind, unit, () => ReferenceEquals(world, Game.Instance?.Player) &&
                ReferenceEquals(controller, Game.Instance.TurnBasedCombatController) && controller.Initialized &&
                (!unit.IsInState || !unit.IsInCombat || unit.Descriptor.State.IsDead), () =>
            {
                var method = typeof(CombatController).GetMethod("RemoveUnit", BindingFlags.Instance | BindingFlags.NonPublic,
                    null, new[] { typeof(UnitEntityData) }, null);
                if (method == null || method.MetadataToken != 0x06000BE6 ||
                    method.Module.ModuleVersionId != new Guid("07fa1e4d-8618-41b3-9b8d-faa17d3b26f7"))
                    throw new InvalidOperationException("Exact native actor-removal boundary changed.");
                chargeBoundaryPermitController = controller; chargeRemovalPermit = unit;
                try { method.Invoke(controller, new object[] { unit }); }
                finally { chargeRemovalPermit = null; chargeBoundaryPermitController = null; }
            });
            return false;
        }

        private void ResumeChargeNativeBoundaries()
        {
            if (!ReferenceEquals(BoundaryCoordinator, this) || !ChargeNativeBoundaryPending || ChargeSerializationBusy) return;
            if (!chargeBoundaries.TryDrain(() => !ChargeSerializationBusy && DrainBoundaryOwners("deferred-native-boundary")) && chargeBoundaries.Fault != null)
                LastFeedback = "Native mode/combat transition retained after failure: " + chargeBoundaries.Fault;
        }

        internal void RetainDestroyedActorBoundary(UnitEntityData actor, Action retire)
        {
            if (actor == null) return;
            if (!ReferenceEquals(BoundaryCoordinator, this)) { BoundaryCoordinator.RetainDestroyedActorBoundary(actor, retire); return; }
            var pairCombat = relationship?.World?.ForActor(actor)?.Combat ?? this;
            var owner = pairCombat.chargeOwner;
            var ownsActor = owner != null && (actor == owner.Rider || actor == owner.Mount);
            if (!ChargeSerializationBusy && !ChargeNativeBoundaryPending &&
                (!ownsActor || pairCombat.TryDrainChargeOwnership("pair-unit-destroyed"))) { retire(); return; }
            // Retirement is exact-reference bookkeeping. It is still required if
            // another lifecycle callback has already dissolved the relationship.
            ChargeBoundaries.Enqueue(MountedChargeBoundaryKind.DestroyedActor, actor, () => true, retire);
        }

        internal JObject CaptureChargeNativeBoundaries() => !ReferenceEquals(BoundaryCoordinator, this) ?
            BoundaryCoordinator.CaptureChargeNativeBoundaries() : new JObject
        {
            ["pending"] = ChargeNativeBoundaryPending, ["replaying"] = replayingChargeBoundary,
            ["completed"] = chargeBoundaries?.Completed ?? 0, ["superseded"] = chargeBoundaries?.Superseded ?? 0,
            ["fault"] = chargeBoundaries?.Fault, ["retryError"] = chargeBoundaries?.RetryError
        };
    }
}
