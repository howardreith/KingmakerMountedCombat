using System.Runtime.CompilerServices;
using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;
using UnityEngine;

namespace KingmakerMountedCombat.Integration
{
    // Known issues sprint 3 continuation (M05): native gamepad stick movement of this pair. The decisions, the
    // ownership record and the bind/settle/retire sequence are MountedContinuousDrivePolicy and
    // MountedContinuousDriveOwner; this file answers their questions from the live pair and applies the native calls
    // they ask for.
    internal sealed partial class GameMountedRelationshipService
    {
        private readonly MountedContinuousDriveOwner continuousDrive;

        internal long ContinuousDriveBindCount => continuousDrive.BindCount;

        internal long ContinuousDriveRetiredCount => continuousDrive.RetiredCount;

        internal long ContinuousDriveOrphanCount => continuousDrive.OrphanCount;

        internal int ContinuousDriveResidueCount => continuousDrive.ResidueCount;

        internal string LastContinuousDriveRetirementFailure => continuousDrive.LastRetirementFailure;

        internal string LastContinuousDriveSettlement => continuousDrive.LastSettlement;

        private MountedContinuousDriveOwner CreateContinuousDrive() => new MountedContinuousDriveOwner(new ContinuousDriveHost(this));

        private bool ContinuousDrivePairMounted =>
            !disposed && coordinator.State == RelationshipState.Mounted && coordinator.ActivePair != null;

        // The unit the native stick drives for this selected unit: the pair's mount for its rider; null keeps the unit.
        internal UnitEntityData ContinuousDriveMover(UnitEntityData selected) =>
            MountedContinuousDrivePolicy.DrivesPhysicalMover(ContinuousDrivePairMounted,
                selected != null && ReferenceEquals(selected, runtime.Rider), runtime.Mount != null) ? runtime.Mount : null;

        // The unit the companions' formation is anchored on while the stick drives this mount: the selected rider.
        internal UnitEntityData ContinuousDriveFormationUnit(UnitEntityData unit, UnitEntityData currentSelection) =>
            MountedContinuousDrivePolicy.FormationAnchorIsRider(ContinuousDrivePairMounted,
                unit != null && ReferenceEquals(unit, runtime.Mount),
                runtime.Rider != null && ReferenceEquals(currentSelection, runtime.Rider)) ? runtime.Rider : null;

        // Native UpdateMovement interrupts the moving orders of the unit it takes over. The stick takes the mount, so
        // the rider's own orders, which that native call no longer reaches, end here in the same way.
        internal void EndRiderOrdersForContinuousDrive()
        {
            if (!ContinuousDrivePairMounted) return;
            CombatOwner?.InterruptRiderApproachingOrders("stick movement");
            runtime.Rider?.Commands?.InterruptMove();
            // Owner review of PR #93 (P2): the rider's eligible out-of-range orders, retired only if this takeover's command is admitted.
            // Codex round 6: after the established interrupts, so a capture that faults can never skip them.
            CombatOwner?.Interactions.Orders.StageForStick(Time.frameCount);
        }

        // The commands a pair bound, each with the owner that bound it, until that owner established the command's
        // retirement. The guard inside native OnEnded finds a command's owner here even after its pair was dismounted.
        private static readonly ConditionalWeakTable<UnitCommand, MountedContinuousDriveOwner> continuousDriveCommands =
            new ConditionalWeakTable<UnitCommand, MountedContinuousDriveOwner>();

        // After native UnitMoveContiniously.Init.
        internal void BindContinuousDrive(UnitMoveContiniously command)
        {
            // Codex round 8: the takeover's staged orders are taken before the drive binds (its residue Forget may run inside) and
            // published bound to this exact command after it.
            var stagedStickOrders = CombatOwner?.Interactions.Orders.TakeStaged();
            continuousDrive.Bind(command);
            CombatOwner?.Interactions.Orders.BindToStick(command, stagedStickOrders);
            MountedContinuousDriveOwner known;
            if (command != null && ReferenceEquals(continuousDrive.Command, command) && !continuousDriveCommands.TryGetValue(command, out known))
                continuousDriveCommands.Add(command, continuousDrive);
        }

        // Inside native UnitMoveContiniously.OnEnded, which is about to clear the override of the executor's current
        // view: a pair-bound command may clear only the agent it was bound with, on the view it was bound on.
        internal static bool ContinuousDriveEndMayClearOverride(UnitMoveContiniously command, UnitEntityView view)
        {
            MountedContinuousDriveOwner drive;
            if (command == null || ReferenceEquals(view, null) || !continuousDriveCommands.TryGetValue(command, out drive)) return true;
            return drive.NativeEndMayClearOverride(command, view, view.AgentOverride);
        }

        // After native UnitCommands.Run was called with a continuous command, on whichever container.
        internal void ObserveContinuousDriveRun(UnitCommand command)
        {
            continuousDrive.ObserveRun(command);
            // Codex round 6: an admission consumed the capture inside ObserveRun; one still bound to this command was not admitted.
            CombatOwner?.Interactions.Orders.ForgetStick(command);
        }

        // After the native Run that admits commands (the internal overload both the public Run and queue promotion
        // reach) ran with any other command on one of this pair's containers.
        internal void ObserveOrderDuringContinuousDrive(UnitCommands container, UnitCommand command)
        {
            if (container == null || command == null) return;
            var rider = runtime.Rider;
            var riders = rider != null && ReferenceEquals(container, rider.Commands) && container.Contains(command);
            // Any other order runs beside the stick's.
            var sharesSlots = command.Type == UnitCommand.CommandType.Move || command.Type == UnitCommand.CommandType.Standard;
            var driving = continuousDrive.IsBound;
            if (driving) continuousDrive.ObserveRiderOrder(riders, sharesSlots);
            // A stick that is still held drives on from the next frame, or asks again if the mount could not follow it yet.
            if (riders && sharesSlots && !continuousDrive.IsBound) CombatOwner?.Interactions.Orders.GivenUnderStick(command, driving, Time.frameCount);
        }

