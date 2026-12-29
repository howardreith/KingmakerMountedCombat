using Kingmaker.UnitLogic.Commands;
using Kingmaker.UnitLogic.Commands.Base;
using KingmakerMountedCombat.Domain;

namespace KingmakerMountedCombat.Integration
{
    // What the interactions need to know of the pair's other work, and nothing else of it.
    internal interface IMountedInteractionHost
    {
        bool Disposed { get; }
        string MountName { get; }
        bool PairedActivation { get; }
        // An attack or a charge of the pair is running.
        bool HasActiveCommand { get; }
        // Attack, charge, ground order or its admission: the mount is spoken for, and an interaction waits for its end.
        bool MountHasOtherWork { get; }
        bool MovementOpportunityRecently { get; }
        bool IsPlayerOrder(UnitCommand command);
        // The travel the player gave the pair; never a move that belongs to one of the pair's own operations.
        bool IsPlayersTravel(UnitCommand mountMove);
        bool IsChargeAction(UnitUseAbility ability);
        // One of the mod's own actions (Mount, Dismount, the pair's attacks), which have owners of their own.
        bool IsPairAction(UnitUseAbility ability);
        void ApproachBegins();
        void Say(string message);
        void Warn(string message, MountedCombatRejectionCode code);
    }
}
