using Kingmaker.Blueprints;
using Kingmaker.Controllers.Clicks;
using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // The pair's combat side as its interactions see it. Everything about an interaction itself is in MountedInteractionDirector.
    internal sealed partial class MountedCombatController : IMountedInteractionHost
    {
        internal MountedInteractionDirector Interactions { get; }

        bool IMountedInteractionHost.Disposed => disposed;
        string IMountedInteractionHost.MountName => MountDisplayName;
        bool IMountedInteractionHost.PairedActivation => settings.EnablePairedActivation;
        bool IMountedInteractionHost.HasActiveCommand => HasActiveCommand;
        bool IMountedInteractionHost.MountHasOtherWork => HasActiveCommand || HasActiveGroundMovement || riderTurnGroundMoveAdmissionPending;
        bool IMountedInteractionHost.MovementOpportunityRecently => MountMovementOpportunityRecently;
        bool IMountedInteractionHost.IsPlayerOrder(UnitCommand command) => IsPairPlayerOrder(command);

        bool IMountedInteractionHost.IsPlayersTravel(UnitCommand mountMove) =>
            IsPairPlayerOrder(mountMove) && !HasActiveCommand && chargeOwner == null && !OwnsExactPairedNativeCommand(mountMove);

        bool IMountedInteractionHost.IsChargeAction(UnitUseAbility ability) =>
            string.Equals(ability.Spell?.Blueprint?.AssetGuid, NativeMountedControlService.MountedChargeAbilityGuid, System.StringComparison.Ordinal) ||
            OwnsChargeNativeAction(ability);

        bool IMountedInteractionHost.IsPairAction(UnitUseAbility ability) =>
            ability.Spell?.Blueprint?.GetComponent<NativeMountedAbilityLogic>() != null;

        void IMountedInteractionHost.ApproachBegins()
        {
            unifiedTurn.RememberPairedMovementInput();
            ObserveDeliberateOrder();
        }

        void IMountedInteractionHost.Say(string message) => LastFeedback = message;
        void IMountedInteractionHost.Warn(string message, MountedCombatRejectionCode code) => WarnPlayer(message, code);

        private void WarnPlayer(string message, MountedCombatRejectionCode code)
        {
            if (PointerController.SimulatingClick) return;
            LastFeedback = message;
            LastRejectionCodes = new[] { code };
            TryContain("Mounted order warning", ShowStockFeedback);
        }
    }
}