        private void SettleContinuousDrive()
        {
            continuousDrive.Settle(false);
            // Codex round 7: a stick command the drive retired (an orphan whose Run never installed it, a replacement, an end) takes its
            // capture with it.
            CombatOwner?.Interactions.Orders.ForgetStickUnless(continuousDrive.Command as UnitCommand);
        }

        // Dismount and disposal.
        internal void ReleaseContinuousDrive(string reason, bool explicitRecovery)
        {
            // Codex round 6: dismount and disposal end any stick capture this pair still holds.
            CombatOwner?.Interactions.Orders.ForgetStick();
            continuousDrive.Release(reason, explicitRecovery);
        }

        // The pair still owes the retirement of an owned command or the removal of its captured agent.
        internal bool ContinuousDriveCleanupPending => continuousDrive.ResidueCount != 0;

        // Retained cleanup is retried here, within the automatic limit, when the pair's ordinary update does not run:
        // services disabled or stopping, a save in flight, an area change. The ordinary update settles it otherwise.
        internal void RecoverContinuousDriveCleanup()
        {
            if (SaveSerializationSuspended || !ContinuousDriveCleanupPending) return;
            continuousDrive.RecoverRetained();
        }

        // What of that holds the pair's world: everything but the retained stick-movement cleanup.
        private bool RetainsWorldCleanupObligations => MountedCleanupCompletionPolicy.OwnerHoldsWorld(
            cleanupRetryRequired, !runtime.NoPreparedPairResidue);

        // What keeps this pair's detached owner unsettled and its boundary from being reused.
        private bool RetainsCleanupObligations => MountedCleanupCompletionPolicy.OwnerRetainsCleanup(
            cleanupRetryRequired, !runtime.NoPreparedPairResidue, ContinuousDriveCleanupPending);

        private sealed class ContinuousDriveHost : IMountedContinuousDriveHost
        {
            private readonly GameMountedRelationshipService owner;

            internal ContinuousDriveHost(GameMountedRelationshipService owner) { this.owner = owner; }

            public bool PairMounted => owner.ContinuousDrivePairMounted;

            public long PairGeneration => owner.mountedPairGeneration;

            public int Frame => Time.frameCount;

            public bool StickInputGated => Game.Instance?.Player != null && Game.Instance.Player.IsInCombat;

            public object Mount => owner.runtime.Mount;

            public object ViewOf(object unit) => (unit as UnitEntityData)?.View;

            public object ExecutorOf(object command) => (command as UnitCommand)?.Executor;

            public bool IsFinished(object command) => (command as UnitCommand)?.IsFinished != false;

            public bool InMountMoveSlot(object command)
            {
                var commands = owner.runtime.Mount?.Commands;
                return command != null && commands != null && ReferenceEquals(commands.GetCommand(UnitCommand.CommandType.Move), command);
            }

            public bool IsHeld(object command)
            {
                var unitCommand = command as UnitCommand;
                var commands = unitCommand?.Executor?.Commands;
                return commands != null && (commands.Contains(unitCommand) || commands.Queue.Contains(unitCommand) ||
                    ReferenceEquals(commands.PreviousCommand, unitCommand));
            }

            public object OverrideOf(object view)
            {
                var unitView = view as UnitEntityView;
                return ReferenceEquals(unitView, null) ? null : unitView.AgentOverride;
            }

            public bool IsContinuousAgent(object agent) => agent as UnitMovementAgentContinious != null;

            public void Interrupt(object command, bool raiseEndEvent) => (command as UnitCommand)?.Interrupt(raiseEndEvent);

            public void ClearOverride(object view)
            {
                var unitView = view as UnitEntityView;
                if (!ReferenceEquals(unitView, null)) unitView.AgentOverride = null;
            }

            public void Forget(object command)
            {
                var unitCommand = command as UnitCommand;
                if (unitCommand != null) continuousDriveCommands.Remove(unitCommand);
                owner.CombatOwner?.Interactions.Orders.ForgetStickUnless(owner.continuousDrive.Command as UnitCommand);
            }

            public void ReleaseRiderHold()
            {
                var rider = owner.runtime.Rider;
                if (rider != null) rider.HoldState = false;
                // Owner review of PR #93 (P2): the orders this exact stick command's takeover captured end now that it owns the mount.
                owner.CombatOwner?.Interactions.Orders.EndForStick(owner.continuousDrive.Command as Kingmaker.UnitLogic.Commands.Base.UnitCommand);
                // Mudleaf (Codex rounds 3 and 4): reached only once the exact stick command owns the mount's Move slot. The rider's
                // queued map-object orders, which would otherwise promote after the stick released the mount, are dropped as native
                // Run's queue clear would; the rider's slot commands keep the established stick rules (EndRiderOrdersForContinuousDrive).
                owner.CombatOwner?.Interactions.Orders.EndFor("stick movement", false);
            }

            public void Report(MountedContinuousDriveSettlement settlement, string reason, bool warning)
            {
                var text = "Mounted stick movement was retired: settlement=" + settlement + "; reason=" + (reason ?? "<observed>") +
                    "; mountId=" + owner.runtime.Mount?.UniqueId + ".";
                if (warning) owner.logger.Warning(text + " Further retirements of this kind are counted, not logged.");
                else owner.logger.Info(text);
            }
        }
    }
}
