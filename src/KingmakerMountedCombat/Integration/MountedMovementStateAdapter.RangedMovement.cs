using Kingmaker;
using Kingmaker.EntitySystem.Entities;
using Kingmaker.View;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    internal sealed partial class MountedMovementStateAdapter
    {
        internal static bool IsForcedMovement(UnitMovementAgent agent) => (bool)ForceModeField.GetValue(agent);

        // The mounted ranged-movement rule's one reading of a mount's travel. Unlike the diagnostic PeekMovement copy it
        // applies the ordinary allocation lifetime first and refuses an allocation that is not current for the pair's
        // activation (the caller supplies that activation's grant). It never creates, replaces, resets or writes an
        // allocation, a native counter or an action.
        internal bool TryReadCurrentMountTravel(UnitEntityData mount, string pairedGrant, bool pairedLifecycle,
            out float normalTravelSeconds, out string allocationIdentity)
        {
            normalTravelSeconds = 0f;
            allocationIdentity = null;
            Allocation allocation;
            if (!TryGetCurrentAllocation(mount, pairedGrant, pairedLifecycle, out allocation)) return false;
            var movement = allocation.Movement;
            normalTravelSeconds = MountedRangedMovementPolicy.NormalTravelSeconds(movement.TimeMoved, movement.TimeForced, movement.TimeStepped);
            allocationIdentity = (allocation.GrantIdentity ?? "round") + "@" + allocation.Round;
            return true;
        }

        private bool TryGetCurrentAllocation(UnitEntityData mount, string pairedGrant, bool pairedLifecycle, out Allocation allocation)
        {
            allocation = null;
            if (mount == null) return false;
            MaintainLifetimes();
            var controller = Game.Instance?.TurnBasedCombatController;
            if (controller == null || !allocations.TryGetValue(mount, out allocation)) return false;
            var roundIsCurrent = allocation.Round == controller.RoundNumber && allocation.RoundStart == controller.RoundStartTime.Ticks;
            return MountedRangedMovementPolicy.IsAllocationCurrent(ReferenceEquals(allocation.Controller, controller),
                allocation.GrantIdentity, pairedGrant, pairedLifecycle, roundIsCurrent);
        }

        // The mount's own travel in the pair's current turn, in metres: ordinary movement and the step, without a charge. The same
        // current allocation as above, and read only: a tick not yet settled is measured, not written.
        internal bool TryReadCurrentMountMetres(UnitEntityData mount, string pairedGrant, bool pairedLifecycle, out float metres)
        {
            metres = 0f;
            Allocation allocation;
            if (!TryGetCurrentAllocation(mount, pairedGrant, pairedLifecycle, out allocation)) return false;
            var movement = allocation.Movement;
            metres = MountedRiderFullAttackPolicy.TravelledMetres(allocation.MovedMetres + allocation.PendingMoveMetres(mount.Position),
                MountedRangedMovementPolicy.NormalTravelSeconds(movement.TimeMoved, movement.TimeForced, movement.TimeStepped),
                allocation.MovedSeconds + (allocation.MoveTickPending ? allocation.MoveTickSeconds : 0f), PhysicalSpeedOf(mount),
                System.Math.Min(TurnBased.Controllers.TurnController.MetersOfFiveFootStep, System.Math.Max(movement.MetresStepped, movement.MetresStepTravelled)));
            return true;
        }
    }
}
