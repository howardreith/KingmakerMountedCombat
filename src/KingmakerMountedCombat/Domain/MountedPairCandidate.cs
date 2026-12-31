using System;

namespace KingmakerMountedCombat.Domain
{
    public sealed class MountedPairCandidate
    {
        public MountedPairCandidate(string riderId, string mountId)
        {
            RiderId = riderId;
            MountId = mountId;
        }

        public string RiderId { get; }

        public string MountId { get; }

        public bool RiderIsDirectlyControllable { get; set; }

        public bool MountIsDirectlyControllable { get; set; }

        public bool RiderIsAliveAndConscious { get; set; }

        public bool MountIsAliveAndConscious { get; set; }

        public bool ExactReciprocalCompanionRelationship { get; set; }

        public bool RiderIsInCombat { get; set; }

        public bool MountIsInCombat { get; set; }

        public bool PartyIsInCombat { get; set; }

        public int RiderSizeOrdinal { get; set; }

        public int MountSizeOrdinal { get; set; }

        public bool RiderViewAndStockAgentAvailable { get; set; }

        public bool MountViewAndStockAgentAvailable { get; set; }

        public bool RiderStockAgentEnabled { get; set; }

        public bool MountStockAgentEnabled { get; set; }

        public bool RiderAgentOverrideAvailable { get; set; }

        public bool MountAgentOverrideAvailable { get; set; }

        // Identifies the native Medium seat. Current size is checked separately, including size spells.
        public bool RiderIsExactlyMedium { get; set; }

        public SmallRiderBodyMatch SmallRiderBodyMatch { get; set; }

        public bool SafeMovementMode { get; set; }

        public string Validate() => Validate(MountedRelationshipAdmission.Exploration);

        internal string ValidateSavedRelationship() =>
            Validate(MountedRelationshipAdmission.SavedRestore);

        // Known issues sprint 3 (review of fe22563a): whether the saved-relationship refusal is only the mount's installed
        // movement-agent override. A hypothetical re-validation without it; it grants nothing and leaves the candidate as
        // it was. It says nothing about whose override it is: a pair's own retained agent and a foreign agent refuse alike
        // (review of 119088ed). Ownership is asked separately (ArrivalRefusedOnlyForRetainedAgent).
        internal bool RefusedOnlyForMountAgentOverride()
        {
            if (MountAgentOverrideAvailable || ValidateSavedRelationship() == null) return false;
            MountAgentOverrideAvailable = true;
            try { return ValidateSavedRelationship() == null; }
            finally { MountAgentOverrideAvailable = false; }
        }

        public string Validate(MountedRelationshipAdmission admission)
        {
            if (string.IsNullOrWhiteSpace(RiderId) || string.IsNullOrWhiteSpace(MountId))
            {
                return "Both stable unit IDs are required.";
            }

            if (string.Equals(RiderId, MountId, StringComparison.Ordinal))
            {
                return "Rider and mount must be distinct units.";
            }

            if (!RiderIsDirectlyControllable || !MountIsDirectlyControllable)
            {
                return MountedAreaControlRule.ControlRefusal;
            }

            if (!RiderIsAliveAndConscious || !MountIsAliveAndConscious)
            {
                return "Both units must be alive and conscious.";
            }

            if (!ExactReciprocalCompanionRelationship)
            {
                return "Mount must be the rider's exact active reciprocal companion.";
            }

            var inCombat = RiderIsInCombat || MountIsInCombat || PartyIsInCombat;
            switch (admission)
            {
                case MountedRelationshipAdmission.Exploration:
                    if (inCombat)
                    {
                        // The free exploration transition never admits a live
                        // encounter. Voluntary combat mounting is its own mode.
                        return "Mounting is available only outside combat.";
                    }
                    break;
                case MountedRelationshipAdmission.VoluntaryCombat:
                    if (!inCombat)
                    {
                        // A voluntary combat admission must never stand in for
                        // the free exploration transition.
                        return "Voluntary combat mounting requires a live encounter.";
                    }
                    break;
                case MountedRelationshipAdmission.SavedRestore:
                    break;
                default:
                    return "Unknown mounted relationship admission mode.";
            }

            if (MountSizeOrdinal <= RiderSizeOrdinal)
            {
                return "Mount must be strictly larger than rider under current size rules.";
            }

            if (!RiderViewAndStockAgentAvailable || !MountViewAndStockAgentAvailable)
            {
                return "Both views and stock movement agents must be available.";
            }

            if (!RiderStockAgentEnabled || !MountStockAgentEnabled)
            {
                return "Both stock movement agents must be enabled before mounting.";
            }

            if (!RiderAgentOverrideAvailable)
            {
                return "Rider already owns an incompatible movement-agent override.";
            }

            if (!MountAgentOverrideAvailable)
            {
                return "Mount already owns an incompatible movement-agent override.";
            }

            if (!MountedRiderBodySelectionPolicy.IsSupported(RiderIsExactlyMedium, SmallRiderBodyMatch))
            {
                return "The rider needs exactly one supported Medium or declared Small body profile.";
            }

            if (!SafeMovementMode)
            {
                return "Mounting is available only in Default or Pause game mode.";
            }

            return null;
        }
    }
}
