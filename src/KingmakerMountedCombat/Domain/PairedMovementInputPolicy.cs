namespace KingmakerMountedCombat.Domain
{
    // F3: which turn context owns a pair's ground preview and travel, and which ground
    // movement limit the mount takes from the rider's native input context. Production
    // (MountedPairTurnParticipant.PairedMovementContext) decides through these rules.
    internal static class PairedMovementInputPolicy
    {
        // alpha.8 playtest (L16145, L16165, L16182, L16197: every turn-based Horse strike was index=1/1). Native InitAttacks plans a
        // full attack unless UnitCombatState.IsFullAttackRestrictedBecauseOfMoveAction, which for the actor whose context the paired
        // turn addresses reads that context's EnabledFullAttack: m_AttackMode == FullAttack for a controllable unit. A context's mode
        // is set only by its own smart-cursor update (TurnController.UpdateSmartCursorVariants), which native runs on the input
        // context alone, so the mount's private context kept its initial SingleAttack while the rider was selected. Native's default
        // for that context is its first enabled variant: for a unit without a touch charge or spellstrike, five-foot-step FullAttack
        // when it has a full round (or prepared spell combat) and UnitAttack.EstimateFullAttacks > 1, otherwise SingleAttack; the
        // mount attacks from where it stands (a turn-based follow-through has no movement authority, and a mount that already moved is
        // restricted by native's own UsedOneMoveAction test first). Returns the mode to give the mount's context, or null to leave it
        // to native: while the mount's context is the input context and native has chosen a variant for a hovered target there, that choice
        // stands, and a manual choice stays the player's. Selecting the mount alone chooses nothing: over the ground native runs no update.
        internal static bool? PartnerFullAttackDefault(bool nativeChoseForPartner, bool smartCursorChangedManually,
            bool hasFullRoundOrSpellCombat, int estimatedFullAttacks)
        {
            if (nativeChoseForPartner || smartCursorChangedManually) return null;
            return hasFullRoundOrSpellCombat && estimatedFullAttacks > 1;
        }

        // Locomotion belongs to the mount whichever pair actor is selected.
        internal static bool MountOwnsLocomotion(bool partnerAddressable, bool riderSelected, bool mountSelected) =>
            partnerAddressable && (riderSelected || mountSelected);

        // Rider-selected input is mirrored onto the mount only while the mount can take it.
        internal static bool MirrorsRiderInput(bool riderSelected, bool mountControllable, bool mountMoving) =>
            riderSelected && mountControllable && !mountMoving;

        // The rider context's limit is a ground choice only while the rider still has normal
        // movement and nothing is hovered: native forces a step limit on a spent rider and a
        // hovered target's smart variant rewrites the limit, and neither describes the mount.
        internal static bool IsGroundLimitChoice(bool riderHasNormalMovement, bool hovering) =>
            riderHasNormalMovement && !hovering;

        // The prediction panel's movement-facing slots (five-foot step, Move, Standard, full round) describe the
        // mount only during a rider-selected ground preview whose states were filled from the mount's own context
        // this prediction. Target, object and ability previews keep every slot on the rider, whose attacks,
        // spells and Swift remain its own.
        internal static bool SlotsDescribeMount(bool riderSelected, bool partnerAddressable, bool overTerrain, bool mountStatesFilled) =>
            riderSelected && partnerAddressable && overTerrain && mountStatesFilled;

        // Native's state computation (TurnController.ComputeCurrentActionStates) treats the Move as gone once MoveAction is
        // above zero (UsedOneMoveAction). Mid-turn a partial first move keeps exactly its remaining first-Move travel:
        // movement stays available while that window has range, and the Move's other uses are lost to it.
        internal static bool PartialMoveRemains(float moveCooldown, bool moveRestricted, bool restrictNormalMovement, float remainingMoveFeet) =>
            moveCooldown > 0f && moveCooldown < 3f && !moveRestricted && !restrictNormalMovement && remainingMoveFeet > 0f;

        // Native's state computation (TurnController.ComputeCurrentActionStates) treats the Standard as gone once
        // MoveAction passes three seconds. Mid-turn a started double move keeps exactly its remaining conversion
        // travel: movement stays available while that window has range, and the Standard's other uses are lost to it.
        internal static bool ConversionTravelRemains(float moveCooldown, bool usedStandardAction, bool restrictNormalMovement, float remainingStandardFeet) =>
            moveCooldown > 3f && !usedStandardAction && !restrictNormalMovement && remainingStandardFeet > 0f;

        // The mount keeps its last ground choice; with none this activation it gets the
        // unrestricted limit, which native then validates against the mount's own budget.
        internal static T MountLimit<T>(T riderLimit, bool groundChoice, ref T mirrored, ref bool hasMirrored, T unchosen)
        {
            if (groundChoice) { mirrored = riderLimit; hasMirrored = true; }
            return hasMirrored ? mirrored : unchosen;
        }
    }
}
